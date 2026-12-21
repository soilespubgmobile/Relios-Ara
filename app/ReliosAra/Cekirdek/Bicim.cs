namespace ReliosAra.Cekirdek;

/// <summary>Boyut ve tarih yazımı (Türkçe).</summary>
internal static class Bicim
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>"512 B", "18 KB", "4,2 MB", "730 MB", "1,4 GB", "2,1 TB" (yuvarlanınca bir üst birime geçer: "1.024 KB" yazılmaz).</summary>
    public static string Boyut(long b)
    {
        if (b < 0)
        {
            return "";
        }

        if (b < 1000)
        {
            return b.ToString(CultureInfo.InvariantCulture) + " B";
        }

        var kb = b / 1024.0;
        if (kb < 999.5)
        {
            return Math.Max(1, Math.Round(kb)).ToString("N0", Tr) + " KB";
        }

        var mb = kb / 1024;
        if (mb < 9.95)
        {
            return Math.Max(1, mb).ToString("0.0", Tr) + " MB";
        }

        if (mb < 999.5)
        {
            return Math.Round(mb).ToString("N0", Tr) + " MB";
        }

        var gb = mb / 1024;
        if (gb < 99.95)
        {
            return Math.Max(1, gb).ToString("0.0", Tr) + " GB";
        }

        if (gb < 999.5)
        {
            return Math.Round(gb).ToString("N0", Tr) + " GB";
        }

        return Math.Max(1, gb / 1024).ToString("N1", Tr) + " TB";
    }

    public static string Tarih(long filetime)
    {
        if (filetime <= 0)
        {
            return "";
        }

        try
        {
            return DateTime.FromFileTimeUtc(filetime).ToLocalTime().ToString("dd.MM.yyyy HH:mm", Tr);
        }
        catch (ArgumentOutOfRangeException)
        {
            return "";
        }
    }

    public static string Sayi(long n) => n.ToString("N0", Tr);

    /// <summary>
    /// Yol dar yere sığmıyorsa baştan kısaltılır: "…\üst\bulunulan klasör". En önemli kısım (bulunulan klasörün adı) görünür kalır; sondan
    /// kesilseydi derin klasörlerde tam o kısım kaybolurdu. Klasör klasör atılır, sığan ilk kuyruk verilir; hiçbiri sığmazsa yalnızca son
    /// klasörün adı (o da sığmazsa yazı kendi sonundan "…" ile kesilir). <paramref name="olc"/>: metnin genişliği.
    /// </summary>
    public static string YolKisalt(string yol, double genislik, Func<string, double> olc)
    {
        if (yol.Length == 0 || genislik <= 0 || olc(yol) <= genislik)
        {
            return yol;
        }

        var aday = yol;
        var bas = 0;
        while (true)
        {
            var k = yol.IndexOf('\\', bas);
            if (k < 0 || k >= yol.Length - 1)
            {
                return aday;
            }

            bas = k + 1;
            aday = "…\\" + yol.Substring(bas);
            if (olc(aday) <= genislik)
            {
                return aday;
            }
        }
    }
}
