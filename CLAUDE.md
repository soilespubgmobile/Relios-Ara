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
- **20 Aralık 2026: Ara yalnızca çalışan Windows'un kurulu olduğu diski arar; öbür diskleri görmez. Disk seçme ekranı yok** (aşağıdaki devir).
- **20 Aralık 2026, 05:05: "2 - 3 - 5 YAP AMA SORUNSUZ KUSURSUZ STABİL ÇEVRIMDIŞI OLSUN"** (7 maddelik listeden: sistem dosyaları düğmesi bütün
  görünümlerde, sürüm pencerede, Yer kaplayanlar'da klasörün içine girme; aşağıdaki 06:15 deviri). 4 (çoklu seçim), 6 (Ctrl + C dosyayı da
  kopyalasın), 7 (Geri Dönüşüm Kutusu'na gönder) istenmedi: yapma.
- **20 Aralık 2026, 10:38: "sorunsuz kusursuz hatasız mı kapsamlı test et titizlikle incele"** (1.2.0 için; aşağıdaki 22 Aralık deviri).
  21 Aralık 01:09 "tamam dur", 22 Aralık 00:23 "Devam et".
- **22 Aralık 2026, 01:44: "Githuba gönderince sonuçlara 24 saat sonra bakarsın"**: gönderdikten sonra koşu beklenmez, yoklanmaz.
- **23 Aralık 2026, 01:16: "Tekrardan bak gözünden kaçan mantıksız düzeltilmesi gereken bişey varmı"; 01:33: "14 hariç hepsini düzelt"**
  (ortak listeden Ara'nın maddeleri 4, 12, 13, 15-19; 14 = arama kutusundan Enter ilk sonucu açar: AYNEN KALSIN). Aşağıdaki 1.2.2 deviri.

## DEVİR (23 Aralık 2026): Ara 1.2.2, dal `claude/project-thread-cgbonj`; önce bunu, sonra aşağıdaki 22 Aralık'ı oku
Kullanıcı gözüyle yeniden bakıldı (kod okuması + bağımsız okuma); kullanıcıya verilen ortak listede (Kırp 1-11, Ara 12-19 ve 4) Ara'nın
maddeleri. "14 hariç hepsini düzelt" → düzeltme: 1.2.2. **main'e ve yayına kullanıcı onaylamadan dokunma (1.1.0, 1.2.0, 1.2.1 için sorulan
onay yanıtsız; "14 hariç" onay DEĞİL).** Zevk meselesi diye ayrıca sayılanlar (pencere boyutunu hatırlama, sıralamanın sıfırlanması, klasörler
önce, Gezgin düğmesi, Esc) istenmedi: yapma.
- **4 Sistem dosyaları seçimi görünüm başına** (`AnaPencere._sistemSecimi`: Dictionary<Gorunum, bool>): eskiden bir görünümde basılınca
  hepsine geçiyordu (aramada "gizle" → Yer kaplayanlar toplamları eksik). Klasörlerde gezerken gizlenen varsa alt yazı
  "N öğe · toplam X · gizlenenlerle Y".
- **12 Denetim taraması sürerken değişiklikler hemen** (`Merkez.IsleBirKez`: yalnızca `!Hazir` iken bekletilir): eskiden açılıştaki / F5'teki
  denetim bitene kadar (büyük diskte dakikalar) yeni kaydedilen dosya bulunmuyordu. Aynı değişiklikler bitince yeni dizine de uygulanır
  (`_taramadaBekleyen`, değişmedi). "Sonuç yok" yazısına "Disk şu an denetleniyor: …" satırı (`Denetleniyor`; liste boşken denetim başlar /
  biterse `DurumSaati` yazıyı yeniler).
- **13 Kopyalarda hangi dosyalar aynı:** karşılaştırma sonucu her satırın adının yanında soluk not (`SonucSatiri.Not`, `SonucListesi.NotVerici`,
  `AnaPencere.KopyaNotu`): "aynı içerik" (birden çok takım: "aynı içerik A / B"), "farklı içerik", "okunamadı", "bulutta, karşılaştırılmadı".
- **15 "Klasör" + 100 MB+ / 1 GB+** (`Dizin.Ara`): tür Klasör seçiliyken boyut seçeneği klasörlere (toplamlarına) uygulanır; eskiden hep boştu.
  Tür seçilmeden eskisi gibi yalnızca dosyalar. "Sonuç yok" yazısı Ara görünümünde açık seçenekleri söyler ("Açık seçenekler: Klasör · 1 GB+.").
- **16 Kopyalar "Boyut" sütunu dosya boyutuna göre** (aynı boyutta fazladan kaplanan yere göre); eskiden fazladan kaplanan yere göre
  sıralıyordu (sütun sırasız görünüyordu). Öntanımlı sıra da bu (Boyut ↓).
- **17 Backspace boş arama kutusunda da üst klasöre** (`_kutuBosKaldi`): arama kutusundan Enter'la klasöre girilince odak kutuda kalıyor,
  Backspace bir şey yapmıyordu. Klasör değiştiğinden beri kutuya yazıldıysa (süzgeç yazılıp silindiyse) çıkmaz (silerken kazara çıkılmasın).
- **18 İlk tarama sürerken** Ara, Son değişenler ve Yer kaplayanlar > Dosyalar sayısına " · tarama sürüyor, liste eksik".
- **19 Yalnızca bulutta duran dosyalar** (OneDrive "çevrimiçi"; öznitelik 0x1000 / 0x40000 / 0x400000, yalnızca dosya: `Dizin.BayrakBulut` = 16,
  kayda girer): klasör toplamlarına 0 (klasör boyutu artık diskte kaplanan yer), Yer kaplayanlar > Dosyalar'da yok, klasörün içinde kaplanan
  yere göre sıralı (`Siralayici.Sirala(kaplanan)`, `Dizin.Kapladigi`), adın yanında "bulutta" notu (bütün görünümlerde). Canlıda öznitelik
  değişince (indirildi / yeri açıldı) işaret ve toplam güncellenir. Dosyanın kendi boyut sütunu eskisi gibi gerçek boyut.
- **Denetimler:** birimde `Duzeltmeler122` (bulut işareti, toplam, sıra, kayıt, canlı; Klasör + boyut), gerçek dosya sisteminde
  `DenetimSurerkenCanli` (yavaşlatılmış denetim taraması sürerken kaydedilen dosya eldeki dizinde; Linux deneme programında canlı güncelleme
  çalışmadığı için orada atlanır; Windows'ta dizin denetimi çalıştırır). Pencerede yeni `Kontrol/PencereDenetimi122.cs` (deneme klasörü
  `Relios Ara 122 <ek>`: kopyaların boyut sırası, çevrimdışı öznitelikli dosya) + eski denetimler yeni davranışa göre: görünüm başına
  sistem seçimi, kopya notları, ilk taramada "liste eksik", denetim sürerken bulunan dosya ve yazı, boş kutuda Backspace.
- Yerelde: tip denetimi geçti; Linux deneme programı 314 / 314 (1 atlandı: canlı güncelleme). **43ffeef, koşu 51190730789
  (workflow_dispatch; GitHub sırasında ~80 dk bekledi): iki Windows'ta yeşil**, hiçbir denetim atlanmadı. Dizin denetiminde
  `DenetimSurerkenCanli` iki makinede geçti (3 dosya tarama sürerken bulundu). Pencerede 12'nin yazısı win10'da görüldü; win11'de denetim
  pencere denetimi bitmeden sona erdi (bilgi satırı; dosya bulundu). `11-kopyalar` ekran görüntüsü: notlar adın yanında soluk, düzgün.
  Exe 564.224 bayt, SHA-256 `0862c177bc5c2c55b0e1848f522350ff8d015db7a0e8b03a735a7c6bfd9e1cc3`, dosya sürümü 1.2.2.0; kullanıcıya
  `Relios-Ara-1.2.2.exe` adıyla verildi. Küçük görünüm kusuru (düzeltilmedi): gizlenen çok küçükse "toplam 2,3 MB · gizlenenlerle 2,3 MB"
  (yuvarlanınca aynı) yazıyor. **Bekleyen: main / yayın onayı.** Eski kod yeni denetimleri derlemez (yeni işlevler), o yüzden "eski kodla düşüyor" sınanmadı; eski
  davranışı doğrulayan eski denetim satırları yeni davranışa göre değiştirildi.
- Bilinen: çevrimdışı özniteliği denetimde `File.SetAttributes(Offline)` ile konur (gerçek OneDrive değil). Kullanıcının bilgisayarında DENENMEDİ.

## DEVİR (22 Aralık 2026): Ara 1.2.1, dal `claude/project-thread-cgbonj`; önce bunu, sonra aşağıdaki 06:15'i oku
Kullanıcı 1.2.0 için kapsamlı test ve titiz inceleme istedi. Yapılan: kodun tamamı yeniden okundu (üç bağımsız okuma + bu oturum), denetimlerin
kendisi de incelendi (zayıf olanlar güçlendirildi), eksik sınamalar yazıldı. Yanlış dosya açan, veri silen ya da programı çökerten bir hata
bulunmadı; ağ kodu yok; kapanınca çalışan bir şey yok. Bulunan kusurlar düzeltildi: düzeltme olduğu için 1.2.1 (sürüm kuralı). **main'e ve
yayına kullanıcı onaylamadan dokunma: 1.1.0 ve 1.2.0 için sorulan onay yanıtsız; 1.2.1 için yeniden sorulacak.**

1. **Alt çubuk iki satır** (`AnaPencere`): üstte solda sonuç sayısı + sistem dosyaları düğmesi (`WrapPanel`: sığmazsa düğme alta iner), sağda
   dizinin durumu; altta solda işlem düğmeleri + seçili yol, sağda sürüm. Alt satırın yüksekliği sabit (satır seçilince liste kaymaz).
   Neden: 1.2.0'da hepsi tek satırdaydı; bir satır seçilince işlem düğmeleri kalan yeri daraltıyor, sistem dosyaları düğmesinin "göster /
   gizle" kısmı kesiliyordu (hesapla: 1024 px genişlikte Ara görünümünde, öntanımlı 1180'de Kopyalar'da uzun özet yazısıyla). 1.2.0'da
   ÖLÇÜLMEDİ (kod okunarak bulundu); 1.2.1'de pencere denetimi en dar pencerede (860) ölçer.
2. **Çift tık** (`SatiraTiklandi`): her çift sayılı tık, önceki tık aynı satıra geldiyse çift tıktır. WPF'in kendi çift tık olayı yalnızca
   tık sayacı 2 iken gelir: aynı yerde art arda hızlı çift tıkta (klasörden klasöre inerken) ikincisi yutuluyordu. İki tık arasında liste
   yenilendiyse sayılmaz.
3. **Açılış yazıları:** `Merkez.Basladi`, `DizinAciliyor`, `HalDegistiyseAra`. Kayıtlı dizinle açılışta kayıt okunana kadar "C: diski ilk
   kez taranıyor…" yazıyordu: şimdi "Dizin açılıyor…". "… disk tarandıktan sonra gösterilir." yazısı tarama bitince kendiliğinden gider.
4. **Pencere ekranın çalışma alanına sığar** (1.2.0: hep 1180 × 780; GitHub makinesinin ekranı küçük olduğu için orada pencere ekrandan
   taşıyordu: 1.2.0 günlüğünde içerik 1044 × 780).
5. **Liste yenilenmeden önce seçim kaldırılır** (`SecimiOnceKaldir`): seçili satır varken liste kutusu eski seçimi yeni listede ararken bütün
   satırları tek tek oluşturuyor olabilir (çok sonuçta donma). Pencere denetimindeki "Yoklama (önlem olmadan…)" satırı ölçer: rapora ona göre yaz.
6. **Canlı yenileme süren aramayı yeniden başlatmaz**; sürükleme yalnızca satıra basılınca başlar; yol satırı baştan kısalır
   (`Bicim.YolKisalt`); 260 karakterden uzun yollu öğe "artık yok" denmeden işlenir (`Kabuk.Var`, `Kabuk.UzunYol`).
7. **Çekirdek:** sistem klasörünün kendisi de sistem öğesi (`Siralayici.Sistem`: kökte "gizle" denince Windows, Program Files satırları da
   gider); sorguda `klasör\*.uzantı` (`Sorgu`); bağlantıya dönüşen klasör / yerine yenisi konan klasör (`Merkez.KlasoruYenile`); yarıda
   kalan denetim taraması eski dizini ezmez (`TaramaYarimKaldi`); `Renamed` bildiriminde hata yakalanır; artık geçici kayıt dosyaları
   açılışta silinir (`Kayit.ArtiklariSil`); `Kopyalar.Karsilastir` tamponsuz okur, açarken iptal edilebilir.
8. **Denetimler:** `Rapor.Atlandi` (GitHub'da `RELIOS_ARA_ATLAMA_HATA=1`: atlanan denetim hata sayılır), günlükte beklenmeyen HATA satırı
   denetimi (`Rapor.BeklenenHatalar`), iş akışında exe sürümü = commit mesajındaki sürüm. Yeni dosya `Kontrol/PencereDenetimiEk.cs`: üçüncü
   deneme klasörü (zincir, 1100 dosya, 60 klasör, bağlantı, noktalı klasörde kopya, derin yol), ilk tarama yazıları, kök ve "gizle",
   bağlantı klasörü, ekran dışındaki seçim, "En büyük 1.000 öğe", yol satırı, dar pencere (ekran görüntüsü `13-dar-pencere`), açık klasörde
   canlı değişiklik, düğmelerin kendi tıklama yolu (`Tikla`), rastgele gezinme (70 adım, tohumlu; her adımda dizinden ayrıca hesaplananla
   karşılaştırma), bekleyen Enter'ın unutulması, yinelenen tuş, yavaş arama, **gerçek fare** (`SetCursorPos` + `mouse_event`: tık, çift tık
   zinciri, sürükleme, sağ tık, düğmeler) ve gerçek klavye ekleri (basılı tutulan Enter / Backspace, Ctrl + Enter, Ctrl + C, Ctrl + F, Esc,
   harf), menü kipi yoklaması; ikinci pencerede kayıtlı açılışın yazıları, dokunulmamış hâlden sistem düğmesi, F5 ile klasörün içindeyken
   dizin değişimi. Birimde `Duzeltmeler121`, `YerineKonanKlasorDenetimi`, `YarimTaramaHatasi`; dizin denetiminde gerçek diskte klasör ↔
   bağlantı, yerine konan klasör, uzun yol.
- Bilerek yapılmayanlar (bilinen): yazıp çok hızlı ↓ sonra Enter bir şey yapmaz (güvenli taraf); büyük / küçük harfe duyarlı klasörde
  "Build" / "build" aynı turda tek sayılır; boyutlar mantıksal boyut (hard link'ler tam sayılır; OneDrive'ın çevrimiçi dosyaları 1.2.2'de 0);
  noktayla başlayan kullanıcı klasörleri sistem sayılır (tasarım).
- Sınanamayanlar: kullanıcının bilgisayarı; %125 / %150 ölçek ve çok monitör; OneDrive; bilgisayar kapanırken kaydın yarıda kalması.
- Yerelde: tip denetimi geçti; Linux deneme programı hepsi tamam.
- **GitHub koşuları:** b466ab8 (50909266391): pencere 223 / 223 iki Windows'ta (gerçek fare ve klavye hiçbiri atlanmadan), tek hata dizin
  denetiminde: uzun yol denetimi "Windows öneksiz uzun yolu görmez" varsayıyordu, GitHub makinelerinde uzun yol desteği açık (denetim hatası).
  77aaa18: denetim makineden bağımsız; iş akışı dizin denetiminden önce `LongPathsEnabled = 0` yapar (Windows'un öntanımlısı) → 50912577374
  iki Windows'ta yeşil. Sonra kodun bağımsız okumasında (yalnızca okuma) 5 küçük kusur: çift tıkın iki tıkı arasına canlı yenileme girerse
  yutuluyordu (artık öğenin yoluyla karşılaştırılır), yeni dizinin süren araması her bildirimde yeniden başlıyordu (`_arananDizin`), yarıda
  kalan denetim taraması yeniden denenmiyordu (bir kez denenir), Renamed'de gereksiz tam tarama, `ArtiklariSil` son 2 dk'da yazılmış dosyaya
  dokunmaz ve hatası açılışı durdurmaz → **9815e3e: iki koşu (50917461653, 50917553024) dört işin hepsi yeşil**: birim 311 + 311, dizin 86,
  pencere 225, açılış tamam (pencere 283-391 ms, ilk tarama + kayıt 12-16 sn, bellek 458-485 MB, boşta 20 sn'de 0,4-2,1 sn işlemci).
  **Kanıtlar:** "Yoklama (önlem olmadan)": seçiliyken yenilemede 135-206 bin satır oluşturuluyor, pencere 219-515 ms bekliyor (seçim yokken
  12 satır, ~10 ms): 1.2.0'daki donma doğrulandı, 1.2.1'de 13-14 satır. Gerçek farede art arda üç çift tık: Windows'un tık sayaçları 2, 4, 6,
  WPF'in kendi çift tık olayı yalnızca 1 kez: 1.2.0'daki yutulan çift tık doğrulandı. Pencere 1024 × 720 / 728 (çalışma alanı; ekran 1024 × 768).
  Ekran görüntüleri (01, 04, 09, 11, 12, 13) bakıldı: iki satırlı alt çubuk düzgün, dar pencerede sistem düğmesi kesilmiyor.
  Exe 526.336 bayt, SHA-256 `806d6fd7a40f3346a4b68ece2664c562a153254e4f8096b0a349a69c7f53b943`, dosya sürümü 1.2.1.0; kullanıcıya
  `Relios-Ara-1.2.1.exe` adıyla verildi. **Bekleyen: kullanıcının onayı** (main'e alma + 1.2.1 yayını; 1.1.0 ve 1.2.0 için sorulan onay yanıtsız).
  Onay gelirse: main bu dalın ucuna ileri sarılır, yayın etiketi `v1.2.1`, hedef `main`, başlık "Relios Ara 1.2.1".
- Sınanamayanlar (bağımsız okumadan da): yerine konan klasör sezgisi klasörün değişme zamanına dayanır (zamanlar aynıysa boyut / tarih bir
  sonraki açılış taramasına kadar eski kalabilir; yollar doğru); pencere boyutu birincil ekrana göre sınırlanır (daha küçük ikinci ekran).

## DEVİR (20 Aralık 2026, 06:15): Ara 1.2.0, dal `claude/project-thread-cgbonj`; önce bunu, sonra aşağıdaki 01:40'ı oku
Kullanıcı 04:25: "VAR MI MANTIKSIZ BİRŞEY ARA DA ?", "FİKRİN VAR MI DAHA İYİ OLMASI İÇİN?". Kod değiştirilmeden 7 maddelik liste verildi:
1 Yer kaplayanlar > Klasörler'de iç içe klasörler ayrı satır, aynı yer üst üste görünüyor; 2 sistem dosyaları üç görünümde üç ayrı kural;
3 sürüm pencerede yazmıyor; 4 çoklu seçim; 5 Yer kaplayanlar'da klasörün içine girme (1'i de çözer); 6 Ctrl + C dosyayı da kopyalasın;
7 Geri Dönüşüm Kutusu'na gönder. 05:05: **"2 - 3 - 5 YAP AMA SORUNSUZ KUSURSUZ STABİL ÇEVRIMDIŞI OLSUN"**. Özellik: sürüm 1.2.0 (kullanıcının
elinde 1.1.0 adlı exe var; 1.1.0 yayımlanmadı, 1.2.0 onu da içerir). **main'e ve yayına kullanıcı onaylamadan dokunma: 1.1.0 için sorulan
onay yanıtsız kaldı, 1.2.0 için yeniden sorulacak.**

1. **Sistem dosyaları düğmesi dört görünümde (2).** `AnaPencere._sistemSecimi` (bool?): düğmeye basılınca seçim bütün görünümlerde geçerli
   (program kapanana kadar; kaydedilmez). Basılmadıysa her görünüm önceki öntanımlısında kalır (`SistemGosteriliyor`): Yer kaplayanlar'da
   gösterilir (yer hesabı eksik kalmasın: AppData, Program Files en çok yer kaplayanlardır), Ara / Son değişenler / Kopyalar'da gizli.
   Yani hiçbir görünümün ilk hâli değişmedi; Son değişenler ve Yer kaplayanlar düğmeyi kazandı. Düğme yazısı: gösteriliyorsa "sistem
   dosyaları gösteriliyor · gizle"; gizliyse "N sistem dosyası gizli · göster", sayılmadıysa "sistem dosyaları gizli · göster". Sayı Ara'da
   ve klasörün içinde tam; Son değişenler ve Yer kaplayanlar > Dosyalar'da liste dolmadıysa tam, dolduysa (1000) sayılmaz:
   `Siralayici.Ilkler` sistem kuralına yalnızca gerektiği kadar öğede bakar (hız eskisi gibi; `AramaSonucu.Gizli` -1). Kopyalar eskisi gibi
   sayısız. Gizlenen yoksa düğme görünmez. Ortak süzgeç `Siralayici.SistemsizSuz`.
2. **Sürüm sağ altta (3):** `_surumYazi` "sürüm 1.2.0" (yenile düğmesinin sağında, soluk; `Sabitler.Surum`).
3. **Klasörlerde gezme (5; 1'i de çözer).** Yer kaplayanlar > Klasörler artık içinde bulunulan klasörün (`_icKlasor`: yol; null: diskin kökü;
   her aramada `Dizin.Bul` ile çözülür, çünkü yeni dizinde öğe numaraları değişir) doğrudan içindekileri gösterir: dosyalar ve klasörler
   birlikte, boyuta göre (`Siralayici.Icindekiler`); altta "N öğe · toplam X" (satırların toplamı). İç içe klasörler ayrı satır olmadığı
   için aynı yer iki kez görünmez. Süzgeç yazılıysa o klasörün altındaki (her derinlikte) uyanların en büyük 1000'i. Klasörde Enter / çift
   tık / ilk düğme / sağ tık menüsünün ilk satırı "İçine gir" (`IcineGirilir`, `IcineGir`); dosyada "Aç". Üstte yol satırı ve "Üst klasör"
   (`UstKlasor`; Alt + ↑, liste odaktayken Backspace; kökte sönük); çıkılan klasör seçili gelir (`_secilecekYol`). Girince ve çıkınca süzgeç
   temizlenir. Klasör dizinde yoksa (içindeyken silindi) "Bu klasör artık yok…"; `UstYol` o zaman yoldan bir basamak yukarı çıkar.
   Bağlantı (junction) klasörü: içi taranmadığı için boş, yazısı bunu söyler. Sistem dosyaları gizliyken: klasörün içinde gizli işaretli
   öğeler ayrılır, düğmede sayısı ve kapladığı yer yazar ("1 sistem öğesi gizli (1,9 MB) · göster"); içine girilen klasörün kendisi sistem
   yeri ise (`Siralayici.SistemYeri`: Windows, AppData, noktalı klasör…; kullanıcı kendisi girdi) içindekiler ayrılmaz. Arama kutusundan
   Enter, seçim yokken: ilk satır klasörse içine girer, dosyaysa yalnızca seçer (art arda Enter bir dosyayı kendiliğinden açmasın).
   İlk taramada eskisi gibi "Klasör boyutları disk tarandıktan sonra gösterilir."
4. **Bu sırada bulunan hatalar (eski koddan):** basılı tutulan Enter yineleniyordu (seçili dosya art arda açılırdı; bütün görünümlerde):
   şimdi yinelenen Enter işlenmez (`e.IsRepeat`). Sonuçları beklenen Enter (`_bekleyenEnter`) görünüm / seçenek değişince unutulmuyordu
   (çok dar bir aralıkta başka listenin ilk öğesini açabilirdi): şimdi `GorunumSec`, `SiralamaSec`, `SistemDosyalari` ve seçenek düğmeleri
   sıfırlar. `Dizin.Bul` yalnızca harfi farklı iki kardeşten (büyük / küçük harfe duyarlı klasör) hep ilkini buluyordu: şimdi birebir
   aynı adlı olan öncelikli (`AdBirebir`).
4b. **İkinci okumada (bağımsız inceleme) bulunup düzeltilenler:** boş / artık olmayan klasöre girilince odak arama kutusuna gidiyor,
   Backspace üst klasöre çıkarmıyordu → klasörlerde gezerken boş listede odak listede kalır (`OdagiListeyeVer`). Liste odaktayken Backspace
   yazılı süzgeci birden silip yukarı çıkıyordu → süzgeç yazılıysa yazmak gibi son harfi siler (odak kutuya geçer), boşsa üst klasör.
   Basılı tutulan Backspace / Alt + ↑ köke kadar çıkıyordu → yinelenmez. `Siralayici.Ilkler` iptal edilebilir oldu.
   **Alt + ↑ ve Windows'un menü kipi:** işlenen Alt + ↑'dan sonra Alt, ok tuşundan önce bırakılırsa Windows pencereyi menü kipine
   sokabilir (sonraki tuş sistem menüsüne gider). Önlem: `PencereIletisi` (WM_SYSCOMMAND / SC_KEYMENU, lParam 0) o tek isteği yutar
   (`_altYukariIslendi`; her tuş basışında sıfırlanır). Alt'a tek başına basmak ve Alt + Boşluk etkilenmez. Pencere denetimindeki gerçek
   klavye yoklaması (`GercekAltYukari`, keybd_event) önlemsiz hâlde menü kipine girilip girilmediğini bilgi olarak yazar.
5. **Denetimler:** birimde `GezmeVeSistemDenetimi` (klasörün içi, toplamlar, süzgeç, `Altinda`, sistem yeri, ayırma ve sayma, `Ilkler`,
   silinen klasör). Pencerede: sürüm yazısı (metin, yeri, exe'nin sürüm bilgisi); Son değişenler ve Yer kaplayanlar'da düğme, seçimin
   bütün görünümlerde geçerli olduğu; diskin kökü (yalnızca doğrudan içindekiler, "Üst klasör" sönük), deneme klasörünün içi (7 satır,
   sıra, "7 öğe · toplam …"), "İçine gir" / "Aç" yazısı, Enter ve çift tıkla girme, dosyada açma, üst klasör (çıkılan seçili), klasörün
   içinde süzme, gizli dosya (sayı + kapladığı yer), sistem klasörünün içi, içindeyken silinen klasör; klavyeyle (benzetilen tuşlar): Enter,
   Backspace, Alt + ↑ (olay WPF'in iç işleviyle "Alt ile basıldı" diye işaretlenir; işaretlenemezse "atlandı" yazar). Ekran görüntüleri
   `07-yer-kaplayanlar-klasorler` (kök), yeni `12-klasorun-ici`. İkinci commit'te: süzgeç yazılıyken Backspace, boş klasör; **gerçek klavye
   olayları** (Windows'un giriş kuyruğuna `keybd_event`; önce gerçek ↓'nin pencereye ulaştığı sınanır, ulaşmıyorsa "atlandı"): Backspace,
   Alt + ↑ iki bırakma sırasıyla, ardından menü kipi (`GetGUIThreadInfo`) ve sonraki tuşun listeye ulaştığı. Pencere denetimleri artık
   aramanın SON hâlini bekler (`Bitsin`: araya giren canlı yenileme beklenen aramanın yerini alabiliyordu).
- **e8013b8'in CI'ı (50570830878, workflow_dispatch): iki Windows'ta yeşil** (12 dk): yeni denetimlerin hepsi geçti (sürüm "sürüm 1.2.0",
  sağ alt köşesi 1027, 753 / pencere 1044 × 780; diskin kökü 41 öğe · toplam 158 GB; deneme klasörü 7 öğe; çift tık, Enter, Backspace,
  Alt + ↑ (işaretleme çalıştı), silinen klasör). Ekran görüntüleri `07` ve `12`'ye bakıldı: yol satırı, sönük "Üst klasör", sürüm düzgün.
- Yerelde (ikinci commit): tip denetimi geçti; Linux'ta 266 / 266.
- **7401efb'nin (ikinci commit) CI'ı (50573687713, workflow_dispatch): iki Windows'ta yeşil** (14 dk): birim 277 + 277, dizin 70,
  pencere 144, açılış tamam (ilk tarama + kayıt 16-23 sn, boşta 20 sn'de 1,1-1,3 sn işlemci, kapatıp hemen açınca pencere 314-317 ms;
  günlükteki taramaların hepsi yalnızca C:). **Gerçek klavye denetimleri iki makinede de çalıştı (atlanmadı):** gerçek ↓ listeye geçti,
  gerçek Backspace üst klasöre çıkardı, gerçek Alt + ↑ iki bırakma sırasıyla üst klasöre çıkardı, pencere menü kipine girmedi, sonraki
  tuş listeye ulaştı. **Yoklama:** önlem kapalıyken de (önce Alt bırakılınca) pencere menü kipine GİRMEDİ (iki makinede): `PencereIletisi`
  bu makinelerde gereksiz çıktı; zararsız olduğu (Alt + ↑ onunla da çalışıyor) ve başka Windows sürümlerine karşı önlem olduğu için kaldı.
  Exe 384.000 bayt, SHA-256 `a3755e0389875ffa506690a6737b7a5186267f7e5c16e890b053722ab304ba87` (win10 günlüğünden, SHA uyuyor); kullanıcıya
  denemesi için `Relios-Ara-1.2.0.exe` adıyla verildi. Ekran görüntüleri `06`, `07`, `12`'ye bakıldı. Bu commit yalnızca not.
- **Bekleyen: kullanıcının onayı** (main'e alma + 1.2.0 yayını soruldu). Onay gelirse: main bu dalın ucuna ileri sarılır (1.0.2 ve 1.1.0'ı
  da taşır), yayın etiketi `v1.2.0`, hedef `main`, başlık "Relios Ara 1.2.0"; yayını önceki sürümlerde kullanıcı kendisi açtı.
- Kullanıcının bilgisayarında DENENMEDİ. Fare olayları (çift tık) denetimde benzetilir; klavye hem benzetilerek hem gerçek olaylarla denendi.
- Bilinen, tasarım: sistem dosyaları seçimi yapıldıktan sonra "seçilmemiş" hâle dönülmez (1.2.2'de seçim görünüm başına: Ara'daki seçim
  Yer kaplayanları değiştirmez). Klasörlerde gezerken "Klasör" sütunu her satırda aynı yolu gösterir (süzünce farklı).

## DEVİR (20 Aralık 2026, 01:40): Ara 1.1.0, dal `claude/project-thread-cgbonj`; önce bunu, sonra aşağıdaki 03:10'u oku
Kullanıcı 20 Aralık 00:29: Ara'da hangi disklerin aranacağı seçilebilsin, "hata varsa da çöz"; "mantıklı ve sorunsuz kusursuz olsun",
"stabil olsun". 00:36: "varsayılan c diski tarasın ve açılsın". **00:42 (öncekilerin yerine): "sadece Tek windowsun olduğu c diski tarasın",
"diğer depolama birimlerini görmesin".** Yani disk seçimi YOK. Davranış değişikliği: 1.1.0 (sürüm kuralı; yayımlanmamış 1.0.2 düzeltmesini de
taşır: dal `surum-1.0.2`'nin (8c0a720, CI 50185332374 yeşil) üstünde). Bu oturum yalnızca `claude/project-thread-cgbonj` dalına yazabiliyordu.
**main'e ve yayına kullanıcı onaylamadan dokunma; onay bu commit'te henüz yok.**

1. **Yalnızca Windows'un diski:** `Tarayici.Diskler()` tek öğe döndürür: `Tarayici.SistemDiski()` (Windows klasörünün diski; alınamazsa
   sistem klasörü, sonra `SystemDrive`, hiçbiri yoksa "C:"; Windows başka harfe kuruluysa o harf). Öbür diskler hiç sorulmaz
   (`DriveInfo.GetDrives` programda artık yok): listelenmez, taranmaz, izlenmez; sonradan takılan disk / USB de. Başka diskteki ikinci
   Windows sayılmaz (yalnızca çalışan). Ayar dosyası, seçim ekranı yok.
2. **Önceki sürümün kaydı** (bütün diskler vardı): `Kayit.Oku(yol, aranan)` aranmayan diskin öğelerini almaz, o diskin seri numarasını da
   sormaz (`Dizin.KayittaAtilan`). `Merkez.Baslat` böyle kaydı "kaydedilmiş" saymaz: tarama bitince ya da kapanışta dosya yalnızca
   Windows'un diskiyle yeniden yazılır. Kayıt biçimi değişmedi (sürüm 2).
3. **Pencere yazıları:** "C: diski ilk kez taranıyor…", durum "C: taranıyor… N öğe" / "N öğe · C: · güncel", sonuç yokken "Sonuç yok.
   Yalnızca C: diski aranır (Windows'un kurulu olduğu disk).", durum ipucu, "Diski yeniden tara (F5)"; README.
4. **Hata taramasında bulunanlar** (hepsi bu commit'te):
   (a) Klasör boyutları (boyut sütunu, boyuta göre sıralama, alttaki öğe sayısı) canlı değişikliklerden sonra yalnızca "Yer kaplayanlar >
   Klasörler" gösterilirken yenileniyordu: aramada açıkken oluşturulan klasörün boyutu boş, büyüyenin eski kalıyordu. Şimdi
   `Dizin.ToplamlariGuncelle` (dizinin sürümü son hesaptan beri değiştiyse; kilitte) her sonuç yenilemesinde (`AnaPencere.Ara`; ilk taramada
   değil). `Merkez._toplamlarEski` kalktı (bayrak sürümden sonra yazıldığı için arada kaçabiliyordu).
   (b) `.gitignore`, `.env` gibi adın tamamı uzantı olan dosyalar uzantıyla aranınca bulunmuyordu (`Dizin.Uyar`: `uz > u.Length` → `>=`).
   (c) Yazıp hemen Enter'a basınca (arama 110 ms bekler) listede duran ESKİ sonuçlardan seçili / ilk öğe açılıyordu. Şimdi `EnterBas`:
   sonuçlar eskiyse (`_aramaBekliyor`) arama hemen yapılır, Enter sonuç gelince işlenir (`_bekleyenEnter`; yazı yeniden değişirse, Esc'te ya
   da 4 sn'den uzun sürerse unutulur). Yazı beklerken gelen canlı yenileme de artık yeni arama sayılır (eski seçimi taşımaz).
   (d) Liste her yenilendiğinde (canlı yenileme, sıralama, tarama bitimi) satırlar yeniden oluşur; klavye odağı eski satırla birlikte
   gidiyor, ok tuşları çalışmıyordu. Şimdi odak yenilemeden sonra seçili satıra (yoksa listeye, liste boşsa arama kutusuna) geri verilir
   (`OdagiListeyeVer`); odak hiçbir satırda değilken ok tuşları yine listeye girer (`OdakSatirdaDegil`; pencere etkin değilken yenilenip
   geri dönülünce de).
   (e) "Aç" / "Klasörünü aç" / "Yolu kopyala" ve başlık çubuğu düğmeleri tıklanınca klavye odağını alıyordu (ok tuşları gezinmiyordu):
   artık odak almazlar (öbür düğmeler gibi).
   (f) Küçükler: `Dizin.Kokler` kilitsiz okunuyordu (`KokleriAl`); kapanışta bekleyen canlı güncellemeler artık işlenmez (kapanış beklemez;
   açılışta disk zaten denetlenir).
   (g) "Aç" (Enter, çift tık) dosyayı Relios Ara'nın o anki çalışma klasöründe başlatıyordu; Gezgin'deki çift tık dosyanın kendi klasöründe
   başlatır. Dosyalarını göreli yolla arayan program onları bulamaz, .bat / .cmd yanlış klasörde çalışırdı. Şimdi `Kabuk.Ac` çalışma
   klasörünü dosyanın klasörü yapar. Pencere denetimi: başladığı klasörü yazan küçük bir .cmd açılır (ikinci commit).
5. **Denetimler:** birimde disk adı / sistem diski, çok diskli eski kaydın süzülmesi, toplamlar, uzantı; `BirimDenetimleri.EskiKayit`
   (iki klasör iki "disk" yerine: eski kayıt yüklenince öbür diskin dosyaları ilk andan itibaren yok, kayıt yeniden yazılır; Linux deneme
   programı ve Windows'ta dizin denetimi çağırır). Dizin denetimi: `Diskler()` tek ve Windows'un `SystemDrive`'ı; makinede başka sabit disk
   varsa oraya konan dosya dizine girmiyor ve orası izlenmiyor (yoksa "atlandı" yazar). Pencere: yazılar, klasör boyutu (5 MB → 8 MB),
   Enter (`Acici` / `KlasordeGosterici` denetimde kayıt tutar), klavye odağı (tuş ve fare olayları benzetilir; pencere odak alamazsa
   "atlandı" yazar; "Yoklama" satırları düzeltme olmadan ne olduğunu bilgi olarak yazar). Açılış denetimi: günlükteki bütün "Tarama bitti"
   satırları yalnızca `SystemDrive` ile bitmeli.
- **Yerel tip denetimi artık gerçek 4.8 tanımlarıyla:** NuGet bu oturumda açıktı; `Microsoft.NETFramework.ReferenceAssemblies.net48` paketi
  açılıp `NET48_REF=<paket>/build/.NETFramework/v4.8 bash yerel/tip-denetimi.sh app/ReliosAra ReliosAra` (mono ve dotnet/wpf gerekmez;
  kullanıcı kurulumu onayladı). Linux deneme programı: `dotnet build yerel/harness -c Release`, sonra `dotnet yerel/harness/bin/Release/net10.0/harness.dll <rapor>`.
- Yerelde: tip denetimi geçti; Linux'ta 234 / 234. Yeni denetimler eski kodla düşüyor (uzantı ve geçiş: denendi).
- **8dec2cc'nin CI'ı (50547570564, workflow_dispatch; bu dal iş akışının push dallarında yok): iki Windows'ta yeşil**, 12-14 dk: birim 245 + 245,
  dizin 70, pencere 90, açılış tamam. İki makinede de D: vardı: "öbür disk (D:) taranmadı", "öbür disk izlenmiyor" geçti; açılışta günlükteki
  3 taramanın hepsi yalnızca C:. Klavye odağı denetimleri atlanmadı (pencere odağı aldı). Ekran görüntüleri `01-ilk-tarama` ("C: diski ilk
  kez taranıyor…", "C: taranıyor… N öğe") ve `08-sonuc-yok` ("Yalnızca C: diski aranır…", sağ altta "N öğe · C: · güncel") düzgün.
  **(d) için yoklama:** düzeltme olmadan liste yenilenince klavye odağı kaybolmuyor, satırdan LİSTENİN KENDİSİNE geçiyor (seçim kalkıyor);
  o hâlde ok tuşunun ne yaptığını ikinci commit'teki "Yoklama 1 / 2" satırları yazar. Exe 333.312 bayt (denetimler exe'nin içinde).
- **b314964 (ikinci commit: (g) ve denetimi, iki yoklama satırı) CI 50550701080: iki Windows'ta yeşil** (12-16 dk): birim 245 + 245,
  dizin 70, pencere 91, açılış tamam (pencere 268-384 ms, ilk tarama + kayıt 14-16 sn, bellek 323-476 MB, boşta 20 sn'de 1-1,6 sn işlemci,
  kapatıp hemen açınca 212-335 ms; soğuk tam tarama 1,45-1,84 milyon öğe 458-714 sn). "Aç: dosya kendi klasöründe başlatılıyor" geçti
  (programın çalışma klasörü başka bir yerdi). **(d)'nin kanıtı, iki makinede aynı:** "Yoklama 2 (düzeltme olmadan; odak listenin 2.
  satırında iken liste yenilenir, seçim 2. satıra geri konur): klavye odağı listenin kendisinde, seçili satır 2; aşağı ok → seçili satır 0
  (3 olmalıydı)". Yani önceki sürümlerde her canlı yenilemeden sonra ok tuşu sıradaki satıra değil listenin BAŞINA atlıyordu (odak
  kaybolmuyordu); düzeltmeyle 2 → 3. Tuş ve fare olayları denetimde benzetilir (gerçek klavye değil).
  Exe 335.872 bayt, SHA-256 `b67515c319e7b432fea5c46e17c50c3d3dc35e8999644b704d018d982f38744c` (günlükten çıkarıldı, SHA uyuyor); kullanıcıya
  denemesi için `Relios-Ara-1.1.0.exe` adıyla verildi. Bu commit yalnızca not.
- **Bekleyen: kullanıcının onayı** (main'e alma + 1.1.0 yayını soruldu; yanıt gelmeden 1.2.0 istendi: yukarıdaki 06:15). Onay gelirse: main bu dalın ucuna ileri sarılır (1.0.2'yi de taşır),
  yayın etiketi `v1.1.0`, hedef `main`, başlık "Relios Ara 1.1.0"; yayını önceki sürümlerde kullanıcı kendisi açtı (oturum açamıyordu).
- Bilinen, tasarım: başka diskteki dosyalar hiç bulunmaz (kullanıcının isteği; kullanıcıya söylendi). Kullanıcının bilgisayarında DENENMEDİ.

## DEVİR (18 Aralık 2026, 03:10): Ara 1.0.2, dal `surum-1.0.2`; önce bunu, sonra aşağıdaki 22:30'u oku
01:32 kullanıcı: "titizlikle incele hata var mı"; hangisi diye sorulunca "İkisi de" (Kırp 1.0.1 ayrı: Kırp notu). Ara'da ikinci inceleme:
1.0.1'in değişiklikleri yeniden okundu (sorun yok: `Kayit.Anlik`'in paylaştığı dizilerde yalnızca yeni öğeler yazılır, `Sil(ust, cocuklar)`,
`UzunAd` özyinelemesi sonlanır, `SonucSatiri.Equals`), ayrıca Program (tek pencere), Kabuk, Parca, Kutu. Düzeltme 1.0.2 (sürüm kuralı);
dal `surum-1.0.2` (main'den). **main'e ve yayına kullanıcı onaylamadan dokunma.**
1. **Windows'un yasakladığı karakterli adlar** (", <, >, |, denetim karakteri; ör. Linux'ta NTFS diske yazılmış "a|b.txt"; tarama
   bunları dizine alır, çünkü Windows'un listesi verir): .NET Framework'ün Path işlevleri böyle adda hata veriyor.
   (a) Sonuç satırı oluşturulurken simge için `Path.GetExtension` (`Kabuk.Simge`): liste çizilemiyor, her çizimde "beklenmedik hata"
   kutusu (Son değişenler / Yer kaplayanlarda aramadan da çıkabilir). (b) Canlı güncellemede `Path.GetDirectoryName` (`BildirIc`,
   `KlasoruYenile`): her bildirimde hata, ardından bütün disklerin yeniden taranması. (c) "Klasörde göster"de yakalanmayan hata.
   Şimdi `Tarayici.Ust` (önce Path.GetDirectoryName; hata verirse elle) ve `Tarayici.Uzanti` (elle); "Aç" anlaşılır ileti verir
   (`Kabuk.YasakKarakter`), "Klasörde göster" bulunduğu klasörü açar. Denetimler: birimde `YolDenetimi`; pencerede böyle bir öğe
   dizine doğrudan eklenir (Windows'ta böyle dosya oluşturulamaz): satır hatasız gösteriliyor, açılınca o ileti.
- Yerelde: tip denetimi geçti; birim (Linux) hepsi tamam. **GitHub sonucu GÖRÜLMEDİ.**

## DEVİR (17 Aralık 2026, 22:30; 18 Aralık 01:00 yayımlandı): 1.0.1, dal `surum-1.0.1`; önce bunu, sonra aşağıdaki 04:50'yi oku
21:42 kullanıcı: "ARA KAPSAMLI İNCELE HATA VAR MI?". 1.0.0'ın yayınını kullanıcı henüz açmamıştı (etiket / yayın yoktu). Bütün program kodu
satır satır okundu. Düzeltmeler 1.0.1 (sürüm kuralı); yeni çalışma dalı `surum-1.0.1` (main'den; iş akışı artık `surum-*` dallarında da
çalışır). main 1.0.1'e kullanıcının onayıyla taşındı (aşağıda "Yayın").

**bcdcca5: tip denetimi ve Linux'ta 172 / 172 (`yerel/harness`); GitHub sonucu aşağıda.**
1. **Her tarama bitiminde pencere donabiliyordu (gerçek hata):** tarama bitince dizin kaydedilir; `Kayit.Kaydet` dizinin kilidini sıkıştırma
   boyunca (1-4 sn) tutuyordu. Bir satır seçiliyken canlı yenileme seçili öğeyi yeni dizinde arar (`AnaPencere.Ara` → `d.Bul` →
   `CocuklariAl`, kilit): pencere kayıt bitene kadar donuyordu (açılıştaki denetim, F5, taşan bildirim). Şimdi kilitte yalnızca o anki hâl
   alınır (`Kayit.Anlik`: boyut, zaman, bayrak, kökler kopyalanır; üst, ad dizileri paylaşılır: eklenen öğenin üstü ve adı hiç değişmez),
   yazma kilitsiz. Birim denetimi: 600 bin öğelik kayıt sürerken en uzun bekleme 6 ms (eski kodla 571 ms, denetim düşüyor), kayıt tutarlı.
2. **Sistem dosyası kuralı fazla genişti:** Windows, Program Files, Intel, AMD, NVIDIA, Recovery, PerfLogs… adları yolun HERHANGİ bir yerinde
   aranıyordu: kullanıcının "Belgeler\Intel", "Yedek\Windows" klasöründeki dosyalar aramada gizli, son değişenlerde yoktu. Şimdi bunlar
   yalnızca diskin kökünde (`Siralayici.KokGurultu`, öğenin üst zincirinde kökün çocuğu); AppData, node_modules, noktalı ve gizli klasör
   her yerde (değişmedi).
3. **Kısa (8.3) adla gelen bildirim:** Windows değişikliği, yapan program kısa adı kullandıysa kısa adla bildirir (ör. kullanıcı adı 8
   karakterden uzunsa `%TEMP%` "KULLAN~1" olur). `KlasoruYenile` dizinde bulamayınca en yakın uzun adlı üst klasörü yeniliyor, değişiklik
   dizine girmiyordu (silinen büyük geçici dosya yer kaplayanlarda kalıyordu). Şimdi önce uzun adı alınır (`Tarayici.UzunAd`,
   GetLongPathNameW; yalnızca yolda "~" varsa). Dizin denetimi: klasörün kısa adıyla `KlasoruYenile` (diskte 8.3 yoksa atlanır).
4. **Çok kaydırınca seçili satırın vurgusu kayboluyordu:** satır önbelleği (2000) boşalınca satırlar yeni nesne oluyordu; liste seçili
   satırı tanımıyor, Enter görünmeyen seçimi açıyordu. `SonucSatiri.Equals` (kuşak + sıra + öğe), `SonucListesi.IndexOf` önbelleksiz.
   Pencere denetimi: ".dll" (sistem dosyaları açık), 2500 satır, sona ve başa kaydırma, 0. satır seçili mi.
5. **Kayıt okunurken F5 / taşan bildirim:** tarama başlıyordu; okunan kayıt tarama sürerken devreye giriyor, yarım kayıt ise sürdürülmeden
   bellekte kalıyordu. `TaraAsync` artık `Yukleniyor` iken başlamaz (okuma bitince zaten başlar). Dizin denetiminin "yarım" bölümüne
   okuma sırasında `TaraAsync` eklendi (eski kodla "kaldığı yerden sürdü" düşer).
6. Küçükler: `Merkez.Dispose` ikinci kez çağrılınca (program sonunda `using`) yeniden beklemez; kopya karşılaştırmasında parça en az 4 KB
   (binlerce dosyalık grupta toplam 32 MB'ı aşmasın; eskiden dosya başına en az 64 KB); kopyalar özetinde sıralama boyuta göre değilse
   "en büyük N grup" yerine "ilk N grup gösteriliyor".
- İncelenip sorun bulunmayanlar: arama (kilitsiz okuma, dizilerin büyümesi, joker, uzantı, klasör ipucu), tarama ve yarım kayıt, canlı
  güncelleme (taşma, tarama sırasında gelenler), kayıt biçimi, tek pencere, açma / klasörde gösterme / pano / sürükleme, tarih ve boyut
  süzgeci, kopya grupları ve karşılaştırma iptali.
- Bilinen, tasarım: yer kaplayanlar dosya görünümünde pagefile.sys gibi sistem dosyaları da çıkar.

**bcdcca5'in CI'ı (50132907864):** win11 yeşil (birim 192 + 192, dizin 54, pencere 65, açılış tamam; yeni denetimlerin hepsi: kayıt
sırasında en uzun bekleme 1,6 ms, 8.3 "ALTKLA~1" yenilendi, liste kaydırmada 135.812 sonuçla "satır seçili"). win10 yalnızca makine
yavaşlığından düştü: "bütün diskler tarandı" 900 sn'de bitmedi (1,06 milyon öğe; aynı makine sabah 597 sn'de 1,83 milyon), pencere
denetimindeki aynı bekleme de; ardından gelen 13 pencere denetimi bu yüzden düştü. Yeni denetimler ve açılış denetimi orada da geçti.

**23:02 kullanıcı: "sorunsuz kusursuz stabil olmalı", "ve çevrimdışı", "ağ kodu olmasın".** Bu yüzden düşük önemli diye bırakılan iki
kusur da 1.0.1'e alındı (bu commit; tip denetimi ve Linux'ta 175 / 175):
7. **Gizleme / gösterme açıkken dizine yansımıyordu:** bildirimde öznitelik yoktu; şimdi `NotifyFilters.Attributes` ve `KlasoruYenile` gizli
   işaretini günceller (`Dizin.GizliGuncelle`). Birim (Windows listesi yerine verilen listeyle) ve dizin denetimi (dosya gizlenir, gösterilir).
8. **Çok dosya birden silinince:** `KlasoruYenile` Windows'ta artık olmayanları tek tek siliyordu (her biri üst listeyi baştan tarar);
   şimdi bir kerede (`Dizin.Sil(ust, cocuklar)`, liste bir kez süzülür). 100.000 dosya: 39 ms (tek tek .NET 10'da 489 ms; .NET
   Framework'te daha yavaş). Denetim: 2 sn'den az.
- Yavaş GitHub makinesi için: tam tarama beklemesi dizin denetiminde 30 dk, pencerede 25 dk; adım sınırları 50 / 40 dk, iş 150 dk.
- Ağ kodu: her koşuda iki ayrı denetim var (kaynak taraması `kaynak.ps1`; derlenmiş exe'de ağ türü / kitaplığı yok: `AgKoduYok`). 1.0.1'in
  yeni kodu yalnızca yerel dosya sistemi çağrısı ekledi (GetLongPathNameW).
**2fb8a1b'nin CI'ı (50146003201): iki Windows'ta yeşil.** win11 ilk denemede (birim 195 + 195, dizin 58, pencere 65, açılış). win10
iki kez yalnızca soğuk tam taramanın yavaşlığından düştü (1.174 ve 532 öğe/sn; tarama bitmeyince pencere denetimi de soğuk diskle
kaldı). Ayırmak için aynı saatte main'de (1.0.0 kodu) kıyas koşusu 50154868189: win10 yeşil (2.488 öğe/sn). Tarama koduna 1.0.1'de
dokunulmadığı git diff ile görüldü; win10 işi üçüncü kez çalıştırıldı (deneme 3): **yeşil**, soğuk tarama 1.842.221 öğe 579,8 sn
(3.177 öğe/sn, kıyastan hızlı): yavaşlık makinedendi. Deneme 3: birim 195 + 195, dizin 58, pencere 65 (liste kaydırma 206.144 sonuçla
"satır seçili"), açılış tamam (pencere 386 ms, ilk tarama + kayıt 21 sn, bellek 484 MB, boşta 20 sn'de 1,22 sn işlemci, kapatıp hemen
açınca 321 ms). Exe 300.032 bayt, SHA-256 `62a89af9044bb86d8a02d017957a15f526e5fd29d9324b19c0107438e637ce8d`.

**Yayın (18 Aralık 01:00):** kullanıcı 17 Aralık 23:08'de onay verdi ("oany veriyom": denetimler yeşilse main 1.0.1). main bu notun
commit'ine taşındı (27fa4bb'den ileri sarma; önce 2fb8a1b'ye itildi, bu yüzden main'de 2fb8a1b için bir CI koşusu daha başladı: 50167762468,
sonucu görülmedi, aynı kod). 1.0.0 yayını hiç açılmadı (etiket yok); kullanıcıya `Relios-Ara-1.0.1.exe` ve sürüm notu
verildi, yayını kendisi açacak: etiket `v1.0.1`, hedef `main`, başlık "Relios Ara 1.0.1". **Bekleyen iş yok.** Sonraki değişiklikler
sürüm kuralıyla (düzeltme 1.0.2, özellik 1.1.0; özellikten önce sor), dal `surum-<sürüm>`.

## DEVİR (17 Aralık 2026, 04:50): önce bunu, sonra aşağıdaki 22:05'i oku
17 Aralık 01:06 kullanıcı: "başka var mı fikrin, kesin işimize yarar dediğin". Üç öneri sunuldu; 04:25: **"hepsini ekle"**. Yayın onayı
(Kırp + Ara, main + 1.0.0) hâlâ yok; yayından önce eklendiği için 1.0.0'a girer (kullanıcıya böyle söylendi).

**Bu commit: tip denetimi ve Linux'ta 168 / 168 (`yerel/harness`). GitHub sonucu GÖRÜLMEDİ.**
1. **Sistem dosyaları aramada ayrılır** (Ara ve Kopyalar görünümü): Son değişenlerdeki kural ortak oldu (`Siralayici.Sistem`: gizli / sistem
   öğe, gizli klasörün içi, Windows, ProgramData, Program Files, AppData, node_modules… ya da noktayla başlayan klasör). Altta düğme:
   "N sistem dosyası gizli · göster" / "sistem dosyaları gösteriliyor · gizle" (oturum boyunca; kaydedilmez). Hepsi sistemdeyse boş yazı
   "Sonuç yok; N sistem dosyası gizli…". Yer kaplayanlar değişmedi.
2. **Tarih ve boyut** (yalnızca Ara görünümü, seçim satırının altında ikinci satır): Değiştirilme Her zaman / Bugün / Bu hafta (pazartesiden)
   / Bu ay / Bu yıl (yerel takvim); Boyut Her boyut / 100 MB+ / 1 GB+ (1024 tabanlı; klasörler çıkar). `Sorgu.EnEskiZaman`, `EnAzBoyut`
   (`Dizin.Ara` içinde). Seçenek varken boş arama da listeler.
3. **Kopyalar** (4. görünüm): aynı katlanmış ad + aynı boyut (> 0), yalnızca dosya (`Kopyalar.Bul`: önce boyuta göre sıralar, boyutu tek
   olanın adına bakmaz). Gruplar öntanımlı fazlalığa (boyut × (sayı − 1)) göre, sütunlar grupları sıralar; grup içi klasöre göre; gruplar
   bölünmeden en çok 1000 satır. Satır seçilince grubun içerikleri arkada karşılaştırılır (`Kopyalar.Karsilastir`: dosyalar birlikte 1 MB'lık
   parçalarla okunur, ayrılan bırakılır; boyutu değişmiş farklı sayılır; çevrimdışı / bulut yer tutucusu (0x1000, 0x40000, 0x400000)
   okunmaz: indirilmesin diye). Sonuç altta (`Kopyalar.Yazi`: "içerikleri aynı." / "içerikleri farklı (aynı olanlar: 2 dosya)." …), oturumda
   önbellekte (yol + boyut + zaman). Seçim değişince eskisi iptal.
4. **Denetimler:** birimde sistem tanımı, süzgeçler, kopya grupları, içerik karşılaştırma (3 MB, sonda farklı bayt), yazılar, iptal. Pencere
   denetimine ayrı klasörde (`Relios Ara Ek <ek>`: deneme klasörünün toplamı değişmesin) sistem, tarih (beklenen dosyanın tarihinden),
   100 MB+, kopyalar (3 dosya, 2'si aynı) ve bütün disklerde kopyalar; ekran görüntüleri `10-tarih-boyut`, `11-kopyalar`.

**Sonuç (05:30): 3e27fae, CI 49952313260 iki Windows'ta yeşil** (GitHub sırası yüzünden 20 dk geç başladı): birim 188 + 188, dizin 53,
pencere 63 (yeni denetimlerin hepsi; bütün disklerde kopyalar 564 ms: 37.813 grup, fazladan 2,2 GB, en büyük 204 grup gösterildi), açılış
tamam. Exe 291.840 bayt, SHA-256 `8ef4a136…218026ec2` (kullanıcıya VERİLMEDİ: aşağıdaki düzeltme var). `10-tarih-boyut` düzgün;
**`11-kopyalar`da hata:** karşılaştırma sonucu alt çubuğun ilk satırına sığmıyor, "Seçili grup, 3 dosya: i" diye kesiliyordu.
**Düzeltme (bu commit):** sonuç ikinci satırda, seçili yolun yerinde (`KopyaYazisi`; yol ve yazının tamamı ipucunda; `_secimYazi` artık "…"
ile kısalır); seçim gruptan çıkınca süren karşılaştırma bırakılır. Tip denetiminden geçti; GitHub sonucu GÖRÜLMEDİ.

**0d5479b:** ilk koşusu (49959018872) iki iş de ~90 dk GitHub sırasında kalıp hiç başlamadığı için iptal edildi, yeniden başlatıldı
(49971211087, workflow_dispatch): win11 yeşil, **win10'da 1 hata:** "kopyalar: içerik karşılaştırması ()": satır boş kaldı. **Gerçek yarış:**
canlı yenileme, aramanın BAŞLADIĞI andaki seçimi koruyordu; yenileme sürerken yapılan seçim, yenileme bitince siliniyordu (bütün
görünümlerde). 0d5479b'de seçim boşalınca karşılaştırma da iptal edildiği için satır boş kaldı (büyük dosyalarda her canlı yenileme
karşılaştırmayı baştan başlatırdı). **Düzeltme (bu commit):** korunacak seçim sonuç gelince o anki seçimden alınır (`Ara` devamında);
kopyalarda seçim boşalınca karşılaştırma sürer, sonucu yalnızca seçili grubun altına yazılır (`_seciliGrup`). Pencere denetimine yenileme
sürerken seçim eklendi. Tip denetiminden geçti; GitHub sonucu GÖRÜLMEDİ.

**Sonuç (08:50): 3be2711, CI 49975687608 iki Windows'ta yeşil** (win10 işi 55 dk GitHub sırasında kalıp başlamadı: koşu iptal edilip
yalnızca o iş yeniden çalıştırıldı, deneme 2; win11 deneme 1'den): birim 188 + 188, dizin 53, pencere 64 (yeni "yenileme sürerken yapılan
seçim korunuyor" ve içerik karşılaştırması iki makinede de), açılış tamam (pencere 251-391 ms, ilk tarama + kayıt 14-23 sn, bellek
414-440 MB, boşta 20 sn'de 0,14-1,22 sn işlemci, kapatıp hemen açınca 208-320 ms). `11-kopyalar`: sonuç ikinci satırda tam okunuyor.
Exe 291.840 bayt, SHA-256 `47ceaaf79fd4a4754ce4dfc7faf5ce8bab4632c3b54d41b03b7326ed8764b52e`.

**Yayın:** kullanıcı 04:42'de Kırp ve Ara için main + 1.0.0 onayı verdi (Kırp notu). main bu notun commit'inden açıldı (önceden yoktu;
varsayılan dal hâlâ surum-1.0.0, değiştirilmedi). GitHub yayınını bu oturum açamıyor (403; atlatılmadı): kullanıcıya
`Relios-Ara-1.0.0.exe` (yukarıdaki SHA) ve sürüm notu verildi; yayını kendisi açacak: etiket `v1.0.0`, hedef `main`, başlık
"Relios Ara 1.0.0". **Bekleyen iş yok.** Sonraki değişiklikler sürüm kuralıyla (düzeltme 1.0.1, özellik 1.1.0; özellikten önce kullanıcıya sor).

## DEVİR (16 Aralık 2026, 22:05): önce Relios-k-rp'nin CLAUDE.md'sindeki DEVİR bölümünü oku
21:22 kullanıcı: "Ara için hata var mı, eklenecek ya da mantıklı önerin var mı". İnceleme: 4 hata, 4 öneri (a joker / tırnak, b yarım
kalan ilk tarama, c USB ve sonradan takılan diskler, d kısayol tuşuyla açma). 21:34: **"a b yap"**. 1-4 hatalar da bu commit'te (düzeltme;
ayrıca onaylanmadı). **c ve d istenmedi: yapma.** Ara'nın yayını henüz sorulmadı.

**Bu commit: yerelde tip denetimi ve Linux'ta 154 / 154 (birim + yarım tarama senaryosu: `dotnet build yerel/harness -c Release`, sonra
`dotnet yerel/harness/bin/Release/net10.0/harness.dll <rapor>`). GitHub sonucu GÖRÜLMEDİ.**
1. **Arama sözdizimi (a, 1. hata):** birden çok uzantıdan biri (`.jpg .png`; eskiden "ve" ile aranıyor, hep boş çıkıyordu); `*.*` süzgeç
   değil (eskiden hiç sonuç yoktu); tırnak içi aynen ve sırayla (`"yıllık rapor"`; tırnakta boşluklu klasör ipucu da olur); kelimede `*`
   araya her şey (parçalar sırayla: `rapor*2024`), `?` tek karakter (uzantıda da). `Sorgu.Parcala`, `Sorgu.Jokerli`, `Dizin.Uyar` /
   `Esit` / `JokerliIcerir` (jokersiz kelimede eski hızlı yol). Boş arama yazısına ikinci örnek satırı; README.
2. **Yarım kalan ilk tarama (b):** ilk tarama bitmeden kapatılınca (`Dispose` taramanın durmasını 5 sn'ye kadar bekler) dizin ve her diskin
   taranmayı bekleyen klasörleri kaydedilir (`Merkez.YarimKaydet`; kayıt sürüm 2: yarım bayrağı + bekleyen öğe numaraları; sürüm 1 de okunur).
   Sonraki açılışta kaydedilenler hemen aranır (`Hazir` false kalır: pencere ilk tarama yazılarını gösterir), tarama kaldığı yerden sürer
   (`Tarayici.KlasoruTara(d, yigin, ...)`: iptalde taranmamış klasörler yığında kalır; `DiskiBaslat`); kökü olmayan disk baştan taranır;
   bitince kaydedilir, ardından hemen bir denetim taraması (önceden taranan kısım kapalıyken değişmiş olabilir). `Merkez.Surduruldu`,
   `BitenTarama`, `KayitYolu` (denetimler için).
3. **Hatalar:** (2) canlı güncellemede ad karşılaştırması birebir (`KlasoruYenile`, Ordinal): büyük / küçük harfe duyarlı klasörde `a.txt` ile
   `A.txt` yan yanayken her değişiklikte bir kopya ekleniyordu. (3) Kayıt okunurken beklenmedik hata taramayı hiç başlatmıyordu (`Baslat` her
   hatayı yakalar). (4) OneDrive gibi bulut yer tutucuları (etiket 0x9000?01A, `dwReserved0`) bağlantı sayılmıyor, içine girilir
   (`Tarayici.Ozellik`, `BulutYerTutucu`). Windows bu işareti kimi programa gösterir, kimine gizler; gösterirse OneDrive hiç aranmıyordu.
   Junction / sembolik bağlantı yine atlanır.
4. **Denetimler:** birimde sorgu ve arama (uzantılar, `*.*`, tırnak, joker), bulut etiketi, kayıt sürüm 2 ve 1. Dizin denetimine "yarım" bölümü
   (300 klasörlük ağaç; `Tarayici.KlasorBasina` ile yavaşlatılıp yarıda kapatılır, sürdürülür; eksik ve kopya yok; kapalıyken eklenen dosya
   denetimde bulunur). Linux denemesi `yerel/harness` (`Tarayici.ListeleYerine`: Windows listesi yerine .NET'inki).

**Sonuç (22:25): 7bb6b93, CI 49879224075 iki Windows'ta yeşil:** birim 174 + 174 (en-US, tr-TR), dizin 53 (yeni "yarım" bölümünün hepsi:
604-605 öğede kapatıldı, 224 klasör bekliyordu, sürdü, ardından denetlendi, 1.501 öğe Windows'un listesiyle birebir, kopya yok, kapalıyken
eklenen dosya bulundu), pencere 47, açılış tamam (pencere 267 ms, ilk tarama + kayıt 14 sn, bellek 440 MB, boşta 20 sn'de 0,53 sn işlemci,
kapatıp hemen açınca 206 ms). **Exe kullanıcıya verildi** (22:26): `Relios Ara.exe`, 265.216 bayt, SHA-256
`b3c48f084803e5efa8777345e55860535cebd8032d1a52f0ace13f8a3b009f39`. **Kırp ve Ara için main + 1.0.0 onayı soruldu; yanıt bekleniyor.**
Bilinen, önerilmedi: uzun açık kalınca silinen öğeler bellekte kalır (yeniden taramada / açılışta temizlenir); bellek ~440 MB (1,5 milyon öğe).

## Önceki devir (16 Aralık 2026, 21:20)
Kullanıcı 21:11'de yeni Claude'a geçeceğini, kalınan yerden devam edilmesini istedi. Ara'da bekleyen iş yok:
- Son commit'in kodu 21824fa (kapsamlı inceleme düzeltmeleri, aşağıda): CI 49836142158 iki Windows'ta yeşil. Bu commit yalnızca not.
- Kullanıcıya verilen son Ara exe'si 92d32eb'nin (`53956b76…`); 21824fa'nın exe'si verilmedi. İstenirse o koşunun win10 günlüğünden
  `yerel/ci_al.py` ile çıkarılır (SHA denetlenir).
- Yayın: Kırp'ın main + 1.0.0 onayı soruldu, yanıt yok; Ara için yayın henüz sorulmadı. Onaysız main'e ya da yayına dokunma.
- Kullanıcı isterse: ilk tarama bitmeden kapatılınca kayıt (aşağıda "Yapılacaklar" 2).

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

## Kapsamlı inceleme (16 Aralık 2026, 18:30-): kullanıcı "hata var mı kapsamlı incele" dedi
**21824fa (tip denetiminden geçti; GitHub: CI 49836142158 iki Windows'ta yeşil: birim 150 + 150, dizin 44, pencere 47; kapatıp hemen
yeniden açınca pencere 209-216 ms):**
- **Program kapanabiliyordu (sağlamlık):** Windows'un dosya değişikliği bildirimleri (`FileSystemWatcher` olayları) iş parçacığı havuzunda,
  canlı güncelleme kendi iş parçacığında çalışıyor; oralardaki yakalanmamış bir hata (ör. beklenmedik bir yol biçimi) bütün programı
  kapatırdı. Şimdi `Bildir` ve canlı güncellemenin her turu (`IsleBirKez`) her hatayı günlüğe yazar ve dizini yeniden taratarak onarır.
- **Tarama "sürüyor"da takılabiliyordu:** taramada IOException / UnauthorizedAccess / OOM / InvalidOperation dışında bir hata `Taraniyor`'u
  açık bırakıyordu (bir daha tarama yapılmaz, durum yazısı hep "taranıyor"). Şimdi disk başına her hata yakalanır (öbür diskler sürer),
  taramanın kendisinde her hata eski dizinle sürdürülür.
- İncelenip sorun bulunmayanlar: tek pencere el sıkışması, kayıt (kilitli yazma, geçici dosya + değiştirme, bozuk kayıt yok sayılır),
  açma / klasörde gösterme / pano / sürükleme (yalnızca kopya ve bağlantı; taşıma yok), simgeler.

## Önceki devir (16 Aralık 2026, 16:45)
Sıra: önce Relios Kırp'ın yapılacakları (onun notundaki DEVİR bölümü), sonra Ara.

**Bitenler (GitHub'da kanıtlı):**
- 3b9a33f (tek pencere el sıkışması: kapatıp hemen yeniden açınca pencere geliyor): CI 49802069871 iki Windows'ta yeşil; birim 150 + 150,
  dizin 44, pencere 41; açılış denetiminde "Kapatıp hemen yeniden açılış: pencere 313 / 319 ms'de geldi (önceki kopya o sırada hâlâ
  kapanıyordu)". **Bu exe kullanıcıya verildi** (16 Aralık 16:30): SHA-256 `85bd044f39f47345716f488dc955ad370e22c821047319127b67aed649bb3ecc`.

**Kullanıcının 16:25 isteği:** "Relios Ara'yı ne zaman açsam daha önce aranmış dosyalar sıfırdan aranıyor; bir yere kaydetse mi?" Altta
"Diskler yeniden taranıyor…" yazdığını söyledi: yani kayıt çalışıyor (açılışta yüklenir, hemen aranır); gördüğü, kapalıyken olan
değişiklikler için açılışta yapılan tam tarama ve 0'dan sayan sayaç. Kullanıcıya anlatıldı (yönetici izni olmadan Windows'un değişiklik
kaydı okunamaz; tam tarama bu yüzden).

**92d32eb'de (yerel tip denetiminden geçti; GitHub sonucu aşağıda, "Sonuç (17:06)"):**
- Dizin hazırken yapılan taramada (açılıştaki denetim, Yenile, taşan bildirimler) durum yazısı "1.234.567 öğe · değişiklikler
  denetleniyor %40": öğe sayısı şimdiki dizinin, yüzde okunanın taramanın başındaki öğe sayısına oranı (`Merkez.DenetimYuzdesi`, en çok 99).
  İlk taramada eskisi gibi "Diskler taranıyor… N öğe". İpucu yazısı da açıklıyor.
- **Hata düzeltmesi:** tarama bitip yeni dizin devreye girince canlı yenileme seçili satırı eski dizinin öğe numarasıyla arıyordu; numaralar
  yeni dizinde başka öğelere denk gelebildiği için seçim başka bir dosyaya kayabiliyordu (sonra Enter başka dosyayı açardı). Şimdi dizin
  değiştiyse seçili öğe yeni dizinde yoluyla bulunuyor (`AnaPencere.Ara`, `d.Bul(sec.Yol)`).
- Pencere denetiminin sonu: kayıtlı dizinle açılış artık pencereyle: bir dosya seçilir, denetim sürerken durum yazısının biçimi ("… öğe ·
  değişiklikler denetleniyor %N") ve ekran görüntüsü `09-acilis-denetimi`; denetim bitince sonuçların yeni dizinle gösterildiği, seçimin aynı
  dosyada kaldığı ve durumun "güncel" olduğu denetlenir.

**Sonuç (17:06):** 92d32eb, CI 49809240622 iki Windows'ta yeşil: birim 150 + 150, dizin 44, **pencere 47** (yeni 6: kayıtlı dizin
1,5-2 sn'de aranabilir (1,44-1,83 milyon öğe), denetim sürerken "1.439.466 öğe · değişiklikler denetleniyor %0", denetim bitince sonuçlar
yeni dizinle ve seçim aynı dosyada (`radeneme fotoğraf.jpg`), durum "… · güncel"); açılış denetimi tamam (kapatıp hemen yeniden açınca
pencere 316-322 ms). `09-acilis-denetimi` ekran görüntüsüne bakıldı: durum sağ altta, dönen simgeyle; düzgün. Yüzde, tarayıcının 20.000
öğede bir bildirmesi yüzünden ~%1 adımlarla artar. **Exe kullanıcıya verildi** (17:07): `Relios Ara.exe`, 248.832 bayt, SHA-256
`53956b76735cab1db7e85dcb14ee5ce9390c1592b727dd5128e5f3d0790019c8`.

**Yapılacaklar:**
1. Kullanıcının geri bildirimini bekle. Kırp'ın main + 1.0.0 yayın onayı soruldu (Kırp notu); Ara için yayın henüz sorulmadı.
2. Kullanıcıya önerilip sonraya bırakılan: ilk tarama bitmeden kapatılınca hiçbir şey kaydedilmiyor (`KaydetGerekirse` `Hazir` ister), sonraki
  açılış yine sıfırdan başlar (kullanıcının durumu değil; yeni kurulumda olur). Tasarım: `Tarayici.KlasoruTara` yığını dışarıdan alsın (iptalde
  taranmamış klasörler yığında kalır); kapanışta yarım dizin + bekleyen klasörler (öğe numarası) kaydedilsin (kayıt sürüm 2; sürüm 1 de
  okunmalı, yoksa kullanıcının kaydı bir kez çöpe gider); açılışta yarım kayıt yüklenir, önce bekleyen klasörler aynı dizine taranır, bitince
  kaydedilir. Kapanışta tarama görevleri beklenmeli (`Dispose`). Kullanıcı isterse yapılacak.
3. Aşağıdaki "Sıradaki işler" (tarama hızı, ekran görüntüleri, Kırp'taki bulguların benzeri). Main ve sürüm yayını yalnızca kullanıcının onayıyla.
- C# değişikliğinden önce: `apt-get update`, `apt-get install -y dotnet-sdk-10.0`, sonra `bash yerel/tip-denetimi.sh app/ReliosAra ReliosAra`.
  Çekirdek birim denetimleri Linux'ta: Relios-k-rp'deki `yerel/harness` örnek alınarak net10.0 bir proje kur (Cekirdek + Kontrol/BirimDenetimleri).

## Önceki devir (16 Aralık 2026, 16:15; özet)
Kullanıcıya 42eeb71'in exe'si verilmişti (CI 49794963304, SHA-256 75bf41b1…; kapattıktan sonraki ~3 sn içinde yeniden açılınca pencere gelmiyordu). 3b9a33f bunu düzeltti (yukarıda).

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
