using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ReliosAra.Arayuz;
using ReliosAra.Cekirdek;

namespace ReliosAra.Kontrol;

/// <summary>
/// Gerçek pencereyle uçtan uca denetim (Windows'un kurulu olduğu diskle): arama, tür, sıralama, görünümler, canlı güncelleme, Enter ve
/// klavye odağı; ekran görüntüleri.
/// </summary>
internal static partial class Denetimler
{
    private static void PencereDenetimi(Rapor r, string ekran)
    {
        Directory.CreateDirectory(ekran);
        var app = Program.Uygulama();
        app.Startup += async (_, _) =>
        {
            try
            {
                await PencereAsync(r, ekran);
            }
            catch (Exception ex)
            {
                r.Hata("Pencere denetimi: " + ex);
            }
            finally
            {
                foreach (Window w in app.Windows)
                {
                    w.Close();
                }

                app.Shutdown();
            }
        };
        app.Run();
    }

    private static async Task<bool> Bekle(Func<bool> kosul, int ms)
    {
        var saat = Stopwatch.StartNew();
        while (!kosul())
        {
            if (saat.ElapsedMilliseconds > ms)
            {
                return false;
            }

            await Task.Delay(50);
        }

        return true;
    }

    private static void Resim(Rapor r, Window w, string klasor, string ad)
    {
        try
        {
            w.UpdateLayout();
            Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
            var kok = (FrameworkElement)w.Content;
            var en = kok.ActualWidth;
            var boy = kok.ActualHeight;
            var rtb = new RenderTargetBitmap((int)Math.Ceiling(en), (int)Math.Ceiling(boy), 96, 96, PixelFormats.Pbgra32);
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(new VisualBrush(kok), null, new Rect(0, 0, en, boy));
            }

            rtb.Render(dv);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(rtb));
            using (var fs = File.Create(Path.Combine(klasor, ad + ".png")))
            {
                png.Save(fs);
            }

            r.Dogru(en > 800 && boy > 500, "ekran görüntüsü " + ad + " " + ((int)en).ToString(CultureInfo.InvariantCulture) + "×" + ((int)boy).ToString(CultureInfo.InvariantCulture));
        }
        catch (Exception ex)
        {
            r.Hata("ekran görüntüsü " + ad + ": " + ex.Message);
        }
    }

    /// <summary>Arama kutusuna yazar ve sonuçları bekler.</summary>
    private static async Task YazAsync(AnaPencere w, string metin)
    {
        w.AramaKutusu.Text = metin;
        w.Ara();
        await w.SonArama;
        await Task.Delay(120);
    }

    private static string[] Adlar(AnaPencere w) => Enumerable.Range(0, w.Sonuclar.Count).Select(i => w.Sonuclar.Satir(i).Ad).ToArray();

    /// <summary>Klavyeden basılmış gibi tuş olayı: klavye odağındaki öğeye (yoksa pencereye); önce önizleme, işlenmediyse asıl olay.</summary>
    private static void Tus(Window w, Key tus)
    {
        var hedef = Keyboard.FocusedElement as UIElement ?? w;
        var kaynak = PresentationSource.FromVisual(w);
        if (kaynak is null)
        {
            return;
        }

        var on = new KeyEventArgs(Keyboard.PrimaryDevice, kaynak, Environment.TickCount, tus) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        hedef.RaiseEvent(on);
        if (!on.Handled)
        {
            hedef.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, kaynak, Environment.TickCount, tus) { RoutedEvent = Keyboard.KeyDownEvent });
        }
    }

    /// <summary>Fareyle basılmış gibi (düğme basılınca klavye odağını almaya çalışır; tıklama olayı oluşmaz).</summary>
    private static void FareBas(UIElement u) =>
        u.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = Mouse.MouseDownEvent });

    /// <summary>Klavye odağı listenin kaçıncı satırında (satırda değilse -1).</summary>
    private static int OdakliSatir(AnaPencere w) =>
        Keyboard.FocusedElement is ListBoxItem li ? w.Liste.ItemContainerGenerator.IndexFromContainer(li) : -1;

    private static string OdakYeri(AnaPencere w) =>
        Keyboard.FocusedElement switch
        {
            null => "hiçbir yerde",
            ListBoxItem li => "listenin " + w.Liste.ItemContainerGenerator.IndexFromContainer(li).ToString(CultureInfo.InvariantCulture) + ". satırında",
            var o when ReferenceEquals(o, w) => "pencerenin kendisinde",
            var o when ReferenceEquals(o, w.Liste) => "listenin kendisinde",
            var o when ReferenceEquals(o, w.AramaKutusu) => "arama kutusunda",
            var o => o.GetType().Name,
        };

    private static async Task PencereAsync(Rapor r, string ekran)
    {
        // Deneme dosyaları kullanıcı klasöründe (son değişenlerde görünsün diye Windows ve program klasörlerinin dışında).
        var belgeler = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var ek = Guid.NewGuid().ToString("N").Substring(0, 8);
        var klasor = Path.Combine(belgeler, "Relios Ara Deneme " + ek);
        Directory.CreateDirectory(klasor);
        var simdi = DateTime.UtcNow;
        void Dosya(string ad, long boyut, int dakikaOnce)
        {
            var yol = Path.Combine(klasor, ad);
            Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
            using (var fs = new FileStream(yol, FileMode.CreateNew))
            {
                fs.SetLength(boyut);
            }

            File.SetLastWriteTimeUtc(yol, simdi.AddMinutes(-dakikaOnce));
        }

        Dosya("radeneme Tatil 2024.mp4", 1_600_000_000, 30);
        Dosya("radeneme Fatura Ocak.pdf", 3_100, 5);
        Dosya("radeneme Rapor Şubat.docx", 48_000, 12);
        Dosya("radeneme ses kaydı.wav", 12_500_000, 20);
        Dosya("radeneme fotoğraf.jpg", 2_400_000, 25);
        Dosya("radeneme arşiv.zip", 90_000_000, 40);
        Dosya("radeneme Proje\\Relios\\radeneme kırp aracı.exe", 650_000, 50);
        Directory.SetLastWriteTimeUtc(Path.Combine(klasor, "radeneme Proje", "Relios"), simdi.AddMinutes(-60));
        Directory.SetLastWriteTimeUtc(Path.Combine(klasor, "radeneme Proje"), simdi.AddMinutes(-60));
        var dosyaSayisi = 7;

        // Sistem dosyası, tarih ve kopya denemeleri ayrı klasörde (deneme klasörünün toplamı ve "radeneme" sonuçları değişmesin).
        var ekKlasor = Path.Combine(belgeler, "Relios Ara Ek " + ek);
        Directory.CreateDirectory(Path.Combine(ekKlasor, ".gizli"));
        File.WriteAllText(Path.Combine(ekKlasor, ".gizli", "rasistem dosya.txt"), "s");
        File.WriteAllText(Path.Combine(ekKlasor, "raeski eski.txt"), "e");
        File.SetLastWriteTimeUtc(Path.Combine(ekKlasor, "raeski eski.txt"), simdi.AddDays(-400));
        File.WriteAllText(Path.Combine(ekKlasor, "raeski yeni.txt"), "y");
        var veri = new byte[3_000_000];
        new Random(7).NextBytes(veri);
        foreach (var alt in new[] { "a", "b", "c" })
        {
            Directory.CreateDirectory(Path.Combine(ekKlasor, alt));
            if (alt == "c")
            {
                veri[2_900_000] ^= 1;
            }

            File.WriteAllBytes(Path.Combine(ekKlasor, alt, "rakopya ortak.bin"), veri);
        }

        File.WriteAllBytes(Path.Combine(ekKlasor, "a", "rakopya tek.bin"), new byte[1234]);

        var m = new Merkez();
        // Yalnızca Windows'un kurulu olduğu disk aranır; pencerenin yazıları onu adıyla söyler.
        var disk = string.Join(" ", m.Diskler);
        r.Dogru(m.Diskler.Count == 1 && string.Equals(disk, Environment.GetEnvironmentVariable("SystemDrive"), StringComparison.OrdinalIgnoreCase),
            "aranan disk: yalnızca Windows'un kurulu olduğu disk (" + disk + ")");
        var w = new AnaPencere(m)
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = 0,
            Top = 0,
            ShowActivated = false,
        };
        w.Show();
        _ = m.Baslat(kayittanYukle: false, kaydet: false);
        await Task.Delay(1500);
        r.Dogru(w.BosMetni.StartsWith(disk + " diski ilk kez taranıyor", StringComparison.Ordinal) || m.Hazir,
            "ilk açılış: tarama sürerken bilgi yazısı (" + w.BosMetni.Replace("\n", " ") + ")");
        r.Dogru(w.DizinMetni.StartsWith(disk + " taranıyor… ", StringComparison.Ordinal) || m.Hazir, "ilk açılış: durum yazısı taranan diski söylüyor (" + w.DizinMetni + ")");
        Resim(r, w, ekran, "01-ilk-tarama");
        await YazAsync(w, "radeneme");
        r.Dogru(await Bekle(() => m.Hazir && !m.Taraniyor, 25 * 60000), "disk tarandı (" + disk + ", " + Bicim.Sayi(m.Dizin.Sayi) + " öğe)");
        await Task.Delay(800);

        await YazAsync(w, "");
        r.Dogru(w.BosMetni.StartsWith("Aramak için yazmaya başla", StringComparison.Ordinal), "boş arama: yönlendirme yazısı");
        r.Dogru(w.DizinMetni.EndsWith("güncel", StringComparison.Ordinal), "durum: " + w.DizinMetni);
        r.Dogru(System.Text.RegularExpressions.Regex.IsMatch(w.DizinMetni, @"^[\d.]+ öğe · " + System.Text.RegularExpressions.Regex.Escape(disk) + " · "),
            "durum: öğe sayısı ve aranan disk (" + w.DizinMetni + ")");
        Resim(r, w, ekran, "02-bos");

        // Arama kutusu: yazılan metin ipucu yazısının başladığı yerden başlar (büyütecin hemen sağı).
        var bos = w.MetinBaslangici();
        var ipucuX = w.IpucuYazisi.TranslatePoint(new Point(0, 0), w.AramaAlani).X;
        r.Dogru(!double.IsNaN(bos) && bos > 36 && bos < 56, "arama kutusu: metin büyütecin hemen sağında başlıyor (" + bos.ToString("0.#", CultureInfo.InvariantCulture) + " px)");
        r.Dogru(Math.Abs(bos - ipucuX) <= 1.5, "arama kutusu: ipucu yazısı metinle aynı yerde (" + ipucuX.ToString("0.#", CultureInfo.InvariantCulture) + " px)");

        // Arama.
        await YazAsync(w, "radeneme");
        var dolu = w.MetinBaslangici();
        r.Dogru(Math.Abs(dolu - bos) <= 0.5, "arama kutusu: yazınca metin yerinden kaymıyor (" + dolu.ToString("0.#", CultureInfo.InvariantCulture) + " px)");
        r.Esit(w.Sonuclar.Count, dosyaSayisi + 1, "arama: deneme dosyaları ve klasörü (" + string.Join(", ", Adlar(w)) + ")");
        r.Dogru(w.SonucMetni.StartsWith(Bicim.Sayi(dosyaSayisi + 1) + " sonuç", StringComparison.Ordinal), "arama: sonuç sayısı yazıyor (" + w.SonucMetni + ")");
        r.Esit(Adlar(w).FirstOrDefault(), "radeneme arşiv.zip", "arama: ada göre sıralı (ilk)");
        Resim(r, w, ekran, "03-arama");
        await YazAsync(w, "RADENEME .PDF");
        r.Esit(string.Join("|", Adlar(w)), "radeneme Fatura Ocak.pdf", "arama: büyük harf ve uzantı");
        await YazAsync(w, "radeneme subat");
        r.Esit(string.Join("|", Adlar(w)), "radeneme Rapor Şubat.docx", "arama: Türkçe harfsiz yazınca bulunuyor");
        await YazAsync(w, "deneme " + ek + "\\ .exe");
        r.Esit(string.Join("|", Adlar(w)), "radeneme kırp aracı.exe", "arama: klasör ipucu");
        await YazAsync(w, "radeneme");
        w.TurSec(Turler.Video);
        await w.SonArama;
        r.Esit(string.Join("|", Adlar(w)), "radeneme Tatil 2024.mp4", "tür: video");
        w.TurSec(Turler.Ses);
        await w.SonArama;
        r.Esit(string.Join("|", Adlar(w)), "radeneme ses kaydı.wav", "tür: ses");
        w.TurSec(Turler.Klasor);
        await w.SonArama;
        r.Esit(string.Join("|", Adlar(w)), "radeneme Proje", "tür: klasör");
        w.TurSec(255);
        await w.SonArama;

        // Sıralama.
        w.SiralamaSec(Siralama.Boyut);
        await w.SonArama;
        r.Esit(Adlar(w).FirstOrDefault(), "radeneme Tatil 2024.mp4", "sırala: boyuta göre (büyükten)");
        w.SiralamaSec(Siralama.Boyut);
        await w.SonArama;
        r.Esit(Adlar(w).LastOrDefault(), "radeneme Tatil 2024.mp4", "sırala: boyuta göre ters (küçükten)");
        w.SiralamaSec(Siralama.Tarih);
        await w.SonArama;
        r.Esit(Adlar(w).FirstOrDefault(), "radeneme Fatura Ocak.pdf", "sırala: tarihe göre (yeniden)");
        w.SiralamaSec(Siralama.Boyut);
        await w.SonArama;
        await Task.Delay(150);
        w.Liste.SelectedIndex = 0;
        await Task.Delay(200);
        r.Dogru(w.Liste.SelectedItem is SonucSatiri { Ad: "radeneme Tatil 2024.mp4" }, "seçim: satır seçildi, işlemler görünüyor");
        Resim(r, w, ekran, "04-secili");
        w.SiralamaSec(Siralama.Ad);
        await w.SonArama;

        // Son değişenler.
        w.GorunumDugmesi(Gorunum.SonDegisenler);
        await w.SonArama;
        await YazAsync(w, "");
        r.Dogru(w.Sonuclar.Count > 0 && w.Sonuclar.Count <= AnaPencere.SinirliListe, "son değişenler: " + w.SonucMetni);
        Resim(r, w, ekran, "05-son-degisenler");
        await YazAsync(w, "radeneme");
        r.Esit(string.Join("|", Adlar(w)), "radeneme Fatura Ocak.pdf|radeneme Rapor Şubat.docx|radeneme ses kaydı.wav|radeneme fotoğraf.jpg|radeneme Tatil 2024.mp4|radeneme arşiv.zip|radeneme kırp aracı.exe",
            "son değişenler: süzülünce yeniden eskiye");

        // Yer kaplayanlar.
        w.GorunumDugmesi(Gorunum.YerKaplayanlar);
        await w.SonArama;
        r.Esit(Adlar(w).FirstOrDefault(), "radeneme Tatil 2024.mp4", "yer kaplayanlar: en büyük deneme dosyası");
        await YazAsync(w, "");
        r.Dogru(w.Sonuclar.Count > 0, "yer kaplayanlar: " + w.SonucMetni);
        Resim(r, w, ekran, "06-yer-kaplayanlar");
        w.BoyutTuruSec(true);
        await w.SonArama;
        r.Dogru(w.Sonuclar.Count > 0 && !w.Sonuclar.Satir(0).Ad.EndsWith("\\", StringComparison.Ordinal), "yer kaplayanlar (klasörler): diskin kendisi listelenmez");
        Resim(r, w, ekran, "07-yer-kaplayanlar-klasorler");
        await YazAsync(w, "Relios Ara Deneme " + ek);
        var toplam = 1_600_000_000L + 3_100 + 48_000 + 12_500_000 + 2_400_000 + 90_000_000 + 650_000;
        r.Esit(w.Sonuclar.Count > 0 ? w.Sonuclar.Satir(0).Boyut : "", Bicim.Boyut(toplam), "yer kaplayanlar (klasörler): deneme klasörünün toplamı");
        w.BoyutTuruSec(false);
        await w.SonArama;

        // Sistem dosyaları: aramada ayrılır, sayısı yazılır; istenince gösterilir.
        w.GorunumDugmesi(Gorunum.Ara);
        await w.SonArama;
        await YazAsync(w, "rasistem");
        r.Dogru(w.Sonuclar.Count == 0 && w.SistemMetni == "1 sistem dosyası gizli · göster", "sistem: noktalı klasördeki dosya ayrıldı (" + w.SistemMetni + ")");
        r.Dogru(w.BosMetni.Contains("1 sistem dosyası gizli"), "sistem: sonuç yokken neden yazıyor (" + w.BosMetni.Replace("\n", " ") + ")");
        w.SistemDosyalari(true);
        await w.SonArama;
        r.Esit(string.Join("|", Adlar(w)), "rasistem dosya.txt", "sistem: istenince gösteriliyor");
        r.Esit(w.SistemMetni, "sistem dosyaları gösteriliyor · gizle", "sistem: düğme yazısı");

        // Çok kaydırınca satır önbelleği boşalır, satırlar yeniden oluşturulur: seçili satır yine seçili görünmeli (eskiden vurgu kayboluyor,
        // Enter ise görünmeyen seçimi açıyordu).
        await YazAsync(w, ".dll");
        if (w.Sonuclar.Count > 2600)
        {
            w.Liste.SelectedIndex = 0;
            var secili = w.Liste.SelectedItem;
            for (var i = 1; i <= 2500; i++)
            {
                _ = w.Sonuclar.Satir(i);
            }

            w.Liste.ScrollIntoView(w.Sonuclar.Satir(w.Sonuclar.Count - 1));
            w.Liste.UpdateLayout();
            w.Liste.ScrollIntoView(w.Sonuclar.Satir(0));
            w.Liste.UpdateLayout();
            var kap = w.Liste.ItemContainerGenerator.ContainerFromIndex(0) as System.Windows.Controls.ListBoxItem;
            r.Dogru(!ReferenceEquals(w.Sonuclar.Satir(0), secili) && w.Sonuclar.IndexOf(secili) == 0 && kap is { IsSelected: true },
                "liste: çok kaydırınca (satırlar yeniden oluşunca) seçili satır seçili kalıyor (" + Bicim.Sayi(w.Sonuclar.Count) + " sonuç, satır " +
                (kap is null ? "oluşmadı" : kap.IsSelected ? "seçili" : "seçili değil") + ")");
        }
        else
        {
            r.Yaz("Liste kaydırma denetimi atlandı: " + Bicim.Sayi(w.Sonuclar.Count) + " sonuç");
        }

        w.SistemDosyalari(false);
        await w.SonArama;

        // Tarih ve boyut seçenekleri.
        await YazAsync(w, "raeski");
        r.Esit(string.Join("|", Adlar(w)), "raeski eski.txt|raeski yeni.txt", "tarih: her zaman");
        // Beklenen, dosyanın tarihinden (koşu gece yarısını geçtiyse "bugün" boş olmalı).
        var yeniTarih = File.GetLastWriteTime(Path.Combine(ekKlasor, "raeski yeni.txt"));
        w.TarihSec(1);
        await w.SonArama;
        r.Esit(string.Join("|", Adlar(w)), yeniTarih.Date == DateTime.Today ? "raeski yeni.txt" : "", "tarih: bugün");
        Resim(r, w, ekran, "10-tarih-boyut");
        w.TarihSec(4);
        await w.SonArama;
        r.Esit(string.Join("|", Adlar(w)), yeniTarih.Year == DateTime.Today.Year ? "raeski yeni.txt" : "", "tarih: bu yıl");
        w.TarihSec(0);
        await YazAsync(w, "radeneme");
        w.BoyutSiniriSec(1);
        await w.SonArama;
        r.Esit(string.Join("|", Adlar(w)), "radeneme Tatil 2024.mp4", "boyut: 100 MB'tan büyük (klasör yok)");
        await YazAsync(w, "");
        r.Dogru(w.Sonuclar.Count > 0 && Adlar(w).Contains("radeneme Tatil 2024.mp4"), "boyut: boş aramayla 100 MB'tan büyükler (" + w.SonucMetni + ")");
        w.BoyutSiniriSec(0);
        await w.SonArama;
        r.Dogru(w.BosMetni.StartsWith("Aramak için yazmaya başla", StringComparison.Ordinal), "seçenekler kalkınca boş arama yazısı");

        // Kopyalar: aynı ad ve boyuttaki dosyalar; seçilen grubun içerikleri karşılaştırılır.
        w.GorunumDugmesi(Gorunum.Kopyalar);
        await w.SonArama;
        await YazAsync(w, "rakopya");
        r.Esit(string.Join("|", Adlar(w)), "rakopya ortak.bin|rakopya ortak.bin|rakopya ortak.bin", "kopyalar: aynı ad ve boyuttaki üç dosya (" + w.SonucMetni + ")");
        r.Dogru(w.SonucMetni.StartsWith("1 kopya grubu · fazladan ", StringComparison.Ordinal), "kopyalar: özet (" + w.SonucMetni + ")");
        // Canlı yenileme sürerken seçilen satır, yenileme bitince de seçili kalır (eskiden seçim siliniyordu); karşılaştırma yarıda bırakılmaz.
        w.Ara(canli: true);
        w.Liste.SelectedIndex = 0;
        await w.SonArama;
        await Task.Delay(100);
        r.Dogru(w.Liste.SelectedItem is SonucSatiri { Ad: "rakopya ortak.bin" }, "kopyalar: yenileme sürerken yapılan seçim korunuyor");
        w.Ara(canli: true);
        await w.SonArama;
        await w.KopyaKarsilastirma;
        r.Dogru(await Bekle(() => w.KopyaMetni.EndsWith("içerikleri farklı (aynı olanlar: 2 dosya).", StringComparison.Ordinal), 30000),
            "kopyalar: içerik karşılaştırması (" + w.KopyaMetni + ")");
        Resim(r, w, ekran, "11-kopyalar");
        var kopyaSaat = Stopwatch.StartNew();
        await YazAsync(w, "");
        r.Dogru(w.SonucMetni.Contains("kopya grubu") || w.BosMetni == "Aynı ad ve boyutta dosya yok.",
            "kopyalar: bütün disk " + kopyaSaat.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms (" + w.SonucMetni + w.BosMetni + ")");

        // Canlı güncelleme: açıkken yeni dosya sonuçlara kendiliğinden gelir.
        w.GorunumDugmesi(Gorunum.Ara);
        await w.SonArama;
        await YazAsync(w, "radeneme canlı");
        r.Esit(w.Sonuclar.Count, 0, "canlı: başta yok");
        r.Esit(w.BosMetni, "Sonuç yok.\nYalnızca " + disk + " diski aranır (Windows'un kurulu olduğu disk).", "sonuç yok yazısı: yalnızca bu diskin arandığını da söylüyor");
        Resim(r, w, ekran, "08-sonuc-yok");
        File.WriteAllText(Path.Combine(klasor, "radeneme canlı dosya.txt"), "canlı");
        r.Dogru(await Bekle(() => w.Sonuclar.Count == 1, 15000), "canlı: yeni dosya sonuçlara kendiliğinden geldi");
        File.Delete(Path.Combine(klasor, "radeneme canlı dosya.txt"));
        r.Dogru(await Bekle(() => w.Sonuclar.Count == 0, 15000), "canlı: silinen dosya sonuçlardan çıktı");

        // Klasör boyutları aramada da güncel: program açıkken oluşturulan klasörün boyutu görünür, içindeki dosya büyüyünce güncellenir
        // (eskiden boyutlar yalnızca "Yer kaplayanlar > Klasörler" gösterilirken yenileniyordu: aramada yeni klasörün boyutu boş kalıyordu).
        var boyutKlasoru = Path.Combine(ekKlasor, "raboyut klasör");
        Directory.CreateDirectory(boyutKlasoru);
        File.WriteAllBytes(Path.Combine(boyutKlasoru, "raboyut veri.bin"), new byte[5_000_000]);
        await YazAsync(w, "raboyut klasör");
        string KlasorBoyutu() => Enumerable.Range(0, w.Sonuclar.Count).Select(i => w.Sonuclar.Satir(i)).FirstOrDefault(s => s.KlasorMu && s.Ad == "raboyut klasör")?.Boyut ?? "(satır yok)";
        r.Dogru(await Bekle(() => KlasorBoyutu() == Bicim.Boyut(5_000_000), 30000),
            "klasör boyutu: açıkken oluşturulan klasörün boyutu aramada görünüyor (\"" + KlasorBoyutu() + "\", beklenen " + Bicim.Boyut(5_000_000) + ")");
        using (var fs = new FileStream(Path.Combine(boyutKlasoru, "raboyut veri.bin"), FileMode.Append))
        {
            fs.Write(new byte[3_000_000], 0, 3_000_000);
        }

        r.Dogru(await Bekle(() => KlasorBoyutu() == Bicim.Boyut(8_000_000), 30000),
            "klasör boyutu: içindeki dosya büyüyünce aramada güncelleniyor (\"" + KlasorBoyutu() + "\", beklenen " + Bicim.Boyut(8_000_000) + ")");

        // Enter. Açma ve klasörde gösterme denetimde kaydedilir (gerçekten program açılmaz).
        var acilan = new List<string>();
        var gosterilen = new List<string>();
        w.Acici = yol =>
        {
            acilan.Add(Path.GetFileName(yol));
            return null;
        };
        w.KlasordeGosterici = yol =>
        {
            gosterilen.Add(Path.GetFileName(yol));
            return null;
        };
        await YazAsync(w, "radeneme");
        w.Liste.SelectedIndex = 0;
        w.EnterBas(false);
        w.EnterBas(true);
        r.Dogru(string.Join("|", acilan) == "radeneme arşiv.zip" && string.Join("|", gosterilen) == "radeneme arşiv.zip",
            "Enter seçili satırı açıyor, Ctrl + Enter klasöründe gösteriyor (" + string.Join("|", acilan) + " / " + string.Join("|", gosterilen) + ")");
        acilan.Clear();
        gosterilen.Clear();

        // Yazıp hemen Enter'a basınca (arama 110 ms bekler, sonra çalışır) listede duran ESKİ sonuçlardan biri açılmaz (eskiden seçili ya da
        // ilk eski sonuç açılıyordu): arama hemen yapılır, yeni sonuçların ilki açılır.
        w.Activate();
        w.AramaKutusu.Focus();
        await Task.Delay(150);
        var odakVar = w.AramaKutusu.IsKeyboardFocused;
        r.Yaz("Klavye odağı: " + (odakVar ? "arama kutusu odağı aldı" : "bu makinede pencere klavye odağını alamıyor (" + OdakYeri(w) + "); odak gerektiren denetimler atlanacak") +
              " (pencere etkin: " + (w.IsActive ? "evet" : "hayır") + ")");
        w.AramaKutusu.Text = "radeneme fatura";
        w.EnterBas(false);
        r.Dogru(acilan.Count == 0, "yazıp hemen Enter: eski sonuçlardan biri açılmadı (" + string.Join("|", acilan) + ")");
        await w.SonArama;
        await Task.Delay(200);
        r.Esit(string.Join("|", Adlar(w)), "radeneme Fatura Ocak.pdf", "yazıp hemen Enter: arama beklemeden yapıldı");
        if (odakVar)
        {
            r.Esit(string.Join("|", acilan), "radeneme Fatura Ocak.pdf", "yazıp hemen Enter: yeni sonuçların ilki açıldı");
        }
        else
        {
            r.Dogru(acilan.Count == 0, "yazıp hemen Enter: odak arama kutusunda değilken hiçbir şey açılmadı (" + string.Join("|", acilan) + ")");
        }

        acilan.Clear();
        w.AramaKutusu.Text = "radeneme";
        w.EnterBas(true);
        await w.SonArama;
        await Task.Delay(200);
        r.Dogru(acilan.Count == 0 && string.Join("|", gosterilen) == (odakVar ? "radeneme arşiv.zip" : ""),
            "yazıp hemen Ctrl + Enter: yeni sonuçların ilki klasöründe gösterildi (" + string.Join("|", gosterilen) + (odakVar ? "" : "; odak yok: atlandı") + ")");
        gosterilen.Clear();

        // Enter'dan sonra yazmaya devam edilirse Enter unutulur: sonradan gelen sonuçlardan hiçbiri kendiliğinden açılmaz.
        w.AramaKutusu.Text = "radeneme rapor";
        w.EnterBas(false);
        w.AramaKutusu.Text = "radeneme ses";
        await Task.Delay(600);
        await w.SonArama;
        await Task.Delay(200);
        r.Dogru(acilan.Count == 0 && gosterilen.Count == 0 && string.Join("|", Adlar(w)) == "radeneme ses kaydı.wav",
            "Enter'dan sonra yazı değişince hiçbir şey açılmıyor (" + string.Join("|", acilan) + "; sonuç: " + string.Join("|", Adlar(w)) + ")");
        // Sonuçlar geldikten sonraki Enter her zamanki gibi.
        w.Liste.SelectedIndex = 0;
        w.EnterBas(false);
        r.Esit(string.Join("|", acilan), "radeneme ses kaydı.wav", "sonuçlar geldikten sonra Enter seçili satırı açıyor");
        acilan.Clear();

        // Klavye odağı: liste yenilenince (canlı yenileme, sıralama) satırlar yeniden oluşur; odak eski satırla birlikte gitmemeli.
        await YazAsync(w, "radeneme");
        if (!odakVar)
        {
            r.Yaz("Odak denetimleri atlandı.");
        }
        else
        {
            w.AramaKutusu.Focus();
            Tus(w, Key.Down);
            await Task.Delay(100);
            r.Dogru(w.Liste.SelectedIndex == 0 && OdakliSatir(w) == 0, "odak: arama kutusunda aşağı ok ilk satıra geçiyor (odak " + OdakYeri(w) + ")");
            Tus(w, Key.Down);
            await Task.Delay(100);
            var gezinme = w.Liste.SelectedIndex == 1 && OdakliSatir(w) == 1;
            r.Dogru(gezinme, "odak: listede aşağı ok sonraki satıra geçiyor (seçili " + w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture) + ", odak " + OdakYeri(w) + ")");

            // Yoklamalar (bilgi; denetim değil): düzeltme olmadan ne oluyordu. Liste doğrudan yenilenir (programın odağı geri veren kodu
            // çalışmaz) ve tuş yalnızca listeye verilir (pencerenin kendi tuş işleyicisi atlanır): önceki sürümdeki davranış.
            void EskiTus(Key tus)
            {
                if (Keyboard.FocusedElement is UIElement h && PresentationSource.FromVisual(w) is { } ks)
                {
                    h.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, ks, Environment.TickCount, tus) { RoutedEvent = Keyboard.KeyDownEvent });
                }
            }

            string Sec() => w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture);

            // (1) Sıralama değişince olduğu gibi: liste yenilenir, seçim kalkar.
            w.Sonuclar.Ayarla(w.Sonuclar.Dizin, w.Sonuclar.Sonuclar);
            w.Liste.UpdateLayout();
            await Task.Delay(150);
            var y1 = OdakYeri(w) + ", seçili satır " + Sec();
            EskiTus(Key.Down);
            await Task.Delay(100);
            r.Yaz("Yoklama 1 (düzeltme olmadan; 1. satır seçili ve odaktayken liste yenilenir, seçim kalkar): klavye odağı " + y1 +
                  "; aşağı ok → seçili satır " + Sec() + ", odak " + OdakYeri(w));

            // (2) Canlı yenilemede olduğu gibi: liste yenilenir, seçim aynı satıra geri konur.
            w.Liste.SelectedIndex = 2;
            w.Liste.UpdateLayout();
            (w.Liste.ItemContainerGenerator.ContainerFromIndex(2) as ListBoxItem)?.Focus();
            var y2once = OdakYeri(w);
            w.Sonuclar.Ayarla(w.Sonuclar.Dizin, w.Sonuclar.Sonuclar);
            w.Liste.SelectedIndex = 2;
            w.Liste.UpdateLayout();
            await Task.Delay(150);
            var y2 = OdakYeri(w) + ", seçili satır " + Sec();
            EskiTus(Key.Down);
            await Task.Delay(100);
            r.Yaz("Yoklama 2 (düzeltme olmadan; odak " + y2once + " iken liste yenilenir, seçim 2. satıra geri konur): klavye odağı " + y2 +
                  "; aşağı ok → seçili satır " + Sec() + " (3 olmalıydı), odak " + OdakYeri(w));

            // Odak hiçbir satırda değilken (eskiden liste her yenilendiğinde) ok tuşu yine listeye girer.
            Keyboard.ClearFocus();
            await YazAsync(w, "radeneme");
            Keyboard.ClearFocus();
            var bosOdak = OdakYeri(w);
            Tus(w, Key.Down);
            await Task.Delay(100);
            r.Dogru(w.Liste.SelectedIndex == 0 && OdakliSatir(w) == 0, "odak: klavye odağı " + bosOdak + " iken aşağı ok listeye giriyor (odak " + OdakYeri(w) + ")");
            Tus(w, Key.Down);
            Tus(w, Key.Down);
            await Task.Delay(100);
            r.Dogru(w.Liste.SelectedIndex == 2 && OdakliSatir(w) == 2, "odak: iki ok daha, üçüncü satır (seçili " + w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture) + ", odak " + OdakYeri(w) + ")");

            // Canlı yenileme: seçim de odak da aynı satırda kalır, ok tuşu gezinmeyi sürdürür.
            var seciliAd = (w.Liste.SelectedItem as SonucSatiri)?.Ad;
            w.Ara(canli: true);
            await w.SonArama;
            await Task.Delay(150);
            r.Dogru(w.Liste.SelectedIndex == 2 && (w.Liste.SelectedItem as SonucSatiri)?.Ad == seciliAd && OdakliSatir(w) == 2,
                "odak: canlı yenilemeden sonra klavye odağı seçili satırda (seçili " + w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture) + ", odak " + OdakYeri(w) + ")");
            Tus(w, Key.Down);
            await Task.Delay(100);
            r.Dogru(w.Liste.SelectedIndex == 3 && OdakliSatir(w) == 3, "odak: canlı yenilemeden sonra ok tuşu gezinmeyi sürdürüyor (seçili " +
                                                                           w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture) + ", odak " + OdakYeri(w) + ")");

            // İşlem düğmesine fareyle basınca klavye odağı listede kalır (eskiden düğmeye geçiyor, ok tuşları gezinmiyordu).
            // Yoklama: aynı düğme odak alabilir yapılırsa odak gerçekten düğmeye geçiyor mu (denetimin bunu yakalayabildiğini gösterir).
            var dugme = w.KlasorDugmesi;
            dugme.Focusable = true;
            FareBas(dugme);
            var yoklama = dugme.IsKeyboardFocused;
            dugme.Focusable = false;
            (w.Liste.ItemContainerGenerator.ContainerFromIndex(3) as ListBoxItem)?.Focus();
            var once = OdakliSatir(w);
            FareBas(dugme);
            await Task.Delay(100);
            r.Dogru(once == 3 && OdakliSatir(w) == 3 && !dugme.Focusable,
                "odak: \"Klasörünü aç\" düğmesine basınca klavye odağı listede kalıyor (odak " + OdakYeri(w) + "; yoklama: odak alabilen düğmede odak düğmeye " +
                (yoklama ? "geçiyor" : "geçmedi") + ")");
            Tus(w, Key.Down);
            await Task.Delay(100);
            r.Dogru(w.Liste.SelectedIndex == 4 && OdakliSatir(w) == 4, "odak: düğmeye bastıktan sonra ok tuşu gezinmeyi sürdürüyor (seçili " +
                                                                           w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture) + ")");

            // Sıralama değişince (yeni liste, seçim kalkar) odak yine listede; ilk ok tuşu ilk satıra girer.
            w.SiralamaSec(Siralama.Boyut);
            await w.SonArama;
            await Task.Delay(150);
            var siralamaOdak = OdakYeri(w);
            r.Dogru(w.Liste.IsKeyboardFocusWithin && w.Liste.SelectedIndex < 0, "odak: sıralama değişince klavye odağı listede kalıyor (odak " + siralamaOdak + ")");
            Tus(w, Key.Down);
            await Task.Delay(100);
            r.Dogru(w.Liste.SelectedIndex == 0 && OdakliSatir(w) == 0, "odak: sıralama değiştikten sonra aşağı ok ilk satıra giriyor (odak " + OdakYeri(w) + ")");
            w.SiralamaSec(Siralama.Ad);
            await w.SonArama;

            // Sonuç kalmayınca (satırlar gider) odak arama kutusuna döner: yazmaya devam edilebilir.
            Tus(w, Key.Down);
            await Task.Delay(100);
            var satirda = OdakliSatir(w) >= 0;
            await YazAsync(w, "radeneme yokboyle" + ek);
            r.Dogru(satirda && w.Sonuclar.Count == 0 && w.AramaKutusu.IsKeyboardFocused, "odak: sonuç kalmayınca klavye odağı arama kutusuna dönüyor (odak " + OdakYeri(w) + ")");
        }

        await YazAsync(w, "");
        w.Acici = Kabuk.Ac;
        w.KlasordeGosterici = Kabuk.KlasordeGoster;

        // Windows'un yasakladığı karakterli ad (ör. Linux'ta NTFS diske yazılmış "a|b.txt"; Windows'ta oluşturulamadığı için dizine doğrudan
        // eklenir): sonuç satırı hata vermeden gösterilir (eskiden simgesi alınırken .NET Framework hata veriyordu, liste çizilemiyordu),
        // açılmak istenince anlaşılır ileti.
        var tuhafAd = "ratuhaf|ad \"x\" \u0001.txt";
        var deneyKlasoru = m.Dizin.Bul(klasor);
        if (deneyKlasoru >= 0)
        {
            m.Dizin.Ekle(deneyKlasoru, tuhafAd, false, 4321, DateTime.UtcNow.ToFileTimeUtc(), 0x80);
        }

        string tuhafSatir;
        string? tuhafAcma = null;
        try
        {
            await YazAsync(w, "ratuhaf");
            tuhafSatir = w.Sonuclar.Count == 1 ? w.Sonuclar.Satir(0).Ad : "sonuç sayısı " + w.Sonuclar.Count.ToString(CultureInfo.InvariantCulture);
            w.Liste.SelectedIndex = 0;
            w.Liste.UpdateLayout();
            tuhafAcma = w.Sonuclar.Count == 1 ? Kabuk.Ac(w.Sonuclar.Satir(0).Yol) : null;
        }
        catch (Exception ex)
        {
            tuhafSatir = ex.GetType().Name + ": " + ex.Message;
        }

        r.Dogru(deneyKlasoru >= 0 && tuhafSatir == tuhafAd, "yasak karakterli ad sonuçlarda hata vermeden gösteriliyor (" + tuhafSatir.Replace('\u0001', '?') + ")");
        r.Esit(tuhafAcma, Kabuk.YasakKarakter, "yasak karakterli ad: açılmak istenince anlaşılır ileti");

        // "Aç", Gezgin'deki çift tık gibi dosyayı kendi klasöründe başlatır (eskiden Relios Ara'nın çalışma klasöründe başlıyordu: .bat / .cmd
        // dosyası yanlış klasörde çalışır, dosyalarını göreli yolla arayan program onları bulamazdı). Küçük bir betik, başladığı klasörü yazar.
        var betikKlasoru = Path.Combine(ekKlasor, "raac betik");
        Directory.CreateDirectory(betikKlasoru);
        var betik = Path.Combine(betikKlasoru, "nerede.cmd");
        var betikCiktisi = Path.Combine(betikKlasoru, "calisma-klasoru.txt");
        File.WriteAllText(betik, "@echo off\r\ncd > \"%~dp0calisma-klasoru.txt\"\r\n", System.Text.Encoding.ASCII);
        var betikHatasi = Kabuk.Ac(betik);
        var betikBitti = await Bekle(() => File.Exists(betikCiktisi) && new FileInfo(betikCiktisi).Length > 0, 30000);
        await Task.Delay(300);
        string betikYeri;
        try
        {
            betikYeri = betikBitti ? File.ReadAllText(betikCiktisi, System.Text.Encoding.Default).Trim() : "(betik çıktı yazmadı)";
        }
        catch (IOException ex)
        {
            betikYeri = "(okunamadı: " + ex.Message + ")";
        }

        r.Dogru(betikHatasi is null && string.Equals(betikYeri.TrimEnd('\\'), betikKlasoru, StringComparison.OrdinalIgnoreCase),
            "Aç: dosya kendi klasöründe başlatılıyor (" + (betikHatasi ?? betikYeri) + "; programın çalışma klasörü " + Environment.CurrentDirectory + ")");
        await YazAsync(w, "");

        // Kayıtlı dizinle açılış: diskler taranmadan hemen aranabilir. Arkadaki denetim sürerken durum yazısı dizinin öğe sayısını ve
        // denetimin yüzdesini gösterir (sıfırdan sayan sayaç yok); denetim bitip yeni dizin devreye girince seçili satır aynı dosyada kalır.
        var ks = Stopwatch.StartNew();
        Kayit.Kaydet(m.Dizin);
        r.Yaz("Kayıt: " + Bicim.Boyut(new FileInfo(Kayit.Yol).Length) + ", " + ks.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms");
        w.Close();
        m.Dispose();
        var m2 = new Merkez();
        var w2 = new AnaPencere(m2)
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = 0,
            Top = 0,
            ShowActivated = false,
        };
        w2.Show();
        var acilis = Stopwatch.StartNew();
        _ = m2.Baslat(kayittanYukle: true, kaydet: false);
        r.Dogru(await Bekle(() => m2.Hazir, 60000), "kayıtlı dizin: " + acilis.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms'de aranabilir (" + Bicim.Sayi(m2.Dizin.Sayi) + " öğe)");
        var kayitli = m2.Dizin;
        r.Esit(kayitli.Ara(new Sorgu("radeneme"), CancellationToken.None).Length, dosyaSayisi + 1, "kayıtlı dizin: aramada deneme dosyaları");
        await YazAsync(w2, "radeneme");
        var secilecek = Array.IndexOf(Adlar(w2), "radeneme fotoğraf.jpg");
        w2.Liste.SelectedIndex = secilecek;
        r.Dogru(secilecek >= 0 && w2.Liste.SelectedItem is SonucSatiri { Ad: "radeneme fotoğraf.jpg" }, "kayıtlı dizin: arama sonucunda bir dosya seçildi");
        var denetimYazisi = await Bekle(() => w2.DizinMetni.Contains("değişiklikler denetleniyor"), 10000) ? w2.DizinMetni : "";
        if (denetimYazisi.Length > 0)
        {
            Resim(r, w2, ekran, "09-acilis-denetimi");
        }

        // Denetim, durum yazısı yenilenmeden bittiyse (çok hızlı disk) yazı görülemez; o zaman yalnızca yeni dizinin geldiği denetlenir.
        r.Dogru(System.Text.RegularExpressions.Regex.IsMatch(denetimYazisi, @"^[\d.]+ öğe · değişiklikler denetleniyor %\d{1,2}$") ||
                (denetimYazisi.Length == 0 && !ReferenceEquals(kayitli, m2.Dizin)),
            "açılıştaki denetim sürerken durum: dizinin öğe sayısı ve yüzde (" + (denetimYazisi.Length > 0 ? denetimYazisi : "denetim yazı yenilenmeden bitti: " + w2.DizinMetni) + ")");
        r.Dogru(await Bekle(() => !m2.Taraniyor, 15 * 60000), "kayıtlı dizin: arkadaki tarama da bitti");
        r.Dogru(await Bekle(() => !ReferenceEquals(m2.Dizin, kayitli) && ReferenceEquals(w2.Sonuclar.Dizin, m2.Dizin), 15000), "denetim bitince sonuçlar yeni dizinle gösteriliyor");
        await Task.Delay(300);
        r.Dogru(w2.Liste.SelectedItem is SonucSatiri { Ad: "radeneme fotoğraf.jpg" } s2 && File.Exists(s2.Yol),
            "denetim bitince seçim aynı dosyada kaldı (" + ((w2.Liste.SelectedItem as SonucSatiri)?.Yol ?? "seçim yok") + ")");
        r.Dogru(w2.DizinMetni.EndsWith("güncel", StringComparison.Ordinal), "denetim bitince durum: " + w2.DizinMetni);
        w2.Close();
        m2.Dispose();

        foreach (var k in new[] { klasor, ekKlasor })
        {
            try
            {
                Directory.Delete(k, true);
            }
            catch (IOException)
            {
            }
        }
    }
}
