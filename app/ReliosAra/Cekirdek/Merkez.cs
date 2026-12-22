namespace ReliosAra.Cekirdek;

/// <summary>
/// Dizinin yöneticisi: açılışta kayıttan yükler (hemen aranabilsin), arkada diski baştan tarar ve yenisiyle değiştirir; program
/// açıkken Windows'un değişiklik bildirimleriyle (klasör izleme) dizini güncel tutar. Program kapanınca hiçbir şey çalışmaz.
/// Programda yalnızca Windows'un kurulu olduğu disk aranır (<see cref="Tarayici.Diskler"/>); denetimler başka kökler verebilir.
/// </summary>
internal sealed class Merkez : IDisposable
{
    /// <summary>Değişiklik bildirimi taşınca diskler yeniden taranır; ama iki tarama arasında en az bu kadar beklenir (denetimlerde kısalır).</summary>
    internal static TimeSpan TaramaAraligi { get; set; } = TimeSpan.FromMinutes(2);

    private readonly object _kilit = new();
    private readonly object _kayitKilidi = new();
    private readonly HashSet<string> _bekleyen = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _taramadaBekleyen = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<FileSystemWatcher> _izleyiciler = new();
    private readonly CancellationTokenSource _kapanis = new();
    private readonly AutoResetEvent _uyandir = new(false);
    private readonly System.Diagnostics.Stopwatch _sonTaramaSaati = new();
    private Thread? _isleyici;
    private Dizin _dizin = new(16);
    private long _kayitSurumu = -1;
    private Dizin? _kayitliDizin;
    private int _taranan;
    private int _beklenen;
    private bool _yenidenTaranacak;
    /// <summary>Art arda yarıda kalan denetim taraması sayısı (ilki bir kez yeniden denenir).</summary>
    private int _yarimTarama;
    private bool _kaydet = true;
    private string? _gunluk;
    private Dizin? _surdurulecek;
    private IlkTarama? _ilkTarama;
    private int _bitenTarama;
    private int _kapandi;

    public Merkez(IReadOnlyList<string>? diskler = null)
    {
        Diskler = diskler ?? Tarayici.Diskler();
    }

    public IReadOnlyList<string> Diskler { get; }

    /// <summary>Kayıt dosyası; null: her zamanki yer (denetimlerde başka bir dosya).</summary>
    internal string? KayitYolu { get; set; }

    /// <summary>Bu açılışta ilk tarama, önceki açılışta yarıda kalan kayıttan sürdürüldü.</summary>
    public bool Surduruldu { get; private set; }

    /// <summary>Biten tarama sayısı (denetimler için).</summary>
    internal int BitenTarama => Volatile.Read(ref _bitenTarama);

    public Dizin Dizin => Volatile.Read(ref _dizin);

    /// <summary>Kayıtlı dizin okunuyor (açılışın ilk saniyeleri).</summary>
    public bool Yukleniyor { get; private set; }

    /// <summary>
    /// <see cref="Baslat"/> çağrıldı. Pencere ilk kez çizilirken henüz çağrılmamıştır: o an "ilk tarama" değil, "dizin açılıyor"dur
    /// (eskiden her açılışta, kayıt okunana kadar "disk ilk kez taranıyor" yazıyordu).
    /// </summary>
    public bool Basladi { get; private set; }

    /// <summary>Tarama sürüyor mu (ilk açılışta ya da Yenile'de).</summary>
    public bool Taraniyor { get; private set; }

    /// <summary>Değişiklik bildirimleri taştı; diskler birazdan yeniden taranacak (o zamana kadar bazı değişiklikler eksik olabilir).</summary>
    public bool GuncellemeBekliyor => Volatile.Read(ref _yenidenTaranacak);

    /// <summary>Dizin en az bir kez taranarak ya da kayıttan yüklenerek kuruldu mu.</summary>
    public bool Hazir { get; private set; }

    /// <summary>Taramada şimdiye kadar okunan öğe sayısı.</summary>
    public int Taranan => Volatile.Read(ref _taranan);

    /// <summary>
    /// Dizin hazırken yapılan taramanın (açılıştaki denetim, Yenile, taşan bildirimler) yaklaşık ilerlemesi, yüzde olarak (0-99):
    /// okunan öğeler, taramanın başındaki dizinin öğe sayısına oranlanır. İlk taramada (karşılaştıracak dizin yokken) 0.
    /// </summary>
    public int DenetimYuzdesi
    {
        get
        {
            var beklenen = Volatile.Read(ref _beklenen);
            return beklenen <= 0 ? 0 : (int)Math.Min(99, Taranan * 100L / beklenen);
        }
    }

    public DateTime? SonTaramaUtc { get; private set; }

    public TimeSpan SonTaramaSuresi { get; private set; }

    /// <summary>Dizin değişti (yeni tarama bitti ya da canlı güncelleme geldi). Arka plan iş parçacığından çağrılır.</summary>
    public event Action? Degisti;

    /// <summary>Kayıttan yükler (varsa), izlemeyi ve taramayı başlatır. Hemen döner; hepsi arkada yapılır.</summary>
    public Task Baslat(bool kayittanYukle = true, bool kaydet = true)
    {
        _kaydet = kaydet;
        _gunluk = Gunluk.Yol;
        Yukleniyor = kayittanYukle;
        Basladi = true;
        Izle();
        _isleyici = new Thread(Isle) { IsBackground = true, Name = "Relios Ara güncelleme", Priority = ThreadPriority.BelowNormal };
        _isleyici.Start();
        // Pencere durumu yeniden yazsın ("dizin açılıyor" / "ilk tarama").
        Degisti?.Invoke();
        return Task.Run(async () =>
        {
            if (kaydet)
            {
                // Önceki açılışlarda yarıda kalmış kayıtların geçici dosyaları (kayıt sürerken program zorla kapatıldıysa kalır).
                try
                {
                    var artik = Kayit.ArtiklariSil(KayitYolu);
                    if (artik > 0)
                    {
                        Gunluk.Yaz("Yarıda kalmış kayıttan artan " + artik.ToString(CultureInfo.InvariantCulture) + " geçici dosya silindi.");
                    }
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    // Temizlik yapılamadıysa açılış yine sürer (kayıt okunur, disk taranır).
                    Gunluk.Hata("Geçici dosya temizliği", ex);
                }
            }

            if (kayittanYukle)
            {
                try
                {
                    var saat = System.Diagnostics.Stopwatch.StartNew();
                    // Yalnızca aranan diskin öğeleri alınır: önceki sürümün kaydında öbür diskler de vardı; onlar okunmaz, aranmaz.
                    var kayitli = Kayit.Oku(KayitYolu, Diskler);
                    if (kayitli is { Sayi: > 0 })
                    {
                        var yarim = kayitli.Bekleyen is not null;
                        lock (_kilit)
                        {
                            if (!Hazir)
                            {
                                Volatile.Write(ref _dizin, kayitli);
                                if (yarim)
                                {
                                    // İlk tarama önceki açılışta bitmeden kapatılmış: bulunanlar hemen aranır, tarama kaldığı yerden sürer.
                                    _surdurulecek = kayitli;
                                }
                                else
                                {
                                    // Kayıtta artık aranmayan disk varsa dosya yeniden yazılmalı (kapanışta da): "kaydedilmiş" sayılmaz.
                                    if (kayitli.KayittaAtilan == 0)
                                    {
                                        _kayitliDizin = kayitli;
                                        _kayitSurumu = kayitli.Surum;
                                    }

                                    Hazir = true;
                                }
                            }
                        }

                        Gunluk.Yaz((yarim ? "Yarım kalan dizin kayıttan yüklendi: " : "Dizin kayıttan yüklendi: ") + kayitli.Sayi.ToString(CultureInfo.InvariantCulture) +
                                   " öğe, " + saat.ElapsedMilliseconds + " ms" +
                                   (yarim ? ", " + kayitli.Bekleyen!.Length.ToString(CultureInfo.InvariantCulture) + " klasör taranmayı bekliyor" : "") +
                                   (kayitli.KayittaAtilan > 0
                                       ? " (kayıttaki " + kayitli.KayittaAtilan.ToString(CultureInfo.InvariantCulture) + " disk artık aranmıyor: alınmadı)"
                                       : ""));
                    }
                    else if (kayitli is { KayittaAtilan: > 0 })
                    {
                        Gunluk.Yaz("Dizin kaydında aranan diskin öğesi yok (kayıttaki " + kayitli.KayittaAtilan.ToString(CultureInfo.InvariantCulture) +
                                   " disk artık aranmıyor): disk baştan taranacak");
                    }
                }
                catch (Exception ex)
                {
                    // Kayıt beklenmedik bir hatayla okunamazsa diskler yine taranır (tarama hiç başlamadan kalmaz).
                    Gunluk.Hata("Dizin kaydı yüklenemedi", ex);
                }
                finally
                {
                    Yukleniyor = false;
                    Degisti?.Invoke();
                }
            }

            await TaraAsync().ConfigureAwait(false);
        });
    }

    /// <summary>Diski (denetimlerde: verilen kökleri) baştan tarar; bitince dizin yenisiyle değişir.</summary>
    public async Task TaraAsync()
    {
        lock (_kilit)
        {
            // Kayıtlı dizin okunurken başlatılmaz (Yenile ya da taşan bildirim): okuma bitince tarama zaten başlar. Başlasaydı okunan kayıt
            // tarama sürerken devreye girer, yarım kalmış bir kayıt da sürdürülmeden bellekte kalırdı.
            if (Taraniyor || Yukleniyor || _kapanis.IsCancellationRequested)
            {
                return;
            }

            Taraniyor = true;
            Volatile.Write(ref _yenidenTaranacak, false);
            _taramadaBekleyen.Clear();
        }

        Volatile.Write(ref _taranan, 0);
        var eski = Dizin;
        Volatile.Write(ref _beklenen, Hazir ? Math.Max(1, eski.Canli > 0 ? eski.Canli : eski.Sayi) : 0);
        Degisti?.Invoke();
        var saat = System.Diagnostics.Stopwatch.StartNew();
        var surduruluyor = false;
        var yarimKalan = 0;
        try
        {
            Dizin yeni;
            IlkTarama? ilk = null;
            if (Hazir)
            {
                yeni = new Dizin(Math.Max(1 << 16, eski.Sayi + eski.Sayi / 8), Math.Max(1 << 20, eski.HavuzSayi + eski.HavuzSayi / 8));
            }
            else
            {
                // İlk tarama (tamam bir kayıt yok): bulunanlar hemen aranabilsin diye taranan dizin baştan gösterilir. Her diskin taranmayı
                // bekleyen klasörleri saklanır: program bu sırada kapatılırsa kaldığı yer kaydedilir, sonraki açılışta oradan sürer.
                var yarim = Interlocked.Exchange(ref _surdurulecek, null);
                surduruluyor = yarim?.Bekleyen is not null;
                yeni = surduruluyor
                    ? yarim!
                    : new Dizin(Math.Max(1 << 16, eski.Sayi + eski.Sayi / 8), Math.Max(1 << 20, eski.HavuzSayi + eski.HavuzSayi / 8));
                ilk = new IlkTarama(yeni, Diskler);
                if (surduruluyor)
                {
                    foreach (var i in yarim!.Bekleyen!)
                    {
                        var k = i;
                        while (yeni.Ust[k] >= 0)
                        {
                            k = yeni.Ust[k];
                        }

                        // Bu açılışta olmayan diskin klasörü atlanır (sonraki denetim taramasında dizinden de çıkar).
                        if (ilk.Yiginlar.TryGetValue(yeni.Ad(k), out var y))
                        {
                            y.Push((i, yeni.Yol(i), yeni.Ust[i] < 0));
                        }
                    }

                    yarim.Bekleyen = null;
                    Surduruldu = true;
                    Volatile.Write(ref _taranan, yeni.Sayi);
                }

                // Kökü dizinde olmayan diskler (ilk taramada daha başlanmamış ya da sonradan eklenmiş) baştan taranır.
                foreach (var disk in Diskler)
                {
                    if (!yeni.KokleriAl().Any(r => !yeni.Silindi(r) && string.Equals(yeni.Ad(r), disk, StringComparison.OrdinalIgnoreCase)))
                    {
                        Tarayici.DiskiBaslat(yeni, disk, ilk.Yiginlar[disk]);
                    }
                }

                Volatile.Write(ref _dizin, yeni);
                Degisti?.Invoke();
                if (surduruluyor)
                {
                    Gunluk.Yaz("İlk tarama kaldığı yerden sürüyor: " + ilk.Yiginlar.Values.Sum(y => y.Count).ToString(CultureInfo.InvariantCulture) + " klasör bekliyor");
                }
            }

            var gorev = Task.WhenAll(Diskler.Select(disk => Task.Run(() =>
            {
                // Tarama arkada, düşük öncelikle (pencere ve öbür programlar yavaşlamasın).
                var oncelik = Thread.CurrentThread.Priority;
                Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;
                try
                {
                    if (ilk is null)
                    {
                        Tarayici.DiskiTara(yeni, disk, n => Interlocked.Add(ref _taranan, n), _kapanis.Token);
                    }
                    else
                    {
                        Tarayici.KlasoruTara(yeni, ilk.Yiginlar[disk], n => Interlocked.Add(ref _taranan, n), _kapanis.Token);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
                {
                    // Bir diskin beklenmedik hatası öbür disklerin taranmasını durdurmaz.
                    Gunluk.Hata("Disk taranamadı: " + disk, ex);
                    Interlocked.Increment(ref yarimKalan);
                }
                finally
                {
                    Thread.CurrentThread.Priority = oncelik;
                }
            })));
            if (ilk is not null)
            {
                ilk.Gorev = gorev;
                _ilkTarama = ilk;
            }

            await gorev.ConfigureAwait(false);
            if (ilk is null && Volatile.Read(ref yarimKalan) > 0)
            {
                // Denetim taraması (elde tam bir dizin varken) beklenmedik bir hatayla yarıda kaldı: yarım dizin eskisinin yerine konmaz,
                // kaydın üstüne de yazılmaz (eskiden konuyor, taranamayan kısımdaki dosyalar aramadan sessizce kayboluyordu). Eski dizinle
                // sürülür; tarama sırasında gelen değişiklikler ona uygulanır.
                TaramaYarimKaldi();
                return;
            }

            yeni.ToplamlariHesapla();
            yeni.Sikistir();
            yeni.OlusturmaUtc = DateTime.UtcNow;
            lock (_kilit)
            {
                Volatile.Write(ref _dizin, yeni);
                foreach (var y in _taramadaBekleyen)
                {
                    _bekleyen.Add(y);
                }

                _taramadaBekleyen.Clear();
                Hazir = true;
                Taraniyor = false;
                _ilkTarama = null;
                _yarimTarama = 0;
                _sonTaramaSaati.Restart();
            }

            Interlocked.Increment(ref _bitenTarama);
            SonTaramaUtc = DateTime.UtcNow;
            SonTaramaSuresi = saat.Elapsed;
            Gunluk.Yaz("Tarama bitti: " + yeni.Sayi.ToString(CultureInfo.InvariantCulture) + " öğe, " + saat.ElapsedMilliseconds + " ms (" + string.Join(" ", Diskler) + ")");
            _uyandir.Set();
            Degisti?.Invoke();
            if (_kaydet)
            {
                KaydetGerekirse();
            }

            // Eski dizinin ve tarama sırasında büyüyen dizilerin belleği hemen geri verilsin.
            eski = null!;
            GC.Collect();
            if (surduruluyor && !_kapanis.IsCancellationRequested)
            {
                // Önceki açılışta taranan kısım, program kapalıyken değişmiş olabilir: diskler her açılıştaki gibi bir kez denetlenir.
                _ = Task.Run(TaraAsync);
            }
        }
        catch (OperationCanceledException)
        {
            lock (_kilit)
            {
                Taraniyor = false;
            }
        }
        catch (Exception ex)
        {
            // Bellek yetmezse ya da beklenmedik bir hata olursa eski dizinle sürülür (program kapanmaz, tarama "sürüyor"da takılı kalmaz).
            Gunluk.Hata("Tarama", ex);
            TaramaYarimKaldi();
        }
    }

    /// <summary>
    /// Tarama bitirilemedi: eski dizinle sürülür. Tarama sırasında gelen değişiklik bildirimleri (tarama bitince yeni dizine uygulanmak
    /// üzere bekletiliyorlardı) eski dizine uygulanır: eskiden unutuluyor, o değişiklikler sonraki taramaya kadar görünmüyordu.
    /// </summary>
    private void TaramaYarimKaldi()
    {
        lock (_kilit)
        {
            foreach (var y in _taramadaBekleyen)
            {
                _bekleyen.Add(y);
            }

            _taramadaBekleyen.Clear();
            Taraniyor = false;
            _sonTaramaSaati.Restart();
            // Tarama, kapalıyken olan değişiklikleri ya da taşan bildirimleri yakalamak içindi: bir kez yeniden denenir (en erken
            // TaramaAraligi sonra; durum yazısı "birazdan yeniden taranacak" der). Yine olmazsa sürekli yeniden tarama yapılmaz:
            // Yenile'ye (F5) ya da sonraki açılışa kalır.
            if (_yarimTarama++ == 0)
            {
                Volatile.Write(ref _yenidenTaranacak, true);
            }
        }

        _uyandir.Set();
        Degisti?.Invoke();
    }

    /// <summary>Dizin kaydedildiğinden beri değiştiyse kaydeder. Kapanışta ilk tarama bitmemişse kaldığı yeri kaydeder.</summary>
    public void KaydetGerekirse()
    {
        lock (_kayitKilidi)
        {
            if (!Hazir)
            {
                YarimKaydet();
                return;
            }

            var d = Dizin;
            if (ReferenceEquals(d, _kayitliDizin) && d.Surum == _kayitSurumu && File.Exists(KayitYolu ?? Kayit.Yol))
            {
                return;
            }

            try
            {
                var saat = System.Diagnostics.Stopwatch.StartNew();
                var surum = d.Surum;
                Kayit.Kaydet(d, KayitYolu);
                _kayitliDizin = d;
                _kayitSurumu = surum;
                Gunluk.Yaz("Dizin kaydedildi: " + d.Sayi.ToString(CultureInfo.InvariantCulture) + " öğe, " + saat.ElapsedMilliseconds + " ms");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OutOfMemoryException)
            {
                Gunluk.Hata("Dizin kaydedilemedi", ex);
            }
        }
    }

    /// <summary>
    /// Kapanışta ilk tarama bitmemişse: bulunanlar ve taranmayı bekleyen klasörler kaydedilir; sonraki açılışta bulunanlar hemen aranır,
    /// tarama kaldığı yerden sürer. Yalnızca tarama durmuşken (Dispose bekler); durmadıysa kaydedilmez.
    /// </summary>
    private void YarimKaydet()
    {
        var ilk = _ilkTarama;
        if (!_kaydet || !_kapanis.IsCancellationRequested || ilk?.Gorev is not { IsCompleted: true })
        {
            return;
        }

        try
        {
            var saat = System.Diagnostics.Stopwatch.StartNew();
            var bekleyen = ilk.Yiginlar.Values.SelectMany(y => y.Select(x => x.Ust)).ToArray();
            Kayit.Kaydet(ilk.Dizin, KayitYolu, bekleyen);
            Gunluk.Yaz("Yarım kalan dizin kaydedildi: " + ilk.Dizin.Sayi.ToString(CultureInfo.InvariantCulture) + " öğe, " +
                       bekleyen.Length.ToString(CultureInfo.InvariantCulture) + " klasör taranmayı bekliyor, " + saat.ElapsedMilliseconds + " ms");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OutOfMemoryException)
        {
            Gunluk.Hata("Yarım kalan dizin kaydedilemedi", ex);
        }
    }

    /// <summary>İlk taramanın durumu: dizin, her diskin taranmayı bekleyen klasörleri ve tarama görevi.</summary>
    private sealed class IlkTarama
    {
        public IlkTarama(Dizin dizin, IReadOnlyList<string> diskler)
        {
            Dizin = dizin;
            foreach (var disk in diskler)
            {
                Yiginlar[disk] = new Stack<(int Ust, string Yol, bool Kok)>();
            }
        }

        public Dizin Dizin { get; }

        public Dictionary<string, Stack<(int Ust, string Yol, bool Kok)>> Yiginlar { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Task? Gorev { get; set; }
    }

    // ------------------------------------------------------------------ canlı güncelleme

    private void Izle()
    {
        foreach (var disk in Diskler)
        {
            try
            {
                var w = new FileSystemWatcher(disk.TrimEnd('\\') + "\\")
                {
                    IncludeSubdirectories = true,
                    InternalBufferSize = 64 * 1024,
                    // Öznitelik: dosya ya da klasör gizlenince / gösterilince (aramadaki sistem dosyası süzgeci bunu hemen görsün).
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size | NotifyFilters.LastWrite | NotifyFilters.Attributes,
                };
                w.Created += (_, e) => Bildir(e.FullPath);
                w.Deleted += (_, e) => Bildir(e.FullPath);
                w.Changed += (_, e) => Bildir(e.FullPath);
                w.Renamed += (_, e) =>
                {
                    // Eski yol istenirken .NET Framework, adında Windows'un yasakladığı bir karakter varsa hata verir; bildirim arka plandaki bir
                    // iş parçacığında geldiği için o hata bütün programı kapatırdı.
                    string? eskiYol = null;
                    try
                    {
                        eskiYol = e.OldFullPath;
                    }
                    catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
                    {
                        // Ad değişikliği aynı klasörün içindedir: aşağıda yeni adın bildirimi o klasörü yeniler, eski ad orada dizinden çıkar.
                        Gunluk.Hata("Değişiklik bildirimi (eski ad okunamadı)", ex);
                    }

                    if (eskiYol is not null)
                    {
                        Bildir(eskiYol);
                    }

                    Bildir(e.FullPath);
                };
                var d = disk;
                w.Error += (_, e) =>
                {
                    // Çok fazla değişiklik oldu (Windows'un tamponu taştı): diskler yeniden taranır (en sık iki dakikada bir).
                    Gunluk.Yaz("Değişiklik bildirimi taştı (" + d + "): " + e.GetException()?.Message);
                    Volatile.Write(ref _yenidenTaranacak, true);
                    _uyandir.Set();
                };
                w.EnableRaisingEvents = true;
                _izleyiciler.Add(w);
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or PlatformNotSupportedException)
            {
                Gunluk.Hata("Disk izlenemiyor: " + disk, ex);
            }
        }
    }

    private void Bildir(string yol)
    {
        // Windows'un bildirimi arka plandaki bir iş parçacığında gelir: oradaki beklenmedik bir hata bütün programı kapatırdı. Bildirim
        // işlenemezse diskler (en sık iki dakikada bir) yeniden taranır.
        try
        {
            BildirIc(yol);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Gunluk.Hata("Değişiklik bildirimi işlenemedi: " + yol, ex);
            Volatile.Write(ref _yenidenTaranacak, true);
        }
    }

    private void BildirIc(string yol)
    {
        if (string.IsNullOrEmpty(yol) || _kapanis.IsCancellationRequested)
        {
            return;
        }

        // Programın kendi günlüğü dizinde güncellenmez (günlüğe yazmak yeni bildirim doğurmasın).
        if (_gunluk is not null && yol.StartsWith(_gunluk, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var klasor = Tarayici.Ust(yol); // yasak karakterli adda da (Path.GetDirectoryName hata verirdi)
        if (string.IsNullOrEmpty(klasor))
        {
            return;
        }

        lock (_kilit)
        {
            if (Taraniyor)
            {
                if (_taramadaBekleyen.Count < 200_000)
                {
                    _taramadaBekleyen.Add(klasor!);
                }
                else
                {
                    Volatile.Write(ref _yenidenTaranacak, true);
                }
            }

            if (_bekleyen.Count < 200_000)
            {
                _bekleyen.Add(klasor!);
            }
            else
            {
                Volatile.Write(ref _yenidenTaranacak, true);
            }
        }

        _uyandir.Set();
    }

    private void Isle()
    {
        var liste = new List<Oge>(256);
        while (!_kapanis.IsCancellationRequested)
        {
            _uyandir.WaitOne(2000);
            if (_kapanis.IsCancellationRequested)
            {
                return;
            }

            // Bu iş parçacığındaki beklenmedik bir hata programı kapatırdı: günlüğe yazılır, dizin yeniden taranarak onarılır.
            try
            {
                IsleBirKez(liste);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Gunluk.Hata("Canlı güncelleme", ex);
                Volatile.Write(ref _yenidenTaranacak, true);
            }
        }
    }

    private void IsleBirKez(List<Oge> liste)
    {
        // Bildirimler bir süre birikir (aynı klasör art arda değişebilir).
        Thread.Sleep(400);
        if (_kapanis.IsCancellationRequested)
        {
            return;
        }

        List<string> klasorler;
        lock (_kilit)
        {
            klasorler = _bekleyen.OrderBy(k => k.Length).ToList();
            _bekleyen.Clear();
            if (!Hazir)
            {
                // İlk tarama (ya da yarım kalmış ilk taramanın sürdürülmesi): tarama zaten görür, kalanlar bitince uygulanır.
                klasorler.Clear();
            }

            // Denetim taraması sürerken (elde tam bir dizin varken: açılışta, F5'te) değişiklikler eldeki dizine de hemen uygulanır: eskiden
            // tarama bitene kadar (büyük diskte dakikalar) bekletiliyor, o sırada kaydedilen dosya aramada bulunmuyordu. Tarama yeni dizini
            // ayrı kurar; aynı değişiklikler bitince yeni dizine de uygulanır (_taramadaBekleyen).
        }

        if (GuncellemeBekliyor && !Taraniyor && (!_sonTaramaSaati.IsRunning || _sonTaramaSaati.Elapsed >= TaramaAraligi))
        {
            _ = Task.Run(TaraAsync);
            return;
        }

        var d = Dizin;
        var degisti = false;
        var sirada = new HashSet<string>(klasorler, StringComparer.OrdinalIgnoreCase);
        foreach (var k in klasorler)
        {
            // Program kapanıyorsa kalan klasörler işlenmez (kapanış beklemesin; sonraki açılışta disk zaten denetlenir).
            if (_kapanis.IsCancellationRequested)
            {
                break;
            }

            try
            {
                degisti |= KlasoruYenile(d, k, liste, sirada);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Gunluk.Hata("Klasör güncellenemedi: " + k, ex);
            }
        }

        if (degisti)
        {
            Degisti?.Invoke();
        }
    }

    /// <summary>
    /// Klasörün doğrudan içindekileri Windows'taki hâliyle karşılaştırıp dizini günceller. Değiştiyse true.
    /// <paramref name="sirada"/>: bu turda ayrıca yenilenecek klasörler (onlar burada ikinci kez yenilenmez).
    /// </summary>
    internal static bool KlasoruYenile(Dizin d, string yol, List<Oge> liste, ICollection<string>? sirada = null)
    {
        var i = d.Bul(yol);
        if (i < 0)
        {
            // Bildirim kısa (8.3) adla gelmiş olabilir ("KULLAN~1"): klasör uzun adıyla yenilenir (yoksa yanlış klasör yenilenirdi).
            if (Tarayici.UzunAd(yol) is { } uzun && !string.Equals(uzun, yol, StringComparison.OrdinalIgnoreCase))
            {
                return KlasoruYenile(d, uzun, liste, sirada);
            }

            // Dizinde olmayan (yeni) klasör: en yakın bilinen üst klasör yenilenir (yeni klasör orada eklenir).
            var ust = Tarayici.Ust(yol.TrimEnd('\\'));
            return !string.IsNullOrEmpty(ust) && ust!.Length < yol.Length && KlasoruYenile(d, ust, liste, sirada);
        }

        if (!d.Klasor(i) || (d.Bayrak[i] & Dizin.BayrakBaglanti) != 0)
        {
            return false;
        }

        if (!Tarayici.Listele(yol, liste))
        {
            if (!Directory.Exists(yol) && d.Ust[i] >= 0)
            {
                d.Sil(i);
                return true;
            }

            return false;
        }

        var kok = d.Ust[i] < 0;
        // Ad birebir karşılaştırılır: harfi değişen ad (eskisi silinir, yenisi eklenir) ve büyük / küçük harfe duyarlı klasörde yan yana
        // duran "a.txt" ile "A.txt" doğru eşleşir (harf gözetmeden eşleşince her değişiklikte bir kopya daha ekleniyordu).
        var eski = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var c in d.CocuklariAl(i))
        {
            if (!d.Silindi(c))
            {
                eski[d.Ad(c)] = c;
            }
        }

        var degisti = false;
        List<string>? icineBakilacak = null;
        foreach (var o in liste)
        {
            if (kok && o.Klasor && Tarayici.Atlanir(o.Ad))
            {
                continue;
            }

            // Aynı adlı öğe, aynı türdeyse ve bağlantı olup olmadığı da aynıysa aynı öğedir. Bağlantıya (junction) dönüşen klasör ya da
            // gerçek klasöre dönüşen bağlantı aynı öğe sayılmaz (eskisi silinir, yenisi eklenir): yoksa dizindeki "bağlantı" işareti eski
            // kalır, bağlantının içi gerçek klasör gibi listelenip başka bir yerin (başka bir diskin de) dosyaları dizine girerdi.
            if (eski.TryGetValue(o.Ad, out var c) && d.Klasor(c) == o.Klasor && d.Ad(c) == o.Ad && ((d.Bayrak[c] & Dizin.BayrakBaglanti) != 0) == o.Baglanti)
            {
                eski.Remove(o.Ad);
                if (d.Zaman[c] != o.Zaman || (!o.Klasor && d.Boyut[c] != o.Boyut))
                {
                    // Klasörün değişme zamanı farklıysa içindekiler değişmiştir. Çoğunlukla içindeki değişikliğin kendi bildirimi de gelir
                    // (klasör sırada); gelmediyse klasörün yerine aynı adla başka bir klasör konmuş olabilir (adı değiştirilip yenisi
                    // oluşturuldu, iki klasörün adı değiş tokuş edildi: bildirim yalnızca üst klasör için gelir). İçine de bakılır: yoksa eski
                    // klasörün içindekiler dizinde kalır (aramada iki yerde görünür, klasör boyutu yanlış olur).
                    if (o.Klasor && !o.Baglanti && d.Zaman[c] != o.Zaman)
                    {
                        (icineBakilacak ??= new List<string>()).Add(yol.TrimEnd('\\') + "\\" + o.Ad);
                    }

                    d.Guncelle(c, o.Boyut, o.Zaman);
                    degisti = true;
                }

                // Gizlendi ya da gösterildi (aramadaki sistem dosyası süzgeci bu işarete bakar); bulut dosyası indirildi ya da yeri açıldı
                // (klasör boyutları diskte kaplanan yerdir).
                var yeniBayrak = Dizin.BayrakOzellikten(o.Klasor, o.Ozellik);
                foreach (var b in new[] { Dizin.BayrakGizli, Dizin.BayrakBulut })
                {
                    var acik = (yeniBayrak & b) != 0;
                    if (acik != ((d.Bayrak[c] & b) != 0))
                    {
                        d.BayrakGuncelle(c, b, acik);
                        degisti = true;
                    }
                }

                continue;
            }

            if (eski.TryGetValue(o.Ad, out var c2))
            {
                // Aynı ad, farklı tür ya da harf değişikliği: eskisi silinir, yenisi eklenir.
                d.Sil(c2);
                eski.Remove(o.Ad);
            }

            var yeni = d.Ekle(i, o.Ad, o.Klasor, o.Boyut, o.Zaman, o.Ozellik);
            if (o.Klasor && !o.Baglanti)
            {
                Tarayici.KlasoruTara(d, yeni, yol.TrimEnd('\\') + "\\" + o.Ad, false, null, CancellationToken.None);
            }

            degisti = true;
        }

        if (eski.Count > 0)
        {
            // Windows'ta artık olmayanlar bir kerede silinir (çok dosya birden silinince de hızlı).
            d.Sil(i, eski.Values);
            degisti = true;
        }

        if (icineBakilacak is not null)
        {
            // Liste artık kullanılmıyor (döngü bitti): alt klasörler aynı listeyle yenilenir.
            foreach (var alt in icineBakilacak)
            {
                if (sirada is null || !sirada.Contains(alt))
                {
                    degisti |= KlasoruYenile(d, alt, liste, sirada);
                }
            }
        }

        return degisti;
    }

    public void Dispose()
    {
        // İkinci kez çağrılırsa (program kapanırken "using" da çağırır) yeniden beklenmez.
        if (Interlocked.Exchange(ref _kapandi, 1) != 0)
        {
            return;
        }

        _kapanis.Cancel();
        _uyandir.Set();
        foreach (var w in _izleyiciler)
        {
            try
            {
                w.EnableRaisingEvents = false;
                w.Dispose();
            }
            catch (ObjectDisposedException)
            {
            }
        }

        _izleyiciler.Clear();
        _isleyici?.Join(3000);

        // İlk tarama sürüyorsa durması beklenir (kaldığı yer kaydedilebilsin; her klasörden önce bakıldığı için kısa sürer).
        if (_ilkTarama?.Gorev is { } gorev)
        {
            try
            {
                gorev.Wait(5000);
            }
            catch (AggregateException)
            {
                // iptal edildi
            }
        }
    }
}
