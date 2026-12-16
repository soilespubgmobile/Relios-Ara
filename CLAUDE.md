# Relios Ara: devir notu

Kullanıcıyla her zaman Türkçe konuş. Kısa ve doğrudan ol. Depo herkese açık: kullanıcının bilgisayarının ayrıntıları
(yollar, ayarlar) buraya yazılmaz; parola ve e-posta asla yazılmaz.

## Kullanıcının kararları (16 Aralık 2026)
- İki yeni program: **Relios Kırp** (`soilespubgmobile/Relios-k-rp`) ve **Relios Ara** (bu depo). Önce Kırp, sonra Ara.
- "2 programı da yap, GitHub'a bağla, testleri orada da yap", "sorunsuz kusursuz stabil olmalı", "çevrimdışı, ağ kodu olmasın",
  "mantıklı bulduğun bir şey varsa ekle; sade, anlaşılır, profesyonel".
- Çalışma dalı `surum-1.0.0`. **main'e ve sürüm yayınına yalnızca kullanıcı onaylayınca.**
- Sürüm kuralı: düzeltme 1.0.1, özellik 1.1.0; commit mesajı sürümle başlar.
- GitHub koşusunu canlı izleme; ~30 dk sonra bak.
- Arka planda sürekli çalışan bir şey olmayacak: program kapanınca hiçbir şey çalışmaz (hizmet, görev, başlangıç kaydı yok).

## Program
- C# WPF, .NET Framework 4.8, tek exe `Relios Ara.exe`, asInvoker (yönetici izni yok), kurulum yok. Yalnızca
  `%LOCALAPPDATA%\Relios Ara` klasörüne yazar (dizin.bin, gunluk.txt).
- Dizin (`Cekirdek/Dizin.cs`): sıkı diziler (üst, ad, boyut, toplam, zaman, bayrak, tür, çocuklar), adlar ve katlanmış adlar iki
  karakter havuzunda. Yazanlar kilitle, aramalar kilitsiz (diziler büyürken yenisi doldurulup sonra yayımlanır). Çocuk hep
  üstünden sonra eklenir (klasör toplamları tek geçişte).
- Tarama (`Cekirdek/Tarayici.cs`): FindFirstFileExW (FindExInfoBasic, LARGE_FETCH, `\\?\` uzun yol), disk başına bir iş
  parçacığı; bağlantılara girilmez; kökte `$Recycle.Bin`, `System Volume Information`, `$WinREAgent`, `Config.Msi` atlanır.
- `Cekirdek/Merkez.cs`: açılışta kayıttan yükler (hemen aranır), arkada baştan tarar ve yenisiyle değiştirir (ilk taramada
  taranan dizin baştan gösterilir). Canlı güncelleme: disk başına FileSystemWatcher (64 KB), değişen klasörler 400 ms birikip
  Windows'taki hâliyle karşılaştırılır (`KlasoruYenile`). Tampon taşarsa diskler yeniden taranır (en sık 2 dk'da bir).
  Tarama sırasında gelen değişiklikler taramadan sonra uygulanır. Kayıt: tarama bitince ve kapanışta (değiştiyse).
- Kayıt (`Cekirdek/Kayit.cs`): GZip, "RELIOSARA-DIZIN" s1, silinmişler yazılmaz, disk seri numarası (değişen diskin öğeleri
  alınmaz), geçici dosya + değiştirme. Bozuk kayıt sessizce yok sayılır (tarama yapılır).
- Arama (`Sorgu`): kelimeler adda (hepsi, sırasız), `.uzantı` / `*.uzantı`, ters bölülü kelime tam yolda (klasör ipucu), tür
  süzgeci. Katlama (`Katlama.cs`): küçük harf, ı/İ → i, aksanlar atılır.
- Pencere (`Arayuz/AnaPencere.cs`): arama kutusu (110 ms gecikme), Ara / Son değişenler / Yer kaplayanlar, tür çipleri,
  sıralanan sütunlar, sanal liste (`SonucListesi`), sağ tık, sürükle-bırak, canlı yenileme (en sık 1,5 sn). Son değişenler:
  Windows / Program Files / AppData / gizli / noktalı klasörler ve gelecek tarihliler hariç, en çok 1000. Tek pencere
  (`Local\ReliosAra.Pencere` + `Local\ReliosAra.OneGel`).

## Denetimler
- `--birim-kontrol <rapor>` (`Kontrol/BirimDenetimleri.cs` Linux'ta da derlenir: `/home/claude/ara-harness`), `--dizin-kontrol <rapor>`,
  `--pencere-kontrol <rapor> --ekran <klasör>`; iş akışında ayrıca açılış denetimi (gerçek exe).
- Exe ve ekran görüntüleri günlüğe base64 yazılır (`EXE-BASLA` / `E|`, `RESIM-BASLA` / `R|`).
- Bu ortamda WPF derlenemiyor (NuGet kapalı): derleme yalnızca GitHub'da.

## Durum
- 16 Aralık: çekirdek yerelde 121 / 121. Pencere, denetimler ve CI yazıldı; ilk GitHub koşusu bekleniyor.
