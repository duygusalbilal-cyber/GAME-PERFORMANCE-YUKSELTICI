# PulseDesk

[iPhone için Safari ile aç ve ana ekrana ekle](https://duygusalbilal-cyber.github.io/GAME-PERFORMANCE-YUKSELTICI/) • [Windows EXE](https://github.com/duygusalbilal-cyber/GAME-PERFORMANCE-YUKSELTICI/releases/latest) • [Android APK](https://github.com/duygusalbilal-cyber/GAME-PERFORMANCE-YUKSELTICI/releases/download/v1.0.0/app-release.apk)

## Windows x64 2.0

A ve B ölçümleri sistem genelinde 30 örneğin CPU ortalamasını ve zirvesini gösterir. Gecikme testi 1.1.1.1 adresine sekiz ICMP isteği gönderir. Oyun modu ve grafik düğmeleri Windows ayarlarını açar.

PulseDesk.exe dosyasını açın. Oyunu veya Android emülatörünü başlatıp listeyi yenileyin. Penceresini seçip **Önceliği artır** düğmesine basın. Windows işlem önceliği AboveNormal olur. Bazı oyunlar erişimi kısıtlar. Geri al düğmesi ve normal çıkış eski önceliği geri yükler. Zorla kapatma durumunda oyunu yeniden başlatabilirsiniz.

CPU grafiği son 90 örneği gösterir. CSV oturum boyunca yaklaşık 4 MB veri tutar. FPS artışı garanti edilmez. Aynı sahneyi aynı grafik ayarlarıyla önce ve sonra oyun içi FPS sayacından karşılaştırın.

## iPhone web uygulaması
Safari → Paylaş → Ana Ekrana Ekle → Ekle. Web sürümü çevrimdışı akıcılık testi sunar. İmza gerektirmez.

## Android ve yerel iOS derlemesi
Android APK test amaçlı Flutter varsayılan anahtarıyla imzalanır. iOS arşivi imzasızdır. Fiziksel iPhone için Apple geliştirici imzası ve uygun cihaz profili gerekir.

Akıcılık testi uygulamanın kendi animasyonunda kare aralıklarını ölçer. P95 kare sürelerinin yüzde 95'inin altında veya eşit olduğu değerdir. Ağ testi kullanıcı başlatınca Cloudflare 1.1.1.1 adresinin 443 portuna beş TCP bağlantısı dener. Oturum geçmişi bellekte kalır. Mobil uygulama diğer oyunların ayarlarını değiştirmez.

## Derleme
Windows için .NET 8 SDK ile **dotnet publish -c Release -o out** çalıştırın. Mobil projeler her derlemede Flutter ile oluşturulur. Adımlar .github/workflows/windows.yml dosyasındadır.


