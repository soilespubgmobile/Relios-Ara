using ReliosAra.Cekirdek;

namespace ReliosAra.Kontrol;

/// <summary>
/// GitHub denetimleri (programın içinde; kullanıcıya görünmez):
///   --birim-kontrol &lt;rapor&gt;                    diske ve pencereye dokunmayan her şey + derlenmiş programda ağ kodu yok
///   --dizin-kontrol &lt;rapor&gt;                    gerçek disk: tarama (bağımsız listeyle karşılaştırma), canlı güncelleme, kayıt, hız ve bellek
///   --pencere-kontrol &lt;rapor&gt; --ekran &lt;klasör&gt;   gerçek pencereyle uçtan uca + ekran görüntüleri
/// Denetimler kullanıcının klasörüne dokunmaz: geçici bir klasörde çalışır.
/// </summary>
internal static partial class Denetimler
{
    public static Exception? ArayuzHatasi { get; set; }

    public static string? Kip(string[] args)
    {
        foreach (var k in new[] { "birim", "dizin", "pencere" })
        {
            if (args.Any(a => string.Equals(a, "--" + k + "-kontrol", StringComparison.OrdinalIgnoreCase)))
            {
                return k;
            }
        }

        return null;
    }

    public static int Calistir(string kip, string[] args)
    {
        var rapor = new Rapor(Program.Arguman("--" + kip + "-kontrol") ?? kip + ".txt");
        var kok = Path.Combine(Path.GetTempPath(), "relios-ara-denetim-" + kip + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(kok);
        Klasorler.Kok = kok;
        Gunluk.Yol = Path.Combine(kok, "gunluk.txt");
        try
        {
            rapor.Yaz("Relios Ara " + Sabitler.Surum + " · Windows derlemesi " + Ortam.Derleme.ToString(CultureInfo.InvariantCulture) +
                      " · dil " + CultureInfo.CurrentCulture.Name + " · " + Environment.ProcessorCount.ToString(CultureInfo.InvariantCulture) + " çekirdek · " + kip);
            switch (kip)
            {
                case "birim":
                    // Bozuk kayıt dosyaları bilerek okutulur.
                    rapor.BeklenenHatalar.Add("Dizin kaydı okunamadı");
                    Birim(rapor);
                    break;
                case "dizin":
                    DizinDenetimleri.Calistir(rapor);
                    break;
                case "pencere":
                    PencereDenetimi(rapor, Program.Arguman("--ekran") ?? "ekran");
                    break;
            }
        }
        catch (Exception ex)
        {
            rapor.Hata("Beklenmeyen: " + ex);
        }

        if (ArayuzHatasi is not null)
        {
            rapor.Hata("Arayüzde yakalanmamış hata: " + ArayuzHatasi);
        }

        try
        {
            if (File.Exists(Gunluk.Yol))
            {
                var satirlar = File.ReadAllLines(Gunluk.Yol!);
                rapor.Yaz("---- günlük ----");
                foreach (var s in satirlar.Take(400))
                {
                    rapor.Yaz("GÜNLÜK | " + s);
                }

                // Program hataları yakalayıp günlüğe yazar ve sürer: denetimler geçse de günlükte beklenmeyen bir hata varsa bu bir hatadır
                // (denetimin bilerek ürettikleri dışında).
                var beklenmeyen = satirlar.Where(s => s.IndexOf(" HATA ", StringComparison.Ordinal) >= 0 && !rapor.BeklenenHatalar.Any(b => s.IndexOf(b, StringComparison.Ordinal) >= 0)).ToList();
                rapor.Dogru(beklenmeyen.Count == 0, "günlükte beklenmeyen hata yok" +
                                                    (beklenmeyen.Count == 0 ? "" : " (" + beklenmeyen.Count.ToString(CultureInfo.InvariantCulture) + " satır; ilki: " + beklenmeyen[0] + ")"));
            }
        }
        catch (IOException)
        {
        }

        rapor.Yaz(rapor.HataSayisi == 0
            ? "SONUÇ: hepsi tamam (" + rapor.DogruSayisi.ToString(CultureInfo.InvariantCulture) + " denetim)"
            : "SONUÇ: " + rapor.HataSayisi.ToString(CultureInfo.InvariantCulture) + " hata, " + rapor.DogruSayisi.ToString(CultureInfo.InvariantCulture) + " doğru");
        rapor.Kapat();
        try
        {
            Directory.Delete(kok, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        return rapor.HataSayisi == 0 ? 0 : 1;
    }

    // ------------------------------------------------------------------ birim

    private static void Birim(Rapor r)
    {
        BirimDenetimleri.Calistir(r);
        Program.Uygulama();
        // Uzantıya göre Windows simgesi (diske dokunmadan) ve olmayan dosyayı açma.
        r.Dogru(Arayuz.Kabuk.Simge("deneme.pdf", false) is not null, "simge: .pdf");
        r.Dogru(Arayuz.Kabuk.Simge("klasör", true) is not null, "simge: klasör");
        r.Dogru(ReferenceEquals(Arayuz.Kabuk.Simge("a.pdf", false), Arayuz.Kabuk.Simge("b.PDF", false)), "simge: uzantı başına bir kez alınır");
        var yok = Path.Combine(Path.GetTempPath(), "relios-ara-olmayan-" + Guid.NewGuid().ToString("N") + ".txt");
        r.Esit(Arayuz.Kabuk.Ac(yok), "Bu öğe artık yok (taşınmış ya da silinmiş olabilir).", "aç: olmayan dosya (Türkçe ileti, hiçbir şey açılmaz)");
        r.Esit(Arayuz.Kabuk.KlasordeGoster(Path.Combine(yok, "a", "b")), "Bu öğe artık yok (taşınmış ya da silinmiş olabilir).", "klasörde göster: olmayan klasör");
        var liste = new Arayuz.SonucListesi();
        var a = BirimDenetimleri.OrnekAgac();
        var sonuc = a.D.Ara(new Sorgu("kirp"), CancellationToken.None);
        liste.Ayarla(a.D, sonuc);
        r.Esit(liste.Count, 2, "sonuç listesi: sayı");
        var satir = liste.Satir(0);
        r.Dogru(satir.Yol == a.D.Yol(sonuc[0]) && satir.Klasor == a.D.KlasorYolu(sonuc[0]), "sonuç listesi: yol ve klasör");
        r.Esit(liste.IndexOf(satir), 0, "sonuç listesi: satırın yeri");
        r.Esit(liste.IndexOf(new object()), -1, "sonuç listesi: başka nesne");
        var kok = liste;
        kok.Ayarla(a.D, new[] { a.No["C:"] });
        r.Esit(kok.Satir(0).Ad, "C:\\", "sonuç listesi: kök disk adı");
        r.Esit(kok.Satir(0).Yol, "C:\\", "sonuç listesi: kök diskin yolu");
        kok.Ayarla(a.D, new[] { a.No["C:\\Users"] });
        r.Esit(kok.Satir(0).Yol, "C:\\Users", "sonuç listesi: kökteki klasörün yolu");
        AgKoduYok(r);
    }

    private static void AgKoduYok(Rapor r)
    {
        var exe = typeof(Denetimler).Assembly.Location;
        var ben = Encoding.ASCII.GetString(File.ReadAllBytes(exe));
        foreach (var yasak in new[] { "System.Net", "HttpClient", "WebClient", "WebRequest", "TcpClient", "UdpClient", "TcpListener", "System.Web", "Socket" })
        {
            r.Dogru(ben.IndexOf(yasak, StringComparison.Ordinal) < 0, "programda ağ türü yok: " + yasak);
        }

        var kucuk = ben.ToLowerInvariant();
        foreach (var kitaplik in new[] { "ws2_32", "wsock32", "mswsock", "winhttp", "wininet", "urlmon", "iphlpapi", "dnsapi" })
        {
            r.Dogru(kucuk.IndexOf(kitaplik, StringComparison.Ordinal) < 0, "program ağ kitaplığı çağırmıyor: " + kitaplik);
        }
    }
}
