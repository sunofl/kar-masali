# Kar Masalı kurulum paketini derleme

Proje kökünde PowerShell ile çalıştır.

```powershell
.\build.ps1 -Test
.\installer\build.ps1 -Test
```

İkinci komut `KarMasali.exe` dosyasını ve dosyadaki sürüm bilgisini kullanarak `release\KarMasali-Setup.exe` oluşturur. İlk derlemede [NSIS 3.13](https://sourceforge.net/projects/nsis/files/NSIS%203/3.13/) taşınabilir derleyicisini indirir, SHA-256 değerini doğrular ve ZIP dosyasını geçici klasörde tutar. Bilgisayara derleyici kurmaz. Yerel bir derleyici kullanmak için `-Compiler 'C:\...\makensis.exe'` ekle.

`-Test` seçeneği, Türkçe ve İngilizce için ayrı deneme paketleri derler. Bu paketler yalnızca geçici bir klasöre yazar. Gerçek masaüstüne veya Başlat menüsüne kısayol eklemez, kayıt defterine yazmaz ve uygulamayı başlatmaz. Testler kurulum, yeniden kurulum, dosya özeti, kısayol hedefleri, kaldırma ve mevcut dosyaların korunmasını denetler. Gerçek Windows uygulama kaydını ve sihirbazın görsel düzenini sınamaz.

## Dağıtım

- Yalnızca `release\KarMasali-Setup.exe` dosyasını dağıt. Paket çevrimdışı çalışır. Windows 10 sürüm 1607 veya üzeri ve .NET Framework 4.8 gerekir.
- Kurulum yönetici izni istemez. Dosyalar `%LOCALAPPDATA%\Programs\KarMasali` klasörüne gider. Program Başlat menüsüne eklenir. Masaüstü kısayolu ve kurulumdan sonra çalıştırma isteğe bağlıdır.
- Windows açılışında çalışacak bir görev eklenmez. Güncellemeden veya kaldırmadan önce kar tanesi menüsünden uygulamayı kapat.
- Kaldırmak için Windows Ayarları'ndaki Uygulamalar listesini kullan. Kullanıcı tercihleri ve ayrı taşınabilir kopyalar korunur.
- Güncellemelerde `KarMasali.nsi` içindeki uygulama kimliğini ve varsayılan kurulum yolunu koru. Kurulum paketi ve uygulama imzasızdır. Yayın öncesinde imzalanacaksa önce uygulamayı, paket derlendikten sonra kurulum dosyasını imzala. Son SHA-256 değerini dağıtılacak dosyadan al.
