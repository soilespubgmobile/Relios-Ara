namespace ReliosAra.Cekirdek;

/// <summary>
/// Aramada büyük / küçük harf ve Türkçe karakter farkı gözetilmez: "kirp" yazınca "Kırp", "KIRP" ve "kırp" bulunur.
/// Her karakter küçük harfe ve aksansız temel harfe indirilir (ı, İ → i; ş → s; ğ → g; ü → u; ö → o; ç → c; é → e ...).
/// </summary>
internal static class Katlama
{
    private static readonly char[] Tablo = TabloKur();

    private static char[] TabloKur()
    {
        var t = new char[65536];
        for (var i = 0; i < t.Length; i++)
        {
            var c = (char)i;
            if (i < 128)
            {
                t[i] = c >= 'A' && c <= 'Z' ? (char)(c + 32) : c;
                continue;
            }

            if (char.IsSurrogate(c))
            {
                t[i] = c;
                continue;
            }

            var k = char.ToLowerInvariant(c);
            if (k == 'ı' || c == 'İ')
            {
                t[i] = 'i';
                continue;
            }

            // Aksanlı harf: ayrıştırınca ilk karakteri ASCII harfse o kullanılır.
            try
            {
                var d = k.ToString().Normalize(NormalizationForm.FormD);
                if (d.Length > 1 && d[0] < 128 && char.IsLetter(d[0]))
                {
                    k = char.ToLowerInvariant(d[0]);
                }
            }
            catch (ArgumentException)
            {
                // geçersiz tek karakter
            }

            t[i] = k;
        }

        return t;
    }

    public static char Kat(char c) => Tablo[c];

    public static string Kat(string s)
    {
        var a = s.ToCharArray();
        for (var i = 0; i < a.Length; i++)
        {
            a[i] = Tablo[a[i]];
        }

        return new string(a);
    }

    public static void Kat(char[] kaynak, int bas, int uzun, char[] hedef, int hedefBas)
    {
        for (var i = 0; i < uzun; i++)
        {
            hedef[hedefBas + i] = Tablo[kaynak[bas + i]];
        }
    }
}
