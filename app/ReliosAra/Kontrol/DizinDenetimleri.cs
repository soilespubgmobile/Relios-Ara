using System.Diagnostics;
using System.Runtime.InteropServices;
using ReliosAra.Cekirdek;

namespace ReliosAra.Kontrol;

/// <summary>
/// Gerçek diskle denetimler (Windows):
///   1) Denetim ağacı (Türkçe adlar, uzun yol, bağlantı döngüsü, gizli / salt okunur, büyük dosya, boş klasör, çok dosya): dizin
///      Windows'un bağımsız listesiyle birebir aynı mı.
///   2) Canlı güncelleme: dosya / klasör ekleme, büyütme, ad değiştirme (harf değişikliği dahil), taşıma, silme, çok dosya,
///      tarama sırasında gelen değişiklik; program kapanınca hiçbir şey çalışmıyor.
///   3) Kayıt: gerçek diskin seri numarasıyla yazma / okuma; yarım kalan ilk tarama; önceki sürümün bütün diskleri tutan kaydı.
///   4) Windows'un kurulu olduğu disk (yalnızca o aranır): tarama süresi, bellek, rastgele klasörlerde bağımsız listeyle karşılaştırma,
///      arama ve sıralama hızı, kayıt; makinede başka sabit disk varsa oradaki dosyalar dizine girmiyor, orası izlenmiyor.
/// </summary>
internal static class DizinDenetimleri
{
    public static void Calistir(Rapor r)
    {
        var kok = UzunAd(Path.Combine(Path.GetTempPath(), "relios-ara-agac-" + Guid.NewGuid().ToString("N").Substring(0, 8)));
        Directory.CreateDirectory(kok);
        kok = UzunAd(kok);
        r.Yaz("Denetim ağacı: " + kok);
        try
        {
            AgacKur(r, kok);
            AgacTaramasi(r, kok);
            CanliDenetim(r, kok);
        }
        finally
        {
            Sil(kok);
        }

        YarimTarama(r);
        BirimDenetimleri.EskiKayit(r, UzunAd(Path.GetTempPath()));
        BirimDenetimleri.YarimTaramaHatasi(r, UzunAd(Path.GetTempPath()));
        BirimDenetimleri.DenetimSurerkenCanli(r, UzunAd(Path.GetTempPath()));
        TamDisk(r);
    }

    // ------------------------------------------------------------------ yarım kalan ilk tarama

    /// <summary>
    /// İlk tarama bitmeden kapatılınca kaldığı yer kaydedilir; sonraki açılışta kaydedilenler hemen aranır, tarama oradan sürer, sonra
    /// diskler bir kez denetlenir (kapalıyken olan değişiklikler için). Sonunda dizin diskle aynı olmalı: eksik ve kopya öğe yok.
    /// </summary>
    private static void YarimTarama(Rapor r)
    {
        var kok = UzunAd(Path.Combine(Path.GetTempPath(), "relios-ara-yarim-" + Guid.NewGuid().ToString("N").Substring(0, 8)));
        var kayit = Path.Combine(Klasorler.Kok, "yarim-denetim.bin");
        Directory.CreateDirectory(kok);
        kok = UzunAd(kok);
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

            // Tarama yavaşlatılır (her klasörden önce kısa bekleme): yarıda kapatılabilsin.
            Tarayici.KlasorBasina = () => Thread.Sleep(3);
            var m1 = new Merkez(new[] { kok }) { KayitYolu = kayit };
            _ = m1.Baslat(kayittanYukle: false, kaydet: true);
            r.Dogru(Bekle(() => m1.Dizin.Sayi >= 600, 60000) && !m1.Hazir, "yarım: ilk tarama sürerken (" + m1.Dizin.Sayi.ToString(CultureInfo.InvariantCulture) + " öğe) kapatılıyor");
            m1.Dispose();
            m1.KaydetGerekirse();
            Tarayici.KlasorBasina = null;
            var okunan = Kayit.Oku(kayit);
            r.Dogru(!m1.Hazir && okunan?.Bekleyen is { Length: > 0 },
                "yarım: kaldığı yer kaydedildi (" + (okunan?.Sayi ?? 0).ToString(CultureInfo.InvariantCulture) + " öğe, " +
                (okunan?.Bekleyen?.Length ?? 0).ToString(CultureInfo.InvariantCulture) + " klasör bekliyor)");

            // Program kapalıyken, önceden taranmış yerde değişiklik: sürdürülen taramadan sonraki denetimde bulunmalı.
            File.WriteAllText(Path.Combine(kok, "kapalıyken eklendi.txt"), "k");

            var m2 = new Merkez(new[] { kok }) { KayitYolu = kayit };
            _ = m2.Baslat(kayittanYukle: true, kaydet: true);
            // Kayıt okunurken "Yenile" (F5): tarama başlamamalı (başlasaydı yarım kayıt sürdürülmeden bellekte kalırdı); okuma bitince zaten başlar.
            _ = m2.TaraAsync();
            r.Dogru(Bekle(() => !m2.Yukleniyor && m2.Dizin.Sayi >= (okunan?.Sayi ?? int.MaxValue), 10000), "yarım: kaydedilenler açılışta hemen aranabilir");
            r.Dogru(Bekle(() => m2.Surduruldu, 10000), "yarım: ilk tarama kaldığı yerden sürdü");
            r.Dogru(Bekle(() => m2.BitenTarama >= 2 && !m2.Taraniyor, 60000), "yarım: tarama bitti, ardından diskler bir kez denetlendi");
            var beklenen = Bagimsiz(kok);
            Karsilastir(r, "yarım: sürdürülen taramadan sonra", beklenen, Dizindeki(m2.Dizin, kok));
            r.Esit(m2.Dizin.Canli, beklenen.Count + 1, "yarım: kopya öğe yok (diskteki öğeler + kök)");
            r.Dogru(m2.Dizin.Bul(Path.Combine(kok, "kapalıyken eklendi.txt")) >= 0, "yarım: kapalıyken eklenen dosya denetimde bulundu");
            r.Dogru(Kayit.Oku(kayit) is { Bekleyen: null }, "yarım: tarama bitince kayıt tamam");
            m2.Dispose();
        }
        finally
        {
            Tarayici.KlasorBasina = null;
            try
            {
                File.Delete(kayit);
            }
            catch (IOException)
            {
            }

            Sil(kok);
        }
    }

    // ------------------------------------------------------------------ denetim ağacı

    private static string UzunYol(string yol) => Tarayici.UzunYol(yol);

    private static void AgacKur(Rapor r, string kok)
    {
        void Dosya(string goreli, string icerik)
        {
            var yol = UzunYol(Path.Combine(kok, goreli));
            Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
            File.WriteAllText(yol, icerik, new UTF8Encoding(false));
        }

        Dosya("Belgeler\\Fatura Ocak 2024.pdf", new string('x', 1234));
        Dosya("Belgeler\\Alt Klasör ğüşiöç ĞÜŞİÖÇ\\Rapor.DOCX", "rapor");
        Dosya("Belgeler\\Alt Klasör ğüşiöç ĞÜŞİÖÇ\\noktalı.ad.v2.txt", "1");
        Dosya("uzantısız", "u");
        Dosya(".gizli klasör\\x.txt", "x");
        Dosya("gizli.txt", "g");
        File.SetAttributes(UzunYol(Path.Combine(kok, "gizli.txt")), FileAttributes.Hidden);
        Dosya("salt okunur.txt", "s");
        File.SetAttributes(UzunYol(Path.Combine(kok, "salt okunur.txt")), FileAttributes.ReadOnly);
        Directory.CreateDirectory(UzunYol(Path.Combine(kok, "Boş Klasör")));
        Directory.CreateDirectory(UzunYol(Path.Combine(kok, "Videolar")));
        using (var fs = new FileStream(UzunYol(Path.Combine(kok, "Videolar", "tatil 4K.mp4")), FileMode.CreateNew))
        {
            fs.SetLength(3L * 1024 * 1024 * 1024 + 12345); // 3 GB (diske yazılmaz; int'e sığmayan boyut)
        }

        // Uzun yol (260 karakteri aşan).
        var uzun = Path.Combine(kok, "uzun");
        for (var i = 0; i < 6; i++)
        {
            uzun = Path.Combine(uzun, "klasör-" + i.ToString(CultureInfo.InvariantCulture) + "-" + new string('ç', 40));
        }

        Directory.CreateDirectory(UzunYol(uzun));
        File.WriteAllText(UzunYol(Path.Combine(uzun, "derindeki dosya.txt")), "derin");
        r.Dogru(Path.Combine(uzun, "derindeki dosya.txt").Length > 300, "ağaç: uzun yol " + Path.Combine(uzun, "derindeki dosya.txt").Length.ToString(CultureInfo.InvariantCulture) + " karakter");

        // Çok dosya.
        var cok = UzunYol(Path.Combine(kok, "Çok"));
        Directory.CreateDirectory(cok);
        for (var i = 0; i < 3000; i++)
        {
            File.WriteAllText(Path.Combine(cok, "dosya " + i.ToString("D4", CultureInfo.InvariantCulture) + ".dat"), i.ToString(CultureInfo.InvariantCulture));
        }

        // Bağlantı (junction) kendi üst klasörüne: tarama içine girmemeli (döngü).
        var baglanti = Path.Combine(kok, "bağlantı döngü");
        var cmd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe");
        using (var p = Process.Start(new ProcessStartInfo(cmd, "/c mklink /J \"" + baglanti + "\" \"" + kok + "\"") { UseShellExecute = false, CreateNoWindow = true }))
        {
            p!.WaitForExit(20000);
        }

        r.Dogru(Directory.Exists(baglanti) && (File.GetAttributes(baglanti) & FileAttributes.ReparsePoint) != 0, "ağaç: bağlantı (junction) kuruldu");
    }

    /// <summary>Windows'un bağımsız listesi (bağlantıların içine girmeden): göreli yol → (klasör mü, boyut, zaman).</summary>
    private static Dictionary<string, (bool Klasor, long Boyut, long Zaman)> Bagimsiz(string kok)
    {
        var d = new Dictionary<string, (bool, long, long)>(StringComparer.Ordinal);
        var yigin = new Stack<string>();
        yigin.Push("");
        while (yigin.Count > 0)
        {
            var goreli = yigin.Pop();
            IEnumerable<FileSystemInfo> ogeler;
            try
            {
                ogeler = new DirectoryInfo(UzunYol(goreli.Length == 0 ? kok : Path.Combine(kok, goreli))).EnumerateFileSystemInfos().ToList();
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                continue;
            }

            foreach (var o in ogeler)
            {
                var g = goreli.Length == 0 ? o.Name : goreli + "\\" + o.Name;
                var klasor = (o.Attributes & FileAttributes.Directory) != 0;
                d[g] = (klasor, klasor ? 0 : ((FileInfo)o).Length, o.LastWriteTimeUtc.ToFileTimeUtc());
                if (klasor && (o.Attributes & FileAttributes.ReparsePoint) == 0)
                {
                    yigin.Push(g);
                }
            }
        }

        return d;
    }

    private static Dictionary<string, (bool Klasor, long Boyut, long Zaman)> Dizindeki(Dizin d, string kok)
    {
        var sonuc = new Dictionary<string, (bool, long, long)>(StringComparer.Ordinal);
        var k = d.Bul(kok);
        if (k < 0)
        {
            return sonuc;
        }

        var on = d.Yol(k);
        for (var i = 0; i < d.Sayi; i++)
        {
            if (i == k || d.Silindi(i))
            {
                continue;
            }

            var y = d.Yol(i);
            if (y.StartsWith(on, StringComparison.OrdinalIgnoreCase))
            {
                sonuc[y.Substring(on.Length).TrimEnd('\\')] = (d.Klasor(i), d.Boyut[i], d.Zaman[i]);
            }
        }

        return sonuc;
    }

    private static void Karsilastir(Rapor r, string ad, Dictionary<string, (bool Klasor, long Boyut, long Zaman)> beklenen, Dictionary<string, (bool Klasor, long Boyut, long Zaman)> gelen)
    {
        var eksik = beklenen.Keys.Where(k => !gelen.ContainsKey(k)).Take(5).ToList();
        var fazla = gelen.Keys.Where(k => !beklenen.ContainsKey(k)).Take(5).ToList();
        var farkli = beklenen.Where(kv => gelen.TryGetValue(kv.Key, out var g) && g != kv.Value).Take(5).Select(kv => kv.Key + " " + kv.Value + " ≠ " + gelen[kv.Key]).ToList();
        r.Dogru(eksik.Count == 0 && fazla.Count == 0 && farkli.Count == 0,
            ad + ": " + Bicim.Sayi(beklenen.Count) + " öğe, Windows'un listesiyle birebir" +
            (eksik.Count > 0 ? " · eksik: " + string.Join(", ", eksik) : "") + (fazla.Count > 0 ? " · fazla: " + string.Join(", ", fazla) : "") +
            (farkli.Count > 0 ? " · farklı: " + string.Join(", ", farkli) : ""));
    }

    private static void AgacTaramasi(Rapor r, string kok)
    {
        // NTFS, bir klasörün içi değişince onun üst klasördeki listede görünen zamanını hemen değil, klasör bir kez
        // açılıp kapandıktan sonra günceller. Ağaç yeni kurulduğu için önce liste durulsun (iki okuma aynı olana kadar).
        var beklenen = Bagimsiz(kok);
        for (var i = 0; i < 20; i++)
        {
            Thread.Sleep(500);
            var yeniden = Bagimsiz(kok);
            var ayni = yeniden.Count == beklenen.Count && yeniden.All(kv => beklenen.TryGetValue(kv.Key, out var o) && o == kv.Value);
            beklenen = yeniden;
            if (ayni)
            {
                r.Yaz("Ağacın listesi duruldu (" + (i + 1).ToString(CultureInfo.InvariantCulture) + ". karşılaştırmada)");
                break;
            }
        }

        var d = new Dizin(16);
        var saat = Stopwatch.StartNew();
        Tarayici.DiskiTara(d, kok, null, CancellationToken.None);
        d.ToplamlariHesapla();
        r.Yaz("Ağaç tarandı: " + Bicim.Sayi(d.Sayi) + " öğe, " + saat.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms");
        beklenen = Bagimsiz(kok);
        Karsilastir(r, "tarama", beklenen, Dizindeki(d, kok));
        r.Dogru(!Dizindeki(d, kok).Keys.Any(k => k.StartsWith("bağlantı döngü\\", StringComparison.Ordinal)), "tarama: bağlantının içine girilmedi (döngü yok)");
        var b = d.Bul(Path.Combine(kok, "bağlantı döngü"));
        r.Dogru(b >= 0 && (d.Bayrak[b] & Dizin.BayrakBaglanti) != 0, "tarama: bağlantının kendisi dizinde, işaretli");
        var g = d.Bul(Path.Combine(kok, "gizli.txt"));
        r.Dogru(g >= 0 && (d.Bayrak[g] & Dizin.BayrakGizli) != 0, "tarama: gizli dosya işaretli");
        var buyuk = d.Bul(Path.Combine(kok, "Videolar", "tatil 4K.mp4"));
        r.Esit(buyuk >= 0 ? d.Boyut[buyuk] : -1, 3L * 1024 * 1024 * 1024 + 12345, "tarama: 3 GB dosyanın boyutu");
        r.Esit(buyuk >= 0 ? d.Tur[buyuk] : (byte)99, Turler.Video, "tarama: tür (video)");
        var videolar = d.Bul(Path.Combine(kok, "Videolar"));
        r.Esit(videolar >= 0 ? d.Toplam[videolar] : -1, 3L * 1024 * 1024 * 1024 + 12345, "tarama: klasör toplamı");
        var derin = d.Ara(new Sorgu("derindeki"), CancellationToken.None);
        r.Dogru(derin.Length == 1 && d.Yol(derin[0]).Length > 300 && File.Exists(UzunYol(d.Yol(derin[0]))), "tarama: uzun yoldaki dosya bulunuyor, yolu doğru");
        if (derin.Length == 1)
        {
            // Yolu Windows'un sınırından (260) uzun öğe: "var mı" sorusu doğru yanıtlanır (eskiden böyle dosya açılmak istenince "artık yok"
            // deniyordu); açılamazsa nedeni söylenir. Küçük bir betik açılır (hiçbir şey yapmaz); Gezgin açılmaz.
            var uzunDosya = d.Yol(derin[0]);
            var uzunKlasor = Path.GetDirectoryName(UzunYol(uzunDosya))!.Substring(4);
            // Windows'un öntanımlı ayarında (uzun yol desteği kapalı) öneksiz bakınca böyle öğe yok sayılır; destek açıksa (GitHub makineleri
            // böyle gelir) öneksiz de görülür. İş akışı desteği kapatıp RELIOS_ARA_UZUN_YOL_KAPALI=1 verir: o zaman öntanımlı hâl sınanır.
            var oneksizGoruluyor = File.Exists(uzunDosya);
            r.Yaz("Yoklama (uzun yol): Windows bu makinede 260 karakterden uzun yolu öneksiz " +
                (oneksizGoruluyor ? "de görüyor (uzun yol desteği açık)" : "görmüyor (Windows'un öntanımlı ayarı)"));
            if (Environment.GetEnvironmentVariable("RELIOS_ARA_UZUN_YOL_KAPALI") == "1")
            {
                r.Dogru(!oneksizGoruluyor, "uzun yol: bu koşuda Windows'un öntanımlı ayarı geçerli (öneksiz bakınca uzun yollu öğe yok sayılıyor)");
            }

            r.Dogru(Arayuz.Kabuk.Var(uzunDosya) && Arayuz.Kabuk.Var(uzunKlasor) && !Arayuz.Kabuk.Var(uzunDosya + ".yok"),
                "uzun yol: öğe var sayılıyor, olmayan yok");
            var uzunBetik = Path.Combine(uzunKlasor, "bos.cmd");
            File.WriteAllText(UzunYol(uzunBetik), "@exit /b 0\r\n", Encoding.ASCII);
            r.BeklenenHatalar.Add("HATA Açma: ");
            var sonuc = Arayuz.Kabuk.Ac(uzunBetik);
            r.Dogru(sonuc is null || sonuc == Arayuz.Kabuk.UzunYol(uzunBetik),
                "uzun yol: açma ya çalışıyor ya da yolun çok uzun olduğunu söylüyor, \"artık yok\" demiyor (" + (sonuc ?? "açıldı") + ")");
            r.Esit(Arayuz.Kabuk.Ac(uzunBetik + ".yok"), Arayuz.Kabuk.Yok, "uzun yol: olmayan öğe için \"artık yok\"");
            try
            {
                File.Delete(UzunYol(uzunBetik));
            }
            catch (IOException)
            {
            }
        }
        r.Esit(d.Ara(new Sorgu("ĞÜŞİÖÇ"), CancellationToken.None).Length, 1, "tarama: Türkçe adlı klasör aranıyor");
        r.Esit(d.Ara(new Sorgu("dosya .dat"), CancellationToken.None).Length, 3000, "tarama: çok dosya");
        r.Esit(d.Ara(new Sorgu("bos klasor"), CancellationToken.None).Length, 1, "tarama: boş klasör (Türkçe harfsiz yazınca da)");

        // Kayıt: gerçek disklerin seri numarasıyla.
        var kayit = Path.Combine(Klasorler.Kok, "agac.bin");
        Kayit.Kaydet(d, kayit);
        var okunan = Kayit.Oku(kayit);
        r.Dogru(okunan is not null, "kayıt: gerçek diskin seri numarasıyla okundu");
        if (okunan is not null)
        {
            Karsilastir(r, "kayıttan okunan", beklenen, Dizindeki(okunan, kok));
        }

        // Windows'un değişiklik bildirimi, değişikliği yapan program kısa (8.3) adı kullandıysa klasörü kısa adla verir ("ALTKLA~1"): klasör
        // uzun adıyla bulunup yenilenmeli (eskiden en yakın uzun adlı üst klasör yenileniyor, değişiklik dizine girmiyordu).
        var alt = Path.Combine(kok, "Belgeler", "Alt Klasör ğüşiöç ĞÜŞİÖÇ");
        var kisa = KisaAd(alt);
        if (!string.Equals(kisa, alt, StringComparison.OrdinalIgnoreCase) && kisa.IndexOf('~') >= 0)
        {
            File.WriteAllText(Path.Combine(kisa, "kısa yoldan yazıldı.txt"), "k");
            var yenilendi = Merkez.KlasoruYenile(d, kisa, new List<Oge>());
            r.Dogru(yenilendi && d.Bul(Path.Combine(alt, "kısa yoldan yazıldı.txt")) >= 0, "canlı: kısa (8.3) adla bildirilen klasör yenilendi (" + kisa + ")");
        }
        else
        {
            r.Atlandi("Bu diskte kısa (8.3) adlar yok: kısa ad denetimi yapılamadı");
        }
    }

    // ------------------------------------------------------------------ canlı güncelleme

    private static bool Bekle(Func<bool> kosul, int ms)
    {
        var saat = Stopwatch.StartNew();
        while (!kosul())
        {
            if (saat.ElapsedMilliseconds > ms)
            {
                return false;
            }

            Thread.Sleep(50);
        }

        return true;
    }

    private static void CanliDenetim(Rapor r, string kok)
    {
        // Bildirim tamponu taşarsa yeniden tarama denetimde hemen yapılsın (programda en sık 2 dk'da bir).
        var aralik = Merkez.TaramaAraligi;
        Merkez.TaramaAraligi = TimeSpan.FromSeconds(3);
        try
        {
            CanliDenetimIc(r, kok);
        }
        finally
        {
            Merkez.TaramaAraligi = aralik;
        }
    }

    private static void CanliDenetimIc(Rapor r, string kok)
    {
        var m = new Merkez(new[] { kok });
        var degisti = 0;
        m.Degisti += () => Interlocked.Increment(ref degisti);
        _ = m.Baslat(kayittanYukle: false, kaydet: false);
        r.Dogru(Bekle(() => m.Hazir && !m.Taraniyor, 60000), "canlı: ilk tarama bitti");
        string Yol(params string[] p) => Path.Combine(new[] { kok }.Concat(p).ToArray());
        int Bul(string yol) => m.Dizin.Bul(yol);
        var saat = Stopwatch.StartNew();

        var yeni = Yol("yeni dosya ğ.txt");
        File.WriteAllText(yeni, "abc");
        r.Dogru(Bekle(() => Bul(yeni) >= 0 && m.Dizin.Boyut[Bul(yeni)] == 3, 10000), "canlı: yeni dosya eklendi (" + saat.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms)");
        File.AppendAllText(yeni, "defgh");
        r.Dogru(Bekle(() => Bul(yeni) >= 0 && m.Dizin.Boyut[Bul(yeni)] == 8, 10000), "canlı: dosya büyüdü, boyut güncellendi");
        var tasindi = Yol("taşındı.txt");
        File.Move(yeni, tasindi);
        r.Dogru(Bekle(() => Bul(yeni) < 0 && Bul(tasindi) >= 0, 10000), "canlı: dosyanın adı değişti");
        var buyukHarf = Yol("TAŞINDI.txt");
        File.Move(tasindi, buyukHarf);
        r.Dogru(Bekle(() => Bul(buyukHarf) >= 0 && m.Dizin.Ad(Bul(buyukHarf)) == "TAŞINDI.txt", 10000), "canlı: yalnızca harf büyüklüğü değişen ad");
        Directory.CreateDirectory(Yol("Yeni", "A", "B"));
        File.WriteAllText(Yol("Yeni", "A", "B", "iç.txt"), "1");
        File.WriteAllText(Yol("Yeni", "A", "dış.txt"), "1");
        r.Dogru(Bekle(() => Bul(Yol("Yeni", "A", "B", "iç.txt")) >= 0 && Bul(Yol("Yeni", "A", "dış.txt")) >= 0, 10000), "canlı: yeni klasör ağacı ve içindekiler");
        Directory.Move(Yol("Yeni"), Yol("Yeni2"));
        r.Dogru(Bekle(() => Bul(Yol("Yeni2", "A", "B", "iç.txt")) >= 0 && Bul(Yol("Yeni")) < 0 && Bul(Yol("Yeni", "A", "B", "iç.txt")) < 0, 10000), "canlı: klasör taşındı (içindekiler yeni yolda)");
        Directory.Delete(Yol("Yeni2"), true);
        r.Dogru(Bekle(() => Bul(Yol("Yeni2")) < 0 && m.Dizin.Ara(new Sorgu("iç.txt"), CancellationToken.None).Length == 0, 10000), "canlı: klasör silindi (içindekiler de)");
        File.Delete(buyukHarf);
        r.Dogru(Bekle(() => Bul(buyukHarf) < 0, 10000), "canlı: dosya silindi");

        // Gizleme / gösterme (yalnızca öznitelik değişir): aramadaki sistem dosyası süzgeci için işaret hemen güncellenmeli.
        var gizlenen = Yol("gizlenecek dosya.txt");
        File.WriteAllText(gizlenen, "g");
        bool Gizli() => Bul(gizlenen) is var g && g >= 0 && (m.Dizin.Bayrak[g] & Dizin.BayrakGizli) != 0;
        r.Dogru(Bekle(() => Bul(gizlenen) >= 0 && !Gizli(), 10000), "canlı: gizlenecek dosya eklendi");
        File.SetAttributes(gizlenen, FileAttributes.Hidden);
        r.Dogru(Bekle(Gizli, 10000), "canlı: dosya gizlendi, dizinde işaretlendi");
        File.SetAttributes(gizlenen, FileAttributes.Normal);
        r.Dogru(Bekle(() => Bul(gizlenen) >= 0 && !Gizli(), 10000), "canlı: dosya gösterildi, işaret kalktı");
        File.Delete(gizlenen);
        r.Dogru(Bekle(() => Bul(gizlenen) < 0, 10000), "canlı: gizlenen dosya silindi");

        // Çok sayıda değişiklik arka arkaya (bildirim tamponu taşarsa disk yeniden taranır): sonunda dizin diskle aynı olmalı.
        var cok = Yol("Çok2");
        Directory.CreateDirectory(cok);
        for (var i = 0; i < 4000; i++)
        {
            File.WriteAllText(Path.Combine(cok, "seri " + i.ToString(CultureInfo.InvariantCulture) + ".log"), "x");
        }

        r.Dogru(Bekle(() => !m.Taraniyor && !m.GuncellemeBekliyor && m.Dizin.Ara(new Sorgu("seri .log"), CancellationToken.None).Length == 4000, 60000),
            "canlı: 4000 dosya arka arkaya eklendi, hepsi dizinde");
        Directory.Delete(cok, true);
        r.Dogru(Bekle(() => !m.Taraniyor && m.Dizin.Ara(new Sorgu("seri .log"), CancellationToken.None).Length == 0, 60000), "canlı: 4000 dosyalık klasör silindi");

        // Klasörün yerine aynı adla bağlantı (junction) konur (bir klasörü başka bir diske taşıyıp yerine bağlantı bırakan araçlar böyle
        // yapar): dizindeki öğe bağlantı olmalı, gösterdiği yerin dosyaları bağlantının altında dizine girmemeli (eskiden öğe gerçek klasör
        // sayılmaya devam ediyor, içi listelenince gösterdiği yerin dosyaları da dizine giriyordu). Sonra bağlantının yerine gerçek klasör.
        var cmd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe");
        void Komut(string satir)
        {
            using var p = Process.Start(new ProcessStartInfo(cmd, "/c " + satir) { UseShellExecute = false, CreateNoWindow = true });
            p!.WaitForExit(20000);
        }

        bool Baglanti(string yol) => Bul(yol) is var b && b >= 0 && (m.Dizin.Bayrak[b] & Dizin.BayrakBaglanti) != 0;
        var hedef = Yol("bağlantı hedefi");
        Directory.CreateDirectory(hedef);
        File.WriteAllText(Path.Combine(hedef, "hedefteki dosya.txt"), "h");
        var donusen = Yol("dönüşen klasör");
        Directory.CreateDirectory(Path.Combine(donusen, "alt"));
        File.WriteAllText(Path.Combine(donusen, "ilk içerik.txt"), "i");
        File.WriteAllText(Path.Combine(donusen, "alt", "derindeki ilk içerik.txt"), "d");
        r.Dogru(Bekle(() => Bul(Path.Combine(donusen, "alt", "derindeki ilk içerik.txt")) >= 0 && Bul(Path.Combine(hedef, "hedefteki dosya.txt")) >= 0 && !Baglanti(donusen), 10000),
            "canlı: bağlantıya dönüşecek klasör ve hedefi dizinde");
        Komut("rd /s /q \"" + donusen + "\" & mklink /J \"" + donusen + "\" \"" + hedef + "\"");
        var donustu = Bekle(() => Baglanti(donusen) && Bul(Path.Combine(donusen, "ilk içerik.txt")) < 0, 15000);
        Thread.Sleep(1500);
        r.Dogru(donustu && Baglanti(donusen) && Bul(Path.Combine(donusen, "hedefteki dosya.txt")) < 0 && Bul(Path.Combine(donusen, "alt")) < 0 &&
                m.Dizin.Ara(new Sorgu("\"hedefteki dosya\""), CancellationToken.None).Length == 1 && m.Dizin.Ara(new Sorgu("\"ilk içerik\""), CancellationToken.None).Length == 0,
            "canlı: klasörün yerine bağlantı kondu: dizinde bağlantı olarak işaretli, gösterdiği yerin dosyası bağlantının altında yok (yalnızca kendi yerinde)");
        Komut("rd \"" + donusen + "\" & md \"" + donusen + "\" & echo x> \"" + Path.Combine(donusen, "gerçek içerik.txt") + "\"");
        r.Dogru(Bekle(() => !Baglanti(donusen) && Bul(Path.Combine(donusen, "gerçek içerik.txt")) >= 0 && Bul(Path.Combine(hedef, "hedefteki dosya.txt")) >= 0, 15000),
            "canlı: bağlantının yerine gerçek klasör kondu: içindeki dosya dizinde, hedefin dosyası yerinde");

        // Klasörün adı değiştirilip yerine aynı adla yenisi konur (güncelleme araçları, günlük döndürme): eski içindekiler yeni adlı
        // klasörde olmalı, aynı adlı yeni klasörün altında kalmamalı (eskiden kalıyor, aramada iki yerde görünüyordu).
        var eskiYer = Yol("Değişen", "A", "önbellek");
        Directory.CreateDirectory(eskiYer);
        File.WriteAllText(Path.Combine(eskiYer, "taşınan veri.bin"), new string('v', 3000));
        r.Dogru(Bekle(() => Bul(Path.Combine(eskiYer, "taşınan veri.bin")) >= 0, 10000), "canlı: yerine yenisi konacak klasör dizinde");
        Thread.Sleep(1200);
        Komut("ren \"" + Yol("Değişen", "A") + "\" B & md \"" + Yol("Değişen", "A") + "\" & md \"" + eskiYer + "\"");
        var yeniYer = Yol("Değişen", "B", "önbellek", "taşınan veri.bin");
        var tasindi2 = Bekle(() => Bul(yeniYer) >= 0 && Bul(Path.Combine(eskiYer, "taşınan veri.bin")) < 0, 15000);
        r.Dogru(tasindi2 && m.Dizin.Ara(new Sorgu("\"taşınan veri\""), CancellationToken.None).Length == 1 && Bul(eskiYer) >= 0,
            "canlı: adı değiştirilip yerine yenisi konan klasör: eski dosya yalnızca yeni adlı klasörde (" +
            string.Join(" | ", m.Dizin.Ara(new Sorgu("\"taşınan veri\""), CancellationToken.None).Select(i => m.Dizin.Yol(i).Substring(kok.Length))) + ")");

        // Tarama sürerken gelen değişiklik kaybolmaz.
        var taramaSirasinda = Yol("tarama sırasında.txt");
        var tarama = m.TaraAsync();
        File.WriteAllText(taramaSirasinda, "t");
        tarama.Wait(60000);
        r.Dogru(Bekle(() => !m.Taraniyor && Bul(taramaSirasinda) >= 0, 15000), "canlı: tarama sırasında eklenen dosya kaybolmadı");

        // Son olarak dizin, diskin bağımsız listesiyle aynı olmalı.
        Thread.Sleep(1500);
        Karsilastir(r, "canlı güncellemelerden sonra", Bagimsiz(kok), Dizindeki(m.Dizin, kok));
        r.Dogru(degisti > 0, "canlı: pencereye haber verildi (" + degisti.ToString(CultureInfo.InvariantCulture) + " kez)");

        // Kapanınca arkada hiçbir şey çalışmaz: değişiklik artık işlenmez.
        m.Dispose();
        var surum = m.Dizin.Surum;
        File.WriteAllText(Yol("kapandıktan sonra.txt"), "k");
        Thread.Sleep(3000);
        r.Dogru(m.Dizin.Surum == surum && Bul(Yol("kapandıktan sonra.txt")) < 0, "kapanış: izleme durdu, dizin değişmiyor");
        var isParcaciklari = Process.GetCurrentProcess().Threads.Count;
        r.Yaz("İş parçacığı sayısı (bilgi): " + isParcaciklari.ToString(CultureInfo.InvariantCulture));
    }

    // ------------------------------------------------------------------ Windows'un kurulu olduğu disk

    private static void TamDisk(Rapor r)
    {
        var diskler = Tarayici.Diskler();
        // Bağımsız kaynak: Windows'un kendi ortam değişkeni ve sistem klasörü.
        var sistem = (Environment.GetEnvironmentVariable("SystemDrive") ?? "").TrimEnd('\\');
        r.Dogru(diskler.Count == 1 && sistem.Length == 2 && string.Equals(diskler[0], sistem, StringComparison.OrdinalIgnoreCase) &&
                Environment.SystemDirectory.StartsWith(diskler[0] + "\\", StringComparison.OrdinalIgnoreCase) &&
                File.Exists(Path.Combine(Environment.SystemDirectory, "kernel32.dll")),
            "diskler: yalnızca Windows'un kurulu olduğu disk (" + string.Join(" ", diskler) + "; Windows'a göre " + sistem + ")");
        var ek = Guid.NewGuid().ToString("N").Substring(0, 8);
        var (oburDisk, oburKlasor) = OburDisk(diskler[0], ek);
        if (oburDisk is null)
        {
            r.Atlandi("Öbür disk: bu makinede yazılabilen başka sabit disk yok; \"öbür disk aranmıyor\" denetimleri yapılamadı.");
        }
        else
        {
            r.Yaz("Öbür disk: " + oburDisk + " (denetim klasörü " + oburKlasor + ")");
        }
        try
        {
            TamDiskIc(r, diskler, oburDisk, oburKlasor, ek);
        }
        finally
        {
            if (oburKlasor is not null)
            {
                try
                {
                    Directory.Delete(oburKlasor, true);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Gunluk.Hata("Öbür diskteki denetim klasörü silinemedi", ex);
                }
            }
        }
    }

    /// <summary>
    /// Makinede Windows'un diskinden başka, yazılabilen bir sabit disk varsa orada bir denetim klasörü açar (içinde bir dosyayla).
    /// Yalnızca denetim için: program öbür diskleri hiç sormaz.
    /// </summary>
    private static (string? Disk, string? Klasor) OburDisk(string sistem, string ek)
    {
        DriveInfo[] hepsi;
        try
        {
            hepsi = DriveInfo.GetDrives();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (null, null);
        }

        foreach (var di in hepsi)
        {
            try
            {
                if (di.DriveType != DriveType.Fixed || !di.IsReady || di.Name.StartsWith(sistem, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var klasor = Path.Combine(di.Name, "relios-ara-obur-" + ek);
                Directory.CreateDirectory(klasor);
                File.WriteAllText(Path.Combine(klasor, "raobur önce " + ek + ".txt"), "önce");
                return (di.Name.TrimEnd('\\'), klasor);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        return (null, null);
    }

    private static void TamDiskIc(Rapor r, List<string> diskler, string? oburDisk, string? oburKlasor, string ek)
    {
        GC.Collect();
        var bellekOnce = GC.GetTotalMemory(true);
        var m = new Merkez(diskler);
        var baslangic = DateTime.UtcNow;
        var saat = Stopwatch.StartNew();
        _ = m.Baslat(kayittanYukle: false, kaydet: false);
        // GitHub'ın makinesi bazen diski çok yavaş okur (bir koşuda 15 dk'da 1,8 milyon öğenin ancak 1 milyonu): bekleme buna göre.
        var bitti = Bekle(() => m.Hazir && !m.Taraniyor, 30 * 60000);
        r.Dogru(bitti, "disk tarandı (" + string.Join(" ", diskler) + "): " + Bicim.Sayi(m.Dizin.Sayi) + " öğe, " + (saat.ElapsedMilliseconds / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " sn");
        if (!bitti)
        {
            m.Dispose();
            return;
        }

        var d = m.Dizin;
        var kokler = d.KokleriAl().Where(k => !d.Silindi(k)).Select(d.Ad).ToList();
        r.Dogru(kokler.Count == 1 && string.Equals(kokler[0], diskler[0], StringComparison.OrdinalIgnoreCase), "dizinde tek kök var: " + string.Join(" ", kokler));
        if (oburKlasor is not null)
        {
            // Taramadan önce öbür diske konan dosya dizine girmedi.
            r.Dogru(d.Ara(new Sorgu("raobur " + ek), CancellationToken.None).Length == 0 && d.Bul(oburKlasor) < 0 && d.Bul(oburDisk!) < 0,
                "öbür disk (" + oburDisk + ") taranmadı: oradaki dosya dizinde yok");

            // Canlı izleme de yalnızca aranan diskte: aynı anda iki diske dosya konur; aranan diskteki bulunur, öbür diskteki bulunmaz.
            var kontrol = Path.Combine(UzunAd(Path.GetTempPath()), "raobur kontrol " + ek + ".txt");
            try
            {
                File.WriteAllText(Path.Combine(oburKlasor, "raobur sonra " + ek + ".txt"), "sonra");
                File.WriteAllText(kontrol, "kontrol");
                // Aranan diskteki dosya genellikle 1 sn içinde gelir; bildirim tamponu taşıp disk yeniden taranıyorsa tarama bitince.
                var geldi = Bekle(() => m.Dizin.Bul(kontrol) >= 0, 20 * 60000);
                Thread.Sleep(2000);
                var simdiki = m.Dizin;
                var bulunan = simdiki.Ara(new Sorgu("raobur " + ek), CancellationToken.None).Select(simdiki.Yol).ToList();
                r.Dogru(geldi && bulunan.Count == 1 && string.Equals(bulunan[0], kontrol, StringComparison.OrdinalIgnoreCase),
                    "öbür disk izlenmiyor: aynı anda eklenen iki dosyadan yalnızca aranan diskteki bulundu (" + string.Join("; ", bulunan) + ")");
            }
            finally
            {
                try
                {
                    File.Delete(kontrol);
                }
                catch (IOException)
                {
                }
            }
        }

        r.Yaz("Hız: " + Bicim.Sayi((long)(d.Sayi / Math.Max(0.001, m.SonTaramaSuresi.TotalSeconds))) + " öğe/sn");
        GC.Collect();
        var bellek = GC.GetTotalMemory(true) - bellekOnce;
        r.Yaz("Bellek: dizin " + Bicim.Boyut(bellek) + " (öğe başına " + (bellek / Math.Max(1, d.Sayi)).ToString(CultureInfo.InvariantCulture) + " bayt), süreç " +
              Bicim.Boyut(Process.GetCurrentProcess().PrivateMemorySize64));
        r.Dogru(bellek / Math.Max(1, d.Sayi) < 400, "bellek: öğe başına 400 bayttan az");

        // Rastgele klasörler Windows'un bağımsız listesiyle aynı (tarama başladıktan sonra değişmiş klasörler sayılmaz).
        var rnd = new Random(7);
        var klasorler = Enumerable.Range(0, d.Sayi).Where(i => d.Klasor(i) && !d.Silindi(i) && (d.Bayrak[i] & Dizin.BayrakBaglanti) == 0).ToArray();
        int bakilan = 0, ayni = 0, atlanan = 0;
        var farklar = new List<string>();
        for (var n = 0; n < 400 && klasorler.Length > 0; n++)
        {
            var k = klasorler[rnd.Next(klasorler.Length)];
            var yol = d.Yol(k);
            List<string> windows;
            try
            {
                var di = new DirectoryInfo(UzunYol(yol));
                if (di.LastWriteTimeUtc >= baslangic.AddSeconds(-2))
                {
                    atlanan++;
                    continue;
                }

                windows = di.EnumerateFileSystemInfos().Select(o => o.Name).ToList();
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
            {
                atlanan++;
                continue;
            }

            if (d.Ust[k] < 0)
            {
                windows.RemoveAll(Tarayici.Atlanir);
            }

            bakilan++;
            var dizinde = d.CocuklariAl(k).Where(c => !d.Silindi(c)).Select(d.Ad).OrderBy(x => x, StringComparer.Ordinal).ToList();
            windows.Sort(StringComparer.Ordinal);
            if (dizinde.SequenceEqual(windows))
            {
                ayni++;
            }
            else if (farklar.Count < 5)
            {
                farklar.Add(yol + " (dizinde " + dizinde.Count.ToString(CultureInfo.InvariantCulture) + ", Windows'ta " + windows.Count.ToString(CultureInfo.InvariantCulture) + ")");
            }
        }

        r.Dogru(bakilan >= 100 && ayni == bakilan, "rastgele " + bakilan.ToString(CultureInfo.InvariantCulture) + " klasör Windows'un listesiyle aynı (" +
                                                   atlanan.ToString(CultureInfo.InvariantCulture) + " atlandı: erişilemeyen ya da o sırada değişen)" +
                                                   (farklar.Count > 0 ? " · farklı: " + string.Join("; ", farklar) : ""));

        // Arama ve sıralama hızı.
        foreach (var metin in new[] { "a", "e", ".dll", "kernel32", "windows\\ .exe", "system32\\drivers\\", "zzqqxxyy" })
        {
            var q = new Sorgu(metin);
            var ilk = d.Ara(q, CancellationToken.None);
            var s = Stopwatch.StartNew();
            for (var k = 0; k < 3; k++)
            {
                d.Ara(q, CancellationToken.None);
            }

            var ara = s.Elapsed.TotalMilliseconds / 3;
            s.Restart();
            Siralayici.Sirala(d, (int[])ilk.Clone(), Siralama.Ad, false, CancellationToken.None);
            r.Yaz("Arama \"" + metin + "\": " + Bicim.Sayi(ilk.Length) + " sonuç, " + ara.ToString("0", CultureInfo.InvariantCulture) + " ms; ada göre sıralama " +
                  s.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms");
            r.Dogru(ara < 2000, "arama hızı (\"" + metin + "\") 2 sn'den az");
        }

        var kernel = d.Ara(new Sorgu("kernel32.dll"), CancellationToken.None).Select(d.Yol).ToList();
        r.Dogru(kernel.Any(y => y.EndsWith("\\System32\\kernel32.dll", StringComparison.OrdinalIgnoreCase)), "arama: C:\\Windows\\System32\\kernel32.dll bulunuyor");
        var yer = Stopwatch.StartNew();
        var dosyalar = d.Ara(new Sorgu("", 255, klasorler: false), CancellationToken.None);
        var son = Siralayici.Kisisel(d, Siralayici.Sirala(d, dosyalar, Siralama.Tarih, true, CancellationToken.None), 1000);
        r.Yaz("Son değişenler: " + Bicim.Sayi(son.Length) + " dosya, " + yer.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms");
        yer.Restart();
        var buyukler = Siralayici.Sirala(d, d.Ara(new Sorgu("", 255, klasorler: false), CancellationToken.None), Siralama.Boyut, true, CancellationToken.None);
        r.Yaz("Yer kaplayanlar: en büyük " + (buyukler.Length > 0 ? d.Yol(buyukler[0]) + " " + Bicim.Boyut(d.Boyut[buyukler[0]]) : "-") + ", " +
              yer.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms");

        // Kayıt (dizin canlı güncellendiği için karşılaştırma kaydedilen öğe sayısıyla).
        var kayit = Path.Combine(Klasorler.Kok, "tam.bin");
        var ks = Stopwatch.StartNew();
        var yazilan = Kayit.Kaydet(d, kayit);
        var yazma = ks.ElapsedMilliseconds;
        ks.Restart();
        var okunan = Kayit.Oku(kayit);
        r.Dogru(okunan is not null && okunan.Sayi == yazilan && yazilan > 100000,
            "kayıt: disk " + Bicim.Sayi(yazilan) + " öğe, " + Bicim.Boyut(new FileInfo(kayit).Length) + ", yazma " + yazma.ToString(CultureInfo.InvariantCulture) +
            " ms, okuma " + ks.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms (okunan " + (okunan is null ? "-" : Bicim.Sayi(okunan.Sayi)) + ")");
        if (okunan is not null)
        {
            // Okunanlardan rastgele 2000 öğe kaydedilen dizinde aynı yol, boyut ve zamanla var mı.
            var rastgele = new Random(7);
            var tutan = 0;
            var denenen = 0;
            for (var k = 0; k < 2000 && okunan.Sayi > 0; k++)
            {
                var i = rastgele.Next(okunan.Sayi);
                var j = d.Bul(okunan.Yol(i));
                denenen++;
                if (j >= 0 && d.Boyut[j] == okunan.Boyut[i] && d.Zaman[j] == okunan.Zaman[i] && d.Klasor(j) == okunan.Klasor(i))
                {
                    tutan++;
                }
            }

            // Canlı güncelleme arada birkaç öğeyi değiştirmiş olabilir.
            r.Dogru(tutan >= denenen - 20, "kayıt: okunan rastgele " + Bicim.Sayi(denenen) + " öğenin " + Bicim.Sayi(tutan) + " tanesi dizindekiyle aynı");
        }
        m.Dispose();
    }

    // ------------------------------------------------------------------ yardımcılar

    private static void Sil(string kok)
    {
        try
        {
            // Önce bağlantı kaldırılır (içindekiler silinmesin diye bağlantının kendisi silinir).
            var baglanti = Path.Combine(kok, "bağlantı döngü");
            if (Directory.Exists(baglanti))
            {
                Directory.Delete(baglanti, false);
            }

            foreach (var f in Directory.EnumerateFiles(UzunYol(kok), "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(f, FileAttributes.Normal);
            }

            Directory.Delete(UzunYol(kok), true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Gunluk.Hata("Denetim ağacı silinemedi", ex);
        }
    }

    private static string UzunAd(string yol)
    {
        var sb = new StringBuilder(1024);
        var n = GetLongPathNameW(yol, sb, sb.Capacity);
        return n > 0 && n < sb.Capacity ? sb.ToString() : yol;
    }

    private static string KisaAd(string yol)
    {
        var sb = new StringBuilder(1024);
        var n = GetShortPathNameW(yol, sb, sb.Capacity);
        return n > 0 && n < sb.Capacity ? sb.ToString() : yol;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetLongPathNameW(string lpszShortPath, StringBuilder lpszLongPath, int cchBuffer);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetShortPathNameW(string lpszLongPath, StringBuilder lpszShortPath, int cchBuffer);
}
