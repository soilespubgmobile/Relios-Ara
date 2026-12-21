namespace ReliosAra.Cekirdek;

/// <summary>
/// Kopyalar: aynı adlı (büyük / küçük harf ve Türkçe harf farkı gözetilmez) ve aynı boyutlu dosyaların grupları. Ad ve boyut dizinden gelir;
/// içeriklerin gerçekten aynı olup olmadığı yalnızca istenen grup için, dosyalar okunarak karşılaştırılır.
/// </summary>
internal static class Kopyalar
{
    /// <summary>Okunamadı (izin, kilit, silinmiş).</summary>
    internal const int Okunamadi = -1;

    /// <summary>Bulutta (OneDrive gibi): okunursa indirilirdi; bu yüzden okunmadı.</summary>
    internal const int Bulutta = -2;

    /// <summary>Adaylardaki aynı ad ve boyutlu dosyaların grupları (her grupta en az iki dosya; boş dosyalar ve klasörler sayılmaz).</summary>
    internal static List<int[]> Bul(Dizin d, int[] aday, CancellationToken iptal)
    {
        var boyut = d.Boyut;
        var bayrak = d.Bayrak;
        var dosyalar = aday.Where(i => i < boyut.Length && i < bayrak.Length && boyut[i] > 0 && (bayrak[i] & (Dizin.BayrakKlasor | Dizin.BayrakSilindi)) == 0).ToArray();
        var anahtar = new long[dosyalar.Length];
        for (var k = 0; k < dosyalar.Length; k++)
        {
            anahtar[k] = boyut[dosyalar[k]];
        }

        // Önce boyuta göre (boyutu tek olan dosyanın adına hiç bakılmaz), aynı boyuttakiler arasında ada göre.
        Array.Sort(anahtar, dosyalar);
        var gruplar = new List<int[]>();
        var adlar = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (var bas = 0; bas < dosyalar.Length;)
        {
            iptal.ThrowIfCancellationRequested();
            var son = bas + 1;
            while (son < dosyalar.Length && anahtar[son] == anahtar[bas])
            {
                son++;
            }

            if (son - bas > 1)
            {
                adlar.Clear();
                for (var k = bas; k < son; k++)
                {
                    var ad = d.KatAd(dosyalar[k]);
                    if (!adlar.TryGetValue(ad, out var l))
                    {
                        adlar[ad] = l = new List<int>(2);
                    }

                    l.Add(dosyalar[k]);
                }

                foreach (var l in adlar.Values)
                {
                    if (l.Count > 1)
                    {
                        gruplar.Add(l.ToArray());
                    }
                }
            }

            bas = son;
        }

        return gruplar;
    }

    /// <summary>
    /// Dosyaların içeriklerini karşılaştırır: içerikleri aynı olanlar aynı sınıf numarasını alır (0, 1, ...); okunamayan <see cref="Okunamadi"/>,
    /// bulutta olan <see cref="Bulutta"/>. Dosyalar birlikte, parça parça okunur; ötekilerden ayrılan dosya artık okunmaz.
    /// <paramref name="ilerleme"/>: 0-1.
    /// </summary>
    internal static int[] Karsilastir(IReadOnlyList<string> yollar, Action<double>? ilerleme, CancellationToken iptal)
    {
        var n = yollar.Count;
        var sinif = new int[n];
        var akis = new FileStream?[n];
        try
        {
            var acik = new List<int>();
            for (var i = 0; i < n; i++)
            {
                // Binlerce dosyalık grupta açmak da sürer: seçim değişince beklenmeden bırakılır.
                iptal.ThrowIfCancellationRequested();
                try
                {
                    var yol = Path.DirectorySeparatorChar == '\\' ? Tarayici.UzunYol(yollar[i]) : yollar[i];
                    // Çevrimdışı ya da açınca / okuyunca buluttan indirilen dosya (OneDrive'da "isteğe bağlı" dosyalar) okunmaz.
                    if (((int)File.GetAttributes(yol) & (0x1000 | 0x40000 | 0x400000)) != 0)
                    {
                        sinif[i] = Bulutta;
                        continue;
                    }

                    // Tamponsuz (1): okuma doğrudan aşağıdaki parçaya yapılır. 64 KB'lık tamponla, parça ondan küçük olunca (512'den çok
                    // dosyalı grup) her dosya ayrıca 64 KB tutuyor, binlerce dosyalık grupta bellek 32 MB sınırını çok aşıyordu.
                    akis[i] = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.SequentialScan);
                    acik.Add(i);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.Security.SecurityException)
                {
                    sinif[i] = Okunamadi;
                }
            }

            // Parça: dosya başına 1 MB, ama hepsi birlikte 32 MB'ı geçmesin (binlerce dosyalık grupta bellek yetmezdi); en az 4 KB.
            var parca = Math.Max(1 << 12, Math.Min(1 << 20, (32 << 20) / Math.Max(1, acik.Count)));
            var tampon = new byte[n][];
            var okunan = new int[n];
            long toplam = 0, biten = 0;
            foreach (var i in acik)
            {
                tampon[i] = new byte[parca];
                toplam += akis[i]!.Length;
            }

            // Dizinden sonra değişmiş olabilir: boyutları farklı olanlar zaten farklıdır.
            var surenler = acik.GroupBy(i => akis[i]!.Length).Select(g => g.ToList()).ToList();
            var siniflar = new List<List<int>>();
            while (surenler.Count > 0)
            {
                iptal.ThrowIfCancellationRequested();
                var sonraki = new List<List<int>>();
                foreach (var s in surenler)
                {
                    if (s.Count == 1)
                    {
                        siniflar.Add(s);
                        continue;
                    }

                    var okunabilen = new List<int>(s.Count);
                    foreach (var i in s)
                    {
                        try
                        {
                            okunan[i] = Doldur(akis[i]!, tampon[i]);
                            biten += okunan[i];
                            okunabilen.Add(i);
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                        {
                            sinif[i] = Okunamadi;
                        }
                    }

                    // Bu parçası aynı olanlar bir arada kalır; dosyanın sonuna gelen topluluk bitmiştir (hepsi aynı).
                    var kalan = okunabilen;
                    while (kalan.Count > 0)
                    {
                        var ilk = kalan[0];
                        var ayni = new List<int> { ilk };
                        var diger = new List<int>();
                        for (var k = 1; k < kalan.Count; k++)
                        {
                            var j = kalan[k];
                            (okunan[j] == okunan[ilk] && Esit(tampon[ilk], tampon[j], okunan[ilk]) ? ayni : diger).Add(j);
                        }

                        (okunan[ilk] == 0 ? siniflar : sonraki).Add(ayni);
                        kalan = diger;
                    }
                }

                surenler = sonraki;
                ilerleme?.Invoke(toplam > 0 ? Math.Min(1.0, (double)biten / toplam) : 1.0);
            }

            for (var c = 0; c < siniflar.Count; c++)
            {
                foreach (var i in siniflar[c])
                {
                    sinif[i] = c;
                }
            }

            ilerleme?.Invoke(1.0);
            return sinif;
        }
        finally
        {
            foreach (var a in akis)
            {
                a?.Dispose();
            }
        }
    }

    /// <summary>Karşılaştırmanın sonucu, cümle olarak ("içerikleri aynı." ...).</summary>
    internal static string Yazi(int[] sinif)
    {
        var bulut = sinif.Count(c => c == Bulutta);
        var okunamadi = sinif.Count(c => c == Okunamadi);
        var boylar = sinif.Where(c => c >= 0).GroupBy(c => c).Select(g => g.Count()).OrderByDescending(x => x).ToList();
        var yazi = boylar.Sum() < 2
            ? "karşılaştırılamadı (okunabilen dosya ikiden az)"
            : boylar.Count == 1
                ? "içerikleri aynı"
                : boylar[0] < 2
                    ? "içerikleri farklı (hiçbiri birbirinin aynı değil)"
                    : "içerikleri farklı (aynı olanlar: " + string.Join(" + ", boylar.Where(x => x > 1).Select(x => x.ToString(CultureInfo.InvariantCulture))) + " dosya)";
        if (bulut > 0)
        {
            yazi += " · " + bulut.ToString(CultureInfo.InvariantCulture) + " dosya bulutta, indirilmesin diye karşılaştırılmadı";
        }

        if (okunamadi > 0)
        {
            yazi += " · " + okunamadi.ToString(CultureInfo.InvariantCulture) + " dosya okunamadı";
        }

        return yazi + ".";
    }

    private static int Doldur(Stream akis, byte[] tampon)
    {
        var toplam = 0;
        while (toplam < tampon.Length)
        {
            var r = akis.Read(tampon, toplam, tampon.Length - toplam);
            if (r <= 0)
            {
                break;
            }

            toplam += r;
        }

        return toplam;
    }

    private static bool Esit(byte[] a, byte[] b, int n)
    {
        for (var k = 0; k < n; k++)
        {
            if (a[k] != b[k])
            {
                return false;
            }
        }

        return true;
    }
}
