# Riff Ladder

Riff ve solo çalışmaları için **siyah-kırmızı temalı Windows masaüstü uygulaması**. Çalıştığın bölümü bir karta ekle, metronomla turunu tamamla ve temiz çaldıkça tempoyu adım adım artır.

Türkçe arayüz · Riff kartları · Metronom · TAB bölgesi seçimi · Video A–B tekrar · Kalıcı çalışma günlüğü

## İndir ve çalıştır

**[Windows ZIP paketini indir](https://github.com/ugurcetin24/riff-ladder/raw/refs/heads/main/downloads/RiffLadder-Windows.zip)**

ZIP'i bir klasöre çıkarıp `RiffLadder.exe` dosyasını aç.

- Windows x64 ve **.NET 10 Desktop Runtime** gerekir.
- Uygulama içindeki video oynatıcı **Microsoft Edge WebView2 Runtime** kullanır.
- Kartlar, TAB görselleri, metronom ve günlük çevrimdışı çalışır. YouTube videoları internet bağlantısı gerektirir.

## Nasıl kullanılır?

1. **+ Yeni riff** düğmesine bas. Riff veya solo bölümüne bir isim ver; istersen şarkı, ölçü aralığı ve not ekle.
2. Çalışma BPM'sini, hedef BPM'yi, artış adımını ve tur uzunluğunu belirle. **30–240 BPM**, **1–30 BPM artış** ve **1–16 ölçü (4/4)** desteklenir.
3. İstersen TAB görseli veya video bağlantısı ekle. Video bölümünü `01:12–01:27` gibi başlangıç/bitiş alanlarıyla tanımla.
4. **Turu başlat** ile metronomu çalıştır. İsteğe bağlı bir ölçülük hazırlık vuruşu bulunur.
5. Tur sonunda **Temizdi** seçeneği sonucu kaydeder ve tempoyu hedefe kadar artırır. **Tekrar çalış** sonucu kaydeder ve aynı tempoyu korur.

**Boşluk:** başlat / duraklat. **Esc:** çalışan turu duraklat.

Temiz çalıp çalmadığını sen değerlendirirsin. Uygulama gitarı dinleyerek puanlama yapmaz.

## TAB ve video

**TAB:** PNG, JPG veya BMP görseli ekleyebilirsin. Görselin bir kopyası saklanır. Karttaki **Bölge seç** düğmesiyle çalışacağın ölçülerin çevresini fareyle çiz; **Bu bölgeyi kullan** ile kaydet. **Tam TAB** düğmesi tüm görsele döner. Görsel sınırı 30 MB / 40 megapikseldir.

**Video:** YouTube bağlantısı ve zaman aralığı ekledikten sonra **Video → Videoyu yükle** yolunu kullan. Videonun oynat düğmesine bas; **Seçili aralığı döndür** açıksa bölüm tekrar oynatılır. Bazı videolar yayıncı veya YouTube kısıtları nedeniyle gömülü oynatıcıda açılamayabilir; **Tarayıcıda aç** seçeneği de bulunur. Diğer video bağlantıları tarayıcıda açılır.

Metronom BPM'si videonun oynatma hızını otomatik değiştirmez. TAB notaları otomatik okunup video zamanıyla eşleştirilmez; çalışma bölümünü sen seçersin.

## Geçmiş ve veri koruma

Her riff için en iyi temiz tempo, hedef ilerlemesi ve son turlar görünür. **Günlük** ekranında tüm turlar ve son 14 günün çalışma grafiği bulunur.

Veriler uygulama klasöründen bağımsız tutulur:

```text
%LOCALAPPDATA%\RiffLadder\
├── ladder.json           Ana kayıt
├── ladder.json.bak       Önceki sürüm
├── backups\             Son 30 otomatik anlık kopya
└── media\               TAB görsellerinin kopyaları
```

**Veri klasörü** düğmesi bu klasörü açar. Yarım tur yaklaşık 5 saniyede bir ve normal kapanışta kaydedilir; yeniden açılınca duraklatılmış olarak geri gelir. Ani kapanmada son birkaç saniye kaybolabilir.

Ana dosya okunamazsa en yeni sağlam yedek denenir; hasarlı dosya korunur. Beklenmeyen bir arayüz hatasında uygulama hata penceresi döngüsüne girmek yerine durur ve veri klasörüne `last-error.txt` yazar.

**Yedek al**, kartları, geçmişi ve TAB görsellerini tek ZIP'e koyar. **Yedek yükle**, mevcut kayıtları silmeden birleştirir ve aynı kayıtları çoğaltmaz; mevcut kart ayarları ve yerel yarım tur korunur. Disk arızasına karşı ZIP yedeğini zaman zaman ayrı bir diske veya kendi bulut klasörüne kopyala.

## Kaynaktan çalıştırma

Windows ve **.NET 10 SDK** gerekir. Gömülü video için WebView2 Runtime bulunmalıdır. Proje `Microsoft.Web.WebView2` paketinin `1.0.4370.26` sürümünü kullanır.

```powershell
git clone https://github.com/ugurcetin24/riff-ladder.git
cd riff-ladder
dotnet run --project .\src\RiffLadder\RiffLadder.csproj
```

Ayrı bir deneme günlüğüyle açmak için:

```powershell
dotnet run --project .\src\RiffLadder\RiffLadder.csproj -- --data-dir .\test-data
```

## Doğrulama

```powershell
dotnet build .\src\RiffLadder\RiffLadder.csproj -c Release
$exe = '.\src\RiffLadder\bin\Release\net10.0-windows\RiffLadder.exe'
$test = Start-Process -FilePath $exe -ArgumentList '--self-test' -PassThru -WindowStyle Hidden
if (-not $test.WaitForExit(15000)) { Stop-Process -Id $test.Id -Force; throw 'Test zaman aşımı.' }
if ($test.ExitCode -ne 0) {
    Get-Content .\src\RiffLadder\bin\Release\net10.0-windows\test-failure.txt
    throw 'Kontroller başarısız oldu.'
}
Get-Content .\src\RiffLadder\bin\Release\net10.0-windows\test-results.txt
```

22 kontrol; sayaç, video zamanları, örnek saatine göre metronom sesi, kayıtların korunması, ZIP yedek birleştirme, TAB bölgesi, görünmez WPF kart çizimi ve sessiz metronomla gerçek temiz/tekrar akışını sınar. Testler kendi dosyalarını derleme çıktısında oluşturur; kişisel günlüğe dokunmaz.

İnternet erişimi gerektiren ayrı video testi:

```powershell
$videoTest = Start-Process -FilePath $exe -ArgumentList '--video-test' -PassThru -WindowStyle Hidden
if (-not $videoTest.WaitForExit(35000)) { Stop-Process -Id $videoTest.Id -Force; throw 'Video testi zaman aşımı.' }
if ($videoTest.ExitCode -ne 0) { throw 'Video testi başarısız oldu; video-test-failure.txt dosyasını incele.' }
Get-Content .\src\RiffLadder\bin\Release\net10.0-windows\video-test-results.txt
```

Bu test görünmez oynatıcıda sessiz YouTube A–B tekrarını doğrular. YouTube erişimi veya video kısıtları testi etkileyebilir. Depodaki Windows paketi bu kontrollerden ve gerçek video döngüsü testinden geçirilmiştir.

## Windows paketi oluşturma

```powershell
dotnet publish .\src\RiffLadder\RiffLadder.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false -o .\artifacts\RiffLadder
Copy-Item .\KULLANIM.txt .\artifacts\RiffLadder\
Copy-Item .\third-party .\artifacts\RiffLadder\ -Recurse
```

Bu paket .NET 10 Desktop Runtime gerektirir. Runtime'ı da içeren daha büyük bir paket için `--self-contained true` kullanabilirsin.

Detaylı kullanım: [KULLANIM.txt](KULLANIM.txt). Microsoft WebView2 lisans ve bildirimleri: [third-party](third-party/).
