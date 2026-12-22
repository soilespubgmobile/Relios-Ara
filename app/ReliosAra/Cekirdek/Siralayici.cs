namespace ReliosAra.Cekirdek;

/// <summary>Sıralama sütunu.</summary>
internal enum Siralama
{
    Ad,
    Klasor,
    Boyut,
    Tarih,
}

/// <summary>Sonuçların sıralanması ve "son değişenler" süzgeci (arayüzden bağımsız; birim denetimleri sınar).</summary>
internal static class Siralayici
{
    /// <param name="kaplanan">Boyuta göre sıralarken diskte kaplanan yer alınır (yalnızca bulutta duran dosya 0): "Yer kaplayanlar" için.</param>
    internal static int[] Sirala(Dizin d, int[] sonuc, Siralama s, bool azalan, CancellationToken iptal, bool kaplanan = false)
    {
        if (sonuc.Length < 2)
        {
            return sonuc;
        }

        switch (s)
        {
            case Siralama.Boyut:
            {
                var toplam = d.Toplam;
                var boyut = d.Boyut;
                var anahtar = new long[sonuc.Length];
                for (var k = 0; k < sonuc.Length; k++)
                {
                    var i = sonuc[k];
                    anahtar[k] = kaplanan ? d.Kapladigi(i) : d.Klasor(i) ? toplam[i] : boyut[i];
                }

                Array.Sort(anahtar, sonuc);
                break;
            }

            case Siralama.Tarih:
            {
                var zaman = d.Zaman;
                var anahtar = new long[sonuc.Length];
                for (var k = 0; k < sonuc.Length; k++)
                {
                    anahtar[k] = zaman[sonuc[k]];
                }

                Array.Sort(anahtar, sonuc);
                break;
            }

            case Siralama.Klasor:
            {
                var yollar = new Dictionary<int, string>();
                var anahtar = new string[sonuc.Length];
                for (var k = 0; k < sonuc.Length; k++)
                {
                    if ((k & 4095) == 0)
                    {
                        iptal.ThrowIfCancellationRequested();
                    }

                    var u = d.Ust[sonuc[k]];
                    if (!yollar.TryGetValue(u, out var y))
                    {
                        y = u < 0 ? "" : Katlama.Kat(d.Yol(u)).TrimEnd('\\') + "\u0001";
                        yollar[u] = y;
                    }

                    anahtar[k] = y + Katlama.Kat(d.Ad(sonuc[k]));
                }

                Array.Sort(anahtar, sonuc, StringComparer.Ordinal);
                break;
            }

            default:
                AdaGoreSirala(d, sonuc, iptal);
                break;
        }

        if (azalan)
        {
            Array.Reverse(sonuc);
        }

        return sonuc;
    }

    /// <summary>
    /// Ada göre sıralama: önce adın ilk dört harfi tek sayı olarak (hızlı), sonra ilk dört harfi aynı olanlar kendi aralarında tam adla.
    /// </summary>
    internal static void AdaGoreSirala(Dizin d, int[] sonuc, CancellationToken iptal)
    {
        var anahtar = new ulong[sonuc.Length];
        for (var k = 0; k < sonuc.Length; k++)
        {
            anahtar[k] = d.AdAnahtari(sonuc[k]);
        }

        Array.Sort(anahtar, sonuc);
        iptal.ThrowIfCancellationRequested();
        var karsilastir = Comparer<int>.Create(d.AdKarsilastir);
        var bas = 0;
        for (var k = 1; k <= sonuc.Length; k++)
        {
            if (k == sonuc.Length || anahtar[k] != anahtar[bas])
            {
                if (k - bas > 1)
                {
                    Array.Sort(sonuc, bas, k - bas, karsilastir);
                }

                bas = k;
            }
        }
    }

    /// <summary>
    /// Diskin kökündeki Windows ve program klasörleri (katlanmış adlarıyla). Yalnızca kökte sayılır: kullanıcının kendi "Belgeler\Intel",
    /// "Yedek\Windows" gibi klasörleri sistem klasörü değildir.
    /// </summary>
    private static readonly HashSet<string> KokGurultu = new(StringComparer.Ordinal)
    {
        "windows", "programdata", "program files", "program files (x86)", "$recycle.bin", "msocache", "system volume information", "recovery",
        "$windows.~bt", "$windows.~ws", "windows.old", "perflogs", "intel", "amd", "nvidia",
    };

    /// <summary>Her yerde: programların kullanıcı klasörü (AppData) ve geliştirme araçlarının paketleri (node_modules).</summary>
    private static readonly string[] Gurultu = { "\\appdata\\", "\\node_modules\\" };

    /// <summary>
    /// Son değişenler: Windows'un ve programların kendi dosyaları (gizli / sistem, Windows, Program Files, AppData, gizli ya da noktayla
    /// başlayan klasörler ...) çıkarılır; zamanı gelecekte olanlar da (saati yanlış dosya listenin başına oturmasın).
    /// </summary>
    /// <param name="sistemDahil">Sistem dosyaları çıkarılmaz (kullanıcı "göster" dedi); zaman kuralı yine geçerli.</param>
    internal static int[] Kisisel(Dizin d, int[] sirali, int adet, bool sistemDahil = false) =>
        Ilkler(d, sirali, adet, sistemDahil, zamanKurali: true, out _);

    /// <summary>
    /// Sıralı listenin başından en çok <paramref name="adet"/> öğe. Sistem dosyaları (istenmediyse) atlanır; <paramref name="zamanKurali"/>
    /// varsa zamanı olmayan ya da gelecekte olanlar da. Sistem kuralına yalnızca gerektiği kadar öğede bakılır (liste milyonlarca öğe olabilir).
    /// </summary>
    /// <param name="atlanan">
    /// Atlanan sistem dosyası sayısı; liste dolduğu için sonuna kadar bakılmadıysa -1 (sayılmadı: gizli sistem dosyası olabilir).
    /// </param>
    internal static int[] Ilkler(Dizin d, int[] sirali, int adet, bool sistemDahil, bool zamanKurali, out int atlanan, CancellationToken iptal = default)
    {
        var l = new List<int>(Math.Max(0, Math.Min(adet, sirali.Length)));
        var yollar = new Dictionary<int, bool>();
        var gelecek = DateTime.UtcNow.AddDays(1).ToFileTimeUtc();
        atlanan = 0;
        var k = 0;
        for (; k < sirali.Length && l.Count < adet; k++)
        {
            if ((k & 8191) == 8191)
            {
                iptal.ThrowIfCancellationRequested();
            }

            var i = sirali[k];
            if (zamanKurali && (d.Zaman[i] <= 0 || d.Zaman[i] > gelecek))
            {
                continue;
            }

            if (!sistemDahil && Sistem(d, i, yollar))
            {
                atlanan++;
                continue;
            }

            l.Add(i);
        }

        if (k < sirali.Length && !sistemDahil)
        {
            atlanan = -1;
        }

        return l.ToArray();
    }

    /// <summary>
    /// Sonuçlardan Windows'un ve programların kendi dosyalarını ayırır (bütün görünümlerde aynı kural); kaç öğenin ayrıldığını da verir.
    /// </summary>
    internal static int[] SistemsizSuz(Dizin d, int[] sonuc, out int ayrilan, CancellationToken iptal)
    {
        var onbellek = new Dictionary<int, bool>();
        var l = new List<int>(sonuc.Length);
        ayrilan = 0;
        for (var k = 0; k < sonuc.Length; k++)
        {
            if ((k & 8191) == 0)
            {
                iptal.ThrowIfCancellationRequested();
            }

            if (Sistem(d, sonuc[k], onbellek))
            {
                ayrilan++;
            }
            else
            {
                l.Add(sonuc[k]);
            }
        }

        return ayrilan == 0 ? sonuc : l.ToArray();
    }

    /// <summary>Öğelerin kapladığı yer: dosyanın boyutu, klasörün içindekilerin toplamı (iç içe öğeler verilirse üst üste sayılır).</summary>
    internal static long Yer(Dizin d, int[] ogeler)
    {
        long yer = 0;
        foreach (var i in ogeler)
        {
            yer += d.Kapladigi(i);
        }

        return yer;
    }

    /// <summary>Öğe, verilen klasörün altında mı (her derinlikte; klasörün kendisi değil).</summary>
    internal static bool Altinda(Dizin d, int i, int klasor)
    {
        var ust = d.Ust;
        for (var k = i >= 0 && i < ust.Length ? ust[i] : -1; k >= 0; k = k < ust.Length ? ust[k] : -1)
        {
            if (k == klasor)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// "Yer kaplayanlar > Klasörler": bir klasörün içindekiler. Süzgeç boşsa klasörün doğrudan içindeki dosya ve klasörler (iç içe klasörler
    /// ayrı satır olmaz: aynı yer iki kez görünmez); süzgeç varsa klasörün altındaki (her derinlikte) uyan öğeler. Klasör dizinde yoksa,
    /// silinmişse ya da klasör değilse boş.
    /// </summary>
    internal static int[] Icindekiler(Dizin d, int klasor, Sorgu q, CancellationToken iptal)
    {
        if (klasor < 0 || klasor >= d.Sayi || !d.Klasor(klasor) || d.Silindi(klasor))
        {
            return Array.Empty<int>();
        }

        if (q.Bos)
        {
            return d.CocuklariAl(klasor).Where(c => !d.Silindi(c)).ToArray();
        }

        var uyan = d.Ara(q, iptal);
        iptal.ThrowIfCancellationRequested();
        var l = new List<int>();
        foreach (var i in uyan)
        {
            if (Altinda(d, i, klasor))
            {
                l.Add(i);
            }
        }

        return l.ToArray();
    }

    /// <summary>
    /// Windows'un ya da programların kendi dosyası mı: gizli / sistem öğe, gizli bir klasörün içinde, diskin kökündeki Windows, Program Files
    /// gibi bir klasörde, AppData'da ya da noktayla başlayan bir klasörde. Böyle bir klasörün kendisi de sistem öğesidir (diskin kökündeki
    /// "Windows", "Program Files" satırı; "node_modules", ".git" klasörü): sistem dosyaları gizliyken klasörün içi gizlenip kendisi listede
    /// kalmasın. <paramref name="onbellek"/>: klasör başına sonuç (aynı işte paylaşılır).
    /// </summary>
    internal static bool Sistem(Dizin d, int i, Dictionary<int, bool> onbellek)
    {
        if ((d.Bayrak[i] & Dizin.BayrakGizli) != 0)
        {
            return true;
        }

        // Klasörde kendisine, dosyada bulunduğu klasöre bakılır (sistem yeri olan klasörün içindeki her şey de sistem yeridir).
        var u = d.Klasor(i) ? i : d.Ust[i];
        if (!onbellek.TryGetValue(u, out var gurultu))
        {
            gurultu = SistemYeri(d, u);
            onbellek[u] = gurultu;
        }

        return gurultu;
    }

    /// <summary>
    /// Bu klasörün içindeki her şey sistem dosyası mı sayılır: klasör (ya da üstlerinden biri) gizli, diskin kökündeki bir Windows / program
    /// klasörü, AppData, node_modules ya da noktayla başlayan bir klasörün içi. Klasör yoksa (-1: kökün üstü) hayır.
    /// </summary>
    internal static bool SistemYeri(Dizin d, int u)
    {
        var y = u < 0 ? "\\" : "\\" + Katlama.Kat(d.Yol(u)).TrimEnd('\\') + "\\";
        var gurultu = Gurultu.Any(g => y.IndexOf(g, StringComparison.Ordinal) >= 0) || y.IndexOf("\\.", StringComparison.Ordinal) >= 0;
        for (var k = u; !gurultu && k >= 0; k = d.Ust[k])
        {
            // Gizli bir klasörün içindeyse ya da diskin kökündeki bir Windows / program klasöründeyse de.
            var ust = d.Ust[k];
            gurultu = (d.Bayrak[k] & Dizin.BayrakGizli) != 0 || (ust >= 0 && d.Ust[ust] < 0 && KokGurultu.Contains(d.KatAd(k)));
        }

        return gurultu;
    }
}
