using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ReliosAra.Arayuz;
using ReliosAra.Cekirdek;

namespace ReliosAra.Kontrol;

/// <summary>
/// Pencere denetiminin 1.2.1'de (kapsamlı inceleme) eklenen bölümleri: ilk tarama yazıları, klasörlerde gezmenin kalan köşeleri (kök, bağlantı,
/// büyük klasör, ekran dışındaki seçim, yol satırı, dar pencere), düğmelerin kendi tıklama yolu, rastgele gezinme, bekleyen Enter, yinelenen
/// tuş, gerçek fare ve klavye olayları.
/// </summary>
internal static partial class Denetimler
{
    private const int DoluSayisi = 1100;
    private const int SiraSayisi = 60;
    private const string SistemGosteriliyor = "sistem dosyaları gösteriliyor · gizle";
    private const string BaglantiYazisi = "Bu klasör bir bağlantı: başka bir yeri gösterir, içindekiler taranmaz ve sayılmaz.";

    /// <summary>Üçüncü deneme klasörü (gezinme, büyük klasör, zincir, bağlantı, kopya + sistem): yollar ve beklenen değerler.</summary>
    private sealed class UcDeneme
    {
        public string Kok = "";
        public string Zincir = "";
        public string Z1 = "";
        public string Z2 = "";
        public string Dolu = "";
        public string Sira = "";
        public string Sakli = "";
        public string Acik = "";
        public string Derin = "";
        public string Baglanti = "";
        public bool BaglantiVar;

        /// <summary>Klasörün toplamı (sistem öğeleri dahil), bayt.</summary>
        public const long Toplam = 1_830_000L + 605_550 + 4_331 + 4_321 + 5 + 3;

        /// <summary>Noktalı klasörün (sistem öğesi) kapladığı yer.</summary>
        public const long SakliBoyut = 4_331;
    }

    private static UcDeneme UcuncuKlasor(string kok)
    {
        var u = new UcDeneme { Kok = kok };
        // Zincir: iç içe tek klasörler (aynı yerde art arda çift tıklayarak inmek için) ve boş bir klasör.
        u.Zincir = Path.Combine(kok, "zincir");
        u.Z1 = Path.Combine(u.Zincir, "Z1");
        u.Z2 = Path.Combine(u.Z1, "Z2");
        Directory.CreateDirectory(u.Z2);
        Directory.CreateDirectory(Path.Combine(u.Zincir, "boş"));
        File.WriteAllBytes(Path.Combine(u.Z2, "rauc son.txt"), new byte[3]);
        // Çok dosyalı klasör: boyutları 1..1100 bayt (süzünce en büyük 1000'i gösterilir).
        u.Dolu = Path.Combine(kok, "dolu");
        Directory.CreateDirectory(u.Dolu);
        for (var i = 1; i <= DoluSayisi; i++)
        {
            File.WriteAllBytes(Path.Combine(u.Dolu, "raucdolu " + i.ToString("0000", CultureInfo.InvariantCulture) + ".txt"), new byte[i]);
        }

        // Çok klasörlü klasör: "k 00" en küçük (boyuta göre sıralanınca en sonda, ekranın dışında).
        u.Sira = Path.Combine(kok, "sıra");
        for (var i = 0; i < SiraSayisi; i++)
        {
            var k = Path.Combine(u.Sira, "k " + i.ToString("00", CultureInfo.InvariantCulture));
            Directory.CreateDirectory(k);
            File.WriteAllBytes(Path.Combine(k, "v.bin"), new byte[(i + 1) * 1000]);
        }

        // Aynı ad ve boyutta iki dosya: biri noktalı (sistem sayılan) klasörde.
        u.Sakli = Path.Combine(kok, ".saklı");
        u.Acik = Path.Combine(kok, "açık");
        Directory.CreateDirectory(u.Sakli);
        Directory.CreateDirectory(u.Acik);
        var cift = new byte[4321];
        new Random(11).NextBytes(cift);
        File.WriteAllBytes(Path.Combine(u.Sakli, "rauc çift.bin"), cift);
        File.WriteAllBytes(Path.Combine(u.Acik, "rauc çift.bin"), cift);
        File.WriteAllBytes(Path.Combine(u.Sakli, "rauc ek.bin"), new byte[10]);
        // Derin klasör: yolu, yol satırına sığmayacak kadar uzun (Windows'un 260 sınırının altında).
        u.Derin = Path.Combine(kok, "derin");
        for (var i = 1; i <= 7 && u.Derin.Length < 205; i++)
        {
            u.Derin = Path.Combine(u.Derin, "rauc uzun adlı klasör " + i.ToString(CultureInfo.InvariantCulture));
        }

        Directory.CreateDirectory(u.Derin);
        File.WriteAllBytes(Path.Combine(u.Derin, "rauc dip.txt"), new byte[5]);
        // Bağlantı (junction): "açık" klasörünü gösterir; içi taranmaz.
        u.Baglanti = Path.Combine(kok, "rauc bağlantı");
        try
        {
            var cmd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe");
            using var p = Process.Start(new ProcessStartInfo(cmd, "/c mklink /J \"" + u.Baglanti + "\" \"" + u.Acik + "\"") { UseShellExecute = false, CreateNoWindow = true });
            p!.WaitForExit(20000);
            u.BaglantiVar = Directory.Exists(u.Baglanti) && (File.GetAttributes(u.Baglanti) & FileAttributes.ReparsePoint) != 0;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            u.BaglantiVar = false;
        }

        return u;
    }

    private static void UcuncuKlasoruSil(UcDeneme u)
    {
        try
        {
            // Önce bağlantının kendisi (içine girilmeden).
            if (u.BaglantiVar && Directory.Exists(u.Baglanti))
            {
                Directory.Delete(u.Baglanti, false);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        try
        {
            Directory.Delete(u.Kok, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Bir bölümü çalıştırır; beklenmedik hata denetim hatası olarak yazılır, sonraki bölümler yine çalışır.</summary>
    private static async Task Bolum(Rapor r, string ad, Func<Task> is_)
    {
        try
        {
            await is_();
        }
        catch (Exception ex)
        {
            r.Hata(ad + ": beklenmedik hata: " + ex);
        }
    }

    // ------------------------------------------------------------------ yardımcılar

    private static readonly MethodInfo? TiklamaYolu = typeof(ButtonBase).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);

    private static readonly MethodInfo? TikSayisiAyari = typeof(MouseButtonEventArgs).GetProperty("ClickCount", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetSetMethod(true);

    private static readonly MethodInfo? YinelemeAyari = typeof(KeyEventArgs).GetMethod("SetRepeat", BindingFlags.Instance | BindingFlags.NonPublic);

    /// <summary>
    /// Düğmeye tıklanmış gibi: düğmenin kendi tıklama yolu çalışır (seçenek düğmesi seçilir, tıklama olayı verilir; programın düğmeye bağladığı
    /// iş neyse o yapılır). Sönük ya da görünmeyen düğmede hiçbir şey olmaz.
    /// </summary>
    private static bool Tikla(ButtonBase b)
    {
        if (TiklamaYolu is null || !b.IsEnabled || !b.IsVisible)
        {
            return false;
        }

        TiklamaYolu.Invoke(b, null);
        return true;
    }

    /// <summary>Satır görünür yere kaydırılır; satırın liste öğesi (oluşmadıysa null).</summary>
    private static ListBoxItem? SatirKabi(AnaPencere w, int sira)
    {
        if (sira < 0 || sira >= w.Sonuclar.Count)
        {
            return null;
        }

        w.Liste.ScrollIntoView(w.Sonuclar.Satir(sira));
        w.Liste.UpdateLayout();
        return w.Liste.ItemContainerGenerator.ContainerFromIndex(sira) as ListBoxItem;
    }

    /// <summary>
    /// Satıra farenin sol düğmesiyle basılıp bırakılmış gibi (benzetim): olay satırın kendisine verilir, tık sayacı (Windows'un sayacı: aynı
    /// yere art arda hızlı tıklarda 1, 2, 3… diye artar) elle konur. Sayaç konamazsa (WPF'in iç özelliği bulunamadı) false.
    /// </summary>
    private static bool SatiraBas(AnaPencere w, int sira, int tik)
    {
        w.Liste.UpdateLayout();
        if (TikSayisiAyari is null || sira < 0 || w.Liste.ItemContainerGenerator.ContainerFromIndex(sira) is not ListBoxItem li)
        {
            return false;
        }

        var bas = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = Mouse.MouseDownEvent };
        TikSayisiAyari.Invoke(bas, new object[] { tik });
        if (bas.ClickCount != tik)
        {
            return false;
        }

        li.RaiseEvent(bas);
        // Bırakma: liste, satıra basılınca fareyi yakalar; bırakılınca salar.
        li.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = Mouse.MouseUpEvent });
        return true;
    }

    /// <summary>Klavyeden basılı tutulan tuşun yinelenen basış olayı (yalnızca önizleme: programın tuş işleyicisi oradadır). İşaretlenemezse false.</summary>
    private static bool TusYinele(Window w, Key tus, bool alt = false)
    {
        var hedef = Keyboard.FocusedElement as UIElement ?? w;
        var kaynak = PresentationSource.FromVisual(w);
        if (kaynak is null || YinelemeAyari is null)
        {
            return false;
        }

        var on = new KeyEventArgs(Keyboard.PrimaryDevice, kaynak, Environment.TickCount, tus) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        if (alt)
        {
            var isaretle = typeof(KeyEventArgs).GetMethod("MarkSystem", BindingFlags.Instance | BindingFlags.NonPublic);
            if (isaretle is null)
            {
                return false;
            }

            isaretle.Invoke(on, null);
            if (on.Key != Key.System || on.SystemKey != tus)
            {
                return false;
            }
        }

        YinelemeAyari.Invoke(on, new object[] { true });
        if (!on.IsRepeat)
        {
            return false;
        }

        hedef.RaiseEvent(on);
        return true;
    }

    /// <summary>Diskte kapladığı yer (ürünün işlevinden bağımsız hesap): klasörde toplam, yalnızca bulutta duran dosyada 0.</summary>
    private static long Yer(Dizin d, int i) => d.Klasor(i) ? d.Toplam[i] : (d.Bayrak[i] & Dizin.BayrakBulut) != 0 ? 0 : d.Boyut[i];

    /// <summary>Klasörlerde gezerken alttaki yazı; sistem öğeleri gizliyse gizlenenlerle birlikte toplam da.</summary>
    private static string GezginSonucu(int sayi, long toplam, long gizlenen = 0) =>
        Bicim.Sayi(sayi) + " öğe · toplam " + Bicim.Boyut(toplam) + (gizlenen > 0 ? " · gizlenenlerle " + Bicim.Boyut(toplam + gizlenen) : "");

    /// <summary>Sütun başlığının yazısı ("Ad", sıralanan sütunda "Ad  ↑" / "Ad  ↓").</summary>
    private static string BaslikYazisi(AnaPencere w, Siralama s) => (w.SiralamaDugmesi(s).Content as TextBlock)?.Text ?? "";

    /// <summary>Öğenin, verilen üst öğeye göre yeri.</summary>
    private static Rect Kutusu(FrameworkElement e, Visual ust) => e.TransformToAncestor(ust).TransformBounds(new Rect(0, 0, e.ActualWidth, e.ActualHeight));

    /// <summary>Yazının, kesilmeden gösterilmesi için gereken genişlik (aynı yazı tipiyle ölçülür).</summary>
    private static double DogalGenislik(TextBlock t)
    {
        var kopya = new TextBlock { Text = t.Text, FontFamily = t.FontFamily, FontSize = t.FontSize, FontWeight = t.FontWeight, FontStyle = t.FontStyle, FontStretch = t.FontStretch };
        TextOptions.SetTextFormattingMode(kopya, TextOptions.GetTextFormattingMode(t));
        kopya.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return kopya.DesiredSize.Width;
    }

    /// <summary>Pencerede bu noktaya tıklanınca tık bu öğeye (ya da içindekine) gider mi.</summary>
    private static bool TikBurayaGider(Window w, FrameworkElement hedef, Point hedefteNokta)
    {
        var p = hedef.TranslatePoint(hedefteNokta, w);
        for (var o = w.InputHitTest(p) as DependencyObject; o is not null; o = o is Visual ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o))
        {
            if (ReferenceEquals(o, hedef))
            {
                return true;
            }
        }

        return false;
    }

    // ------------------------------------------------------------------ ilk tarama

    /// <summary>
    /// İlk taramada (kayıtlı dizin yokken): tarama sürerken aranır; klasör boyutları ve kopyalar gösterilemez, yazısı bunu söyler; tarama
    /// bitince yazı kendiliğinden gider (eskiden, o an dizinde değişiklik yoksa bir şeye dokunulana kadar ekranda kalabiliyordu).
    /// Çıkışta: arama görünümü, kutu boş.
    /// </summary>
    private static async Task IlkTaramaYazilari(Rapor r, AnaPencere w, Merkez m, string disk)
    {
        if (m.Hazir)
        {
            r.Atlandi("ilk tarama yazıları: tarama, pencere açılır açılmaz bitmişti");
            return;
        }

        await YazAsync(w, "radeneme");
        var arama = w.Sonuclar.Count > 0 ? Bicim.Sayi(w.Sonuclar.Count) + " sonuç" : w.BosMetni.Replace("\n", " ");
        r.Dogru(w.Sonuclar.Count > 0 || w.BosMetni == "Henüz bulunamadı; " + disk + " diski taranıyor…" || m.Hazir, "ilk tarama: sürerken arama yapılıyor (" + arama + ")");
        await YazAsync(w, "");

        // 18 (1.2.2): ilk tarama sürerken son değişenler ve en büyük dosyalar listesi eksiktir: yazısı bunu söyler (eskiden "En son değişen
        // 1.000 dosya" diyerek tam liste gibi görünüyordu). Tarama bitince bu ek yazı kalkar (aşağıda, tarama bittikten sonra).
        foreach (var (g, bas) in new[] { (Gorunum.SonDegisenler, "En son değişen "), (Gorunum.YerKaplayanlar, "En büyük ") })
        {
            w.GorunumDugmesi(g);
            await Bitsin(w);
            if (g == Gorunum.YerKaplayanlar)
            {
                w.BoyutTuruSec(false);
                await Bitsin(w);
            }

            var yazi = w.SonucMetni;
            var hazir = m.Hazir;
            r.Dogru((yazi.StartsWith(bas, StringComparison.Ordinal) && yazi.EndsWith(" dosya · tarama sürüyor, liste eksik", StringComparison.Ordinal)) || hazir,
                "ilk tarama: " + (g == Gorunum.SonDegisenler ? "son değişenler" : "en büyük dosyalar") + " listesinin eksik olduğu yazıyor (" + yazi + ")");
        }

        w.GorunumDugmesi(Gorunum.Ara);
        await Bitsin(w);
        w.GorunumDugmesi(Gorunum.Kopyalar);
        await Bitsin(w);
        var kopya = w.BosMetni;
        var kopyaHazir = m.Hazir;
        r.Dogru(kopya == "Kopyalar disk tarandıktan sonra gösterilir." || kopyaHazir, "ilk tarama: kopyalar görünümünde bilgi yazısı (" + kopya + ")");
        w.GorunumDugmesi(Gorunum.YerKaplayanlar);
        await Bitsin(w);
        w.BoyutTuruSec(true);
        await Bitsin(w);
        var klasorYazi = w.BosMetni;
        var hazirdi = m.Hazir;
        r.Dogru(klasorYazi == "Klasör boyutları disk tarandıktan sonra gösterilir." || hazirdi, "ilk tarama: klasörler görünümünde bilgi yazısı (" + klasorYazi + ")");
        var bitti = await Bekle(() => m.Hazir && !m.Taraniyor, 25 * 60000);
        var geldi = bitti && await Bekle(() => w.Sonuclar.Count > 0 && w.BosMetni.Length == 0, 10000);
        r.Dogru(geldi, "ilk tarama bitince bilgi yazısı kendiliğinden gidiyor, diskin kökündekiler geliyor (" +
                       (geldi ? Bicim.Sayi(w.Sonuclar.Count) + " öğe" : "yazı: " + w.BosMetni.Replace("\n", " ") + "; tarama " + (bitti ? "bitti" : "bitmedi")) + ")");
        w.BoyutTuruSec(false);
        await Bitsin(w);
        r.Dogru(System.Text.RegularExpressions.Regex.IsMatch(w.SonucMetni, @"^En büyük [\d.]+ dosya$"), "tarama bitince \"liste eksik\" yazısı kalkıyor (" + w.SonucMetni + ")");
        w.GorunumDugmesi(Gorunum.Ara);
        await Bitsin(w);
    }

    // ------------------------------------------------------------------ klasörlerde gezme: kalan köşeler

    /// <summary>
    /// Girişte ve çıkışta: "Yer kaplayanlar > Klasörler", <paramref name="ekKlasor"/> klasörünün içinde, sistem dosyaları gizli, boyuta göre.
    /// </summary>
    private static async Task GezinmeEk(Rapor r, AnaPencere w, Merkez m, UcDeneme u, string disk, string klasor, long klasorToplami, string ekKlasor, string ekran)
    {
        var acilan = new List<string>();
        var gosterilen = new List<string>();
        var oncekiAcici = w.Acici;
        var oncekiGosterici = w.KlasordeGosterici;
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
        var eskiEn = w.Width;
        var eskiBoy = w.Height;
        try
        {
            w.Activate();
            w.AramaKutusu.Focus();
            await Task.Delay(150);
            var odak = w.AramaKutusu.IsKeyboardFocused;

            // Süzgece uyanların hepsi sistem öğesiyse: neden boş olduğu yazar.
            await YazAsync(w, "rasistem");
            r.Dogru(w.Sonuclar.Count == 0 && w.BosMetni == "Sonuç yok; 1 sistem öğesi gizli.\nGörmek için alttaki \"göster\"e tıkla." && w.SistemMetni == "1 sistem öğesi gizli · göster",
                "klasörün içinde süzme: uyanların hepsi sistem öğesiyse nedeni yazıyor (" + w.BosMetni.Replace("\n", " ") + "; \"" + w.SistemMetni + "\")");
            r.Esit(w.IpucuYazisi.Text, "Bu klasörün içinde süz: ad ya da .uzantı  (boş: içindekiler)", "klasörlerde arama kutusunun ipucu");
            await YazAsync(w, "");

            // Diskin köküne kadar çıkma: her basışta bir üst; kökte "Üst klasör" sönük, bir daha basmak bir şey yapmaz.
            var enUst = ekKlasor;
            while (Path.GetDirectoryName(enUst) is { } ust && Path.GetDirectoryName(ust) is not null)
            {
                enUst = ust;
            }

            var basis = 0;
            while (w.IcKlasor is not null && basis < 16)
            {
                w.UstKlasor();
                await Bitsin(w);
                basis++;
            }

            await Task.Delay(150);
            var kokSecili = (w.Liste.SelectedItem as SonucSatiri)?.Yol;
            w.UstKlasor();
            await Bitsin(w);
            r.Dogru(w.IcKlasor is null && AyniYol(w.YolMetni, disk + "\\") && !w.UstDugmesi.IsEnabled && AyniYol(kokSecili, enUst) && !Tikla(w.UstDugmesi),
                "köke çıkma: " + basis.ToString(CultureInfo.InvariantCulture) + " basışta diskin kökü, çıkılan klasör seçili, \"Üst klasör\" sönük ve bir şey yapmıyor (\"" + w.YolMetni +
                "\"; seçili " + (kokSecili ?? "yok") + ")");

            // Kökte sistem dosyaları gizliyken Windows, Program Files gibi klasörlerin satırı da gizlenir (1.2.0'da içleri gizleniyor, satırları
            // listede kalıyordu); gösterilen + gizlenen = kökün bütün öğeleri.
            var d = w.Sonuclar.Dizin!;
            var kokNo = d.KokleriAl().First(k => !d.Silindi(k));
            var hepsi = Siralayici.Icindekiler(d, kokNo, new Sorgu(""), CancellationToken.None).Length;
            var kokAdlar = w.Sonuclar.Sonuclar.Select(i => d.Ad(i)).ToArray();
            var ob = new Dictionary<int, bool>();
            var sistemsiz = w.Sonuclar.Sonuclar.All(i => !Siralayici.Sistem(d, i, ob));
            var es = System.Text.RegularExpressions.Regex.Match(w.SistemMetni, @"^([\d.]+) sistem öğesi gizli \(.+\) · göster$");
            var gizliSayi = es.Success ? int.Parse(es.Groups[1].Value.Replace(".", ""), CultureInfo.InvariantCulture) : -1;
            r.Dogru(sistemsiz && !kokAdlar.Contains("Windows", StringComparer.OrdinalIgnoreCase) && !kokAdlar.Contains("Program Files", StringComparer.OrdinalIgnoreCase) &&
                    !kokAdlar.Contains("ProgramData", StringComparer.OrdinalIgnoreCase) && kokAdlar.Contains("Users", StringComparer.OrdinalIgnoreCase) && gizliSayi > 0 &&
                    kokAdlar.Length + gizliSayi == hepsi,
                "kök, sistem dosyaları gizli: Windows ve Program Files satırları da gizli, Users duruyor; gösterilen + gizlenen = hepsi (" +
                Bicim.Sayi(kokAdlar.Length) + " + " + gizliSayi.ToString(CultureInfo.InvariantCulture) + " = " + Bicim.Sayi(hepsi) + "; \"" + w.SistemMetni + "\"; gösterilenler: " +
                string.Join(", ", kokAdlar.Take(8)) + ")");
            var tiklandi = Tikla(w.SistemDugmesi);
            await Bitsin(w);
            d = w.Sonuclar.Dizin!;
            kokAdlar = w.Sonuclar.Sonuclar.Select(i => d.Ad(i)).ToArray();
            r.Dogru(tiklandi && w.SistemMetni == SistemGosteriliyor && kokAdlar.Contains("Windows", StringComparer.OrdinalIgnoreCase) && kokAdlar.Length >= hepsi - 2 && kokAdlar.Length <= hepsi + 2,
                "kök: düğmeye tıklayınca sistem klasörleri de geliyor (" + Bicim.Sayi(kokAdlar.Length) + " öğe; \"" + w.SistemMetni + "\")");
            tiklandi = Tikla(w.SistemDugmesi);
            await Bitsin(w);
            r.Dogru(tiklandi && w.SistemMetni.EndsWith("· göster", StringComparison.Ordinal) && w.Sonuclar.Count < kokAdlar.Length,
                "kök: düğmeye yeniden tıklayınca gizleniyor (" + Bicim.Sayi(w.Sonuclar.Count) + " öğe; \"" + w.SistemMetni + "\")");

            // Üçüncü deneme klasörü: içindekiler (noktalı klasör gizli), sıra, toplam; tam bayt olarak da.
            w.IcineGir(u.Kok);
            await Bitsin(w);
            await Task.Delay(120);
            d = w.Sonuclar.Dizin!;
            var beklenenAdlar = "sıra|dolu|açık|derin|zincir" + (u.BaglantiVar ? "|rauc bağlantı" : "");
            var gorunenToplam = UcDeneme.Toplam - UcDeneme.SakliBoyut;
            r.Dogru(string.Join("|", Adlar(w)) == beklenenAdlar && w.SonucMetni == GezginSonucu(u.BaglantiVar ? 6 : 5, gorunenToplam, UcDeneme.SakliBoyut) &&
                    w.SistemMetni == "1 sistem öğesi gizli (" + Bicim.Boyut(UcDeneme.SakliBoyut) + ") · göster",
                "klasörün içi (üçüncü deneme klasörü): içindekiler, sıra, toplam ve gizlenen öğe (" + string.Join("|", Adlar(w)) + "; " + w.SonucMetni + "; \"" + w.SistemMetni + "\")");
            var ucNo = d.Bul(u.Kok);
            r.Esit(ucNo >= 0 ? d.Toplam[ucNo] : -1, UcDeneme.Toplam, "klasör toplamı: bayt bayt doğru (yuvarlanmış yazı değil, dizindeki değer)");
            r.Esit(m.Dizin.Ara(new Sorgu("\"rauc çift\""), CancellationToken.None).Length, 2, "bağlantının gösterdiği klasördeki dosya dizinde bir kez (bağlantının altında ikinci kez değil)");

            // Bağlantı klasörünün içi: boş; yazısı nedenini söyler; boyutu yazılmaz.
            if (u.BaglantiVar)
            {
                var bag = w.Sonuclar.Satir(w.Sonuclar.Count - 1);
                w.IcineGir(u.Baglanti);
                await Bitsin(w);
                r.Dogru(bag.KlasorMu && bag.Boyut.Length == 0 && w.Sonuclar.Count == 0 && w.BosMetni == BaglantiYazisi && w.SonucMetni == GezginSonucu(0, 0),
                    "bağlantı klasörü: satırında boyut yok, içine girilince boş ve nedeni yazıyor (" + w.BosMetni + "; " + w.SonucMetni + ")");
            }
            else
            {
                r.Atlandi("bağlantı klasörü denetimi: bağlantı oluşturulamadı (mklink /J)");
            }

            // Arama kutusundan Enter, seçim yokken: ilk satır klasörse içine girer.
            w.IcineGir(u.Kok);
            await Bitsin(w);
            await Task.Delay(120);
            if (odak)
            {
                w.AramaKutusu.Focus();
                var secimYok = w.Liste.SelectedIndex < 0;
                Tus(w, Key.Enter);
                await Bitsin(w);
                await Task.Delay(120);
                r.Dogru(secimYok && AyniYol(w.IcKlasor, u.Sira) && acilan.Count == 0, "klavye: arama kutusundan Enter, ilk satır klasörse içine giriyor (" + w.YolMetni + ")");
            }
            else
            {
                r.Atlandi("arama kutusundan Enter (ilk satır klasör): pencere klavye odağını alamıyor");
            }

            w.IcineGir(u.Sira);
            await Bitsin(w);
            d = w.Sonuclar.Dizin!;
            var sira = w.Sonuclar.Sonuclar;
            r.Dogru(sira.Length == SiraSayisi && d.Ad(sira[0]) == "k 59" && d.Ad(sira[SiraSayisi - 1]) == "k 00" && w.SonucMetni == GezginSonucu(SiraSayisi, 1_830_000),
                "klasörün içi: 60 klasör, en büyük başta, en küçük sonda (" + w.SonucMetni + ")");

            // Çıkılan klasör ekranın dışındaysa (60 satırın sonuncusu): seçilir ve görünür yere kaydırılır.
            w.IcineGir(Path.Combine(u.Sira, "k 00"));
            await Bitsin(w);
            w.UstKlasor();
            await Bitsin(w);
            w.Liste.UpdateLayout();
            await Task.Delay(250);
            w.Liste.UpdateLayout();
            var sonKap = w.Liste.ItemContainerGenerator.ContainerFromIndex(SiraSayisi - 1) as ListBoxItem;
            var sonY = sonKap is null ? double.NaN : sonKap.TranslatePoint(new Point(0, 0), w.Liste).Y;
            r.Dogru(w.Liste.SelectedIndex == SiraSayisi - 1 && w.Liste.SelectedItem is SonucSatiri { Ad: "k 00" } && sonKap is { IsSelected: true } && sonY >= -0.5 &&
                    sonY + sonKap.ActualHeight <= w.Liste.ActualHeight + 0.5,
                "üst klasör: çıkılan klasör ekranın dışındaysa görünür yere kaydırılıyor ve seçili (satır " + w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture) + ", listede y = " +
                sonY.ToString("0", CultureInfo.InvariantCulture) + " / " + w.Liste.ActualHeight.ToString("0", CultureInfo.InvariantCulture) + ")");

            // Süzgece uyan çok öğe: en büyük 1000'i gösterilir, yazısı bunu söyler.
            w.IcineGir(u.Kok);
            await Bitsin(w);
            await YazAsync(w, "raucdolu");
            d = w.Sonuclar.Dizin!;
            sira = w.Sonuclar.Sonuclar;
            r.Dogru(sira.Length == AnaPencere.SinirliListe && w.SonucMetni == "En büyük " + Bicim.Sayi(AnaPencere.SinirliListe) + " öğe" && d.Ad(sira[0]) == "raucdolu 1100.txt" &&
                    d.Ad(sira[AnaPencere.SinirliListe - 1]) == "raucdolu 0101.txt",
                "klasörün içinde süzme: 1100 uyan dosyanın en büyük 1000'i, yazısı bunu söylüyor (" + w.SonucMetni + "; ilk " + (sira.Length > 0 ? d.Ad(sira[0]) : "yok") + ")");
            await YazAsync(w, "\"raucdolu 00\"");
            r.Esit(w.SonucMetni, "99 öğe", "klasörün içinde süzme: sınırın altında kalınca \"en büyük\" yazmıyor");
            await YazAsync(w, "");

            // Yol satırı: yol sığmıyorsa baştan kısalır (bulunulan klasörün adı görünür kalır); tamamı ipucunda.
            w.IcineGir(u.Derin);
            await Bitsin(w);
            w.UpdateLayout();
            await Task.Delay(150);
            var yolYazi = w.YolYazisi.Text;
            var sonAd = Path.GetFileName(u.Derin);
            var yolAlani = (FrameworkElement)w.YolYazisi.Parent;
            r.Dogru(w.YolMetni == u.Derin && w.YolYazisi.ToolTip as string == u.Derin, "yol satırı: yolun tamamı ipucunda (" + u.Derin.Length.ToString(CultureInfo.InvariantCulture) + " karakter)");
            if (yolYazi == u.Derin)
            {
                r.Atlandi("yol satırının kısalması: yol bu pencereye sığıyor (" + yolAlani.ActualWidth.ToString("0", CultureInfo.InvariantCulture) + " px)");
            }
            else
            {
                r.Dogru(yolYazi.StartsWith("…\\", StringComparison.Ordinal) && yolYazi.EndsWith("\\" + sonAd, StringComparison.Ordinal) &&
                        u.Derin.EndsWith(yolYazi.Substring(1), StringComparison.Ordinal) && w.YolYazisi.ActualWidth <= yolAlani.ActualWidth + 0.5,
                    "yol satırı: sığmayan yol baştan kısalıyor, bulunulan klasörün adı görünüyor (\"" + yolYazi + "\"; " + w.YolYazisi.ActualWidth.ToString("0", CultureInfo.InvariantCulture) +
                    " / " + yolAlani.ActualWidth.ToString("0", CultureInfo.InvariantCulture) + " px)");
            }

            // En dar pencere: yol daha çok kısalır; alt çubukta sistem dosyaları düğmesi kesilmez, tıklanabilir; bir satır seçilince liste kaymaz.
            w.Width = w.MinWidth;
            w.Height = w.MinHeight;
            await Task.Delay(350);
            w.UpdateLayout();
            var darYazi = w.YolYazisi.Text;
            var icerik = (FrameworkElement)w.Content;
            var ustKutu = Kutusu(w.UstDugmesi, icerik);
            r.Dogru(darYazi.Length <= yolYazi.Length && darYazi.EndsWith("\\" + sonAd, StringComparison.Ordinal) && w.YolYazisi.ActualWidth <= yolAlani.ActualWidth + 0.5 &&
                    ustKutu.Left >= 0 && ustKutu.Right <= icerik.ActualWidth,
                "dar pencere (" + icerik.ActualWidth.ToString("0", CultureInfo.InvariantCulture) + " × " + icerik.ActualHeight.ToString("0", CultureInfo.InvariantCulture) +
                "): yol satırı yine bulunulan klasörün adıyla bitiyor (\"" + darYazi + "\")");
            w.IcineGir(ekKlasor);
            await Bitsin(w);
            await Task.Delay(150);
            w.UpdateLayout();
            var seciliDegilken = w.Liste.ActualHeight;
            w.Liste.SelectedIndex = 0;
            // En uzun durum yazısı (açılıştaki denetim sürerken) elle konur: sağdaki durum alanı en geniş hâlinde.
            w.DizinYazisi.Text = "9.999.999 öğe · değişiklikler denetleniyor %99";
            w.UpdateLayout();
            var cubuk = w.AltCubuk;
            var sd = Kutusu(w.SistemDugmesi, cubuk);
            var da = Kutusu(w.DurumAlani, cubuk);
            var isl = Kutusu(w.Islemler, cubuk);
            var su = Kutusu(w.SurumYazisi, cubuk);
            var dogal = DogalGenislik(w.SistemYazisi);
            var tam = w.SistemYazisi.ActualWidth >= dogal - 1;
            var icinde = sd.Left >= -0.5 && sd.Right <= cubuk.ActualWidth + 0.5 && sd.Top >= -0.5 && sd.Bottom <= cubuk.ActualHeight + 0.5;
            var ayri = (sd.Right <= da.Left + 0.5 || sd.Top >= da.Bottom - 0.5) && sd.Bottom <= isl.Top + 0.5;
            var tiklanir = TikBurayaGider(w, w.SistemDugmesi, new Point(w.SistemDugmesi.ActualWidth / 2, w.SistemDugmesi.ActualHeight / 2)) &&
                           TikBurayaGider(w, w.SistemDugmesi, new Point(w.SistemDugmesi.ActualWidth - 10, w.SistemDugmesi.ActualHeight / 2)) &&
                           TikBurayaGider(w, w.SistemDugmesi, new Point(10, w.SistemDugmesi.ActualHeight / 2));
            var islemlerTam = w.Islemler.IsVisible && isl.Left >= -0.5 && isl.Right <= su.Left + 0.5 && isl.Bottom <= cubuk.ActualHeight + 0.5 &&
                              TikBurayaGider(w, w.KlasorDugmesi, new Point(w.KlasorDugmesi.ActualWidth / 2, w.KlasorDugmesi.ActualHeight / 2));
            var durumTam = da.Left >= -0.5 && da.Right <= cubuk.ActualWidth + 0.5 && w.DizinYazisi.ActualWidth >= DogalGenislik(w.DizinYazisi) - 1;
            r.Dogru(w.SistemMetni.Length > 20 && tam && icinde && ayri && tiklanir,
                "dar pencere, satır seçili, en uzun durum yazısı: sistem dosyaları düğmesi kesilmiyor, başka şeyin altında kalmıyor, tıklanabiliyor (\"" + w.SistemMetni + "\": " +
                w.SistemYazisi.ActualWidth.ToString("0", CultureInfo.InvariantCulture) + " / " + dogal.ToString("0", CultureInfo.InvariantCulture) + " px; düğme " +
                sd.Left.ToString("0", CultureInfo.InvariantCulture) + "–" + sd.Right.ToString("0", CultureInfo.InvariantCulture) + ", durum " + da.Left.ToString("0", CultureInfo.InvariantCulture) +
                "–" + da.Right.ToString("0", CultureInfo.InvariantCulture) + ", çubuk " + cubuk.ActualWidth.ToString("0", CultureInfo.InvariantCulture) + " px)");
            r.Dogru(islemlerTam && durumTam && w.SurumYazisi.IsVisible && su.Right <= cubuk.ActualWidth + 0.5,
                "dar pencere: işlem düğmeleri, durum yazısı ve sürüm de kesilmeden görünüyor (işlemler " + isl.Left.ToString("0", CultureInfo.InvariantCulture) + "–" +
                isl.Right.ToString("0", CultureInfo.InvariantCulture) + ", sürüm " + su.Left.ToString("0", CultureInfo.InvariantCulture) + "–" + su.Right.ToString("0", CultureInfo.InvariantCulture) + ")");
            r.Dogru(Math.Abs(w.Liste.ActualHeight - seciliDegilken) < 0.5,
                "alt çubuk: satır seçilince (işlem düğmeleri görününce) listenin boyu değişmiyor (" + seciliDegilken.ToString("0", CultureInfo.InvariantCulture) + " → " +
                w.Liste.ActualHeight.ToString("0", CultureInfo.InvariantCulture) + " px)");
            Resim(r, w, ekran, "13-dar-pencere");
            w.Liste.SelectedIndex = -1;
            w.Width = eskiEn;
            w.Height = eskiBoy;
            await Task.Delay(350);
            w.UpdateLayout();

            // Açık klasörün listesi diskteki değişiklikle kendiliğinden güncellenir; seçim aynı öğede kalır.
            w.IcineGir(klasor);
            await Bitsin(w);
            await Task.Delay(120);
            var projeYeri = Array.IndexOf(Adlar(w), "radeneme Proje");
            w.Liste.SelectedIndex = projeYeri;
            var projeYolu = Path.Combine(klasor, "radeneme Proje");
            var canliDosya = Path.Combine(klasor, "rauc canlı.bin");
            File.WriteAllBytes(canliDosya, new byte[5_000]);
            var eklendi = await Bekle(() => w.Sonuclar.Count == 8 && w.SonucMetni == GezginSonucu(8, klasorToplami + 5_000), 30000);
            var seciliKaldi = w.Liste.SelectedItem is SonucSatiri cs && AyniYol(cs.Yol, projeYolu);
            File.Delete(canliDosya);
            var silindi = await Bekle(() => w.Sonuclar.Count == 7 && w.SonucMetni == GezginSonucu(7, klasorToplami), 30000);
            r.Dogru(projeYeri >= 0 && eklendi && seciliKaldi && silindi && w.Liste.SelectedItem is SonucSatiri cs2 && AyniYol(cs2.Yol, projeYolu),
                "klasörün içi, canlı: eklenen dosya listeye ve toplama kendiliğinden giriyor, silinince çıkıyor; seçim aynı klasörde kalıyor (" + w.SonucMetni + "; eklendi: " +
                (eklendi ? "evet" : "hayır") + ", silindi: " + (silindi ? "evet" : "hayır") + ")");

            // Düğmelerin kendi tıklama yolu (programın düğmelere bağladığı işler): İçine gir, Üst klasör, Aç, Klasörünü aç, sütun başlıkları,
            // Dosyalar / Klasörler, görünümler.
            w.Liste.SelectedIndex = Array.IndexOf(Adlar(w), "radeneme Proje");
            await Task.Delay(80);
            var girMetni = w.AcMetni;
            var girildi = Tikla(w.AcDugmesi);
            await Bitsin(w);
            var icinde2 = AyniYol(w.IcKlasor, projeYolu);
            var cikildi = Tikla(w.UstDugmesi);
            await Bitsin(w);
            await Task.Delay(120);
            r.Dogru(girMetni == "İçine gir" && girildi && icinde2 && cikildi && AyniYol(w.IcKlasor, klasor) && w.Liste.SelectedItem is SonucSatiri us && AyniYol(us.Yol, projeYolu),
                "düğmeler: \"İçine gir\" klasöre giriyor, \"Üst klasör\" geri çıkarıyor (çıkılan seçili)");
            w.Liste.SelectedIndex = 0;
            await Task.Delay(80);
            acilan.Clear();
            gosterilen.Clear();
            var acMetni = w.AcMetni;
            Tikla(w.AcDugmesi);
            Tikla(w.KlasorDugmesi);
            r.Dogru(acMetni == "Aç" && string.Join("|", acilan) == "radeneme Tatil 2024.mp4" && string.Join("|", gosterilen) == "radeneme Tatil 2024.mp4" && AyniYol(w.IcKlasor, klasor),
                "düğmeler: \"Aç\" seçili dosyayı açıyor, \"Klasörünü aç\" klasöründe gösteriyor (" + string.Join("|", acilan) + " / " + string.Join("|", gosterilen) + ")");
            acilan.Clear();
            gosterilen.Clear();
            Tikla(w.SiralamaDugmesi(Siralama.Ad));
            await Bitsin(w);
            var adArtan = Adlar(w).FirstOrDefault() + " / " + BaslikYazisi(w, Siralama.Ad);
            Tikla(w.SiralamaDugmesi(Siralama.Ad));
            await Bitsin(w);
            var adAzalan = Adlar(w).FirstOrDefault() + " / " + BaslikYazisi(w, Siralama.Ad);
            Tikla(w.SiralamaDugmesi(Siralama.Boyut));
            await Bitsin(w);
            var boyutAzalan = Adlar(w).FirstOrDefault() + " / " + BaslikYazisi(w, Siralama.Boyut) + " / " + BaslikYazisi(w, Siralama.Ad);
            Tikla(w.SiralamaDugmesi(Siralama.Boyut));
            await Bitsin(w);
            var boyutArtan = Adlar(w).FirstOrDefault() + " / " + BaslikYazisi(w, Siralama.Boyut);
            Tikla(w.SiralamaDugmesi(Siralama.Boyut));
            await Bitsin(w);
            r.Dogru(adArtan == "radeneme arşiv.zip / Ad  ↑" && adAzalan == "radeneme Tatil 2024.mp4 / Ad  ↓" && boyutAzalan == "radeneme Tatil 2024.mp4 / Boyut  ↓ / Ad" &&
                    boyutArtan == "radeneme Fatura Ocak.pdf / Boyut  ↑" && BaslikYazisi(w, Siralama.Boyut) == "Boyut  ↓",
                "düğmeler: sütun başlığına tıklayınca sıralanıyor, yeniden tıklayınca ters; başlıkta ok (" + adArtan + "; " + adAzalan + "; " + boyutAzalan + "; " + boyutArtan + ")");
            Tikla(w.BoyutTuruDugmesi(false));
            await Bitsin(w);
            var dosyalarYol = w.YolMetni;
            var dosyalarIpucu = w.IpucuYazisi.Text;
            Tikla(w.BoyutTuruDugmesi(true));
            await Bitsin(w);
            r.Dogru(dosyalarYol.Length == 0 && dosyalarIpucu == "Süz: ad, .uzantı ya da klasör\\  (boş: hepsi)" && AyniYol(w.YolMetni, klasor) && w.Sonuclar.Count == 7,
                "düğmeler: \"Dosyalar\" / \"Klasörler\"; klasörlere dönünce kalınan klasörde (" + w.YolMetni + ")");
            var gorunumler = new List<string>();
            foreach (var g in new[] { Gorunum.Ara, Gorunum.SonDegisenler, Gorunum.Kopyalar, Gorunum.YerKaplayanlar })
            {
                Tikla(w.GorunumDugmesiNesnesi(g));
                await Bitsin(w);
                gorunumler.Add(w.SeciliGorunum + ": " + w.IpucuYazisi.Text);
            }

            r.Esit(string.Join(" | ", gorunumler),
                "Ara: Dosya ya da klasör adı yaz… | SonDegisenler: Süz: ad, .uzantı ya da klasör\\  (boş: hepsi) | Kopyalar: Süz: ad, .uzantı ya da klasör\\  (boş: hepsi) | " +
                "YerKaplayanlar: Bu klasörün içinde süz: ad ya da .uzantı  (boş: içindekiler)",
                "düğmeler: görünüm düğmeleri görünümü değiştiriyor, arama kutusunun ipucu görünüme göre");
            r.Dogru(AyniYol(w.IcKlasor, klasor) && w.Sonuclar.Count == 7 && w.SonucMetni == GezginSonucu(7, klasorToplami),
                "görünüm değiştirip dönünce klasörlerde kalınan klasör duruyor (" + w.YolMetni + "; " + w.SonucMetni + ")");

            // Rastgele gezinme.
            var iz = new StringBuilder();
            var sorun = await RastgeleGezinme(w, u, 70, 20261221, acilan, iz);
            r.Dogru(sorun is null, "rastgele gezinme (70 adım: klasöre girme, çıkma, sistem dosyaları, sıralama, dosya açma; her adımda gösterilen, dizinden ayrıca hesaplananla aynı)" +
                                   (sorun is null ? "" : ": " + sorun) + " [adımlar:" + iz + "]");
        }
        finally
        {
            w.Acici = oncekiAcici;
            w.KlasordeGosterici = oncekiGosterici;
            if (Math.Abs(w.Width - eskiEn) > 0.5 || Math.Abs(w.Height - eskiBoy) > 0.5)
            {
                w.Width = eskiEn;
                w.Height = eskiBoy;
            }
        }

        // Çıkış durumu: klasörler, ek klasörün içinde, sistem dosyaları gizli, boyuta göre.
        if (BaslikYazisi(w, Siralama.Boyut) != "Boyut  ↓")
        {
            w.GorunumDugmesi(Gorunum.Ara);
            await Bitsin(w);
            w.GorunumDugmesi(Gorunum.YerKaplayanlar);
            await Bitsin(w);
        }

        w.BoyutTuruSec(true);
        await Bitsin(w);
        w.SistemDosyalari(false);
        await Bitsin(w);
        w.IcineGir(ekKlasor);
        await Bitsin(w);
    }

    /// <summary>
    /// Rastgele gezinme (tohumlu: her koşuda aynı adımlar), üçüncü deneme klasörünün içinde: klasöre girilir (çift tık, "İçine gir", Enter),
    /// çıkılır ("Üst klasör"), sistem dosyaları açılıp kapatılır, sıralama değiştirilir, dosya açılır. Her adımdan sonra pencerenin gösterdiği,
    /// dizinden bağımsız hesaplananla karşılaştırılır. Tutarsızlık bulunursa anlatımı, yoksa null.
    /// </summary>
    private static async Task<string?> RastgeleGezinme(AnaPencere w, UcDeneme u, int adimSayisi, int tohum, List<string> acilan, StringBuilder iz)
    {
        var rng = new Random(tohum);
        w.SistemDosyalari(false);
        await Bitsin(w);
        w.IcineGir(u.Kok);
        await Bitsin(w);
        var goster = false;
        var cur = u.Kok;
        for (var adim = 1; adim <= adimSayisi; adim++)
        {
            var d = w.Sonuclar.Dizin!;
            var satirlar = w.Sonuclar.Sonuclar;
            var ilkler = Enumerable.Range(0, Math.Min(satirlar.Length, 40)).ToArray();
            var klasorler = ilkler.Where(i => d.Klasor(satirlar[i])).ToArray();
            var dosyalar = ilkler.Where(i => !d.Klasor(satirlar[i])).ToArray();
            var zar = rng.Next(100);
            string? cikilan = null;
            string? beklenenAcilan = null;
            var acilanOnce = acilan.Count;
            string Nerede() => " (adım " + adim.ToString(CultureInfo.InvariantCulture) + ", " + cur + ")";
            if (zar < 45 && klasorler.Length > 0)
            {
                var yer = klasorler[rng.Next(klasorler.Length)];
                var hedef = d.Yol(satirlar[yer]);
                var yol = rng.Next(3);
                iz.Append(" G").Append(yol).Append(':').Append(d.Ad(satirlar[yer]));
                if (SatirKabi(w, yer) is null)
                {
                    return "satır oluşmadı" + Nerede();
                }

                if (yol == 0)
                {
                    CiftTik(w, yer);
                }
                else
                {
                    w.Liste.SelectedIndex = yer;
                    if (yol == 1)
                    {
                        if (w.AcMetni != "İçine gir" || !Tikla(w.AcDugmesi))
                        {
                            return "\"İçine gir\" düğmesi yok (\"" + w.AcMetni + "\")" + Nerede();
                        }
                    }
                    else
                    {
                        w.EnterBas(false);
                    }
                }

                cur = hedef;
            }
            else if (zar < 70 && !AyniYol(cur, u.Kok))
            {
                iz.Append(" Ç");
                cikilan = cur;
                cur = Path.GetDirectoryName(cur)!;
                if (rng.Next(2) == 0)
                {
                    if (!Tikla(w.UstDugmesi))
                    {
                        return "\"Üst klasör\" düğmesi tıklanamadı" + Nerede();
                    }
                }
                else
                {
                    w.UstKlasor();
                }
            }
            else if (zar < 80)
            {
                goster = !goster;
                iz.Append(goster ? " S+" : " S-");
                if (!Tikla(w.SistemDugmesi))
                {
                    // Gizlenen yokken düğme görünmez.
                    w.SistemDosyalari(goster);
                }
            }
            else if (zar < 90)
            {
                var s = new[] { Siralama.Ad, Siralama.Klasor, Siralama.Boyut, Siralama.Tarih }[rng.Next(4)];
                iz.Append(" R:").Append(s);
                Tikla(w.SiralamaDugmesi(s));
            }
            else if (dosyalar.Length > 0)
            {
                var yer = dosyalar[rng.Next(dosyalar.Length)];
                beklenenAcilan = d.Ad(satirlar[yer]);
                iz.Append(" A:").Append(beklenenAcilan);
                if (SatirKabi(w, yer) is null)
                {
                    return "satır oluşmadı" + Nerede();
                }

                CiftTik(w, yer);
            }
            else
            {
                iz.Append(" -");
                continue;
            }

            await Bitsin(w);
            await Task.Delay(30);
            await Bitsin(w);
            if (beklenenAcilan is not null && (acilan.Count != acilanOnce + 1 || acilan[acilan.Count - 1] != beklenenAcilan))
            {
                return "dosya açılmadı: " + beklenenAcilan + Nerede();
            }

            if (beklenenAcilan is null && acilan.Count != acilanOnce)
            {
                return "istenmeden dosya açıldı: " + acilan[acilan.Count - 1] + Nerede();
            }

            var sorun = GezginTutarli(w, cur, goster, cikilan);
            if (sorun is not null)
            {
                // Araya giren bir canlı yenileme olabilir: bir kez daha bakılır.
                await Task.Delay(400);
                await Bitsin(w);
                sorun = GezginTutarli(w, cur, goster, null);
                if (sorun is not null)
                {
                    return sorun + Nerede();
                }
            }
        }

        return null;
    }

    /// <summary>Klasörlerde gezerken pencerenin gösterdiği, dizinden ayrıca hesaplananla aynı mı (değilse ne farklı).</summary>
    private static string? GezginTutarli(AnaPencere w, string cur, bool goster, string? cikilan)
    {
        var d = w.Sonuclar.Dizin;
        if (d is null)
        {
            return "liste dizinsiz";
        }

        var satirlar = w.Sonuclar.Sonuclar;
        if (!AyniYol(w.IcKlasor, cur) || !AyniYol(w.YolMetni, cur))
        {
            return "bulunulan klasör \"" + w.IcKlasor + "\", yol satırı \"" + w.YolMetni + "\"";
        }

        if (!w.UstDugmesi.IsEnabled)
        {
            return "\"Üst klasör\" sönük";
        }

        if (w.AramaKutusu.Text.Length != 0)
        {
            return "süzgeç temizlenmemiş: \"" + w.AramaKutusu.Text + "\"";
        }

        var no = d.Bul(cur);
        if (no < 0)
        {
            return "klasör dizinde yok";
        }

        var hepsi = d.CocuklariAl(no).Where(c => !d.Silindi(c)).ToArray();
        var ob = new Dictionary<int, bool>();
        var ayir = !goster && !Siralayici.SistemYeri(d, no);
        var beklenen = ayir ? hepsi.Where(c => !Siralayici.Sistem(d, c, ob)).ToArray() : hepsi;
        if (satirlar.Length != beklenen.Length || !new HashSet<int>(satirlar).SetEquals(beklenen) || satirlar.Any(i => d.Ust[i] != no))
        {
            return "satırlar: gösterilen " + satirlar.Length.ToString(CultureInfo.InvariantCulture) + ", beklenen " + beklenen.Length.ToString(CultureInfo.InvariantCulture);
        }

        var toplam = beklenen.Sum(i => Yer(d, i));
        var gizlenenYer = ayir && hepsi.Length > beklenen.Length ? hepsi.Sum(i => Yer(d, i)) - toplam : 0;
        if (w.SonucMetni != GezginSonucu(beklenen.Length, toplam, gizlenenYer))
        {
            return "sonuç yazısı \"" + w.SonucMetni + "\", beklenen \"" + GezginSonucu(beklenen.Length, toplam, gizlenenYer) + "\"";
        }

        var gizli = hepsi.Length - beklenen.Length;
        var sistem = goster
            ? SistemGosteriliyor
            : gizli == 0
                ? ""
                : Bicim.Sayi(gizli) + " sistem öğesi gizli (" + Bicim.Boyut(hepsi.Sum(i => Yer(d, i)) - toplam) + ") · göster";
        if (w.SistemMetni != sistem)
        {
            return "sistem düğmesi \"" + w.SistemMetni + "\", beklenen \"" + sistem + "\"";
        }

        var bos = beklenen.Length > 0
            ? ""
            : gizli > 0
                ? "Sonuç yok; " + Bicim.Sayi(gizli) + " sistem öğesi gizli.\nGörmek için alttaki \"göster\"e tıkla."
                : (d.Bayrak[no] & Dizin.BayrakBaglanti) != 0
                    ? BaglantiYazisi
                    : "Bu klasör boş.";
        if (w.BosMetni != bos)
        {
            return "boş liste yazısı \"" + w.BosMetni.Replace("\n", " ") + "\", beklenen \"" + bos.Replace("\n", " ") + "\"";
        }

        // Sıra: seçili sütuna göre (eşitlerin kendi arasındaki sırasına bakılmaz).
        foreach (var s in new[] { Siralama.Ad, Siralama.Boyut, Siralama.Tarih })
        {
            var baslik = BaslikYazisi(w, s);
            var yon = baslik.EndsWith("↓", StringComparison.Ordinal) ? -1 : baslik.EndsWith("↑", StringComparison.Ordinal) ? 1 : 0;
            for (var i = 0; yon != 0 && i + 1 < satirlar.Length; i++)
            {
                int a = satirlar[i], b = satirlar[i + 1];
                var k = s switch
                {
                    Siralama.Ad => Math.Sign(d.AdKarsilastir(a, b)),
                    Siralama.Boyut => Yer(d, a).CompareTo(Yer(d, b)),
                    _ => d.Zaman[a].CompareTo(d.Zaman[b]),
                };
                if (k * yon > 0)
                {
                    return "sıra bozuk (" + baslik + "): " + d.Ad(a) + ", " + d.Ad(b);
                }
            }
        }

        if (w.Liste.SelectedItem is SonucSatiri secili)
        {
            var ilk = secili.KlasorMu ? "İçine gir" : "Aç";
            if (w.AcMetni != ilk || w.MenuAcMetni != ilk)
            {
                return "ilk işlem düğmede \"" + w.AcMetni + "\", sağ tık menüsünde \"" + w.MenuAcMetni + "\", beklenen \"" + ilk + "\"";
            }
        }

        if (cikilan is not null)
        {
            var cikilanNo = d.Bul(cikilan);
            var listede = Array.IndexOf(satirlar, cikilanNo) >= 0;
            var seciliYol = (w.Liste.SelectedItem as SonucSatiri)?.Yol;
            if (listede ? !AyniYol(seciliYol, cikilan) : seciliYol is not null)
            {
                return "çıkılan klasör " + (listede ? "seçili değil" : "listede yokken seçim var") + " (seçili: " + (seciliYol ?? "yok") + ")";
            }
        }

        return null;
    }

    // ------------------------------------------------------------------ yeni dizin gelirken yavaş arama

    /// <summary>
    /// Tarama bitip yeni dizin gelince başlayan arama uzun sürüyorsa, arkadan gelen değişiklik bildirimleri onu yeniden başlatmaz (eskiden
    /// her bildirimde baştan başlıyor, disk sürekli değişirken yeni dizinin sonuçları gelmiyordu). Arama 3 sn sürecek biçimde yavaşlatılır.
    /// </summary>
    private static async Task YeniDizindeYavasArama(Rapor r, AnaPencere w, Merkez m, string klasor)
    {
        w.GorunumDugmesi(Gorunum.Ara);
        await Bitsin(w);
        await YazAsync(w, "radeneme");
        await Bekle(() => w.Sonuclar.Count >= 8, 20000);
        await Bitsin(w);
        var eski = m.Dizin;
        var baslangiclar = new List<long>();
        var saat = System.Diagnostics.Stopwatch.StartNew();
        var dosyalar = new List<string>();
        try
        {
            w.AramaBasinda = () =>
            {
                // Yalnızca yeni dizinin aramaları sayılır ve yavaşlatılır.
                if (ReferenceEquals(m.Dizin, eski))
                {
                    return;
                }

                lock (baslangiclar)
                {
                    baslangiclar.Add(saat.ElapsedMilliseconds);
                }

                Thread.Sleep(3000);
            };
            _ = m.TaraAsync();
            var geldi = await Bekle(() => !ReferenceEquals(m.Dizin, eski), 20 * 60000);
            var surum = m.Dizin.Surum;
            for (var i = 0; i < 6; i++)
            {
                var yol = Path.Combine(klasor, "rauc yeni dizin " + i.ToString(CultureInfo.InvariantCulture) + ".tmp");
                File.WriteAllText(yol, "y");
                dosyalar.Add(yol);
                await Task.Delay(400);
            }

            var degisti = m.Dizin.Surum != surum;
            var gosterildi = await Bekle(() => ReferenceEquals(w.Sonuclar.Dizin, m.Dizin) && w.SonArama.IsCompleted, 30000);
            long[] anlar;
            lock (baslangiclar)
            {
                anlar = baslangiclar.ToArray();
            }

            w.AramaBasinda = null;
            if (!geldi || !degisti)
            {
                r.Atlandi("yeni dizin ve yavaş arama denetimi: " + (geldi ? "arama sürerken yapılan disk değişikliği dizine ulaşmadı" : "tarama bitmedi"));
            }
            else
            {
                r.Dogru(gosterildi && anlar.Length >= 1 && (anlar.Length == 1 || anlar[1] - anlar[0] >= 2900) && w.Sonuclar.Count >= 8,
                    "yeni dizin: tarama bitince başlayan uzun arama, disk değişirken yeniden başlatılmıyor, sonuçlar yeni dizinle geliyor (arama başlangıçları, ms: " +
                    string.Join(", ", anlar.Select(a => a.ToString(CultureInfo.InvariantCulture))) + "; " + Bicim.Sayi(w.Sonuclar.Count) + " sonuç)");
            }
        }
        finally
        {
            w.AramaBasinda = null;
            foreach (var yol in dosyalar)
            {
                try
                {
                    File.Delete(yol);
                }
                catch (IOException)
                {
                }
            }
        }

        await Task.Delay(300);
        await Bekle(() => !m.Taraniyor && w.SonArama.IsCompleted, 60000);
    }

    // ------------------------------------------------------------------ bekleyen Enter, yinelenen tuş, yavaş arama

    /// <summary>Girişte ve çıkışta: arama görünümü, ada göre, tür "Tümü", sistem dosyaları gizli; açma ve klasörde gösterme kayıt tutuyor.</summary>
    private static async Task EnterVeTusEk(Rapor r, AnaPencere w, Merkez m, string klasor, bool odakVar, List<string> acilan, List<string> gosterilen)
    {
        try
        {
            if (!odakVar)
            {
                r.Atlandi("bekleyen Enter ve yinelenen tuş denetimleri: pencere klavye odağını alamıyor");
            }
            else
            {
                // Sonuçları beklenen Enter (yazıp hemen Enter): arama burada bilerek yavaşlatılır. Önce olumlu denetim: bir şey değişmezse
                // sonuç gelince ilk sonuç açılır.
                async Task<string> Bekleyen(Action degistir, Action geriAl)
                {
                    await YazAsync(w, "radeneme");
                    acilan.Clear();
                    gosterilen.Clear();
                    w.AramaKutusu.Focus();
                    w.AramaBasinda = () => Thread.Sleep(300);
                    w.AramaKutusu.Text = "radeneme fatura";
                    w.EnterBas(false);
                    degistir();
                    await Task.Delay(60);
                    w.AramaBasinda = null;
                    await Bitsin(w);
                    await Task.Delay(500);
                    await Bitsin(w);
                    var sonuc = string.Join("|", acilan) + "/" + string.Join("|", gosterilen);
                    geriAl();
                    await Bitsin(w);
                    return sonuc;
                }

                var olumlu = await Bekleyen(() => { }, () => { });
                r.Esit(olumlu, "radeneme Fatura Ocak.pdf/", "bekleyen Enter: yavaş aramada sonuç gelince ilk sonuç açılıyor (olumlu denetim)");
                var unutulmayan = new List<string>();
                foreach (var (ad, degistir, geriAl) in new (string, Action, Action)[]
                         {
                             ("sıralama", () => w.SiralamaSec(Siralama.Boyut), () => w.SiralamaSec(Siralama.Ad)),
                             ("tür", () => w.TurSec(Turler.Belge), () => w.TurSec(255)),
                             ("tarih", () => w.TarihSec(4), () => w.TarihSec(0)),
                             ("boyut", () => w.BoyutSiniriSec(1), () => w.BoyutSiniriSec(0)),
                             ("sistem dosyaları", () => w.SistemDosyalari(true), () => w.SistemDosyalari(false)),
                             ("görünüm", () => w.GorunumDugmesi(Gorunum.SonDegisenler), () => w.GorunumDugmesi(Gorunum.Ara)),
                             ("Esc", () => Tus(w, Key.Escape), () => { }),
                         })
                {
                    var sonuc = await Bekleyen(degistir, geriAl);
                    if (sonuc != "/")
                    {
                        unutulmayan.Add(ad + " (" + sonuc + ")");
                    }
                }

                r.Dogru(unutulmayan.Count == 0, "bekleyen Enter: sıralama, tür, tarih, boyut, sistem dosyaları, görünüm değişince ya da Esc'e basılınca unutuluyor, hiçbir şey açılmıyor" +
                                               (unutulmayan.Count == 0 ? "" : " (unutulmayan: " + string.Join(", ", unutulmayan) + ")"));

                // Sonuçlar çok geç gelirse (4 sn'den uzun) Enter unutulur: basıldıktan çok sonra bir şey kendiliğinden açılmaz.
                await YazAsync(w, "radeneme");
                acilan.Clear();
                w.AramaKutusu.Focus();
                w.AramaBasinda = () => Thread.Sleep(4400);
                w.AramaKutusu.Text = "radeneme fatura";
                w.EnterBas(false);
                await Task.Delay(100);
                w.AramaBasinda = null;
                await Bitsin(w);
                await Task.Delay(300);
                r.Dogru(acilan.Count == 0 && string.Join("|", Adlar(w)) == "radeneme Fatura Ocak.pdf",
                    "bekleyen Enter: sonuçlar 4 sn'den geç gelirse unutuluyor (açılan: " + string.Join("|", acilan) + ")");

                // Basılı tutulan Enter yinelenmez: dosya bir kez açılır.
                await YazAsync(w, "radeneme");
                acilan.Clear();
                w.AramaKutusu.Focus();
                Tus(w, Key.Down);
                await Task.Delay(100);
                Tus(w, Key.Enter);
                var yinelendi = TusYinele(w, Key.Enter) && TusYinele(w, Key.Enter) && TusYinele(w, Key.Enter);
                if (yinelendi)
                {
                    r.Esit(string.Join("|", acilan), "radeneme arşiv.zip", "basılı tutulan Enter: dosya bir kez açılıyor (yinelenen basışlar işlenmiyor)");
                }
                else
                {
                    r.Atlandi("basılı tutulan Enter: tuş olayı \"yinelenen\" diye işaretlenemedi");
                }

                acilan.Clear();
            }

            // Uzun süren arama, disk değişirken yeniden başlatılmaz (eskiden her canlı yenileme aramayı baştan başlatıyordu: disk sürekli
            // değişirken sonuçlar hiç gelmeyebilirdi). Arama burada 3 sn sürecek biçimde yavaşlatılır, o sırada diskte dosyalar oluşturulur.
            await YazAsync(w, "");
            var baslangiclar = new List<long>();
            var saat = Stopwatch.StartNew();
            var surum = m.Dizin.Surum;
            w.AramaBasinda = () =>
            {
                lock (baslangiclar)
                {
                    baslangiclar.Add(saat.ElapsedMilliseconds);
                }

                Thread.Sleep(3000);
            };
            w.AramaKutusu.Text = "radeneme";
            w.Ara();
            var ilkArama = w.SonArama;
            var yavasDosyalar = new List<string>();
            for (var i = 0; i < 6; i++)
            {
                var yol = Path.Combine(klasor, "rauc yavaş " + i.ToString(CultureInfo.InvariantCulture) + ".tmp");
                File.WriteAllText(yol, "y");
                yavasDosyalar.Add(yol);
                await Task.Delay(400);
            }

            var degisti = m.Dizin.Surum != surum;
            await ilkArama;
            long[] anlar;
            lock (baslangiclar)
            {
                anlar = baslangiclar.ToArray();
            }

            w.AramaBasinda = null;
            foreach (var yol in yavasDosyalar)
            {
                File.Delete(yol);
            }

            if (!degisti)
            {
                r.Atlandi("yavaş arama denetimi: arama sürerken yapılan disk değişikliği dizine ulaşmadı");
            }
            else
            {
                r.Dogru(anlar.Length >= 1 && (anlar.Length == 1 || anlar[1] - anlar[0] >= 2900) && w.Sonuclar.Count >= 8,
                    "yavaş arama: disk değişirken süren arama yeniden başlatılmıyor, sonuçlar geliyor (arama başlangıçları, ms: " +
                    string.Join(", ", anlar.Select(a => a.ToString(CultureInfo.InvariantCulture))) + "; " + Bicim.Sayi(w.Sonuclar.Count) + " sonuç)");
            }

            await Task.Delay(300);
            await YazAsync(w, "radeneme");
            await Bekle(() => w.Sonuclar.Count == 8, 20000);
        }
        finally
        {
            w.AramaBasinda = null;
        }
    }

    // ------------------------------------------------------------------ gerçek fare ve klavye

    [StructLayout(LayoutKind.Sequential)]
    private struct EkranNoktasi
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out EkranNoktasi nokta);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(EkranNoktasi nokta);

    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);

    [DllImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IletiBirak(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint GetDoubleClickTime();

    private const byte TusEnter = 0x0D;
    private const byte TusCtrl = 0x11;
    private const byte TusEsc = 0x1B;

    /// <summary>Fare imlecini öğenin üstüne (öntanımlı: ortasına) götürür. İmleç oraya gitmediyse ya da o noktadaki pencere bu pencere değilse false.</summary>
    private static async Task<bool> FareyiGotur(IntPtr hwnd, FrameworkElement hedef, Point? yer = null)
    {
        hedef.UpdateLayout();
        if (PresentationSource.FromVisual(hedef) is null)
        {
            return false;
        }

        var p = hedef.PointToScreen(yer ?? new Point(hedef.ActualWidth / 2, hedef.ActualHeight / 2));
        var n = new EkranNoktasi { X = (int)Math.Round(p.X), Y = (int)Math.Round(p.Y) };
        SetCursorPos(n.X, n.Y);
        // İmlecin yeri değişince Windows fare hareketi iletisi de üretir; sıfırlık bir göreli hareket bunu kesinleştirir.
        mouse_event(0x0001, 0, 0, 0, UIntPtr.Zero);
        await Task.Delay(60);
        // Önceki yerde açılmış bir ipucu balonu o noktayı bir an örtebilir: kapanması beklenir.
        return await KisaBekle(() => GetCursorPos(out var simdi) && Math.Abs(simdi.X - n.X) <= 1 && Math.Abs(simdi.Y - n.Y) <= 1 && GetAncestor(WindowFromPoint(n), 2) == hwnd, 800);
    }

    private static void FareDugmesi(bool bas, bool sag = false) => mouse_event(sag ? (bas ? 0x0008u : 0x0010u) : (bas ? 0x0002u : 0x0004u), 0, 0, 0, UIntPtr.Zero);

    /// <summary>Gerçek fare tıkı (Windows'un giriş kuyruğuna): imleç öğenin üstüne götürülür, düğmeye basılıp bırakılır (kez: art arda kaç kez).</summary>
    private static async Task<bool> GercekTik(IntPtr hwnd, FrameworkElement hedef, int kez = 1, bool sag = false, Point? yer = null, int sonBekleme = 180)
    {
        if (!await FareyiGotur(hwnd, hedef, yer))
        {
            return false;
        }

        await GercekBasBirak(kez, sag, sonBekleme);
        return true;
    }

    /// <summary>İmleç olduğu yerdeyken düğmeye basıp bırakır.</summary>
    private static async Task GercekBasBirak(int kez, bool sag = false, int sonBekleme = 180)
    {
        for (var k = 0; k < kez; k++)
        {
            FareDugmesi(true, sag);
            await Task.Delay(25);
            FareDugmesi(false, sag);
            await Task.Delay(k < kez - 1 ? 45 : sonBekleme);
        }
    }

    private static async Task<bool> KisaBekle(Func<bool> kosul, int ms)
    {
        var saat = Stopwatch.StartNew();
        while (!kosul())
        {
            if (saat.ElapsedMilliseconds > ms)
            {
                return false;
            }

            await Task.Delay(10);
        }

        return true;
    }

    private static void GercekTusBasBirak(byte tus)
    {
        GercekTus(tus, true);
        GercekTus(tus, false);
    }

    /// <summary>Gerçek Ctrl + tuş (Ctrl her durumda bırakılır).</summary>
    private static async Task GercekCtrl(byte tus)
    {
        GercekTus(TusCtrl, true);
        try
        {
            await Task.Delay(40);
            GercekTusBasBirak(tus);
            await Task.Delay(40);
        }
        finally
        {
            GercekTus(TusCtrl, false);
        }

        await Task.Delay(250);
    }

    /// <summary>Gerçek tuş, basılı tutulmuş gibi: üç basış (Windows sonrakileri "yinelenen" sayar), sonra bırakma.</summary>
    private static async Task GercekBasiliTut(byte tus)
    {
        GercekTus(tus, true);
        try
        {
            await Task.Delay(50);
            GercekTus(tus, true);
            await Task.Delay(50);
            GercekTus(tus, true);
            await Task.Delay(50);
        }
        finally
        {
            GercekTus(tus, false);
        }
    }

    /// <summary>
    /// Gerçek fare ve klavye olayları (Windows'un giriş kuyruğuna verilir: imleç gerçekten gider, tık ve tuş pencereye Windows'tan gelir).
    /// Girişte ve çıkışta: "Yer kaplayanlar > Klasörler"; açma ve klasörde gösterme kayıt tutuyor.
    /// </summary>
    private static async Task GercekFareVeKlavye(Rapor r, AnaPencere w, Merkez m, UcDeneme u, string klasor, string ekKlasor, List<string> acilan, List<string> gosterilen)
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(w).Handle;
        var suruklenen = new List<string>();
        var oncekiSurukleyici = w.Surukleyici;
        w.Surukleyici = yol => suruklenen.Add(yol);
        var ciftOlay = 0;
        MouseButtonEventHandler ciftSay = (_, _) => ciftOlay++;
        w.Liste.MouseDoubleClick += ciftSay;
        try
        {
            w.SistemDosyalari(false);
            await Bitsin(w);

            // ---- Benzetilen tıklarla (tık sayacı elle konur): aynı yerde art arda üç çift tık, iç içe klasörlerden dosyaya kadar iner.
            // WPF'in kendi çift tık olayı yalnızca sayacın 2. tıkında gelir; 1.2.0 ona bakıyordu, ikinci ve üçüncü çift tık yutuluyordu.
            w.IcineGir(u.Zincir);
            await Bitsin(w);
            await Task.Delay(150);
            acilan.Clear();
            ciftOlay = 0;
            var zincirAdlar = string.Join("|", Adlar(w));
            var konuldu = true;
            var yerler = new List<string>();
            for (var cift = 0; cift < 3; cift++)
            {
                w.Liste.SelectedIndex = 0;
                konuldu &= SatiraBas(w, 0, cift * 2 + 1) && SatiraBas(w, 0, cift * 2 + 2);
                await Bitsin(w);
                await Task.Delay(120);
                yerler.Add(Path.GetFileName(w.IcKlasor ?? ""));
            }

            if (!konuldu)
            {
                r.Atlandi("benzetilen çift tık zinciri: tık sayacı elle konamadı");
            }
            else
            {
                r.Dogru(zincirAdlar == "Z1|boş" && string.Join(">", yerler) == "Z1>Z2>Z2" && string.Join("|", acilan) == "rauc son.txt" && w.SonTikSayisi == 6,
                    "çift tık (benzetim, tık sayacı 1-2, 3-4, 5-6): aynı yerde art arda üç çift tık iki klasörün içine girip dosyayı açıyor (" + string.Join(">", yerler) + "; açılan: " +
                    string.Join("|", acilan) + "; bu sırada WPF'in kendi çift tık olayı " + ciftOlay.ToString(CultureInfo.InvariantCulture) + " kez geldi)");
            }

            // İki tık arasında liste yenilenirse (disk değişirken canlı yenileme 1,5 sn'de bir olur): öğe aynı yerde duruyorsa çift tık
            // yine sayılır; o yere başka bir öğe geldiyse sayılmaz. Ayrıca: ikinci tık başka satıra; boş yere çift tık.
            w.IcineGir(klasor);
            await Bitsin(w);
            await Task.Delay(150);
            acilan.Clear();
            var proje = Array.IndexOf(Adlar(w), "radeneme Proje");
            if (konuldu && proje >= 0)
            {
                w.Liste.SelectedIndex = 0;
                SatiraBas(w, 0, 1);
                w.Liste.SelectedIndex = 1;
                SatiraBas(w, 1, 2);
                await Task.Delay(80);
                var baskaSatir = acilan.Count == 0 && AyniYol(w.IcKlasor, klasor);

                // Yenilenen liste, aynı öğe aynı yerde: klasörün içine girilir.
                w.Liste.SelectedIndex = proje;
                SatiraBas(w, proje, 1);
                w.Ara(canli: true);
                await Bitsin(w);
                await Task.Delay(80);
                var seciliKaldi = w.Liste.SelectedIndex == proje;
                SatiraBas(w, proje, 2);
                await Bitsin(w);
                await Task.Delay(80);
                var ayniOge = acilan.Count == 0 && AyniYol(w.IcKlasor, Path.Combine(klasor, "radeneme Proje"));
                w.IcineGir(klasor);
                await Bitsin(w);
                await Task.Delay(150);

                // Yenilenen liste, o yerde başka öğe (sıralama değişti): hiçbir şey açılmaz.
                var ilkAd = Adlar(w).FirstOrDefault() ?? "";
                w.Liste.SelectedIndex = 0;
                SatiraBas(w, 0, 1);
                Tikla(w.SiralamaDugmesi(Siralama.Ad));
                await Bitsin(w);
                await Task.Delay(80);
                var yeniAd = Adlar(w).FirstOrDefault() ?? "";
                w.Liste.SelectedIndex = 0;
                SatiraBas(w, 0, 2);
                await Bitsin(w);
                await Task.Delay(80);
                var baskaOge = ilkAd.Length > 0 && yeniAd.Length > 0 && ilkAd != yeniAd && acilan.Count == 0 && AyniYol(w.IcKlasor, klasor);
                Tikla(w.SiralamaDugmesi(Siralama.Boyut));
                await Bitsin(w);
                await Task.Delay(80);

                w.SatiraTiklandi(null, 2);
                await Task.Delay(50);
                r.Dogru(seciliKaldi && ayniOge,
                    "çift tık: iki tık arasında liste yenilense de öğe aynı yerde duruyorsa çift tık sayılıyor (klasörün içine girildi: " + (ayniOge ? "evet" : "HAYIR") + ")");
                r.Dogru(baskaSatir && baskaOge && acilan.Count == 0 && AyniYol(w.IcKlasor, klasor),
                    "çift tık sayılmayanlar: ikinci tık başka satıra gelirse, iki tık arasında o yere başka öğe gelirse ya da boş yere tıklanırsa hiçbir şey açılmıyor (başka satır: " +
                    (baskaSatir ? "tamam" : "AÇILDI") + "; yere gelen başka öğe: " + (baskaOge ? "tamam" : "AÇILDI ya da sıra değişmedi") + " [" + ilkAd + " → " + yeniAd + "])");
            }

            // Basılı tutulan Backspace ve Alt + ↑ (benzetim, "yinelenen" işaretli): bir basamaktan fazla çıkılmaz.
            w.IcineGir(u.Z2);
            await Bitsin(w);
            w.Liste.Focus();
            await Task.Delay(80);
            Tus(w, Key.Back);
            await Bitsin(w);
            var geriYinelendi = TusYinele(w, Key.Back) && TusYinele(w, Key.Back);
            await Bitsin(w);
            await Task.Delay(100);
            var geriSonrasi = w.IcKlasor;
            w.IcineGir(u.Z2);
            await Bitsin(w);
            var altBasildi = AltTus(w, Key.Up);
            await Bitsin(w);
            var altYinelendi = altBasildi && TusYinele(w, Key.Up, alt: true) && TusYinele(w, Key.Up, alt: true);
            await Bitsin(w);
            await Task.Delay(100);
            if (geriYinelendi && altYinelendi)
            {
                r.Dogru(AyniYol(geriSonrasi, u.Z1) && AyniYol(w.IcKlasor, u.Z1),
                    "basılı tutulan Backspace ve Alt + ↑: yalnızca bir üst klasöre çıkılıyor (Backspace: " + geriSonrasi + "; Alt + ↑: " + w.IcKlasor + ")");
            }
            else
            {
                r.Atlandi("basılı tutulan Backspace / Alt + ↑: tuş olayı \"yinelenen\" diye işaretlenemedi");
            }

            // ---- Gerçek fare.
            w.Activate();
            SetForegroundWindow(hwnd);
            await Task.Delay(300);
            w.IcineGir(klasor);
            await Bitsin(w);
            await Task.Delay(200);
            w.Liste.SelectedIndex = -1;
            var satir1 = SatirKabi(w, 1);
            var ulasti = satir1 is not null && await GercekTik(hwnd, satir1) && w.Liste.SelectedIndex == 1;
            if (!ulasti)
            {
                GetCursorPos(out var imlec);
                r.Atlandi("gerçek fare denetimleri: tık pencereye ulaşmadı (pencere önde: " + (GetForegroundWindow() == hwnd ? "evet" : "hayır") + "; imleç " +
                          imlec.X.ToString(CultureInfo.InvariantCulture) + ", " + imlec.Y.ToString(CultureInfo.InvariantCulture) + "; seçili satır " +
                          w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture) + ")");
                return;
            }

            r.Dogru(w.Liste.SelectedItem is SonucSatiri { Ad: "radeneme arşiv.zip" } && w.AcMetni == "Aç" && OdakliSatir(w) == 1,
                "gerçek fare: tek tık satırı seçiyor, klavye odağı o satırda (" + ((w.Liste.SelectedItem as SonucSatiri)?.Ad ?? "seçim yok") + "; odak " + OdakYeri(w) + ")");

            // Sürükleme: satıra basıp fareyi oynatınca o dosyanın sürüklenmesi başlar (bir kez); bırakınca biter.
            suruklenen.Clear();
            var surukleSonuc = "";
            if (await FareyiGotur(hwnd, satir1!))
            {
                GetCursorPos(out var bas);
                FareDugmesi(true);
                try
                {
                    await Task.Delay(80);
                    for (var k = 1; k <= 4; k++)
                    {
                        SetCursorPos(bas.X + (k * 3), bas.Y + (k * 2));
                        mouse_event(0x0001, 0, 0, 0, UIntPtr.Zero);
                        await Task.Delay(50);
                    }
                }
                finally
                {
                    FareDugmesi(false);
                }

                await Task.Delay(150);
                surukleSonuc = string.Join("|", suruklenen.Select(Path.GetFileName));
            }

            r.Esit(surukleSonuc, "radeneme arşiv.zip", "gerçek fare: satıra basıp sürükleyince o dosyanın sürüklenmesi bir kez başlıyor");

            // Listenin boş yerine basıp fareyi satırların üstüne getirmek sürükleme başlatmaz (1.2.0'da seçili dosyanın sürüklenmesi başlıyordu).
            suruklenen.Clear();
            w.Liste.SelectedIndex = 0;
            await Task.Delay(80);
            var bosNokta = new Point(Math.Min(300, w.Liste.ActualWidth / 2), w.Liste.ActualHeight - 12);
            var bosYer = w.Liste.InputHitTest(bosNokta) is not DependencyObject vurulan || !ListeSatirinda(vurulan);
            var satir2 = SatirKabi(w, 2);
            if (bosYer && satir2 is not null && await FareyiGotur(hwnd, w.Liste, bosNokta))
            {
                var hedef = satir2.PointToScreen(new Point(satir2.ActualWidth / 3, satir2.ActualHeight / 2));
                GetCursorPos(out var bas);
                FareDugmesi(true);
                try
                {
                    await Task.Delay(80);
                    for (var k = 1; k <= 5; k++)
                    {
                        SetCursorPos(bas.X + (int)((hedef.X - bas.X) * k / 5), bas.Y + (int)((hedef.Y - bas.Y) * k / 5));
                        mouse_event(0x0001, 0, 0, 0, UIntPtr.Zero);
                        await Task.Delay(50);
                    }

                    SetCursorPos((int)hedef.X + 6, (int)hedef.Y + 5);
                    mouse_event(0x0001, 0, 0, 0, UIntPtr.Zero);
                    await Task.Delay(80);
                }
                finally
                {
                    FareDugmesi(false);
                }

                await Task.Delay(150);
                r.Dogru(suruklenen.Count == 0, "gerçek fare: listenin boş yerine basıp satırların üstüne gelmek sürükleme başlatmıyor (" + string.Join("|", suruklenen.Select(Path.GetFileName)) + ")");
            }
            else
            {
                r.Atlandi("gerçek fare, boş yerden sürükleme: listede boş yer bulunamadı ya da imleç götürülemedi");
            }

            // Çift tık, gerçek fareyle, aynı yerde art arda üç kez: iki klasörün içine girilir, dosya açılır.
            w.IcineGir(u.Zincir);
            await Bitsin(w);
            await Task.Delay(250);
            acilan.Clear();
            ciftOlay = 0;
            var sayaclar = new List<int>();
            var ilkSatir = SatirKabi(w, 0);
            var zincirSonuc = "satır oluşmadı";
            if (ilkSatir is not null && await FareyiGotur(hwnd, ilkSatir))
            {
                await GercekBasBirak(2, sonBekleme: 30);
                await KisaBekle(() => AyniYol(w.IcKlasor, u.Z1) && w.SonArama.IsCompleted, 600);
                sayaclar.Add(w.SonTikSayisi);
                w.Liste.UpdateLayout();
                await GercekBasBirak(2, sonBekleme: 30);
                await KisaBekle(() => AyniYol(w.IcKlasor, u.Z2) && w.SonArama.IsCompleted, 600);
                sayaclar.Add(w.SonTikSayisi);
                w.Liste.UpdateLayout();
                await GercekBasBirak(2, sonBekleme: 250);
                sayaclar.Add(w.SonTikSayisi);
                zincirSonuc = Path.GetFileName(w.IcKlasor ?? "") + "; açılan: " + string.Join("|", acilan);
            }

            r.Dogru(zincirSonuc == "Z2; açılan: rauc son.txt",
                "gerçek fare: aynı yerde art arda üç çift tık iki klasörün içine girip dosyayı açıyor (" + zincirSonuc + "; Windows'un tık sayaçları: " +
                string.Join(", ", sayaclar.Select(s => s.ToString(CultureInfo.InvariantCulture))) + "; WPF'in kendi çift tık olayı " + ciftOlay.ToString(CultureInfo.InvariantCulture) +
                " kez geldi; çift tık süresi " + GetDoubleClickTime().ToString(CultureInfo.InvariantCulture) + " ms)");
            acilan.Clear();

            // "Üst klasör" düğmesi.
            var ustTik = await GercekTik(hwnd, w.UstDugmesi);
            await Bitsin(w);
            await Task.Delay(120);
            r.Dogru(ustTik && AyniYol(w.IcKlasor, u.Z1) && w.Liste.SelectedItem is SonucSatiri { Ad: "Z2" }, "gerçek fare: \"Üst klasör\" düğmesi bir üste çıkarıyor, çıkılan klasör seçili (" + w.YolMetni + ")");

            // Sistem dosyaları düğmesi; "Dosyalar" / "Klasörler".
            w.IcineGir(u.Kok);
            await Bitsin(w);
            await Task.Delay(200);
            var gizliyken = w.Sonuclar.Count + " / " + w.SistemMetni;
            var sistemTik = await GercekTik(hwnd, w.SistemDugmesi);
            await Bitsin(w);
            await Task.Delay(150);
            var acikken = w.Sonuclar.Count + " / " + w.SistemMetni;
            sistemTik &= await GercekTik(hwnd, w.SistemDugmesi);
            await Bitsin(w);
            await Task.Delay(150);
            var beklenenSayi = u.BaglantiVar ? 6 : 5;
            r.Dogru(sistemTik && gizliyken == beklenenSayi + " / 1 sistem öğesi gizli (" + Bicim.Boyut(UcDeneme.SakliBoyut) + ") · göster" && acikken == (beklenenSayi + 1) + " / " + SistemGosteriliyor &&
                    w.Sonuclar.Count == beklenenSayi,
                "gerçek fare: sistem dosyaları düğmesi gösteriyor, yeniden tıklayınca gizliyor (" + gizliyken + " → " + acikken + " → " + w.Sonuclar.Count + " / " + w.SistemMetni + ")");
            var dosyalarTik = await GercekTik(hwnd, w.BoyutTuruDugmesi(false));
            await Bitsin(w);
            await Task.Delay(150);
            var dosyalarda = w.YolMetni.Length == 0;
            dosyalarTik &= await GercekTik(hwnd, w.BoyutTuruDugmesi(true));
            await Bitsin(w);
            await Task.Delay(150);
            r.Dogru(dosyalarTik && dosyalarda && AyniYol(w.YolMetni, u.Kok), "gerçek fare: \"Dosyalar\" ve \"Klasörler\" düğmeleri (klasörlere dönünce: " + w.YolMetni + ")");

            // Sütun başlığı.
            w.IcineGir(klasor);
            await Bitsin(w);
            await Task.Delay(200);
            var baslikTik = await GercekTik(hwnd, w.SiralamaDugmesi(Siralama.Ad));
            await Bitsin(w);
            await Task.Delay(150);
            var adaGore = Adlar(w).FirstOrDefault() + " / " + BaslikYazisi(w, Siralama.Ad);
            baslikTik &= await GercekTik(hwnd, w.SiralamaDugmesi(Siralama.Boyut));
            await Bitsin(w);
            await Task.Delay(150);
            r.Dogru(baslikTik && adaGore == "radeneme arşiv.zip / Ad  ↑" && Adlar(w).FirstOrDefault() == "radeneme Tatil 2024.mp4" && BaslikYazisi(w, Siralama.Boyut) == "Boyut  ↓",
                "gerçek fare: sütun başlığına tıklayınca sıralanıyor (" + adaGore + " → " + Adlar(w).FirstOrDefault() + " / " + BaslikYazisi(w, Siralama.Boyut) + ")");

            // ---- Gerçek klavye (satır fareyle seçildikten sonra).
            acilan.Clear();
            gosterilen.Clear();
            var sifir = SatirKabi(w, 0);
            var klavye = sifir is not null && await GercekTik(hwnd, sifir) && OdakliSatir(w) == 0;
            if (klavye)
            {
                GercekTusBasBirak(TusAsagi);
                await Task.Delay(250);
                klavye = w.Liste.SelectedIndex == 1;
            }

            if (!klavye)
            {
                r.Atlandi("gerçek klavye denetimleri (ek): tuş pencereye ulaşmadı (seçili " + w.Liste.SelectedIndex.ToString(CultureInfo.InvariantCulture) + ", odak " + OdakYeri(w) + ")");
            }
            else
            {
                // Basılı tutulan Enter (Windows yinelenen basışları kendisi işaretler): dosya bir kez açılır.
                await GercekBasiliTut(TusEnter);
                await Task.Delay(250);
                r.Esit(string.Join("|", acilan), "radeneme arşiv.zip", "gerçek klavye: basılı tutulan Enter dosyayı bir kez açıyor");
                acilan.Clear();

                // Ctrl + Enter: klasöründe gösterir.
                await GercekCtrl(TusEnter);
                r.Dogru(acilan.Count == 0 && string.Join("|", gosterilen) == "radeneme arşiv.zip", "gerçek klavye: Ctrl + Enter klasöründe gösteriyor, açmıyor (" + string.Join("|", gosterilen) + ")");
                gosterilen.Clear();

                // Ctrl + C: tam yol panoya.
                r.BeklenenHatalar.Add("HATA Pano");
                await GercekCtrl(0x43);
                var beklenenYol = Path.Combine(klasor, "radeneme arşiv.zip");
                string pano;
                try
                {
                    pano = Clipboard.ContainsText() ? Clipboard.GetText() : "(panoda yazı yok)";
                }
                catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or InvalidOperationException)
                {
                    pano = "(pano okunamadı: " + ex.Message + ")";
                }

                if (w.SecimMetni.StartsWith("Panoya kopyalanamadı", StringComparison.Ordinal))
                {
                    r.Yaz("Gerçek klavye, Ctrl + C: bu makinede pano kullanılamadı (program bunu söyledi: \"" + w.SecimMetni + "\")");
                }
                else
                {
                    r.Dogru(w.SecimMetni == "Kopyalandı: " + beklenenYol && string.Equals(pano, beklenenYol, StringComparison.Ordinal),
                        "gerçek klavye: Ctrl + C tam yolu panoya kopyalıyor (\"" + w.SecimMetni + "\"; pano: " + pano + ")");
                }

                // Liste odaktayken yazılan harf arama kutusuna gider; Esc temizler; Ctrl + F arama kutusuna döner.
                GercekTusBasBirak(0x4B);
                await Task.Delay(500);
                await Bitsin(w);
                var yazilan = w.AramaKutusu.Text;
                var kutuda = w.AramaKutusu.IsKeyboardFocused;
                GercekTusBasBirak(TusEsc);
                await Task.Delay(400);
                await Bitsin(w);
                r.Dogru(string.Equals(yazilan, "k", StringComparison.OrdinalIgnoreCase) && kutuda && w.AramaKutusu.Text.Length == 0 && w.AramaKutusu.IsKeyboardFocused && AyniYol(w.IcKlasor, klasor),
                    "gerçek klavye: liste seçiliyken yazılan harf arama kutusuna gidiyor, Esc kutuyu temizliyor (yazılan: \"" + yazilan + "\"; odak " + OdakYeri(w) + ")");
                await YazAsync(w, "ra");
                sifir = SatirKabi(w, 0);
                if (sifir is not null && await GercekTik(hwnd, sifir) && OdakliSatir(w) == 0)
                {
                    await GercekCtrl(0x46);
                    r.Dogru(w.AramaKutusu.IsKeyboardFocused && w.AramaKutusu.SelectedText == "ra", "gerçek klavye: Ctrl + F arama kutusuna dönüyor, yazı seçili (odak " + OdakYeri(w) + ")");
                }

                await YazAsync(w, "");

                // Basılı tutulan Backspace: yalnızca bir üst klasöre çıkılır.
                w.IcineGir(u.Z2);
                await Bitsin(w);
                await Task.Delay(200);
                sifir = SatirKabi(w, 0);
                if (sifir is not null && await GercekTik(hwnd, sifir) && OdakliSatir(w) == 0)
                {
                    await GercekBasiliTut(TusGeri);
                    await Task.Delay(400);
                    await Bitsin(w);
                    r.Dogru(AyniYol(w.IcKlasor, u.Z1), "gerçek klavye: basılı tutulan Backspace yalnızca bir üst klasöre çıkarıyor (" + w.YolMetni + ")");
                }
            }

            // Sağ tık: satırı seçer, menü açılır; ilk satırı klasörde "İçine gir", dosyada "Aç". (En sonda: açık menü fareyi yakalar.)
            w.IcineGir(klasor);
            await Bitsin(w);
            await Task.Delay(200);
            var menu = w.Liste.ContextMenu!;
            var sagSonuc = new List<string>();
            foreach (var ad in new[] { "radeneme Proje", "radeneme Fatura Ocak.pdf" })
            {
                var kap = SatirKabi(w, Array.IndexOf(Adlar(w), ad));
                if (kap is null || !await GercekTik(hwnd, kap, sag: true, sonBekleme: 60))
                {
                    sagSonuc.Add(ad + ": tıklanamadı");
                    continue;
                }

                var acildi = await KisaBekle(() => menu.IsOpen, 1500);
                sagSonuc.Add(((w.Liste.SelectedItem as SonucSatiri)?.Ad ?? "seçim yok") + ": " + (acildi ? w.MenuAcMetni : "menü açılmadı"));
                menu.IsOpen = false;
                await Task.Delay(250);
            }

            r.Esit(string.Join("; ", sagSonuc), "radeneme Proje: İçine gir; radeneme Fatura Ocak.pdf: Aç", "gerçek fare: sağ tık satırı seçiyor, menünün ilk satırı klasörde \"İçine gir\", dosyada \"Aç\"");
            r.Dogru(!menu.IsOpen && acilan.Count == 0 && AyniYol(w.IcKlasor, klasor), "sağ tık menüsü kapatılınca hiçbir şey açılmadı, klasör değişmedi");

            // ---- Windows'un menü kipi (Alt'a tek başına basılınca: sonraki tuş pencerenin sistem menüsüne gider). Önce bu makinede kipin
            // oluşup oluşmadığı (ölçülebildiği) yoklanır; sonra programın önlemi: işlenen Alt + ↑'dan hemen sonra gelen menü isteği yutulur.
            const int SistemKomutu = 0x0112;
            var tusMenusu = new IntPtr(0xF100);
            async Task<bool> MenuyeGirdiMi()
            {
                await Task.Delay(300);
                var girdi = MenuKipinde();
                if (girdi)
                {
                    IletiGonder(hwnd, 0x001F, IntPtr.Zero, IntPtr.Zero);
                    await Task.Delay(250);
                }

                return girdi;
            }

            w.AramaKutusu.Focus();
            await Task.Delay(100);
            GercekTus(TusAlt, true);
            try
            {
                await Task.Delay(60);
            }
            finally
            {
                GercekTus(TusAlt, false);
            }

            var altKip = await MenuyeGirdiMi();
            IletiBirak(hwnd, SistemKomutu, tusMenusu, IntPtr.Zero);
            var istekKip = await MenuyeGirdiMi();
            r.Yaz("Yoklama (menü kipi bu makinede oluşuyor mu): yalnız Alt'a basıp bırakınca " + (altKip ? "oluştu" : "oluşmadı") + "; pencereye doğrudan menü isteği verilince " +
                  (istekKip ? "oluştu" : "oluşmadı"));
            w.IcineGir(u.Z2);
            await Bitsin(w);
            w.AramaKutusu.Focus();
            await Task.Delay(100);
            if (AltTus(w, Key.Up))
            {
                await Bitsin(w);
                IletiBirak(hwnd, SistemKomutu, tusMenusu, IntPtr.Zero);
                var yutulmadi = await MenuyeGirdiMi();
                if (istekKip)
                {
                    r.Dogru(!yutulmadi && AyniYol(w.IcKlasor, u.Z1), "menü kipi önlemi: işlenen Alt + ↑'dan hemen sonra gelen menü isteği yutuluyor (aynı istek başka zaman menü kipini açıyor)");
                }
                else
                {
                    r.Yaz("Menü kipi önlemi: bu makinede menü isteği menü kipini açmadığı için önlem sınanamadı (Alt + ↑ sonrası kip: " + (yutulmadi ? "açıldı" : "açılmadı") + ")");
                }
            }

            r.Dogru(!MenuKipinde(), "menü kipi denemelerinden sonra pencere menü kipinde değil");
        }
        finally
        {
            w.Liste.MouseDoubleClick -= ciftSay;
            w.Surukleyici = oncekiSurukleyici;
            if (w.Liste.ContextMenu is { IsOpen: true } acikMenu)
            {
                acikMenu.IsOpen = false;
            }
        }

        // Çıkış durumu: klasörler, boyuta göre, sistem dosyaları gizli, süzgeç boş.
        await YazAsync(w, "");
        if (BaslikYazisi(w, Siralama.Boyut) != "Boyut  ↓")
        {
            w.GorunumDugmesi(Gorunum.Ara);
            await Bitsin(w);
            w.GorunumDugmesi(Gorunum.YerKaplayanlar);
            await Bitsin(w);
        }

        w.BoyutTuruSec(true);
        await Bitsin(w);
        w.SistemDosyalari(false);
        await Bitsin(w);
        w.IcineGir(ekKlasor);
        await Bitsin(w);
    }

    private static bool ListeSatirinda(DependencyObject o)
    {
        for (var d = o; d is not null; d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
        {
            if (d is ListBoxItem)
            {
                return true;
            }
        }

        return false;
    }
}
