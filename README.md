# MTK-GOS | Araç Yedek Parça Otomasyon Sistemi

Nesne Tabanlı Programlama dersi için geliştirilmekte olan bireysel masaüstü projesi. Hedef: araç-parça uyumluluğu, stok, satış ve yapay zekâ destekli stok değerlendirmesini bir araya getirmek.

## Durum

Öğrenci Windows'ta DevExpress ana formunu çalıştırdı ve menü/özet kartlarını tasarladı. Parça kataloğu için EF Core/SQLite, migration ve CRUD servisleri hazırlandı. Katalog ekranının kontrolleri öğrenci tarafından Designer'da yerleştirildikten sonra Windows'ta canlı CRUD kabul denemeleri yapılacak. Canlı AI entegrasyonu henüz yoktur. BOS iş akışı açısından referanstır; özel sistemin iç ekranları incelenememiştir. TOFAŞ ile bağlantılı bir ürün değildir.

## Teknolojiler

- Hedef: Windows, Visual Studio 2026, C#, WinForms ve DevExpress.
- .NET 10; DevExpress WinForms 26.1.7 (kurulu 26.1 serisiyle derlendi).
- Veri erişimi: Entity Framework Core 10.0.16 ve SQLite.
- Planlanan yapay zekâ: HttpClient üzerinden bir bulut modeli; sağlayıcı ve model henüz seçilmedi.

## Windows'ta çalıştırma

1. Visual Studio 2026 ve .NET masaüstü geliştirme iş yükünü, DevExpress WinForms 26.1 bileşenlerini kur.
2. Depoyu klonla veya mevcut depoda kendi tasarımını commit ettikten sonra Git → Pull yap.
3. MTKGOS.sln dosyasını aç; NuGet paketlerinin yüklenmesini bekle.
4. MTKGOS.WinForms → Set as Startup Project → F5.
5. [İkinci gün rehberindeki](docs/05-ikinci-gun-adim-adim.md) kontrolleri Designer ile ekle. Kontrol adları kodun beklediği adlarla aynı olmalı. Hazır iş kodunu tekrar yapıştırma.

Veritabanı `%LOCALAPPDATA%\MTKGOS\mtkgos.db` yolunda oluşur. İlk katalog yüklemesi migration'ı uygular ve dört kategori ekler. Parçalar başlangıçta boş olabilir. UI tasarımı tamamlanmadan katalog düğmesi eksik kontrolleri bildirebilir. Anahtar veya sunucu bağlantı dizesi girilmesi gerekmez.

## Arayüzden bağımsız doğrulama

.NET 10 SDK ile depo kökünde:

```sh
dotnet build src/MTKGOS.Infrastructure
dotnet run --project tests/MTKGOS.Domain.Scenarios
dotnet run --project tests/MTKGOS.Infrastructure.Scenarios
```

Bu komutlar alan modelini ve gerçek geçici SQLite dosyasıyla veri erişimini doğrular. Öğrencinin çalışma veritabanını değiştirmez. Formlar öğrenci tarafından Visual Studio Designer, Toolbox ve Properties ile tasarlanır; iş kodu ayrı dosyalarda tutulur.

17 Aralık 2026 hazırlık doğrulaması: 6/6 alan modeli ve 7/7 SQLite senaryosu başarılı. Windows hedefli solution Mac'te `dotnet build MTKGOS.sln -p:EnableWindowsTargeting=true` ile 0 hatayla derlendi; hazırlık makinesinde iki DevExpress değerlendirme/lisans uyarısı var. EF modeliyle migration arasında bekleyen değişiklik yok. Katalog için Windows canlı UI kabul denemeleri ve AI doğrulaması henüz yapılmadı.

## Belgeler

- [Föy gereksinimleri ve kabul ölçütleri](docs/01-gereksinimler.md)
- [Beş günlük kapsam ve mimari planı](docs/02-plan-ve-mimari.md)
- [Tasarım ölçüleri ve ilk Designer adımı](docs/03-tasarim-rehberi.md)
- [Kod açıklamaları, rapor ve sunum hazırlığı](docs/04-ogrenme-ve-sunum.md)
- [İkinci gün: nereye tıklayacağın, kontrol ölçüleri, CRUD denemeleri ve nedenleri](docs/05-ikinci-gun-adim-adim.md)

## Şimdiki veri modeli

Categories → Parts (bir kategoriye birden fazla parça); Parts → StockMovements (bir parçaya birden fazla hareket). Parça kodu benzersizdir. Kullanıcı parça oluştururken geçerli kategori seçer. Para C# tarafında decimal, SQLite'ta tam sayı kuruş olarak saklanır. Hareketi/stoğu olan parça silinemez. Müşteri, tedarikçi, araç uyumluluğu, satış ve AI modülleri henüz uygulanmadı.

## Sürüm kontrolü ve gizli bilgiler

Her tamamlanmış, anlamlı değişiklik doğrulanıp commit ve push yapılır. Geçmiş geriye dönük üretilmez. API anahtarları, gerçek bağlantı dizeleri, parolalar, kullanıcı verisi ve DevExpress özel NuGet akışı depoya eklenmez. Çalışan veritabanı yerel kalır; şema ve sentetik başlangıç verileri kodla oluşturulacak. Özel depoya öğretmen erişimi teslimden önce verilmelidir.

## Yapay zekâ kullanımı beyanı

Geliştirmede ChatGPT/Codex ile gereksinim analizi, kod yazımı ve açıklama desteği alınmaktadır. Öğrenci kodu inceleyerek, tasarımı kendisi yaparak ve canlı demoda mimariyi açıklayarak ilerler. Uygulama içindeki model entegrasyonu ayrıca raporlanacaktır.
