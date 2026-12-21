namespace ReliosAra.Kontrol;

/// <summary>Denetim raporu: "OK | ..." / "HATA | ..." satırları (GitHub günlüğünde okunur).</summary>
internal sealed class Rapor
{
    private readonly StreamWriter _w;
    private readonly object _kilit = new();

    public Rapor(string yol)
    {
        var tam = Path.GetFullPath(yol);
        Directory.CreateDirectory(Path.GetDirectoryName(tam)!);
        _w = new StreamWriter(new FileStream(tam, FileMode.Create, FileAccess.Write, FileShare.Read), new UTF8Encoding(false)) { AutoFlush = true };
    }

    public int HataSayisi { get; private set; }

    public int DogruSayisi { get; private set; }

    public void Yaz(string s)
    {
        lock (_kilit)
        {
            _w.WriteLine(s);
        }
    }

    /// <summary>
    /// Bir denetim bu makinede yapılamadı (ör. pencere klavye odağını alamıyor). GitHub'da (RELIOS_ARA_ATLAMA_HATA=1) hata sayılır: orada
    /// her denetim yapılabilmelidir, "yeşil" atlanan denetimleri gizlemesin. Başka yerde yalnızca yazılır.
    /// </summary>
    public void Atlandi(string s)
    {
        if (Environment.GetEnvironmentVariable("RELIOS_ARA_ATLAMA_HATA") == "1")
        {
            Hata("ATLANDI (bu makinede atlanmamalıydı): " + s);
        }
        else
        {
            Yaz("ATLANDI | " + s);
        }
    }

    /// <summary>Denetimin bilerek ürettiği günlük hataları (içinde geçen metin): gün sonunda günlükteki öbür hatalar denetim hatasıdır.</summary>
    public List<string> BeklenenHatalar { get; } = new();

    public void Hata(string s)
    {
        lock (_kilit)
        {
            HataSayisi++;
            _w.WriteLine("HATA | " + s);
        }
    }

    public void Dogru(bool kosul, string ad)
    {
        if (kosul)
        {
            lock (_kilit)
            {
                DogruSayisi++;
                _w.WriteLine("OK | " + ad);
            }
        }
        else
        {
            Hata(ad);
        }
    }

    public void Esit<T>(T gelen, T beklenen, string ad)
    {
        var esit = EqualityComparer<T>.Default.Equals(gelen, beklenen);
        Dogru(esit, ad + (esit ? "" : " (gelen: " + gelen + ", beklenen: " + beklenen + ")"));
    }

    public void Kapat() => _w.Dispose();
}
