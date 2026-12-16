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
- `--birim-kontrol <rapor>` (`Kontrol/BirimDenetimleri.cs` Linux'ta da derlenir: `/home/claude/ara-harness`, net10.0; oturumla silinirse
  Relios-k-rp'deki `yerel/harness` örnek alınarak yeniden kurulur), `--dizin-kontrol <rapor>`,
  `--pencere-kontrol <rapor> --ekran <klasör>`; iş akışında ayrıca açılış denetimi (gerçek exe).
- Exe ve ekran görüntüleri günlüğe base64 yazılır (`EXE-BASLA` / `E|`, `RESIM-BASLA` / `R|`).
- Bu ortamda NuGet kapalı: gerçek exe yalnızca GitHub'da derlenir. **Ama bütün C# kodu (pencere dahil) yüklemeden önce yerelde tip
  denetiminden geçer:** `apt-get install -y dotnet-sdk-10.0`, sonra `bash yerel/tip-denetimi.sh app/ReliosAra ReliosAra` (ilk sefer ~1 dk kurar).
  XAML'i denetlemez, programı çalıştırmaz.

## DEVİR (16 Aralık 2026, 16:15): yeni oturum önce Relios-k-rp'nin, sonra bu notu oku
Kullanıcı başka Claude hesabına geçti. Sıra: önce Relios Kırp'ın yapılacakları (onun notundaki DEVİR bölümü), sonra Ara.

- **Kullanıcıya Ara'nın exe'si verildi** (16 Aralık ~16:00, denemesi için): CI 49794963304'ün (42eeb71) derlemesi, SHA-256
  `75bf41b1d245141f7f4e3bbcb9b6225d912ce81e189f49d584bf05089ae58e4a`. Bilinen tek kusuru: kapattıktan sonraki ~3 sn içinde yeniden açılınca
  pencere gelmiyor (ikinci kopya "zaten açık" sanıp kapanıyor). Kullanıcının geri bildirimi bekleniyor.
- **3b9a33f (yüklendi, GitHub sonucu GÖRÜLMEDİ; devirde CI 49802069871 çalışıyordu):** tek pencere el sıkışması. İkinci kopya öne gelme
  isteği gönderip yanıt bekliyor (`Local\ReliosAra.OneGeldi`, 2 sn); yanıt yoksa (açık kopya kapanıyorsa) tek pencere kilidini 8 sn'ye kadar
  bekleyip kendisi açılıyor; terk edilmiş kilit (AbandonedMutexException) alınmış sayılıyor. Neden: 6796944'teki düzeltme (kilidi kayıttan önce
  bırakmak) yetmedi; CI 49799406817'de "kapatıp hemen yeniden açınca pencere gelmedi" iki Windows'ta da düştü (pencere kaybolduğu an ile kilidin
  bırakıldığı an arasında açılan kopya kapanıyordu). Geri kalan her şey (birim, dizin, pencere, açılışın öbür adımları) geçmişti.
- **Yapılacaklar:** (1) `gh run list -R soilespubgmobile/Relios-Ara`: açılış denetiminde "Kapatıp hemen yeniden açılış: pencere N ms'de geldi"
  satırı olmalı, "HATA" olmamalı. Yeşilse yeni exe'yi kullanıcıya ver (win10 işinin günlüğü → `python3 yerel/ci_al.py g.log <klasör>`), neyin
  değiştiğini bir cümleyle söyle. (2) Aşağıdaki "Sıradaki işler" (tarama hızı, ekran görüntüleri, Kırp'taki bulguların benzeri). (3) Main ve
  sürüm yayını yalnızca kullanıcının onayıyla.
- C# değişikliğinden önce: `apt-get install -y dotnet-sdk-10.0`, sonra `bash yerel/tip-denetimi.sh app/ReliosAra ReliosAra`.
  Çekirdek birim denetimleri Linux'ta: Relios-k-rp'deki `yerel/harness` örnek alınarak net10.0 bir proje kur (Cekirdek + Kontrol/BirimDenetimleri).

## Durum (16 Aralık 2026, 15:50) — önce bunu oku
- **3. koşu** (`49794963304`, 42eeb71), iki Windows'ta **hepsi geçti**: birim 150 / 150 (İngilizce ve Türkçe), dizin 44 / 44 (ağaç listesi
  1-2. karşılaştırmada durulup birebir; bütün diskler 1,44-1,84 milyon öğe, kayıt kaydedilenle aynı, rastgele 2000 öğe birebir),
  pencere 41 / 41 (arama kutusunda metin ipucuyla aynı yerde, 47 px; ekran görüntüsüyle bakıldı, düzelmiş), açılış denetimi
  (pencere ~0,4 sn, ilk tarama + kayıt 16-20 sn, bellek 457-483 MB (önceki koşuda 769 MB), boşta 20 sn'de 0,9-1,5 sn işlemci).
- Bulunan (bu commit): pencere kapanınca program dizini kaydederken (GitHub'da ~4 sn) tek pencere kilidi hâlâ tutuluyordu; o arada yeniden
  açılan program "zaten açık" sanıp kapanıyor, ekranda hiçbir şey görünmüyordu. Kilit artık kayıttan önce bırakılıyor; kayıt okunurken
  yenisi yerine konabiliyor (FileShare.Delete), konamazsa 5 kez denenir. Açılış denetimine "kapatıp hemen yeniden aç" eklendi.
- CI 49799406817 (6796944): o yeni denetim iki Windows'ta da düştü: pencere kaybolduğu an ile kilidin bırakıldığı an arasında açılan kopya
  yine kapanıyordu. Şimdi (bu commit) ikinci kopya öne gelme isteğine yanıt bekliyor (`Local\ReliosAra.OneGeldi`, 2 sn); yanıt gelmezse
  kilidi 8 sn'ye kadar bekleyip her zamanki gibi açılıyor. Geri kalan her şey geçmişti (birim, dizin, pencere, açılış).
- Tarama hızı: GitHub'da soğuk diskte 2.200-3.500 öğe/sn (ilk tarama), aynı makinede ikinci kez 16-20 sn (diskin önbelleği): yavaşlık
  makinenin diskinden.

## Durum (16 Aralık 2026, 15:19)
Program yazılmış durumda; yayımlanmadı. Kullanıcının sırası: önce Relios Kırp bitecek (onun devir notu `Relios-k-rp/CLAUDE.md`), sonra Ara.

- **1. koşu** (`49749430275`, 6752164), iki Windows'ta: birim 148 / 148 (İngilizce ve Türkçe dil ayarıyla), pencere 38 / 38, açılış denetimi geçti.
  Dizin denetimi düştü:
  - iki makinede: ağaç karşılaştırmasında bir klasörün değişme zamanı ~2 ms farklı (`uzun\klasör-0…5`), aynı fark kayıttan okunan dizinde de;
    yol, tür ve boyut aynı. Nedeni kesinleşmedi; 2505916 bunun için listeyi durulunca karşılaştırıyor.
  - yalnızca windows-2022'de: "kayıt: bütün diskler 23 MB, yazma 3737 ms, okuma 1834 ms".
- **2. koşu** (`49755556312`, 2505916): bu ikisi için yazılan düzeltmeler (liste durulunca karşılaştırma, kaydedilen öğe sayısıyla karşılaştırma)
  **hiç çalışamadı**, çünkü derleme durdu: `Kontrol/DizinDenetimleri.cs` 444. satırda `bakilan` adı aynı yöntemde ikinci kez tanımlanmıştı.
- **Bu yüklemeyle:** o değişkenin adı `denenen` yapıldı; tip denetimi temiz. Programın kendisinde değişiklik yok. Kod bu oturumda baştan sona
  incelenmedi, yalnızca bu hata düzeltildi.

### Sıradaki işler
1. `gh run list -R soilespubgmobile/Relios-Ara` ile yeni koşuya bak: dizin denetimi düzeltmeleri ilk kez çalışacak.
2. Tarama hızı: GitHub makinesinde 1.450.257 öğe 360 sn sürdü (4.024 öğe / sn), bellek 238 MB dizin, 539 MB süreç; arama 5-15 ms, yalnızca
   `system32\drivers\` 433 ms. Taramanın neden bu kadar sürdüğü (makinenin diski mi, program mı) incelenmedi.
3. Ekran görüntülerine (günlükte `RESIM-BASLA` / `R|`) bu oturumda bakılmadı.
4. Kırp'ta bulunanların benzerini Ara'da da ara: kapanışta arka plan işinin bitmesini bekleme, beklenmedik hatada pencerenin takılı kalması.
5. Hepsi temizse kullanıcıya exe'yi ver ve yayın için onayını sor.
