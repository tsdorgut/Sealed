# Sealed

*[English](README.en.md)*

[GoodbyeDPI](https://github.com/ValdikSS/GoodbyeDPI)'yi modern bir arayüzle saran, Türkiye'deki servis sağlayıcılar (Superonline ve benzerleri) için hazır ayarlar sunan ve Windows servisi olarak arka planda tek tıkla çalışabilen bir sistem tepsisi uygulaması. İngilizce ve Türkçe dil desteği mevcuttur.

## Ne işe yarar

Sealed, GoodbyeDPI'nin DPI atlatma motorunu süreç içinde (in-process) yükler ve hazır ayarlar üzerinden çalıştırır — standart yapılandırma, çeşitli Superonline TTL/fragmentasyon varyantları veya kendi özel komut satırı argümanlarınız — isteğe bağlı olarak Yandex, Cloudflare, Google veya Quad9'a DNS yönlendirmesiyle birlikte. Oturum açıkken sistem tepsisinden çalışabilir ya da bilgisayar açılışında otomatik başlaması için Windows servisi olarak kurulabilir.

## Gereksinimler

- Windows 10/11, x64
- Yönetici (administrator) yetkisi (altyapıdaki WinDivert sürücüsü için gerekli)

## Kurulum

[Releases](https://github.com/tsdorgut/Sealed/releases) sayfasından en son `SealedSetup-X.Y.Z.exe` dosyasını indirip çalıştırın — Sealed'i Program Files'a kurar, Başlat Menüsü'ne kısayol ekler ve bir kaldırıcı (uninstaller) kaydeder. Uygulamanın Hakkında sekmesi daha sonra yeni sürümleri denetleyip kurabilir.

Taşınabilir bir kopya mı istiyorsunuz? Aynı sürümden `Sealed-X.Y.Z-win-x64.zip` dosyasını indirin, istediğiniz yere çıkarın ve `Sealed.exe`'yi çalıştırın — kurulum yapılmaz, kaldırma kaydı oluşmaz, uygulama içi güncelleme olmaz.

## Derleme

```
git clone --recurse-submodules https://github.com/tsdorgut/Sealed.git
cd Sealed
dotnet publish Sealed/Sealed.csproj -c Release -o publish
```

Native motor (`goodbyedpi.dll`, `Sealed.EngineService.exe`, WinDivert) `external/GoodbyeDPI`'den CI tarafından ayrıca derlenir — bkz. `.github/workflows/`. Sadece uygulamayı çalıştırmak istiyorsanız derlemek yerine hazır bir sürümü indirin.

## Sorumluluk reddi

Sealed, kendi trafiğinizi yakalayıp değiştiren bir ağ filtreleme sürücüsünü (WinDivert) ve bir DPI atlatma aracını (GoodbyeDPI) otomatikleştirir. Bunu yalnızca yapılandırma yetkiniz olan ağlar ve cihazlar üzerinde, ve yalnızca bulunduğunuz yerde yasal olduğu ölçüde kullanın — bu konudaki yasalar ülkeden ülkeye değişir ve bunları bilmek sizin sorumluluğunuzdadır. Bu proje **hiçbir garanti verilmeksizin, olduğu gibi** sunulur. Ayarlarında adı geçen hiçbir servis sağlayıcı veya DNS sağlayıcısı ile bağlantılı, onaylı veya destekli değildir; geliştiriciler, uygulamanın kullanımından veya bunun sonucunda oluşabilecek kesinti, veri kaybı ya da yasal sorumluluktan sorumlu tutulamaz.

## Emeği geçenler

- [GoodbyeDPI](https://github.com/ValdikSS/GoodbyeDPI) — ValdikSS. Bu uygulamanın üzerine kurulduğu DPI atlatma motoru (Apache 2.0).
- [GoodbyeDPI-Turkey](https://github.com/cagritaskn/GoodbyeDPI-Turkey) — cagritaskn. Sealed'in Superonline hazır ayarları, bu projenin Türkiye'ye özel GoodbyeDPI yapılandırmalarından uyarlanmıştır.
- [WinDivert](https://github.com/basil00/Divert) — basil00. GoodbyeDPI'nin üzerinde çalıştığı paket filtreleme sürücüsü.
- Arayüz için [WPF-UI](https://github.com/lepoco/wpfui) ve [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet).

## Lisans

Sealed'in kendi kodu [MIT Lisansı](LICENSE) ile lisanslanmıştır. Süreç içinde derleyip çalıştırdığı GoodbyeDPI ise Apache 2.0 ile lisanslanmıştır; bkz. [external/GoodbyeDPI/LICENSE](external/GoodbyeDPI/LICENSE).
