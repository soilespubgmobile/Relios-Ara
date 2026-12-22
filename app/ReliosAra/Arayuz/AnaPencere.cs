using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ReliosAra.Cekirdek;

namespace ReliosAra.Arayuz;

/// <summary>Görünüm: arama, son değişenler, yer kaplayanlar, kopyalar.</summary>
internal enum Gorunum
{
    Ara,
    SonDegisenler,
    YerKaplayanlar,
    Kopyalar,
}

/// <summary>
/// Ana pencere: üstte arama kutusu, altında görünüm ve tür seçimi, ortada sonuçlar, altta seçili öğenin işlemleri ve dizinin durumu.
/// </summary>
internal sealed class AnaPencere : Window
{
    /// <summary>Son değişenler ve yer kaplayanlarda gösterilen en çok öğe.</summary>
    internal const int SinirliListe = 1000;

    private const string SistemIpucu = "Windows'un ve programların kendi dosyaları: Windows, Program Files, AppData, gizli dosyalar, noktayla başlayan klasörler…\n" +
                                       "Seçimin bütün görünümlerde geçerli olur (program kapanana kadar).";

    /// <summary>Sonuçlar gelmeden basılan Enter, sonuçlar en geç bu sürede gelirse işlenir.</summary>
    private static readonly TimeSpan BekleyenEnterSuresi = TimeSpan.FromSeconds(4);

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private readonly Merkez _merkez;
    private readonly TextBox _kutu;
    private readonly TextBlock _ipucu;
    private readonly Grid _kutuAlani;
    private readonly Button _temizle;
    private readonly ListBox _liste;
    private readonly SonucListesi _sonuclar = new();
    private readonly TextBlock _bosYazi;
    private readonly Border _bosKutu;
    private readonly TextBlock _sonucYazi;
    private readonly TextBlock _dizinYazi;
    private readonly FrameworkElement _donen;
    private readonly TextBlock _secimYazi;
    private readonly StackPanel _islemler;
    private readonly StackPanel _turler;
    private readonly RadioButton _turKlasor;
    private readonly RadioButton _turTumu;
    private readonly StackPanel _boyutTurleri;
    private readonly StackPanel _tarihler;
    private readonly StackPanel _boyutlar;
    private readonly FrameworkElement _filtreSatiri;
    private readonly Button _sistemDugmesi;
    private readonly Button _klasorDugmesi;
    private readonly Button _acDugmesi;
    private readonly TextBlock _acYazi;
    private readonly TextBlock _sistemYazi;
    private readonly TextBlock _surumYazi;
    private readonly FrameworkElement _yolSatiri;
    private readonly FrameworkElement _yolAlani;
    private readonly Button _ustDugmesi;
    private readonly TextBlock _yolYazi;
    private readonly FrameworkElement _altCubuk;
    private readonly FrameworkElement _durumAlani;
    private readonly Dictionary<Siralama, Button> _baslikDugmeleri = new();
    private MenuItem? _menuAc;
    private readonly Dictionary<string, int[]> _karsilastirmalar = new();
    private readonly Dictionary<Siralama, TextBlock> _basliklar = new();
    private readonly RadioButton[] _gorunumDugmeleri = new RadioButton[4];
    private readonly Dictionary<byte, RadioButton> _turDugmeleri = new();
    private readonly DispatcherTimer _gecikme;
    private readonly DispatcherTimer _durumSaati;
    private readonly DispatcherTimer _canliYenile;
    private CancellationTokenSource? _aramaIptal;
    private Gorunum _gorunum = Gorunum.Ara;
    private byte _tur = 255;
    private bool _klasorBoyutlari;
    private Siralama _siralama = Siralama.Ad;
    private bool _azalan;
    private Point? _surukleBas;
    private long _gosterilenSurum = -1;
    private Dizin? _gosterilenDizin;
    /// <summary>Son başlatılan aramanın dizini (arama sürüyorsa: sonuçları beklenen dizin).</summary>
    private Dizin? _arananDizin;
    private TimeSpan _sonAramaSuresi;
    private DateTime _sonCanliYenileme = DateTime.MinValue;
    private int _tarih;
    private int _boyutSiniri;
    /// <summary>
    /// Sistem dosyaları için kullanıcının seçimi, görünüm başına (düğmeye basınca; yalnızca o görünümde geçerli, program kapanana kadar).
    /// Seçilmemiş görünüm kendi öntanımlısındadır: yer kaplayanlarda gösterilir (yer hesabı eksik kalmasın), öbürlerinde gizlidir.
    /// Eskiden seçim bütün görünümlere geçiyordu: aramada "göster" denince son değişenler ve kopyalar Windows'un dosyalarıyla doluyor,
    /// ardından "gizle" denince yer kaplayanlardaki toplamlar da eksik görünüyordu; öntanımlılara ancak program kapanınca dönülüyordu.
    /// </summary>
    private readonly Dictionary<Gorunum, bool> _sistemSecimi = new();

    /// <summary>Klasörlerde gezerken arama kutusu, son klasör değişiminden beri boş ve hiç yazılmadı (Backspace orada da üst klasöre çıkar).</summary>
    private bool _kutuBosKaldi = true;

    /// <summary>Gizlenen sistem dosyası sayısı; -1: sayılmadı (gizli olabilir).</summary>
    private int _gizliSistem;

    /// <summary>Klasörün içindekilerde gizlenen sistem öğelerinin kapladığı yer; -1: yok / hesaplanmadı.</summary>
    private long _gizliBoyut = -1;

    /// <summary>"Yer kaplayanlar > Klasörler"de içindekileri gösterilen klasörün yolu; null: diskin kökü.</summary>
    private string? _icKlasor;

    /// <summary>Üst klasöre çıkılınca, sonuçlar gelince seçilecek öğe (çıkılan klasör).</summary>
    private string? _secilecekYol;

    /// <summary>Klasör yolu satırındaki yolun tamamı (dar yerde baştan kısaltılarak gösterilir).</summary>
    private string _yolTam = "";

    /// <summary>Çift tıkın ilk tıkının geldiği satır (bkz. SatiraTiklandi).</summary>
    private SonucSatiri? _ilkTik;

    /// <summary>Son aramanın yapıldığı andaki durum (dizin açılıyor mu, hazır mı): değişince yazılar yeniden yazılır.</summary>
    private (bool Aciliyor, bool Hazir) _gosterilenHal;
    private bool _gosterilenDenetim;

    /// <summary>Son basılan tuş, işlenen Alt + ↑ idi: ardından Alt bırakılınca pencere Windows'un menü kipine girmez (bkz. PencereIletisi).</summary>
    private bool _altYukariIslendi;
    private List<int[]> _gruplar = new();
    private Dictionary<int, int> _grupNo = new();

    /// <summary>Gösterilen kopya gruplarının bilinen karşılaştırma sonuçları (grup sırası → dosya başına sınıf; null: bilinmiyor).</summary>
    private readonly Dictionary<int, int[]?> _grupSinifi = new();
    private CancellationTokenSource? _karsilastirmaIptal;
    private string? _karsilastirilan;
    private string? _seciliGrup;
    private readonly System.Diagnostics.Stopwatch _enterSaati = new();
    private bool _aramaBekliyor;
    private int _bekleyenEnter;

    public AnaPencere(Merkez merkez)
    {
        _merkez = merkez;
        Parca.PencereyiHazirla(this, Sabitler.Ad, boyutlanir: true);
        MinWidth = 860;
        MinHeight = 560;
        // Küçük ekranda ya da büyütülmüş ölçekte pencere ekranın çalışma alanından büyük açılmaz (eskiden 1366 × 768 ekranda ya da %150
        // ölçekli 1920 × 1080'de başlık düğmeleri ve alt çubuk ekranın dışında kalıyordu).
        var alan = SystemParameters.WorkArea;
        Width = Math.Max(MinWidth, Math.Min(1180, alan.Width));
        Height = Math.Max(MinHeight, Math.Min(780, alan.Height));
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        // ---------- arama kutusu ----------
        _kutu = new TextBox { Style = Parca.Stil("AramaKutusu") };
        System.Windows.Automation.AutomationProperties.SetName(_kutu, "Ara");
        _ipucu = Parca.Yazi("Dosya ya da klasör adı yaz…", 15, "Yazi4");
        _ipucu.IsHitTestVisible = false;
        _ipucu.Margin = new Thickness(45, 0, 44, 0);
        var buyutec = Parca.Simge(Parca.SAra, 16, "Yazi3");
        buyutec.HorizontalAlignment = HorizontalAlignment.Left;
        buyutec.Margin = new Thickness(16, 0, 0, 0);
        buyutec.IsHitTestVisible = false;
        _temizle = new Button
        {
            Style = Parca.Stil("Sade"),
            Content = Parca.Simge(Parca.SKapat, 10, "Yazi3"),
            Width = 32,
            Height = 32,
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 0, 8, 0),
            ToolTip = "Temizle (Esc)",
            Visibility = Visibility.Collapsed,
            Focusable = false,
        };
        System.Windows.Automation.AutomationProperties.SetName(_temizle, "Temizle");
        _temizle.Click += (_, _) =>
        {
            _kutu.Clear();
            _kutu.Focus();
        };
        var kutuAlani = new Grid();
        kutuAlani.Children.Add(_kutu);
        kutuAlani.Children.Add(_ipucu);
        kutuAlani.Children.Add(buyutec);
        kutuAlani.Children.Add(_temizle);
        _kutuAlani = kutuAlani;
        // İpucu yazısı, yazılan metnin başladığı yere tam hizalansın (yazı tipinin ve kutunun iç boşluğundan bağımsız).
        _kutu.Loaded += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(IpucunuHizala));
        _kutu.TextChanged += (_, _) =>
        {
            _ipucu.Visibility = _kutu.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            _temizle.Visibility = _kutu.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (_kutu.Text.Length > 0)
            {
                _kutuBosKaldi = false;
            }

            // Yazılanın sonuçları gelene kadar listede eski sonuçlar durur (bkz. EnterBas); yeni yazı, bekleyen Enter'ı da bırakır.
            _aramaBekliyor = true;
            _bekleyenEnter = 0;
            _secilecekYol = null;
            _gecikme!.Stop();
            _gecikme.Start();
        };

        // ---------- görünüm ve tür ----------
        var gorunumler = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (g, ad, ipucu) in new[]
                 {
                     (Gorunum.Ara, "Ara", "Adında yazdıkların geçen dosya ve klasörler"),
                     (Gorunum.SonDegisenler, "Son değişenler", "En son kaydedilen ya da değişen dosyalar (sistem dosyaları gizli; alttaki düğmeyle gösterilir)"),
                     (Gorunum.YerKaplayanlar, "Yer kaplayanlar", "En büyük dosyalar; ya da klasör klasör gezerek neyin yer kapladığı"),
                     (Gorunum.Kopyalar, "Kopyalar", "Aynı ad ve boyuttaki dosyalar; birini seçince grubun içerikleri karşılaştırılır"),
                 })
        {
            var r = Secenek(ad, "gorunum", g == _gorunum, ipucu);
            _gorunumDugmeleri[(int)g] = r;
            var secilen = g;
            r.Checked += (_, _) => GorunumSec(secilen);
            gorunumler.Children.Add(r);
        }

        _turler = new StackPanel { Orientation = Orientation.Horizontal };
        _turTumu = null!;
        _turKlasor = null!;
        foreach (var (t, ad) in new (byte, string)[] { (255, "Tümü"), (Turler.Klasor, "Klasör"), (Turler.Video, "Video"), (Turler.Resim, "Resim"), (Turler.Ses, "Ses"), (Turler.Belge, "Belge"), (Turler.Arsiv, "Arşiv"), (Turler.Program, "Program") })
        {
            var r = Secenek(ad, "tur", t == 255, null, kucuk: true);
            var secilen = t;
            r.Checked += (_, _) =>
            {
                _tur = secilen;
                _bekleyenEnter = 0;
                Ara();
            };
            _turler.Children.Add(r);
            _turDugmeleri[t] = r;
            if (t == 255)
            {
                _turTumu = r;
            }
            else if (t == Turler.Klasor)
            {
                _turKlasor = r;
            }
        }

        _boyutTurleri = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (k, ad, ipucu) in new[]
                 {
                     (false, "Dosyalar", "Diskteki en büyük dosyalar"),
                     (true, "Klasörler", "Klasör klasör: bulunduğun klasörün içindekiler, boyuta göre. Bir klasöre girmek için çift tıkla ya da Enter."),
                 })
        {
            var r = Secenek(ad, "boyut", !k, ipucu, kucuk: true);
            var secilen = k;
            r.Checked += (_, _) =>
            {
                _klasorBoyutlari = secilen;
                _secilecekYol = null;
                _bekleyenEnter = 0;
                GezginiYaz();
                Ara();
            };
            _boyutTurleri.Children.Add(r);
        }

        var turKap = Kap(_turler);
        var boyutKap = Kap(_boyutTurleri);
        boyutKap.Visibility = Visibility.Collapsed;
        var sagSecim = new Grid { HorizontalAlignment = HorizontalAlignment.Right };
        sagSecim.Children.Add(turKap);
        sagSecim.Children.Add(boyutKap);
        _turler.Tag = turKap;
        _boyutTurleri.Tag = boyutKap;
        var secimSatiri = new DockPanel { Margin = new Thickness(0, 12, 0, 12) };
        var gorunumKap = Kap(gorunumler);
        DockPanel.SetDock(gorunumKap, Dock.Left);
        secimSatiri.Children.Add(gorunumKap);
        secimSatiri.Children.Add(sagSecim);

        // ---------- tarih ve boyut (arama görünümünde) ----------
        _tarihler = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (k, ad) in new[] { (0, "Her zaman"), (1, "Bugün"), (2, "Bu hafta"), (3, "Bu ay"), (4, "Bu yıl") })
        {
            var r = Secenek(ad, "tarih", k == 0, k == 0 ? "Değiştirilme tarihine bakılmaz" : "Bu süre içinde değişenler", kucuk: true);
            var secilen = k;
            r.Checked += (_, _) =>
            {
                _tarih = secilen;
                _bekleyenEnter = 0;
                Ara();
            };
            _tarihler.Children.Add(r);
        }

        _boyutlar = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (k, ad) in new[] { (0, "Her boyut"), (1, "100 MB+"), (2, "1 GB+") })
        {
            var r = Secenek(ad, "boyutSiniri", k == 0, k == 0 ? "Boyuta bakılmaz" : "Bundan büyük dosyalar (klasörler gösterilmez)", kucuk: true);
            var secilen = k;
            r.Checked += (_, _) =>
            {
                _boyutSiniri = secilen;
                _bekleyenEnter = 0;
                Ara();
            };
            _boyutlar.Children.Add(r);
        }

        StackPanel Etiketli(string etiket, StackPanel secenekler)
        {
            var yazi = Parca.Yazi(etiket, 12.5, "Yazi3");
            yazi.VerticalAlignment = VerticalAlignment.Center;
            yazi.Margin = new Thickness(2, 0, 10, 0);
            var s = new StackPanel { Orientation = Orientation.Horizontal };
            s.Children.Add(yazi);
            s.Children.Add(Kap(secenekler));
            return s;
        }

        var filtreSatiri = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var tarihAlani = Etiketli("Değiştirilme", _tarihler);
        DockPanel.SetDock(tarihAlani, Dock.Left);
        var boyutAlani = Etiketli("Boyut", _boyutlar);
        boyutAlani.HorizontalAlignment = HorizontalAlignment.Right;
        filtreSatiri.Children.Add(tarihAlani);
        filtreSatiri.Children.Add(boyutAlani);
        _filtreSatiri = filtreSatiri;

        // ---------- klasör yolu (yer kaplayanlar > klasörler) ----------
        _ustDugmesi = Parca.Dugme("Üst klasör", "KucukIkincil", (_, _) => UstKlasor(), Parca.SYukari);
        _ustDugmesi.Height = 30;
        _ustDugmesi.Focusable = false;
        _ustDugmesi.IsEnabled = false;
        _ustDugmesi.ToolTip = "Bir üst klasöre çık (Alt + ↑; liste seçiliyken Backspace)";
        _yolYazi = Parca.Yazi("", 13, "Yazi2");
        _yolYazi.TextTrimming = TextTrimming.CharacterEllipsis;
        _yolYazi.Margin = new Thickness(12, 0, 0, 0);
        // Yol sığmıyorsa baştan kısaltılır (bkz. YoluSigdir): pencere daralıp genişledikçe yeniden.
        var yolAlani = new Border { Child = _yolYazi };
        yolAlani.SizeChanged += (_, _) => YoluSigdir();
        _yolAlani = yolAlani;
        var yolSatiri = new DockPanel { Margin = new Thickness(0, 0, 0, 12), LastChildFill = true, Visibility = Visibility.Collapsed };
        DockPanel.SetDock(_ustDugmesi, Dock.Left);
        yolSatiri.Children.Add(_ustDugmesi);
        yolSatiri.Children.Add(yolAlani);
        _yolSatiri = yolSatiri;
        var secimAlani = new StackPanel();
        secimAlani.Children.Add(secimSatiri);
        secimAlani.Children.Add(filtreSatiri);
        secimAlani.Children.Add(yolSatiri);

        // ---------- sonuçlar ----------
        var baslik = new Grid { Margin = new Thickness(10, 0, 14, 0), Height = 34 };
        foreach (var w in new[] { new GridLength(26), new GridLength(2, GridUnitType.Star), new GridLength(3, GridUnitType.Star), new GridLength(96), new GridLength(150) })
        {
            baslik.ColumnDefinitions.Add(new ColumnDefinition { Width = w, MinWidth = w.IsStar ? 120 : 0 });
        }

        foreach (var (s, ad, sutun, sag) in new[] { (Siralama.Ad, "Ad", 1, false), (Siralama.Klasor, "Klasör", 2, false), (Siralama.Boyut, "Boyut", 3, true), (Siralama.Tarih, "Değiştirilme", 4, true) })
        {
            var yazi = Parca.Yazi(ad, 12.5, "Yazi3");
            var b = new Button
            {
                Style = Parca.Stil("Sade"),
                Content = yazi,
                Height = 28,
                Padding = new Thickness(0),
                HorizontalAlignment = sag ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                Focusable = false,
                ToolTip = "Bu sütuna göre sırala (yeniden tıklayınca ters)",
            };
            System.Windows.Automation.AutomationProperties.SetName(b, "Sırala: " + ad);
            var secilen = s;
            b.Click += (_, _) => SiralamaSec(secilen);
            Grid.SetColumn(b, sutun);
            baslik.Children.Add(b);
            _basliklar[s] = yazi;
            _baslikDugmeleri[s] = b;
        }

        _liste = new ListBox
        {
            Style = Parca.Stil("SonucListesi"),
            ItemContainerStyle = Parca.Stil("SonucSatiri"),
            ItemTemplate = (DataTemplate)Application.Current.FindResource("SonucSablonu"),
            ItemsSource = _sonuclar,
            SelectionMode = SelectionMode.Single,
        };
        System.Windows.Automation.AutomationProperties.SetName(_liste, "Sonuçlar");
        // Çift tık (bkz. SatiraTiklandi). Satır, tıkı işleyip seçildikten sonra (olay "işlendi" olsa da) buraya gelir.
        _liste.AddHandler(UIElement.MouseLeftButtonDownEvent, new MouseButtonEventHandler((_, e) =>
            SatiraTiklandi(e.OriginalSource is DependencyObject o && Ust<ListBoxItem>(o) is { } li ? _liste.ItemContainerGenerator.ItemFromContainer(li) as SonucSatiri : null, e.ClickCount)),
            handledEventsToo: true);
        _liste.SelectionChanged += (_, _) => SecimDegisti();
        // Sürükleme yalnızca bir satıra basılarak başlar; düğme bırakılınca unutulur (eskiden unutulmuyordu: sonradan listenin dışında bir
        // yere basıp fareyi satırların üstünden geçirmek seçili dosyanın sürüklenmesini başlatabiliyordu).
        _liste.PreviewMouseLeftButtonDown += (_, e) => _surukleBas = e.OriginalSource is DependencyObject o && Ust<ListBoxItem>(o) is not null ? e.GetPosition(_liste) : (Point?)null;
        _liste.PreviewMouseLeftButtonUp += (_, _) => _surukleBas = null;
        _liste.PreviewMouseMove += SurukleBirak;
        _liste.ContextMenu = SagTikMenusu();
        _liste.ContextMenuOpening += (_, e) =>
        {
            if (Secili is not { } s)
            {
                e.Handled = true;
                return;
            }

            if (_menuAc is not null)
            {
                _menuAc.Header = IcineGirilir(s) ? "İçine gir" : "Aç";
            }
        };
        _bosYazi = Parca.Yazi("", 14, "Yazi3", sar: true);
        _bosYazi.TextAlignment = TextAlignment.Center;
        _bosYazi.MaxWidth = 560;
        _bosYazi.LineHeight = 22;
        _bosKutu = new Border { Child = _bosYazi, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        var listeAlani = new Grid();
        listeAlani.Children.Add(_liste);
        listeAlani.Children.Add(_bosKutu);
        var ince = new Border { Height = 1, Background = Parca.F("CizgiInce"), Margin = new Thickness(0, 0, 0, 2) };
        var sonucIc = new DockPanel();
        DockPanel.SetDock(baslik, Dock.Top);
        DockPanel.SetDock(ince, Dock.Top);
        sonucIc.Children.Add(baslik);
        sonucIc.Children.Add(ince);
        sonucIc.Children.Add(listeAlani);
        var sonucKart = Parca.Kart(sonucIc, dolgu: new Thickness(6, 4, 6, 6));
        sonucKart.Margin = new Thickness(0);

        // ---------- alt çubuk ----------
        _secimYazi = Parca.Yazi("", 12.5, "Yazi3");
        _secimYazi.TextTrimming = TextTrimming.CharacterEllipsis;
        var ac = Parca.Dugme("Aç", "KucukBirincil", (_, _) => SeciliyiAc(), Parca.SAc);
        ac.ToolTip = "Varsayılan programla aç (Enter, çift tık)";
        var klasor = Parca.Dugme("Klasörünü aç", "KucukIkincil", (_, _) => SeciliKlasor(), Parca.SKlasor);
        klasor.ToolTip = "Gezgin'de, seçili olarak göster (Ctrl + Enter)";
        _klasorDugmesi = klasor;
        var kopya = Parca.Dugme("Yolu kopyala", "KucukIkincil", (_, _) => YoluKopyala(), Parca.SKopya);
        kopya.ToolTip = "Tam yolu panoya kopyala (Ctrl + C)";
        // Pencerenin öbür düğmeleri gibi klavye odağını almazlar: fareyle tıklanınca odak listede kalır (ok tuşları gezinmeyi sürdürür;
        // eskiden odak düğmeye geçiyordu). Klavyeden karşılıkları: Enter, Ctrl + Enter, Ctrl + C.
        ac.Focusable = false;
        klasor.Focusable = false;
        kopya.Focusable = false;
        _acDugmesi = ac;
        _acYazi = (TextBlock)((StackPanel)ac.Content).Children[1];
        _islemler = Parca.Yan(8, ac, klasor, kopya);
        _islemler.Visibility = Visibility.Collapsed;
        _islemler.Margin = new Thickness(0, 0, 14, 0);
        _sonucYazi = Parca.Yazi("", 12.5, "Yazi2");
        _sistemYazi = Parca.Yazi("", 12.5, "Vurgu");
        _sistemDugmesi = new Button
        {
            Style = Parca.Stil("Sade"),
            Content = _sistemYazi,
            Height = 22,
            Padding = new Thickness(6, 0, 6, 0),
            Margin = new Thickness(6, 0, 0, 0),
            Focusable = false,
            Visibility = Visibility.Collapsed,
            ToolTip = SistemIpucu,
        };
        System.Windows.Automation.AutomationProperties.SetName(_sistemDugmesi, "Sistem dosyaları");
        _sistemDugmesi.Click += (_, _) => SistemDosyalari(!SistemGosteriliyor(_gorunum));
        _dizinYazi = Parca.Yazi("", 12.5, "Yazi3");
        _donen = Parca.Donen(12, "Vurgu");
        _donen.Margin = new Thickness(0, 0, 6, 0);
        _donen.Visibility = Visibility.Collapsed;
        var yenile = new Button
        {
            Style = Parca.Stil("Sade"),
            Content = Parca.Simge(Parca.SYenile, 12, "Yazi2"),
            Width = 30,
            Height = 28,
            Padding = new Thickness(0),
            Margin = new Thickness(6, 0, 0, 0),
            ToolTip = "Diski yeniden tara (F5)",
            Focusable = false,
        };
        System.Windows.Automation.AutomationProperties.SetName(yenile, "Yeniden tara");
        yenile.Click += (_, _) => YenidenTara();
        var durumSatiri = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
        durumSatiri.Children.Add(_donen);
        durumSatiri.Children.Add(_dizinYazi);
        durumSatiri.Children.Add(yenile);
        _durumAlani = durumSatiri;
        // Hangi sürümün açık olduğu (eski exe ile yenisi karışmasın).
        _surumYazi = Parca.Yazi("sürüm " + Sabitler.Surum, 12, "Yazi4");
        _surumYazi.Margin = new Thickness(14, 0, 8, 0);
        _surumYazi.ToolTip = Sabitler.Ad + " " + Sabitler.Surum;
        // Alt çubuk iki satırdır. Üstte: solda sonuç sayısı ve sistem dosyaları düğmesi, sağda dizinin durumu. Altta: solda seçili öğenin
        // işlemleri ve yolu, sağda sürüm. 1.2.0'da hepsi tek satırdaydı: bir satır seçilince işlem düğmeleri, sonuç yazısına ve sistem
        // dosyaları düğmesine kalan yeri daraltıyor, "göster" / "gizle" kesiliyor, tıklanamıyordu (dar pencerede; kopyalar görünümünde
        // öntanımlı genişlikte de). Sonuç yazısı ve düğme yan yana sığmazsa düğme alt satıra iner; yazılar "…" ile kısalırsa tamamı
        // ipucundadır. Alttaki satırın yüksekliği sabittir: bir satır seçilince (işlem düğmeleri görününce) liste kaymaz.
        var sonucSatiri = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _sonucYazi.VerticalAlignment = VerticalAlignment.Center;
        _sonucYazi.TextTrimming = TextTrimming.CharacterEllipsis;
        _sistemYazi.TextTrimming = TextTrimming.CharacterEllipsis;
        sonucSatiri.Children.Add(_sonucYazi);
        sonucSatiri.Children.Add(_sistemDugmesi);
        var ustSatir = new DockPanel { LastChildFill = true, MinHeight = 28 };
        DockPanel.SetDock(durumSatiri, Dock.Right);
        ustSatir.Children.Add(durumSatiri);
        ustSatir.Children.Add(sonucSatiri);
        var altSatir = new DockPanel { LastChildFill = true, Height = 34, Margin = new Thickness(0, 4, 0, 0) };
        DockPanel.SetDock(_surumYazi, Dock.Right);
        DockPanel.SetDock(_islemler, Dock.Left);
        altSatir.Children.Add(_surumYazi);
        altSatir.Children.Add(_islemler);
        altSatir.Children.Add(_secimYazi);
        var alt = new StackPanel { Margin = new Thickness(2, 8, 0, 0) };
        alt.Children.Add(ustSatir);
        alt.Children.Add(altSatir);
        _altCubuk = alt;

        var kok = new Grid { Margin = new Thickness(16, 4, 16, 14) };
        kok.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        kok.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        kok.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        kok.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(kutuAlani, 0);
        Grid.SetRow(secimAlani, 1);
        Grid.SetRow(sonucKart, 2);
        Grid.SetRow(alt, 3);
        kok.Children.Add(kutuAlani);
        kok.Children.Add(secimAlani);
        kok.Children.Add(sonucKart);
        kok.Children.Add(alt);
        Content = Parca.Cerceve(this, kok, kucult: true, buyut: true);

        _gecikme = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(110) };
        _gecikme.Tick += (_, _) =>
        {
            _gecikme.Stop();
            Ara();
        };
        _durumSaati = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _durumSaati.Tick += (_, _) => DurumSaati();
        _durumSaati.Start();
        _canliYenile = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        _canliYenile.Tick += (_, _) =>
        {
            _canliYenile.Stop();
            CanliYenile();
        };
        _merkez.Degisti += () => Dispatcher.BeginInvoke(new Action(DizinDegisti));
        _sonuclar.NotVerici = KopyaNotu;
        SourceInitialized += (_, _) => System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(this).Handle)?.AddHook(PencereIletisi);
        PreviewKeyDown += TusaBasildi;
        PreviewTextInput += (_, e) =>
        {
            // Liste odaktayken yazmaya başlanırsa yazı arama kutusuna gider.
            if (!_kutu.IsKeyboardFocusWithin && e.Text.Length > 0 && !char.IsControl(e.Text[0]))
            {
                _kutu.Focus();
                _kutu.SelectedText = "";
                _kutu.AppendText(e.Text);
                _kutu.CaretIndex = _kutu.Text.Length;
                e.Handled = true;
            }
        };
        StateChanged += (_, _) =>
        {
            if (WindowState != WindowState.Minimized && _gosterilenSurum != _merkez.Dizin.Surum)
            {
                CanliYenile();
            }
        };
        Surukleyici = yol => DragDrop.DoDragDrop(_liste, new DataObject(DataFormats.FileDrop, new[] { yol }), DragDropEffects.Copy | DragDropEffects.Link);
        Loaded += (_, _) =>
        {
            _kutu.Focus();
            BasliklariYaz();
            DurumuYaz();
            Ara();
        };
        Closed += (_, _) =>
        {
            _aramaIptal?.Cancel();
            _karsilastirmaIptal?.Cancel();
            _durumSaati.Stop();
            _canliYenile.Stop();
        };
    }

    // ------------------------------------------------------------------ denetimler için

    internal TextBox AramaKutusu => _kutu;
    internal TextBlock IpucuYazisi => _ipucu;
    internal Grid AramaAlani => _kutuAlani;

    /// <summary>Kutudaki metnin başladığı yer (arama alanına göre; ölçülemezse NaN).</summary>
    internal double MetinBaslangici()
    {
        try
        {
            var r = _kutu.GetRectFromCharacterIndex(0);
            if (r.IsEmpty || double.IsNaN(r.X) || double.IsInfinity(r.X))
            {
                return double.NaN;
            }

            return _kutu.TranslatePoint(new Point(r.X, 0), _kutuAlani).X;
        }
        catch (InvalidOperationException)
        {
            // Yerleşim henüz hazır değil: ipucu öntanımlı yerinde kalır.
            return double.NaN;
        }
    }

    private void IpucunuHizala()
    {
        var x = MetinBaslangici();
        if (!double.IsNaN(x) && x > 20 && x < 120)
        {
            _ipucu.Margin = new Thickness(Math.Round(x), 0, 44, 0);
        }
    }

    internal ListBox Liste => _liste;

    internal Button KlasorDugmesi => _klasorDugmesi;

    /// <summary>Dosya açma ve klasörde gösterme (denetimlerde yerine kayıt tutan bir işlev konur: hiçbir şey açılmaz).</summary>
    internal Func<string, string?> Acici { get; set; } = Kabuk.Ac;

    internal Func<string, string?> KlasordeGosterici { get; set; } = Kabuk.KlasordeGoster;

    internal SonucListesi Sonuclar => _sonuclar;

    internal string SonucMetni => _sonucYazi.Text;

    internal string DizinMetni => _dizinYazi.Text;

    internal string BosMetni => _bosKutu.Visibility == Visibility.Visible ? _bosYazi.Text : "";

    /// <summary>Liste boşken ortada gösterilen yazı (denetimler için: yazının her değişimi izlenir).</summary>
    internal TextBlock BosYazisi => _bosYazi;

    /// <summary>Seçili öğenin işlem düğmeleri ("Aç", "Klasörünü aç", "Yolu kopyala"; seçim yokken görünmez).</summary>
    internal FrameworkElement Islemler => _islemler;

    /// <summary>Alt çubukta seçili öğenin yolu / kopya karşılaştırması yazısı.</summary>
    internal TextBlock SecimYazisi => _secimYazi;

    internal Gorunum SeciliGorunum => _gorunum;

    /// <summary>Son aramanın bitmesini beklemek için (denetimler).</summary>
    internal Task SonArama { get; private set; } = Task.CompletedTask;

    internal void TurSec(byte tur) => _turDugmeleri[tur].IsChecked = true;

    internal void BoyutTuruSec(bool klasorler) => ((RadioButton)_boyutTurleri.Children[klasorler ? 1 : 0]).IsChecked = true;

    internal void GorunumDugmesi(Gorunum g) => _gorunumDugmeleri[(int)g].IsChecked = true;

    /// <summary>0 her zaman, 1 bugün, 2 bu hafta, 3 bu ay, 4 bu yıl.</summary>
    internal void TarihSec(int k) => ((RadioButton)_tarihler.Children[k]).IsChecked = true;

    /// <summary>0 her boyut, 1 100 MB+, 2 1 GB+.</summary>
    internal void BoyutSiniriSec(int k) => ((RadioButton)_boyutlar.Children[k]).IsChecked = true;

    /// <summary>Sistem dosyaları düğmesinin yazısı (görünmüyorsa boş).</summary>
    internal string SistemMetni => _sistemDugmesi.Visibility == Visibility.Visible ? _sistemYazi.Text : "";

    /// <summary>Kopyalarda seçili grubun içerik karşılaştırması.</summary>
    internal string KopyaMetni => _gorunum == Gorunum.Kopyalar ? _secimYazi.Text : "";

    /// <summary>Windows'un ve programların kendi dosyaları gösterilsin mi (düğmenin yaptığı: yalnızca şimdiki görünümde geçerli).</summary>
    internal void SistemDosyalari(bool goster)
    {
        _sistemSecimi[_gorunum] = goster;
        _bekleyenEnter = 0;
        Ara();
    }

    /// <summary>Bu görünümde sistem dosyaları gösteriliyor mu: kullanıcının bu görünümdeki seçimi; seçmediyse yalnızca yer kaplayanlarda.</summary>
    private bool SistemGosteriliyor(Gorunum g) => _sistemSecimi.TryGetValue(g, out var s) ? s : g == Gorunum.YerKaplayanlar;

    /// <summary>Sağ alttaki sürüm yazısı.</summary>
    internal TextBlock SurumYazisi => _surumYazi;

    /// <summary>Klasör yolu satırındaki yol, tamamı (satır görünmüyorsa boş).</summary>
    internal string YolMetni => _yolSatiri.Visibility == Visibility.Visible ? _yolTam : "";

    /// <summary>Klasör yolu satırında görünen yazı (yol sığmıyorsa baştan kısaltılmış: "…\üst\klasör").</summary>
    internal TextBlock YolYazisi => _yolYazi;

    internal Button UstDugmesi => _ustDugmesi;

    internal Button SistemDugmesi => _sistemDugmesi;

    internal Button AcDugmesi => _acDugmesi;

    internal Button SiralamaDugmesi(Siralama s) => _baslikDugmeleri[s];

    internal RadioButton GorunumDugmesiNesnesi(Gorunum g) => _gorunumDugmeleri[(int)g];

    internal RadioButton BoyutTuruDugmesi(bool klasorler) => (RadioButton)_boyutTurleri.Children[klasorler ? 1 : 0];

    /// <summary>Alt çubuk, üst satırındaki durum alanı (sağda), sonuç yazısı ve durum yazısı (yerleşim denetimleri için).</summary>
    internal FrameworkElement AltCubuk => _altCubuk;

    internal FrameworkElement DurumAlani => _durumAlani;

    internal TextBlock SonucYazisi => _sonucYazi;

    internal TextBlock DizinYazisi => _dizinYazi;

    internal TextBlock SistemYazisi => _sistemYazi;

    /// <summary>Listeye gelen son fare tıkının sayacı (denetimler için: art arda hızlı tıklarda 3, 4… diye sürer).</summary>
    internal int SonTikSayisi { get; private set; }

    /// <summary>Alt çubukta seçili öğenin yolu / son işlem yazısı.</summary>
    internal string SecimMetni => _secimYazi.Text;

    /// <summary>Sağ tık menüsünün ilk satırı ("Aç" / "İçine gir").</summary>
    internal string MenuAcMetni => _menuAc?.Header as string ?? "";

    /// <summary>Denetimler için: her aramanın başında, arka plandaki iş parçacığında çağrılır (aramayı yavaşlatmak ve saymak için). Programda null.</summary>
    internal Action? AramaBasinda { get; set; }

    /// <summary>Denetimler için: kapatılırsa liste yenilenmeden önce seçim kaldırılmaz (önlem olmadan ne olduğunu görmek için).</summary>
    internal bool SecimiOnceKaldir { get; set; } = true;

    /// <summary>Dosyayı sürükleyip bırakma (denetimlerde yerine kayıt tutan bir işlev konur: gerçek sürükleme başlamaz).</summary>
    internal Action<string> Surukleyici { get; set; }

    /// <summary>İlk işlem düğmesinin yazısı: "Aç" ya da (klasörlerde gezerken, klasör seçiliyse) "İçine gir".</summary>
    internal string AcMetni => _acYazi.Text;

    /// <summary>"Yer kaplayanlar > Klasörler"de içindekileri gösterilen klasör; diskin kökünde null.</summary>
    internal string? IcKlasor => _icKlasor;

    /// <summary>Program yeniden açılmak istendiğinde (zaten açıkken): arama kutusu seçili olarak öne gelir.</summary>
    internal void AramayaOdaklan()
    {
        _kutu.Focus();
        _kutu.SelectAll();
    }

    // ------------------------------------------------------------------ görünüm

    private static Border Kap(StackPanel icerik) => new()
    {
        Background = Parca.F("Cip"),
        CornerRadius = new CornerRadius(9),
        Padding = new Thickness(3),
        Child = icerik,
        HorizontalAlignment = HorizontalAlignment.Left,
    };

    private static RadioButton Secenek(string ad, string grup, bool secili, string? ipucu, bool kucuk = false)
    {
        var r = new RadioButton
        {
            Style = Parca.Stil("Sekme"),
            Content = new TextBlock { Text = ad, VerticalAlignment = VerticalAlignment.Center },
            GroupName = grup,
            IsChecked = secili,
            Height = kucuk ? 30 : 34,
            Padding = kucuk ? new Thickness(10, 0, 10, 0) : new Thickness(14, 0, 14, 0),
            FontSize = kucuk ? 13 : 14,
            Focusable = false,
            ToolTip = ipucu,
        };
        System.Windows.Automation.AutomationProperties.SetName(r, ad);
        return r;
    }

    private ContextMenu SagTikMenusu()
    {
        MenuItem Oge(string ad, string simge, string kisayol, Action tik)
        {
            var m = new MenuItem { Header = ad, Icon = Parca.Simge(simge, 13, "Yazi2"), InputGestureText = kisayol };
            m.Click += (_, _) => tik();
            return m;
        }

        var c = new ContextMenu();
        _menuAc = Oge("Aç", Parca.SAc, "Enter", SeciliyiAc);
        c.Items.Add(_menuAc);
        c.Items.Add(Oge("Klasörünü aç", Parca.SKlasor, "Ctrl+Enter", SeciliKlasor));
        c.Items.Add(Oge("Yolu kopyala", Parca.SKopya, "Ctrl+C", YoluKopyala));
        return c;
    }

    internal void GorunumSec(Gorunum g)
    {
        // Sonuçları beklenen bir Enter (bkz. EnterBas) görünüm ya da seçenek değişince unutulur: başka bir listenin ilk öğesi açılmasın.
        _bekleyenEnter = 0;
        _gorunum = g;
        ((UIElement)_turler.Tag).Visibility = g == Gorunum.YerKaplayanlar ? Visibility.Collapsed : Visibility.Visible;
        ((UIElement)_boyutTurleri.Tag).Visibility = g == Gorunum.YerKaplayanlar ? Visibility.Visible : Visibility.Collapsed;
        _filtreSatiri.Visibility = g == Gorunum.Ara ? Visibility.Visible : Visibility.Collapsed;
        _karsilastirmaIptal?.Cancel();
        _karsilastirilan = null;
        _seciliGrup = null;
        // Son değişenler ve kopyalar yalnızca dosyaları gösterir: "Klasör" seçeneği gizlenir.
        var yalnizDosya = g is Gorunum.SonDegisenler or Gorunum.Kopyalar;
        _turKlasor.Visibility = yalnizDosya ? Visibility.Collapsed : Visibility.Visible;
        if (yalnizDosya && _tur == Turler.Klasor)
        {
            _turTumu.IsChecked = true;
        }

        (_siralama, _azalan) = g switch
        {
            Gorunum.SonDegisenler => (Siralama.Tarih, true),
            Gorunum.YerKaplayanlar or Gorunum.Kopyalar => (Siralama.Boyut, true),
            _ => (Siralama.Ad, false),
        };
        _secilecekYol = null;
        GezginiYaz();
        BasliklariYaz();
        Ara();
    }

    // ------------------------------------------------------------------ klasörlerde gezme (yer kaplayanlar > klasörler)

    /// <summary>"Yer kaplayanlar > Klasörler": bulunulan klasörün içindekiler gösterilir, klasörlere girilerek gezilir.</summary>
    private bool KlasorGezgini => _gorunum == Gorunum.YerKaplayanlar && _klasorBoyutlari;

    /// <summary>Seçili öğenin ilk işlemi "içine gir" mi (klasörlerde gezerken klasör); değilse "aç".</summary>
    private bool IcineGirilir(SonucSatiri s) => KlasorGezgini && s.KlasorMu;

    /// <summary>Klasörün içine girer: listede yalnızca içindekiler kalır (süzgeç temizlenir).</summary>
    internal void IcineGir(string yol)
    {
        if (!KlasorGezgini || string.IsNullOrEmpty(yol))
        {
            return;
        }

        _icKlasor = yol;
        IcKlasorDegisti(null);
    }

    /// <summary>Bir üst klasöre çıkar; çıkılan klasör listede seçilir. Diskin kökünde hiçbir şey yapmaz.</summary>
    internal void UstKlasor()
    {
        if (!KlasorGezgini || _icKlasor is not { } simdiki)
        {
            return;
        }

        _icKlasor = UstYol(_merkez.Dizin, simdiki);
        IcKlasorDegisti(simdiki);
    }

    private void IcKlasorDegisti(string? secilecek)
    {
        // Yazılı süzgeç önceki klasör içindi: temizlenir (yazı değişince çalışan gecikmeli arama beklenmez, hemen aranır).
        if (_kutu.Text.Length > 0)
        {
            _kutu.Clear();
        }

        _kutuBosKaldi = true;

        _secilecekYol = secilecek;
        _bekleyenEnter = 0;
        GezginiYaz();
        Ara();
    }

    /// <summary>
    /// Bir üst klasörün yolu; üstü diskin kökü ise null. Klasör dizinde artık yoksa (silinmiş, taşınmış) yoldan bir basamak yukarı çıkılır;
    /// o da yoksa sonraki basışta bir basamak daha (en sonunda kök).
    /// </summary>
    private static string? UstYol(Dizin d, string yol)
    {
        var tekKok = d.KokleriAl().Count(k => !d.Silindi(k)) == 1;
        int ust;
        var no = d.Bul(yol);
        if (no >= 0)
        {
            ust = d.Ust[no];
        }
        else
        {
            var kisa = yol.TrimEnd('\\');
            var k = kisa.LastIndexOf('\\');
            if (k <= 0)
            {
                return null;
            }

            var ustYol = kisa.Substring(0, k);
            ust = d.Bul(ustYol);
            if (ust < 0)
            {
                return ustYol;
            }
        }

        return ust < 0 || (tekKok && d.Ust[ust] < 0) ? null : d.Yol(ust);
    }

    /// <summary>Diskin kökünün yolu ("C:\"; denetimlerde birden çok kök verilirse "Diskler").</summary>
    private string KokYazisi() => _merkez.Diskler.Count == 1 ? _merkez.Diskler[0].TrimEnd('\\') + "\\" : "Diskler";

    /// <summary>Klasör yolu satırı ve arama kutusunun ipucu (görünüme ve içinde bulunulan klasöre göre).</summary>
    private void GezginiYaz()
    {
        var gezgin = KlasorGezgini;
        _yolSatiri.Visibility = gezgin ? Visibility.Visible : Visibility.Collapsed;
        _ustDugmesi.IsEnabled = _icKlasor is not null;
        _yolTam = _icKlasor ?? KokYazisi();
        _yolYazi.ToolTip = _yolTam;
        YoluSigdir();
        _ipucu.Text = _gorunum == Gorunum.Ara
            ? "Dosya ya da klasör adı yaz…"
            : gezgin
                ? "Bu klasörün içinde süz: ad ya da .uzantı  (boş: içindekiler)"
                : "Süz: ad, .uzantı ya da klasör\\  (boş: hepsi)";
    }

    /// <summary>
    /// Yol satırına yolu yazar; sığmıyorsa baştan kısaltır ("…\üst\bulunulan klasör"): bulunulan klasörün adı hep görünsün (eskiden yazı
    /// sondan kesiliyor, derin klasörlerde tam o ad kayboluyordu). Tamamı ipucunda.
    /// </summary>
    private void YoluSigdir()
    {
        var genislik = _yolAlani.ActualWidth - _yolYazi.Margin.Left - _yolYazi.Margin.Right;
        var metin = _yolTam;
        if (genislik > 0 && metin.Length > 0)
        {
            try
            {
                var tip = new Typeface(_yolYazi.FontFamily, _yolYazi.FontStyle, _yolYazi.FontWeight, _yolYazi.FontStretch);
                var nokta = VisualTreeHelper.GetDpi(this).PixelsPerDip;
                metin = Bicim.YolKisalt(metin, genislik - 1, s => new FormattedText(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tip, _yolYazi.FontSize, Brushes.Black, nokta).WidthIncludingTrailingWhitespace);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or NotSupportedException)
            {
                // Ölçülemezse yol olduğu gibi yazılır (sığmayan kısım sondan "…" ile kesilir).
                metin = _yolTam;
            }
        }

        if (_yolYazi.Text != metin)
        {
            _yolYazi.Text = metin;
        }
    }

    internal void SiralamaSec(Siralama s)
    {
        _bekleyenEnter = 0;
        if (_siralama == s)
        {
            _azalan = !_azalan;
        }
        else
        {
            _siralama = s;
            _azalan = s is Siralama.Boyut or Siralama.Tarih;
        }

        BasliklariYaz();
        Ara();
    }

    private void BasliklariYaz()
    {
        foreach (var kv in _basliklar)
        {
            var ad = kv.Key switch
            {
                Siralama.Ad => "Ad",
                Siralama.Klasor => "Klasör",
                Siralama.Boyut => "Boyut",
                _ => "Değiştirilme",
            };
            var secili = kv.Key == _siralama;
            kv.Value.Text = secili ? ad + (_azalan ? "  ↓" : "  ↑") : ad;
            kv.Value.Foreground = Parca.F(secili ? "Yazi1" : "Yazi3");
            kv.Value.FontWeight = secili ? FontWeights.SemiBold : FontWeights.Normal;
        }
    }

    // ------------------------------------------------------------------ arama

    /// <summary>Sonuçları yeniden hesaplar. Canlı yenilemede liste başa kaydırılmaz ve seçim korunur.</summary>
    internal void Ara(bool canli = false)
    {
        // Yazılan metnin (ya da değişen seçeneğin) sonuçları henüz gösterilmediyse bu, canlı yenileme değil yeni bir aramadır: araya giren
        // canlı yenileme eski seçimi taşımaz, liste başa döner.
        canli = canli && !_aramaBekliyor;
        if (!canli)
        {
            _aramaBekliyor = true;
        }

        _gecikme.Stop();
        _aramaIptal?.Cancel();
        var cts = new CancellationTokenSource();
        _aramaIptal = cts;
        // Liste boşalınca klavye odağı (satırdaysa) satırla birlikte gider: arama kutusuna verilir.
        var odakListede = _liste.IsKeyboardFocusWithin;
        var d = _merkez.Dizin;
        _arananDizin = d;
        var surum = d.Surum;
        var metin = _kutu.Text.Trim();
        var gorunum = _gorunum;
        var tur = _tur;
        var klasorBoyutlari = _klasorBoyutlari;
        var siralama = _siralama;
        var azalan = _azalan;
        var tarih = _tarih;
        var boyutSiniri = _boyutSiniri;
        var sistemGoster = SistemGosteriliyor(gorunum);
        var gezgin = gorunum == Gorunum.YerKaplayanlar && klasorBoyutlari;
        var icKlasor = _icKlasor;
        var ilkTarama = !_merkez.Hazir;
        // Dizin açılıyor (kayıt okunuyor ya da daha başlatılmadı) / ilk tarama: yazılar bu duruma göre yazılır; durum değişince
        // (bkz. HalDegistiyseAra) arama yinelenir.
        var aciliyor = DizinAciliyor;
        _gosterilenHal = (aciliyor, !ilkTarama);
        _gosterilenDenetim = Denetleniyor;
        if (gorunum == Gorunum.Ara && new Sorgu(metin, tur).Bos && tur == 255 && tarih == 0 && boyutSiniri == 0)
        {
            _sonuclar.Ayarla(d, Array.Empty<int>());
            _gosterilenDizin = d;
            _gosterilenSurum = surum;
            SonucuYaz("");
            _gizliSistem = 0;
            _gizliBoyut = -1;
            SistemDugmesiniYaz(gorunum, gezgin);
            BosGoster(aciliyor
                ? "Dizin açılıyor…"
                : ilkTarama
                    ? DiskAdi(buyuk: true) + " ilk kez taranıyor; bu yalnızca bir kez biraz sürer.\nBu sırada da arayabilirsin: bulunanlar hemen gösterilir."
                    : "Aramak için yazmaya başla.\nÖrnekler:   tatil 2024   ·   .pdf   ·   fatura .xlsx   ·   downloads\\ .mp4" +
                      "\n\"yıllık rapor\" (aynen)   ·   rapor*2024   ·   .jpg .png (biri)");
            if (odakListede)
            {
                _kutu.Focus();
            }

            SecimDegisti();
            SonArama = Task.CompletedTask;
            AramaBitti();
            return;
        }

        if ((gezgin || gorunum == Gorunum.Kopyalar) && ilkTarama)
        {
            _sonuclar.Ayarla(d, Array.Empty<int>());
            _gosterilenDizin = d;
            _gosterilenSurum = surum;
            SonucuYaz("");
            _gizliSistem = gorunum == Gorunum.Kopyalar && !sistemGoster ? -1 : 0;
            _gizliBoyut = -1;
            SistemDugmesiniYaz(gorunum, gezgin);
            BosGoster(aciliyor
                ? "Dizin açılıyor…"
                : gorunum == Gorunum.Kopyalar ? "Kopyalar disk tarandıktan sonra gösterilir." : "Klasör boyutları disk tarandıktan sonra gösterilir.");
            if (odakListede)
            {
                _kutu.Focus();
            }

            SecimDegisti();
            SonArama = Task.CompletedTask;
            AramaBitti();
            return;
        }

        var saat = System.Diagnostics.Stopwatch.StartNew();
        var basinda = AramaBasinda;
        var gorev = Task.Run(() =>
        {
            basinda?.Invoke();
            // Klasör boyutları her görünümde gösterilir (boyut sütunu, boyuta göre sıralama): canlı güncellemelerden sonra eski kalmasınlar
            // (eskiden yalnızca "Yer kaplayanlar > Klasörler"de yenileniyordu; aramada yeni klasörün boyutu boş, büyüyenin eski görünüyordu).
            // İlk taramada dizin sürekli büyür: boyutlar tarama bitince hesaplanır.
            if (!ilkTarama)
            {
                d.ToplamlariGuncelle();
            }

            if (gezgin)
            {
                return KlasorunIcindekileri(d, icKlasor, metin, sistemGoster, siralama, azalan, cts.Token);
            }

            var q = gorunum switch
            {
                Gorunum.SonDegisenler or Gorunum.Kopyalar => new Sorgu(metin, tur == Turler.Klasor ? (byte)255 : tur, klasorler: false, dosyalar: true),
                Gorunum.YerKaplayanlar => new Sorgu(metin, 255, klasorler: false, dosyalar: true),
                _ => new Sorgu(metin, tur) { EnEskiZaman = TarihSiniri(tarih), EnAzBoyut = boyutSiniri switch { 1 => 100L << 20, 2 => 1L << 30, _ => 0 } },
            };
            var sonuc = d.Ara(q, cts.Token);
            cts.Token.ThrowIfCancellationRequested();
            var gizli = 0;
            if (gorunum is Gorunum.Ara or Gorunum.Kopyalar && !sistemGoster)
            {
                // Windows'un ve programların kendi dosyaları ayrılır (sayısı yazılır; istenirse gösterilir).
                sonuc = Siralayici.SistemsizSuz(d, sonuc, out gizli, cts.Token);
                cts.Token.ThrowIfCancellationRequested();
            }

            if (gorunum == Gorunum.Kopyalar)
            {
                // Kopyalarda sayı yazılmaz (ayrılan dosya sayısı grup sayısı değildir): -1 "gizli olabilir".
                return KopyalariHazirla(d, sonuc, siralama, azalan, sistemGoster ? 0 : -1, cts.Token);
            }

            if (gorunum == Gorunum.SonDegisenler)
            {
                // Önce en yeniler seçilir (sistem dosyaları, istenmediyse, atlanarak; zamanı olmayan ve gelecekte olanlar hep atlanır),
                // sonra istenen sıraya dizilir.
                sonuc = Siralayici.Ilkler(d, Siralayici.Sirala(d, sonuc, Siralama.Tarih, true, cts.Token), SinirliListe, sistemGoster, zamanKurali: true, out gizli, cts.Token);
                if (siralama != Siralama.Tarih || !azalan)
                {
                    sonuc = Siralayici.Sirala(d, sonuc, siralama, azalan, cts.Token);
                }
            }
            else if (gorunum == Gorunum.YerKaplayanlar)
            {
                // En büyük dosyalar (sistem dosyaları, gizlenmeleri istendiyse, atlanarak). Yalnızca bulutta duran dosyalar (OneDrive
                // "çevrimiçi" dosyaları) diskte yer kaplamaz: listelenmez.
                var bayrak = d.Bayrak;
                sonuc = Array.FindAll(sonuc, i => (bayrak[i] & Dizin.BayrakBulut) == 0);
                sonuc = Siralayici.Ilkler(d, Siralayici.Sirala(d, sonuc, Siralama.Boyut, true, cts.Token), SinirliListe, sistemGoster, zamanKurali: false, out gizli, cts.Token);
                if (siralama != Siralama.Boyut || !azalan)
                {
                    sonuc = Siralayici.Sirala(d, sonuc, siralama, azalan, cts.Token);
                }
            }
            else
            {
                sonuc = Siralayici.Sirala(d, sonuc, siralama, azalan, cts.Token);
            }

            return new AramaSonucu(sonuc, gizli);
        }, cts.Token);
        var ui = TaskScheduler.FromCurrentSynchronizationContext();
        SonArama = gorev.ContinueWith(t =>
        {
            if (cts.IsCancellationRequested || t.IsCanceled)
            {
                return;
            }

            if (t.IsFaulted)
            {
                Gunluk.Hata("Arama", t.Exception!.GetBaseException());
                SonucuYaz("Arama yapılamadı.");
                _bekleyenEnter = 0;
                AramaBitti();
                return;
            }

            // Sonuçlar gösterilirken beklenmedik bir hata olursa bekleyen arama / Enter durumu açık kalmaz (Enter sonradan kendiliğinden işlemesin).
            var gosterildi = false;
            try
            {
                // Liste yenilenince satırlar yeniden oluşur; klavye odağı eski satırdaysa onunla birlikte gider (ok tuşları çalışmaz olur).
                var listeOdakta = _liste.IsKeyboardFocusWithin;

                var sonuc = t.Result.Sonuc;
                // Canlı yenilemede seçim aynı öğede kalır: aramanın başladığı andaki değil şimdiki seçim (arama sürerken seçilmiş olabilir).
                // Dizin yenisiyle değiştiyse (tarama bitti) öğe numaraları da değişmiştir: seçili öğe yeni dizinde yoluyla bulunur.
                var seciliNo = -1;
                var kaydir = false;
                if (_secilecekYol is { } gelinen)
                {
                    // Üst klasöre çıkıldı: çıkılan klasör seçilir ve görünür yere kaydırılır.
                    _secilecekYol = null;
                    if (gezgin)
                    {
                        seciliNo = d.Bul(gelinen);
                        kaydir = true;
                    }
                }
                else if (canli && Secili is { } sec)
                {
                    seciliNo = ReferenceEquals(d, _sonuclar.Dizin) ? sec.No : d.Bul(sec.Yol);
                }

                _sonAramaSuresi = saat.Elapsed;
                _gizliSistem = t.Result.Gizli;
                _gizliBoyut = t.Result.GizliBoyut;
                _gruplar = t.Result.Gruplar;
                _grupSinifi.Clear();
                _grupNo = new Dictionary<int, int>();
                for (var g = 0; g < _gruplar.Count; g++)
                {
                    foreach (var i in _gruplar[g])
                    {
                        _grupNo[i] = g;
                    }
                }

                SistemDugmesiniYaz(gorunum, gezgin);
                // Seçili satır varken liste yenilenirse liste kutusu eski seçimi yeni listede arar: bulamaz (satırlar yenidir), ararken de
                // bütün satırları tek tek oluşturur; yüz binlerce sonuçta pencere o an donardı. Seçim önce kaldırılır; korunacaksa (canlı
                // yenileme) aşağıda yerine konur.
                if (SecimiOnceKaldir && _liste.SelectedIndex >= 0)
                {
                    _liste.SelectedIndex = -1;
                }

                _sonuclar.Ayarla(d, sonuc);
                _gosterilenDizin = d;
                _gosterilenSurum = surum;
                var yer = seciliNo >= 0 ? Array.IndexOf(sonuc, seciliNo) : -1;
                if (yer >= 0)
                {
                    _liste.SelectedIndex = yer;
                    if (kaydir)
                    {
                        _liste.ScrollIntoView(_sonuclar.Satir(yer));
                    }
                }
                else if (sonuc.Length > 0 && !canli && (seciliNo < 0 || kaydir))
                {
                    _liste.ScrollIntoView(_sonuclar.Satir(0));
                }

                // İlk tarama sürerken listeler eksiktir (bulunanlar arandıkça gelir): yazı bunu söyler.
                var eksik = ilkTarama ? " · tarama sürüyor, liste eksik" : "";
                SonucuYaz(gorunum switch
                {
                    Gorunum.Ara => Bicim.Sayi(sonuc.Length) + " sonuç · " + saat.Elapsed.TotalSeconds.ToString("0.00", Tr) + " sn" + eksik,
                    Gorunum.SonDegisenler => "En son değişen " + Bicim.Sayi(sonuc.Length) + " dosya" + eksik,
                    Gorunum.Kopyalar => Bicim.Sayi(t.Result.GrupSayisi) + " kopya grubu · fazladan " + Bicim.Boyut(t.Result.Fazla) +
                                        (_gruplar.Count < t.Result.GrupSayisi
                                            ? (siralama == Siralama.Boyut && azalan ? " · en büyük " : " · ilk ") + Bicim.Sayi(_gruplar.Count) + " grup gösteriliyor"
                                            : ""),
                    _ when gezgin => t.Result.Hal == KlasorHali.Yok
                        ? ""
                        : t.Result.Toplam >= 0
                            ? Bicim.Sayi(sonuc.Length) + " öğe · toplam " + Bicim.Boyut(t.Result.Toplam) +
                              // Sistem öğeleri gizliyse toplam onlarsız: gizlenenlerle birlikte (klasörün dışarıdan görünen boyutu) da yazılır.
                              (t.Result.GizliBoyut > 0 ? " · gizlenenlerle " + Bicim.Boyut(t.Result.Toplam + t.Result.GizliBoyut) : "")
                            : (t.Result.Kirpildi ? "En büyük " : "") + Bicim.Sayi(sonuc.Length) + " öğe",
                    _ => "En büyük " + Bicim.Sayi(sonuc.Length) + " dosya" + eksik,
                });
                if (sonuc.Length == 0)
                {
                    BosGoster(aciliyor
                        ? "Dizin açılıyor…"
                        : ilkTarama
                            ? "Henüz bulunamadı; " + DiskAdi() + " taranıyor…"
                            : gorunum == Gorunum.Kopyalar
                                ? "Aynı ad ve boyutta dosya yok."
                                : gezgin && t.Result.Hal == KlasorHali.Yok
                                    ? "Bu klasör artık yok: silinmiş, taşınmış ya da adı değişmiş olabilir.\nGeri dönmek için üstteki \"Üst klasör\"e tıkla."
                                    : _gizliSistem > 0
                                        ? "Sonuç yok; " + Bicim.Sayi(_gizliSistem) + (gezgin ? " sistem öğesi" : " sistem dosyası") +
                                          " gizli.\nGörmek için alttaki \"göster\"e tıkla."
                                        : gezgin
                                            ? KlasorBosYazisi(t.Result.Hal, suzgecYok: t.Result.Toplam >= 0, kokte: icKlasor is null)
                                            : SonucYokYazisi());
                }
                else
                {
                    BosGoster(null);
                }

                if (listeOdakta)
                {
                    OdagiListeyeVer();
                }

                SecimDegisti();
                gosterildi = true;
            }
            finally
            {
                if (!gosterildi)
                {
                    _bekleyenEnter = 0;
                    _aramaBekliyor = false;
                }
            }

            AramaBitti();
        }, CancellationToken.None, TaskContinuationOptions.None, ui);
    }

    /// <summary>Gösterilen sonuçlar artık yazılan metnin ve seçeneklerin sonuçları: bu sırada basılmış Enter şimdi işlenir.</summary>
    private void AramaBitti()
    {
        // Arama sürerken metin yeniden değiştiyse (gecikme saati çalışıyor) gösterilenler yine eski sayılır: onun araması birazdan yapılır.
        _aramaBekliyor = _gecikme.IsEnabled;
        if (_aramaBekliyor)
        {
            return;
        }

        if (_bekleyenEnter != 0)
        {
            var klasor = _bekleyenEnter == 2;
            _bekleyenEnter = 0;
            // Arama çok uzun sürdüyse (saniyeler) Enter unutulur: bir şey, basıldıktan çok sonra kendiliğinden açılmasın.
            if (_enterSaati.Elapsed < BekleyenEnterSuresi)
            {
                EnterIsle(klasor);
            }
        }
    }

    /// <summary>Klavye odağını listeye geri verir: seçili satır görünüyorsa ona, yoksa listenin kendisine; liste boşsa arama kutusuna.</summary>
    private void OdagiListeyeVer()
    {
        if (_sonuclar.Count == 0)
        {
            // Klasörlerde gezerken boş (ya da artık olmayan) klasörde odak listede kalır: Backspace üst klasöre çıkarabilsin; yazılan yine
            // arama kutusuna gider. Öbür görünümlerde arama kutusuna döner (yazmaya devam edilir).
            if (KlasorGezgini)
            {
                _liste.Focus();
            }
            else
            {
                _kutu.Focus();
            }

            return;
        }

        _liste.UpdateLayout();
        var secili = _liste.SelectedIndex;
        if (secili >= 0 && _liste.ItemContainerGenerator.ContainerFromIndex(secili) is ListBoxItem satir)
        {
            satir.Focus();
        }
        else
        {
            _liste.Focus();
        }
    }

    /// <summary>"C: diski" (tek disk aranır; denetimlerde birden çok kök verilirse "diskler").</summary>
    private string DiskAdi(bool buyuk = false) =>
        _merkez.Diskler.Count == 1 ? _merkez.Diskler[0] + " diski" : buyuk ? "Diskler" : "diskler";

    /// <summary>Sonuç yokken: yalnızca Windows'un kurulu olduğu diskin arandığı da yazar (dosya başka bir diskteyse neden çıkmadığı anlaşılsın).</summary>
    private string SonucYokYazisi()
    {
        var yazi = _merkez.Diskler.Count == 1
            ? "Sonuç yok.\nYalnızca " + _merkez.Diskler[0] + " diski aranır (Windows'un kurulu olduğu disk)."
            : "Sonuç yok.";
        if (_gorunum == Gorunum.Ara && SecenekYazisi() is { Length: > 0 } secenekler)
        {
            // Açık seçenekler (tür, tarih, boyut) sonuçları daraltıyor olabilir: yazılır.
            yazi += "\nAçık seçenekler: " + secenekler + ".";
            if (_tur == Turler.Klasor && _boyutSiniri != 0 && !_merkez.Hazir)
            {
                yazi += "\nKlasör boyutları disk tarandıktan sonra hesaplanır.";
            }
        }

        if (Denetleniyor)
        {
            // Açılıştaki (ya da F5'teki) denetim sürüyor: program kapalıyken eklenen dosyalar dizine denetim bitince girer.
            yazi += "\nDisk şu an denetleniyor: program kapalıyken eklenen dosyalar denetim bitince kendiliğinden çıkar.";
        }

        return yazi;
    }

    /// <summary>Arama görünümünde açık seçenekler ("Klasör · Bu hafta · 1 GB+"); yoksa boş.</summary>
    private string SecenekYazisi()
    {
        var parcalar = new List<string>();
        if (_tur != 255)
        {
            parcalar.Add(Turler.Ad(_tur));
        }

        if (_tarih is >= 1 and <= 4)
        {
            parcalar.Add(new[] { "", "Bugün", "Bu hafta", "Bu ay", "Bu yıl" }[_tarih]);
        }

        if (_boyutSiniri is 1 or 2)
        {
            parcalar.Add(_boyutSiniri == 1 ? "100 MB+" : "1 GB+");
        }

        return string.Join(" · ", parcalar);
    }

    /// <summary>Klasörlerde gezerken liste boşsa: klasör boş, bağlantı ya da süzgece uyan yok.</summary>
    private string KlasorBosYazisi(KlasorHali hal, bool suzgecYok, bool kokte) =>
        !suzgecYok
            ? kokte ? SonucYokYazisi() : "Bu klasörde uyan öğe yok."
            : hal == KlasorHali.Baglanti
                ? "Bu klasör bir bağlantı: başka bir yeri gösterir, içindekiler taranmaz ve sayılmaz."
                : "Bu klasör boş.";

    /// <summary>Sonuç sayısı yazısı (dar yerde "…" ile kısalırsa tamamı ipucunda).</summary>
    private void SonucuYaz(string metin)
    {
        _sonucYazi.Text = metin;
        _sonucYazi.ToolTip = metin.Length > 0 ? metin : null;
    }

    private void BosGoster(string? metin)
    {
        _bosYazi.Text = metin ?? "";
        _bosKutu.Visibility = metin is null ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>"Yer kaplayanlar > Klasörler"de içine girilen klasörün durumu.</summary>
    private enum KlasorHali
    {
        Var,
        Yok,
        Baglanti,
    }

    /// <summary>Aramanın sonucu: gösterilecek öğeler, ayrılan sistem dosyası sayısı (-1: sayılmadı); kopyalarda gruplar.</summary>
    private sealed class AramaSonucu
    {
        public AramaSonucu(int[] sonuc, int gizli, List<int[]>? gruplar = null, int grupSayisi = 0, long fazla = 0)
        {
            Sonuc = sonuc;
            Gizli = gizli;
            Gruplar = gruplar ?? new List<int[]>();
            GrupSayisi = grupSayisi;
            Fazla = fazla;
        }

        public int[] Sonuc { get; }

        public int Gizli { get; }

        /// <summary>Gösterilen gruplar (üyeleri sırasıyla).</summary>
        public List<int[]> Gruplar { get; }

        public int GrupSayisi { get; }

        /// <summary>Bütün grupların fazladan kapladığı yer: boyut × (dosya sayısı − 1).</summary>
        public long Fazla { get; }

        /// <summary>Klasörlerde gezerken: içine girilen klasör dizinde var mı, bağlantı mı.</summary>
        public KlasorHali Hal { get; set; }

        /// <summary>Klasörün içindekilerde (süzgeç yokken) ayrılan sistem öğelerinin kapladığı yer; yoksa -1.</summary>
        public long GizliBoyut { get; set; } = -1;

        /// <summary>Klasörün içindekilerde (süzgeç yokken) gösterilen öğelerin toplamı; süzgeç varsa -1.</summary>
        public long Toplam { get; set; } = -1;

        /// <summary>Süzgece uyanların yalnızca en büyükleri gösteriliyor.</summary>
        public bool Kirpildi { get; set; }
    }

    /// <summary>
    /// "Yer kaplayanlar > Klasörler": içinde bulunulan klasörün (yol null: diskin kökü) doğrudan içindekiler, boyuta göre: iç içe klasörler
    /// ayrı satır olmadığı için aynı yer iki kez görünmez. Süzgeç yazılıysa klasörün altındaki (her derinlikte) uyanların en büyükleri.
    /// Sistem öğeleri (gizlenmeleri istendiyse) ayrılır; içine girilen klasörün kendisi bir sistem klasörüyse (Windows, AppData…: kullanıcı
    /// kendisi girdi) içindekiler ayrılmaz.
    /// </summary>
    private static AramaSonucu KlasorunIcindekileri(Dizin d, string? yol, string metin, bool sistemGoster, Siralama siralama, bool azalan, CancellationToken iptal)
    {
        var q = new Sorgu(metin, 255);
        var hal = KlasorHali.Var;
        var klasor = -1;
        int[] aday;
        if (yol is null)
        {
            var kokler = d.KokleriAl().Where(k => !d.Silindi(k)).ToArray();
            if (kokler.Length == 1)
            {
                klasor = kokler[0];
                aday = Siralayici.Icindekiler(d, klasor, q, iptal);
            }
            else
            {
                // Birden çok kök (program tek disk arar; yalnızca denetimlerde olur): köklerin kendileri listelenir.
                aday = q.Bos ? kokler : d.Ara(q, iptal);
            }
        }
        else
        {
            klasor = d.Bul(yol);
            if (klasor < 0 || !d.Klasor(klasor))
            {
                return new AramaSonucu(Array.Empty<int>(), 0) { Hal = KlasorHali.Yok };
            }

            if ((d.Bayrak[klasor] & Dizin.BayrakBaglanti) != 0)
            {
                hal = KlasorHali.Baglanti;
            }

            aday = Siralayici.Icindekiler(d, klasor, q, iptal);
        }

        iptal.ThrowIfCancellationRequested();
        var gizli = 0;
        long gizliBoyut = -1;
        if (!sistemGoster && !(klasor >= 0 && Siralayici.SistemYeri(d, klasor)))
        {
            var hepsi = q.Bos ? Siralayici.Yer(d, aday) : 0;
            aday = Siralayici.SistemsizSuz(d, aday, out gizli, iptal);
            if (q.Bos && gizli > 0)
            {
                gizliBoyut = Math.Max(0, hepsi - Siralayici.Yer(d, aday));
            }
        }

        // Diskte kaplanan yere göre (yalnızca bulutta duran dosya 0 sayılır: "Yer kaplayanlar").
        var sirali = Siralayici.Sirala(d, aday, Siralama.Boyut, true, iptal, kaplanan: true);
        var kirpildi = false;
        if (!q.Bos && sirali.Length > SinirliListe)
        {
            sirali = sirali.Take(SinirliListe).ToArray();
            kirpildi = true;
        }

        var toplam = q.Bos ? Siralayici.Yer(d, sirali) : -1;
        if (siralama != Siralama.Boyut || !azalan)
        {
            sirali = Siralayici.Sirala(d, sirali, siralama, azalan, iptal, kaplanan: true);
        }

        return new AramaSonucu(sirali, gizli) { Hal = hal, GizliBoyut = gizliBoyut, Toplam = toplam, Kirpildi = kirpildi };
    }

    /// <summary>
    /// Kopya grupları: seçilen sütuna göre sıralı (öntanımlı: dosya boyutu, büyükten; boyutu aynı olanlar fazladan kapladıkları yere göre),
    /// grubun dosyaları klasörlerine göre. Eskiden "Boyut" sütunu gruplar fazladan kapladıkları yere göre sıralıyordu: sütunda yazan boyut
    /// sırasız görünüyordu.
    /// Gruplar bölünmeden en çok <see cref="SinirliListe"/> satır.
    /// </summary>
    private static AramaSonucu KopyalariHazirla(Dizin d, int[] aday, Siralama siralama, bool azalan, int gizli, CancellationToken iptal)
    {
        var gruplar = Kopyalar.Bul(d, aday, iptal);
        long Fazla(int[] g) => d.Boyut[g[0]] * (g.Length - 1);
        var sirali = (siralama switch
        {
            Siralama.Ad => gruplar.OrderBy(g => d.KatAd(g[0]), StringComparer.Ordinal),
            Siralama.Klasor => gruplar.OrderBy(g => g.Select(i => Katlama.Kat(d.Yol(d.Ust[i]))).OrderBy(y => y, StringComparer.Ordinal).First(), StringComparer.Ordinal),
            Siralama.Tarih => gruplar.OrderBy(g => g.Max(i => d.Zaman[i])),
            _ => (IEnumerable<int[]>)gruplar.OrderBy(g => d.Boyut[g[0]]).ThenBy(Fazla),
        }).ToList();
        if (azalan)
        {
            sirali.Reverse();
        }

        var satirlar = new List<int>();
        var gosterilen = new List<int[]>();
        foreach (var g in sirali)
        {
            if (satirlar.Count > 0 && satirlar.Count + g.Length > SinirliListe)
            {
                break;
            }

            var uyeler = Siralayici.Sirala(d, g, Siralama.Klasor, false, iptal);
            satirlar.AddRange(uyeler);
            gosterilen.Add(uyeler);
        }

        return new AramaSonucu(satirlar.ToArray(), gizli, gosterilen, gruplar.Count, gruplar.Sum(Fazla));
    }

    /// <summary>Tarih seçeneğinin başlangıcı (FILETIME, UTC): bugün, bu hafta (pazartesiden), bu ay, bu yıl; 0: tarihe bakılmaz.</summary>
    private static long TarihSiniri(int k)
    {
        var bugun = DateTime.Today;
        return k switch
        {
            1 => bugun.ToFileTime(),
            2 => bugun.AddDays(-(((int)bugun.DayOfWeek + 6) % 7)).ToFileTime(),
            3 => new DateTime(bugun.Year, bugun.Month, 1, 0, 0, 0, DateTimeKind.Local).ToFileTime(),
            4 => new DateTime(bugun.Year, 1, 1, 0, 0, 0, DateTimeKind.Local).ToFileTime(),
            _ => 0,
        };
    }

    /// <summary>
    /// Sistem dosyaları düğmesi (her görünümde o görünümün seçimi): gösteriliyorsa "… gösteriliyor · gizle"; gizliyse kaç tanesinin gizlendiği
    /// (sayılmadıysa yalnızca "gizli"), klasörün içindekilerde kapladıkları yer de. Gizlenen yoksa düğme görünmez.
    /// </summary>
    private void SistemDugmesiniYaz(Gorunum g, bool gezgin)
    {
        var goster = SistemGosteriliyor(g);
        _sistemDugmesi.Visibility = goster || _gizliSistem != 0 ? Visibility.Visible : Visibility.Collapsed;
        _sistemYazi.Text = goster
            ? "sistem dosyaları gösteriliyor · gizle"
            : _gizliSistem < 0
                ? "sistem dosyaları gizli · göster"
                : gezgin
                    ? Bicim.Sayi(_gizliSistem) + " sistem öğesi gizli" + (_gizliBoyut >= 0 ? " (" + Bicim.Boyut(_gizliBoyut) + ")" : "") + " · göster"
                    : Bicim.Sayi(_gizliSistem) + " sistem dosyası gizli · göster";
        // Dar yerde yazı "…" ile kısalabilir: tamamı ipucunda da durur.
        _sistemDugmesi.ToolTip = _sistemYazi.Text + "\n\n" + SistemIpucu;
    }

    /// <summary>Kopyalarda seçili dosyanın grubu: içerikler (bir kez) karşılaştırılır, sonuç alta yazılır.</summary>
    private void KopyaGrubunuDenetle(SonucSatiri? s)
    {
        if (s is null || !_grupNo.TryGetValue(s.No, out var g) || g >= _gruplar.Count || _sonuclar.Dizin is not { } d)
        {
            // Seçim yok (liste yenilenirken bir an da boşalır): süren karşılaştırma sürer, sonucu yalnızca önbelleğe girer.
            _seciliGrup = null;
            return;
        }

        var grup = _gruplar[g];
        var yollar = grup.Select(i => d.Yol(i)).ToArray();
        var anahtar = GrupAnahtari(d, grup, yollar);
        var bas = "Seçili grup, " + Bicim.Sayi(grup.Length) + " dosya: ";
        _seciliGrup = anahtar;
        if (_karsilastirmalar.TryGetValue(anahtar, out var bilinen))
        {
            KopyaYazisi(bas + Kopyalar.Yazi(bilinen));
            return;
        }

        if (_karsilastirilan == anahtar)
        {
            KopyaYazisi(bas + "içerikler karşılaştırılıyor…");
            return;
        }

        _karsilastirmaIptal?.Cancel();
        var cts = new CancellationTokenSource();
        _karsilastirmaIptal = cts;
        _karsilastirilan = anahtar;
        KopyaYazisi(bas + "içerikler karşılaştırılıyor…");
        var son = -1;
        var gorev = Task.Run(() => Kopyalar.Karsilastir(yollar, o =>
        {
            var yuzde = (int)(o * 100);
            if (yuzde != son && yuzde < 100)
            {
                son = yuzde;
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (!cts.IsCancellationRequested && _seciliGrup == anahtar)
                    {
                        KopyaYazisi(bas + "içerikler karşılaştırılıyor… %" + yuzde.ToString(CultureInfo.InvariantCulture));
                    }
                }));
            }
        }, cts.Token), cts.Token);
        KopyaKarsilastirma = gorev.ContinueWith(t =>
        {
            if (cts.IsCancellationRequested || t.IsCanceled)
            {
                return;
            }

            _karsilastirilan = null;
            if (t.IsFaulted)
            {
                Gunluk.Hata("Kopya karşılaştırma", t.Exception!.GetBaseException());
                if (_seciliGrup == anahtar)
                {
                    KopyaYazisi(bas + "karşılaştırılamadı.");
                }

                return;
            }

            _karsilastirmalar[anahtar] = t.Result;
            // Grubun satırlarına sonucu yaz ("aynı içerik A", "farklı içerik"…): hangi dosyaların aynı olduğu görünsün.
            _grupSinifi.Clear();
            _sonuclar.NotlariYenile();
            if (_seciliGrup == anahtar)
            {
                KopyaYazisi(bas + Kopyalar.Yazi(t.Result));
            }
        }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.FromCurrentSynchronizationContext());
    }

    /// <summary>Kopya grubunun karşılaştırma önbelleğindeki anahtarı: dosyaların yolları, boyutları ve değişme zamanları.</summary>
    private static string GrupAnahtari(Dizin d, int[] grup, string[]? yollar = null) =>
        string.Join("\n", yollar ?? grup.Select(i => d.Yol(i)).ToArray()) + "\n" +
        string.Join(",", grup.Select(i => d.Boyut[i].ToString(CultureInfo.InvariantCulture) + "@" + d.Zaman[i].ToString(CultureInfo.InvariantCulture)));

    /// <summary>
    /// Kopyalarda, içerikleri karşılaştırılmış grubun satırına not: "aynı içerik" (birden çok aynı takım varsa "aynı içerik A", "B"…),
    /// "farklı içerik", "bulutta, karşılaştırılmadı", "okunamadı". Eskiden yalnızca alttaki yazı "aynı olanlar: 2 dosya" diyordu: hangileri
    /// olduğu görünmüyordu. Karşılaştırılmamış grupta ve öbür görünümlerde null.
    /// </summary>
    private string? KopyaNotu(int i)
    {
        if (_gorunum != Gorunum.Kopyalar || !_grupNo.TryGetValue(i, out var g) || g >= _gruplar.Count || _sonuclar.Dizin is not { } d)
        {
            return null;
        }

        var grup = _gruplar[g];
        if (!_grupSinifi.TryGetValue(g, out var sinif))
        {
            sinif = _karsilastirmalar.TryGetValue(GrupAnahtari(d, grup), out var s) && s.Length == grup.Length ? s : null;
            _grupSinifi[g] = sinif;
        }

        var yer = Array.IndexOf(grup, i);
        return sinif is null || yer < 0 ? null : KopyaNotu(sinif, yer);
    }

    /// <summary>Karşılaştırma sonucundan bir dosyanın notu (denetimler de kullanır).</summary>
    internal static string KopyaNotu(int[] sinif, int yer)
    {
        var c = sinif[yer];
        if (c == Kopyalar.Bulutta)
        {
            return "bulutta, karşılaştırılmadı";
        }

        if (c < 0)
        {
            return "okunamadı";
        }

        // Birden çok dosyası olan sınıflar (aynı içerik takımları), gruptaki ilk görünüş sırasıyla A, B, C…
        var takimlar = sinif.Where(x => x >= 0).GroupBy(x => x).Where(x => x.Count() > 1).Select(x => x.Key)
            .OrderBy(x => Array.IndexOf(sinif, x)).ToList();
        var t = takimlar.IndexOf(c);
        if (t < 0)
        {
            return "farklı içerik";
        }

        return takimlar.Count == 1 ? "aynı içerik" : "aynı içerik " + (t < 26 ? ((char)('A' + t)).ToString() : (t + 1).ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Kopyalarda seçili satırın altına (yolun yerine) grubun karşılaştırması; ipucunda yol ve yazının tamamı.</summary>
    private void KopyaYazisi(string metin)
    {
        _secimYazi.Text = metin;
        _secimYazi.ToolTip = (Secili?.Yol is { } yol ? yol + "\n" : "") + metin;
    }

    /// <summary>Son içerik karşılaştırmasının bitmesini beklemek için (denetimler).</summary>
    internal Task KopyaKarsilastirma { get; private set; } = Task.CompletedTask;

    // ------------------------------------------------------------------ seçim ve işlemler

    private SonucSatiri? Secili => _liste.SelectedItem as SonucSatiri;

    private void SecimDegisti()
    {
        var s = Secili;
        _islemler.Visibility = s is null ? Visibility.Collapsed : Visibility.Visible;
        // Klasörlerde gezerken klasörün ilk işlemi "içine gir" (Enter, çift tık, sağ tık menüsünün ilk satırı da).
        var gir = s is not null && IcineGirilir(s);
        var ad = gir ? "İçine gir" : "Aç";
        if (_acYazi.Text != ad)
        {
            _acYazi.Text = ad;
            _acDugmesi.ToolTip = gir ? "Bu klasörün içindekileri göster (Enter, çift tık)" : "Varsayılan programla aç (Enter, çift tık)";
            System.Windows.Automation.AutomationProperties.SetName(_acDugmesi, ad);
        }

        if (_menuAc is not null)
        {
            _menuAc.Header = ad;
        }

        _secimYazi.Text = s?.Yol ?? "";
        _secimYazi.ToolTip = s?.Yol;
        if (_gorunum == Gorunum.Kopyalar)
        {
            KopyaGrubunuDenetle(s);
        }
    }

    /// <summary>
    /// Listede fare tıkı (satir: tıklanan satır, yoksa null; tik: Windows'un tık sayacı). Çift tık: aynı satıra art arda iki tık. WPF'in kendi
    /// çift tık olayı yalnızca sayacın ikinci tıkında gelir; fare aynı yerdeyken art arda hızlı tıklarda (klasörden klasöre çift tıklayarak
    /// inerken) sayaç 3, 4… diye sürdüğü için ikinci çift tık yutuluyordu. Burada her çift sayılı tık, bir önceki tık aynı satıra geldiyse
    /// çift tıktır (Gezgin'deki gibi). "Aynı satır": aynı öğe (yoluyla). Liste iki tık arasında yenilenmiş olabilir (disk değişirken
    /// canlı yenileme 1,5 sn'de bir olur): öğe yerinde duruyorsa çift tık yine sayılır; o yere başka bir öğe geldiyse sayılmaz
    /// (kullanıcının seçmediği bir öğe açılmaz).
    /// </summary>
    internal void SatiraTiklandi(SonucSatiri? satir, int tik)
    {
        SonTikSayisi = tik;
        if (satir is null || tik % 2 != 0)
        {
            _ilkTik = satir;
            return;
        }

        var ilk = _ilkTik;
        _ilkTik = null;
        if (ilk is not null && ilk.KlasorMu == satir.KlasorMu && string.Equals(ilk.Yol, satir.Yol, StringComparison.Ordinal) && satir.Equals(Secili))
        {
            SeciliyiAc();
        }
    }

    private void SeciliyiAc()
    {
        if (Secili is not { } s)
        {
            return;
        }

        if (IcineGirilir(s))
        {
            IcineGir(s.Yol);
            return;
        }

        if (Acici(s.Yol) is { } hata)
        {
            Kutu.Goster(this, "Açılamadı", hata, uyari: true);
        }
    }

    private void SeciliKlasor()
    {
        if (Secili is { } s && KlasordeGosterici(s.Yol) is { } hata)
        {
            Kutu.Goster(this, "Klasör açılamadı", hata, uyari: true);
        }
    }

    private void YoluKopyala()
    {
        if (Secili is not { } s)
        {
            return;
        }

        try
        {
            Clipboard.SetDataObject(s.Yol, true);
            _secimYazi.Text = "Kopyalandı: " + s.Yol;
        }
        catch (System.Runtime.InteropServices.ExternalException ex)
        {
            Gunluk.Hata("Pano", ex);
            _secimYazi.Text = "Panoya kopyalanamadı (başka bir program panoyu kullanıyor); yeniden dene.";
        }
    }

    private void SurukleBirak(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            _surukleBas = null;
            return;
        }

        if (_surukleBas is null || Secili is not { } s)
        {
            return;
        }

        var p = e.GetPosition(_liste);
        if (Math.Abs(p.X - _surukleBas.Value.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(p.Y - _surukleBas.Value.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        if (e.OriginalSource is not DependencyObject o || Ust<ListBoxItem>(o) is null || (!File.Exists(s.Yol) && !Directory.Exists(s.Yol)))
        {
            return;
        }

        _surukleBas = null;
        Surukleyici(s.Yol);
    }

    private static T? Ust<T>(DependencyObject o) where T : DependencyObject
    {
        for (var d = o; d is not null; d = d is Visual || d is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
        {
            if (d is T t)
            {
                return t;
            }
        }

        return null;
    }

    private void TusaBasildi(object sender, KeyEventArgs e)
    {
        var ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        var shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        _altYukariIslendi = false;
        // Alt + ↑: üst klasör (Gezgin'deki gibi; arama kutusundayken de). Alt ile basılan tuş "sistem tuşu" olarak gelir.
        // Basılı tutulunca yinelenmez (köke kadar çıkmasın).
        if (e.Key == Key.System && e.SystemKey == Key.Up && KlasorGezgini)
        {
            if (!e.IsRepeat)
            {
                UstKlasor();
            }

            _altYukariIslendi = true;
            e.Handled = true;
            return;
        }

        switch (e.Key)
        {
            // Arama kutusu boşsa ve klasör değiştiğinden beri kutuya yazılmadıysa (arama kutusundan Enter ile klasöre girilince odak kutuda
            // kalır) Backspace orada da üst klasöre çıkar; yazılan süzgeci silerken boşalan kutuda üst klasöre çıkılmaz.
            case Key.Back when KlasorGezgini && (!_kutu.IsKeyboardFocusWithin || (_kutu.Text.Length == 0 && _kutuBosKaldi)):
                if (_kutu.Text.Length > 0)
                {
                    // Yazılı süzgeç varken, yazmak gibi: son harf silinir, odak arama kutusuna geçer (süzgeç birden kaybolmasın).
                    var metin = _kutu.Text;
                    var sil = metin.Length >= 2 && char.IsLowSurrogate(metin[metin.Length - 1]) && char.IsHighSurrogate(metin[metin.Length - 2]) ? 2 : 1;
                    _kutu.Focus();
                    _kutu.Text = metin.Substring(0, metin.Length - sil);
                    _kutu.CaretIndex = _kutu.Text.Length;
                }
                else if (!e.IsRepeat)
                {
                    // Liste seçiliyken Backspace: üst klasör. Basılı tutulunca yinelenmez.
                    UstKlasor();
                }

                e.Handled = true;
                break;
            case Key.Escape:
                _bekleyenEnter = 0;
                if (_kutu.Text.Length > 0)
                {
                    _kutu.Clear();
                }

                _kutu.Focus();
                e.Handled = true;
                break;
            case Key.F5:
                YenidenTara();
                e.Handled = true;
                break;
            case Key.Down when _sonuclar.Count > 0 && (_kutu.IsKeyboardFocused || OdakSatirdaDegil):
            case Key.PageDown when _sonuclar.Count > 0 && (_kutu.IsKeyboardFocused || OdakSatirdaDegil):
            case Key.Up when _sonuclar.Count > 0 && OdakSatirdaDegil:
            case Key.PageUp when _sonuclar.Count > 0 && OdakSatirdaDegil:
                // Arama kutusundan (aşağı ok) ya da klavye odağı hiçbir satırda değilken (liste yenilenince, başka pencereden dönünce) listeye
                // geçilir: seçili satıra, seçim yoksa ilk satıra.
                _liste.SelectedIndex = Math.Max(0, _liste.SelectedIndex);
                _liste.ScrollIntoView(_liste.SelectedItem);
                _liste.UpdateLayout();
                (_liste.ItemContainerGenerator.ContainerFromIndex(_liste.SelectedIndex) as ListBoxItem)?.Focus();
                e.Handled = true;
                break;
            case Key.Enter:
                // Basılı tutulan Enter yinelenmez (dosya art arda açılmasın, klasörlerin içine art arda girilmesin).
                if (!e.IsRepeat)
                {
                    EnterBas(ctrl || shift);
                }

                e.Handled = true;
                break;
            case Key.C when ctrl && !_kutu.IsKeyboardFocused:
                YoluKopyala();
                e.Handled = true;
                break;
            case Key.F when ctrl:
                AramayaOdaklan();
                e.Handled = true;
                break;
        }
    }

    /// <summary>
    /// Alt + ↑ işlendikten sonra Alt, ok tuşundan önce bırakılırsa Windows pencereyi menü kipine sokabilir (Alt'a tek başına basılmış gibi:
    /// sonraki tuş sistem menüsüne gider). O tek menü isteği yutulur. Alt'a tek başına basmak ve Alt + Boşluk her zamanki gibi çalışır.
    /// </summary>
    private IntPtr PencereIletisi(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int SistemKomutu = 0x0112; // WM_SYSCOMMAND
        const long TusMenusu = 0xF100; // SC_KEYMENU
        if (msg == SistemKomutu && (wParam.ToInt64() & 0xFFF0) == TusMenusu && lParam == IntPtr.Zero && _altYukariIslendi && AltMenusuEngeli)
        {
            _altYukariIslendi = false;
            handled = true;
        }

        return IntPtr.Zero;
    }

    /// <summary>Denetimler için: kapatılırsa Alt + ↑ sonrasındaki menü isteği yutulmaz (önlem olmadan ne olduğunu görmek için).</summary>
    internal bool AltMenusuEngeli { get; set; } = true;

    /// <summary>
    /// Klavye odağı pencerede hiçbir denetimde değil (liste yenilenince satırıyla birlikte gitmiş ya da pencereye yeni dönülmüş) ya da
    /// listenin kendisinde (satırlarında değil: seçim yokken ya da seçili satır görünmüyorken liste yenilendi).
    /// </summary>
    private bool OdakSatirdaDegil => Keyboard.FocusedElement is null || ReferenceEquals(Keyboard.FocusedElement, this) || _liste.IsKeyboardFocused;

    /// <summary>
    /// Enter (klasor: Ctrl / Shift ile "Klasörünü aç"). Yazılan metnin sonuçları henüz gelmediyse (yazıp hemen Enter'a basınca: arama 110 ms
    /// bekler, sonra çalışır) listede duran eski sonuçlardan biri açılmaz: arama hemen yapılır, bitince yeni sonuçların ilki açılır.
    /// </summary>
    internal void EnterBas(bool klasor)
    {
        if (_aramaBekliyor)
        {
            _bekleyenEnter = klasor ? 2 : 1;
            _enterSaati.Restart();
            if (_gecikme.IsEnabled || SonArama.IsCompleted)
            {
                Ara();
            }

            return;
        }

        EnterIsle(klasor);
    }

    private void EnterIsle(bool klasor)
    {
        if (_kutu.IsKeyboardFocused && Secili is null && _sonuclar.Count > 0)
        {
            _liste.SelectedIndex = 0;
            // Klasörlerde gezerken, önceden seçilmemiş bir DOSYA Enter ile açılmaz, yalnızca seçilir: arama kutusundan art arda Enter
            // en büyük klasörlerin içine girer, sonunda karşısına çıkan dosyayı kendiliğinden açmaz (ikinci Enter açar).
            if (!klasor && KlasorGezgini && Secili is { KlasorMu: false })
            {
                return;
            }
        }

        if (klasor)
        {
            SeciliKlasor();
        }
        else
        {
            SeciliyiAc();
        }
    }

    private void YenidenTara()
    {
        _ = _merkez.TaraAsync();
        DurumuYaz();
    }

    // ------------------------------------------------------------------ dizin durumu

    /// <summary>Kayıtlı dizin okunuyor ya da dizin daha başlatılmadı (pencere açılır açılmaz): "ilk tarama" değil, "dizin açılıyor".</summary>
    private bool DizinAciliyor => _merkez.Yukleniyor || !_merkez.Basladi;

    /// <summary>
    /// Sonuçlar yazılırken geçerli olan durum (dizin açılıyor mu, ilk tarama bitti mi) değiştiyse arama yinelenir: "Dizin açılıyor…",
    /// "… ilk kez taranıyor", "Klasör boyutları disk tarandıktan sonra gösterilir." gibi yazılar, anlattıkları durum bitince ekranda kalmaz.
    /// </summary>
    /// <summary>Elde tam dizin varken disk denetleniyor (açılışta, F5'te): o sırada program kapalıyken eklenenler henüz dizinde değil.</summary>
    private bool Denetleniyor => _merkez.Hazir && _merkez.Taraniyor;

    private bool HalDegistiyseAra()
    {
        if (_gosterilenHal == (DizinAciliyor, _merkez.Hazir))
        {
            return false;
        }

        Ara(canli: _gosterilenDizin is not null && _gosterilenDizin.Sayi > 0);
        return true;
    }

    private void DizinDegisti()
    {
        DurumuYaz();
        var d = _merkez.Dizin;
        if (!ReferenceEquals(d, _gosterilenDizin))
        {
            if (ReferenceEquals(d, _arananDizin) && !SonArama.IsCompleted && _gosterilenHal == (DizinAciliyor, _merkez.Hazir))
            {
                // Yeni dizinin araması zaten sürüyor: arkadan gelen değişiklik bildirimleri onu yeniden başlatmaz (eskiden her bildirimde
                // baştan başlıyor, disk sürekli değişirken uzun süren aramanın (kopyalar, yer kaplayanlar) sonuçları gelmiyordu).
                // Bitince, bu arada olan değişiklikler canlı yenilemeyle yansır.
                if (!_canliYenile.IsEnabled)
                {
                    _canliYenile.Start();
                }

                return;
            }

            // Yeni dizin (tarama bitti ya da kayıt yüklendi): sonuçlar yenisiyle.
            Ara(canli: _gosterilenDizin is not null && _gosterilenDizin.Sayi > 0);
            return;
        }

        if (HalDegistiyseAra())
        {
            return;
        }

        if (d.Surum != _gosterilenSurum && !_canliYenile.IsEnabled)
        {
            _canliYenile.Start();
        }
    }

    /// <summary>Canlı değişiklikler sonuçlara yansır (en sık 1,5 sn'de bir; ağır aramalarda daha seyrek; simge durumundayken hiç).</summary>
    private void CanliYenile()
    {
        if (WindowState == WindowState.Minimized || _merkez.Dizin.Surum == _gosterilenSurum)
        {
            return;
        }

        if (!SonArama.IsCompleted)
        {
            // Süren arama (yazılanın araması ya da önceki yenileme) yeniden başlatılmaz: uzun süren bir arama, disk her değiştiğinde
            // baştan başlıyor, disk sürekli değişirken sonuçlar hiç gelmiyordu. Bitince yeniden bakılır.
            _canliYenile.Interval = TimeSpan.FromSeconds(0.5);
            _canliYenile.Start();
            return;
        }

        var bekle = TimeSpan.FromTicks(Math.Max(TimeSpan.FromSeconds(1.5).Ticks, _sonAramaSuresi.Ticks * 8));
        var gecen = DateTime.UtcNow - _sonCanliYenileme;
        if (gecen < bekle)
        {
            _canliYenile.Interval = bekle - gecen;
            _canliYenile.Start();
            return;
        }

        _sonCanliYenileme = DateTime.UtcNow;
        _canliYenile.Interval = TimeSpan.FromSeconds(1.5);
        Ara(canli: true);
    }

    private void DurumSaati()
    {
        DurumuYaz();
        if (HalDegistiyseAra())
        {
            return;
        }

        // Liste boşken denetim taraması başladı ya da bitti: "Sonuç yok" yazısındaki "Disk şu an denetleniyor" satırı güncellensin
        // (denetim yeni dizinsiz biterse, ör. yarıda kalırsa, yazı yoksa ekranda kalırdı).
        if (_gosterilenDenetim != Denetleniyor && _sonuclar.Count == 0 && SonArama.IsCompleted && _gosterilenDizin is not null)
        {
            Ara(canli: true);
            return;
        }

        // İlk taramada (kayıtlı dizin yokken) bulunanlar arandıkça gösterilir (süren arama yeniden başlatılmaz).
        if (!_merkez.Hazir && _merkez.Taraniyor && SonArama.IsCompleted && _merkez.Dizin.Surum != _gosterilenSurum && (DateTime.UtcNow - _sonCanliYenileme).TotalSeconds >= 2)
        {
            _sonCanliYenileme = DateTime.UtcNow;
            Ara(canli: true);
        }
    }

    private void DurumuYaz()
    {
        var d = _merkez.Dizin;
        if (DizinAciliyor)
        {
            _donen.Visibility = Visibility.Visible;
            _dizinYazi.Text = "Dizin açılıyor…";
        }
        else if (_merkez.Taraniyor)
        {
            _donen.Visibility = Visibility.Visible;
            // Dizin hazırken (kayıttan yüklendi ya da önceden tarandı) arkadaki tarama yalnızca bir denetimdir: aramalar dizinin tamamıyla
            // yapılır, sayaç sıfırdan saymaz; yalnızca ilk taramada bulunan öğe sayısı gösterilir.
            _dizinYazi.Text = _merkez.Hazir
                ? Bicim.Sayi(d.Canli > 0 ? d.Canli : d.Sayi) + " öğe · değişiklikler denetleniyor %" + _merkez.DenetimYuzdesi.ToString(CultureInfo.InvariantCulture)
                : string.Join(" ", _merkez.Diskler) + " taranıyor… " + Bicim.Sayi(_merkez.Taranan) + " öğe";
        }
        else
        {
            _donen.Visibility = Visibility.Collapsed;
            var sayi = d.Canli > 0 ? d.Canli : d.Sayi;
            _dizinYazi.Text = Bicim.Sayi(sayi) + " öğe · " + string.Join(" ", _merkez.Diskler) +
                              (_merkez.GuncellemeBekliyor ? " · birazdan yeniden taranacak" : " · güncel");
        }

        _dizinYazi.ToolTip = "Yalnızca Windows'un kurulu olduğu disk (" + string.Join(" ", _merkez.Diskler) + ") aranır; öbür diskler ve takılı aygıtlar" +
                             " taranmaz, onlardaki dosyalar burada çıkmaz. Bu diskteki bütün dosya ve klasör adları dizinde tutulur; açılışta kayıtlı" +
                             " dizin hemen yüklenir. Program açıkken değişiklikler kendiliğinden işlenir. Kapalıyken hiçbir şey çalışmadığı için her" +
                             " açılışta, kapalıyken olan değişiklikler için disk arkada denetlenir; bu sırada aramalar kayıtlı dizinle yapılır." +
                             (_merkez.SonTaramaUtc is { } t
                                 ? "\nSon tarama: " + t.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture) + " (" + _merkez.SonTaramaSuresi.TotalSeconds.ToString("0.0", Tr) + " sn)"
                                 : "");
    }
}
