using System.Diagnostics;
using ReliosAra.Cekirdek;

namespace ReliosAra.Kontrol;

/// <summary>
/// Diske ve Windows'a dokunmayan denetimler: harf katlama, tür, sorgu, dizin (ekleme, bulma, silme, boyut), arama, sıralama,
/// son değişenler süzgeci, kayıt (yazma, okuma, bozuk kayıt), eşzamanlı okuma / yazma. Linux'ta da derlenir (yerel deneme).
/// </summary>
internal static class BirimDenetimleri
{
    public static void Calistir(Rapor r)
    {
        KatlamaDenetimi(r);
        TurDenetimi(r);
        SorguDenetimi(r);
        DizinDenetimi(r);
        SiralamaDenetimi(r);
        KisiselDenetimi(r);
        GezmeVeSistemDenetimi(r);
        Duzeltmeler121(r);
        Duzeltmeler122(r);
        YerineKonanKlasorDenetimi(r);
        KayitDenetimi(r);
        BicimDenetimi(r);
        SuzgecVeKopyaDenetimi(r);
        CanliYenilemeDenetimi(r);
        EszamanliDenetim(r);
        YolDenetimi(r);
        DiskDenetimi(r);
    }

    /// <summary>
    /// Aranan disk: yalnızca çalışan Windows'un kurulu olduğu disk. Önceki sürümün kaydındaki öbür disklerin öğeleri okunurken alınmaz
    /// (o disklere hiç dokunulmaz: seri numaraları da sorulmaz).
    /// </summary>
    private static void DiskDenetimi(Rapor r)
    {
        foreach (var (yol, disk) in new (string?, string?)[]
        {
            (@"C:\Windows", "C:"), (@"d:\WINDOWS\system32", "D:"), ("C:", "C:"), ("e:/Windows", "E:"), (@"z:\", "Z:"), ("", null), (null, null), ("C", null),
            (@"\\sunucu\paylasim\Windows", null), ("/usr/lib", null), ("CC:\\Windows", null), ("1:\\Windows", null), ("C:Windows", null), ("ç:\\x", null),
        })
        {
            r.Esit(Tarayici.DiskAdi(yol), disk, "disk adı: " + (yol ?? "(yok)"));
        }

        r.Esit(Tarayici.SistemDiski(@"D:\Windows", @"C:\Windows\system32", "C:"), "D:", "sistem diski: Windows klasörünün diski (Windows D:'ye kuruluysa D:)");
        r.Esit(Tarayici.SistemDiski("", null, "c:"), "C:", "sistem diski: Windows klasörü bilinmiyorsa sıradaki bilgi");
        r.Esit(Tarayici.SistemDiski(null, "", @"\\sunucu\x"), "C:", "sistem diski: hiçbiri bilinmiyorsa C:");
        var diskler = Tarayici.Diskler();
        r.Dogru(diskler.Count == 1 && diskler[0].Length == 2 && diskler[0][0] >= 'A' && diskler[0][0] <= 'Z' && diskler[0][1] == ':' && diskler[0] == Tarayici.SistemDiski(),
            "diskler: yalnızca Windows'un kurulu olduğu disk aranır (" + string.Join(" ", diskler) + ")");

        // Önceki sürümün kaydı (iki disk): yalnızca aranan diskin öğeleri alınır.
        var onceki = Kayit.SeriNo;
        var klasor = Path.Combine(Path.GetTempPath(), "relios-ara-disk-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(klasor);
        try
        {
            var sorulan = new List<string>();
            Kayit.SeriNo = disk =>
            {
                lock (sorulan)
                {
                    sorulan.Add(disk);
                }

                return 77;
            };
            var a = new Agac();
            a.Ekle("C:");
            a.Ekle("C:\\Belgeler");
            a.Ekle("C:\\Belgeler\\rapor.pdf", 100, 1);
            a.Ekle("D:");
            a.Ekle("D:\\Arşiv");
            a.Ekle("D:\\Arşiv\\rapor.pdf", 200, 2);
            a.Ekle("D:\\Arşiv\\film.mkv", 300, 3);
            a.Ekle("E:");
            a.Ekle("E:\\yedek.zip", 400, 4);
            a.D.ToplamlariHesapla();
            var yol = Path.Combine(klasor, "eski.bin");
            Kayit.Kaydet(a.D, yol);
            sorulan.Clear();
            var hepsi = Kayit.Oku(yol);
            r.Dogru(hepsi is { Sayi: 9, KayittaAtilan: 0 } && hepsi.Bul("D:\\Arşiv\\film.mkv") >= 0, "kayıt: süzgeç verilmezse kayıttaki bütün diskler okunur");
            sorulan.Clear();
            var c = Kayit.Oku(yol, new[] { "c:" });
            r.Dogru(c is { Sayi: 3, Canli: 3, KayittaAtilan: 2 }, "kayıt: yalnızca aranan diskin öğeleri alınır (" + (c?.Sayi ?? -1) + " öğe, alınmayan disk " + (c?.KayittaAtilan ?? -1) + ")");
            r.Dogru(c is not null && c.Bul("C:\\Belgeler\\rapor.pdf") >= 0 && c.Bul("D:\\Arşiv\\rapor.pdf") < 0 && c.Bul("D:") < 0 && c.Bul("E:\\yedek.zip") < 0 &&
                    c.Ara(new Sorgu("rapor"), CancellationToken.None).Length == 1 && c.Ara(new Sorgu("film"), CancellationToken.None).Length == 0 &&
                    c.KokleriAl().Length == 1,
                "kayıt: öbür disklerin öğeleri aramada yok, kök tek");
            r.Esit(string.Join(" ", sorulan), "C:", "kayıt: öbür disklere dokunulmaz (seri numarası yalnızca aranan diskten sorulur)");
            r.Esit(c is null ? -1 : c.Toplam[c.Bul("C:")], 100L, "kayıt: aranan diskin toplamı yalnızca kendi dosyaları");
            var hicbiri = Kayit.Oku(yol, new[] { "F:" });
            r.Dogru(hicbiri is { Sayi: 0, KayittaAtilan: 3 }, "kayıt: aranan disk kayıtta yoksa hiçbir öğe alınmaz");

            // Yarım kalan ilk taramanın kaydı: öbür diskin taranmayı bekleyen klasörü beklenmez.
            var yarim = Path.Combine(klasor, "eski-yarim.bin");
            Kayit.Kaydet(a.D, yarim, new[] { a.No["C:\\Belgeler"], a.No["D:\\Arşiv"] });
            var y = Kayit.Oku(yarim, new[] { "C:" });
            r.Esit(y?.Bekleyen is null ? "(yok)" : string.Join("|", y.Bekleyen.Select(i => y.Yol(i))), "C:\\Belgeler", "kayıt: yarım dizinde yalnızca aranan diskin klasörü beklenir");
        }
        finally
        {
            Kayit.SeriNo = onceki;
            try
            {
                Directory.Delete(klasor, true);
            }
            catch (IOException)
            {
            }
        }
    }

    /// <summary>
    /// Önceki sürümden geçiş, dizin yöneticisiyle (gerçek klasörlerle; iki klasör iki "disk" yerine): önceki sürüm bütün diskleri kaydediyordu.
    /// Yeni sürüm kayıttan yalnızca aranan diskin öğelerini yükler (öbür diskin dosyaları ilk andan itibaren aramada yok), tarama bitince
    /// kayıt yalnızca o diskle yeniden yazılır; tarama bitmeden kapatılırsa da öyle. Linux'ta deneme programı da çağırır.
    /// </summary>
    internal static void EskiKayit(Rapor r, string? gecici = null)
    {
        var kok = Path.Combine(gecici ?? Path.GetTempPath(), "relios-ara-gecis-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        var a = Path.Combine(kok, "a");
        var b = Path.Combine(kok, "b");
        var kayit = Path.Combine(kok, "dizin.bin");
        var kayit2 = Path.Combine(kok, "dizin2.bin");
        using var kapi = new ManualResetEventSlim(true);
        try
        {
            Directory.CreateDirectory(Path.Combine(a, "alt"));
            Directory.CreateDirectory(Path.Combine(b, "alt"));
            File.WriteAllText(Path.Combine(a, "ragecis ortak.txt"), "a");
            File.WriteAllText(Path.Combine(a, "alt", "ragecis yalnız a.txt"), "aa");
            File.WriteAllText(Path.Combine(b, "ragecis ortak.txt"), "b");
            File.WriteAllText(Path.Combine(b, "alt", "ragecis yalnız b.txt"), "bb");
            int Say(Dizin d, string metin) => d.Ara(new Sorgu(metin), CancellationToken.None).Length;

            // Önceki sürüm: iki "disk" de taranıp kaydedildi.
            var m1 = new Merkez(new[] { a, b }) { KayitYolu = kayit };
            _ = m1.Baslat(kayittanYukle: false, kaydet: true);
            r.Dogru(Bekle(() => m1.Hazir && !m1.Taraniyor && File.Exists(kayit), 60000) && Say(m1.Dizin, "ragecis") == 4, "geçiş: önceki sürüm iki diski de taradı (4 dosya)");
            m1.Dispose();
            m1.KaydetGerekirse();
            var eski = Kayit.Oku(kayit);
            r.Dogru(eski is { KayittaAtilan: 0 } && Say(eski, "ragecis") == 4 && eski.KokleriAl().Length == 2, "geçiş: önceki sürümün kaydında iki disk var");
            File.Copy(kayit, kayit2);

            // Yeni sürüm: yalnızca a aranır. Tarama bekletilir: ilk bakılan, kayıttan yüklenen dizindir.
            kapi.Reset();
            Tarayici.KlasorBasina = () => kapi.Wait();
            var m2 = new Merkez(new[] { a }) { KayitYolu = kayit };
            _ = m2.Baslat(kayittanYukle: true, kaydet: true);
            r.Dogru(Bekle(() => m2.Hazir && !m2.Yukleniyor, 30000) && m2.BitenTarama == 0, "geçiş: kayıt yüklendi (tarama daha bitmedi)");
            var yuklenen = m2.Dizin;
            r.Dogru(Say(yuklenen, "ragecis") == 2 && Say(yuklenen, "yalnız a") == 1 && Say(yuklenen, "yalnız b") == 0 && yuklenen.Bul(b) < 0 &&
                    yuklenen.KokleriAl().Count(k => !yuklenen.Silindi(k)) == 1,
                "geçiş: açılışta yalnızca aranan diskin dosyaları var (öbür diskinkiler yok: " + Say(yuklenen, "ragecis") + " dosya)");
            kapi.Set();
            r.Dogru(Bekle(() => m2.BitenTarama >= 1 && !m2.Taraniyor, 60000), "geçiş: tarama bitti");
            r.Dogru(Say(m2.Dizin, "ragecis") == 2 && Say(m2.Dizin, "yalnız b") == 0 && string.Join("|", m2.Diskler) == a, "geçiş: taramadan sonra da yalnızca aranan disk");
            r.Dogru(Bekle(() => Kayit.Oku(kayit) is { KayittaAtilan: 0 } k && k.KokleriAl().Length == 1 && Say(k, "yalnız b") == 0 && Say(k, "ragecis") == 2, 30000),
                "geçiş: kayıt yalnızca aranan diskle yeniden yazıldı");
            m2.Dispose();

            // Tarama bitmeden kapatılırsa da kayıt yalnızca aranan diskle yazılır (öbür disklerin öğeleri dosyada kalmaz).
            kapi.Reset();
            var m3 = new Merkez(new[] { a }) { KayitYolu = kayit2 };
            _ = m3.Baslat(kayittanYukle: true, kaydet: true);
            r.Dogru(Bekle(() => m3.Hazir && !m3.Yukleniyor, 30000) && m3.BitenTarama == 0, "geçiş: ikinci açılışta kayıt yüklendi");
            m3.Dispose();
            m3.KaydetGerekirse();
            kapi.Set();
            var kalan = Kayit.Oku(kayit2);
            r.Dogru(kalan is { KayittaAtilan: 0 } && kalan.KokleriAl().Length == 1 && Say(kalan, "ragecis") == 2 && Say(kalan, "yalnız b") == 0,
                "geçiş: tarama bitmeden kapatılınca da kayıt yalnızca aranan diskle yazıldı");
        }
        finally
        {
            kapi.Set();
            Tarayici.KlasorBasina = null;
            try
            {
                Directory.Delete(kok, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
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

    /// <summary>
    /// Üst klasör ve uzantı (Path işlevleriyle aynı sonuç). Windows'un yasakladığı karakterli adda (", &lt;, &gt;, |, denetim karakteri;
    /// ör. Linux'ta NTFS diske yazılmış) da hata vermez: .NET Framework'ün Path işlevleri böyle adda hata veriyordu (sonuç satırının
    /// simgesi alınamıyor, liste çizilemiyordu; canlı güncelleme her bildirimde bütün diskleri yeniden taratıyordu).
    /// </summary>
    private static void YolDenetimi(Rapor r)
    {
        static string Goster(string s) => new(s.Select(c => c < 32 ? '?' : c).ToArray());
        foreach (var (yol, ust) in new (string, string?)[]
        {
            (@"C:\a\b.txt", @"C:\a"), (@"C:\a", @"C:\"), (@"C:\", null), (@"C:\Kullanıcılar\Çağrı\x y.mp4", @"C:\Kullanıcılar\Çağrı"),
            (@"C:\a\b\", @"C:\a\b"), (@"D:\Yedek\a|b.txt", @"D:\Yedek"), ("C:\\x\\a\u0001b", @"C:\x"), ("C:\\x\\\"q\".doc", @"C:\x"),
            (@"E:\<k>\a.txt", @"E:\<k>"), (@"E:\a>b", @"E:\"),
        })
        {
            string? gelen;
            try
            {
                gelen = Tarayici.Ust(yol);
            }
            catch (Exception ex)
            {
                gelen = ex.GetType().Name;
            }

            r.Esit(gelen, ust, "üst klasör: " + Goster(yol));
        }

        foreach (var (ad, uzanti) in new[] { ("a.txt", ".txt"), ("a.b.MP4", ".MP4"), ("adsız", ""), ("a.", ""), (".gitignore", ".gitignore"), ("a|b.txt", ".txt"), ("x\u0001.jpg", ".jpg"), ("\"q\"", "") })
        {
            r.Esit(Tarayici.Uzanti(ad), uzanti, "uzantı: " + Goster(ad));
        }
    }

    /// <summary>
    /// Canlı güncellemenin klasör karşılaştırması (Windows'un listesi yerine verilen listeyle): gizlenen / gösterilen dosyanın işareti
    /// güncellenir; Windows'ta artık olmayan çok sayıda dosya bir kerede ve hızla silinir.
    /// </summary>
    private static void CanliYenilemeDenetimi(Rapor r)
    {
        var d = new Dizin(1 << 17, 1 << 22);
        var c = d.Ekle(-1, "C:", true, 0, 0, 0x10);
        var kl = d.Ekle(c, "Kl", true, 0, 5, 0x10);
        d.Ekle(kl, "gizlenecek.txt", false, 1, 1, 0x20);
        d.Ekle(kl, "gösterilecek.txt", false, 1, 1, 0x22);
        d.Ekle(kl, "kalacak.txt", false, 1, 1, 0x20);
        for (var i = 0; i < 100_000; i++)
        {
            d.Ekle(kl, "silinecek " + i.ToString(CultureInfo.InvariantCulture) + ".tmp", false, 1, 1, 0x20);
        }

        var onceki = Tarayici.ListeleYerine;
        Tarayici.ListeleYerine = (yol, hedef) =>
        {
            if (!string.Equals(yol.TrimEnd('\\'), "C:\\Kl", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            hedef.Add(new Oge("gizlenecek.txt", 0x22, 1, 1));
            hedef.Add(new Oge("gösterilecek.txt", 0x20, 1, 1));
            hedef.Add(new Oge("kalacak.txt", 0x20, 1, 1));
            return true;
        };
        try
        {
            var saat = Stopwatch.StartNew();
            var degisti = Merkez.KlasoruYenile(d, "C:\\Kl", new List<Oge>());
            var ms = saat.ElapsedMilliseconds;
            bool Gizli(string ad) => d.Bul("C:\\Kl\\" + ad) is var i && i >= 0 && (d.Bayrak[i] & Dizin.BayrakGizli) != 0;
            r.Dogru(degisti && Gizli("gizlenecek.txt") && !Gizli("gösterilecek.txt") && !Gizli("kalacak.txt") && d.Bul("C:\\Kl\\gösterilecek.txt") >= 0,
                "canlı: gizlenen ve gösterilen dosyanın işareti güncellendi");
            d.ToplamlariHesapla();
            r.Esit(d.CocuklariAl(kl).Length.ToString(CultureInfo.InvariantCulture) + "/" + d.Canli.ToString(CultureInfo.InvariantCulture), "3/5",
                "canlı: Windows'ta olmayan 100.000 dosya silindi (klasörde 3 dosya kaldı)");
            r.Dogru(ms < 2000, "canlı: 100.000 dosyanın silinmesi " + ms.ToString(CultureInfo.InvariantCulture) + " ms (2 sn'den az)");
        }
        finally
        {
            Tarayici.ListeleYerine = onceki;
        }
    }

    // ------------------------------------------------------------------ katlama

    private static void KatlamaDenetimi(Rapor r)
    {
        r.Esit(Katlama.Kat("KIRP"), "kirp", "katlama: büyük harf");
        r.Esit(Katlama.Kat("Kırp"), "kirp", "katlama: ı → i");
        r.Esit(Katlama.Kat("İSTANBUL ışık"), "istanbul isik", "katlama: İ ve ı");
        r.Esit(Katlama.Kat("ŞĞÜÖÇ şğüöç"), "sguoc sguoc", "katlama: Türkçe harfler");
        r.Esit(Katlama.Kat("Café Ärger Ñandú"), "cafe arger nandu", "katlama: aksanlı harfler");
        r.Esit(Katlama.Kat("a-b_c.1 (2) [3]"), "a-b_c.1 (2) [3]", "katlama: işaretler ve rakamlar değişmez");
        r.Esit(Katlama.Kat("ДОМ"), "дом", "katlama: başka alfabe küçülür");
        r.Esit(Katlama.Kat(""), "", "katlama: boş");
    }

    // ------------------------------------------------------------------ tür

    private static byte Tur(string ad)
    {
        var k = Katlama.Kat(ad).ToCharArray();
        return Turler.Bul(k, 0, k.Length);
    }

    private static void TurDenetimi(Rapor r)
    {
        r.Esit(Tur("video.MP4"), Turler.Video, "tür: .MP4 video");
        r.Esit(Tur("Tatil Fotoğrafı.JPEG"), Turler.Resim, "tür: .JPEG resim");
        r.Esit(Tur("şarkı.flac"), Turler.Ses, "tür: .flac ses");
        r.Esit(Tur("Fatura.pdf"), Turler.Belge, "tür: .pdf belge");
        r.Esit(Tur("yedek.tar.gz"), Turler.Arsiv, "tür: .tar.gz arşiv");
        r.Esit(Tur("Kurulum.msixbundle"), Turler.Program, "tür: en uzun uzantı (.msixbundle)");
        r.Esit(Tur("m2.m2ts"), Turler.Video, "tür: rakamlı uzantı (.m2ts)");
        r.Esit(Tur("3gp"), Turler.Diger, "tür: noktasız ad");
        r.Esit(Tur(".gitignore"), Turler.Diger, "tür: noktayla başlayan ad");
        r.Esit(Tur("sonu nokta."), Turler.Diger, "tür: noktayla biten ad");
        r.Esit(Tur("a.cokuzunbiruzanti"), Turler.Diger, "tür: tanınmayan uzun uzantı");
        r.Esit(Tur("a.mp4.part"), Turler.Diger, "tür: yalnızca son uzantı sayılır");
        r.Esit(Tur("a.ö"), Turler.Diger, "tür: harf dışı uzantı");
        r.Esit(Turler.Ad(Turler.Arsiv), "Arşiv", "tür adı");

        // Bulut eşitleme yer tutucuları (OneDrive) bağlantı değildir: içine girilir. Junction ve sembolik bağlantı bağlantıdır.
        r.Dogru(Tarayici.BulutYerTutucu(0x9000001A) && Tarayici.BulutYerTutucu(0x9000601A) && Tarayici.BulutYerTutucu(0x9000F01A), "tarama: bulut yer tutucusu etiketleri");
        r.Dogru(!Tarayici.BulutYerTutucu(0xA0000003) && !Tarayici.BulutYerTutucu(0xA000000C) && !Tarayici.BulutYerTutucu(0x9000001C), "tarama: junction, sembolik bağlantı, ProjFS bulut değil");
        r.Dogru(!new Oge("OneDrive", Tarayici.Ozellik(0x410, 0x9000601A), 0, 0).Baglanti && new Oge("OneDrive", Tarayici.Ozellik(0x410, 0x9000601A), 0, 0).Klasor,
            "tarama: OneDrive klasörü olağan klasör");
        r.Dogru(new Oge("bağ", Tarayici.Ozellik(0x410, 0xA0000003), 0, 0).Baglanti && new Oge("bağ", Tarayici.Ozellik(0x410, 0xA000000C), 0, 0).Baglanti,
            "tarama: junction ve sembolik bağlantı bağlantı sayılır");
        r.Esit(Tarayici.Ozellik(0x20, 0x9000601A), 0x20u, "tarama: yeniden ayrıştırma noktası olmayanın özelliği değişmez");
    }

    // ------------------------------------------------------------------ sorgu

    private static string Yaz(char[][] a) => string.Join("|", a.Select(x => new string(x)));

    private static void SorguDenetimi(Rapor r)
    {
        var q = new Sorgu("Tatil  2024");
        r.Esit(Yaz(q.Kelimeler), "tatil|2024", "sorgu: kelimeler (fazla boşluk)");
        q = new Sorgu(".PDF fatura");
        r.Esit(Yaz(q.Uzantilar) + "/" + Yaz(q.Kelimeler), ".pdf/fatura", "sorgu: .uzantı");
        q = new Sorgu("*.Mp4");
        r.Esit(Yaz(q.Uzantilar), ".mp4", "sorgu: *.uzantı");
        q = new Sorgu("\"Fatura\" *rapor*");
        r.Esit(Yaz(q.Kelimeler), "fatura|rapor", "sorgu: tırnak ve yıldız atılır");
        q = new Sorgu("Downloads\\ .mp4");
        r.Esit(string.Join("|", q.Yollar) + "/" + Yaz(q.Uzantilar), "downloads\\/.mp4", "sorgu: klasör ipucu");
        q = new Sorgu("C:/Users//Relio");
        r.Esit(string.Join("|", q.Yollar), "c:\\users\\relio", "sorgu: / ve çift \\ düzeltilir");
        q = new Sorgu(".tar.gz");
        r.Esit(Yaz(q.Kelimeler) + "/" + q.Uzantilar.Length, ".tar.gz/0", "sorgu: iki noktalı ifade kelime olarak aranır");
        r.Dogru(new Sorgu("  ").Bos && new Sorgu("*").Bos && new Sorgu("\\").Bos, "sorgu: boş, yalnızca * ya da \\");
        r.Dogru(!new Sorgu("a").Bos, "sorgu: tek harf boş değil");

        // Birden çok uzantı, "*.*", tırnak (boşluklu ifade, klasör), joker.
        q = new Sorgu(".JPG *.png");
        r.Esit(Yaz(q.Uzantilar) + "/" + q.Kelimeler.Length, ".jpg|.png/0", "sorgu: iki uzantı");
        r.Dogru(new Sorgu("*.*").Bos && new Sorgu(".*").Bos, "sorgu: *.* her şeye uyar (süzgeç değil)");
        q = new Sorgu("fatura *.*");
        r.Esit(Yaz(q.Kelimeler) + "/" + q.Uzantilar.Length, "fatura/0", "sorgu: kelime ve *.*");
        q = new Sorgu("\"Yıllık  Rapor\" 2024");
        r.Esit(Yaz(q.Kelimeler), "yillik  rapor|2024", "sorgu: tırnak içi boşluklarıyla tek ifade");
        q = new Sorgu("\"C:\\Program Files\\\" .exe");
        r.Esit(string.Join("|", q.Yollar) + "/" + Yaz(q.Uzantilar), "c:\\program files\\/.exe", "sorgu: tırnak içinde boşluklu klasör");
        q = new Sorgu("rapor**2024 a?c *son*");
        r.Esit(Yaz(q.Kelimeler) + "/" + string.Join(",", q.Jokerli), "rapor*2024|a?c|son/True,True,False", "sorgu: joker (art arda * bir sayılır)");
        q = new Sorgu("\".pdf\" *.doc*");
        r.Esit(Yaz(q.Kelimeler) + "/" + q.Uzantilar.Length, ".pdf|.doc/0", "sorgu: tırnaklı uzantı ve * içeren uzantı kelime olarak");
        q = new Sorgu("\"kapanmayan tırnak");
        r.Esit(Yaz(q.Kelimeler), "kapanmayan tirnak", "sorgu: kapanmayan tırnak sona kadar");

        bool U(string ad, string sorgu)
        {
            var kat = Katlama.Kat(ad).ToCharArray();
            return Dizin.Uyar(kat, 0, kat.Length, new Sorgu(sorgu));
        }

        r.Dogru(U("tatil.JPG", ".jpg .png") && U("logo.png", "*.jpg *.png") && !U("a.gif", ".jpg .png"), "arama: uzantılardan biri");
        r.Dogru(U("Fatura Ocak.pdf", "fatura *.*") && U("x.pdf", "*.pdf *.*"), "arama: *.* süzgeç değil");
        r.Dogru(U("Yıllık Rapor 2024.pdf", "\"yıllık rapor\"") && !U("Rapor yıllık.pdf", "\"yıllık rapor\"") && U("Rapor yıllık.pdf", "yıllık rapor"),
            "arama: tırnak içi aynen ve sırayla, tırnaksız kelimeler sırasız");
        r.Dogru(U("rapor_son_2024.xlsx", "rapor*2024") && !U("2024 rapor.xlsx", "rapor*2024") && U("RAPOR2024", "rapor*2024"), "arama: * araya her şey (boş da)");
        r.Dogru(U("abc.txt", "a?c") && !U("ac.txt", "a?c") && U("belge.docx", ".do?x") && !U("belge.doc", ".do?x"), "arama: ? tek karakter (uzantıda da)");
        r.Dogru(U("ab-cd-ef", "a*c*e") && !U("ab-ef-cd", "a*c*e") && U("xyz", "?") && !U("ab", "a*b*c"), "arama: birden çok * sırayla");
        // Adın tamamı uzantı olan dosyalar (".gitignore", ".env"): uzantısıyla aranınca bulunur (eskiden yalnızca daha uzun adlar bulunuyordu).
        r.Dogru(U(".gitignore", ".gitignore") && U(".GitIgnore", "*.gitignore") && U("proje.gitignore", ".gitignore") && !U("gitignore", ".gitignore") &&
                !U("x.gitignore2", ".gitignore"), "arama: adın tamamı uzantıysa da bulunur (.gitignore)");
        r.Dogru(U(".env", ".env .txt") && U("not.txt", ".env .txt") && !U("env", ".env .txt") && U(".txt", ".txt"), "arama: uzantılardan biri, adın tamamı uzantıyken de");
    }

    // ------------------------------------------------------------------ dizin

    /// <summary>Denetim dizini (C: kökü, bilinen ağaç). Zamanlar: dakika numarası.</summary>
    internal sealed class Agac
    {
        public readonly Dizin D = new(16);
        public readonly Dictionary<string, int> No = new(StringComparer.Ordinal);
        public static readonly long T0 = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc).ToFileTimeUtc();

        public int Ekle(string yol, long boyut = -1, int dakika = 0, uint ozellik = 0)
        {
            var klasor = boyut < 0;
            var ayrac = yol.LastIndexOf('\\');
            var ust = ayrac < 0 ? -1 : No[yol.Substring(0, ayrac)];
            var ad = ayrac < 0 ? yol : yol.Substring(ayrac + 1);
            var i = D.Ekle(ust, ad, klasor, klasor ? 0 : boyut, T0 + dakika * 600_000_000L, klasor ? ozellik | 0x10 : ozellik);
            No[yol] = i;
            return i;
        }
    }

    internal static Agac OrnekAgac()
    {
        var a = new Agac();
        a.Ekle("C:");
        a.Ekle("C:\\Users");
        a.Ekle("C:\\Users\\relio");
        a.Ekle("C:\\Users\\relio\\Downloads");
        a.Ekle("C:\\Users\\relio\\Downloads\\tatil-2024.mp4", 1000, 10);
        a.Ekle("C:\\Users\\relio\\Downloads\\Fatura Ocak.PDF", 2000, 20);
        a.Ekle("C:\\Users\\relio\\Downloads\\KIRP.txt", 10, 30);
        a.Ekle("C:\\Users\\relio\\AppData");
        a.Ekle("C:\\Users\\relio\\AppData\\log.txt", 5, 90);
        a.Ekle("C:\\Users\\relio\\.gizli");
        a.Ekle("C:\\Users\\relio\\.gizli\\not.txt", 7, 80);
        a.Ekle("C:\\Users\\relio\\gizli-dosya.txt", 3, 85, 0x2);
        a.Ekle("C:\\Users\\relio\\gelecek.txt", 4, 60 * 24 * 3650);
        a.Ekle("C:\\Users\\Public");
        a.Ekle("C:\\Windows");
        a.Ekle("C:\\Windows\\System32");
        a.Ekle("C:\\Windows\\System32\\kernel32.dll", 50000, 70);
        a.Ekle("C:\\Proje");
        a.Ekle("C:\\Proje\\Relios");
        a.Ekle("C:\\Proje\\Relios\\Kırp.exe", 70000, 40);
        a.Ekle("C:\\Proje\\büyük.iso", 900000, 50);
        a.Ekle("C:\\Proje\\bağlantı", -1, 0, 0x400);
        a.D.ToplamlariHesapla();
        return a;
    }

    private static string[] Ara(Agac a, string metin, byte tur = 255, bool klasorler = true, bool dosyalar = true) =>
        a.D.Ara(new Sorgu(metin, tur, klasorler, dosyalar), CancellationToken.None).Select(i => a.D.Yol(i)).OrderBy(x => x, StringComparer.Ordinal).ToArray();

    private static void DizinDenetimi(Rapor r)
    {
        var a = OrnekAgac();
        var d = a.D;
        r.Esit(d.Sayi, 22, "dizin: öğe sayısı");
        r.Esit(d.Canli, 22, "dizin: canlı öğe sayısı");
        r.Esit(d.Yol(a.No["C:"]), "C:\\", "dizin: kökün yolu");
        r.Esit(d.Yol(a.No["C:\\Users\\relio\\Downloads\\tatil-2024.mp4"]), "C:\\Users\\relio\\Downloads\\tatil-2024.mp4", "dizin: tam yol");
        r.Esit(d.KlasorYolu(a.No["C:\\Users\\relio\\Downloads\\tatil-2024.mp4"]), "C:\\Users\\relio\\Downloads", "dizin: klasör yolu");
        r.Esit(d.KlasorYolu(a.No["C:\\Users"]), "C:\\", "dizin: kökteki öğenin klasörü");
        r.Esit(d.KlasorYolu(a.No["C:"]), "", "dizin: kökün klasörü yok");
        r.Esit(d.Bul("C:\\Users\\relio\\Downloads\\tatil-2024.mp4"), a.No["C:\\Users\\relio\\Downloads\\tatil-2024.mp4"], "bul: tam yol");
        r.Esit(d.Bul("c:\\USERS\\Relio\\downloads\\"), a.No["C:\\Users\\relio\\Downloads"], "bul: büyük / küçük harf ve sondaki \\");
        r.Esit(d.Bul("C:\\"), a.No["C:"], "bul: kök (C:\\)");
        r.Esit(d.Bul("C:"), a.No["C:"], "bul: kök (C:)");
        r.Esit(d.Bul("C:\\Users\\yok"), -1, "bul: olmayan");
        r.Esit(d.Bul("D:\\Users"), -1, "bul: olmayan disk");
        r.Esit(d.Bul(""), -1, "bul: boş yol");

        // Klasör toplamları.
        r.Esit(d.Toplam[a.No["C:\\Users\\relio\\Downloads"]], 3010L, "toplam: klasör");
        r.Esit(d.Toplam[a.No["C:\\Users\\relio"]], 3010L + 5 + 7 + 3 + 4, "toplam: iç içe klasör");
        r.Esit(d.Toplam[a.No["C:"]], 3010L + 5 + 7 + 3 + 4 + 50000 + 70000 + 900000, "toplam: kök");
        r.Esit(d.Boyut[a.No["C:\\Users"]], 0L, "boyut: klasörde 0");

        // Arama.
        r.Esit(string.Join("|", Ara(a, "tatil")), "C:\\Users\\relio\\Downloads\\tatil-2024.mp4", "ara: tek kelime");
        r.Esit(Ara(a, "TATİL 2024").Length, 1, "ara: büyük harf, Türkçe İ, iki kelime");
        r.Esit(Ara(a, "2024 tatil").Length, 1, "ara: kelime sırası önemsiz");
        r.Esit(Ara(a, "tatil 2025").Length, 0, "ara: kelimelerin hepsi geçmeli");
        r.Esit(string.Join("|", Ara(a, "kirp")), "C:\\Proje\\Relios\\Kırp.exe|C:\\Users\\relio\\Downloads\\KIRP.txt", "ara: kirp → Kırp ve KIRP");
        r.Esit(Ara(a, "kırp").Length, 2, "ara: kırp → aynısı");
        r.Esit(string.Join("|", Ara(a, ".pdf")), "C:\\Users\\relio\\Downloads\\Fatura Ocak.PDF", "ara: uzantı");
        r.Esit(Ara(a, "*.PDF fatura ocak").Length, 1, "ara: uzantı + kelimeler (boşluklu ad)");
        r.Esit(Ara(a, ".df").Length, 0, "ara: uzantı tam eşleşmeli (.df ≠ .pdf)");
        r.Esit(string.Join("|", Ara(a, "", Turler.Video)), "C:\\Users\\relio\\Downloads\\tatil-2024.mp4", "ara: yalnızca tür (video)");
        r.Esit(string.Join("|", Ara(a, "relio", Turler.Klasor)), "C:\\Proje\\Relios|C:\\Users\\relio", "ara: tür klasör (relio, Relios)");
        r.Esit(Ara(a, "relio", 255, klasorler: false).Length, 0, "ara: klasörler hariç");
        r.Esit(Ara(a, "relio", 255, dosyalar: false).Length, 2, "ara: dosyalar hariç");
        r.Esit(Ara(a, "kernel32.dll").Length, 1, "ara: tam ad (noktalı)");
        r.Esit(Ara(a, "büyük").Length, 1, "ara: ü");
        r.Esit(Ara(a, "buyuk").Length, 1, "ara: buyuk → büyük");
        r.Esit(string.Join("|", Ara(a, "downloads\\")),
            "C:\\Users\\relio\\Downloads|C:\\Users\\relio\\Downloads\\Fatura Ocak.PDF|C:\\Users\\relio\\Downloads\\KIRP.txt|C:\\Users\\relio\\Downloads\\tatil-2024.mp4",
            "ara: klasör ipucu (klasör ve içindekiler)");
        r.Esit(Ara(a, "downloads\\ .mp4").Length, 1, "ara: klasör ipucu + uzantı");
        r.Esit(string.Join("|", Ara(a, "proje\\relios")), "C:\\Proje\\Relios|C:\\Proje\\Relios\\Kırp.exe", "ara: iki klasörlü ipucu");
        r.Esit(string.Join("|", Ara(a, "relios\\kırp")), "C:\\Proje\\Relios\\Kırp.exe", "ara: klasör + ad ipucu (Türkçe harf)");
        r.Esit(Ara(a, "c:\\users\\").Length, 13, "ara: tam yol ipucu (C:\\Users altındakiler)");
        r.Esit(Ara(a, "users\\ tatil").Length, 1, "ara: ipucu + kelime");
        r.Esit(Ara(a, "windows\\ tatil").Length, 0, "ara: ipucu tutmuyor");

        // Güncelleme ve silme.
        d.Guncelle(a.No["C:\\Users\\relio\\Downloads\\KIRP.txt"], 110, a.D.Zaman[a.No["C:\\Users\\relio\\Downloads\\KIRP.txt"]]);
        d.ToplamlariHesapla();
        r.Esit(d.Toplam[a.No["C:\\Users\\relio\\Downloads"]], 3110L, "güncelle: klasör toplamı değişti");
        var surum = d.Surum;
        d.Sil(a.No["C:\\Users\\relio\\Downloads"]);
        r.Dogru(d.Surum > surum, "sil: sürüm arttı");
        r.Esit(Ara(a, "tatil").Length, 0, "sil: içindekiler de silindi");
        r.Esit(d.Bul("C:\\Users\\relio\\Downloads"), -1, "sil: silinen bulunmuyor");
        r.Esit(d.Bul("C:\\Users\\relio\\Downloads\\KIRP.txt"), -1, "sil: silinenin içindeki bulunmuyor");
        d.ToplamlariHesapla();
        r.Esit(d.Canli, 18, "sil: canlı öğe sayısı");
        r.Esit(d.Toplam[a.No["C:\\Users\\relio"]], 5L + 7 + 3 + 4, "sil: üst klasörün toplamı azaldı");
        var yeni = d.Ekle(a.No["C:\\Users\\relio"], "Downloads", true, 0, Agac.T0, 0x10);
        d.Ekle(yeni, "yeni.mp4", false, 77, Agac.T0, 0);
        r.Esit(d.Bul("C:\\Users\\relio\\Downloads\\yeni.mp4"), yeni + 1, "sil + yeniden ekle: aynı adla yeni klasör");
        r.Esit(Ara(a, "downloads\\").Length, 2, "sil + yeniden ekle: arama yeni klasörü buluyor");

        // Klasör boyutları canlı değişikliklerden sonra (pencere sonuçları her yenilerken çağırır): değiştiyse yeniden hesaplanır, değişmediyse
        // hesap yapılmaz. Yeni eklenen klasörün boyutu o ana kadar boştur (eskiden aramada hep boş kalıyordu).
        r.Esit(d.Toplam[yeni], 0L, "toplamlar: yeni klasörün boyutu hesaplanana kadar boş");
        d.ToplamlariGuncelle();
        r.Dogru(d.Toplam[yeni] == 77 && d.Toplam[a.No["C:\\Users\\relio"]] == 5L + 7 + 3 + 4 + 77 && d.Canli == 20, "toplamlar: değişiklikten sonra güncellendi (yeni klasör 77 bayt)");
        var hesaplanan = d.Toplam;
        d.ToplamlariGuncelle();
        r.Dogru(ReferenceEquals(d.Toplam, hesaplanan), "toplamlar: değişiklik yokken yeniden hesaplanmıyor");
        d.Guncelle(yeni + 1, 1077, Agac.T0);
        d.ToplamlariGuncelle();
        r.Dogru(!ReferenceEquals(d.Toplam, hesaplanan) && d.Toplam[yeni] == 1077, "toplamlar: dosya büyüyünce klasörün boyutu da");
        d.Sil(yeni + 1);
        d.ToplamlariGuncelle();
        r.Dogru(d.Toplam[yeni] == 0 && d.Canli == 19, "toplamlar: dosya silinince klasörün boyutu ve öğe sayısı");
    }

    // ------------------------------------------------------------------ sıralama

    private static void SiralamaDenetimi(Rapor r)
    {
        var d = new Dizin(16);
        var kok = d.Ekle(-1, "C:", true, 0, 0, 0x10);
        var adlar = new[] { "b", "A", "ç", "c", "Ç2", "a", "abcd1", "abcd0", "ABCD2", "abc", "İzmir", "ılık", "Ilgaz" };
        foreach (var ad in adlar)
        {
            d.Ekle(kok, ad, false, 0, 0, 0);
        }

        var hepsi = Enumerable.Range(1, adlar.Length).ToArray();
        var sirali = Siralayici.Sirala(d, (int[])hepsi.Clone(), Siralama.Ad, false, CancellationToken.None).Select(d.Ad).ToArray();
        r.Esit(string.Join(" ", sirali), "A a abc abcd0 abcd1 ABCD2 b c ç Ç2 Ilgaz ılık İzmir", "sırala: ada göre (Türkçe harfler ve büyük harf)");
        var ters = Siralayici.Sirala(d, (int[])hepsi.Clone(), Siralama.Ad, true, CancellationToken.None).Select(d.Ad).ToArray();
        r.Esit(string.Join(" ", ters), string.Join(" ", sirali.Reverse()), "sırala: ada göre ters");

        // Hızlı sıralama, karşılaştırmayla yapılan sıralamayla birebir aynı olmalı (çok sayıda rastgele ad, ortak önekler).
        var rnd = new Random(12345);
        const string Harfler = "aAbBcCçÇdeEgğGĞiİıIoOöÖsSşŞuUüÜ0123 ._-";
        var d2 = new Dizin(16);
        var k2 = d2.Ekle(-1, "C:", true, 0, 0, 0x10);
        for (var i = 0; i < 20000; i++)
        {
            var uz = 1 + rnd.Next(9);
            var sb = new StringBuilder(rnd.Next(4) == 0 ? "abcd" : "");
            for (var j = 0; j < uz; j++)
            {
                sb.Append(Harfler[rnd.Next(Harfler.Length)]);
            }

            d2.Ekle(k2, sb.ToString(), false, 0, 0, 0);
        }

        var dizi = Enumerable.Range(1, 20000).ToArray();
        var hizli = (int[])dizi.Clone();
        Siralayici.AdaGoreSirala(d2, hizli, CancellationToken.None);
        var yavas = (int[])dizi.Clone();
        Array.Sort(yavas, d2.AdKarsilastir);
        r.Dogru(hizli.SequenceEqual(yavas), "sırala: hızlı ada göre sıralama karşılaştırmalıyla aynı (20.000 rastgele ad)");

        var a = OrnekAgac();
        var dosyalar = a.D.Ara(new Sorgu("", 255, klasorler: false), CancellationToken.None);
        var boyut = Siralayici.Sirala(a.D, (int[])dosyalar.Clone(), Siralama.Boyut, true, CancellationToken.None);
        r.Esit(a.D.Ad(boyut[0]) + "," + a.D.Ad(boyut[1]), "büyük.iso,Kırp.exe", "sırala: boyuta göre büyükten küçüğe");
        var tarih = Siralayici.Sirala(a.D, (int[])dosyalar.Clone(), Siralama.Tarih, false, CancellationToken.None);
        r.Esit(a.D.Ad(tarih[0]), "tatil-2024.mp4", "sırala: tarihe göre eskiden yeniye");
        var klasorler = a.D.Ara(new Sorgu("", 255, dosyalar: false), CancellationToken.None);
        var kb = Siralayici.Sirala(a.D, (int[])klasorler.Clone(), Siralama.Boyut, true, CancellationToken.None);
        r.Esit(a.D.Ad(kb[0]) + "," + a.D.Ad(kb[1]), "C:,Proje", "sırala: klasörler içindekilerin toplamına göre");
        var kl = Siralayici.Sirala(a.D, a.D.Ara(new Sorgu(".txt"), CancellationToken.None), Siralama.Klasor, false, CancellationToken.None).Select(a.D.Yol).ToArray();
        r.Esit(string.Join("|", kl),
            "C:\\Users\\relio\\gelecek.txt|C:\\Users\\relio\\gizli-dosya.txt|C:\\Users\\relio\\.gizli\\not.txt|C:\\Users\\relio\\AppData\\log.txt|C:\\Users\\relio\\Downloads\\KIRP.txt",
            "sırala: klasöre göre (önce klasör, sonra ad)");
    }

    private static void KisiselDenetimi(Rapor r)
    {
        var a = OrnekAgac();
        var dosyalar = a.D.Ara(new Sorgu("", 255, klasorler: false), CancellationToken.None);
        var yeni = Siralayici.Sirala(a.D, dosyalar, Siralama.Tarih, true, CancellationToken.None);
        var k = Siralayici.Kisisel(a.D, yeni, 100).Select(a.D.Ad).ToArray();
        r.Esit(string.Join("|", k), "büyük.iso|Kırp.exe|KIRP.txt|Fatura Ocak.PDF|tatil-2024.mp4",
            "son değişenler: Windows, AppData, gizli dosya, noktalı klasör ve gelecek tarihli dosya hariç, yeniden eskiye");
        r.Esit(Siralayici.Kisisel(a.D, yeni, 2).Length, 2, "son değişenler: sınır");
    }

    /// <summary>
    /// 1.2.0: sistem dosyaları düğmesi bütün görünümlerde (listenin başından seçme, sayma), "Yer kaplayanlar > Klasörler"de klasörün
    /// içindekiler (iç içe klasörler ayrı satır değil), içine girilen sistem klasörü.
    /// </summary>
    private static void GezmeVeSistemDenetimi(Rapor r)
    {
        var a = OrnekAgac();
        var d = a.D;
        var yok = CancellationToken.None;
        string Adlar(IEnumerable<int> ogeler) => string.Join("|", ogeler.Select(d.Ad));
        int[] Buyukten(int[] ogeler) => Siralayici.Sirala(d, (int[])ogeler.Clone(), Siralama.Boyut, true, yok);
        var bos = new Sorgu("");

        // Klasörün doğrudan içindekiler: iç içe klasörler ayrı satır olmaz, satırların toplamı klasörün toplamıdır.
        var kok = Siralayici.Icindekiler(d, a.No["C:"], bos, yok);
        r.Esit(Adlar(Buyukten(kok)), "Proje|Windows|Users", "klasörün içi: diskin kökünde yalnızca doğrudan içindekiler, büyükten küçüğe");
        r.Esit(Siralayici.Yer(d, kok), d.Toplam[a.No["C:"]], "klasörün içi: satırların toplamı diskin toplamı (aynı yer iki kez sayılmıyor)");
        var relio = a.No["C:\\Users\\relio"];
        var ic = Siralayici.Icindekiler(d, relio, bos, yok);
        r.Esit(Adlar(Buyukten(ic)), "Downloads|.gizli|AppData|gelecek.txt|gizli-dosya.txt", "klasörün içi: dosyalar ve klasörler birlikte, boyuta göre");
        r.Esit(Siralayici.Yer(d, ic), d.Toplam[relio], "klasörün içi: satırların toplamı klasörün toplamı");
        r.Esit(Siralayici.Yer(d, ic), 3029L, "klasörün içi: toplam (3010 + 7 + 5 + 4 + 3)");
        r.Esit(Siralayici.Icindekiler(d, a.No["C:\\Users\\Public"], bos, yok).Length, 0, "klasörün içi: boş klasör");
        r.Esit(Siralayici.Icindekiler(d, a.No["C:\\Proje\\bağlantı"], bos, yok).Length, 0, "klasörün içi: bağlantının içi yok");
        r.Dogru(Siralayici.Icindekiler(d, -1, bos, yok).Length == 0 && Siralayici.Icindekiler(d, d.Sayi, bos, yok).Length == 0 &&
                Siralayici.Icindekiler(d, a.No["C:\\Proje\\büyük.iso"], bos, yok).Length == 0, "klasörün içi: olmayan öğe ve dosya için boş (hata yok)");

        // Süzgeç yazılıysa klasörün altındaki (her derinlikte) uyanlar; başka klasördekiler değil.
        r.Esit(Adlar(Siralayici.Icindekiler(d, relio, new Sorgu(".txt"), yok).OrderBy(i => d.Ad(i), StringComparer.Ordinal)),
            "KIRP.txt|gelecek.txt|gizli-dosya.txt|log.txt|not.txt", "klasörün içi: süzgeç alt klasörlerdekileri de bulur");
        r.Esit(Adlar(Siralayici.Icindekiler(d, a.No["C:\\Users\\relio\\Downloads"], new Sorgu(".txt"), yok)), "KIRP.txt", "klasörün içi: süzgeç yalnızca o klasörün altında");
        r.Esit(Siralayici.Icindekiler(d, a.No["C:\\Proje"], new Sorgu(".txt"), yok).Length, 0, "klasörün içi: süzgece uyan yoksa boş");
        r.Esit(Adlar(Siralayici.Icindekiler(d, a.No["C:"], new Sorgu("relios"), yok)), "Relios", "klasörün içi: süzgeç klasörleri de bulur");
        var kirp = a.No["C:\\Proje\\Relios\\Kırp.exe"];
        r.Dogru(Siralayici.Altinda(d, kirp, a.No["C:\\Proje"]) && Siralayici.Altinda(d, kirp, a.No["C:"]) && !Siralayici.Altinda(d, kirp, a.No["C:\\Users"]) &&
                !Siralayici.Altinda(d, a.No["C:\\Proje"], a.No["C:\\Proje"]) && !Siralayici.Altinda(d, a.No["C:"], a.No["C:"]) && !Siralayici.Altinda(d, -1, a.No["C:"]),
            "klasörün altında: her derinlikte; klasörün kendisi ve başka dal değil");

        // Sistem yeri: içine girilen klasörün içindekilerin hepsi sistem dosyası sayılıyorsa (kullanıcı kendisi girdi) ayrılmazlar.
        r.Dogru(Siralayici.SistemYeri(d, a.No["C:\\Windows"]) && Siralayici.SistemYeri(d, a.No["C:\\Windows\\System32"]) &&
                Siralayici.SistemYeri(d, a.No["C:\\Users\\relio\\AppData"]) && Siralayici.SistemYeri(d, a.No["C:\\Users\\relio\\.gizli"]),
            "sistem yeri: Windows ve altı, AppData, noktalı klasör");
        r.Dogru(!Siralayici.SistemYeri(d, a.No["C:"]) && !Siralayici.SistemYeri(d, relio) && !Siralayici.SistemYeri(d, a.No["C:\\Proje"]) && !Siralayici.SistemYeri(d, -1),
            "sistem yeri: disk kökü, kullanıcı klasörü, proje klasörü değil");
        var ob = new Dictionary<int, bool>();
        r.Esit(Adlar(ic.Where(i => Siralayici.Sistem(d, i, ob)).OrderBy(i => d.Ad(i), StringComparer.Ordinal)), ".gizli|AppData|gizli-dosya.txt",
            "sistem yeri olmayan klasörün doğrudan içindekilerde: gizli işaretliler ve kendisi sistem yeri olan klasörler (AppData, noktalı klasör)");
        // Sistem yeri olan klasörün kendisi de sistem öğesidir: sistem dosyaları gizliyken diskin kökünde "Windows" satırı da gizlenir
        // (1.2.0'da klasörün içi gizleniyor, kendisi listede kalıyordu).
        var kokSistem = kok.Where(i => Siralayici.Sistem(d, i, ob)).ToArray();
        r.Esit(Adlar(kokSistem), "Windows", "sistem: diskin kökünde Windows klasörünün kendisi sistem öğesi (Users ve Proje değil)");
        r.Dogru(!Siralayici.Sistem(d, a.No["C:"], ob) && !Siralayici.Sistem(d, relio, ob) && !Siralayici.Sistem(d, a.No["C:\\Proje\\Relios"], ob) &&
                Siralayici.Sistem(d, a.No["C:\\Windows\\System32"], ob),
            "sistem: disk, kullanıcı ve proje klasörleri sistem öğesi değil; sistem klasörünün alt klasörü öyle");

        // Sistem dosyalarını ayırma ve sayma (bütün görünümlerde aynı kural).
        var dosyalar = d.Ara(new Sorgu("", 255, klasorler: false), yok);
        var kisisel = Siralayici.SistemsizSuz(d, dosyalar, out var ayrilan, yok);
        r.Dogru(ayrilan == 4 && kisisel.Length == dosyalar.Length - 4 && !kisisel.Any(i => Siralayici.Sistem(d, i, ob)),
            "sistem ayırma: 4 sistem dosyası ayrıldı (kernel32.dll, log.txt, not.txt, gizli-dosya.txt)");
        var tek = new[] { a.No["C:\\Proje\\büyük.iso"] };
        r.Dogru(ReferenceEquals(Siralayici.SistemsizSuz(d, tek, out var hic, yok), tek) && hic == 0, "sistem ayırma: ayrılan yoksa liste aynen kalır, sayı 0");
        var ayiklanan = Siralayici.SistemsizSuz(d, ic, out var gizliSayi, yok);
        r.Dogru(gizliSayi == 3 && Siralayici.Yer(d, ic) - Siralayici.Yer(d, ayiklanan) == 15 && Adlar(Buyukten(ayiklanan)) == "Downloads|gelecek.txt",
            "klasörün içi: gizlenen 3 öğe (.gizli 7 + AppData 5 + gizli-dosya.txt 3 = 15 bayt), kalan Downloads ve gelecek.txt");
        var kokAyiklanan = Siralayici.SistemsizSuz(d, kok, out var kokGizli, yok);
        r.Dogru(kokGizli == 1 && Adlar(Buyukten(kokAyiklanan)) == "Proje|Users" && Siralayici.Yer(d, kok) - Siralayici.Yer(d, kokAyiklanan) == d.Toplam[a.No["C:\\Windows"]],
            "diskin kökü: sistem dosyaları gizliyken Windows satırı da gizlenir, kapladığı yer sayılır");

        // Listenin başından seçme: en büyük dosyalar, sistem dosyaları atlanarak ya da atlanmadan; atlananların sayısı.
        var buyukten = Buyukten(dosyalar);
        r.Esit(Adlar(Siralayici.Ilkler(d, buyukten, 100, sistemDahil: true, zamanKurali: false, out var s1)),
            "büyük.iso|Kırp.exe|kernel32.dll|Fatura Ocak.PDF|tatil-2024.mp4|KIRP.txt|not.txt|log.txt|gelecek.txt|gizli-dosya.txt", "en büyükler: sistem dosyalarıyla (öntanımlı)");
        r.Esit(s1, 0, "en büyükler: sistem dosyaları gösterilirken atlanan yok");
        r.Esit(Adlar(Siralayici.Ilkler(d, buyukten, 100, sistemDahil: false, zamanKurali: false, out var s2)),
            "büyük.iso|Kırp.exe|Fatura Ocak.PDF|tatil-2024.mp4|KIRP.txt|gelecek.txt", "en büyükler: sistem dosyaları gizliyken (zaman kuralı yok: gelecek tarihli de çıkar)");
        r.Esit(s2, 4, "en büyükler: listenin sonuna kadar bakıldıysa atlanan sistem dosyası sayısı tam");
        r.Esit(Adlar(Siralayici.Ilkler(d, buyukten, 2, sistemDahil: false, zamanKurali: false, out var s3)), "büyük.iso|Kırp.exe", "en büyükler: sınır");
        r.Esit(s3, -1, "en büyükler: liste dolunca gerisine bakılmaz (atlanan sayılmadı: -1)");
        r.Esit(Adlar(Siralayici.Ilkler(d, buyukten, 3, sistemDahil: true, zamanKurali: false, out var s4)) + " " + s4, "büyük.iso|Kırp.exe|kernel32.dll 0",
            "en büyükler: sistem dosyalarıyla sınır (atlanan 0)");
        r.Dogru(Siralayici.Ilkler(d, Array.Empty<int>(), 10, false, true, out var s5).Length == 0 && s5 == 0, "en büyükler: boş liste");

        // Son değişenler: sistem dosyaları gösterilince de zamanı gelecekte olan çıkmaz.
        var yeni = Siralayici.Sirala(d, (int[])dosyalar.Clone(), Siralama.Tarih, true, yok);
        r.Esit(Adlar(Siralayici.Kisisel(d, yeni, 100, sistemDahil: true)),
            "log.txt|gizli-dosya.txt|not.txt|kernel32.dll|büyük.iso|Kırp.exe|KIRP.txt|Fatura Ocak.PDF|tatil-2024.mp4",
            "son değişenler: sistem dosyalarıyla (gelecek tarihli yine hariç)");
        r.Esit(Adlar(Siralayici.Ilkler(d, yeni, 100, sistemDahil: false, zamanKurali: true, out var s6)) + " " + s6,
            "büyük.iso|Kırp.exe|KIRP.txt|Fatura Ocak.PDF|tatil-2024.mp4 4", "son değişenler: sistem dosyaları gizliyken, atlanan 4");

        // Yalnızca harfi farklı iki klasör (büyük / küçük harfe duyarlı klasörde olur): yol hangisini söylüyorsa o bulunur; içine girilen
        // klasör yoluyla tutulduğu için öbürünün içindekiler gösterilmez. Harfi tutmayan yol ilk uyanı bulur (eskisi gibi).
        var bd = new Dizin(16);
        var bk = bd.Ekle(bd.Ekle(-1, "C:", true, 0, 0, 0x10), "Kaynak", true, 0, 0, 0x10);
        var buyukHarfli = bd.Ekle(bk, "Build", true, 0, 0, 0x10);
        var kucukHarfli = bd.Ekle(bk, "build", true, 0, 0, 0x10);
        var kucuktekiDosya = bd.Ekle(kucukHarfli, "b.txt", false, 5, 1, 0x20);
        r.Dogru(bd.Bul("C:\\Kaynak\\Build") == buyukHarfli && bd.Bul("C:\\Kaynak\\build") == kucukHarfli && bd.Bul("C:\\Kaynak\\build\\b.txt") == kucuktekiDosya &&
                bd.Bul("c:\\kaynak\\build\\B.TXT") == kucuktekiDosya,
            "bul: yalnızca harfi farklı iki klasörden yolun söylediği bulunur");
        r.Dogru(bd.Bul("C:\\KAYNAK\\BUILD") == buyukHarfli && bd.Bul("c:\\kaynak") == bk && bd.Bul("C:\\Kaynak\\Buıld") < 0, "bul: harfi tutmayan yol ilk uyanı bulur");

        // Silinen klasör: içindekiler boş (pencere "bu klasör artık yok" yazar), üst klasörün içinde de görünmez.
        var indirilenler = a.No["C:\\Users\\relio\\Downloads"];
        d.Sil(indirilenler);
        r.Dogru(Siralayici.Icindekiler(d, indirilenler, bos, yok).Length == 0 && d.Bul("C:\\Users\\relio\\Downloads") < 0 &&
                !Siralayici.Icindekiler(d, relio, bos, yok).Contains(indirilenler), "klasörün içi: silinen klasör boş, üstünün içinde görünmüyor");
    }

    /// <summary>
    /// 1.2.1: kapsamlı incelemede bulunanların denetimleri (sorguda "klasör\*.uzantı", sistem kuralının öbür dalları, listenin başından
    /// seçmede iptal ve zamansız dosya, gizli işaretinin dizin sürümünü değiştirmesi, yolun baştan kısaltılması, artık geçici kayıt dosyaları,
    /// çok dosyalı kopya grubu).
    /// </summary>
    private static void Duzeltmeler121(Rapor r)
    {
        var yok = CancellationToken.None;

        // Sorgu: klasör ipucu + jokerli ad kalıbı ("downloads\*.mp4"; eskiden bütünü yolda aynen aranıyor, hiçbir şey bulunmuyordu).
        var q = new Sorgu("Downloads\\*.MP4");
        r.Esit(string.Join("|", q.Yollar) + "/" + Yaz(q.Uzantilar) + "/" + q.Kelimeler.Length, "downloads\\/.mp4/0", "sorgu: klasör\\*.uzantı (klasör ipucu ve uzantı)");
        q = new Sorgu("projeler\\rapor*2024");
        r.Esit(string.Join("|", q.Yollar) + "/" + Yaz(q.Kelimeler), "projeler\\/rapor*2024", "sorgu: klasör\\jokerli ad");
        q = new Sorgu("\"C:\\Program Files\\*.exe\"");
        r.Esit(string.Join("|", q.Yollar) + "/" + Yaz(q.Uzantilar), "c:\\program files\\/.exe", "sorgu: tırnak içinde boşluklu klasör\\*.uzantı");
        q = new Sorgu("*\\downloads\\*");
        r.Esit(string.Join("|", q.Yollar) + "/" + q.Kelimeler.Length + "/" + q.Uzantilar.Length, "\\downloads\\/0/0", "sorgu: *\\klasör\\* eskisi gibi yalnızca klasör ipucu");
        q = new Sorgu("projeler\\.git");
        r.Esit(string.Join("|", q.Yollar) + "/" + q.Uzantilar.Length, "projeler\\.git/0", "sorgu: jokersiz klasör\\.ad eskisi gibi klasör ipucu (noktalı klasör aranabilsin)");
        var a = OrnekAgac();
        r.Esit(string.Join("|", Ara(a, "downloads\\*.pdf").Select(y => y.Substring(y.LastIndexOf('\\') + 1))), "Fatura Ocak.PDF", "arama: klasör\\*.uzantı yalnızca o klasördeki o uzantılı dosyalar");
        r.Esit(Ara(a, "downloads\\*.pdf").Length + "/" + Ara(a, "proje\\*.pdf").Length + "/" + Ara(a, "relio\\k?rp*").Length, "1/0/1", "arama: klasör\\kalıp (başka klasörde yok; ? ve * adda)");

        // Sistem kuralının öbür dalları: node_modules (her yerde), diskin kökündeki program klasörleri (yalnızca kökte), klasörün kendisi.
        var sd = new Dizin(64, 4096);
        var c = sd.Ekle(-1, "C:", true, 0, 0, 0x10);
        int K(int ust, string ad, uint oz = 0x10) => sd.Ekle(ust, ad, true, 0, 0, oz);
        int F(int ust, string ad, long zaman = 1) => sd.Ekle(ust, ad, false, 10, zaman, 0x20);
        var proje = K(c, "Proje");
        var nm = K(proje, "node_modules");
        var nmDosya = F(K(nm, "paket"), "index.js");
        var kaynak = F(K(proje, "modules"), "x.js");
        var pf = K(c, "Program Files");
        var pfDosya = F(K(pf, "Uygulama"), "u.exe");
        var pd = K(c, "ProgramData");
        var intel = K(c, "Intel");
        var perf = F(K(c, "PerfLogs"), "p.log");
        var belgeIntel = K(K(K(K(c, "Users"), "ali"), "Belgeler"), "Intel");
        var belgeIntelDosya = F(belgeIntel, "not.txt");
        var ob = new Dictionary<int, bool>();
        r.Dogru(Siralayici.Sistem(sd, nmDosya, ob) && Siralayici.Sistem(sd, nm, ob) && !Siralayici.Sistem(sd, kaynak, ob) && !Siralayici.Sistem(sd, proje, ob),
            "sistem: node_modules'ün içi ve kendisi; yanındaki kaynak klasörü değil");
        r.Dogru(Siralayici.Sistem(sd, pfDosya, ob) && Siralayici.Sistem(sd, pf, ob) && Siralayici.Sistem(sd, pd, ob) && Siralayici.Sistem(sd, intel, ob) && Siralayici.Sistem(sd, perf, ob),
            "sistem: diskin kökündeki Program Files, ProgramData, Intel, PerfLogs (içleri ve kendileri)");
        r.Dogru(!Siralayici.Sistem(sd, belgeIntel, ob) && !Siralayici.Sistem(sd, belgeIntelDosya, ob), "sistem: kullanıcının Belgeler\\Intel klasörü ve içi sistem değil (yalnızca kökteki)");

        // Listenin başından seçme: zamanı olmayan dosya (zaman kuralı varken) atlanır; uzun listede iptal edilebilir.
        var zamansiz = F(proje, "zamansız.txt", 0);
        var zamanli = F(proje, "zamanlı.txt", Agac.T0);
        var ikisi = new[] { zamansiz, zamanli };
        r.Dogru(Siralayici.Ilkler(sd, ikisi, 10, true, zamanKurali: true, out _).SequenceEqual(new[] { zamanli }) &&
                Siralayici.Ilkler(sd, ikisi, 10, true, zamanKurali: false, out _).Length == 2, "listenin başı: zamanı olmayan dosya zaman kuralıyla atlanır, kuralsız kalır");
        var cok = new Dizin(1 << 14, 1 << 18);
        var ck = cok.Ekle(cok.Ekle(-1, "C:", true, 0, 0, 0x10), "Windows", true, 0, 0, 0x10);
        var liste = Enumerable.Range(0, 9000).Select(i => cok.Ekle(ck, "d" + i.ToString(CultureInfo.InvariantCulture), false, 1, 1, 0x20)).ToArray();
        using (var iptal = new CancellationTokenSource())
        {
            iptal.Cancel();
            var kesildi = false;
            try
            {
                Siralayici.Ilkler(cok, liste, 100, sistemDahil: false, zamanKurali: false, out _, iptal.Token);
            }
            catch (OperationCanceledException)
            {
                kesildi = true;
            }

            r.Dogru(kesildi, "listenin başı: binlerce sistem dosyası atlanırken iptal edilebiliyor");
        }

        // Gizli işareti değişince dizinin sürümü de değişir (pencere canlı yenilemeyi sürüme bakarak yapar).
        var surum = sd.Surum;
        sd.GizliGuncelle(kaynak, true);
        r.Dogru(sd.Surum != surum && Siralayici.Sistem(sd, kaynak, new Dictionary<int, bool>()), "gizli işareti: değişince dizinin sürümü değişiyor");

        // Yol satırı: sığmayan yol baştan kısalır (bulunulan klasörün adı görünür kalır). Ölçü burada karakter sayısı.
        double Olc(string s) => s.Length;
        const string Uzun = "C:\\Users\\relio\\Documents\\Proje\\Relios";
        r.Esit(Bicim.YolKisalt(Uzun, 100, Olc), Uzun, "yol kısaltma: sığan yol aynen");
        r.Esit(Bicim.YolKisalt(Uzun, Uzun.Length, Olc), Uzun, "yol kısaltma: tam sığan yol aynen");
        r.Esit(Bicim.YolKisalt(Uzun, 25, Olc), "…\\Documents\\Proje\\Relios", "yol kısaltma: baştan klasör klasör atılır, sığan en uzun kuyruk");
        r.Esit(Bicim.YolKisalt(Uzun, 20, Olc), "…\\Proje\\Relios", "yol kısaltma: daha dar");
        r.Esit(Bicim.YolKisalt(Uzun, 3, Olc), "…\\Relios", "yol kısaltma: hiçbiri sığmazsa yalnızca son klasör");
        r.Dogru(Bicim.YolKisalt("C:\\", 1, Olc) == "C:\\" && Bicim.YolKisalt("ad", 1, Olc) == "ad" && Bicim.YolKisalt("", 5, Olc) == "" && Bicim.YolKisalt(Uzun, 0, Olc) == Uzun,
            "yol kısaltma: disk kökü, bölüsüz ad, boş yol ve ölçülemeyen genişlik aynen");

        var klasor = Path.Combine(Path.GetTempPath(), "relios-ara-birim121-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(klasor);
        try
        {
            // Yarıda kalmış kayıtlardan artan geçici dosyalar silinir; kaydın kendisine ve öbür dosyalara dokunulmaz.
            var kayit = Path.Combine(klasor, "dizin.bin");
            // Yeni yazılmış geçici dosyaya da dokunulmaz (o an kapanan başka bir kopyanın, yerine koymak üzere olduğu kaydı olabilir).
            foreach (var ad in new[] { "dizin.bin", "dizin.bin.0123abcd.yeni", "dizin.bin.ffffffff.yeni", "dizin.bin.11112222.yeni", "dizin.bin.eski", "baska.yeni", "gunluk.txt" })
            {
                File.WriteAllText(Path.Combine(klasor, ad), "x");
            }

            File.SetLastWriteTimeUtc(Path.Combine(klasor, "dizin.bin.0123abcd.yeni"), DateTime.UtcNow.AddDays(-3));
            File.SetLastWriteTimeUtc(Path.Combine(klasor, "dizin.bin.ffffffff.yeni"), DateTime.UtcNow.AddMinutes(-5));
            File.SetLastWriteTimeUtc(Path.Combine(klasor, "baska.yeni"), DateTime.UtcNow.AddDays(-3));
            File.SetLastWriteTimeUtc(Path.Combine(klasor, "dizin.bin.eski"), DateTime.UtcNow.AddDays(-3));
            var silinen = Kayit.ArtiklariSil(kayit);
            r.Esit(silinen + ": " + string.Join("|", Directory.GetFiles(klasor).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal)),
                "2: baska.yeni|dizin.bin|dizin.bin.11112222.yeni|dizin.bin.eski|gunluk.txt",
                "kayıt: yarıda kalmış kayıtların eski geçici dosyaları silinir; yeni yazılmış olana ve öbür dosyalara dokunulmaz");
            r.Esit(Kayit.ArtiklariSil(Path.Combine(klasor, "olmayan klasör", "dizin.bin")), 0, "kayıt: klasör yoksa temizlik hata vermez");

            // Çok dosyalı kopya grubu (512'den çok dosya: parça 64 KB'tan küçük): karşılaştırma doğru, açılırken iptal edilebiliyor.
            var kopyalar = Path.Combine(klasor, "kopyalar");
            Directory.CreateDirectory(kopyalar);
            var veri = new byte[5000];
            new Random(3).NextBytes(veri);
            var yollar = new List<string>();
            for (var i = 0; i < 600; i++)
            {
                var yol = Path.Combine(kopyalar, i.ToString("000", CultureInfo.InvariantCulture) + ".bin");
                if (i == 417)
                {
                    veri[4999] ^= 1;
                }

                File.WriteAllBytes(yol, veri);
                if (i == 417)
                {
                    veri[4999] ^= 1;
                }

                yollar.Add(yol);
            }

            var sinif = Kopyalar.Karsilastir(yollar, null, yok);
            r.Dogru(sinif.Length == 600 && sinif.Count(x => x == sinif[0]) == 599 && sinif[417] != sinif[0] && sinif.All(x => x >= 0),
                "kopyalar: 600 dosyalık grupta karşılaştırma (599'u aynı, biri son baytında farklı)");
            r.Esit(Kopyalar.Yazi(sinif), "içerikleri farklı (aynı olanlar: 599 dosya).", "kopyalar: 600 dosyalık grubun yazısı");
            using var iptal2 = new CancellationTokenSource();
            iptal2.Cancel();
            var kesildi2 = false;
            try
            {
                Kopyalar.Karsilastir(yollar, null, iptal2.Token);
            }
            catch (OperationCanceledException)
            {
                kesildi2 = true;
            }

            r.Dogru(kesildi2, "kopyalar: dosyalar açılırken iptal edilebiliyor");
        }
        finally
        {
            try
            {
                Directory.Delete(klasor, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    /// <summary>
    /// Canlı güncelleme (Windows'un listesi yerine verilen listeyle): bir klasörün yerine aynı adla başka bir şey konması. (1) Klasör
    /// bağlantıya (junction) dönüşür: dizindeki öğe "bağlantı" olur, içi listelenmez (eskiden gerçek klasör sayılmaya devam ediyor, içi
    /// listelenince bağlantının gösterdiği yerin, başka bir diskin de, dosyaları dizine giriyordu). (2) Bağlantı gerçek klasöre dönüşür:
    /// içi taranır. (3) Klasörün adı değiştirilip yerine aynı adla yenisi konur (bildirim yalnızca üst klasör için gelir): eski içindekiler
    /// yeni klasörün altında kalmaz. (4) Sırada zaten olan klasör iki kez listelenmez.
    /// </summary>
    private static void YerineKonanKlasorDenetimi(Rapor r)
    {
        var onceki = Tarayici.ListeleYerine;
        var dunya = new Dictionary<string, Oge[]>(StringComparer.OrdinalIgnoreCase);
        var listelenen = new List<string>();
        Tarayici.ListeleYerine = (yol, hedef) =>
        {
            var k = yol.TrimEnd('\\');
            listelenen.Add(k);
            if (!dunya.TryGetValue(k, out var l))
            {
                return false;
            }

            hedef.AddRange(l);
            return true;
        };
        try
        {
            var liste = new List<Oge>();
            HashSet<string> Sira(params string[] y) => new(y, StringComparer.OrdinalIgnoreCase);
            bool Baglanti(Dizin d, string yol) => d.Bul(yol) is var i && i >= 0 && (d.Bayrak[i] & Dizin.BayrakBaglanti) != 0;

            // (1) Klasör → bağlantı. Sırada hem üst klasör hem klasörün kendisi var (içindekiler silinirken ikisi de bildirilir).
            var d1 = new Dizin(64, 4096);
            var c1 = d1.Ekle(-1, "C:", true, 0, 0, 0x10);
            var oyun = d1.Ekle(c1, "Oyun", true, 0, 5, 0x10);
            d1.Ekle(oyun, "eski.dat", false, 100, 1, 0x20);
            d1.Ekle(d1.Ekle(oyun, "alt", true, 0, 5, 0x10), "derin.dat", false, 50, 1, 0x20);
            dunya["C:"] = new[] { new Oge("Oyun", 0x410, 0, 9) };
            dunya["C:\\Oyun"] = new[] { new Oge("baska-disk.dat", 0x20, 999, 2) };
            var sira1 = Sira("C:\\", "C:\\Oyun");
            Merkez.KlasoruYenile(d1, "C:\\", liste, sira1);
            Merkez.KlasoruYenile(d1, "C:\\Oyun", liste, sira1);
            d1.ToplamlariHesapla();
            r.Dogru(Baglanti(d1, "C:\\Oyun") && d1.Bul("C:\\Oyun\\baska-disk.dat") < 0 && d1.Bul("C:\\Oyun\\eski.dat") < 0 && d1.Bul("C:\\Oyun\\alt\\derin.dat") < 0 &&
                    d1.Toplam[d1.Bul("C:\\Oyun")] == 0 && d1.Ara(new Sorgu(".dat"), CancellationToken.None).Length == 0,
                "canlı: bağlantıya dönüşen klasör bağlantı olarak işaretlendi, içi (gösterdiği yerin dosyaları) dizine girmedi, eski içindekiler çıktı");

            // (2) Bağlantı → gerçek klasör: içi taranır.
            dunya["C:"] = new[] { new Oge("Oyun", 0x10, 0, 11) };
            dunya["C:\\Oyun"] = new[] { new Oge("yeni.dat", 0x20, 7, 3) };
            Merkez.KlasoruYenile(d1, "C:\\", liste, Sira("C:\\"));
            r.Dogru(!Baglanti(d1, "C:\\Oyun") && d1.Bul("C:\\Oyun\\yeni.dat") >= 0, "canlı: gerçek klasöre dönüşen bağlantının içi tarandı");

            // (3) Adı değiştirilip yerine aynı adla yenisi konan klasör: yalnızca üst klasör sırada.
            var d3 = new Dizin(64, 4096);
            var p = d3.Ekle(d3.Ekle(-1, "C:", true, 0, 0, 0x10), "P", true, 0, 5, 0x10);
            var eskiA = d3.Ekle(p, "A", true, 0, 5, 0x10);
            d3.Ekle(d3.Ekle(eskiA, "cache", true, 0, 5, 0x10), "f1.bin", false, 3000, 1, 0x20);
            d3.Ekle(eskiA, "a.txt", false, 10, 1, 0x20);
            dunya.Clear();
            dunya["C:\\P"] = new[] { new Oge("A", 0x10, 0, 7), new Oge("B", 0x10, 0, 5) };
            dunya["C:\\P\\A"] = new[] { new Oge("cache", 0x10, 0, 8) };
            dunya["C:\\P\\A\\cache"] = Array.Empty<Oge>();
            dunya["C:\\P\\B"] = new[] { new Oge("cache", 0x10, 0, 5), new Oge("a.txt", 0x20, 10, 1) };
            dunya["C:\\P\\B\\cache"] = new[] { new Oge("f1.bin", 0x20, 3000, 1) };
            Merkez.KlasoruYenile(d3, "C:\\P", liste, Sira("C:\\P"));
            d3.ToplamlariHesapla();
            var f1 = d3.Ara(new Sorgu("f1.bin"), CancellationToken.None).Select(i => d3.Yol(i)).ToArray();
            r.Esit(string.Join("|", f1), "C:\\P\\B\\cache\\f1.bin", "canlı: adı değiştirilip yerine yenisi konan klasörde eski dosya yalnızca yeni adlı klasörde (iki yerde görünmüyor)");
            r.Dogru(d3.Bul("C:\\P\\A\\a.txt") < 0 && d3.Bul("C:\\P\\B\\a.txt") >= 0 && d3.Bul("C:\\P\\A\\cache") >= 0 && d3.Toplam[d3.Bul("C:\\P\\A")] == 0 &&
                    d3.Toplam[d3.Bul("C:\\P\\B")] == 3010,
                "canlı: yerine konan klasörün toplamı 0, eski içindekiler yeni adlı klasörde (3.010 bayt)");

            // (4) Değişen alt klasör sırada zaten varsa üst klasör yenilenirken ayrıca listelenmez (iki kez iş yapılmaz).
            dunya["C:\\P"] = new[] { new Oge("A", 0x10, 0, 20), new Oge("B", 0x10, 0, 5) };
            listelenen.Clear();
            var sira4 = Sira("C:\\P", "C:\\P\\A");
            Merkez.KlasoruYenile(d3, "C:\\P", liste, sira4);
            r.Esit(string.Join("|", listelenen), "C:\\P", "canlı: değişen alt klasör sıradaysa üst klasörle birlikte ikinci kez listelenmez");
            listelenen.Clear();
            Merkez.KlasoruYenile(d3, "C:\\P", liste, sira4);
            r.Esit(string.Join("|", listelenen), "C:\\P", "canlı: zamanı değişmeyen klasörün içine bakılmaz");
        }
        finally
        {
            Tarayici.ListeleYerine = onceki;
        }
    }

    /// <summary>
    /// Denetim taraması (elde tam bir dizin varken) beklenmedik bir hatayla yarıda kalırsa: eski dizin yerinde kalır, kayıt yarım dizinle
    /// ezilmez (eskiden yarım dizin yayımlanıyor, taranamayan kısımdaki dosyalar aramadan sessizce kayboluyordu). Sonraki tarama yine
    /// çalışır. Ayrıca: açılışta, yarıda kalmış kayıtların geçici dosyaları silinir. Linux deneme programı ve Windows'ta dizin denetimi çağırır.
    /// </summary>
    /// <summary>
    /// 1.2.2: yalnızca bulutta duran dosyalar (OneDrive'ın "çevrimiçi" dosyaları: diskte yer kaplamaz) ve "Klasör" + boyut seçeneği.
    /// </summary>
    private static void Duzeltmeler122(Rapor r)
    {
        var yok = CancellationToken.None;
        const uint Offline = 0x1000, Recall = 0x400000, RecallOpen = 0x40000;
        r.Dogru((Dizin.BayrakOzellikten(false, 0x20 | Offline) & Dizin.BayrakBulut) != 0 && (Dizin.BayrakOzellikten(false, Recall) & Dizin.BayrakBulut) != 0 &&
                (Dizin.BayrakOzellikten(false, RecallOpen) & Dizin.BayrakBulut) != 0 && (Dizin.BayrakOzellikten(false, 0x20) & Dizin.BayrakBulut) == 0 &&
                (Dizin.BayrakOzellikten(true, 0x10 | Recall) & Dizin.BayrakBulut) == 0,
            "bulut: çevrimdışı / istenince indirilen dosya işaretlenir; yerel dosya ve klasör işaretlenmez");

        var d = new Dizin(64, 4096);
        var c = d.Ekle(-1, "C:", true, 0, 0, 0x10);
        var od = d.Ekle(c, "OneDrive", true, 0, 5, 0x10);
        var bulut = d.Ekle(od, "film.mp4", false, 4_000_000_000, 1, 0x20 | Recall);
        var yerel = d.Ekle(od, "not.txt", false, 1_000, 1, 0x20);
        var buyukKl = d.Ekle(c, "Büyük kl", true, 0, 5, 0x10);
        var buyukDosya = d.Ekle(buyukKl, "veri.bin", false, 2_000_000, 1, 0x20);
        var kucukKl = d.Ekle(c, "Küçük kl", true, 0, 5, 0x10);
        d.Ekle(kucukKl, "k.bin", false, 10, 1, 0x20);
        d.ToplamlariHesapla();
        r.Dogru(d.Toplam[od] == 1_000 && d.Kapladigi(bulut) == 0 && d.Kapladigi(yerel) == 1_000 && d.Kapladigi(od) == 1_000 && d.Boyut[bulut] == 4_000_000_000,
            "bulut: klasör boyutu diskte kaplanan yer (bulut dosyası 0; kendi boyutu yine 4 GB) (" + d.Toplam[od].ToString(CultureInfo.InvariantCulture) + ")");
        r.Esit(Siralayici.Yer(d, new[] { bulut, yerel }), 1_000L, "bulut: seçilenlerin kapladığı yer bulut dosyasını saymıyor");
        var sira = Siralayici.Sirala(d, new[] { bulut, yerel }, Siralama.Boyut, azalan: true, yok, kaplanan: true);
        var siraBoyut = Siralayici.Sirala(d, new[] { bulut, yerel }, Siralama.Boyut, azalan: true, yok);
        r.Dogru(sira.SequenceEqual(new[] { yerel, bulut }) && siraBoyut.SequenceEqual(new[] { bulut, yerel }),
            "bulut: klasörün içinde kaplanan yere göre sıralanıyor; aramada dosyanın kendi boyutuna göre");

        // Kayıt: işaret korunuyor.
        var onceki = Kayit.SeriNo;
        var klasor = Path.Combine(Path.GetTempPath(), "relios-ara-birim122-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(klasor);
        try
        {
            Kayit.SeriNo = _ => 77;
            var yol = Path.Combine(klasor, "dizin.bin");
            Kayit.Kaydet(d, yol);
            var b = Kayit.Oku(yol);
            var bb = b?.Bul("C:\\OneDrive\\film.mp4") ?? -1;
            var bk = b?.Bul("C:\\OneDrive") ?? -1;
            r.Dogru(b is not null && bb >= 0 && (b.Bayrak[bb] & Dizin.BayrakBulut) != 0 && bk >= 0 && b.Toplam[bk] == 1_000,
                "bulut: işaret ve klasör boyutu kayıttan okunan dizinde de");
        }
        finally
        {
            Kayit.SeriNo = onceki;
            try
            {
                Directory.Delete(klasor, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        // Canlı: dosya indirilince (işaret kalkar) klasör boyutuna girer; yeri açılınca yeniden çıkar.
        var oncekiListe = Tarayici.ListeleYerine;
        var oz = 0x20u | Recall;
        Tarayici.ListeleYerine = (y, hedef) =>
        {
            if (!string.Equals(y.TrimEnd('\\'), "C:\\OneDrive", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            hedef.Add(new Oge("film.mp4", oz, 4_000_000_000, 1));
            hedef.Add(new Oge("not.txt", 0x20, 1_000, 1));
            return true;
        };
        try
        {
            oz = 0x20;
            var degisti = Merkez.KlasoruYenile(d, "C:\\OneDrive", new List<Oge>());
            d.ToplamlariGuncelle();
            var indi = degisti && (d.Bayrak[bulut] & Dizin.BayrakBulut) == 0 && d.Toplam[od] == 4_000_001_000;
            oz = 0x20 | Offline;
            degisti = Merkez.KlasoruYenile(d, "C:\\OneDrive", new List<Oge>());
            d.ToplamlariGuncelle();
            var cikti = degisti && (d.Bayrak[bulut] & Dizin.BayrakBulut) != 0 && d.Toplam[od] == 1_000;
            r.Dogru(indi && cikti, "bulut, canlı: indirilince klasör boyutuna giriyor, yeri açılınca çıkıyor (indi: " + (indi ? "evet" : "HAYIR") + ", çıktı: " + (cikti ? "evet" : "HAYIR") + ")");
        }
        finally
        {
            Tarayici.ListeleYerine = oncekiListe;
        }

        // "Klasör" + boyut: klasörler kapladıkları yere göre süzülür (eskiden boyut seçeneği bütün klasörleri dışarıda bırakıyordu).
        var q = new Sorgu("kl", Turler.Klasor) { EnAzBoyut = 1_000_000 };
        var bulunan = d.Ara(q, yok);
        r.Dogru(bulunan.Length == 1 && bulunan[0] == buyukKl, "seçenekler: \"Klasör\" + boyut büyük klasörü buluyor, küçüğü bulmuyor");
        q = new Sorgu("kl") { EnAzBoyut = 1_000_000 };
        r.Dogru(d.Ara(q, yok).Length == 0 && d.Ara(new Sorgu("veri") { EnAzBoyut = 1_000_000 }, yok).SequenceEqual(new[] { buyukDosya }),
            "seçenekler: tür seçilmeden boyut seçeneği yalnızca dosyalara uygulanıyor (eskisi gibi)");
    }

    /// <summary>
    /// 12 (1.2.2): elde tam dizin varken yapılan denetim taraması (açılışta, F5'te) sürerken kaydedilen dosya eldeki dizinde hemen bulunur
    /// (eskiden tarama bitene kadar bekletiliyordu); tarama bitince yeni dizinde de. Gerçek dosya sisteminde, yavaşlatılmış taramayla.
    /// </summary>
    internal static void DenetimSurerkenCanli(Rapor r, string? gecici = null)
    {
        var kok = Path.Combine(gecici ?? Path.GetTempPath(), "relios-ara-denetim-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        var aralik = Merkez.TaramaAraligi;
        Merkez? m = null;
        try
        {
            for (var i = 0; i < 60; i++)
            {
                Directory.CreateDirectory(Path.Combine(kok, "alt " + i.ToString(CultureInfo.InvariantCulture)));
            }

            File.WriteAllText(Path.Combine(kok, "radenetim eski.txt"), "e");
            int Say(Dizin d, string s) => d.Ara(new Sorgu(s), CancellationToken.None).Length;
            Merkez.TaramaAraligi = TimeSpan.FromHours(1);
            m = new Merkez(new[] { kok });
            _ = m.Baslat(kayittanYukle: false, kaydet: false);
            r.Dogru(Bekle(() => m.Hazir && !m.Taraniyor, 60000) && Say(m.Dizin, "radenetim") == 1, "denetim sürerken: ilk tarama tamam");
            // Canlı güncelleme Windows'un yollarıyla çalışır (Linux deneme programında yollar başka biçimde: orada yoklanıp atlanır).
            File.WriteAllText(Path.Combine(kok, "radenetim yoklama.txt"), "y");
            if (!Bekle(() => Say(m.Dizin, "radenetim") == 2, 5000))
            {
                r.Atlandi("denetim sürerken: bu ortamda canlı güncelleme çalışmıyor (taramasız değişiklik de dizine girmedi)");
                return;
            }

            File.Delete(Path.Combine(kok, "radenetim yoklama.txt"));
            r.Dogru(Bekle(() => Say(m.Dizin, "radenetim") == 1, 5000), "denetim sürerken: canlı güncelleme çalışıyor (yoklama dosyası girdi ve çıktı)");
            var eski = m.Dizin;
            Tarayici.KlasorBasina = () => Thread.Sleep(100);
            var gorev = m.TaraAsync();
            var basladi = Bekle(() => m.Taraniyor, 5000);
            File.WriteAllText(Path.Combine(kok, "radenetim yeni.txt"), "y");
            File.WriteAllText(Path.Combine(kok, "alt 3", "radenetim altta.txt"), "a");
            var hemen = Bekle(() => Say(eski, "radenetim") == 3, 4000);
            var surerken = m.Taraniyor && ReferenceEquals(m.Dizin, eski);
            r.Dogru(basladi && hemen && surerken, "denetim sürerken: kaydedilen dosyalar eldeki dizinde tarama bitmeden bulunuyor (" +
                                                  Say(eski, "radenetim").ToString(CultureInfo.InvariantCulture) + " dosya; tarama " + (surerken ? "sürüyordu" : "BİTMİŞTİ") + ")");
            gorev.Wait(120000);
            Tarayici.KlasorBasina = null;
            r.Dogru(!ReferenceEquals(m.Dizin, eski) && Bekle(() => Say(m.Dizin, "radenetim") == 3, 5000), "denetim sürerken: tarama bitince yeni dizinde de (" +
                                                                                                       Say(m.Dizin, "radenetim").ToString(CultureInfo.InvariantCulture) + " dosya)");
            File.Delete(Path.Combine(kok, "radenetim yeni.txt"));
            r.Dogru(Bekle(() => Say(m.Dizin, "radenetim") == 2, 5000), "denetim sonrası: silinen dosya dizinden çıkıyor (canlı güncelleme sürüyor)");
        }
        finally
        {
            Tarayici.KlasorBasina = null;
            Merkez.TaramaAraligi = aralik;
            m?.Dispose();
            try
            {
                Directory.Delete(kok, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    internal static void YarimTaramaHatasi(Rapor r, string? gecici = null)
    {
        var kok = Path.Combine(gecici ?? Path.GetTempPath(), "relios-ara-hata-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        var a = Path.Combine(kok, "a");
        var kayit = Path.Combine(kok, "kayit", "dizin.bin");
        var aralik = Merkez.TaramaAraligi;
        try
        {
            Directory.CreateDirectory(Path.Combine(a, "alt 1"));
            Directory.CreateDirectory(Path.Combine(a, "alt 2"));
            Directory.CreateDirectory(Path.GetDirectoryName(kayit)!);
            File.WriteAllText(Path.Combine(a, "rahata kök.txt"), "k");
            File.WriteAllText(Path.Combine(a, "alt 1", "rahata bir.txt"), "1");
            File.WriteAllText(Path.Combine(a, "alt 2", "rahata iki.txt"), "2");
            var artik = kayit + ".0a1b2c3d.yeni";
            File.WriteAllText(artik, "yarıda kalmış kayıt");
            File.SetLastWriteTimeUtc(artik, DateTime.UtcNow.AddHours(-1));
            int Say(Dizin d) => d.Ara(new Sorgu("rahata"), CancellationToken.None).Length;

            // İşaretlenen yeniden deneme bu denetim sürerken kendiliğinden başlamasın (yukarıdaki karşılaştırmalar yarışmasın).
            Merkez.TaramaAraligi = TimeSpan.FromHours(1);
            var m = new Merkez(new[] { a }) { KayitYolu = kayit };
            _ = m.Baslat(kayittanYukle: true, kaydet: true);
            r.Dogru(Bekle(() => m.Hazir && !m.Taraniyor && File.Exists(kayit), 60000) && Say(m.Dizin) == 3, "yarım tarama: ilk tarama tamam (3 dosya), kaydedildi");
            r.Dogru(!File.Exists(artik), "açılış: yarıda kalmış kaydın geçici dosyası silindi");
            var tam = m.Dizin;
            var bitenler = m.BitenTarama;

            // Denetim taraması ikinci klasörde beklenmedik bir hata veriyor.
            r.BeklenenHatalar.Add("deneme: tarama hatası");
            var sayac = 0;
            Tarayici.KlasorBasina = () =>
            {
                if (Interlocked.Increment(ref sayac) == 2)
                {
                    throw new InvalidOperationException("deneme: tarama hatası");
                }
            };
            m.TaraAsync().Wait(60000);
            Tarayici.KlasorBasina = null;
            r.Dogru(sayac >= 2 && ReferenceEquals(m.Dizin, tam) && Say(m.Dizin) == 3 && m.Hazir && !m.Taraniyor && m.BitenTarama == bitenler,
                "yarım tarama: denetim taraması hatayla yarıda kalınca eski (tam) dizin yerinde kaldı (" + Say(m.Dizin) + " dosya)");
            r.Dogru(Kayit.Oku(kayit, new[] { a }) is { } okunan && Say(okunan) == 3, "yarım tarama: kayıt yarım dizinle ezilmedi");
            // Yarıda kalan tarama bir kez yeniden denenmek üzere işaretlenir; art arda ikinci kez de yarıda kalırsa bir daha işaretlenmez
            // (sürekli yeniden tarama yapılmaz).
            var isaretli = m.GuncellemeBekliyor;
            sayac = 0;
            Tarayici.KlasorBasina = () =>
            {
                if (Interlocked.Increment(ref sayac) == 2)
                {
                    throw new InvalidOperationException("deneme: tarama hatası");
                }
            };
            m.TaraAsync().Wait(60000);
            Tarayici.KlasorBasina = null;
            r.Dogru(isaretli && !m.GuncellemeBekliyor && ReferenceEquals(m.Dizin, tam) && !m.Taraniyor,
                "yarım tarama: bir kez yeniden denenmek üzere işaretlendi; ikinci kez de yarıda kalınca yeniden işaretlenmedi (ilk: " +
                (isaretli ? "işaretli" : "İŞARETSİZ") + ", ikinci: " + (m.GuncellemeBekliyor ? "İŞARETLİ" : "işaretsiz") + ")");

            // Sonraki tarama her zamanki gibi biter (yeni dizin).
            File.WriteAllText(Path.Combine(a, "alt 2", "rahata üç.txt"), "3");
            m.TaraAsync().Wait(60000);
            r.Dogru(!ReferenceEquals(m.Dizin, tam) && Say(m.Dizin) == 4 && m.BitenTarama == bitenler + 1, "yarım tarama: sonraki tarama tamamlandı (4 dosya)");
            m.Dispose();
        }
        finally
        {
            Tarayici.KlasorBasina = null;
            Merkez.TaramaAraligi = aralik;
            try
            {
                Directory.Delete(kok, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    // ------------------------------------------------------------------ kayıt

    private static void KayitDenetimi(Rapor r)
    {
        var onceki = Kayit.SeriNo;
        var klasor = Path.Combine(Path.GetTempPath(), "relios-ara-birim-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(klasor);
        try
        {
            Kayit.SeriNo = _ => 77;
            var a = OrnekAgac();
            a.D.Sil(a.No["C:\\Users\\relio\\AppData"]);
            a.D.ToplamlariHesapla();
            var yol = Path.Combine(klasor, "dizin.bin");
            Kayit.Kaydet(a.D, yol);
            r.Dogru(File.Exists(yol) && new FileInfo(yol).Length > 100, "kayıt: yazıldı");
            r.Dogru(!Directory.GetFiles(klasor).Any(f => f.EndsWith(".yeni", StringComparison.Ordinal)), "kayıt: geçici dosya kalmadı");
            var b = Kayit.Oku(yol);
            r.Dogru(b is not null, "kayıt: okundu");
            if (b is null)
            {
                return;
            }

            string Ozet(Dizin d) => string.Join("\n", Enumerable.Range(0, d.Sayi).Where(i => !d.Silindi(i))
                .Select(i => d.Yol(i) + "|" + d.Boyut[i] + "|" + d.Zaman[i] + "|" + d.Bayrak[i] + "|" + d.Tur[i] + "|" + d.Toplam[i])
                .OrderBy(x => x, StringComparer.Ordinal));
            r.Esit(b.Sayi, 20, "kayıt: silinenler yazılmadı");
            r.Dogru(Ozet(a.D) == Ozet(b), "kayıt: okunan, yazılanla aynı (yol, boyut, zaman, bayrak, tür, toplam)");
            r.Esit(b.Ara(new Sorgu("kirp"), CancellationToken.None).Length, 2, "kayıt: okunan dizinde arama");
            r.Esit(b.Bul("C:\\Proje\\Relios\\Kırp.exe") >= 0, true, "kayıt: okunan dizinde bulma");
            r.Esit(b.Canli, 20, "kayıt: okunan dizinde toplamlar hesaplandı");

            // Kayıttan sonra yeni öğe eklenebilir (diziler büyür).
            for (var i = 0; i < 5000; i++)
            {
                b.Ekle(b.Bul("C:\\Proje"), "dosya" + i.ToString(CultureInfo.InvariantCulture) + ".txt", false, i, 0, 0);
            }

            r.Esit(b.Ara(new Sorgu("dosya4999"), CancellationToken.None).Length, 1, "kayıt: okunan dizine ekleme (büyüme)");

            // Disk değiştiyse (seri numarası farklı) o diskin öğeleri alınmaz.
            Kayit.SeriNo = _ => 78;
            var c = Kayit.Oku(yol);
            r.Esit(c?.Sayi, 0, "kayıt: disk değişmiş (seri numarası farklı) → öğeler alınmaz");
            Kayit.SeriNo = _ => 77;

            // Bozuk kayıtlar: sonu kesik, ortası bozuk, başka dosya, boş dosya.
            var bayt = File.ReadAllBytes(yol);
            var kesik = Path.Combine(klasor, "kesik.bin");
            File.WriteAllBytes(kesik, bayt.Take(bayt.Length / 2).ToArray());
            r.Dogru(Kayit.Oku(kesik) is null, "kayıt: sonu kesik → okunmaz (program çökmez)");
            var bozuk = Path.Combine(klasor, "bozuk.bin");
            var kopya = (byte[])bayt.Clone();
            for (var i = 40; i < kopya.Length - 40; i += 97)
            {
                kopya[i] ^= 0x5A;
            }

            File.WriteAllBytes(bozuk, kopya);
            r.Dogru(Kayit.Oku(bozuk) is null, "kayıt: ortası bozuk → okunmaz");
            var baska = Path.Combine(klasor, "baska.bin");
            File.WriteAllText(baska, "bu bir dizin kaydı değil");
            r.Dogru(Kayit.Oku(baska) is null, "kayıt: başka dosya → okunmaz");
            var bos = Path.Combine(klasor, "bos.bin");
            File.WriteAllBytes(bos, Array.Empty<byte>());
            r.Dogru(Kayit.Oku(bos) is null, "kayıt: boş dosya → okunmaz");
            r.Dogru(Kayit.Oku(Path.Combine(klasor, "yok.bin")) is null, "kayıt: olmayan dosya → okunmaz");

            // Üzerine yazma (var olan kayıt değişir).
            a.D.Ekle(a.No["C:\\Proje"], "son.txt", false, 1, 0, 0);
            Kayit.Kaydet(a.D, yol);
            r.Esit(Kayit.Oku(yol)?.Bul("C:\\Proje\\son.txt") >= 0, true, "kayıt: var olan kaydın üzerine yazıldı");

            // Yarım kalan ilk tarama (sürüm 2): taranmayı bekleyen klasörler yeni numaralarıyla gelir; silinmiş klasör beklenmez.
            var yarimYol = Path.Combine(klasor, "yarim.bin");
            Kayit.Kaydet(a.D, yarimYol, new[] { a.No["C:\\Proje"], a.No["C:\\Proje\\Relios"], a.No["C:\\Users\\relio\\AppData"] });
            var y = Kayit.Oku(yarimYol);
            var yb = y?.Bekleyen ?? Array.Empty<int>();
            r.Esit(string.Join("|", yb.Select(i => y!.Yol(i)).OrderBy(x => x, StringComparer.Ordinal)), "C:\\Proje|C:\\Proje\\Relios",
                "kayıt: yarım dizin, bekleyen klasörler (silinmiş olan atlandı)");
            r.Dogru(y is not null && y.Bul("C:\\Proje\\son.txt") >= 0, "kayıt: yarım dizinin öğeleri okundu");
            r.Dogru(Kayit.Oku(yol)?.Bekleyen is null, "kayıt: tamam dizinde bekleyen yok");
            var bosBekleyen = Path.Combine(klasor, "yarim0.bin");
            Kayit.Kaydet(a.D, bosBekleyen, Array.Empty<int>());
            r.Dogru(Kayit.Oku(bosBekleyen)?.Bekleyen is { Length: 0 }, "kayıt: bekleyeni kalmamış yarım dizin de yarım okunur");

            // Önceki sürümün (1) kaydı da okunur (kullanıcının kaydı yeni sürümde çöpe gitmesin).
            var s1 = Path.Combine(klasor, "s1.bin");
            Kayit.Kaydet(a.D, s1, null, 1);
            var e = Kayit.Oku(s1);
            r.Dogru(e is not null && e.Bekleyen is null && e.Bul("C:\\Proje\\son.txt") >= 0 && e.Canli == Kayit.Oku(yol)?.Canli, "kayıt: sürüm 1 okunur");

            // Kayıt yazılırken dizin kilitli kalmaz (yalnızca o anki hâli alınırken): eskiden sıkıştırma bitene kadar kilitliydi; canlı güncelleme
            // ve seçili öğeyi yeni dizinde arayan pencere (her tarama bitiminde) saniyelerce beklerdi. Kayıt sırasında değişen dizin tutarlı yazılır.
            var buyuk = new Dizin(1 << 20, 1 << 24);
            var bk = buyuk.Ekle(-1, "C:", true, 0, 0, 0x10);
            var degisecek = new List<int>();
            for (var k = 0; k < 600; k++)
            {
                var kl = buyuk.Ekle(bk, "klasör " + k.ToString(CultureInfo.InvariantCulture), true, 0, 0, 0x10);
                for (var j = 0; j < 1000; j++)
                {
                    var f = buyuk.Ekle(kl, "dosya numarası " + j.ToString(CultureInfo.InvariantCulture) + ".txt", false, j + 1, j + 1, 0x20);
                    if (j == 0)
                    {
                        degisecek.Add(f);
                    }
                }
            }

            var buyukYol = Path.Combine(klasor, "buyuk.bin");
            var kayitSaati = Stopwatch.StartNew();
            var kaydet = Task.Run(() => Kayit.Kaydet(buyuk, buyukYol));
            long enUzun = 0;
            var degisen = 0;
            while (!kaydet.IsCompleted)
            {
                var t0 = Stopwatch.GetTimestamp();
                buyuk.Guncelle(degisecek[degisen % degisecek.Count], 7, 7);
                enUzun = Math.Max(enUzun, Stopwatch.GetTimestamp() - t0);
                degisen++;
            }

            var kayitMs = kayitSaati.ElapsedMilliseconds;
            var enUzunMs = enUzun * 1000.0 / Stopwatch.Frequency;
            var buyukOkunan = Kayit.Oku(buyukYol);
            r.Dogru(buyukOkunan is not null && buyukOkunan.Sayi == kaydet.Result && kaydet.Result == 600_601,
                "kayıt: yazılırken dizin değişti, kayıt tutarlı (" + Bicim.Sayi(kaydet.Result) + " öğe, kayıt sırasında " + Bicim.Sayi(degisen) + " değişiklik)");
            r.Dogru(enUzunMs < Math.Max(50, kayitMs / 2.0),
                "kayıt: yazılırken dizin kilitli kalmadı (en uzun bekleme " + enUzunMs.ToString("0.0", CultureInfo.InvariantCulture) + " ms, kayıt " +
                kayitMs.ToString(CultureInfo.InvariantCulture) + " ms)");
        }
        finally
        {
            Kayit.SeriNo = onceki;
            try
            {
                Directory.Delete(klasor, true);
            }
            catch (IOException)
            {
            }
        }
    }

    // ------------------------------------------------------------------ biçim

    /// <summary>Sistem dosyası tanımı, tarih ve boyut süzgeci, kopya grupları ve içerik karşılaştırması.</summary>
    private static void SuzgecVeKopyaDenetimi(Rapor r)
    {
        // Sistem dosyası (aramada ayrılır): Windows, AppData, gizli dosya, noktalı klasör, gizli klasörün içi.
        var sd = new Dizin(64, 4096);
        var c = sd.Ekle(-1, "C:", true, 0, 0, 0x10);
        int K(int ust, string ad, uint oz = 0x10) => sd.Ekle(ust, ad, true, 0, 0, oz);
        int F(int ust, string ad, uint oz = 0x20) => sd.Ekle(ust, ad, false, 10, 1, oz);
        var notepad = F(K(c, "Windows"), "notepad.exe");
        var kullanici = K(K(c, "Users"), "ali");
        var appdata = F(K(K(kullanici, "AppData"), "Local"), "onbellek.db");
        var belgeler = K(kullanici, "Belgeler");
        var rapor = F(belgeler, "rapor.pdf");
        var ini = F(belgeler, "desktop.ini", 0x22);
        var git = F(K(belgeler, ".git"), "config");
        var gizliIci = F(K(kullanici, "Saklı", 0x12), "a.txt");
        var ob = new Dictionary<int, bool>();
        r.Dogru(Siralayici.Sistem(sd, notepad, ob) && Siralayici.Sistem(sd, appdata, ob) && Siralayici.Sistem(sd, ini, ob) && Siralayici.Sistem(sd, git, ob) &&
                Siralayici.Sistem(sd, gizliIci, ob), "sistem: Windows, AppData, gizli dosya, noktalı klasör, gizli klasörün içi");
        r.Dogru(!Siralayici.Sistem(sd, rapor, ob) && !Siralayici.Sistem(sd, belgeler, ob), "sistem: kullanıcının belgesi sistem dosyası değil");
        // Windows / program klasörleri yalnızca diskin kökünde sayılır: kullanıcının "Belgeler\Intel", "Yedek\Windows" klasörü sistem değil.
        var kokIntel = F(K(c, "Intel"), "kurulum.log");
        var dProgram = F(K(K(sd.Ekle(-1, "D:", true, 0, 0, 0x10), "Program Files"), "Uygulama"), "uygulama.exe");
        var belgeIntel = F(K(belgeler, "Intel"), "sürücü notu.txt");
        var yedekWindows = F(K(K(kullanici, "Yedek"), "WINDOWS"), "eski rapor.docx");
        var ob2 = new Dictionary<int, bool>();
        r.Dogru(Siralayici.Sistem(sd, kokIntel, ob2) && Siralayici.Sistem(sd, dProgram, ob2), "sistem: diskin kökündeki Intel, öbür diskteki Program Files");
        r.Dogru(!Siralayici.Sistem(sd, belgeIntel, ob2) && !Siralayici.Sistem(sd, yedekWindows, ob2), "sistem: kullanıcının Intel, Windows adlı klasörleri sistem değil");

        // Tarih ve boyut süzgeci.
        var bugun = DateTime.Today.ToFileTime();
        var fd = new Dizin(64, 4096);
        var f0 = fd.Ekle(-1, "C:", true, 0, 0, 0x10);
        fd.Ekle(f0, "eski.txt", false, 10, bugun - TimeSpan.FromDays(400).Ticks, 0x20);
        fd.Ekle(f0, "yeni.txt", false, 10, bugun + 1, 0x20);
        fd.Ekle(f0, "büyük.bin", false, 200L << 20, bugun - TimeSpan.FromDays(400).Ticks, 0x20);
        fd.Ekle(f0, "klasör", true, 0, bugun + 5, 0x10);
        string Bul(Sorgu q) => string.Join("|", fd.Ara(q, CancellationToken.None).Select(i => fd.Ad(i)).OrderBy(x => x, StringComparer.Ordinal));
        r.Esit(Bul(new Sorgu("") { EnEskiZaman = bugun }), "klasör|yeni.txt", "süzgeç: bugün değişenler (klasör de)");
        r.Esit(Bul(new Sorgu("") { EnAzBoyut = 100L << 20 }), "büyük.bin", "süzgeç: 100 MB'tan büyük (yalnızca dosya)");
        r.Esit(Bul(new Sorgu(".txt") { EnEskiZaman = bugun }), "yeni.txt", "süzgeç: uzantı ve tarih birlikte");
        r.Esit(Bul(new Sorgu(".txt")), "eski.txt|yeni.txt", "süzgeç: yokken hepsi");

        // Kopya grupları: aynı ad (harf farkı gözetilmez) ve aynı boyut; boş dosya, klasör ve farklı boyut sayılmaz.
        var kd = new Dizin(64, 4096);
        var kk = kd.Ekle(-1, "C:", true, 0, 0, 0x10);
        var ka = kd.Ekle(kk, "a", true, 0, 0, 0x10);
        var kb = kd.Ekle(kk, "b", true, 0, 0, 0x10);
        var foto1 = kd.Ekle(ka, "Fotoğraf.JPG", false, 500, 1, 0x20);
        var foto2 = kd.Ekle(kb, "fotograf.jpg", false, 500, 1, 0x20);
        kd.Ekle(kb, "fotograf2.jpg", false, 500, 1, 0x20);
        var film1 = kd.Ekle(ka, "film.mkv", false, 9000, 1, 0x20);
        var film2 = kd.Ekle(kb, "film.mkv", false, 9000, 1, 0x20);
        var film3 = kd.Ekle(kk, "film.mkv", false, 9000, 1, 0x20);
        kd.Ekle(ka, "bos.txt", false, 0, 1, 0x20);
        kd.Ekle(kb, "bos.txt", false, 0, 1, 0x20);
        kd.Ekle(ka, "x.txt", false, 5, 1, 0x20);
        kd.Ekle(kb, "x.txt", false, 6, 1, 0x20);
        kd.Ekle(ka, "film", true, 0, 1, 0x10);
        var gruplar = Kopyalar.Bul(kd, kd.Ara(new Sorgu(""), CancellationToken.None), CancellationToken.None)
            .Select(g => string.Join(",", g.OrderBy(x => x))).OrderBy(x => x, StringComparer.Ordinal).ToList();
        var beklenen = new[] { string.Join(",", new[] { foto1, foto2 }.OrderBy(x => x)), string.Join(",", new[] { film1, film2, film3 }.OrderBy(x => x)) }
            .OrderBy(x => x, StringComparer.Ordinal);
        r.Esit(string.Join(" / ", gruplar), string.Join(" / ", beklenen), "kopyalar: aynı ad ve boyuttakiler (harf farkı gözetilmez)");

        // İçerik karşılaştırması: aynı, sonda bir baytı farklı (birkaç parça sonra), olmayan dosya.
        var kl = Path.Combine(Path.GetTempPath(), "relios-ara-kopya-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(kl);
        try
        {
            var veri = new byte[3_000_000];
            new Random(5).NextBytes(veri);
            File.WriteAllBytes(Path.Combine(kl, "1"), veri);
            File.WriteAllBytes(Path.Combine(kl, "2"), veri);
            veri[2_900_000] ^= 1;
            File.WriteAllBytes(Path.Combine(kl, "3"), veri);
            File.WriteAllBytes(Path.Combine(kl, "4"), new byte[10]);
            var yuzdeler = new List<double>();
            var s = Kopyalar.Karsilastir(new[] { "1", "2", "3", "yok", "4" }.Select(a => Path.Combine(kl, a)).ToArray(), yuzdeler.Add, CancellationToken.None);
            r.Dogru(s[0] >= 0 && s[0] == s[1] && s[2] >= 0 && s[2] != s[0] && s[3] == Kopyalar.Okunamadi && s[4] >= 0 && s[4] != s[0] && s[4] != s[2],
                "kopyalar: içerik (aynı, sonda farklı, olmayan, boyutu farklı): " + string.Join(",", s));
            r.Dogru(yuzdeler.Count > 1 && yuzdeler.Last() == 1.0, "kopyalar: ilerleme bildiriliyor (" + yuzdeler.Count + " kez)");
            r.Esit(Kopyalar.Yazi(s), "içerikleri farklı (aynı olanlar: 2 dosya) · 1 dosya okunamadı.", "kopyalar: sonuç yazısı");
            r.Esit(Kopyalar.Yazi(new[] { 0, 0, 0 }), "içerikleri aynı.", "kopyalar: hepsi aynı");
            r.Esit(Kopyalar.Yazi(new[] { 0, 1, Kopyalar.Bulutta }), "içerikleri farklı (hiçbiri birbirinin aynı değil) · 1 dosya bulutta, indirilmesin diye karşılaştırılmadı.",
                "kopyalar: farklı ve bulutta");
            r.Esit(Kopyalar.Yazi(new[] { 0, Kopyalar.Okunamadi }), "karşılaştırılamadı (okunabilen dosya ikiden az) · 1 dosya okunamadı.", "kopyalar: okunamayan");
            using var iptal = new CancellationTokenSource();
            iptal.Cancel();
            var durdu = false;
            try
            {
                Kopyalar.Karsilastir(new[] { Path.Combine(kl, "1"), Path.Combine(kl, "2") }, null, iptal.Token);
            }
            catch (OperationCanceledException)
            {
                durdu = true;
            }

            r.Dogru(durdu, "kopyalar: iptal edilince durur");
        }
        finally
        {
            try
            {
                Directory.Delete(kl, true);
            }
            catch (IOException)
            {
            }
        }
    }

    private static void BicimDenetimi(Rapor r)
    {
        r.Esit(Bicim.Boyut(0), "0 B", "boyut: 0");
        r.Esit(Bicim.Boyut(999), "999 B", "boyut: bayt");
        r.Esit(Bicim.Boyut(1536), "2 KB", "boyut: KB");
        r.Esit(Bicim.Boyut(1048575), "1,0 MB", "boyut: 1.024 KB yazılmaz, 1,0 MB");
        r.Esit(Bicim.Boyut(5L * 1048576 + 300000), "5,3 MB", "boyut: MB ondalıklı");
        r.Esit(Bicim.Boyut(734L * 1048576), "734 MB", "boyut: MB");
        r.Esit(Bicim.Boyut(1536L * 1048576), "1,5 GB", "boyut: GB");
        r.Esit(Bicim.Boyut(1500L * 1073741824), "1,5 TB", "boyut: TB");
        r.Esit(Bicim.Boyut(-1), "", "boyut: bilinmiyor");
        r.Esit(Bicim.Sayi(1234567), "1.234.567", "sayı: binlik ayırıcı");
        r.Esit(Bicim.Tarih(0), "", "tarih: yok");
        r.Dogru(Bicim.Tarih(Agac.T0).Length == 16, "tarih: gg.aa.yyyy ss:dd");
    }

    // ------------------------------------------------------------------ eşzamanlı

    /// <summary>Bir iş parçacığı dizine sürekli eklerken (diziler büyürken) aramalar hatasız ve tutarlı sonuç vermeli.</summary>
    private static void EszamanliDenetim(Rapor r)
    {
        var d = new Dizin(16, 64);
        var kok = d.Ekle(-1, "C:", true, 0, 0, 0x10);
        var klasor = d.Ekle(kok, "klasör", true, 0, 0, 0x10);
        const int Adet = 300_000;
        var hata = (Exception?)null;
        var tutarsiz = 0;
        var aramalar = 0;
        var yazici = Task.Run(() =>
        {
            for (var i = 0; i < Adet; i++)
            {
                d.Ekle(klasor, (i % 7 == 0 ? "aranan-" : "dosya-") + i.ToString(CultureInfo.InvariantCulture) + ".dat", false, i, 0, 0);
                if (i % 50_000 == 0)
                {
                    d.Sil(d.Ekle(klasor, "silinecek-aranan", true, 0, 0, 0x10));
                }
            }
        });
        var okuyucular = Enumerable.Range(0, 3).Select(_ => Task.Run(() =>
        {
            try
            {
                while (!yazici.IsCompleted)
                {
                    var s = d.Ara(new Sorgu("aranan"), CancellationToken.None);
                    Interlocked.Increment(ref aramalar);
                    foreach (var i in s)
                    {
                        var ad = d.Ad(i);
                        if (i >= d.Sayi || ad.IndexOf("aranan", StringComparison.Ordinal) < 0)
                        {
                            Interlocked.Increment(ref tutarsiz);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                hata = ex;
            }
        })).ToArray();
        Task.WaitAll(okuyucular.Concat(new[] { yazici }).ToArray());
        r.Dogru(hata is null, "eşzamanlı: arama sırasında ekleme hata vermedi" + (hata is null ? "" : " (" + hata.GetType().Name + ": " + hata.Message + ")"));
        r.Dogru(tutarsiz == 0, "eşzamanlı: sonuçlar tutarlı (" + aramalar.ToString(CultureInfo.InvariantCulture) + " arama)");
        r.Esit(d.Ara(new Sorgu("aranan"), CancellationToken.None).Length, (Adet + 6) / 7, "eşzamanlı: sonunda bütün eklenenler bulunuyor");
    }
}
