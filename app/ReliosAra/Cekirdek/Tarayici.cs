using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ReliosAra.Cekirdek;

/// <summary>Bir klasördeki öğe (Windows'un klasör listesinden).</summary>
internal readonly struct Oge
{
    public Oge(string ad, uint ozellik, long boyut, long zaman)
    {
        Ad = ad;
        Ozellik = ozellik;
        Boyut = boyut;
        Zaman = zaman;
    }

    public string Ad { get; }

    public uint Ozellik { get; }

    public long Boyut { get; }

    public long Zaman { get; }

    public bool Klasor => (Ozellik & 0x10) != 0;

    /// <summary>Bağlantı (junction, sembolik bağlantı): içine girilmez (döngü ve çift sayım olmasın).</summary>
    public bool Baglanti => (Ozellik & 0x400) != 0;
}

/// <summary>
/// Diski klasör klasör gezerek dizini kurar (Windows'un hızlı klasör listesi; yönetici izni gerekmez). Bağlantılara (junction,
/// sembolik bağlantı, başka bir diskin bağlandığı klasör) girilmez; Geri Dönüşüm Kutusu ve Sistem Birimi Bilgileri atlanır.
/// Erişilemeyen klasörler sessizce geçilir.
/// </summary>
internal static class Tarayici
{
    private static readonly HashSet<string> AtlananKokKlasorler = new(StringComparer.OrdinalIgnoreCase) { "$Recycle.Bin", "System Volume Information", "$WinREAgent", "Config.Msi" };

    /// <summary>
    /// Dizine alınan diskler: yalnızca çalışan Windows'un kurulu olduğu disk ("C:"). Öbür diskler ve takılı aygıtlar hiç sorulmaz
    /// (listelenmez, taranmaz, izlenmez): program onları görmez; onlardaki dosyalar aramada çıkmaz.
    /// </summary>
    public static List<string> Diskler() => new() { SistemDiski() };

    /// <summary>
    /// Çalışan Windows'un kurulu olduğu disk: Windows klasörünün diski (çoğunlukla "C:"; Windows başka bir harfe kuruluysa o harf).
    /// Bilgisayarda başka bir diskte ikinci bir Windows varsa o sayılmaz: yalnızca şu an çalışan Windows'un diski.
    /// </summary>
    public static string SistemDiski()
    {
        static string? Al(Func<string?> kaynak)
        {
            try
            {
                return kaynak();
            }
            catch (Exception ex) when (ex is ArgumentException or PlatformNotSupportedException or System.Security.SecurityException or InvalidOperationException)
            {
                return null;
            }
        }

        return SistemDiski(
            Al(() => Environment.GetFolderPath(Environment.SpecialFolder.Windows)),
            Al(() => Environment.SystemDirectory),
            Al(() => Environment.GetEnvironmentVariable("SystemDrive")));
    }

    /// <summary>Adaylardan (Windows klasörü, sistem klasörü, SystemDrive) disk harfiyle başlayan ilki; hiçbiri uymuyorsa "C:".</summary>
    internal static string SistemDiski(params string?[] adaylar)
    {
        foreach (var a in adaylar)
        {
            if (DiskAdi(a) is { } d)
            {
                return d;
            }
        }

        return "C:";
    }

    /// <summary>Yolun diski, büyük harfle ("c:\\windows" → "C:"); yol disk harfiyle başlamıyorsa (boş, ağ yolu…) null.</summary>
    internal static string? DiskAdi(string? yol)
    {
        if (yol is null || yol.Length < 2 || yol[1] != ':' || (yol.Length > 2 && yol[2] != '\\' && yol[2] != '/'))
        {
            return null;
        }

        var harf = yol[0] >= 'a' && yol[0] <= 'z' ? (char)(yol[0] - 32) : yol[0];
        return harf >= 'A' && harf <= 'Z' ? harf + ":" : null;
    }

    /// <summary>Denetimler için: her klasör taranmadan önce çağrılır (taramayı yavaşlatıp yarıda kesebilmek için). Programda null.</summary>
    internal static Action? KlasorBasina { get; set; }

    /// <summary>Denetimler için: Windows'un klasör listesinin yerine (Linux'ta deneme). Programda null.</summary>
    internal static Func<string, List<Oge>, bool>? ListeleYerine { get; set; }

    /// <summary>Kök klasörde atlanacak mı (yalnızca diskin kökündeki bu adlar).</summary>
    public static bool Atlanir(string ad) => AtlananKokKlasorler.Contains(ad);

    /// <summary>
    /// Bulut eşitleme yer tutucusunun etiketi mi (OneDrive ve benzerleri: IO_REPARSE_TAG_CLOUD, CLOUD_1-F = 0x9000?01A). Windows bu
    /// klasörleri bazı programlara "yeniden ayrıştırma noktası" olarak gösterir; ama bağlantı değildirler (başka bir yeri göstermezler).
    /// </summary>
    internal static bool BulutYerTutucu(uint etiket) => (etiket & 0xFFFF0FFF) == 0x9000001A;

    /// <summary>Windows'un verdiği özellikler; bulut yer tutucusunun "yeniden ayrıştırma noktası" işareti kaldırılır (olağan klasör / dosya).</summary>
    internal static uint Ozellik(uint ozellik, uint etiket) =>
        (ozellik & 0x400) != 0 && BulutYerTutucu(etiket) ? ozellik & ~0x400u : ozellik;

    /// <summary>Klasörün öğeleri. Okunamazsa boş liste ve false.</summary>
    public static bool Listele(string klasor, List<Oge> hedef)
    {
        hedef.Clear();
        if (ListeleYerine is { } yerine)
        {
            return yerine(klasor, hedef);
        }

        var yol = UzunYol(klasor.TrimEnd('\\') + "\\*");
        using var h = FindFirstFileExW(yol, 1 /* FindExInfoBasic */, out var v, 0, IntPtr.Zero, 2 /* FIND_FIRST_EX_LARGE_FETCH */);
        if (h.IsInvalid)
        {
            return false;
        }

        do
        {
            var ad = v.cFileName;
            if (ad == "." || ad == ".." || string.IsNullOrEmpty(ad))
            {
                continue;
            }

            var boyut = ((long)v.nFileSizeHigh << 32) | v.nFileSizeLow;
            var zaman = ((long)v.ftLastWriteTime.dwHighDateTime << 32) | v.ftLastWriteTime.dwLowDateTime;
            // dwReserved0: "yeniden ayrıştırma noktası" ise etiketi (bulut yer tutucusu bağlantı sayılmaz, içine girilir).
            hedef.Add(new Oge(ad, Ozellik(v.dwFileAttributes, v.dwReserved0), boyut, zaman));
        }
        while (FindNextFileW(h, out v));

        return true;
    }

    /// <summary>
    /// Yolun üst klasörü, Path.GetDirectoryName gibi ("C:\a\b" → "C:\a", "C:\a" → "C:\", "C:\" → null). Adında Windows'un yasakladığı
    /// karakter (", &lt;, &gt;, |, denetim karakteri) olan öğede de çalışır: böyle adlar diskte olabilir (ör. Linux'ta NTFS diske yazılmış
    /// "a|b.txt") ve .NET Framework'ün Path işlevleri onlarda hata verir (canlı güncelleme her seferinde bütün diskleri yeniden taratıyordu).
    /// </summary>
    internal static string? Ust(string yol)
    {
        if (Path.DirectorySeparatorChar == '\\')
        {
            try
            {
                return Path.GetDirectoryName(yol);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                // aşağıda elle
            }
        }

        var k = yol.LastIndexOf('\\');
        if (k < 0 || (yol.Length == 3 && yol[1] == ':' && k == 2))
        {
            return null;
        }

        return k == 2 && yol[1] == ':' ? yol.Substring(0, 3) : yol.Substring(0, k);
    }

    /// <summary>Adın uzantısı (".jpg"; yoksa ""), Path.GetExtension gibi; yasak karakterli adda da hata vermez (bkz. <see cref="Ust"/>).</summary>
    internal static string Uzanti(string ad)
    {
        var n = ad.LastIndexOf('.');
        return n >= 0 && n < ad.Length - 1 && ad.IndexOf('\\', n) < 0 && ad.IndexOf('/', n) < 0 ? ad.Substring(n) : "";
    }

    /// <summary>
    /// Kısa (8.3) ad içeren yolun uzun adlı hâli ("C:\Users\KULLAN~1\Belgeler" → "C:\Users\Kullanıcı\Belgeler"). Windows'un değişiklik
    /// bildirimi, değişikliği yapan program kısa adı kullandıysa yolu kısa adla verir; dizinde ise uzun adlar var. Yol yoksa ya da kısa ad
    /// yoksa null.
    /// </summary>
    internal static string? UzunAd(string yol)
    {
        if (Path.DirectorySeparatorChar != '\\' || yol.IndexOf('~') < 0)
        {
            return null;
        }

        try
        {
            var sb = new StringBuilder(32768);
            var n = GetLongPathNameW(UzunYol(yol), sb, sb.Capacity);
            if (n == 0 || n >= sb.Capacity)
            {
                return null;
            }

            var s = sb.ToString();
            return s.StartsWith(@"\\?\UNC\", StringComparison.Ordinal) ? @"\\" + s.Substring(8) : s.StartsWith(@"\\?\", StringComparison.Ordinal) ? s.Substring(4) : s;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    /// <summary>Uzun yollar için "\\?\" öneki (Windows'un 260 karakter sınırı olmasın).</summary>
    public static string UzunYol(string yol) =>
        yol.StartsWith(@"\\?\", StringComparison.Ordinal) ? yol : yol.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + yol.Substring(2) : @"\\?\" + yol;

    /// <summary>Bir diski baştan sona tarar ve dizine ekler. İlerleme: taranan öğe sayısı.</summary>
    public static void DiskiTara(Dizin d, string disk, Action<int>? ilerleme, CancellationToken iptal)
    {
        var yigin = new Stack<(int Ust, string Yol, bool Kok)>();
        DiskiBaslat(d, disk, yigin);
        KlasoruTara(d, yigin, ilerleme, iptal);
    }

    /// <summary>Diskin kökünü dizine ekler ve taranacak klasörler sırasına koyar.</summary>
    public static void DiskiBaslat(Dizin d, string disk, Stack<(int Ust, string Yol, bool Kok)> yigin) =>
        yigin.Push((d.Ekle(-1, disk, true, 0, 0, 0x10), disk + "\\", true));

    /// <summary>Klasörü ve (bağlantı olmayan) alt klasörlerini derinlemesine tarar; öğeleri <paramref name="ust"/> altına ekler.</summary>
    public static void KlasoruTara(Dizin d, int ust, string yol, bool kok, Action<int>? ilerleme, CancellationToken iptal)
    {
        var yigin = new Stack<(int Ust, string Yol, bool Kok)>();
        yigin.Push((ust, yol, kok));
        KlasoruTara(d, yigin, ilerleme, iptal);
    }

    /// <summary>
    /// Sıradaki klasörleri ve (bağlantı olmayan) alt klasörlerini derinlemesine tarar. İptal edilirse henüz taranmamış klasörler sırada
    /// kalır: her klasör ya bütünüyle taranmış (öğeleri dizinde, alt klasörleri sırada) ya da sıradadır (yarım kalan ilk tarama oradan sürer).
    /// </summary>
    public static void KlasoruTara(Dizin d, Stack<(int Ust, string Yol, bool Kok)> yigin, Action<int>? ilerleme, CancellationToken iptal)
    {
        var liste = new List<Oge>(256);
        var sayac = 0;
        while (yigin.Count > 0)
        {
            iptal.ThrowIfCancellationRequested();
            KlasorBasina?.Invoke();
            var (u, y, k) = yigin.Pop();
            if (!Listele(y, liste))
            {
                continue;
            }

            foreach (var o in liste)
            {
                if (k && o.Klasor && Atlanir(o.Ad))
                {
                    continue;
                }

                var i = d.Ekle(u, o.Ad, o.Klasor, o.Boyut, o.Zaman, o.Ozellik);
                if (o.Klasor && !o.Baglanti)
                {
                    yigin.Push((i, y.TrimEnd('\\') + "\\" + o.Ad, false));
                }
            }

            sayac += liste.Count;
            if (sayac >= 20000)
            {
                ilerleme?.Invoke(sayac);
                sayac = 0;
            }
        }

        if (sayac > 0)
        {
            ilerleme?.Invoke(sayac);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DosyaZamani
    {
        public uint dwLowDateTime;
        public uint dwHighDateTime;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Win32FindData
    {
        public uint dwFileAttributes;
        public DosyaZamani ftCreationTime;
        public DosyaZamani ftLastAccessTime;
        public DosyaZamani ftLastWriteTime;
        public uint nFileSizeHigh;
        public uint nFileSizeLow;
        public uint dwReserved0;
        public uint dwReserved1;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string cFileName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)]
        public string cAlternateFileName;
    }

    private sealed class AramaTutamaci : SafeHandleZeroOrMinusOneIsInvalid
    {
        public AramaTutamaci()
            : base(true)
        {
        }

        protected override bool ReleaseHandle() => FindClose(handle);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern AramaTutamaci FindFirstFileExW(string lpFileName, int fInfoLevelId, out Win32FindData lpFindFileData, int fSearchOp, IntPtr lpSearchFilter, int dwAdditionalFlags);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FindNextFileW(AramaTutamaci hFindFile, out Win32FindData lpFindFileData);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FindClose(IntPtr hFindFile);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetLongPathNameW(string lpszShortPath, StringBuilder lpszLongPath, int cchBuffer);
}
