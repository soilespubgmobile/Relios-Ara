using System.Windows.Input;
using ReliosAra.Arayuz;
using ReliosAra.Cekirdek;

namespace ReliosAra.Kontrol;

/// <summary>
/// 1.2.2'nin pencere denetimleri: kullanıcı gözüyle yapılan incelemede bulunan ve kullanıcının düzeltilmesini istediği maddeler (numaralar
/// kullanıcıya verilen listedeki gibi): 4 sistem dosyaları seçimi görünüm başına, 12 denetim taraması sürerken değişiklikler, 13 kopyalarda
/// hangi dosyaların aynı olduğu, 15 "Klasör" + boyut seçeneği ve açık seçeneklerin "Sonuç yok" yazısında, 16 kopyalarda boyut sırası,
/// 17 boş arama kutusunda Backspace, 18 ilk taramada eksik listenin yazısı, 19 yalnızca bulutta duran dosyalar.
/// </summary>
internal static partial class Denetimler
{
    /// <summary>1.2.2 denemelerinin klasörü (Belgeler altında; öbür deneme klasörlerinin toplamları değişmesin diye ayrı).</summary>
    private sealed class DortDeneme
    {
        public const long YerelBoyut = 1_000;
        public const long BulutBoyut = 300_000;

        private DortDeneme(string kok)
        {
            Kok = kok;
            Sira = Path.Combine(kok, "sıra");
            Bulut = Path.Combine(kok, "bulut");
            BulutDosya = Path.Combine(Bulut, "rabulut çevrimiçi.bin");
            YerelDosya = Path.Combine(Bulut, "rabulut yerel.bin");
        }

        public string Kok { get; }

        public string Sira { get; }

        public string Bulut { get; }

        public string BulutDosya { get; }

        public string YerelDosya { get; }

        /// <summary>Dosyaya Windows'un "çevrimdışı" (yalnızca bulutta) özniteliği konabildi mi.</summary>
        public bool BulutKondu { get; private set; }

        /// <summary>
        /// Kopyalar: "rasira küçük.bin" üç klasörde (3.000 bayt: fazladan 6.000), "rasira büyük.bin" iki klasörde (5.000 bayt: fazladan
        /// 5.000). Boyuta göre büyükten sıralanınca büyük önce gelmeli (eskiden fazladan kaplanan yere göre küçük önce geliyordu).
        /// Bulut: yalnızca bulutta duran dosya (öznitelik FILE_ATTRIBUTE_OFFLINE; OneDrive'ın "çevrimiçi" dosyaları da diskte yer
        /// kaplamaz) ve yerel dosya.
        /// </summary>
        public static DortDeneme Kur(string kok)
        {
            var u = new DortDeneme(kok);
            var kucuk = new byte[3_000];
            var buyuk = new byte[5_000];
            new Random(122).NextBytes(kucuk);
            new Random(221).NextBytes(buyuk);
            foreach (var alt in new[] { "x", "y", "z" })
            {
                Directory.CreateDirectory(Path.Combine(u.Sira, alt));
                File.WriteAllBytes(Path.Combine(u.Sira, alt, "rasira küçük.bin"), kucuk);
                if (alt != "z")
                {
                    File.WriteAllBytes(Path.Combine(u.Sira, alt, "rasira büyük.bin"), buyuk);
                }
            }

            Directory.CreateDirectory(u.Bulut);
            File.WriteAllBytes(u.YerelDosya, new byte[YerelBoyut]);
            File.WriteAllBytes(u.BulutDosya, new byte[BulutBoyut]);
            try
            {
                File.SetAttributes(u.BulutDosya, FileAttributes.Offline);
                u.BulutKondu = (File.GetAttributes(u.BulutDosya) & FileAttributes.Offline) != 0;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                u.BulutKondu = false;
            }

            return u;
        }

        public void Sil()
        {
            try
            {
                if (File.Exists(BulutDosya))
                {
                    File.SetAttributes(BulutDosya, FileAttributes.Normal);
                }

                Directory.Delete(Kok, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    /// <summary>Kopya notunun metni (bilinen karşılaştırma sonuçlarından; pencereden bağımsız).</summary>
    private static void KopyaNotuDenetimi(Rapor r)
    {
        string Notlar(params int[] sinif) => string.Join("|", Enumerable.Range(0, sinif.Length).Select(i => AnaPencere.KopyaNotu(sinif, i)));
        r.Esit(Notlar(0, 0, 1), "aynı içerik|aynı içerik|farklı içerik", "kopya notu: tek aynı takım, bir farklı dosya");
        r.Esit(Notlar(0, 1, 0, 1), "aynı içerik A|aynı içerik B|aynı içerik A|aynı içerik B", "kopya notu: iki aynı takım A ve B diye ayrılıyor");
        r.Esit(Notlar(3, 3, 3), "aynı içerik|aynı içerik|aynı içerik", "kopya notu: hepsi aynı");
        r.Esit(Notlar(0, 1, 2), "farklı içerik|farklı içerik|farklı içerik", "kopya notu: hiçbiri aynı değil");
        r.Esit(Notlar(Kopyalar.Bulutta, 0, 0, Kopyalar.Okunamadi), "bulutta, karşılaştırılmadı|aynı içerik|aynı içerik|okunamadı",
            "kopya notu: bulutta duran ve okunamayan dosya");
    }

    /// <summary>
    /// 13, 15, 16, 17, 19: ana pencerede (dizin tam). Girişte ve çıkışta: arama görünümü, kutu boş, seçenekler kapalı, yer kaplayanlar
    /// "Dosyalar"da.
    /// </summary>
    private static async Task Duzeltmeler122(Rapor r, AnaPencere w, Merkez m, string klasor, UcDeneme u, DortDeneme dort)
    {
        KopyaNotuDenetimi(r);
        var acilan = new List<string>();
        var oncekiAcici = w.Acici;
        w.Acici = yol =>
        {
            acilan.Add(Path.GetFileName(yol));
            return null;
        };
        try
        {
            // ---- 15: "Klasör" + boyut: klasörler kapladıkları yere göre süzülür (eskiden hiçbir zaman sonuç yoktu); açık seçenekler
            // "Sonuç yok" yazısında.
            var dizindeVar = await Bekle(() => m.Dizin.Bul(dort.YerelDosya) >= 0 && m.Dizin.Bul(Path.Combine(dort.Sira, "z", "rasira küçük.bin")) >= 0, 30000);
            w.GorunumDugmesi(Gorunum.Ara);
            await Bitsin(w);
            var klasorAdi = Path.GetFileName(klasor);
            await YazAsync(w, "\"" + klasorAdi + "\"");
            w.TurSec(Turler.Klasor);
            w.BoyutSiniriSec(1);
            await Bitsin(w);
            var yuzMb = string.Join("|", Adlar(w));
            w.BoyutSiniriSec(2);
            await Bitsin(w);
            var birGb = string.Join("|", Adlar(w));
            r.Dogru(yuzMb == klasorAdi && birGb == klasorAdi,
                "seçenekler: \"Klasör\" + 100 MB+ / 1 GB+ büyük klasörü buluyor (deneme klasörü 1,6 GB: " + yuzMb + " / " + birGb + ")");
            await YazAsync(w, "radeneme");
            r.Dogru(w.Sonuclar.Count == 0 && w.BosMetni.Contains("\nAçık seçenekler: Klasör · 1 GB+."),
                "seçenekler: küçük klasör çıkmıyor, \"Sonuç yok\" yazısı açık seçenekleri söylüyor (" + w.BosMetni.Replace("\n", " ") + ")");
            w.TurSec(255);
            w.BoyutSiniriSec(1);
            w.TarihSec(2);
            await YazAsync(w, "\"" + klasorAdi + "\"");
            r.Dogru(w.Sonuclar.Count == 0 && w.BosMetni.Contains("\nAçık seçenekler: Bu hafta · 100 MB+."),
                "seçenekler: tür seçilmeden boyut seçeneği yalnızca dosyalara uygulanıyor; yazı tarih ve boyutu söylüyor (" + w.BosMetni.Replace("\n", " ") + ")");
            w.TarihSec(0);
            w.BoyutSiniriSec(0);
            await YazAsync(w, "");

            // ---- 16 ve 13: kopyalar dosya boyutuna göre (eskiden fazladan kaplanan yere göre: küçük dosyanın üç kopyası, büyük dosyanın iki
            // kopyasının önüne geçiyordu); karşılaştırma sonucu satırlarda.
            w.GorunumDugmesi(Gorunum.Kopyalar);
            await Bitsin(w);
            await YazAsync(w, "rasira");
            var buyukOnce = string.Join("|", Adlar(w));
            r.Dogru(dizindeVar && buyukOnce == "rasira büyük.bin|rasira büyük.bin|rasira küçük.bin|rasira küçük.bin|rasira küçük.bin" &&
                    BaslikYazisi(w, Siralama.Boyut) == "Boyut  ↓" && w.SonucMetni.StartsWith("2 kopya grubu", StringComparison.Ordinal),
                "kopyalar: \"Boyut ↓\" dosya boyutuna göre (5.000 baytlık 2 kopya, 3.000 baytlık 3 kopyanın önünde: " + buyukOnce + "; " + w.SonucMetni + ")");
            var tik = Tikla(w.SiralamaDugmesi(Siralama.Boyut));
            await Bitsin(w);
            var kucukOnce = string.Join("|", Adlar(w));
            Tikla(w.SiralamaDugmesi(Siralama.Boyut));
            await Bitsin(w);
            r.Dogru(tik && kucukOnce == "rasira küçük.bin|rasira küçük.bin|rasira küçük.bin|rasira büyük.bin|rasira büyük.bin" && BaslikYazisi(w, Siralama.Boyut) == "Boyut  ↓",
                "kopyalar: \"Boyut ↑\" küçükten (" + kucukOnce + ")");
            w.Liste.SelectedIndex = 2;
            await Task.Delay(100);
            await w.KopyaKarsilastirma;
            var karsilasti = await Bekle(() => w.KopyaMetni.EndsWith("içerikleri aynı.", StringComparison.Ordinal), 30000);
            string Notlar() => string.Join("|", Enumerable.Range(0, w.Sonuclar.Count).Select(i => w.Sonuclar.Satir(i).NotMetni));
            await Bekle(() => Notlar() == "||aynı içerik|aynı içerik|aynı içerik", 5000);
            var notlar = Notlar();
            r.Dogru(karsilasti && notlar == "||aynı içerik|aynı içerik|aynı içerik",
                "kopyalar: karşılaştırılan grubun satırlarında sonuç, karşılaştırılmayanlarda not yok (" + notlar + "; " + w.KopyaMetni + ")");
            await YazAsync(w, "");

            // ---- 17: arama kutusundan Enter ile klasöre girilince odak kutuda kalır; boş kutuda Backspace de üst klasöre çıkar (eskiden yalnızca
            // liste odaktayken). Kutuya yazılıp silindiyse çıkmaz.
            w.GorunumDugmesi(Gorunum.YerKaplayanlar);
            await Bitsin(w);
            w.BoyutTuruSec(true);
            await Bitsin(w);
            w.IcineGir(u.Zincir);
            await Bitsin(w);
            await Task.Delay(120);
            w.Activate();
            w.AramaKutusu.Focus();
            await Task.Delay(100);
            if (!w.AramaKutusu.IsKeyboardFocused)
            {
                r.Atlandi("boş arama kutusunda Backspace: arama kutusu klavye odağını alamadı");
            }
            else
            {
                Tus(w, Key.Enter);
                await Bitsin(w);
                await Task.Delay(120);
                var girildi = AyniYol(w.IcKlasor, u.Z1) && w.AramaKutusu.IsKeyboardFocused;
                Tus(w, Key.Back);
                await Bitsin(w);
                await Task.Delay(120);
                var cikildi = AyniYol(w.IcKlasor, u.Zincir);
                r.Dogru(girildi && cikildi && acilan.Count == 0,
                    "klavye: arama kutusundan Enter ile klasöre girilince boş kutuda Backspace üst klasöre çıkıyor (" + w.YolMetni + ")");
                w.AramaKutusu.Focus();
                w.AramaKutusu.Text = "Z";
                w.AramaKutusu.Text = "";
                await Bitsin(w);
                Tus(w, Key.Back);
                await Bitsin(w);
                await Task.Delay(120);
                r.Dogru(AyniYol(w.IcKlasor, u.Zincir), "klavye: süzgeç yazılıp silindiyse boş kutuda Backspace klasörü değiştirmiyor (" + w.YolMetni + ")");
            }

            // ---- 19: yalnızca bulutta duran dosya: klasör boyutuna katılmaz, "en büyük dosyalar"da yok, klasörde en sonda ve "bulutta" notlu;
            // indirilince (öznitelik kalkınca) boyutu klasöre girer.
            if (!dort.BulutKondu)
            {
                r.Atlandi("bulut dosyası denetimi: dosyaya çevrimdışı özniteliği konamadı");
                return;
            }

            var d = m.Dizin;
            var bNo = d.Bul(dort.BulutDosya);
            var kNo = d.Bul(dort.Bulut);
            r.Dogru(bNo >= 0 && (d.Bayrak[bNo] & Dizin.BayrakBulut) != 0 && kNo >= 0 && d.Toplam[kNo] == DortDeneme.YerelBoyut,
                "bulut: taramada işaretlendi, klasör boyutu yalnızca yerel dosya (" + (kNo >= 0 ? d.Toplam[kNo].ToString(CultureInfo.InvariantCulture) : "klasör yok") + " bayt)");
            w.IcineGir(dort.Bulut);
            await Bitsin(w);
            var klasorde = string.Join("|", Enumerable.Range(0, w.Sonuclar.Count).Select(i => w.Sonuclar.Satir(i)).Select(s => s.Ad + ":" + s.NotMetni));
            r.Dogru(klasorde == "rabulut yerel.bin:|rabulut çevrimiçi.bin:bulutta" && w.SonucMetni == GezginSonucu(2, DortDeneme.YerelBoyut),
                "bulut: klasörün içinde diskte kapladığı yere göre sıralı, \"bulutta\" notlu, toplama katılmıyor (" + klasorde + "; " + w.SonucMetni + ")");
            w.BoyutTuruSec(false);
            await Bitsin(w);
            await YazAsync(w, "rabulut");
            r.Esit(string.Join("|", Adlar(w)), "rabulut yerel.bin", "bulut: en büyük dosyalarda yalnızca bulutta duran dosya yok");
            w.GorunumDugmesi(Gorunum.Ara);
            await Bitsin(w);
            await YazAsync(w, "rabulut");
            r.Dogru(w.Sonuclar.Count == 2 && Enumerable.Range(0, 2).Select(i => w.Sonuclar.Satir(i)).Any(s => s.Ad == "rabulut çevrimiçi.bin" && s.NotMetni == "bulutta"),
                "bulut: aramada bulunuyor, \"bulutta\" notlu");

            // Canlı: öznitelik kalkınca (dosya indirildi) ve yeniden konunca (yeri açıldı).
            File.SetAttributes(dort.BulutDosya, FileAttributes.Normal);
            var indi = await Bekle(() => m.Dizin.Bul(dort.Bulut) is var k && k >= 0 && m.Dizin.Toplam[k] == DortDeneme.YerelBoyut + DortDeneme.BulutBoyut &&
                                         w.Sonuclar.Count == 2 && Enumerable.Range(0, 2).All(i => w.Sonuclar.Satir(i).NotMetni.Length == 0), 30000);
            File.SetAttributes(dort.BulutDosya, FileAttributes.Offline);
            var cikti = await Bekle(() => m.Dizin.Bul(dort.Bulut) is var k && k >= 0 && m.Dizin.Toplam[k] == DortDeneme.YerelBoyut &&
                                          Enumerable.Range(0, w.Sonuclar.Count).Any(i => w.Sonuclar.Satir(i).NotMetni == "bulutta"), 30000);
            r.Dogru(indi && cikti, "bulut, canlı: indirilince klasör boyutuna giriyor, notu kalkıyor; yeri açılınca yeniden çıkıyor (indirildi: " +
                                   (indi ? "evet" : "HAYIR") + ", yeri açıldı: " + (cikti ? "evet" : "HAYIR") + ")");
        }
        finally
        {
            w.Acici = oncekiAcici;
            w.TurSec(255);
            w.TarihSec(0);
            w.BoyutSiniriSec(0);
            w.GorunumDugmesi(Gorunum.YerKaplayanlar);
            await Bitsin(w);
            w.BoyutTuruSec(false);
            await Bitsin(w);
            w.GorunumDugmesi(Gorunum.Ara);
            await Bitsin(w);
            await YazAsync(w, "");
        }
    }

    /// <summary>19: bulut işareti kayıtta da korunur (gerçek dizin kaydedilip okunur).</summary>
    private static Task BulutKayittan(Rapor r, Merkez m, DortDeneme dort)
    {
        if (!dort.BulutKondu)
        {
            r.Atlandi("bulut işaretinin kaydı: dosyaya çevrimdışı özniteliği konamadı");
            return Task.CompletedTask;
        }

        var gecici = Path.Combine(Path.GetTempPath(), "relios-ara-bulut-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".bin");
        try
        {
            var d = m.Dizin;
            var once = d.Bul(dort.BulutDosya) is var b && b >= 0 && (d.Bayrak[b] & Dizin.BayrakBulut) != 0;
            Kayit.Kaydet(d, gecici);
            var okunan = Kayit.Oku(gecici, m.Diskler);
            var sonra = okunan is not null && okunan.Bul(dort.BulutDosya) is var b2 && b2 >= 0 && (okunan.Bayrak[b2] & Dizin.BayrakBulut) != 0 &&
                        okunan.Bul(dort.Bulut) is var k && k >= 0 && okunan.Toplam[k] == DortDeneme.YerelBoyut;
            r.Dogru(once && sonra, "bulut: işaret ve klasör boyutu kayıttan okunan dizinde de (taramada: " + (once ? "işaretli" : "İŞARETSİZ") + ", kayıttan: " +
                                   (sonra ? "işaretli" : "İŞARETSİZ") + ")");
        }
        finally
        {
            try
            {
                File.Delete(gecici);
            }
            catch (IOException)
            {
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// 12: elde tam dizin varken yapılan denetim taraması (açılışta, F5'te) sürerken kaydedilen dosya hemen bulunur (eskiden tarama bitene
    /// kadar bulunmuyordu); "Sonuç yok" yazısı denetimin sürdüğünü söyler.
    /// </summary>
    private static async Task DenetimSirasinda(Rapor r, AnaPencere w, Merkez m, DortDeneme dort)
    {
        w.GorunumDugmesi(Gorunum.Ara);
        await Bitsin(w);
        await YazAsync(w, "");
        await Bekle(() => !m.Taraniyor, 15 * 60000);
        var eski = m.Dizin;
        var gorev = m.TaraAsync();
        var basladi = await Bekle(() => m.Taraniyor && m.Hazir, 5000);
        var yeni = Path.Combine(dort.Kok, "radenetim sırasında.txt");
        try
        {
            await YazAsync(w, "radenetimde olmayan " + Guid.NewGuid().ToString("N").Substring(0, 6));
            var yaziSurerken = m.Taraniyor && ReferenceEquals(m.Dizin, eski);
            var yazi = w.BosMetni;
            File.WriteAllText(yeni, "d");
            await YazAsync(w, "radenetim sırasında");
            var bulundu = await Bekle(() => w.Sonuclar.Count == 1, 10000);
            var bulunurkenSurdu = bulundu && m.Taraniyor && ReferenceEquals(m.Dizin, eski);
            if (!basladi || !yaziSurerken || !bulunurkenSurdu)
            {
                // Denetim bu makinede çok çabuk bittiyse pencerede görülemez (çekirdekteki birim denetimi yavaşlatılmış taramayla sınar).
                r.Yaz("Bilgi: denetim taraması pencere denetimi bitmeden sona erdi (başladı: " + (basladi ? "evet" : "hayır") + ", yazı sırasında sürüyordu: " +
                      (yaziSurerken ? "evet" : "hayır") + ", dosya bulunurken sürüyordu: " + (bulunurkenSurdu ? "evet" : "hayır") + "; dosya bulundu: " + (bulundu ? "evet" : "HAYIR") + ")");
                r.Dogru(bulundu, "denetim sürerken: kaydedilen dosya aramada bulunuyor");
            }
            else
            {
                r.Dogru(yazi.Contains("\nDisk şu an denetleniyor: program kapalıyken eklenen dosyalar denetim bitince kendiliğinden çıkar."),
                    "denetim sürerken: \"Sonuç yok\" yazısı denetimin sürdüğünü söylüyor (" + yazi.Replace("\n", " ") + ")");
                r.Dogru(true, "denetim sürerken: kaydedilen dosya tarama bitmeden aramada bulunuyor (eldeki dizine hemen uygulandı)");
            }

            await gorev;
            var sonra = await Bekle(() => !ReferenceEquals(m.Dizin, eski) && ReferenceEquals(w.Sonuclar.Dizin, m.Dizin) && w.Sonuclar.Count == 1, 30000);
            r.Dogru(sonra, "denetim sürerken: kaydedilen dosya denetim bitince yeni dizinde de (" + Bicim.Sayi(w.Sonuclar.Count) + " sonuç)");
        }
        finally
        {
            try
            {
                File.Delete(yeni);
            }
            catch (IOException)
            {
            }

            await YazAsync(w, "");
        }
    }
}
