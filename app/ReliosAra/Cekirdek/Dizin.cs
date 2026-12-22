namespace ReliosAra.Cekirdek;

/// <summary>
/// Arama sorgusu: kelimelerin hepsi adda geçmeli (sırası önemsiz); tırnak içi aynen ("yıllık rapor"); kelimede "*" araya her şey girebilir
/// (parçalar sırayla), "?" tek karakter; uzantılardan biri (".jpg .png"); "\" içeren kelime klasör ipucu ("downloads\*.mp4": klasör ipucu
/// ve ad kalıbı); tür süzgeci isteğe bağlı.
/// </summary>
internal sealed class Sorgu
{
    public Sorgu(string metin, byte tur = 255, bool klasorler = true, bool dosyalar = true)
    {
        Metin = metin;
        var kelimeler = new List<char[]>();
        var uzantilar = new List<char[]>();
        var yollar = new List<string>();
        foreach (var (ham, tirnakli) in Parcala(metin))
        {
            var k = Katlama.Kat(ham).Replace('/', '\\');
            var aynen = tirnakli;
            var bolu = k.LastIndexOf('\\');
            if (bolu >= 0)
            {
                // Klasör ipucu ("downloads\", "projeler\relios"): öğenin tam yolunda geçmeli. Son "\"den sonrası jokerli bir ad kalıbıysa
                // ("downloads\*.mp4", "projeler\rapor*") ipucu yalnızca klasör kısmıdır; kalıp her zamanki gibi adda / uzantıda aranır
                // (eskiden bütünü yolda aynen aranıyor, hiçbir şey bulunmuyordu). Tırnak içindeyse de ("C:\Program Files\*.exe": tırnak
                // klasör adındaki boşluk içindir; gerçek bir adda "*" ya da "?" olamaz).
                var kalip = k.Substring(bolu + 1);
                var kalipli = kalip.IndexOf('*') >= 0 || kalip.IndexOf('?') >= 0;
                var ipucu = kalipli ? k.Substring(0, bolu + 1) : k;
                while (ipucu.IndexOf("\\\\", StringComparison.Ordinal) >= 0)
                {
                    ipucu = ipucu.Replace("\\\\", "\\");
                }

                if (ipucu != "\\")
                {
                    yollar.Add(ipucu.Trim('*'));
                }

                if (!kalipli)
                {
                    continue;
                }

                k = kalip;
                aynen = false;
            }

            // ".pdf" ya da "*.pdf": uzantı (birden çok yazılırsa herhangi biri). "*.*" her şeye uyar: süzgeç değildir.
            var uzanti = aynen ? null : k.StartsWith("*.", StringComparison.Ordinal) ? k.Substring(1) : k.StartsWith(".", StringComparison.Ordinal) ? k : null;
            if (uzanti is not null)
            {
                var govde = uzanti.Substring(1);
                if (govde.Trim('*').Length == 0)
                {
                    continue;
                }

                if (govde.IndexOf('.') < 0 && govde.IndexOf('*') < 0)
                {
                    uzantilar.Add(uzanti.ToCharArray());
                    continue;
                }
            }

            // Kelime: adın herhangi bir yerinde (baştaki ve sondaki "*" bu yüzden anlamsız; art arda "*" bir sayılır).
            var w = k.Trim('*');
            while (w.IndexOf("**", StringComparison.Ordinal) >= 0)
            {
                w = w.Replace("**", "*");
            }

            if (w.Length > 0)
            {
                kelimeler.Add(w.ToCharArray());
            }
        }

        Kelimeler = kelimeler.ToArray();
        Jokerli = Kelimeler.Select(w => Array.IndexOf(w, '*') >= 0 || Array.IndexOf(w, '?') >= 0).ToArray();
        Uzantilar = uzantilar.ToArray();
        Yollar = yollar.Where(y => y.Length > 0).Distinct(StringComparer.Ordinal).ToArray();
        Tur = tur;
        Klasorler = klasorler;
        Dosyalar = dosyalar;
    }

    public string Metin { get; }

    public char[][] Kelimeler { get; }

    /// <summary>Kelimede "*" ya da "?" var mı (yoksa hızlı yol).</summary>
    public bool[] Jokerli { get; }

    public char[][] Uzantilar { get; }

    /// <summary>Bu andan (FILETIME, UTC) önce değişenler gösterilmez; 0: tarihe bakılmaz.</summary>
    public long EnEskiZaman { get; set; }

    /// <summary>
    /// Bundan küçük dosyalar gösterilmez; klasörler yalnızca tür "Klasör" iken, kapladıkları yer (içindekilerin toplamı) bundan küçük
    /// değilse gösterilir. 0: boyuta bakılmaz.
    /// </summary>
    public long EnAzBoyut { get; set; }

    /// <summary>Ters bölü içeren kelimeler (katlanmış): öğenin tam yolunda geçmeli (klasörde sonuna "\" eklenir).</summary>
    public string[] Yollar { get; }

    /// <summary>255: hepsi; yoksa Turler sabiti.</summary>
    public byte Tur { get; }

    public bool Klasorler { get; }

    public bool Dosyalar { get; }

    public bool Bos => Kelimeler.Length == 0 && Uzantilar.Length == 0 && Yollar.Length == 0;

    /// <summary>Sorguyu boşluklardan böler; tırnak içi (boşluklarıyla birlikte) tek parçadır. Kapanmayan tırnak sona kadar sürer.</summary>
    private static IEnumerable<(string Parca, bool Tirnakli)> Parcala(string metin)
    {
        var sb = new StringBuilder();
        var tirnakta = false;
        var tirnakli = false;
        foreach (var c in metin)
        {
            if (c is '"' or '“' or '”' or '„')
            {
                tirnakta = !tirnakta;
                tirnakli = true;
                continue;
            }

            if (!tirnakta && c is ' ' or '\t')
            {
                if (sb.Length > 0)
                {
                    yield return (sb.ToString(), tirnakli);
                }

                sb.Clear();
                tirnakli = false;
                continue;
            }

            sb.Append(c);
        }

        if (sb.Length > 0)
        {
            yield return (sb.ToString(), tirnakli);
        }
    }
}

/// <summary>
/// Bütün yerel disklerin dosya ve klasör dizini (bellekte, sıkı dizilerde). Bir öğe: üst klasör, ad, boyut, değiştirilme zamanı,
/// tür ve bayraklar. Çocuklar her zaman üst klasörlerinden sonra eklenir (klasör boyutları bu sırayla toplanır).
/// Yazanlar sırayla yazar (kilit); aramalar kilitsiz okur (diziler büyürken eskisi tutarlı kalır, yenisi yayımlanmadan önce doldurulur).
/// </summary>
internal sealed class Dizin
{
    public const byte BayrakKlasor = 1;
    public const byte BayrakSilindi = 2;
    public const byte BayrakBaglanti = 4;
    public const byte BayrakGizli = 8;

    /// <summary>
    /// Dosya yalnızca bulutta (OneDrive ve benzerleri: "çevrimiçi" dosya; açılınca indirilir): diskte yer kaplamaz. Klasör boyutlarına
    /// (diskte kapladığı yer) katılmaz, "Yer kaplayanlar"da dosya olarak listelenmez.
    /// </summary>
    public const byte BayrakBulut = 16;

    /// <summary>Windows'un "yalnızca bulutta / çevrimdışı" öznitelikleri: OFFLINE, RECALL_ON_OPEN, RECALL_ON_DATA_ACCESS.</summary>
    public const uint BulutOzellikleri = 0x1000 | 0x40000 | 0x400000;
    private readonly object _yaz = new();
    private int _sayi;
    private long _surum;
    private long _toplamSurumu = -1;

    public Dizin(int kapasite = 1 << 16, int havuzKapasitesi = 0)
    {
        kapasite = Math.Max(16, kapasite);
        Ust = new int[kapasite];
        AdBas = new int[kapasite];
        AdUzun = new ushort[kapasite];
        Boyut = new long[kapasite];
        Toplam = new long[kapasite];
        Zaman = new long[kapasite];
        Bayrak = new byte[kapasite];
        Tur = new byte[kapasite];
        Cocuklar = new List<int>?[kapasite];
        var h = havuzKapasitesi > 0 ? havuzKapasitesi : kapasite * 16;
        Havuz = new char[h];
        KatHavuz = new char[h];
    }

    public int Sayi => Volatile.Read(ref _sayi);

    public int[] Ust { get; private set; }

    public int[] AdBas { get; private set; }

    public ushort[] AdUzun { get; private set; }

    /// <summary>Dosyanın boyutu (klasörde 0).</summary>
    public long[] Boyut { get; private set; }

    /// <summary>Klasörde içindekilerin toplamı (ToplamlariHesapla ile), dosyada kendi boyutu.</summary>
    public long[] Toplam { get; private set; }

    /// <summary>Son değiştirilme (UTC, FILETIME).</summary>
    public long[] Zaman { get; private set; }

    public byte[] Bayrak { get; private set; }

    public byte[] Tur { get; private set; }

    public List<int>?[] Cocuklar { get; private set; }

    public char[] Havuz { get; private set; }

    public char[] KatHavuz { get; private set; }

    public int HavuzSayi { get; private set; }

    public List<int> Kokler { get; } = new();

    /// <summary>Her değişiklikte artar (pencere yeniler).</summary>
    public long Surum => Interlocked.Read(ref _surum);

    /// <summary>Silinmemiş öğe sayısı (ToplamlariHesapla günceller).</summary>
    public int Canli { get; private set; }

    public DateTime OlusturmaUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Katlanmış ad (büyük / küçük harf ve Türkçe harf farkı gözetilmeden karşılaştırmak için).</summary>
    internal string KatAd(int i)
    {
        var kat = KatHavuz;
        return new string(kat, AdBas[i], AdUzun[i]);
    }

    /// <summary>Kayıttan okunan yarım dizinde (ilk tarama bitmeden kapatılmış) taranmayı bekleyen klasörler; tamam dizinde null.</summary>
    internal int[]? Bekleyen { get; set; }

    /// <summary>Kayıttan okunurken alınmayan disk sayısı: kayıtta olup artık aranmayan diskler (önceki sürüm bütün diskleri kaydediyordu).</summary>
    internal int KayittaAtilan { get; set; }

    /// <summary>Kökler (kopya; yazanla aynı kilitte alınır: liste, kök eklenirken okunmasın).</summary>
    public int[] KokleriAl()
    {
        lock (_yaz)
        {
            return Kokler.ToArray();
        }
    }

    public bool Klasor(int i) => (Bayrak[i] & BayrakKlasor) != 0;

    public bool Silindi(int i) => (Bayrak[i] & BayrakSilindi) != 0;

    public string Ad(int i) => new(Havuz, AdBas[i], AdUzun[i]);

    /// <summary>Yazanlarla aynı kilitte çalıştırır (kayıt sırasında dizin değişmesin).</summary>
    public void Kilitli(Action is_)
    {
        lock (_yaz)
        {
            is_();
        }
    }

    /// <summary>Tam yol ("C:\Kullanıcılar\..."); kökte "C:\".</summary>
    public string Yol(int i)
    {
        var parcalar = new List<int>(16);
        for (var k = i; k >= 0 && parcalar.Count < 1024; k = Ust[k])
        {
            parcalar.Add(k);
        }

        var sb = new StringBuilder(128);
        for (var p = parcalar.Count - 1; p >= 0; p--)
        {
            var k = parcalar[p];
            sb.Append(Havuz, AdBas[k], AdUzun[k]);
            if ((p > 0 || Ust[k] < 0) && (sb.Length == 0 || sb[sb.Length - 1] != '\\'))
            {
                sb.Append('\\');
            }
        }

        return sb.ToString();
    }

    /// <summary>Üst klasörün yolu ("C:\Kullanıcılar"; kökün kendisinde boş).</summary>
    public string KlasorYolu(int i)
    {
        var u = Ust[i];
        return u < 0 ? "" : Yol(u);
    }

    public static byte BayrakOzellikten(bool klasor, uint ozellik)
    {
        var b = klasor ? BayrakKlasor : (byte)0;
        if ((ozellik & 0x400) != 0)
        {
            b |= BayrakBaglanti;
        }

        if ((ozellik & 0x6) != 0)
        {
            b |= BayrakGizli; // gizli ya da sistem
        }

        if (!klasor && (ozellik & BulutOzellikleri) != 0)
        {
            b |= BayrakBulut;
        }

        return b;
    }

    public int Ekle(int ust, string ad, bool klasor, long boyut, long zaman, uint ozellik)
    {
        lock (_yaz)
        {
            var uz = Math.Min(ad.Length, ushort.MaxValue);
            var i = Yer(uz);
            ad.CopyTo(0, Havuz, HavuzSayi, uz);
            return Tamamla(i, ust, uz, boyut, zaman, BayrakOzellikten(klasor, ozellik));
        }
    }

    /// <summary>Ad bir karakter dizisinden (kayıttan yüklerken; bellek ayırmadan).</summary>
    public int Ekle(int ust, char[] kaynak, int bas, int uzun, long boyut, long zaman, byte bayrak)
    {
        lock (_yaz)
        {
            var uz = Math.Min(uzun, ushort.MaxValue);
            var i = Yer(uz);
            Array.Copy(kaynak, bas, Havuz, HavuzSayi, uz);
            return Tamamla(i, ust, uz, boyut, zaman, (byte)(bayrak & (BayrakKlasor | BayrakBaglanti | BayrakGizli | BayrakBulut)));
        }
    }

    private int Yer(int uz)
    {
        var i = _sayi;
        if (i >= Ust.Length)
        {
            Buyut(Ust.Length * 2);
        }

        if (HavuzSayi + uz > Havuz.Length)
        {
            var yeni = Math.Max(Havuz.Length + Havuz.Length / 2, HavuzSayi + uz + 4096);
            var h = new char[yeni];
            Array.Copy(Havuz, h, HavuzSayi);
            var kh = new char[yeni];
            Array.Copy(KatHavuz, kh, HavuzSayi);
            KatHavuz = kh;
            Havuz = h;
        }

        return i;
    }

    private int Tamamla(int i, int ust, int uz, long boyut, long zaman, byte bayrak)
    {
        Katlama.Kat(Havuz, HavuzSayi, uz, KatHavuz, HavuzSayi);
        var klasor = (bayrak & BayrakKlasor) != 0;
        Ust[i] = ust;
        AdBas[i] = HavuzSayi;
        AdUzun[i] = (ushort)uz;
        Boyut[i] = klasor ? 0 : boyut;
        Toplam[i] = klasor ? 0 : boyut;
        Zaman[i] = zaman;
        Bayrak[i] = bayrak;
        Tur[i] = klasor ? Turler.Klasor : Turler.Bul(KatHavuz, HavuzSayi, uz);
        HavuzSayi += uz;
        if (ust >= 0)
        {
            (Cocuklar[ust] ??= new List<int>(4)).Add(i);
        }
        else
        {
            Kokler.Add(i);
        }

        Volatile.Write(ref _sayi, i + 1);
        Interlocked.Increment(ref _surum);
        return i;
    }

    private void Buyut(int yeni)
    {
        int[] Kopya(int[] a)
        {
            var b = new int[yeni];
            Array.Copy(a, b, _sayi);
            return b;
        }

        long[] KopyaL(long[] a)
        {
            var b = new long[yeni];
            Array.Copy(a, b, _sayi);
            return b;
        }

        byte[] KopyaB(byte[] a)
        {
            var b = new byte[yeni];
            Array.Copy(a, b, _sayi);
            return b;
        }

        var uz = new ushort[yeni];
        Array.Copy(AdUzun, uz, _sayi);
        var c = new List<int>?[yeni];
        Array.Copy(Cocuklar, c, _sayi);
        // Önce yeni diziler hazırlanır, sonra yayımlanır (okuyanlar eski ya da yeni tutarlı diziyi görür).
        var ust = Kopya(Ust);
        var adBas = Kopya(AdBas);
        var boyut = KopyaL(Boyut);
        var toplam = KopyaL(Toplam);
        var zaman = KopyaL(Zaman);
        var bayrak = KopyaB(Bayrak);
        var tur = KopyaB(Tur);
        AdBas = adBas;
        AdUzun = uz;
        Boyut = boyut;
        Toplam = toplam;
        Zaman = zaman;
        Bayrak = bayrak;
        Tur = tur;
        Cocuklar = c;
        Ust = ust;
    }

    /// <summary>Tarama bitince fazla ayrılmış yer bırakılır (diziler tam boyuta iner; okuyanlar eski dizileri tutarlı görür).</summary>
    public void Sikistir()
    {
        lock (_yaz)
        {
            var hedef = _sayi + Math.Max(1024, _sayi / 64);
            if (Ust.Length > hedef + hedef / 8)
            {
                Buyut(hedef);
            }

            var havuzHedef = HavuzSayi + Math.Max(65536, HavuzSayi / 64);
            if (Havuz.Length > havuzHedef + havuzHedef / 8)
            {
                var h = new char[havuzHedef];
                Array.Copy(Havuz, h, HavuzSayi);
                var kh = new char[havuzHedef];
                Array.Copy(KatHavuz, kh, HavuzSayi);
                KatHavuz = kh;
                Havuz = h;
            }

            for (var i = 0; i < _sayi; i++)
            {
                if (Cocuklar[i] is { } c && c.Capacity > c.Count + 8)
                {
                    c.TrimExcess();
                }
            }
        }
    }

    public void Guncelle(int i, long boyut, long zaman)
    {
        lock (_yaz)
        {
            if (!Klasor(i))
            {
                Boyut[i] = boyut;
                Toplam[i] = boyut;
            }

            Zaman[i] = zaman;
            Interlocked.Increment(ref _surum);
        }
    }

    /// <summary>Öğenin gizli (gizli ya da sistem) işaretini Windows'taki hâline getirir (program açıkken gizlendi ya da gösterildi).</summary>
    public void GizliGuncelle(int i, bool gizli) => BayrakGuncelle(i, BayrakGizli, gizli);

    /// <summary>Gizli ya da "yalnızca bulutta" işaretini günceller (dosya gizlendi / gösterildi, bulut dosyası indirildi / yer açıldı).</summary>
    public void BayrakGuncelle(int i, byte bayrak, bool var)
    {
        lock (_yaz)
        {
            Bayrak[i] = var ? (byte)(Bayrak[i] | bayrak) : (byte)(Bayrak[i] & ~bayrak);
            Interlocked.Increment(ref _surum);
        }
    }

    /// <summary>Öğenin diskte kapladığı yer: klasörde içindekilerin toplamı, yalnızca bulutta duran dosyada 0, öbür dosyada boyutu.</summary>
    public long Kapladigi(int i) =>
        (Bayrak[i] & BayrakKlasor) != 0 ? Toplam[i] : (Bayrak[i] & BayrakBulut) != 0 ? 0 : Boyut[i];

    /// <summary>Öğeyi (klasörse içindekilerle birlikte) silinmiş işaretler.</summary>
    public void Sil(int i)
    {
        lock (_yaz)
        {
            Isaretle(i, new Stack<int>());
            var u = Ust[i];
            if (u >= 0)
            {
                Cocuklar[u]?.Remove(i);
            }

            Interlocked.Increment(ref _surum);
        }
    }

    /// <summary>
    /// Bir klasörün birden çok çocuğunu (klasörse içindekilerle birlikte) silinmiş işaretler; klasörün listesi bir kez süzülür. Tek tek silmek
    /// her biri için listeyi baştan taradığından, on binlerce dosyalık klasörde saniyeler sürüyordu.
    /// </summary>
    public void Sil(int ust, IEnumerable<int> cocuklar)
    {
        lock (_yaz)
        {
            var yigin = new Stack<int>();
            foreach (var i in cocuklar)
            {
                Isaretle(i, yigin);
            }

            if (ust >= 0)
            {
                Cocuklar[ust]?.RemoveAll(x => (Bayrak[x] & BayrakSilindi) != 0);
            }

            Interlocked.Increment(ref _surum);
        }
    }

    /// <summary>Öğeyi ve içindekileri silinmiş işaretler (yazma kilidinde çağrılır; üst klasörün listesine dokunmaz).</summary>
    private void Isaretle(int i, Stack<int> yigin)
    {
        yigin.Push(i);
        while (yigin.Count > 0)
        {
            var k = yigin.Pop();
            Bayrak[k] |= BayrakSilindi;
            if (Cocuklar[k] is { } c)
            {
                foreach (var x in c)
                {
                    yigin.Push(x);
                }

                Cocuklar[k] = null;
            }
        }
    }

    /// <summary>Klasörün çocukları (kopya; yazanla aynı kilitte alınır).</summary>
    public int[] CocuklariAl(int i)
    {
        lock (_yaz)
        {
            return Cocuklar[i]?.ToArray() ?? Array.Empty<int>();
        }
    }

    /// <summary>Klasör boyutlarını (içindekilerin toplamı) hesaplar. Çocuklar üstlerinden sonra geldiği için tek geçiş yeter.</summary>
    public void ToplamlariHesapla()
    {
        lock (_yaz)
        {
            var n = _sayi;
            var canli = 0;
            var toplam = new long[Toplam.Length];
            for (var i = n - 1; i >= 0; i--)
            {
                if ((Bayrak[i] & BayrakSilindi) != 0)
                {
                    continue;
                }

                canli++;
                if ((Bayrak[i] & (BayrakKlasor | BayrakBulut)) == 0)
                {
                    // Yalnızca bulutta duran dosya diskte yer kaplamaz: klasör boyutu diskte kaplanan yerdir (Gezgin'deki "diskteki boyut").
                    toplam[i] = Boyut[i];
                }

                var u = Ust[i];
                if (u >= 0)
                {
                    toplam[u] += toplam[i];
                }
            }

            // Hesap ayrı dizide yapılıp bir kerede yayımlanır (o sırada okuyan yarım toplam görmez).
            Toplam = toplam;
            Canli = canli;
            _toplamSurumu = Surum;
        }
    }

    /// <summary>
    /// Klasör boyutları ve öğe sayısı son hesaplandığından beri dizin değiştiyse (canlı güncelleme) yeniden hesaplar; değişmediyse hiçbir şey
    /// yapmaz. Değişiklikler de bu kilitte yapıldığı için arada kaçan değişiklik olmaz; aynı anda çağıranlar sırayla geçer.
    /// </summary>
    public void ToplamlariGuncelle()
    {
        lock (_yaz)
        {
            if (_toplamSurumu != Surum)
            {
                ToplamlariHesapla();
            }
        }
    }

    /// <summary>Yolu verilen öğe (büyük / küçük harf gözetmeden); yoksa -1. Kökler disk ("C:") ya da klasör yolu olabilir.</summary>
    public int Bul(string yol)
    {
        if (string.IsNullOrEmpty(yol))
        {
            return -1;
        }

        yol = yol.TrimEnd('\\');
        int k = -1, kokUzun = -1;
        foreach (var r in KokleriAl())
        {
            if (Silindi(r))
            {
                continue;
            }

            var ad = Ad(r).TrimEnd('\\');
            if (ad.Length > kokUzun && yol.Length >= ad.Length && string.Compare(yol, 0, ad, 0, ad.Length, StringComparison.OrdinalIgnoreCase) == 0 &&
                (yol.Length == ad.Length || yol[ad.Length] == '\\'))
            {
                k = r;
                kokUzun = ad.Length;
            }
        }

        if (k < 0)
        {
            return -1;
        }

        foreach (var parca in yol.Substring(kokUzun).Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries))
        {
            // Harf farkı gözetilmeden ilk uyan öğe; birebir aynı adlısı varsa o. Büyük / küçük harfe duyarlı klasörde "Build" ile "build"
            // yan yana durabilir: yol hangisini söylüyorsa o bulunur (eskiden hep ilki bulunuyordu).
            var bulundu = -1;
            foreach (var x in CocuklariAl(k))
            {
                if (!AdEsit(x, parca) || Silindi(x))
                {
                    continue;
                }

                if (bulundu < 0)
                {
                    bulundu = x;
                }

                if (AdBirebir(x, parca))
                {
                    bulundu = x;
                    break;
                }
            }

            if (bulundu < 0)
            {
                return -1;
            }

            k = bulundu;
        }

        return k;
    }

    /// <summary>Öğenin adı verilen adla harfi harfine aynı mı.</summary>
    private bool AdBirebir(int i, string ad)
    {
        if (AdUzun[i] != ad.Length)
        {
            return false;
        }

        var h = Havuz;
        var bas = AdBas[i];
        for (var j = 0; j < ad.Length; j++)
        {
            if (h[bas + j] != ad[j])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Öğenin adı verilen adla aynı mı (Windows gibi büyük / küçük harf gözetmeden).</summary>
    public bool AdEsit(int i, string ad)
    {
        if (AdUzun[i] != ad.Length)
        {
            return false;
        }

        var h = Havuz;
        var bas = AdBas[i];
        for (var j = 0; j < ad.Length; j++)
        {
            var a = h[bas + j];
            var b = ad[j];
            if (a != b && char.ToUpperInvariant(a) != char.ToUpperInvariant(b))
            {
                return false;
            }
        }

        return true;
    }

    // ------------------------------------------------------------------ arama

    /// <summary>Sorguya uyan öğeler (sırasız). Çok çekirdekte parçalara bölünerek taranır.</summary>
    public int[] Ara(Sorgu q, CancellationToken iptal)
    {
        var n = Sayi;
        var bayrak = Bayrak;
        var tur = Tur;
        var adBas = AdBas;
        var adUzun = AdUzun;
        var ust = Ust;
        var kat = KatHavuz;
        var boyut = Boyut;
        var zaman = Zaman;
        var toplam = Toplam;
        n = Math.Min(n, Math.Min(Math.Min(bayrak.Length, tur.Length), Math.Min(Math.Min(adBas.Length, adUzun.Length), ust.Length)));
        n = Math.Min(n, Math.Min(Math.Min(boyut.Length, zaman.Length), toplam.Length));
        // Yalnızca klasörler istenirken boyut sınırı klasörün kapladığı yere (içindekilerin toplamı) uygulanır; öbür türlerde klasörler
        // boyut sınırıyla gösterilmez (eskiden "Klasör" + "100 MB+" hiçbir zaman sonuç vermiyordu).
        var klasorBoyutu = q.Tur == Turler.Klasor;
        const int Dilim = 1 << 15;
        var dilimSayisi = (n + Dilim - 1) / Dilim;
        var sonuclar = new List<int>[dilimSayisi];
        Parallel.For(0, dilimSayisi, new ParallelOptions { CancellationToken = iptal, MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount) }, d =>
        {
            var l = new List<int>();
            Dictionary<int, string>? yollar = q.Yollar.Length > 0 ? new Dictionary<int, string>() : null;
            var son = Math.Min(n, (d + 1) * Dilim);
            for (var i = d * Dilim; i < son; i++)
            {
                if ((i & 4095) == 0 && iptal.IsCancellationRequested)
                {
                    return;
                }

                var b = bayrak[i];
                if ((b & BayrakSilindi) != 0)
                {
                    continue;
                }

                var klasor = (b & BayrakKlasor) != 0;
                if ((klasor && !q.Klasorler) || (!klasor && !q.Dosyalar))
                {
                    continue;
                }

                if (q.Tur != 255 && tur[i] != q.Tur)
                {
                    continue;
                }

                if ((q.EnAzBoyut > 0 && (klasor ? !klasorBoyutu || toplam[i] < q.EnAzBoyut : boyut[i] < q.EnAzBoyut)) || (q.EnEskiZaman != 0 && zaman[i] < q.EnEskiZaman))
                {
                    continue;
                }

                var bas = adBas[i];
                var uz = adUzun[i];
                if (bas + uz > kat.Length)
                {
                    continue;
                }

                if (!Uyar(kat, bas, uz, q))
                {
                    continue;
                }

                if (yollar is not null && !YoldaGecer(i, ust[i], klasor, kat, bas, uz, q.Yollar, yollar))
                {
                    continue;
                }

                l.Add(i);
            }

            sonuclar[d] = l;
        });
        iptal.ThrowIfCancellationRequested();
        var adet = sonuclar.Sum(x => x?.Count ?? 0);
        var dizi = new int[adet];
        var k = 0;
        foreach (var l in sonuclar)
        {
            if (l is null)
            {
                continue;
            }

            l.CopyTo(dizi, k);
            k += l.Count;
        }

        return dizi;
    }

    /// <summary>Klasör ipuçları öğenin katlanmış tam yolunda geçiyor mu (klasörde sona "\" eklenir).</summary>
    private bool YoldaGecer(int i, int ust, bool klasor, char[] kat, int bas, int uz, string[] yollar, Dictionary<int, string> onbellek)
    {
        string ustYol;
        if (ust < 0)
        {
            ustYol = "";
        }
        else if (!onbellek.TryGetValue(ust, out ustYol!))
        {
            ustYol = Katlama.Kat(Yol(ust));
            if (!ustYol.EndsWith("\\", StringComparison.Ordinal))
            {
                ustYol += "\\";
            }

            if (onbellek.Count > 4096)
            {
                onbellek.Clear();
            }

            onbellek[ust] = ustYol;
        }

        string? tam = null;
        foreach (var y in yollar)
        {
            if (ustYol.IndexOf(y, StringComparison.Ordinal) >= 0)
            {
                continue;
            }

            if (tam is null)
            {
                var sb = new StringBuilder(ustYol.Length + uz + 1);
                sb.Append(ustYol).Append(kat, bas, uz);
                if (klasor || ust < 0)
                {
                    sb.Append('\\');
                }

                tam = sb.ToString();
            }

            if (tam.IndexOf(y, StringComparison.Ordinal) < 0)
            {
                return false;
            }
        }

        return true;
    }

    internal static bool Uyar(char[] kat, int bas, int uz, Sorgu q)
    {
        // Uzantılardan biri (".jpg .png": ikisinden biriyle biten). Adın tamamı uzantıysa da uyar (".gitignore" yazınca ".gitignore" adlı
        // dosya: Windows'ta böyle bir adın uzantısı adın kendisidir; eskiden yalnızca daha uzun adlar bulunuyordu).
        var uzantilar = q.Uzantilar;
        if (uzantilar.Length > 0)
        {
            var uydu = false;
            foreach (var u in uzantilar)
            {
                if (uz >= u.Length && Esit(kat, bas + uz - u.Length, u, 0, u.Length))
                {
                    uydu = true;
                    break;
                }
            }

            if (!uydu)
            {
                return false;
            }
        }

        var kelimeler = q.Kelimeler;
        var jokerli = q.Jokerli;
        for (var i = 0; i < kelimeler.Length; i++)
        {
            if (!(jokerli[i] ? JokerliIcerir(kat, bas, uz, kelimeler[i]) : Icerir(kat, bas, uz, kelimeler[i])))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Adın <paramref name="yer"/>'den başlayan kısmı desenin parçasıyla aynı mı ("?" her karaktere uyar).</summary>
    private static bool Esit(char[] kat, int yer, char[] desen, int pBas, int pUz)
    {
        for (var j = 0; j < pUz; j++)
        {
            var c = desen[pBas + j];
            if (c != '?' && kat[yer + j] != c)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>"*" ile ayrılan parçalar adda sırayla geçiyor mu ("?" tek karakter; adlarda bu iki karakter olamaz).</summary>
    private static bool JokerliIcerir(char[] kat, int bas, int uz, char[] w)
    {
        var son = bas + uz;
        var yer = bas;
        var p = 0;
        while (p < w.Length)
        {
            var e = Array.IndexOf(w, '*', p);
            if (e < 0)
            {
                e = w.Length;
            }

            var pu = e - p;
            if (pu > 0)
            {
                var bulunan = -1;
                for (var i = yer; i <= son - pu; i++)
                {
                    if (Esit(kat, i, w, p, pu))
                    {
                        bulunan = i;
                        break;
                    }
                }

                if (bulunan < 0)
                {
                    return false;
                }

                yer = bulunan + pu;
            }

            p = e + 1;
        }

        return true;
    }

    private static bool Icerir(char[] kat, int bas, int uz, char[] w)
    {
        var wl = w.Length;
        if (wl > uz)
        {
            return false;
        }

        var ilk = w[0];
        var son = bas + uz - wl;
        for (var i = bas; i <= son; i++)
        {
            if (kat[i] != ilk)
            {
                continue;
            }

            var j = 1;
            while (j < wl && kat[i + j] == w[j])
            {
                j++;
            }

            if (j == wl)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>İki öğeyi adlarına göre karşılaştırır (büyük / küçük harf ve Türkçe karakter gözetmeden, sonra tam ad).</summary>
    public int AdKarsilastir(int a, int b)
    {
        var kat = KatHavuz;
        int ab = AdBas[a], au = AdUzun[a], bb = AdBas[b], bu = AdUzun[b];
        var m = Math.Min(au, bu);
        for (var i = 0; i < m; i++)
        {
            var d = kat[ab + i] - kat[bb + i];
            if (d != 0)
            {
                return d;
            }
        }

        if (au != bu)
        {
            return au - bu;
        }

        var h = Havuz;
        for (var i = 0; i < m; i++)
        {
            var d = h[ab + i] - h[bb + i];
            if (d != 0)
            {
                return d;
            }
        }

        return a - b;
    }

    /// <summary>Adın ilk dört katlanmış karakteri tek sayıda (sıralamayı hızlandırır; eşitler AdKarsilastir ile ayrılır).</summary>
    public ulong AdAnahtari(int i)
    {
        var kat = KatHavuz;
        int bas = AdBas[i], uz = AdUzun[i];
        ulong k = 0;
        for (var j = 0; j < 4; j++)
        {
            k = (k << 16) | (j < uz ? kat[bas + j] : (char)0);
        }

        return k;
    }
}
