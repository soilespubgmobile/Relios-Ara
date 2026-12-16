using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using ReliosAra.Arayuz;
using ReliosAra.Cekirdek;

namespace ReliosAra;

/// <summary>
/// Giriş noktası. Kipler:
///   (yok)                                          pencere
///   --birim-kontrol, --dizin-kontrol, --pencere-kontrol: GitHub denetimleri
/// Programın internete bağlanan hiçbir kodu yoktur; kurulum ve yönetici izni gerektirmez, yalnızca kullanıcının kendi klasörüne yazar.
/// Program kapanınca arkada hiçbir şey çalışmaz.
/// </summary>
internal static class Program
{
    private const string KilitAdi = @"Local\ReliosAra.Pencere";
    private const string OneGelAdi = @"Local\ReliosAra.OneGel";
    internal static string[] Argumanlar = Array.Empty<string>();

    [STAThread]
    private static int Main(string[] args)
    {
        Argumanlar = args;
        try
        {
            var denetim = Kontrol.Denetimler.Kip(args);
            if (denetim is not null)
            {
                Ortam.Denetimde = true;
                return Kontrol.Denetimler.Calistir(denetim, args);
            }

            // Tek pencere: program zaten açıksa o pencere öne gelir.
            using var kilit = new Mutex(true, KilitAdi, out var ilk);
            using var oneGel = new EventWaitHandle(false, EventResetMode.AutoReset, OneGelAdi);
            if (!ilk)
            {
                AllowSetForegroundWindow(-1);
                oneGel.Set();
                return 0;
            }

            Gunluk.Yaz("Relios Ara " + Sabitler.Surum + " açıldı.");
            var app = Uygulama();
            using var merkez = new Merkez();
            var pencere = new AnaPencere(merkez);
            var bekleme = ThreadPool.RegisterWaitForSingleObject(oneGel, (_, _) =>
                pencere.Dispatcher.BeginInvoke(new Action(() => OneGetir(pencere))), null, -1, false);
            pencere.Loaded += (_, _) => _ = merkez.Baslat();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            var sonuc = app.Run(pencere);
            bekleme.Unregister(null);
            // Pencere kapandı: program hemen yeniden açılabilsin diye kilit kaydetmeden önce bırakılır (yoksa kayıt sürerken yeniden
            // açılan program "zaten açık" sanıp kapanır, ekranda hiçbir şey görünmez).
            kilit.ReleaseMutex();
            merkez.Dispose();
            merkez.KaydetGerekirse();
            Gunluk.Yaz("Relios Ara kapandı.");
            return sonuc;
        }
        catch (Exception ex)
        {
            Gunluk.Hata("Program", ex);
            if (!Ortam.Denetimde && Environment.UserInteractive)
            {
                MessageBox.Show("Relios Ara beklenmedik bir hatayla karşılaştı:\n\n" + ex.GetBaseException().Message +
                                "\n\nAyrıntı günlüğe yazıldı: " + Gunluk.Yol, Sabitler.Ad, MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return 1;
        }
    }

    private static void OneGetir(Window w)
    {
        if (w.WindowState == WindowState.Minimized)
        {
            w.WindowState = WindowState.Normal;
        }

        w.Show();
        w.Activate();
        var el = new WindowInteropHelper(w).Handle;
        if (el != IntPtr.Zero)
        {
            SetForegroundWindow(el);
        }

        if (w is AnaPencere a)
        {
            a.AramayaOdaklan();
        }
    }

    internal static string? Arguman(string ad)
    {
        for (var i = 0; i < Argumanlar.Length - 1; i++)
        {
            if (string.Equals(Argumanlar[i], ad, StringComparison.OrdinalIgnoreCase))
            {
                return Argumanlar[i + 1];
            }
        }

        return null;
    }

    internal static Application Uygulama()
    {
        if (Application.Current is { } mevcut)
        {
            return mevcut;
        }

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new Tema());
        app.DispatcherUnhandledException += (_, e) =>
        {
            Gunluk.Hata("Arayüz", e.Exception);
            e.Handled = true;
            if (Ortam.Denetimde)
            {
                Kontrol.Denetimler.ArayuzHatasi = e.Exception;
                return;
            }

            MessageBox.Show("Relios Ara'da beklenmedik bir hata oldu:\n\n" + e.Exception.GetBaseException().Message +
                            "\n\nAyrıntı günlüğe yazıldı.", Sabitler.Ad, MessageBoxButton.OK, MessageBoxImage.Warning);
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Gunluk.Hata("Arka plan", e.Exception);
            e.SetObserved();
        };
        return app;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(int dwProcessId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);
}
