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
/// Diskleri klasör klasör gezerek dizini kurar (Windows'un hızlı klasör listesi; yönetici izni gerekmez). Bağlantılara (junction,
/// sembolik bağlantı) girilmez; Geri Dönüşüm Kutusu ve Sistem Birimi Bilgileri atlanır. Erişilemeyen klasörler sessizce geçilir.
/// </summary>
internal static class Tarayici
{
    private static readonly HashSet<string> AtlananKokKlasorler = new(StringComparer.OrdinalIgnoreCase) { "$Recycle.Bin", "System Volume Information", "$WinREAgent", "Config.Msi" };

    /// <summary>Dizine alınan diskler: sabit, hazır diskler.</summary>
    public static List<string> Diskler()
    {
        var l = new List<string>();
        foreach (var d in DriveInfo.GetDrives())
        {
            try
            {
                if (d.DriveType == DriveType.Fixed && d.IsReady)
                {
                    l.Add(d.Name.Substring(0, 2).ToUpperInvariant());
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // hazır değil
            }
        }

        return l;
    }

    /// <summary>Kök klasörde atlanacak mı (yalnızca diskin kökündeki bu adlar).</summary>
    public static bool Atlanir(string ad) => AtlananKokKlasorler.Contains(ad);

    /// <summary>Klasörün öğeleri. Okunamazsa boş liste ve false.</summary>
    public static bool Listele(string klasor, List<Oge> hedef)
    {
        hedef.Clear();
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
            hedef.Add(new Oge(ad, v.dwFileAttributes, boyut, zaman));
        }
        while (FindNextFileW(h, out v));

        return true;
    }

    /// <summary>Uzun yollar için "\\?\" öneki (Windows'un 260 karakter sınırı olmasın).</summary>
    public static string UzunYol(string yol) =>
        yol.StartsWith(@"\\?\", StringComparison.Ordinal) ? yol : yol.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + yol.Substring(2) : @"\\?\" + yol;

    /// <summary>Bir diski baştan sona tarar ve dizine ekler. İlerleme: taranan öğe sayısı.</summary>
    public static void DiskiTara(Dizin d, string disk, Action<int>? ilerleme, CancellationToken iptal)
    {
        var kok = d.Ekle(-1, disk, true, 0, 0, 0x10);
        KlasoruTara(d, kok, disk + "\\", true, ilerleme, iptal);
    }

    /// <summary>Klasörü ve (bağlantı olmayan) alt klasörlerini derinlemesine tarar; öğeleri <paramref name="ust"/> altına ekler.</summary>
    public static void KlasoruTara(Dizin d, int ust, string yol, bool kok, Action<int>? ilerleme, CancellationToken iptal)
    {
        var yigin = new Stack<(int Ust, string Yol, bool Kok)>();
        yigin.Push((ust, yol, kok));
        var liste = new List<Oge>(256);
        var sayac = 0;
        while (yigin.Count > 0)
        {
            iptal.ThrowIfCancellationRequested();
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
}
