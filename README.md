# Kar Masalı · Snow Tale 1.4

[Windows için indir](https://kar-masali.prettygardenia282765.chatgpt.site/KarMasali-Setup.exe) · [Tanıtım sitesi](https://kar-masali.prettygardenia282765.chatgpt.site/) · [English](README.en.md) · [MIT](LICENSE)

Kar Masalı, Windows masaüstünde kar yağdıran küçük bir yılbaşı uygulaması. Kar taneleri açık pencerelerin üstünde ve görev çubuğunun kenarında birikir. Kardan adam yapabilir veya buldozerle yol açabilirsin.

**Windows 10 (1607 veya üzeri) ya da Windows 11 ve .NET Framework 4.8 gerekir.** İndirdiğin `KarMasali-Setup.exe` dosyasını çalıştır. Kurulum yalnızca kendi kullanıcı hesabın için yapılır. Paket dijital olarak imzalanmamıştır. [Yayımlanan SHA-256 özetiyle](https://kar-masali.prettygardenia282765.chatgpt.site/SHA256SUMS.txt) dosyayı karşılaştırabilirsin. Başlat menüsünden Kar Masalı’nı aç. Uygulama zaten çalışıyorsa aynı dosyayı açtığında ayar paneli gelir.

![Kar Masalı çalışırken test penceresi ve görev çubuğu üzerindeki kardan adamlar](docs/Masaustu.png)

## Karla oyna

- **Buldozere sol tıkla.** Paletler aracın aldığı yola göre döner. Kar, kepçenin önünde sıkışır, yükselir ve öne doğru yuvarlanır. Yerdeki kardan adamlar yığının üzerinden atlar. Buldozer karı ekranın dışına itip öbür uçta bekler.
- **Buldozere sağ tıkla** veya saatin yanındaki kar tanesine tıkla. Simge görünmüyorsa gizli simgeleri gösteren oka bak.
- **Kardan adam yap** düğmesine bas. Turkuaz çizginin üzerine geldiğinde önizlemeyi görürsün. Tıklayınca oradaki karı kullanarak kardan adam yaparsın. Esc veya sağ tık seçimi iptal eder. Yeni kürenmiş bir yerde önce karın yeniden birikmesi gerekir.
- **Kardan adama sol tıkla** ve selamını izle. Sağ tıklarsan tekrar kara dönüşür.
- **Duraklat** ile masaüstünü boşalt. Kar tanesi menüsünden **Devam et** ile geri getir. **Çıkış** uygulamayı kapatır.

## Ayarlar

![Kar Masalı menüsü](docs/Panel.png)

**Otomatik küreme** ilk açılışta kapalıdır. Buldozere sağ tıkla, **Otomatik küreme** anahtarını aç ve oklarla süreyi seç. 30 saniye ya da 1, 2, 5, 10, 15 veya 30 dakika seçebilirsin. Kalan süreyi menüde görürsün. İstediğin zaman buldozere tıklayıp hemen küreyebilirsin. Bir sonraki geri sayım buldozer park ettiğinde başlar.

Görev çubuğunda birikme kapalıyken, kardan adam yerleştirirken veya uygulama duraklatıldığında sayaç bekler. Otomatik küremeyi kapatırsan buldozer başladığı turu tamamlayıp park eder. Uygulama seçtiğin süreyi hatırlar.

**Kare hızı** otomatik modda ana monitörün Windows'ta seçili yenileme hızını izler. 280 Hz bir monitörde saniyede 280 kare hedefler. Anlık FPS değeri uygulamanın ürettiği kareleri gösterir ve sistem yüküne göre değişebilir. Daha az kaynak kullanmak için oklarla 60, 120, 144, 165 veya 240 FPS sınırını seçebilirsin. Yalnızca monitör hızından düşük seçenekler görünür.

Uygulama açılırken Windows görüntüleme dilini okur. Türkçe, İngilizce, Almanca, İspanyolca, Fransızca, İtalyanca, Portekizce ve Rusça desteklenir. Diğer dillerde İngilizce kullanılır. Dil değişikliğinden sonra uygulamadan çıkıp yeniden aç.

Kar yoğunluğunu ve iki birikme seçeneğini değiştirebilirsin. Pencere üzerinde kar görmek için ekranı kaplayan bir pencereyi normal boyuta getir ve üstünde biraz boşluk bırak. Kardan adam için yaklaşık 100 piksel yükseklik gerekir. Çözünürlük veya çalışma alanı değiştiğinde sahne yenilenir.

Uygulama açılışta kendiliğinden başlamaz. Kar taneleri ve birikmiş kar normal tıklamaları geçirir. Yerleştirme sırasında tek tıkla konum seçilir. 22 saniye işlem yapılmazsa seçim kapanır. Yoğunluk, kare hızı, birikme ve otomatik küreme tercihleri `%LOCALAPPDATA%\KarMasali\ayarlar.txt` içinde saklanır. Kardan adamlar ve kar miktarı oturuma özeldir.

## Kaynak kod

Windows 10 (1607 ve sonrası) ve Windows 11 için C# 5, .NET Framework 4.8 ve WinForms kullanır. Direct2D ve DirectComposition ile ekran kartında çizim yapar. Bu yol kullanılamazsa System.Drawing devreye girer.

Proje klasöründe PowerShell üzerinden `.\build.ps1` ile derlenir. `.\build.ps1 -Test` kare hızı, birikme, katmanlar, küreme ve kardan adam kontrollerini çalıştırır. `.\build.ps1 -Benchmark` farklı FPS sınırlarında ekran dışında performansı ölçer. Derleme sırasında proje klasöründeki uygulama kapalı olmalıdır. Masaüstüne kopyalanan sürüm ayrı çalışabilir.

Derlemenin oluşturduğu `KarMasali.exe` dosyası tek başına çalışır. [Kurulum paketini](installer/README.md) üretmek için uygulamayı derledikten sonra `.\installer\build.ps1 -Test` çalıştır. Betik `release` klasöründe kurulum dosyasını ve SHA-256 özetini oluşturur.

Statik sitenin kaynakları [website](website) klasöründedir. İndirmeyi yerelde denemek için kurulum paketini derledikten sonra `Copy-Item -LiteralPath .\release\KarMasali-Setup.exe, .\release\SHA256SUMS.txt -Destination .\website` komutunu çalıştır. Ardından `website/index.html` dosyasını tarayıcıda aç.

Hataları [GitHub Issues](https://github.com/sunofl/kar-masali/issues) üzerinden bildirebilirsin. Windows sürümünü, ekran ölçeğini, yenileme hızını ve hatayı tekrarlamak için gereken adımları ekle. Masaüstü görüntülerindeki kişisel bilgileri paylaşmadan önce gizle.
