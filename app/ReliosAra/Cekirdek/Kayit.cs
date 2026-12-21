using System.IO.Compression;
using System.Runtime.InteropServices;

namespace ReliosAra.Cekirdek;

/// <summary>
/// Dizinin diske kaydı (%LOCALAPPDATA%\Relios Ara\dizin.bin, sıkıştırılmış): program açılır açılmaz arama yapılabilsin diye.
/// Yalnızca bu kullanıcı okuyabilir (kendi klasörü). Diskin seri numarası değiştiyse (başka disk) o disk kullanılmaz; artık aranmayan
/// diskin (önceki sürümün kaydındaki öbür diskler) öğeleri de alınmaz. Silinmiş öğeler kaydedilmez.
/// </summary>
internal static class Kayit
{
    private const string Imza = "RELIOSARA-DIZIN";

    /// <summary>2: yarım kalan ilk taramanın bekleyen klasörleri de yazılır. 1 de okunur (önceki sürümün kaydı çöpe gitmesin).</summary>
    private const int Surum = 2;

    public static string Yol => Path.Combine(Klasorler.Kok, "dizin.bin");

    /// <summary>Diskin seri numarası (denetimlerde değiştirilebilir).</summary>
    internal static Func<string, uint> SeriNo { get; set; } = DiskSeriNo;

    /// <summary>
    /// Dizini kaydeder; kaydedilen öğe sayısını döndürür. <paramref name="bekleyen"/>: ilk tarama yarıda kaldıysa taranmayı bekleyen
    /// klasörler (sonraki açılışta tarama oradan sürer); tamam dizinde null.
    /// </summary>
    public static int Kaydet(Dizin d, string? yol = null, int[]? bekleyen = null) => Kaydet(d, yol, bekleyen, Surum);

    /// <summary>Denetimler için: eski sürümle de yazabilir.</summary>
    internal static int Kaydet(Dizin d, string? yol, int[]? bekleyen, int surum)
    {
        yol ??= Yol;
        Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
        var gecici = yol + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".yeni";
        var sayi = 0;
        try
        {
            // Dizinin o anki hâli kilitte, kısa sürede alınır; sıkıştırıp yazmak (saniyeler sürebilir) kilitsiz yapılır. Kilit yazma boyunca
            // tutulsaydı, kayıt sürerken canlı güncelleme ve dizine dokunan pencere (seçimi yeni dizinde arayan canlı yenileme) beklerdi.
            Anlik a = null!;
            d.Kilitli(() => a = new Anlik(d));
            using (var fs = new FileStream(gecici, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16))
            {
                using (var gz = new GZipStream(fs, CompressionLevel.Fastest, leaveOpen: true))
                using (var w = new BinaryWriter(gz, Encoding.UTF8))
                {
                    sayi = Yaz(a, w, bekleyen, surum);
                }

                fs.Flush(true);
            }

            // Başka bir kopya kaydı o an okuyorsa kısa bir süre sonra yeniden denenir.
            for (var deneme = 1; ; deneme++)
            {
                try
                {
                    if (File.Exists(yol))
                    {
                        File.Replace(gecici, yol, null);
                    }
                    else
                    {
                        File.Move(gecici, yol);
                    }

                    break;
                }
                catch (IOException) when (deneme < 5)
                {
                    Thread.Sleep(200);
                }
            }

            return sayi;
        }
        finally
        {
            try
            {
                if (File.Exists(gecici))
                {
                    File.Delete(gecici);
                }
            }
            catch (IOException)
            {
            }
        }
    }

    /// <summary>Bundan yeni geçici dosyaya dokunulmaz (o an kapanan başka bir kopyanın kaydı olabilir).</summary>
    private static readonly TimeSpan ArtikYasi = TimeSpan.FromMinutes(2);

    /// <summary>
    /// Yarıda kalmış kayıtlardan artan geçici dosyaları ("dizin.bin.xxxxxxxx.yeni") siler. Kayıt sürerken program zorla kapatılırsa
    /// (bilgisayar kapatılırken, görev yöneticisinden) geçici dosya kalır ve onu silen olmazdı: her biri onlarca MB, birikirdi. O an
    /// kaydeden başka bir kopyanın dosyası kilitlidir, silinemez (dokunulmaz); son iki dakikada yazılmış dosyaya da dokunulmaz. Silinen
    /// dosya sayısını döndürür.
    /// </summary>
    public static int ArtiklariSil(string? yol = null)
    {
        yol ??= Yol;
        var silinen = 0;
        try
        {
            var klasor = Path.GetDirectoryName(yol);
            if (string.IsNullOrEmpty(klasor) || !Directory.Exists(klasor))
            {
                return 0;
            }

            foreach (var f in Directory.GetFiles(klasor, Path.GetFileName(yol) + ".*.yeni"))
            {
                try
                {
                    // Yeni yazılmış dosyaya dokunulmaz: o an kapanan başka bir kopyanın, yerine koymak üzere olduğu kaydı olabilir
                    // (yazarken kilitlidir; yazıp kapattığı an ile yerine koyduğu an arasında kilitsiz kalır). Sonraki açılışta silinir.
                    if (DateTime.UtcNow - File.GetLastWriteTimeUtc(f) < ArtikYasi)
                    {
                        continue;
                    }

                    File.Delete(f);
                    silinen++;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // başka bir kopya o an yazıyor ya da silinemiyor: kalır
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            // klasör okunamadı: temizlik yapılmaz
        }

        return silinen;
    }

    /// <summary>
    /// Dizinin kayıt anındaki hâli (yazanlarla aynı kilitte alınır). Değişebilen değerler (boyut, zaman, bayrak, kökler) kopyalanır;
    /// değişmeyenler paylaşılır: bir öğenin üstü ve adı eklendikten sonra hiç değişmez, diziler büyürken de eskisi o öğeler için doğru kalır.
    /// </summary>
    private sealed class Anlik
    {
        public Anlik(Dizin d)
        {
            Sayi = d.Sayi;
            Ust = d.Ust;
            AdBas = d.AdBas;
            AdUzun = d.AdUzun;
            Havuz = d.Havuz;
            Boyut = new long[Sayi];
            Array.Copy(d.Boyut, Boyut, Sayi);
            Zaman = new long[Sayi];
            Array.Copy(d.Zaman, Zaman, Sayi);
            Bayrak = new byte[Sayi];
            Array.Copy(d.Bayrak, Bayrak, Sayi);
            Kokler = d.Kokler.ToArray();
            OlusturmaUtc = d.OlusturmaUtc;
        }

        public int Sayi { get; }

        public int[] Ust { get; }

        public int[] AdBas { get; }

        public ushort[] AdUzun { get; }

        public char[] Havuz { get; }

        public long[] Boyut { get; }

        public long[] Zaman { get; }

        public byte[] Bayrak { get; }

        public int[] Kokler { get; }

        public DateTime OlusturmaUtc { get; }

        public string Ad(int i) => new(Havuz, AdBas[i], AdUzun[i]);
    }

    private static int Yaz(Anlik d, BinaryWriter w, int[]? bekleyen, int surum)
    {
        var n = d.Sayi;
        // Silinmemiş öğeler, sıraları korunarak yeni numaralarla (çocuk hep üstünden sonra kalır).
        var yeni = new int[n];
        var canli = 0;
        for (var i = 0; i < n; i++)
        {
            if ((d.Bayrak[i] & Dizin.BayrakSilindi) != 0 || (d.Ust[i] >= 0 && yeni[d.Ust[i]] < 0))
            {
                yeni[i] = -1;
                continue;
            }

            yeni[i] = canli++;
        }

        w.Write(Imza);
        w.Write(surum);
        w.Write(d.OlusturmaUtc.Ticks);
        var yarim = surum >= 2 && bekleyen is not null;
        if (surum >= 2)
        {
            w.Write(yarim);
        }

        var kokler = d.Kokler.Where(k => k < n && yeni[k] >= 0).ToList();
        w.Write(kokler.Count);
        foreach (var k in kokler)
        {
            w.Write(d.Ad(k));
            w.Write(SeriNo(d.Ad(k)));
        }

        w.Write(canli);
        foreach (var i in Canlilar(n, yeni))
        {
            w.Write(d.Ust[i] < 0 ? -1 : yeni[d.Ust[i]]);
        }

        foreach (var i in Canlilar(n, yeni))
        {
            w.Write(d.Boyut[i]);
            w.Write(d.Zaman[i]);
            w.Write(d.Bayrak[i]);
            w.Write(d.AdUzun[i]);
        }

        var havuz = d.Havuz;
        var tampon = new byte[1 << 16];
        foreach (var i in Canlilar(n, yeni))
        {
            var bas = d.AdBas[i];
            var uz = d.AdUzun[i] * 2;
            if (uz > tampon.Length)
            {
                tampon = new byte[uz];
            }

            Buffer.BlockCopy(havuz, bas * 2, tampon, 0, uz);
            w.Write(tampon, 0, uz);
        }

        if (yarim)
        {
            // Taranmayı bekleyen klasörler, yeni numaralarıyla (silinmişler atlanır).
            var l = bekleyen!.Where(i => i >= 0 && i < n && yeni[i] >= 0).Select(i => yeni[i]).ToArray();
            w.Write(l.Length);
            foreach (var i in l)
            {
                w.Write(i);
            }
        }

        w.Write(Imza);
        return canli;
    }

    private static IEnumerable<int> Canlilar(int n, int[] yeni)
    {
        for (var i = 0; i < n; i++)
        {
            if (yeni[i] >= 0)
            {
                yield return i;
            }
        }
    }

    /// <summary>
    /// Kaydı okur; yoksa, bozuksa ya da sürümü farklıysa null. <paramref name="aranan"/>: aranan diskler; verilirse kayıttaki öbür
    /// disklerin öğeleri alınmaz ve o disklere hiç dokunulmaz (seri numaraları da sorulmaz). Verilmezse kayıttaki bütün diskler okunur.
    /// </summary>
    public static Dizin? Oku(string? yol = null, IEnumerable<string>? aranan = null)
    {
        yol ??= Yol;
        if (!File.Exists(yol))
        {
            return null;
        }

        try
        {
            // Okurken başka bir kopya (kapanmakta olan) yeni kaydı bunun yerine koyabilsin.
            using var fs = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 1 << 16);
            using var gz = new GZipStream(fs, CompressionMode.Decompress);
            using var r = new BinaryReader(gz, Encoding.UTF8);
            if (r.ReadString() != Imza)
            {
                return null;
            }

            var surum = r.ReadInt32();
            if (surum is < 1 or > Surum)
            {
                return null;
            }

            var olusturma = new DateTime(r.ReadInt64(), DateTimeKind.Utc);
            var yarim = surum >= 2 && r.ReadBoolean();
            var kokSayisi = r.ReadInt32();
            var gecerli = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var izinli = aranan is null ? null : new HashSet<string>(aranan, StringComparer.OrdinalIgnoreCase);
            var atilan = 0;
            for (var k = 0; k < kokSayisi; k++)
            {
                var disk = r.ReadString();
                var seri = r.ReadUInt32();
                if (izinli is not null && !izinli.Contains(disk))
                {
                    atilan++; // artık aranmayan disk
                    continue;
                }

                if (seri != 0 && seri == SeriNo(disk))
                {
                    gecerli.Add(disk);
                }
            }

            var n = r.ReadInt32();
            if (n < 0 || n > 200_000_000)
            {
                return null;
            }

            var ust = new int[n];
            for (var i = 0; i < n; i++)
            {
                ust[i] = r.ReadInt32();
                if (ust[i] >= i || ust[i] < -1)
                {
                    return null; // çocuk üstünden önce olamaz
                }
            }

            var boyut = new long[n];
            var zaman = new long[n];
            var bayrak = new byte[n];
            var uz = new ushort[n];
            for (var i = 0; i < n; i++)
            {
                boyut[i] = r.ReadInt64();
                zaman[i] = r.ReadInt64();
                bayrak[i] = r.ReadByte();
                uz[i] = r.ReadUInt16();
            }

            long karakter = 0;
            for (var i = 0; i < n; i++)
            {
                karakter += uz[i];
            }

            if (karakter > int.MaxValue / 2)
            {
                return null;
            }

            var d = new Dizin(n + 1024, (int)karakter + 65536) { OlusturmaUtc = olusturma };
            var yeni = new int[n];
            var bayt = new byte[2 * ushort.MaxValue];
            var ad = new char[ushort.MaxValue];
            for (var i = 0; i < n; i++)
            {
                var b = uz[i] * 2;
                var okunan = 0;
                while (okunan < b)
                {
                    var x = r.Read(bayt, okunan, b - okunan);
                    if (x <= 0)
                    {
                        return null;
                    }

                    okunan += x;
                }

                Buffer.BlockCopy(bayt, 0, ad, 0, b);
                var u = ust[i] < 0 ? -1 : yeni[ust[i]];
                if (ust[i] < 0 ? !gecerli.Contains(new string(ad, 0, uz[i])) : u < 0)
                {
                    yeni[i] = -1; // geçersiz diskin öğesi
                    continue;
                }

                if (u >= 0 && (bayrak[ust[i]] & Dizin.BayrakKlasor) == 0)
                {
                    return null; // üst bir dosya olamaz
                }

                yeni[i] = d.Ekle(u, ad, 0, uz[i], boyut[i], zaman[i], bayrak[i]);
            }

            int[]? bekleyen = null;
            if (yarim)
            {
                var m = r.ReadInt32();
                if (m < 0 || m > n)
                {
                    return null;
                }

                var l = new List<int>(m);
                for (var k = 0; k < m; k++)
                {
                    var i = r.ReadInt32();
                    if (i < 0 || i >= n)
                    {
                        return null;
                    }

                    // Geçersiz diskin klasörü beklenmez (o disk baştan taranır).
                    if (yeni[i] >= 0 && d.Klasor(yeni[i]))
                    {
                        l.Add(yeni[i]);
                    }
                }

                bekleyen = l.ToArray();
            }

            if (r.ReadString() != Imza)
            {
                return null;
            }

            d.ToplamlariHesapla();
            d.Bekleyen = bekleyen;
            d.KayittaAtilan = atilan;
            return d;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or EndOfStreamException or UnauthorizedAccessException or OutOfMemoryException or ArgumentException or IndexOutOfRangeException or OverflowException)
        {
            Gunluk.Hata("Dizin kaydı okunamadı", ex);
            return null;
        }
    }

    /// <summary>Diskin seri numarası (disk değişirse eski kayıt kullanılmaz); okunamazsa 0.</summary>
    public static uint DiskSeriNo(string disk)
    {
        try
        {
            var kok = Path.GetPathRoot(disk.TrimEnd('\\') + "\\");
            return !string.IsNullOrEmpty(kok) && GetVolumeInformationW(kok, null, 0, out var seri, out _, out _, null, 0) ? seri : 0;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or ArgumentException or NotSupportedException)
        {
            return 0;
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetVolumeInformationW(string lpRootPathName, StringBuilder? lpVolumeNameBuffer, int nVolumeNameSize, out uint lpVolumeSerialNumber,
        out uint lpMaximumComponentLength, out uint lpFileSystemFlags, StringBuilder? lpFileSystemNameBuffer, int nFileSystemNameSize);
}
