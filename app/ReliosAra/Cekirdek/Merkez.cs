namespace ReliosAra.Cekirdek;

/// <summary>
/// Dizinin yöneticisi: açılışta kayıttan yükler (hemen aranabilsin), arkada diskleri baştan tarar ve yenisiyle değiştirir; program
/// açıkken Windows'un değişiklik bildirimleriyle (klasör izleme) dizini güncel tutar. Program kapanınca hiçbir şey çalışmaz.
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
    private bool _toplamlarEski;
    private bool _yenidenTaranacak;
    private bool _kaydet = true;
    private string? _gunluk;

    public Merkez(IReadOnlyList<string>? diskler = null)
    {
        Diskler = diskler ?? Tarayici.Diskler();
    }

    public IReadOnlyList<string> Diskler { get; }

    public Dizin Dizin => Volatile.Read(ref _dizin);

    /// <summary>Kayıtlı dizin okunuyor (açılışın ilk saniyeleri).</summary>
    public bool Yukleniyor { get; private set; }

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
        Izle();
        _isleyici = new Thread(Isle) { IsBackground = true, Name = "Relios Ara güncelleme", Priority = ThreadPriority.BelowNormal };
        _isleyici.Start();
        return Task.Run(async () =>
        {
            if (kayittanYukle)
            {
                try
                {
                    var saat = System.Diagnostics.Stopwatch.StartNew();
                    var kayitli = Kayit.Oku();
                    if (kayitli is { Sayi: > 0 })
                    {
                        lock (_kilit)
                        {
                            if (!Hazir)
                            {
                                Volatile.Write(ref _dizin, kayitli);
                                _kayitliDizin = kayitli;
                                _kayitSurumu = kayitli.Surum;
                                Hazir = true;
                            }
                        }

                        Gunluk.Yaz("Dizin kayıttan yüklendi: " + kayitli.Sayi.ToString(CultureInfo.InvariantCulture) + " öğe, " + saat.ElapsedMilliseconds + " ms");
                    }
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

    /// <summary>Diskleri baştan tarar; bitince dizin yenisiyle değişir.</summary>
    public async Task TaraAsync()
    {
        lock (_kilit)
        {
            if (Taraniyor || _kapanis.IsCancellationRequested)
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
        try
        {
            var yeni = new Dizin(Math.Max(1 << 16, eski.Sayi + eski.Sayi / 8), Math.Max(1 << 20, eski.HavuzSayi + eski.HavuzSayi / 8));
            if (!Hazir)
            {
                // İlk tarama (kayıtlı dizin yok): bulunanlar hemen aranabilsin diye taranan dizin baştan gösterilir.
                Volatile.Write(ref _dizin, yeni);
                Degisti?.Invoke();
            }
            await Task.WhenAll(Diskler.Select(disk => Task.Run(() =>
            {
                // Tarama arkada, düşük öncelikle (pencere ve öbür programlar yavaşlamasın).
                var oncelik = Thread.CurrentThread.Priority;
                Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;
                try
                {
                    Tarayici.DiskiTara(yeni, disk, n => Interlocked.Add(ref _taranan, n), _kapanis.Token);
                }
                catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
                {
                    // Bir diskin beklenmedik hatası öbür disklerin taranmasını durdurmaz.
                    Gunluk.Hata("Disk taranamadı: " + disk, ex);
                }
                finally
                {
                    Thread.CurrentThread.Priority = oncelik;
                }
            }))).ConfigureAwait(false);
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
                _sonTaramaSaati.Restart();
            }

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
            lock (_kilit)
            {
                Taraniyor = false;
                _sonTaramaSaati.Restart();
            }

            Degisti?.Invoke();
        }
    }

    /// <summary>Dizin kaydedildiğinden beri değiştiyse kaydeder.</summary>
    public void KaydetGerekirse()
    {
        lock (_kayitKilidi)
        {
            var d = Dizin;
            if (!Hazir || (ReferenceEquals(d, _kayitliDizin) && d.Surum == _kayitSurumu && File.Exists(Kayit.Yol)))
            {
                return;
            }

            try
            {
                var saat = System.Diagnostics.Stopwatch.StartNew();
                var surum = d.Surum;
                Kayit.Kaydet(d);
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
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size | NotifyFilters.LastWrite,
                };
                w.Created += (_, e) => Bildir(e.FullPath);
                w.Deleted += (_, e) => Bildir(e.FullPath);
                w.Changed += (_, e) => Bildir(e.FullPath);
                w.Renamed += (_, e) =>
                {
                    Bildir(e.OldFullPath);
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

        var klasor = Path.GetDirectoryName(yol);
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
        List<string> klasorler;
        lock (_kilit)
        {
            klasorler = _bekleyen.OrderBy(k => k.Length).ToList();
            _bekleyen.Clear();
            if (Taraniyor || !Hazir)
            {
                // Tarama bitince yeni dizine uygulanır (ya da tarama zaten görür).
                klasorler.Clear();
            }
        }

        if (GuncellemeBekliyor && !Taraniyor && (!_sonTaramaSaati.IsRunning || _sonTaramaSaati.Elapsed >= TaramaAraligi))
        {
            _ = Task.Run(TaraAsync);
            return;
        }

        var d = Dizin;
        var degisti = false;
        foreach (var k in klasorler)
        {
            try
            {
                degisti |= KlasoruYenile(d, k, liste);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Gunluk.Hata("Klasör güncellenemedi: " + k, ex);
            }
        }

        if (degisti)
        {
            _toplamlarEski = true;
            Degisti?.Invoke();
        }
    }

    /// <summary>Klasör boyutları canlı güncellemelerden sonra yeniden hesaplanır (yer kaplayanlar gösterilirken).</summary>
    public void ToplamlariGuncelle()
    {
        if (_toplamlarEski)
        {
            _toplamlarEski = false;
            Dizin.ToplamlariHesapla();
        }
    }

    /// <summary>Klasörün doğrudan içindekileri Windows'taki hâliyle karşılaştırıp dizini günceller. Değiştiyse true.</summary>
    internal static bool KlasoruYenile(Dizin d, string yol, List<Oge> liste)
    {
        var i = d.Bul(yol);
        if (i < 0)
        {
            // Dizinde olmayan (yeni) klasör: en yakın bilinen üst klasör yenilenir (yeni klasör orada eklenir).
            var ust = Path.GetDirectoryName(yol.TrimEnd('\\'));
            return !string.IsNullOrEmpty(ust) && ust!.Length < yol.Length && KlasoruYenile(d, ust, liste);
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
        var eski = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in d.CocuklariAl(i))
        {
            if (!d.Silindi(c))
            {
                eski[d.Ad(c)] = c;
            }
        }

        var degisti = false;
        foreach (var o in liste)
        {
            if (kok && o.Klasor && Tarayici.Atlanir(o.Ad))
            {
                continue;
            }

            if (eski.TryGetValue(o.Ad, out var c) && d.Klasor(c) == o.Klasor && d.Ad(c) == o.Ad)
            {
                eski.Remove(o.Ad);
                if (d.Zaman[c] != o.Zaman || (!o.Klasor && d.Boyut[c] != o.Boyut))
                {
                    d.Guncelle(c, o.Boyut, o.Zaman);
                    degisti = true;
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

        foreach (var c in eski.Values)
        {
            d.Sil(c);
            degisti = true;
        }

        return degisti;
    }

    public void Dispose()
    {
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
    }
}
