# Relios Ara

Bilgisayardaki bütün dosya ve klasörleri yazarken anında bulan, sade bir arama programı. Tamamen çevrimdışıdır: internete
bağlanan hiçbir kodu yoktur. Kurulum ve yönetici izni gerektirmez; tek dosyadır (`Relios Ara.exe`).

## Ne yapar

- **Ara:** adında yazdıkların geçen dosya ve klasörler, yazarken listelenir. Büyük / küçük harf ve Türkçe harf farkı
  gözetilmez (`kirp` yazınca `Kırp`, `KIRP` bulunur).
  - Birden çok kelime: hepsi adda geçmeli, sırası önemsiz (`tatil 2024`).
  - `.pdf` ya da `*.pdf`: uzantıya göre; birden çok uzantıdan biri (`.jpg .png`). `*.*` her şeye uyar.
  - Tırnak içi aynen ve sırayla (`"yıllık rapor"`); `*` araya her şey girebilir (`rapor*2024`), `?` tek karakter (`a?c`).
  - Ters bölü: klasör ipucu, tam yolda geçmeli (`downloads\ .mp4`, `projeler\relios`).
  - Tür: Tümü, Klasör, Video, Resim, Ses, Belge, Arşiv, Program.
  - Değiştirilme (bugün, bu hafta, bu ay, bu yıl) ve boyut (100 MB+, 1 GB+) seçenekleri.
  - Windows'un ve programların kendi dosyaları (diskin kökündeki Windows, Program Files…; AppData, gizli dosyalar, noktayla başlayan
    klasörler) ayrılır; kaç tane olduğu altta yazar, "göster" ile listeye girer.
- **Son değişenler:** en son kaydedilen ya da değişen dosyaların (Windows'un ve programların kendi dosyaları hariç).
- **Yer kaplayanlar:** en büyük dosyalar ya da (içindekilerin toplamına göre) en büyük klasörler.
- **Kopyalar:** aynı ad ve boyuttaki dosyalar, fazladan kapladıkları yere göre. Birini seçince grubun içerikleri okunup karşılaştırılır
  (bulutta olan dosyalar indirilmesin diye okunmaz).
- Sütun başlığına tıklayınca sıralama: ad, klasör, boyut, değiştirilme.
- Seçili öğe: **Aç** (Enter, çift tık), **Klasörünü aç** (Ctrl + Enter; Gezgin'de seçili olarak), **Yolu kopyala** (Ctrl + C),
  sağ tık menüsü, başka bir programa sürükleyip bırakma.
- Program açıkken diskteki değişiklikler kendiliğinden işlenir (yeni, silinen, adı değişen, büyüyen dosyalar).

## Kısayollar

| Tuş | İş |
|---|---|
| Yazmak | Arama (liste seçiliyken de) |
| ↓ | Sonuçlara geç |
| Enter | Aç |
| Ctrl + Enter | Klasörünü aç |
| Ctrl + C | Yolu kopyala |
| Esc | Aramayı temizle |
| Ctrl + F | Arama kutusu |
| F5 | Diskleri yeniden tara |

## Nasıl çalışır

- Yerel disklerdeki bütün dosya ve klasör adları bellekte tutulur (Windows'un klasör listesi; yönetici izni gerekmez).
  Bağlantıların (junction, sembolik bağlantı) içine girilmez (OneDrive gibi bulut klasörleri bağlantı sayılmaz, aranır);
  Geri Dönüşüm Kutusu ve Sistem Birimi Bilgileri atlanır.
- Dizin `%LOCALAPPDATA%\Relios Ara\dizin.bin` olarak kaydedilir: program açılır açılmaz aranabilir, diskler arkada yeniden
  taranır. İlk tarama bitmeden kapatılırsa bulunanlar ve kalan yer kaydedilir; sonraki açılışta tarama kaldığı yerden sürer.
  Program kapanınca hiçbir şey çalışmaz (arka planda hizmet, görev ya da başlangıç kaydı yoktur).
- Program yalnızca kendi klasörüne yazar (`%LOCALAPPDATA%\Relios Ara`: dizin, günlük). Kaldırmak için exe'yi ve bu klasörü silmek yeter.
- İkinci kez açılırsa yeni pencere açılmaz, açık olan öne gelir.

## Derleme ve denetimler

C# WPF, .NET Framework 4.8 (Windows 10 ve 11'in kendi parçası). Derleme ve bütün denetimler GitHub Actions'ta
(`.github/workflows/relios-ara.yml`, windows-2025 ve windows-2022):

- `--birim-kontrol`: harf katlama, tür, sorgu, dizin, arama, sıralama, son değişenler, kayıt (bozuk kayıt dahil), eşzamanlı
  okuma / yazma, derlenmiş programda ağ kodu yok (İngilizce ve Türkçe dil ayarıyla).
- `--dizin-kontrol`: gerçek disk (Türkçe adlar, uzun yol, bağlantı döngüsü, gizli dosya, 3 GB dosya), Windows'un bağımsız
  listesiyle birebir karşılaştırma, canlı güncelleme, bütün disklerde hız ve bellek.
- `--pencere-kontrol`: gerçek pencereyle uçtan uca, ekran görüntüleri.
- Açılış denetimi: gerçek program, tek pencere, kayıt, boştayken işlemci, kapanınca hiçbir şey çalışmıyor.
