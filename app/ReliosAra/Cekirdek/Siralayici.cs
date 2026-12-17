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
    internal static int[] Sirala(Dizin d, int[] sonuc, Siralama s, bool azalan, CancellationToken iptal)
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
                    anahtar[k] = d.Klasor(i) ? toplam[i] : boyut[i];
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

    private static readonly string[] Gurultu =
    {
        "\\windows\\", "\\programdata\\", "\\program files\\", "\\program files (x86)\\", "\\appdata\\", "\\$recycle.bin\\", "\\msocache\\",
        "\\system volume information\\", "\\node_modules\\", "\\recovery\\", "\\$windows.~bt\\", "\\$windows.~ws\\", "\\windows.old\\",
        "\\perflogs\\", "\\intel\\", "\\amd\\", "\\nvidia\\",
    };

    /// <summary>
    /// Son değişenler: Windows'un ve programların kendi dosyaları (gizli / sistem, Windows, Program Files, AppData, gizli ya da noktayla
    /// başlayan klasörler ...) çıkarılır; zamanı gelecekte olanlar da (saati yanlış dosya listenin başına oturmasın).
    /// </summary>
    internal static int[] Kisisel(Dizin d, int[] sirali, int adet)
    {
        var l = new List<int>(Math.Min(adet, sirali.Length));
        var yollar = new Dictionary<int, bool>();
        var gelecek = DateTime.UtcNow.AddDays(1).ToFileTimeUtc();
        foreach (var i in sirali)
        {
            if (d.Zaman[i] <= 0 || d.Zaman[i] > gelecek || Sistem(d, i, yollar))
            {
                continue;
            }

            l.Add(i);
            if (l.Count >= adet)
            {
                break;
            }
        }

        return l.ToArray();
    }

    /// <summary>
    /// Windows'un ya da programların kendi dosyası mı: gizli / sistem öğe, gizli bir klasörün içinde ya da Windows, Program Files, AppData
    /// gibi klasörlerde ya da noktayla başlayan bir klasörde. <paramref name="onbellek"/>: klasör başına sonuç (aynı işte paylaşılır).
    /// </summary>
    internal static bool Sistem(Dizin d, int i, Dictionary<int, bool> onbellek)
    {
        if ((d.Bayrak[i] & Dizin.BayrakGizli) != 0)
        {
            return true;
        }

        var u = d.Ust[i];
        if (!onbellek.TryGetValue(u, out var gurultu))
        {
            var y = u < 0 ? "\\" : "\\" + Katlama.Kat(d.Yol(u)).TrimEnd('\\') + "\\";
            gurultu = Gurultu.Any(g => y.IndexOf(g, StringComparison.Ordinal) >= 0) || y.IndexOf("\\.", StringComparison.Ordinal) >= 0;
            for (var k = u; !gurultu && k >= 0; k = d.Ust[k])
            {
                // Gizli bir klasörün içindeyse de.
                gurultu = (d.Bayrak[k] & Dizin.BayrakGizli) != 0;
            }

            onbellek[u] = gurultu;
        }

        return gurultu;
    }
}
