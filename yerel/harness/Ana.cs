using System.Diagnostics;
using ReliosAra.Cekirdek;
using ReliosAra.Kontrol;

namespace Harness;

/// <summary>
/// Linux'ta: birim denetimleri, yarım kalan ilk taramanın sürdürülmesi ve önceki sürümün (bütün diskleri tutan) kaydından geçiş
/// (Windows'un klasör listesi yerine .NET'inki).
/// </summary>
internal static class Ana
{
    private static int Main(string[] args)
    {
        var r = new Rapor(args.Length > 0 ? args[0] : "/home/claude/ara-rapor.txt");
        BirimDenetimleri.Calistir(r);
        Yarim(r);
        var onceki = Kayit.SeriNo;
        Kayit.SeriNo = _ => 1;
        Tarayici.ListeleYerine = Listele;
        try
        {
            BirimDenetimleri.EskiKayit(r);
            BirimDenetimleri.YarimTaramaHatasi(r);
            BirimDenetimleri.DenetimSurerkenCanli(r);
        }
        finally
        {
            Tarayici.ListeleYerine = null;
            Kayit.SeriNo = onceki;
        }

        r.Kapat();
        Console.WriteLine("Doğru " + r.DogruSayisi + ", hata " + r.HataSayisi);
        return r.HataSayisi == 0 ? 0 : 1;
    }

    private static bool Bekle(Func<bool> kosul, int ms)
    {
        var saat = Stopwatch.StartNew();
        while (!kosul())
        {
            if (saat.ElapsedMilliseconds > ms)
            {
                return false;
            }

            Thread.Sleep(20);
        }

        return true;
    }

    /// <summary>Windows'un klasör listesi yerine (Linux): .NET'in listesi.</summary>
    private static bool Listele(string klasor, List<Oge> hedef)
    {
        var yol = klasor.Replace('\\', '/').TrimEnd('/');
        if (!Directory.Exists(yol))
        {
            return false;
        }

        foreach (var e in new DirectoryInfo(yol).EnumerateFileSystemInfos())
        {
            var k = (e.Attributes & FileAttributes.Directory) != 0;
            hedef.Add(new Oge(e.Name, k ? 0x10u : 0x20u, k ? 0 : ((FileInfo)e).Length, e.LastWriteTimeUtc.ToFileTimeUtc()));
        }

        return true;
    }

    private static void Yarim(Rapor r)
    {
        Tarayici.ListeleYerine = Listele;
        var onceki = Kayit.SeriNo;
        Kayit.SeriNo = _ => 1;
        var kok = Path.Combine(Path.GetTempPath(), "relios-ara-yarim-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        var kayit = kok + ".bin";
        try
        {
            for (var i = 0; i < 300; i++)
            {
                var k = Path.Combine(kok, "klasör " + i.ToString("000", CultureInfo.InvariantCulture));
                Directory.CreateDirectory(Path.Combine(k, "alt"));
                File.WriteAllText(Path.Combine(k, "a.txt"), "a");
                File.WriteAllText(Path.Combine(k, "b.txt"), "b");
                File.WriteAllText(Path.Combine(k, "alt", "c.txt"), "c");
            }

            Tarayici.KlasorBasina = () => Thread.Sleep(3);
            var m1 = new Merkez(new[] { kok }) { KayitYolu = kayit };
            _ = m1.Baslat(kayittanYukle: false, kaydet: true);
            r.Dogru(Bekle(() => m1.Dizin.Sayi >= 600, 60000) && !m1.Hazir, "linux yarım: ilk tarama sürerken kapatılıyor (" + m1.Dizin.Sayi + " öğe)");
            m1.Dispose();
            m1.KaydetGerekirse();
            Tarayici.KlasorBasina = null;
            var okunan = Kayit.Oku(kayit);
            r.Dogru(okunan?.Bekleyen is { Length: > 0 }, "linux yarım: kaldığı yer kaydedildi (" + okunan?.Sayi + " öğe, " + okunan?.Bekleyen?.Length + " klasör bekliyor)");
            File.WriteAllText(Path.Combine(kok, "kapalıyken eklendi.txt"), "k");

            var m2 = new Merkez(new[] { kok }) { KayitYolu = kayit };
            _ = m2.Baslat(kayittanYukle: true, kaydet: true);
            r.Dogru(Bekle(() => !m2.Yukleniyor && m2.Dizin.Sayi >= (okunan?.Sayi ?? int.MaxValue), 10000), "linux yarım: kaydedilenler açılışta hemen var");
            r.Dogru(Bekle(() => m2.Surduruldu, 10000), "linux yarım: kaldığı yerden sürdü");
            r.Dogru(Bekle(() => m2.BitenTarama >= 2 && !m2.Taraniyor, 60000), "linux yarım: bitti, ardından denetlendi (" + m2.BitenTarama + " tarama)");
            var diskte = Directory.EnumerateFileSystemEntries(kok, "*", SearchOption.AllDirectories).Select(p => p.Substring(kok.Length + 1)).ToList();
            var d = m2.Dizin;
            var eksik = diskte.Where(p => d.Bul(kok + "\\" + p.Replace('/', '\\')) < 0).ToList();
            r.Dogru(eksik.Count == 0, "linux yarım: diskteki her öğe dizinde (eksik " + eksik.Count + (eksik.Count > 0 ? ": " + eksik[0] : "") + ")");
            r.Esit(d.Canli, diskte.Count + 1, "linux yarım: kopya yok (öğeler + kök)");
            r.Dogru(Kayit.Oku(kayit) is { Bekleyen: null }, "linux yarım: kayıt tamam");
            m2.Dispose();

            // Kapanışta ilk tarama bitmişse yarım kayıt yazılmaz; tamam kayıt sonraki açılışta tamam yüklenir.
            var m3 = new Merkez(new[] { kok }) { KayitYolu = kayit };
            _ = m3.Baslat(kayittanYukle: true, kaydet: true);
            r.Dogru(Bekle(() => m3.Hazir && !m3.Yukleniyor, 10000) && !m3.Surduruldu, "linux: tamam kayıt sürdürülmeden yüklendi");
            m3.Dispose();
        }
        finally
        {
            Tarayici.KlasorBasina = null;
            Tarayici.ListeleYerine = null;
            Kayit.SeriNo = onceki;
            try
            {
                Directory.Delete(kok, true);
                File.Delete(kayit);
            }
            catch (IOException)
            {
            }
        }
    }
}
