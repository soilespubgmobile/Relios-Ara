# Relios Ara

Windows'un kurulu olduğu diskteki bütün dosya ve klasörleri yazarken anında bulan, sade bir arama programı. Tamamen çevrimdışıdır:
internete bağlanan hiçbir kodu yoktur. Kurulum ve yönetici izni gerektirmez; tek dosyadır (`Relios Ara.exe`).

**Yalnızca Windows'un kurulu olduğu disk aranır** (çoğu bilgisayarda `C:`). Öbür diskler, USB bellekler ve ağ sürücüleri taranmaz,
izlenmez; onlardaki dosyalar sonuçlarda çıkmaz. Disk seçme ayarı yoktur. Bilgisayarda birden çok Windows kuruluysa, o an açık olan
Windows'un diski aranır; hangi diskin arandığı ve programın sürümü pencerenin sağ altında yazar.

## Ne yapar

- **Ara:** adında yazdıkların geçen dosya ve klasörler, yazarken listelenir. Büyük / küçük harf ve Türkçe harf farkı
  gözetilmez (`kirp` yazınca `Kırp`, `KIRP` bulunur).
  - Birden çok kelime: hepsi adda geçmeli, sırası önemsiz (`tatil 2024`).
  - `.pdf` ya da `*.pdf`: uzantıya göre; birden çok uzantıdan biri (`.jpg .png`). `*.*` her şeye uyar.
  - Tırnak içi aynen ve sırayla (`"yıllık rapor"`); `*` araya her şey girebilir (`rapor*2024`), `?` tek karakter (`a?c`).
  - Ters bölü: klasör ipucu, tam yolda geçmeli (`downloads\ .mp4`, `downloads\*.mp4`, `projeler\relios`).
  - Tür: Tümü, Klasör, Video, Resim, Ses, Belge, Arşiv, Program.
  - Değiştirilme (bugün, bu hafta, bu ay, bu yıl) ve boyut (100 MB+, 1 GB+) seçenekleri. Boyut seçeneği dosyalara uygulanır; tür
    "Klasör" seçiliyse klasörlere (diskte kapladıkları yere göre). Sonuç yoksa açık seçenekler yazar.
- **Son değişenler:** en son kaydedilen ya da değişen dosyalar.
- **Yer kaplayanlar:**
  - **Dosyalar:** diskteki en büyük dosyalar.
  - **Klasörler:** klasör klasör gezilir. Bulunduğun klasörün içindekiler (dosyalar ve klasörler birlikte) boyuta göre listelenir;
    altta öğe sayısı ve toplam yazar. İç içe klasörler ayrı satır olmadığı için aynı yer iki kez görünmez. Bir klasöre girmek için
    çift tıkla ya da Enter; **Üst klasör** (Alt + ↑; Backspace: liste seçiliyken ya da klasöre girdikten sonra hiçbir şey yazılmamış
    boş arama kutusunda) bir üste çıkar. Yazınca o klasörün altındakiler süzülür (süzgeç yazılıyken Backspace önce onu siler).
- **Kopyalar:** aynı ad ve boyuttaki dosyalar, büyükten küçüğe (aynı boyutta fazladan kapladıkları yere göre). Birini seçince grubun
  içerikleri okunup karşılaştırılır (bulutta olan dosyalar indirilmesin diye okunmaz); sonuç her satırın adının yanında yazar ("aynı
  içerik", "farklı içerik"; birden çok aynı takım varsa "aynı içerik A", "aynı içerik B").
- **Sistem dosyaları** (Windows'un ve programların kendi dosyaları: diskin kökündeki Windows, Program Files…; AppData, gizli dosyalar,
  noktayla başlayan klasörler): her görünümün altında "göster / gizle" düğmesi var. Ara, Son değişenler ve Kopyalar'da baştan
  gizlidirler (sayılabildiğinde kaç tane gizlendiği yazar: Ara'da her zaman; Kopyalar'da ve dolu listelerde yalnızca "gizli" yazar);
  Yer kaplayanlar'da baştan gösterilirler (yer hesabı eksik kalmasın). Düğmeye basınca seçim yalnızca o görünümde değişir (program
  kapanana kadar). Klasörlerde gezerken gizli işaretli öğeler ve sistem klasörlerinin kendisi (kökteki Windows, Program Files;
  AppData, noktayla başlayan klasörler) ayrılır; kaç öğenin gizlendiği ve kapladıkları yer düğmede, gizlenenlerle birlikte toplam
  altta yazar. Bir sistem klasörünün içine kendin girersen içindekiler gizlenmez.
- **OneDrive'ın yalnızca bulutta duran dosyaları** ("çevrimiçi" dosyalar) adlarının yanında "bulutta" diye işaretlenir. Diskte yer
  kaplamadıkları için klasör boyutlarına katılmazlar ve en büyük dosyalar listesinde yer almazlar.
- İlk tarama sürerken Son değişenler ve en büyük dosyalar listesi eksiktir; altta bunu yazar. Program açılırken disk denetlenirken
  kaydedilen dosyalar hemen bulunur.
- Sütun başlığına tıklayınca sıralama: ad, klasör, boyut, değiştirilme.
- Seçili öğe: **Aç** (Enter, çift tık), **Klasörünü aç** (Ctrl + Enter; Gezgin'de seçili olarak), **Yolu kopyala** (Ctrl + C),
  sağ tık menüsü, başka bir programa sürükleyip bırakma.
- Program açıkken diskteki değişiklikler kendiliğinden işlenir (yeni, silinen, adı değişen, büyüyen dosyalar; klasör boyutları da).

## Kısayollar

| Tuş | İş |
|---|---|
| Yazmak | Arama (liste seçiliyken de) |
| ↓ | Sonuçlara geç |
| Enter | Aç (yazıp hemen basınca: yeni sonuçların ilki); klasörlerde gezerken klasörün içine gir |
| Alt + ↑, Backspace | Üst klasör (Yer kaplayanlar > Klasörler; Backspace liste seçiliyken) |
| Ctrl + Enter | Klasörünü aç |
| Ctrl + C | Yolu kopyala |
| Esc | Aramayı temizle |
| Ctrl + F | Arama kutusu |
| F5 | Diski yeniden tara |

## Nasıl çalışır

- Windows'un kurulu olduğu diskteki bütün dosya ve klasör adları bellekte tutulur (Windows'un klasör listesi; yönetici izni gerekmez).
  Öbür disklere hiç dokunulmaz (listeleri bile sorulmaz).
  Bağlantıların (junction, sembolik bağlantı) içine girilmez (OneDrive gibi bulut klasörleri bağlantı sayılmaz, aranır);
  Geri Dönüşüm Kutusu ve Sistem Birimi Bilgileri atlanır.
- Dizin `%LOCALAPPDATA%\Relios Ara\dizin.bin` olarak kaydedilir: program açılır açılmaz aranabilir, disk arkada yeniden
  taranır. İlk tarama bitmeden kapatılırsa bulunanlar ve kalan yer kaydedilir; sonraki açılışta tarama kaldığı yerden sürer.
  Önceki sürümlerin (1.0.x) kaydında öbür diskler de vardı: onların öğeleri açılışta alınmaz, kayıt yalnızca Windows'un diskiyle
  yeniden yazılır.
  Program kapanınca hiçbir şey çalışmaz (arka planda hizmet, görev ya da başlangıç kaydı yoktur).
- Program yalnızca kendi klasörüne yazar (`%LOCALAPPDATA%\Relios Ara`: dizin, günlük). Kaldırmak için exe'yi ve bu klasörü silmek yeter.
- İkinci kez açılırsa yeni pencere açılmaz, açık olan öne gelir.

## Derleme ve denetimler

C# WPF, .NET Framework 4.8 (Windows 10 ve 11'in kendi parçası). Derleme ve bütün denetimler GitHub Actions'ta
(`.github/workflows/relios-ara.yml`, windows-2025 ve windows-2022):

- `--birim-kontrol`: harf katlama, tür, sorgu, dizin, arama, sıralama, son değişenler, kayıt (bozuk kayıt ve önceki sürümün çok
  diskli kaydı dahil), aranan disk, eşzamanlı okuma / yazma, derlenmiş programda ağ kodu yok (İngilizce ve Türkçe dil ayarıyla).
- `--dizin-kontrol`: gerçek disk (Türkçe adlar, uzun yol, bağlantı döngüsü, gizli dosya, 3 GB dosya), Windows'un bağımsız
  listesiyle birebir karşılaştırma, canlı güncelleme, Windows'un diskinde hız ve bellek; makinedeki öbür disk taranmıyor ve izlenmiyor.
- `--pencere-kontrol`: gerçek pencereyle uçtan uca (arama, görünümler, Enter, klavye odağı, klasör boyutları, klasörlerde gezme,
  sistem dosyaları düğmesi, sürüm yazısı, dar pencere, rastgele gezinme; benzetilen olayların yanında gerçek fare ve klavye olaylarıyla:
  tık, çift tık, sürükleme, sağ tık, basılı tutulan tuş), ekran görüntüleri.
- Bir denetim GitHub'da "bu makinede yapılamadı" diye atlanırsa koşu hata verir (yeşil koşu atlanan denetim gizlemez).
- Açılış denetimi: gerçek program, tek pencere, kayıt, boştayken işlemci, kapanınca hiçbir şey çalışmıyor.
