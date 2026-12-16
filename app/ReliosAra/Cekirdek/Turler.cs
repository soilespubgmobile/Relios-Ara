namespace ReliosAra.Cekirdek;

/// <summary>Dosya türleri (uzantıya göre): aramada süzgeç olarak kullanılır.</summary>
internal static class Turler
{
    public const byte Diger = 0;
    public const byte Klasor = 1;
    public const byte Video = 2;
    public const byte Resim = 3;
    public const byte Ses = 4;
    public const byte Belge = 5;
    public const byte Arsiv = 6;
    public const byte Program = 7;

    /// <summary>Uzantının en çok uzunluğu (karakter); her karakter 6 bitle bir sayıya sığar (a-z, 0-9).</summary>
    private const int EnUzun = 10;

    private static readonly Dictionary<ulong, byte> Uzantilar = Kur();

    private static Dictionary<ulong, byte> Kur()
    {
        var d = new Dictionary<ulong, byte>();
        void Ekle(byte t, string liste)
        {
            foreach (var u in liste.Split(' '))
            {
                var a = u.ToCharArray();
                var k = Anahtar(a, 0, a.Length);
                if (k == 0)
                {
                    throw new InvalidOperationException("Uzantı listeye sığmıyor: " + u);
                }

                d[k] = t;
            }
        }

        Ekle(Video, "mp4 mov mkv avi wmv webm m4v ts mts m2ts flv 3gp 3g2 mpg mpeg vob ogv mxf divx");
        Ekle(Resim, "jpg jpeg png gif bmp webp heic heif tif tiff raw cr2 cr3 nef arw dng svg ico psd avif jfif");
        Ekle(Ses, "mp3 wav flac aac m4a ogg opus wma aiff aif mid midi ac3 amr");
        Ekle(Belge, "pdf doc docx xls xlsx ppt pptx txt rtf odt ods odp csv md epub xps");
        Ekle(Arsiv, "zip rar 7z tar gz bz2 xz iso cab tgz zst");
        Ekle(Program, "exe msi bat cmd ps1 lnk appx msix msixbundle");
        return d;
    }

    /// <summary>Katlanmış uzantının sayısı (bellek ayırmadan aranır); listede olamayacak karakter ya da uzunlukta 0.</summary>
    private static ulong Anahtar(char[] a, int bas, int uzun)
    {
        if (uzun < 1 || uzun > EnUzun)
        {
            return 0;
        }

        ulong k = 0;
        for (var i = 0; i < uzun; i++)
        {
            var c = a[bas + i];
            ulong v;
            if (c >= 'a' && c <= 'z')
            {
                v = (ulong)(c - 'a' + 1);
            }
            else if (c >= '0' && c <= '9')
            {
                v = (ulong)(c - '0' + 27);
            }
            else
            {
                return 0;
            }

            k = (k << 6) | v;
        }

        return k;
    }

    /// <summary>Katlanmış (küçük harf) addan tür.</summary>
    public static byte Bul(char[] katlanmis, int bas, int uzun)
    {
        var nokta = -1;
        for (var i = bas + uzun - 1; i > bas && i >= bas + uzun - (EnUzun + 1); i--)
        {
            if (katlanmis[i] == '.')
            {
                nokta = i;
                break;
            }
        }

        if (nokta < 0 || nokta == bas + uzun - 1)
        {
            return Diger;
        }

        var k = Anahtar(katlanmis, nokta + 1, bas + uzun - nokta - 1);
        return k != 0 && Uzantilar.TryGetValue(k, out var t) ? t : Diger;
    }

    public static string Ad(byte t) => t switch
    {
        Klasor => "Klasör",
        Video => "Video",
        Resim => "Resim",
        Ses => "Ses",
        Belge => "Belge",
        Arsiv => "Arşiv",
        Program => "Program",
        _ => "Dosya",
    };
}
