using System.Reflection;

namespace ReliosAra.Cekirdek;

internal static class Sabitler
{
    public const string Ad = "Relios Ara";

    /// <summary>Kullanıcının klasörü: %LOCALAPPDATA%\Relios Ara (dizin, ayarlar, günlük).</summary>
    public const string KlasorAdi = "Relios Ara";

    public static string Surum
    {
        get
        {
            var v = typeof(Sabitler).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (string.IsNullOrEmpty(v))
            {
                v = typeof(Sabitler).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
            }

            var arti = v!.IndexOf('+');
            return arti >= 0 ? v.Substring(0, arti) : v;
        }
    }
}
