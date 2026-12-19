using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ReliosAra.Cekirdek;

namespace ReliosAra.Arayuz;

/// <summary>Windows'un kendi simgeleri (uzantıya göre; diske dokunmadan) ve dosya açma / klasörde gösterme.</summary>
internal static class Kabuk
{
    private static readonly Dictionary<string, ImageSource?> Simgeler = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Uzantının küçük simgesi (klasör için "|klasor"). Alınamazsa null.</summary>
    public static ImageSource? Simge(string ad, bool klasor)
    {
        var anahtar = klasor ? "|klasor" : (Tarayici.Uzanti(ad) is { Length: > 0 } u ? u : "|dosya"); // Path.GetExtension yasak karakterli adda hata verir
        if (Simgeler.TryGetValue(anahtar, out var s))
        {
            return s;
        }

        s = null;
        try
        {
            var bilgi = new ShFileInfo();
            var ornek = klasor ? "klasor" : "dosya" + (anahtar.StartsWith("|", StringComparison.Ordinal) ? "" : anahtar);
            var r = SHGetFileInfoW(ornek, klasor ? 0x10u : 0x80u, ref bilgi, (uint)Marshal.SizeOf<ShFileInfo>(), 0x100 | 0x1 | 0x10); // SHGFI_ICON | SMALLICON | USEFILEATTRIBUTES
            if (r != IntPtr.Zero && bilgi.hIcon != IntPtr.Zero)
            {
                try
                {
                    var b = Imaging.CreateBitmapSourceFromHIcon(bilgi.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    b.Freeze();
                    s = b;
                }
                finally
                {
                    DestroyIcon(bilgi.hIcon);
                }
            }
        }
        catch (Exception ex) when (ex is COMException or ArgumentException or ExternalException)
        {
            Gunluk.Hata("Simge", ex);
        }

        if (Simgeler.Count < 2000)
        {
            Simgeler[anahtar] = s;
        }

        return s;
    }

    /// <summary>Dosyayı (ya da klasörü) Windows'ta varsayılan programıyla açar.</summary>
    /// <summary>Adında Windows'un yasakladığı karakter olan öğe (ör. Linux'ta NTFS diske yazılmış): Windows programları onu açamaz.</summary>
    internal const string YasakKarakter = "Bu öğenin adında Windows'un desteklemediği bir karakter var (\", <, >, | ya da denetim karakteri): Windows programları onu açamaz.";

    public static string? Ac(string yol)
    {
        try
        {
            if (yol.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                return YasakKarakter;
            }

            if (!File.Exists(yol) && !Directory.Exists(yol))
            {
                return "Bu öğe artık yok (taşınmış ya da silinmiş olabilir).";
            }

            var bilgi = new System.Diagnostics.ProcessStartInfo(yol) { UseShellExecute = true };
            // Gezgin'deki çift tık gibi, açılan program ya da betik kendi klasöründe başlar. Yoksa Relios Ara'nın o anki çalışma klasöründe
            // başlardı: dosyalarını göreli yolla arayan program onları bulamaz, .bat / .cmd dosyası yanlış klasörde çalışırdı.
            if (File.Exists(yol) && Tarayici.Ust(yol) is { Length: > 0 } klasor && Directory.Exists(klasor))
            {
                bilgi.WorkingDirectory = klasor;
            }

            using var p = System.Diagnostics.Process.Start(bilgi);
            return null;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException or ArgumentException or NotSupportedException)
        {
            Gunluk.Hata("Açma", ex);
            return "Açılamadı: " + ex.Message;
        }
    }

    /// <summary>Gezgin'de, öğe seçili olarak klasörünü açar.</summary>
    public static string? KlasordeGoster(string yol)
    {
        try
        {
            var gezgin = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            string arg;
            if (File.Exists(yol) || Directory.Exists(yol))
            {
                arg = "/select,\"" + yol + "\"";
            }
            else if (Tarayici.Ust(yol) is { } ust && Directory.Exists(ust)) // adı yasak karakterliyse de bulunduğu klasör açılır
            {
                arg = "\"" + ust + "\"";
            }
            else
            {
                return "Bu öğe artık yok (taşınmış ya da silinmiş olabilir).";
            }

            using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(gezgin, arg) { UseShellExecute = false });
            return null;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException or ArgumentException or NotSupportedException)
        {
            Gunluk.Hata("Klasörde göster", ex);
            return "Gezgin açılamadı: " + ex.Message;
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShFileInfo
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string szTypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfoW(string pszPath, uint dwFileAttributes, ref ShFileInfo psfi, uint cbFileInfo, uint uFlags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
