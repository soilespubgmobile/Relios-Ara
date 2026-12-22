using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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

    /// <summary>
    /// Son aramanın bitmesini bekler. Beklenen arama, araya giren bir canlı yenileme yüzünden yerini yenisine bırakmış olabilir (diskteki her
    /// değişiklik yenileme başlatabilir); o zaman yenisi de beklenir: denetim eski listeye bakmasın.
    /// </summary>
    private static async Task Bitsin(AnaPencere w)
    {
        Task t;
        do
        {
            t = w.SonArama;
            await t;
        }
        while (!ReferenceEquals(t, w.SonArama));
    }

    // ---- gerçek klavye olayı (Windows'un giriş kuyruğuna; yalnızca pencere öndeyken kullanılır)

    [StructLayout(LayoutKind.Sequential)]
    private struct ArayuzDurumu // GUITHREADINFO
    {
        public int Boy;
        public int Bayraklar;
        public IntPtr Etkin;
        public IntPtr Odak;
        public IntPtr Yakalayan;
        public IntPtr MenuSahibi;
        public IntPtr TasinanBoyutlanan;
        public IntPtr Imlec;
        public int Sol;
        public int Ust;
        public int Sag;
        public int Alt;
    }

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetGUIThreadInfo(uint idThread, ref ArayuzDurumu bilgi);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr IletiGonder(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    private const byte TusAlt = 0x12;
    private const byte TusYukari = 0x26;
    private const byte TusAsagi = 0x28;
    private const byte TusGeri = 0x08;

    /// <summary>Gerçek tuş olayı (basma ya da bırakma); ok tuşları "geniş" tuştur.</summary>
    private static void GercekTus(byte tus, bool bas) =>
        keybd_event(tus, 0, (bas ? 0u : 2u) | (tus is TusYukari or TusAsagi ? 1u : 0u), UIntPtr.Zero);

    /// <summary>Pencere Windows'un menü kipinde mi (Alt'a tek başına basılıp bırakılınca olduğu gibi: sonraki tuşlar sistem menüsüne gider).</summary>
    private static bool MenuKipinde()
    {
        var b = new ArayuzDurumu { Boy = Marshal.SizeOf<ArayuzDurumu>() };
        return GetGUIThreadInfo(GetCurrentThreadId(), ref b) && (b.Bayraklar & (0x4 | 0x8 | 0x10)) != 0;
    }

    /// <summary>
    /// Gerçek Alt + ↑ (klavyeden basılmış gibi). Tuşlar istenen sırayla bırakılır. Döner: üst klasöre çıkıldı mı; ardından pencere menü kipinde
    /// mi (öyleyse kipten çıkarılır).
    /// </summary>
    private static async Task<(bool Cikti, bool Menu)> GercekAltYukari(AnaPencere w, IntPtr hwnd, string beklenenUst, bool onceAltBirakilir)
    {
        var altBasili = false;
        var okBasili = false;
        try
        {
            GercekTus(TusAlt, true);
            altBasili = true;
            await Task.Delay(70);
            GercekTus(TusYukari, true);
            okBasili = true;
            await Task.Delay(70);
            if (onceAltBirakilir)
            {
                GercekTus(TusAlt, false);
                altBasili = false;
                await Task.Delay(70);
                GercekTus(TusYukari, false);
                okBasili = false;
            }
            else
            {
                GercekTus(TusYukari, false);
                okBasili = false;
                await Task.Delay(70);
                GercekTus(TusAlt, false);
                altBasili = false;
            }
        }
        finally
        {
            // Hata olursa tuşlar basılı kalmasın.
            if (okBasili)
            {
                GercekTus(TusYukari, false);
            }

            if (altBasili)
            {
                GercekTus(TusAlt, false);
            }
        }

        await Task.Delay(400);
        await Bitsin(w);
        var menu = MenuKipinde();
        if (menu)
        {
            IletiGonder(hwnd, 0x001F, IntPtr.Zero, IntPtr.Zero); // WM_CANCELMODE
            await Task.Delay(200);
        }

        return (AyniYol(w.IcKlasor, beklenenUst), menu);
    }

    /// <summary>Arama kutusuna yazar ve sonuçları bekler.</summary>
    private static async Task YazAsync(AnaPencere w, string metin)
    {
        w.AramaKutusu.Text = metin;
        w.Ara();
        await Bitsin(w);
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

    /// <summary>
    /// Alt ile basılmış gibi tuş olayı (WPF'te "sistem tuşu": tuşun kendisi SystemKey'de gelir). Olayı böyle işaretleyen işlev WPF'in
    /// içindedir; bulunamazsa ya da işaretlenemezse false (denetim atlanır).
    /// </summary>
    private static bool AltTus(Window w, Key tus)
    {
        var hedef = Keyboard.FocusedElement as UIElement ?? w;
        var kaynak = PresentationSource.FromVisual(w);
        var isaretle = typeof(KeyEventArgs).GetMethod("MarkSystem", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (kaynak is null || isaretle is null)
        {
            return false;
        }

        var on = new KeyEventArgs(Keyboard.PrimaryDevice, kaynak, Environment.TickCount, tus) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        isaretle.Invoke(on, null);
        if (on.Key != Key.System || on.SystemKey != tus)
        {
            return false;
        }

        hedef.RaiseEvent(on);
        return true;
    }

    /// <summary>
    /// Satıra çift tıklanmış gibi (benzetim): satıra art arda iki fare tıkı verilir (tık sayacı 1, sonra 2); program çift tıkı bu tıklardan
    /// kendisi tanır. Pencere klavye odağını alamıyorsa benzetilen tık satırı seçemez: seçim elle de konur. Tık sayacı elle konamazsa
    /// (WPF'in iç özelliği bulunamadı) programın tık işleyicisi doğrudan çağrılır.
    /// </summary>
    private static bool CiftTik(AnaPencere w, int satir)
    {
        w.Liste.UpdateLayout();
        if (satir < 0 || w.Liste.ItemContainerGenerator.ContainerFromIndex(satir) is not ListBoxItem)
        {
            return false;
        }

        w.Liste.SelectedIndex = satir;
        if (SatiraBas(w, satir, 1))
        {
            w.Liste.SelectedIndex = satir;
            return SatiraBas(w, satir, 2);
        }

        var s = w.Sonuclar.Satir(satir);
        w.SatiraTiklandi(s, 1);
        w.SatiraTiklandi(s, 2);
        return true;
    }

    private static bool AyniYol(string? a, string? b) =>
        a is not null && b is not null && string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);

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
        // Gizli işaretli dosya: klasörün içindekilerde sistem öğesi olarak ayrılır (kapladığı yer düğmede yazar).
        var gizliDosya = Path.Combine(ekKlasor, "ragizli dosya.bin");
        File.WriteAllBytes(gizliDosya, new byte[2_000_000]);
        File.SetAttributes(gizliDosya, FileAttributes.Hidden);

        // Üçüncü deneme klasörü: gezinme, büyük klasör, iç içe zincir, bağlantı, kopya + sistem (öbür iki klasörün toplamları değişmesin).
        var uc = UcuncuKlasor(Path.Combine(belgeler, "Relios Ara Uc " + ek));
        // 1.2.2 denemeleri (kopyaların boyut sırası, yalnızca bulutta duran dosya): ayrı klasörde.
        var dort = DortDeneme.Kur(Path.Combine(belgeler, "Relios Ara 122 " + ek));
        r.Yaz("Üçüncü deneme klasörü: " + (uc.BaglantiVar ? "bağlantı (junction) oluşturuldu" : "bağlantı OLUŞTURULAMADI") + "; en derin klasörün yolu " +
              uc.Derin.Length.ToString(CultureInfo.InvariantCulture) + " karakter");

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
        // Pencere ekranın çalışma alanından büyük açılmaz (1.2.0'da 1180 × 780 açılıyordu: küçük ekranda alt çubuk ekranın dışında kalıyordu).
        var alan = SystemParameters.WorkArea;
        await Task.Delay(250);
        r.Dogru(w.ActualWidth <= Math.Max(alan.Width, w.MinWidth) + 0.5 && w.ActualHeight <= Math.Max(alan.Height, w.MinHeight) + 0.5 && w.ActualWidth >= w.MinWidth && w.ActualHeight >= w.MinHeight,
            "pencere ekranın çalışma alanına sığıyor (pencere " + w.ActualWidth.ToString("0", CultureInfo.InvariantCulture) + " × " + w.ActualHeight.ToString("0", CultureInfo.InvariantCulture) +
            "; çalışma alanı " + alan.Width.ToString("0", CultureInfo.InvariantCulture) + " × " + alan.Height.ToString("0", CultureInfo.InvariantCulture) + "; ekran " +
            SystemParameters.PrimaryScreenWidth.ToString("0", CultureInfo.InvariantCulture) + " × " + SystemParameters.PrimaryScreenHeight.ToString("0", CultureInfo.InvariantCulture) + ")");
        // Dizin daha başlatılmadan (pencere ilk çizildiğinde): "ilk tarama" değil, "dizin açılıyor".
        r.Dogru(w.BosMetni == "Dizin açılıyor…" && w.DizinMetni == "Dizin açılıyor…", "pencere açılır açılmaz: \"Dizin açılıyor…\" (" + w.BosMetni.Replace("\n", " ") + " / " + w.DizinMetni + ")");
        _ = m.Baslat(kayittanYukle: false, kaydet: false);
        await Task.Delay(1500);
        r.Dogru(w.BosMetni.StartsWith(disk + " diski ilk kez taranıyor", StringComparison.Ordinal) || m.Hazir,
            "ilk açılış: tarama sürerken bilgi yazısı (" + w.BosMetni.Replace("\n", " ") + ")");
        r.Dogru(w.DizinMetni.StartsWith(disk + " taranıyor… ", StringComparison.Ordinal) || m.Hazir, "ilk açılış: durum yazısı taranan diski söylüyor (" + w.DizinMetni + ")");
        Resim(r, w, ekran, "01-ilk-tarama");
        await Bolum(r, "ilk tarama yazıları", () => IlkTaramaYazilari(r, w, m, disk));
        await YazAsync(w, "radeneme");
        r.Dogru(await Bekle(() => m.Hazir && !m.Taraniyor, 25 * 60000), "disk tarandı (" + disk + ", " + Bicim.Sayi(m.Dizin.Sayi) + " öğe)");
        await Task.Delay(800);

        await YazAsync(w, "");
        r.Dogru(w.BosMetni.StartsWith("Aramak için yazmaya başla", StringComparison.Ordinal), "boş arama: yönlendirme yazısı");
        r.Dogru(w.DizinMetni.EndsWith("güncel", StringComparison.Ordinal), "durum: " + w.DizinMetni);
        r.Dogru(System.Text.RegularExpressions.Regex.IsMatch(w.DizinMetni, @"^[\d.]+ öğe · " + System.Text.RegularExpressions.Regex.Escape(disk) + " · "),
            "durum: öğe sayısı ve aranan disk (" + w.DizinMetni + ")");
        // Sürüm sağ altta yazar (hangi exe'nin açık olduğu belli olsun); pencerenin içinde, kesilmeden.
        var icerik = (FrameworkElement)w.Content;
        var surumSag = w.SurumYazisi.TranslatePoint(new Point(w.SurumYazisi.ActualWidth, w.SurumYazisi.ActualHeight), icerik);
        r.Dogru(w.SurumYazisi.Text == "sürüm " + Sabitler.Surum && System.Text.RegularExpressions.Regex.IsMatch(Sabitler.Surum, @"^\d+\.\d+\.\d+$"),
            "sürüm: pencerede yazıyor (\"" + w.SurumYazisi.Text + "\")");
        r.Dogru(w.SurumYazisi.IsVisible && w.SurumYazisi.ActualWidth > 30 && surumSag.X <= icerik.ActualWidth + 0.5 && surumSag.X > icerik.ActualWidth - 60 &&
                surumSag.Y <= icerik.ActualHeight + 0.5 && surumSag.Y > icerik.ActualHeight - 60,
            "sürüm: sağ altta, pencerenin içinde (sağ alt köşesi " + surumSag.X.ToString("0", CultureInfo.InvariantCulture) + ", " + surumSag.Y.ToString("0", CultureInfo.InvariantCulture) +
            "; pencere " + icerik.ActualWidth.ToString("0", CultureInfo.InvariantCulture) + " × " + icerik.ActualHeight.ToString("0", CultureInfo.InvariantCulture) + ")");
        var exeSurumu = FileVersionInfo.GetVersionInfo(Process.GetCurrentProcess().MainModule!.FileName).ProductVersion ?? "";
        r.Dogru(exeSurumu == Sabitler.Surum || exeSurumu.StartsWith(Sabitler.Surum + "+", StringComparison.Ordinal),
            "sürüm: exe'nin kendi sürüm bilgisiyle aynı (" + exeSurumu + ")");
        var dosyaSurumu = FileVersionInfo.GetVersionInfo(Process.GetCurrentProcess().MainModule!.FileName).FileVersion ?? "";
        r.Dogru(dosyaSurumu == Sabitler.Surum || dosyaSurumu == Sabitler.Surum + ".0", "sürüm: exe'nin dosya sürümü de aynı (Gezgin'de Özellikler > Ayrıntılar: " + dosyaSurumu + ")");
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
        // Klasör ipucu + ad kalıbı tek parçada ("klasör\*.uzantı"; 1.2.0'da hiçbir şey bulunmuyordu).
        await YazAsync(w, "\"Relios Ara Deneme " + ek + "\\*.exe\"");
        r.Esit(string.Join("|", Adlar(w)), "radeneme kırp aracı.exe", "arama: \"klasör\\*.uzantı\" (tırnak içinde boşluklu klasör)");
        await YazAsync(w, ek + "\\radeneme*.pdf");
        r.Esit(string.Join("|", Adlar(w)), "radeneme Fatura Ocak.pdf", "arama: klasör\\ad*.uzantı");
        await YazAsync(w, "radeneme");
        w.TurSec(Turler.Video);
        await Bitsin(w);
        r.Esit(string.Join("|", Adlar(w)), "radeneme Tatil 2024.mp4", "tür: video");
        w.TurSec(Turler.Ses);
        await Bitsin(w);
        r.Esit(string.Join("|", Adlar(w)), "radeneme ses kaydı.wav", "tür: ses");
        w.TurSec(Turler.Klasor);
        await Bitsin(w);
        r.Esit(string.Join("|", Adlar(w)), "radeneme Proje", "tür: klasör");
        w.TurSec(255);
        await Bitsin(w);

        // Sıralama.
        w.SiralamaSec(Siralama.Boyut);
        await Bitsin(w);
        r.Esit(Adlar(w).FirstOrDefault(), "radeneme Tatil 2024.mp4", "sırala: boyuta göre (büyükten)");
        w.SiralamaSec(Siralama.Boyut);
        await Bitsin(w);
        r.Esit(Adlar(w).LastOrDefault(), "radeneme Tatil 2024.mp4", "sırala: boyuta göre ters (küçükten)");
        w.SiralamaSec(Siralama.Tarih);
        await Bitsin(w);
        r.Esit(Adlar(w).FirstOrDefault(), "radeneme Fatura Ocak.pdf", "sırala: tarihe göre (yeniden)");
        w.SiralamaSec(Siralama.Boyut);
        await Bitsin(w);
        await Task.Delay(150);
        w.Liste.SelectedIndex = 0;
        await Task.Delay(200);
        r.Dogru(w.Liste.SelectedItem is SonucSatiri { Ad: "radeneme Tatil 2024.mp4" }, "seçim: satır seçildi, işlemler görünüyor");
        Resim(r, w, ekran, "04-secili");
        w.SiralamaSec(Siralama.Ad);
        await Bitsin(w);

        // Son değişenler.
        w.GorunumDugmesi(Gorunum.SonDegisenler);
        await Bitsin(w);
        await YazAsync(w, "");
        r.Dogru(w.Sonuclar.Count > 0 && w.Sonuclar.Count <= AnaPencere.SinirliListe, "son değişenler: " + w.SonucMetni);
        // İçerik de: yeniden eskiye sıralı; hepsi dosya, hiçbiri sistem dosyası değil, tarihi yok ya da gelecekte olan yok. (Disk o an
        // değişiyorsa liste ile dizin bir an ayrışabilir: yenilenip yeniden bakılır.)
        async Task<bool> Tutarli(Func<bool> denetim)
        {
            for (var deneme = 0; deneme < 4; deneme++)
            {
                if (denetim())
                {
                    return true;
                }

                await Task.Delay(300);
                w.Ara();
                await Bitsin(w);
            }

            return false;
        }

        r.Dogru(await Tutarli(() =>
            {
                var sd = w.Sonuclar.Dizin!;
                var ss = w.Sonuclar.Sonuclar;
                var sob = new Dictionary<int, bool>();
                var gelecek = DateTime.UtcNow.AddDays(1).AddMinutes(5).ToFileTimeUtc();
                return Enumerable.Range(0, Math.Max(0, ss.Length - 1)).All(i => sd.Zaman[ss[i]] >= sd.Zaman[ss[i + 1]]) &&
                       ss.All(i => !sd.Klasor(i) && !Siralayici.Sistem(sd, i, sob) && sd.Zaman[i] > 0 && sd.Zaman[i] <= gelecek);
            }),
            "son değişenler, içerik: yeniden eskiye sıralı; hepsi dosya, sistem dosyası yok, tarihi olmayan ya da gelecekte olan yok (" + Bicim.Sayi(w.Sonuclar.Count) + " dosya)");
        Resim(r, w, ekran, "05-son-degisenler");
        await YazAsync(w, "radeneme");
        r.Esit(string.Join("|", Adlar(w)), "radeneme Fatura Ocak.pdf|radeneme Rapor Şubat.docx|radeneme ses kaydı.wav|radeneme fotoğraf.jpg|radeneme Tatil 2024.mp4|radeneme arşiv.zip|radeneme kırp aracı.exe",
            "son değişenler: süzülünce yeniden eskiye");
        // Sistem dosyaları düğmesi burada da var (eskiden hep gizliydiler, gösterilemiyorlardı). Öntanımlı: gizli.
        r.Esit(w.SistemMetni, "", "son değişenler: gizlenen sistem dosyası yokken düğme görünmüyor");
        await YazAsync(w, "");
        r.Dogru(w.Sonuclar.Count < AnaPencere.SinirliListe || w.SistemMetni == "sistem dosyaları gizli · göster",
            "son değişenler: sistem dosyaları öntanımlı gizli, düğme var (\"" + w.SistemMetni + "\"; liste doluyken sayı yazmaz)");
        await YazAsync(w, "rasistem");
        r.Dogru(w.Sonuclar.Count == 0 && w.SistemMetni == "1 sistem dosyası gizli · göster" && w.BosMetni.Contains("1 sistem dosyası gizli"),
            "son değişenler: noktalı klasördeki dosya ayrıldı, sayısı yazıyor (\"" + w.SistemMetni + "\"; " + w.BosMetni.Replace("\n", " ") + ")");

        // Yer kaplayanlar.
        w.GorunumDugmesi(Gorunum.YerKaplayanlar);
        await Bitsin(w);
        // Burada sistem dosyaları öntanımlı gösterilir (yer hesabı eksik kalmasın); düğme durumu söyler.
        r.Dogru(string.Join("|", Adlar(w)) == "rasistem dosya.txt" && w.SistemMetni == "sistem dosyaları gösteriliyor · gizle",
            "yer kaplayanlar: sistem dosyaları öntanımlı gösteriliyor, düğme var (" + string.Join("|", Adlar(w)) + "; \"" + w.SistemMetni + "\")");
        await YazAsync(w, "radeneme");
        r.Esit(Adlar(w).FirstOrDefault(), "radeneme Tatil 2024.mp4", "yer kaplayanlar: en büyük deneme dosyası");
        r.Esit(w.Sonuclar.Count, dosyaSayisi, "yer kaplayanlar (dosyalar): yalnızca dosyalar (klasör yok)");
        await YazAsync(w, "");
        r.Dogru(w.Sonuclar.Count > 0, "yer kaplayanlar: " + w.SonucMetni);
        // İçerik de: büyükten küçüğe; hepsi dosya; ilki dizindeki en büyük dosya, sonuncusundan büyük olup listede olmayan dosya yok.
        r.Dogru(await Tutarli(() =>
            {
                var yd = w.Sonuclar.Dizin!;
                var ys = w.Sonuclar.Sonuclar;
                if (ys.Length == 0 || ys.Any(i => yd.Klasor(i)) || !Enumerable.Range(0, ys.Length - 1).All(i => yd.Boyut[ys[i]] >= yd.Boyut[ys[i + 1]]))
                {
                    return false;
                }

                var listede = new HashSet<int>(ys);
                var enKucuk = yd.Boyut[ys[ys.Length - 1]];
                var sayi = yd.Sayi;
                for (var i = 0; i < sayi; i++)
                {
                    // Yalnızca bulutta duran dosya diskte yer kaplamaz: listede olmaması doğru (1.2.2).
                    if (!yd.Klasor(i) && !yd.Silindi(i) && (yd.Bayrak[i] & Dizin.BayrakBulut) == 0 && yd.Boyut[i] > enKucuk && !listede.Contains(i))
                    {
                        return false;
                    }
                }

                return true;
            }),
            "yer kaplayanlar, içerik: büyükten küçüğe, hepsi dosya; listedeki en küçükten büyük olup listede olmayan dosya yok (ilk: " +
            (w.Sonuclar.Count > 0 ? w.Sonuclar.Satir(0).Ad + ", " + w.Sonuclar.Satir(0).Boyut : "yok") + ")");
        r.Esit(w.YolMetni, "", "yer kaplayanlar (dosyalar): klasör yolu satırı yok");
        Resim(r, w, ekran, "06-yer-kaplayanlar");

        // Klasörler: klasör klasör gezilir. Diskin kökünde yalnızca kökün doğrudan içindekiler (iç içe klasörler ayrı satır değil: eskiden
        // en büyük klasörler alt alta sıralanıyor, aynı yer üst üste görünüyordu).
        w.BoyutTuruSec(true);
        await Bitsin(w);
        var kokAdlar = Adlar(w);
        r.Dogru(w.Sonuclar.Count > 0 && !kokAdlar.Any(a => a.EndsWith("\\", StringComparison.Ordinal)), "yer kaplayanlar (klasörler): diskin kendisi listelenmez");
        r.Dogru(AyniYol(w.YolMetni, disk + "\\") && !w.UstDugmesi.IsEnabled && w.IcKlasor is null,
            "klasörler: yol satırı diskin kökünü gösteriyor, \"Üst klasör\" sönük (\"" + w.YolMetni + "\")");
        r.Dogru(kokAdlar.Contains("Users", StringComparer.OrdinalIgnoreCase) && kokAdlar.Contains("Windows", StringComparer.OrdinalIgnoreCase) &&
                Enumerable.Range(0, w.Sonuclar.Count).All(i => AyniYol(w.Sonuclar.Satir(i).Klasor, disk + "\\")),
            "klasörler: diskin kökünde yalnızca kökün doğrudan içindekiler (" + Bicim.Sayi(w.Sonuclar.Count) + " öğe; ilk üçü: " + string.Join(", ", kokAdlar.Take(3)) + ")");
        r.Dogru(System.Text.RegularExpressions.Regex.IsMatch(w.SonucMetni, @"^[\d.]+ öğe · toplam \S"), "klasörler: öğe sayısı ve toplam yazıyor (" + w.SonucMetni + ")");
        Resim(r, w, ekran, "07-yer-kaplayanlar-klasorler");
        await YazAsync(w, "Relios Ara Deneme " + ek);
        var toplam = 1_600_000_000L + 3_100 + 48_000 + 12_500_000 + 2_400_000 + 90_000_000 + 650_000;
        r.Esit(w.Sonuclar.Count > 0 ? w.Sonuclar.Satir(0).Boyut : "", Bicim.Boyut(toplam), "yer kaplayanlar (klasörler): deneme klasörünün toplamı");
        r.Esit(m.Dizin.Bul(klasor) is var klasorNo && klasorNo >= 0 ? m.Dizin.Toplam[klasorNo] : -1, toplam, "klasör toplamı: bayt bayt doğru (dizindeki değer, yuvarlanmış yazı değil)");
        r.Esit(w.Sonuclar.Count, 1, "klasörler: süzgeç diskin her yerinde arıyor (deneme klasörü bulundu)");

        // Klasörün içine girme: yalnızca içindekiler, boyuta göre; satırların toplamı klasörün toplamı.
        var gezAcilan = new List<string>();
        w.Acici = yol =>
        {
            gezAcilan.Add(Path.GetFileName(yol));
            return null;
        };
        w.Liste.SelectedIndex = 0;
        await Task.Delay(100);
        r.Esit(w.AcMetni, "İçine gir", "klasörler: klasör seçiliyken ilk işlem \"İçine gir\"");
        w.EnterBas(false);
        await Bitsin(w);
        await Task.Delay(150);
        r.Dogru(AyniYol(w.IcKlasor, klasor) && AyniYol(w.YolMetni, klasor) && w.UstDugmesi.IsEnabled && w.AramaKutusu.Text.Length == 0 && gezAcilan.Count == 0,
            "klasörün içine girme: Enter klasöre giriyor (açmıyor), yol satırı klasörü gösteriyor, süzgeç temizlendi (\"" + w.YolMetni + "\")");
        r.Esit(string.Join("|", Adlar(w)),
            "radeneme Tatil 2024.mp4|radeneme arşiv.zip|radeneme ses kaydı.wav|radeneme fotoğraf.jpg|radeneme Proje|radeneme Rapor Şubat.docx|radeneme Fatura Ocak.pdf",
            "klasörün içi: yalnızca içindekiler (dosyalar ve klasörler birlikte), büyükten küçüğe");
        r.Esit(w.SonucMetni, "7 öğe · toplam " + Bicim.Boyut(toplam), "klasörün içi: öğe sayısı ve toplam (klasörün toplamıyla aynı)");
        w.Liste.SelectedIndex = 0;
        await Task.Delay(100);
        r.Esit(w.AcMetni, "Aç", "klasörün içi: dosya seçiliyken ilk işlem \"Aç\"");
        Resim(r, w, ekran, "12-klasorun-ici");
        w.SiralamaSec(Siralama.Ad);
        await Bitsin(w);
        r.Esit(Adlar(w).FirstOrDefault(), "radeneme arşiv.zip", "klasörün içi: sütunla sıralanıyor (ada göre ilk)");
        w.SiralamaSec(Siralama.Boyut);
        await Bitsin(w);
        await Task.Delay(150);

        // Çift tık: klasörde içine girer, dosyada açar.
        var projeSira = Array.IndexOf(Adlar(w), "radeneme Proje");
        var ciftTik = CiftTik(w, projeSira);
        await Bitsin(w);
        await Task.Delay(150);
        r.Dogru(ciftTik && AyniYol(w.IcKlasor, Path.Combine(klasor, "radeneme Proje")) && string.Join("|", Adlar(w)) == "Relios" && gezAcilan.Count == 0,
            "çift tık: klasörün içine giriyor (" + (ciftTik ? w.YolMetni + ": " + string.Join("|", Adlar(w)) : "satır oluşmadı") + ")");
        r.Esit(w.SonucMetni, "1 öğe · toplam " + Bicim.Boyut(650_000), "klasörün içi: alt klasörde toplam");

        // Üst klasör: bir üste çıkar, çıkılan klasör seçili gelir.
        w.UstKlasor();
        await Bitsin(w);
        await Task.Delay(150);
        r.Dogru(AyniYol(w.IcKlasor, klasor) && w.Liste.SelectedItem is SonucSatiri { Ad: "radeneme Proje" } && w.Sonuclar.Count == 7,
            "üst klasör: bir üste çıkıldı, çıkılan klasör seçili (" + w.YolMetni + "; seçili " + ((w.Liste.SelectedItem as SonucSatiri)?.Ad ?? "yok") + ")");
        ciftTik = CiftTik(w, 0);
        await Task.Delay(100);
        r.Dogru(ciftTik && string.Join("|", gezAcilan) == "radeneme Tatil 2024.mp4" && AyniYol(w.IcKlasor, klasor),
            "çift tık: dosyayı açıyor, klasör değişmiyor (" + string.Join("|", gezAcilan) + ")");
        gezAcilan.Clear();

        // Klasörün içinde süzme: alt klasörlerdekiler de; klasöre girince süzgeç temizlenir.
        await YazAsync(w, "radeneme");
        r.Dogru(w.Sonuclar.Count == dosyaSayisi + 1 && Adlar(w).FirstOrDefault() == "radeneme Tatil 2024.mp4" && w.SonucMetni == Bicim.Sayi(dosyaSayisi + 1) + " öğe",
            "klasörün içinde süzme: alt klasördeki dosya da bulunuyor (" + w.SonucMetni + ")");
        await YazAsync(w, "radeneme yokboyle" + ek);
        r.Esit(w.BosMetni, "Bu klasörde uyan öğe yok.", "klasörün içinde süzme: uyan yoksa yazısı");
        w.IcineGir(Path.Combine(klasor, "radeneme Proje", "Relios"));
        await Bitsin(w);
        r.Dogru(w.AramaKutusu.Text.Length == 0 && string.Join("|", Adlar(w)) == "radeneme kırp aracı.exe", "klasöre girince süzgeç temizleniyor (" + string.Join("|", Adlar(w)) + ")");
        w.UstKlasor();
        await Bitsin(w);
        w.UstKlasor();
        await Bitsin(w);
        w.UstKlasor();
        await Bitsin(w);
        await Task.Delay(150);
        r.Dogru(AyniYol(w.IcKlasor, belgeler) && w.Liste.SelectedItem is SonucSatiri sb && AyniYol(sb.Yol, klasor),
            "üst klasör: üç kez yukarı, Belgeler klasöründe; çıkılan klasör seçili (" + w.YolMetni + ")");

        // Sistem öğeleri klasörün içinde: öntanımlı gösterilir; gizlenince sayısı ve kapladığı yer düğmede yazar, toplam ona göre azalır.
        w.IcineGir(ekKlasor);
        await Bitsin(w);
        r.Dogru(w.Sonuclar.Count == 7 && Adlar(w).Contains("ragizli dosya.bin") && w.SonucMetni == "7 öğe · toplam " + Bicim.Boyut(11_001_237) &&
                w.SistemMetni == "sistem dosyaları gösteriliyor · gizle",
            "klasörün içi: gizli dosya öntanımlı listede (" + w.SonucMetni + "; \"" + w.SistemMetni + "\")");
        // Düğmeye ilk kez (hiç seçim yapılmamışken) tıklanır: bu görünümün öntanımlısı "gösteriliyor" olduğu için gizler. Gizli işaretli
        // dosya da, noktayla başlayan klasörün kendisi de gizlenir (1.2.0'da böyle klasörün içi gizleniyor, satırı listede kalıyordu).
        var ilkTik = Tikla(w.SistemDugmesi);
        await Bitsin(w);
        r.Dogru(ilkTik && w.Sonuclar.Count == 5 && !Adlar(w).Contains("ragizli dosya.bin") && !Adlar(w).Contains(".gizli") && Adlar(w).FirstOrDefault() == "a" &&
                w.SonucMetni == "5 öğe · toplam " + Bicim.Boyut(9_001_236) + " · gizlenenlerle " + Bicim.Boyut(11_001_237),
            "klasörün içi: düğmeye tıklanıp sistem dosyaları gizlenince gizli dosya ve noktalı klasör listede yok, toplam azaldı, gizlenenlerle toplam da yazıyor (klasörün dışarıdan görünen boyutu) (" + w.SonucMetni + ")");
        r.Esit(w.SistemMetni, "2 sistem öğesi gizli (" + Bicim.Boyut(2_000_001) + ") · göster", "klasörün içi: gizlenen öğe sayısı ve kapladığı yer düğmede");
        await YazAsync(w, "ra");
        r.Dogru(w.Sonuclar.Count == 6 && w.SistemMetni == "2 sistem öğesi gizli · göster",
            "klasörün içinde süzme: gizlenenler sayılıyor (" + Bicim.Sayi(w.Sonuclar.Count) + " öğe; \"" + w.SistemMetni + "\")");
        // Bir sistem klasörünün içine girilince (burada noktalı klasör) içindekiler gizlenmez: oraya kullanıcı kendisi girdi.
        w.IcineGir(Path.Combine(ekKlasor, ".gizli"));
        await Bitsin(w);
        r.Dogru(string.Join("|", Adlar(w)) == "rasistem dosya.txt" && w.SistemMetni == "",
            "klasörün içi: sistem klasörüne girilince içindekiler gösteriliyor (" + string.Join("|", Adlar(w)) + "; düğme \"" + w.SistemMetni + "\")");
        // Dosyalar görünümünde de aynı düğme: gizliyken sistem dosyası çıkmaz, sayısı yazar.
        w.BoyutTuruSec(false);
        await Bitsin(w);
        await YazAsync(w, "rasistem");
        r.Dogru(w.Sonuclar.Count == 0 && w.SistemMetni == "1 sistem dosyası gizli · göster" && w.BosMetni.Contains("1 sistem dosyası gizli"),
            "yer kaplayanlar (dosyalar): sistem dosyaları gizlenince ayrılıyor (\"" + w.SistemMetni + "\")");
        // Seçim yalnızca kendi görünümünde geçerli (1.2.2; önceden bütün görünümlere geçiyordu): burada "göster" denince son değişenler
        // kendi öntanımlısında (gizli) kalır; orada ayrıca seçilir; yer kaplayanlara dönünce oradaki seçim duruyor.
        w.SistemDosyalari(true);
        await Bitsin(w);
        r.Esit(string.Join("|", Adlar(w)), "rasistem dosya.txt", "yer kaplayanlar (dosyalar): istenince gösteriliyor");
        w.GorunumDugmesi(Gorunum.SonDegisenler);
        await Bitsin(w);
        r.Dogru(w.Sonuclar.Count == 0 && w.SistemMetni == "1 sistem dosyası gizli · göster",
            "sistem: seçim yalnızca kendi görünümünde geçerli (yer kaplayanlarda gösterilen, son değişenlerde öntanımlısı gibi gizli: \"" + w.SistemMetni + "\")");
        var sdTik = Tikla(w.SistemDugmesi);
        await Bitsin(w);
        r.Dogru(sdTik && string.Join("|", Adlar(w)) == "rasistem dosya.txt" && w.SistemMetni == "sistem dosyaları gösteriliyor · gizle",
            "son değişenler: düğmeye tıklayınca gösteriliyor (" + string.Join("|", Adlar(w)) + ")");
        w.SistemDosyalari(false);
        await Bitsin(w);
        r.Dogru(w.Sonuclar.Count == 0 && w.SistemMetni == "1 sistem dosyası gizli · göster", "son değişenler: yeniden gizlenince çıkmıyor (\"" + w.SistemMetni + "\")");
        w.GorunumDugmesi(Gorunum.YerKaplayanlar);
        await Bitsin(w);
        r.Dogru(string.Join("|", Adlar(w)) == "rasistem dosya.txt" && w.SistemMetni == "sistem dosyaları gösteriliyor · gizle",
            "sistem: son değişenlerde gizlemek yer kaplayanlardaki seçimi değiştirmiyor (" + string.Join("|", Adlar(w)) + "; \"" + w.SistemMetni + "\")");
        // Sonraki denetimler yer kaplayanlarda sistem dosyaları gizliyken yazıldı.
        w.SistemDosyalari(false);
        await Bitsin(w);

        // İçindeyken silinen klasör: "artık yok" yazar, üst klasöre dönülebilir.
        var silinecek = Path.Combine(ekKlasor, "rasilinecek klasör");
        Directory.CreateDirectory(silinecek);
        File.WriteAllBytes(Path.Combine(silinecek, "rasilinecek veri.bin"), new byte[4_000]);
        w.GorunumDugmesi(Gorunum.YerKaplayanlar);
        await Bitsin(w);
        w.BoyutTuruSec(true);
        await Bitsin(w);
        var dizindeVar = await Bekle(() => m.Dizin.Bul(Path.Combine(silinecek, "rasilinecek veri.bin")) >= 0, 30000);
        w.IcineGir(silinecek);
        await Bitsin(w);
        r.Dogru(dizindeVar && string.Join("|", Adlar(w)) == "rasilinecek veri.bin", "klasörün içi: açıkken oluşturulan klasöre giriliyor (" + string.Join("|", Adlar(w)) + ")");
        Directory.Delete(silinecek, true);
        r.Dogru(await Bekle(() => w.BosMetni.StartsWith("Bu klasör artık yok", StringComparison.Ordinal), 30000),
            "klasörün içi: içindeyken silinen klasör için \"artık yok\" yazısı (" + w.BosMetni.Replace("\n", " ") + ")");
        w.UstKlasor();
        await Bitsin(w);
        r.Dogru(AyniYol(w.IcKlasor, ekKlasor) && w.Sonuclar.Count == 5, "üst klasör: silinen klasörden üstüne dönülüyor (" + w.YolMetni + ", " + Bicim.Sayi(w.Sonuclar.Count) + " öğe)");
        await Bolum(r, "klasörlerde gezme (ek)", () => GezinmeEk(r, w, m, uc, disk, klasor, toplam, ekKlasor, ekran));
        w.Acici = Kabuk.Ac;
        w.BoyutTuruSec(false);
        await Bitsin(w);
        r.Esit(w.YolMetni, "", "yer kaplayanlar (dosyalar): klasör yolu satırı gizlendi");

        // Sistem dosyaları: aramada ayrılır, sayısı yazılır; istenince gösterilir.
        w.GorunumDugmesi(Gorunum.Ara);
        await Bitsin(w);
        await YazAsync(w, "rasistem");
        r.Dogru(w.Sonuclar.Count == 0 && w.SistemMetni == "1 sistem dosyası gizli · göster", "sistem: noktalı klasördeki dosya ayrıldı (" + w.SistemMetni + ")");
        r.Dogru(w.BosMetni.Contains("1 sistem dosyası gizli"), "sistem: sonuç yokken neden yazıyor (" + w.BosMetni.Replace("\n", " ") + ")");
        w.SistemDosyalari(true);
        await Bitsin(w);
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

            // Seçili satır varken liste yenilenince (canlı yenileme, sıralama) yalnızca görünen satırlar oluşturulur. (Liste kutusu, yenilenen
            // listede eski seçimi ararken bütün satırları tek tek ister: önlem olmadan ne olduğunu aşağıdaki yoklama yazar.)
            w.Liste.SelectedIndex = 0;
            var seciliOge = (w.Liste.SelectedItem as SonucSatiri)?.No ?? -1;
            var onceSatir = w.Sonuclar.OlusturulanSatir;
            w.Ara(canli: true);
            await Bitsin(w);
            w.Liste.UpdateLayout();
            await Task.Delay(120);
            var canliSatir = w.Sonuclar.OlusturulanSatir - onceSatir;
            var ayniOge = (w.Liste.SelectedItem as SonucSatiri)?.No == seciliOge && seciliOge >= 0;
            onceSatir = w.Sonuclar.OlusturulanSatir;
            w.SiralamaSec(Siralama.Boyut);
            await Bitsin(w);
            w.Liste.UpdateLayout();
            await Task.Delay(120);
            var siraSatir = w.Sonuclar.OlusturulanSatir - onceSatir;
            r.Dogru(canliSatir < 3000 && siraSatir < 3000 && ayniOge,
                "liste: seçili satır varken yenilenince yalnızca görünen satırlar oluşturuluyor (canlı yenilemede " + Bicim.Sayi(canliSatir) + ", sıralama değişince " + Bicim.Sayi(siraSatir) +
                " satır; " + Bicim.Sayi(w.Sonuclar.Count) + " sonuç; seçim " + (ayniOge ? "aynı öğede" : "KAYDI") + ")");
            w.Liste.SelectedIndex = 0;
            w.Liste.UpdateLayout();
            onceSatir = w.Sonuclar.OlusturulanSatir;
            var yoklamaSaati = Stopwatch.StartNew();
            w.Sonuclar.Ayarla(w.Sonuclar.Dizin, w.Sonuclar.Sonuclar);
            w.Liste.UpdateLayout();
            var seciliyken = (w.Sonuclar.OlusturulanSatir - onceSatir, yoklamaSaati.ElapsedMilliseconds);
            w.Liste.SelectedIndex = -1;
            w.Liste.UpdateLayout();
            onceSatir = w.Sonuclar.OlusturulanSatir;
            yoklamaSaati.Restart();
            w.Sonuclar.Ayarla(w.Sonuclar.Dizin, w.Sonuclar.Sonuclar);
            w.Liste.UpdateLayout();
            r.Yaz("Yoklama (önlem olmadan: seçili satır varken liste doğrudan yenilenir, 1.2.0'daki gibi): " + Bicim.Sayi(seciliyken.Item1) + " satır oluşturuldu, pencere " +
                  seciliyken.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms bekledi; seçim yokken: " + Bicim.Sayi(w.Sonuclar.OlusturulanSatir - onceSatir) + " satır, " +
                  yoklamaSaati.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms (" + Bicim.Sayi(w.Sonuclar.Count) + " sonuç)");
            w.SiralamaSec(Siralama.Ad);
            await Bitsin(w);
        }
        else
        {
            r.Atlandi("liste kaydırma ve yenileme denetimleri: yalnızca " + Bicim.Sayi(w.Sonuclar.Count) + " sonuç (\".dll\")");
        }

        w.SistemDosyalari(false);
        await Bitsin(w);

        // Tarih ve boyut seçenekleri.
        await YazAsync(w, "raeski");
        r.Esit(string.Join("|", Adlar(w)), "raeski eski.txt|raeski yeni.txt", "tarih: her zaman");
        // Beklenen, dosyanın tarihinden (koşu gece yarısını geçtiyse "bugün" boş olmalı).
        var yeniTarih = File.GetLastWriteTime(Path.Combine(ekKlasor, "raeski yeni.txt"));
        w.TarihSec(1);
        await Bitsin(w);
        r.Esit(string.Join("|", Adlar(w)), yeniTarih.Date == DateTime.Today ? "raeski yeni.txt" : "", "tarih: bugün");
        Resim(r, w, ekran, "10-tarih-boyut");
        w.TarihSec(4);
        await Bitsin(w);
        r.Esit(string.Join("|", Adlar(w)), yeniTarih.Year == DateTime.Today.Year ? "raeski yeni.txt" : "", "tarih: bu yıl");
        w.TarihSec(0);
        await YazAsync(w, "radeneme");
        w.BoyutSiniriSec(1);
        await Bitsin(w);
        r.Esit(string.Join("|", Adlar(w)), "radeneme Tatil 2024.mp4", "boyut: 100 MB'tan büyük (klasör yok)");
        await YazAsync(w, "");
        r.Dogru(w.Sonuclar.Count > 0 && Adlar(w).Contains("radeneme Tatil 2024.mp4"), "boyut: boş aramayla 100 MB'tan büyükler (" + w.SonucMetni + ")");
        w.BoyutSiniriSec(0);
        await Bitsin(w);
        r.Dogru(w.BosMetni.StartsWith("Aramak için yazmaya başla", StringComparison.Ordinal), "seçenekler kalkınca boş arama yazısı");

        // Kopyalar: aynı ad ve boyuttaki dosyalar; seçilen grubun içerikleri karşılaştırılır.
        w.GorunumDugmesi(Gorunum.Kopyalar);
        await Bitsin(w);
        await YazAsync(w, "rakopya");
        r.Esit(string.Join("|", Adlar(w)), "rakopya ortak.bin|rakopya ortak.bin|rakopya ortak.bin", "kopyalar: aynı ad ve boyuttaki üç dosya (" + w.SonucMetni + ")");
        r.Dogru(w.SonucMetni.StartsWith("1 kopya grubu · fazladan ", StringComparison.Ordinal), "kopyalar: özet (" + w.SonucMetni + ")");
        // Canlı yenileme sürerken seçilen satır, yenileme bitince de seçili kalır (eskiden seçim siliniyordu); karşılaştırma yarıda bırakılmaz.
        // (Üç satırın adı aynı: seçimin aynı DOSYADA kaldığına yoluyla bakılır; ikinci satır seçilir.)
        w.Ara(canli: true);
        w.Liste.SelectedIndex = 1;
        var kopyaSecilen = (w.Liste.SelectedItem as SonucSatiri)?.Yol;
        await Bitsin(w);
        await Task.Delay(100);
        r.Dogru(kopyaSecilen is not null && w.Liste.SelectedIndex == 1 && w.Liste.SelectedItem is SonucSatiri ks1 && ks1.Yol == kopyaSecilen,
            "kopyalar: yenileme sürerken yapılan seçim korunuyor (aynı dosya: " + (kopyaSecilen ?? "seçilemedi") + ")");
        w.Ara(canli: true);
        await Bitsin(w);
        await w.KopyaKarsilastirma;
        r.Dogru(await Bekle(() => w.KopyaMetni.EndsWith("içerikleri farklı (aynı olanlar: 2 dosya).", StringComparison.Ordinal), 30000),
            "kopyalar: içerik karşılaştırması (" + w.KopyaMetni + ")");
        // 13 (1.2.2): hangi dosyaların aynı olduğu satırlarda yazar (a ve b aynı, c farklı).
        string KopyaNotlari() => string.Join("|", Enumerable.Range(0, w.Sonuclar.Count).Select(i => w.Sonuclar.Satir(i)).Select(s => Path.GetFileName(Path.GetDirectoryName(s.Yol)) + ":" + s.NotMetni));
        await Bekle(() => KopyaNotlari() == "a:aynı içerik|b:aynı içerik|c:farklı içerik", 5000);
        r.Esit(KopyaNotlari(), "a:aynı içerik|b:aynı içerik|c:farklı içerik", "kopyalar: karşılaştırma sonucu satırlarda (hangileri aynı)");
        Resim(r, w, ekran, "11-kopyalar");

        // Kopyalarda sistem dosyaları: gizliyken, kopyalardan biri sistem yerindeyse (noktalı klasör) grup oluşmaz; düğme sayı yazmadan
        // "gizli" der. Düğmeye tıklanınca grup gelir, içerikleri karşılaştırılır.
        await YazAsync(w, "\"rauc çift\"");
        r.Dogru(w.Sonuclar.Count == 0 && w.BosMetni == "Aynı ad ve boyutta dosya yok." && w.SistemMetni == "sistem dosyaları gizli · göster",
            "kopyalar, sistem dosyaları gizli: kopyası yalnızca sistem yerinde olan dosya grup oluşturmuyor, düğme var (" + w.BosMetni + "; \"" + w.SistemMetni + "\")");
        var kopyaTik = Tikla(w.SistemDugmesi);
        await Bitsin(w);
        w.Liste.SelectedIndex = 0;
        var ayniIcerik = await Bekle(() => w.KopyaMetni.EndsWith("içerikleri aynı.", StringComparison.Ordinal), 30000);
        r.Dogru(kopyaTik && w.Sonuclar.Count == 2 && w.SistemMetni == SistemGosteriliyor && w.SonucMetni == "1 kopya grubu · fazladan " + Bicim.Boyut(4321) && ayniIcerik,
            "kopyalar: düğmeye tıklanınca sistem yerindeki kopya da geliyor, içerikleri karşılaştırılıyor (" + w.SonucMetni + "; " + w.KopyaMetni + ")");
        kopyaTik = Tikla(w.SistemDugmesi);
        await Bitsin(w);
        r.Dogru(kopyaTik && w.Sonuclar.Count == 0 && w.SistemMetni == "sistem dosyaları gizli · göster", "kopyalar: yeniden tıklanınca gizleniyor (\"" + w.SistemMetni + "\")");
        var kopyaSaat = Stopwatch.StartNew();
        await YazAsync(w, "");
        r.Dogru(w.SonucMetni.Contains("kopya grubu") || w.BosMetni == "Aynı ad ve boyutta dosya yok.",
            "kopyalar: bütün disk " + kopyaSaat.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms (" + w.SonucMetni + w.BosMetni + ")");

        // Canlı güncelleme: açıkken yeni dosya sonuçlara kendiliğinden gelir.
        w.GorunumDugmesi(Gorunum.Ara);
        await Bitsin(w);
        await YazAsync(w, "radeneme canlı");
        r.Esit(w.Sonuclar.Count, 0, "canlı: başta yok");
        // (Arkada denetim taraması sürüyorsa yazıya bir satır daha eklenir: başı aynı.)
        r.Dogru(w.BosMetni.StartsWith("Sonuç yok.\nYalnızca " + disk + " diski aranır (Windows'un kurulu olduğu disk).", StringComparison.Ordinal),
            "sonuç yok yazısı: yalnızca bu diskin arandığını da söylüyor (" + w.BosMetni.Replace("\n", " ") + ")");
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
        await Bitsin(w);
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
        await Bitsin(w);
        await Task.Delay(200);
        r.Dogru(acilan.Count == 0 && string.Join("|", gosterilen) == (odakVar ? "radeneme arşiv.zip" : ""),
            "yazıp hemen Ctrl + Enter: yeni sonuçların ilki klasöründe gösterildi (" + string.Join("|", gosterilen) + (odakVar ? "" : "; odak yok: atlandı") + ")");
        gosterilen.Clear();

        // Enter'dan sonra yazmaya devam edilirse Enter unutulur: sonradan gelen sonuçlardan hiçbiri kendiliğinden açılmaz.
        w.AramaKutusu.Text = "radeneme rapor";
        w.EnterBas(false);
        w.AramaKutusu.Text = "radeneme ses";
        await Task.Delay(600);
        await Bitsin(w);
        await Task.Delay(200);
        r.Dogru(acilan.Count == 0 && gosterilen.Count == 0 && string.Join("|", Adlar(w)) == "radeneme ses kaydı.wav",
            "Enter'dan sonra yazı değişince hiçbir şey açılmıyor (" + string.Join("|", acilan) + "; sonuç: " + string.Join("|", Adlar(w)) + ")");
        // Sonuçlar geldikten sonraki Enter her zamanki gibi.
        w.Liste.SelectedIndex = 0;
        w.EnterBas(false);
        r.Esit(string.Join("|", acilan), "radeneme ses kaydı.wav", "sonuçlar geldikten sonra Enter seçili satırı açıyor");
        acilan.Clear();
        await Bolum(r, "bekleyen Enter, yinelenen tuş, yavaş arama", () => EnterVeTusEk(r, w, m, klasor, odakVar, acilan, gosterilen));
        r.Dogru(await Bekle(() => m.Dizin.Ara(new Sorgu("\"rauc yavaş\""), CancellationToken.None).Length == 0 && m.Dizin.Ara(new Sorgu("\"rauc canlı\""), CancellationToken.None).Length == 0, 30000),
            "denemelerde oluşturulup silinen dosyalar dizinden de çıktı");
        acilan.Clear();
        gosterilen.Clear();

        // Klavye odağı: liste yenilenince (canlı yenileme, sıralama) satırlar yeniden oluşur; odak eski satırla birlikte gitmemeli.
        await YazAsync(w, "radeneme");
        if (!odakVar)
        {
            r.Atlandi("klavye odağı denetimleri: pencere klavye odağını alamıyor");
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
            await Bitsin(w);
            await Task.Delay(150);
            r.Dogru(w.Liste.SelectedIndex == 2 && (w.Liste.SelectedItem as SonucSatiri)?.Ad == seciliAd && OdakliSatir(w) == 2,
                "odak: canlı yenilemeden sonra klavye odağı seçili satırda (seçili " + w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture) + ", odak " + OdakYeri(w) + ")");
            Tus(w, Key.Down);
            await Task.Delay(100);
            r.Dogru(w.Liste.SelectedIndex == 3 && OdakliSatir(w) == 3, "odak: canlı yenilemeden sonra ok tuşu gezinmeyi sürdürüyor (seçili " +
                                                                           w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture) + ", odak " + OdakYeri(w) + ")");

            // İşlem düğmesine fareyle basınca klavye odağı listede kalır (eskiden düğmeye geçiyor, ok tuşları gezinmiyordu).
            // Yoklama: aynı düğme odak alabilir yapılırsa odak gerçekten düğmeye geçiyor mu (denetimin bunu yakalayabildiğini gösterir).
            // Düğmelerin hiçbiri klavye odağını almaz (programın kendi ayarı: denetim değiştirmeden önce bakılır).
            var odakAlan = new (string Ad, ButtonBase Dugme)[]
                {
                    ("Aç", w.AcDugmesi), ("Klasörünü aç", w.KlasorDugmesi), ("Üst klasör", w.UstDugmesi), ("sistem dosyaları", w.SistemDugmesi),
                    ("Ad", w.SiralamaDugmesi(Siralama.Ad)), ("Klasör", w.SiralamaDugmesi(Siralama.Klasor)), ("Boyut", w.SiralamaDugmesi(Siralama.Boyut)),
                    ("Değiştirilme", w.SiralamaDugmesi(Siralama.Tarih)), ("Dosyalar", w.BoyutTuruDugmesi(false)), ("Klasörler", w.BoyutTuruDugmesi(true)),
                    ("Ara", w.GorunumDugmesiNesnesi(Gorunum.Ara)), ("Kopyalar", w.GorunumDugmesiNesnesi(Gorunum.Kopyalar)),
                }.Where(x => x.Dugme.Focusable).Select(x => x.Ad).ToArray();
            r.Dogru(odakAlan.Length == 0, "odak: pencerenin düğmeleri klavye odağını almıyor" + (odakAlan.Length == 0 ? "" : " (alan: " + string.Join(", ", odakAlan) + ")"));
            var dugme = w.KlasorDugmesi;
            var odakAlmiyordu = !dugme.Focusable;
            dugme.Focusable = true;
            FareBas(dugme);
            var yoklama = dugme.IsKeyboardFocused;
            dugme.Focusable = !odakAlmiyordu;
            (w.Liste.ItemContainerGenerator.ContainerFromIndex(3) as ListBoxItem)?.Focus();
            var once = OdakliSatir(w);
            FareBas(dugme);
            await Task.Delay(100);
            r.Dogru(once == 3 && OdakliSatir(w) == 3 && odakAlmiyordu,
                "odak: \"Klasörünü aç\" düğmesine basınca klavye odağı listede kalıyor (odak " + OdakYeri(w) + "; yoklama: odak alabilen düğmede odak düğmeye " +
                (yoklama ? "geçiyor" : "geçmedi") + ")");
            Tus(w, Key.Down);
            await Task.Delay(100);
            r.Dogru(w.Liste.SelectedIndex == 4 && OdakliSatir(w) == 4, "odak: düğmeye bastıktan sonra ok tuşu gezinmeyi sürdürüyor (seçili " +
                                                                           w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture) + ")");

            // Sıralama değişince (yeni liste, seçim kalkar) odak yine listede; ilk ok tuşu ilk satıra girer.
            w.SiralamaSec(Siralama.Boyut);
            await Bitsin(w);
            await Task.Delay(150);
            var siralamaOdak = OdakYeri(w);
            r.Dogru(w.Liste.IsKeyboardFocusWithin && w.Liste.SelectedIndex < 0, "odak: sıralama değişince klavye odağı listede kalıyor (odak " + siralamaOdak + ")");
            Tus(w, Key.Down);
            await Task.Delay(100);
            r.Dogru(w.Liste.SelectedIndex == 0 && OdakliSatir(w) == 0, "odak: sıralama değiştikten sonra aşağı ok ilk satıra giriyor (odak " + OdakYeri(w) + ")");
            w.SiralamaSec(Siralama.Ad);
            await Bitsin(w);

            // Sonuç kalmayınca (satırlar gider) odak arama kutusuna döner: yazmaya devam edilebilir.
            Tus(w, Key.Down);
            await Task.Delay(100);
            var satirda = OdakliSatir(w) >= 0;
            await YazAsync(w, "radeneme yokboyle" + ek);
            r.Dogru(satirda && w.Sonuclar.Count == 0 && w.AramaKutusu.IsKeyboardFocused, "odak: sonuç kalmayınca klavye odağı arama kutusuna dönüyor (odak " + OdakYeri(w) + ")");
        }

        // Klasörlerde gezme, klavyeyle (tuş olayları benzetilir): Enter içine girer, Backspace ve Alt + ↑ üst klasöre çıkar.
        w.GorunumDugmesi(Gorunum.YerKaplayanlar);
        await Bitsin(w);
        w.BoyutTuruSec(true);
        await Bitsin(w);
        w.IcineGir(klasor);
        await Bitsin(w);
        await Task.Delay(150);
        acilan.Clear();
        if (!odakVar)
        {
            r.Atlandi("klasörlerde klavyeyle gezme denetimleri: pencere klavye odağını alamıyor");
        }
        else
        {
            // Arama kutusundan Enter: ilk satır dosyaysa yalnızca seçilir (kendiliğinden açılmaz); ikinci Enter açar.
            w.AramaKutusu.Focus();
            var secimYok = w.Liste.SelectedIndex < 0;
            Tus(w, Key.Enter);
            await Task.Delay(100);
            r.Dogru(secimYok && w.Liste.SelectedIndex == 0 && acilan.Count == 0,
                "klavye: klasörde arama kutusundan Enter ilk satırdaki dosyayı yalnızca seçiyor, açmıyor (seçili " +
                w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture) + "; açılan: " + string.Join("|", acilan) + ")");
            Tus(w, Key.Enter);
            await Task.Delay(100);
            r.Esit(string.Join("|", acilan), "radeneme Tatil 2024.mp4", "klavye: ikinci Enter seçili dosyayı açıyor");
            acilan.Clear();

            // Ok tuşlarıyla klasöre gidip Enter: içine girer, odak listede kalır. İlk aşağı ok odağı seçili (ilk) satıra verir.
            for (var k = 0; k < 5; k++)
            {
                Tus(w, Key.Down);
            }

            await Task.Delay(100);
            var klasorde = w.Liste.SelectedItem is SonucSatiri { Ad: "radeneme Proje" } && OdakliSatir(w) == 4;
            var onceki = ((w.Liste.SelectedItem as SonucSatiri)?.Ad ?? "seçim yok") + ", odak " + OdakYeri(w);
            Tus(w, Key.Enter);
            await Bitsin(w);
            await Task.Delay(150);
            r.Dogru(klasorde && AyniYol(w.IcKlasor, Path.Combine(klasor, "radeneme Proje")) && string.Join("|", Adlar(w)) == "Relios" && acilan.Count == 0 &&
                    w.Liste.IsKeyboardFocusWithin,
                "klavye: Enter seçili klasörün içine giriyor, odak listede kalıyor (önce: " + onceki + "; şimdi: " + w.YolMetni + ", odak " + OdakYeri(w) + ")");
            Tus(w, Key.Back);
            await Bitsin(w);
            await Task.Delay(150);
            r.Dogru(AyniYol(w.IcKlasor, klasor) && w.Liste.SelectedItem is SonucSatiri { Ad: "radeneme Proje" } && OdakliSatir(w) == 4,
                "klavye: liste seçiliyken Backspace üst klasöre çıkıyor; çıkılan klasör seçili ve odakta (" + w.YolMetni + "; odak " + OdakYeri(w) + ")");
            Tus(w, Key.Down);
            await Task.Delay(100);
            r.Dogru(w.Liste.SelectedIndex == 5 && OdakliSatir(w) == 5, "klavye: üst klasöre çıktıktan sonra ok tuşu gezinmeyi sürdürüyor (seçili " +
                                                                           w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture) + ", odak " + OdakYeri(w) + ")");

            // Arama kutusuna yazılıp silindiyse (süzgeci silerken kutu boşaldı) Backspace klasörü değiştirmez; Alt + ↑ arama kutusundan da üst
            // klasöre çıkar. (Kutuya yazılmadıysa boş kutuda Backspace de üst klasöre çıkar: 1.2.2, aşağıdaki "Backspace boş kutuda" denetimi.)
            w.AramaKutusu.Focus();
            w.AramaKutusu.Text = "x";
            w.AramaKutusu.Text = "";
            await Bitsin(w);
            Tus(w, Key.Back);
            await Task.Delay(100);
            r.Dogru(AyniYol(w.IcKlasor, klasor), "klavye: süzgeci silerken boşalan arama kutusunda Backspace klasörü değiştirmiyor (" + w.YolMetni + ")");
            if (AltTus(w, Key.Up))
            {
                await Bitsin(w);
                await Task.Delay(150);
                r.Dogru(AyniYol(w.IcKlasor, belgeler) && w.Liste.SelectedItem is SonucSatiri sa && AyniYol(sa.Yol, klasor),
                    "klavye: Alt + ↑ arama kutusundan üst klasöre çıkıyor; çıkılan klasör seçili (" + w.YolMetni + ")");
            }
            else
            {
                r.Atlandi("Alt + ↑ denetimi (benzetim): tuş olayı Alt ile basılmış gibi işaretlenemedi");
            }

            // Yazılı süzgeç varken liste seçiliyken Backspace, yazmak gibi son harfi siler: klasör değişmez, süzgeç birden kaybolmaz.
            w.IcineGir(klasor);
            await Bitsin(w);
            await YazAsync(w, "radeneme f");
            w.AramaKutusu.Focus();
            Tus(w, Key.Down);
            await Task.Delay(100);
            var satirdaydi = OdakliSatir(w) == 0;
            Tus(w, Key.Back);
            await Task.Delay(400);
            await Bitsin(w);
            r.Dogru(satirdaydi && w.AramaKutusu.Text == "radeneme " && AyniYol(w.IcKlasor, klasor) && w.AramaKutusu.IsKeyboardFocused && w.Sonuclar.Count == dosyaSayisi + 1,
                "klavye: süzgeç yazılıyken listede Backspace son harfi siliyor, klasör değişmiyor (\"" + w.AramaKutusu.Text + "\"; odak " + OdakYeri(w) + "; " +
                Bicim.Sayi(w.Sonuclar.Count) + " öğe)");

            // Boş klasör: Enter ile girilince odak listede kalır, Backspace geri çıkarır (odak arama kutusuna giderse Backspace bir şey yapmaz).
            var bosKlasor = Path.Combine(ekKlasor, "rabos klasör");
            Directory.CreateDirectory(bosKlasor);
            var bosVar = await Bekle(() => m.Dizin.Bul(bosKlasor) >= 0, 30000);
            w.IcineGir(ekKlasor);
            await Bitsin(w);
            await Task.Delay(150);
            var bosSira = Array.IndexOf(Adlar(w), "rabos klasör");
            if (bosSira >= 0)
            {
                w.Liste.SelectedIndex = bosSira;
                w.Liste.ScrollIntoView(w.Liste.SelectedItem);
                w.Liste.UpdateLayout();
                (w.Liste.ItemContainerGenerator.ContainerFromIndex(bosSira) as ListBoxItem)?.Focus();
            }

            var bosOdakta = bosSira >= 0 && OdakliSatir(w) == bosSira;
            Tus(w, Key.Enter);
            await Bitsin(w);
            await Task.Delay(150);
            var bosYazi = w.BosMetni;
            var bosOdak = OdakYeri(w);
            var bosIci = AyniYol(w.IcKlasor, bosKlasor);
            Tus(w, Key.Back);
            await Bitsin(w);
            await Task.Delay(150);
            r.Dogru(bosVar && bosOdakta && bosIci && bosYazi == "Bu klasör boş." && bosOdak == "listenin kendisinde" && AyniYol(w.IcKlasor, ekKlasor) &&
                    w.Liste.SelectedItem is SonucSatiri { Ad: "rabos klasör" },
                "klavye: boş klasöre girilince odak listede kalıyor, Backspace geri çıkarıyor (yazı: " + bosYazi + "; odak " + bosOdak + "; şimdi " + w.YolMetni + ")");

            // Gerçek klavye olayları (Windows'un giriş kuyruğuna verilir; yukarıdakiler pencereye doğrudan verilen benzetilmiş olaylardı).
            // Önce olayların bu pencereye ulaştığı sınanır (gerçek ↓); ulaşmıyorsa atlanır.
            var hwnd = new System.Windows.Interop.WindowInteropHelper(w).Handle;
            w.Activate();
            SetForegroundWindow(hwnd);
            await Task.Delay(250);
            var onde = GetForegroundWindow() == hwnd;
            w.IcineGir(Path.Combine(klasor, "radeneme Proje"));
            await Bitsin(w);
            w.AramaKutusu.Focus();
            await Task.Delay(100);
            if (onde)
            {
                GercekTus(TusAsagi, true);
                GercekTus(TusAsagi, false);
                await Task.Delay(300);
            }

            if (!onde || w.Liste.SelectedIndex != 0 || OdakliSatir(w) != 0)
            {
                r.Atlandi("gerçek klavye olayı denetimleri: " + (onde ? "gerçek ↓ pencereye ulaşmadı (seçili " + w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture) +
                                                                      ", odak " + OdakYeri(w) + ")" : "pencere öne alınamadı"));
            }
            else
            {
                GercekTus(TusGeri, true);
                GercekTus(TusGeri, false);
                await Task.Delay(400);
                await Bitsin(w);
                r.Dogru(AyniYol(w.IcKlasor, klasor) && w.Liste.SelectedItem is SonucSatiri { Ad: "radeneme Proje" },
                    "gerçek klavye: ↓ listeye geçiyor, Backspace üst klasöre çıkıyor (" + w.YolMetni + ")");

                // Yoklama (bilgi): önlem kapalıyken, Alt ok tuşundan önce bırakılınca pencere Windows'un menü kipine giriyor mu.
                w.AramaKutusu.Focus();
                await Task.Delay(100);
                w.AltMenusuEngeli = false;
                var onlemsiz = await GercekAltYukari(w, hwnd, belgeler, onceAltBirakilir: true);
                w.AltMenusuEngeli = true;
                r.Yaz("Yoklama (önlem kapalı; gerçek Alt + ↑, önce Alt bırakılır): üst klasöre " + (onlemsiz.Cikti ? "çıkıldı" : "ÇIKILMADI (" + w.YolMetni + ")") +
                      "; ardından pencere menü kipinde: " + (onlemsiz.Menu ? "EVET (sonraki tuş sistem menüsüne giderdi)" : "hayır"));

                foreach (var onceAlt in new[] { true, false })
                {
                    w.IcineGir(klasor);
                    await Bitsin(w);
                    w.AramaKutusu.Focus();
                    await Task.Delay(100);
                    var sonuc = await GercekAltYukari(w, hwnd, belgeler, onceAlt);
                    // Ardından basılan tuş pencereye ulaşmalı (menüye gitmemeli): gerçek ↓ odağı seçili satıra (çıkılan klasöre) verir.
                    GercekTus(TusAsagi, true);
                    GercekTus(TusAsagi, false);
                    await Task.Delay(300);
                    r.Dogru(sonuc.Cikti && !sonuc.Menu && w.Liste.SelectedItem is SonucSatiri sg && AyniYol(sg.Yol, klasor) && OdakliSatir(w) == w.Liste.SelectedIndex,
                        "gerçek klavye: Alt + ↑ üst klasöre çıkıyor (" + (onceAlt ? "önce Alt" : "önce ok") + " bırakılır), pencere menü kipine girmiyor, sonraki tuş listeye ulaşıyor (" +
                        w.YolMetni + "; menü kipi: " + (sonuc.Menu ? "evet" : "hayır") + "; odak " + OdakYeri(w) + ")");
                }
            }
        }

        acilan.Clear();
        gosterilen.Clear();
        await Bolum(r, "gerçek fare ve klavye", () => GercekFareVeKlavye(r, w, m, uc, klasor, ekKlasor, acilan, gosterilen));
        acilan.Clear();
        w.BoyutTuruSec(false);
        await Bitsin(w);
        w.GorunumDugmesi(Gorunum.Ara);
        await Bitsin(w);
        await YazAsync(w, "");
        w.Acici = Kabuk.Ac;
        w.KlasordeGosterici = Kabuk.KlasordeGoster;
        await Bolum(r, "1.2.2: kullanıcı gözüyle bulunan kusurlar", () => Duzeltmeler122(r, w, m, klasor, uc, dort));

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
        // Kayıtlı dizinle açılışta "… ilk kez taranıyor" hiç yazmaz (1.2.0'da her açılışta, kayıt okunana kadar yazıyordu): pencerenin ortasındaki
        // ve sağ alttaki yazının her değişimi izlenir.
        var gorulen = new List<string>();
        var yaziTanimi = System.ComponentModel.DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        EventHandler bosDegisti = (_, _) => gorulen.Add(w2.BosYazisi.Text.Replace("\n", " "));
        EventHandler durumDegisti = (_, _) => gorulen.Add(w2.DizinYazisi.Text);
        yaziTanimi.AddValueChanged(w2.BosYazisi, bosDegisti);
        yaziTanimi.AddValueChanged(w2.DizinYazisi, durumDegisti);
        w2.Show();
        await Task.Delay(250);
        var acilisYazisi = w2.BosMetni + " / " + w2.DizinMetni;
        var acilis = Stopwatch.StartNew();
        _ = m2.Baslat(kayittanYukle: true, kaydet: false);
        r.Dogru(await Bekle(() => m2.Hazir, 60000), "kayıtlı dizin: " + acilis.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms'de aranabilir (" + Bicim.Sayi(m2.Dizin.Sayi) + " öğe)");
        var hazirYazisi = await Bekle(() => w2.BosMetni.StartsWith("Aramak için yazmaya başla", StringComparison.Ordinal), 5000);
        yaziTanimi.RemoveValueChanged(w2.BosYazisi, bosDegisti);
        yaziTanimi.RemoveValueChanged(w2.DizinYazisi, durumDegisti);
        var ilkTaramaYazisi = gorulen.Where(g => g.IndexOf("ilk kez taranıyor", StringComparison.Ordinal) >= 0 || g.IndexOf(" taranıyor… ", StringComparison.Ordinal) >= 0).ToArray();
        r.Dogru(acilisYazisi == "Dizin açılıyor… / Dizin açılıyor…" && hazirYazisi && ilkTaramaYazisi.Length == 0,
            "kayıtlı dizinle açılış: önce \"Dizin açılıyor…\", sonra arama yazısı; \"ilk kez taranıyor\" hiç yazmıyor (görülen yazılar: " +
            string.Join(" → ", gorulen.Where(g => g.Length > 0).Distinct()) + ")");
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

        // Yeni pencerede (hiç seçim yapılmamışken) sistem dosyaları düğmesi: arama görünümünün öntanımlısı "gizli" olduğu için ilk tık gösterir;
        // seçim yalnızca arama görünümünde geçerli (son değişenler kendi öntanımlısında, gizli kalır), aramaya dönünce duruyor.
        await YazAsync(w2, "rasistem");
        var yeniOnce = w2.Sonuclar.Count + " / " + w2.SistemMetni;
        var yeniTik = Tikla(w2.SistemDugmesi);
        await Bitsin(w2);
        var yeniSonra = string.Join("|", Adlar(w2)) + " / " + w2.SistemMetni;
        w2.GorunumDugmesi(Gorunum.SonDegisenler);
        await Bitsin(w2);
        var sdHali = w2.Sonuclar.Count + " / " + w2.SistemMetni;
        w2.GorunumDugmesi(Gorunum.Ara);
        await Bitsin(w2);
        r.Dogru(yeniTik && yeniOnce == "0 / 1 sistem dosyası gizli · göster" && yeniSonra == "rasistem dosya.txt / " + SistemGosteriliyor &&
                sdHali == "0 / 1 sistem dosyası gizli · göster" && string.Join("|", Adlar(w2)) == "rasistem dosya.txt" && w2.SistemMetni == SistemGosteriliyor,
            "yeni pencere: sistem dosyaları düğmesine ilk tık arama görünümünde gösteriyor; son değişenler gizli kalıyor, aramaya dönünce seçim duruyor (" + yeniOnce + " → " + yeniSonra +
            "; son değişenler: " + sdHali + ")");
        yeniTik = Tikla(w2.SistemDugmesi);
        await Bitsin(w2);
        r.Dogru(yeniTik && w2.Sonuclar.Count == 0 && w2.SistemMetni == "1 sistem dosyası gizli · göster", "yeni pencere: yeniden tıklanınca gizleniyor (\"" + w2.SistemMetni + "\")");

        // Klasörün içindeyken dizin yenisiyle değişir (F5: disk yeniden taranır; öğe numaraları değişir): pencere aynı klasörde kalır,
        // içindekiler ve seçim aynıdır.
        w2.GorunumDugmesi(Gorunum.YerKaplayanlar);
        await Bitsin(w2);
        // 4 (1.2.2): aramada sistem dosyaları gösterilip yeniden gizlendi; yer kaplayanlar kendi öntanımlısında (gösteriliyor) kalır.
        w2.BoyutTuruSec(true);
        await Bitsin(w2);
        await YazAsync(w2, "");
        r.Dogru(w2.SistemMetni == SistemGosteriliyor && !w2.SonucMetni.Contains("gizlenenlerle"),
            "sistem: aramada \"gizle\" denmesi yer kaplayanları değiştirmiyor (orada öntanımlısı gibi gösteriliyor; \"" + w2.SistemMetni + "\"; " + w2.SonucMetni + ")");
        w2.BoyutTuruSec(true);
        await Bitsin(w2);
        await YazAsync(w2, "");
        w2.IcineGir(klasor);
        await Bitsin(w2);
        await Task.Delay(150);
        var projeSatiri = Array.IndexOf(Adlar(w2), "radeneme Proje");
        w2.Liste.SelectedIndex = projeSatiri;
        var eskiDizin = m2.Dizin;
        var f5Once = w2.Sonuclar.Count + " / " + w2.SonucMetni;
        Tus(w2, Key.F5);
        var taramaBasladi = await Bekle(() => m2.Taraniyor || !ReferenceEquals(m2.Dizin, eskiDizin), 5000);
        var denetleniyor = await Bekle(() => w2.DizinMetni.Contains("değişiklikler denetleniyor") || !ReferenceEquals(m2.Dizin, eskiDizin), 10000);
        var degisti = await Bekle(() => !m2.Taraniyor && !ReferenceEquals(m2.Dizin, eskiDizin) && ReferenceEquals(w2.Sonuclar.Dizin, m2.Dizin), 20 * 60000);
        await Task.Delay(300);
        await Bitsin(w2);
        r.Dogru(projeSatiri >= 0 && taramaBasladi && denetleniyor && degisti && AyniYol(w2.IcKlasor, klasor) && w2.Sonuclar.Count == 7 && w2.SonucMetni == "7 öğe · toplam " + Bicim.Boyut(toplam) &&
                w2.Liste.SelectedItem is SonucSatiri f5 && AyniYol(f5.Yol, Path.Combine(klasor, "radeneme Proje")),
            "F5, klasörün içindeyken: disk yeniden taranıp dizin değişince aynı klasör, aynı içindekiler, seçim aynı klasörde (önce " + f5Once + "; sonra " + w2.Sonuclar.Count + " / " +
            w2.SonucMetni + "; seçili " + ((w2.Liste.SelectedItem as SonucSatiri)?.Ad ?? "yok") + "; tarama " + (taramaBasladi ? "başladı" : "BAŞLAMADI") + ")");
        await Bolum(r, "yeni dizin ve yavaş arama", () => YeniDizindeYavasArama(r, w2, m2, klasor));
        await Bolum(r, "1.2.2: bulut dosyası kayıt ve taramadan sonra", () => BulutKayittan(r, m2, dort));
        await Bolum(r, "1.2.2: denetim sürerken değişiklikler", () => DenetimSirasinda(r, w2, m2, dort));
        w2.Close();
        m2.Dispose();

        UcuncuKlasoruSil(uc);
        dort.Sil();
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
