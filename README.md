# MTK-GOS | Araç Yedek Parça Otomasyon Sistemi

Nesne Tabanlı Programlama dersi için geliştirilmekte olan bireysel masaüstü projesi. Hedef: araç-parça uyumluluğu, stok, satış ve yapay zekâ destekli stok değerlendirmesini bir araya getirmek.

## Durum

Öğrenci Windows'ta DevExpress ana formunu, parça kataloğunu, stok, müşteri/tedarikçi ve çok satırlı satış ekranlarını tasarladı ve temel görevleri tamamladığını bildirdi. Gerçek liste, 400 TL sepet/satış detayı ve stok uyarısı görüntüleri doğrulama kaydındadır. Araç modeli ve motor/yıl aralığıyla parça uyumluluğunun kodları, migration'ı ve UI bağlantıları hazır; 4. gün rehberine göre Designer kontrolleri ve canlı kabul denemeleri öğrenci tarafından yapılacak. Canlı AI entegrasyonu, rapor ve son teslim kontrolleri henüz tamamlanmadı. BOS iş akışı açısından referanstır; özel sistemin iç ekranları incelenememiştir. TOFAŞ ile bağlantılı bir ürün değildir.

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
5. Mevcut tasarımları koru. Yeni klonda ilgili günlerin rehberlerindeki kontrolleri Designer ile ekle; güncel görev [4. gün araç uyumluluğu](docs/09-dorduncu-gun-arac-uyumlulugu.md). Kontrol adları kodun beklediği adlarla aynı olmalı. Hazır iş kodunu tekrar yapıştırma.

Veritabanı `%LOCALAPPDATA%\MTKGOS\mtkgos.db` yolunda oluşur. İlk katalog yüklemesi migration'ı uygular ve dört kategori ekler. Parçalar başlangıçta boş olabilir. UI tasarımı tamamlanmadan katalog düğmesi eksik kontrolleri bildirebilir. Anahtar veya sunucu bağlantı dizesi girilmesi gerekmez.

## Arayüzden bağımsız doğrulama

.NET 10 SDK ile depo kökünde:

```sh
dotnet build src/MTKGOS.Infrastructure
dotnet run --project tests/MTKGOS.Domain.Scenarios
dotnet run --project tests/MTKGOS.Infrastructure.Scenarios
```

Bu komutlar alan modelini ve gerçek geçici SQLite dosyasıyla veri erişimini doğrular. Öğrencinin çalışma veritabanını değiştirmez. Formlar öğrenci tarafından Visual Studio Designer, Toolbox ve Properties ile tasarlanır; iş kodu ayrı dosyalarda tutulur.

Hazırlık doğrulaması: **9/9 alan modeli ve 40/40 SQLite senaryosu başarılı.** Windows hedefli WinForms projesi Mac'te `dotnet build src/MTKGOS.WinForms -p:EnableWindowsTargeting=true` ile 0 hatayla derlendi; hazırlık makinesinde iki DevExpress değerlendirme/lisans uyarısı var. Kontroller arasında transaction arızası, çakışma, eski şemadan veri koruyarak yükseltme, çok satırlı satış, tekrar isteğinde çift kayıt oluşmaması, geçmiş satış fiyatı, araç CRUD, ilişki silme koruması, inclusive yıl filtresi ve eşzamanlı çakışan uyumluluğun DB tarafından reddedilmesi bulunur. Yeni araç uyumluluğu UI kabul denemeleri ve AI doğrulaması henüz yapılmadı. Öğrencinin önceki UI sonuçları kendi bildirimine ve sağladığı görüntülere dayanır.

## Belgeler

- [Föy gereksinimleri ve kabul ölçütleri](docs/01-gereksinimler.md)
- [Beş günlük kapsam ve mimari planı](docs/02-plan-ve-mimari.md)
- [Tasarım ölçüleri ve ilk Designer adımı](docs/03-tasarim-rehberi.md)
- [Kod açıklamaları, rapor ve sunum hazırlığı](docs/04-ogrenme-ve-sunum.md)
- [İkinci gün: nereye tıklayacağın, kontrol ölçüleri, CRUD denemeleri ve nedenleri](docs/05-ikinci-gun-adim-adim.md)
- [Stok hareketleri: toplu tasarım görevleri ve 10 giriş / 3 çıkış denemesi](docs/06-stok-hareketleri-adim-adim.md)
- [Gerçek katalog ekran görüntüleri ve doğrulama kaydı](docs/07-dogrulama-kaydi.md)
- [Müşteri/tedarikçi ve satış: toplu tasarım görevleri, ölçüler ve kabul denemeleri](docs/08-musteri-tedarikci-ve-satis-gorevleri.md)
- [4. gün: araç uyumluluğu; bütün tıklamalar, kontrol tabloları, denemeler ve föy uyumu](docs/09-dorduncu-gun-arac-uyumlulugu.md)

## Şimdiki veri modeli

Categories → Parts → StockMovements; Customer → Sales → SaleLines ve Part → SaleLines ilişkileri vardır. BusinessContact temel sınıfından Customer/Supplier türetilir; EF tür ayrımıyla ortak Contacts tablosunda saklanır. Parts ve VehicleModels, motor ve ilk/son yıl içeren PartVehicleCompatibilities ile çoktan çoğa bağlanır. Aynı parça/araç/motorda çakışan yıl aralıkları servis ve DB trigger'ıyla reddedilir; bağlı araç/parça silinemez. Uyumluluk ilişkisini silmek kartları veya stoğu değiştirmez. Araç ve ilişki güncellemeleri Version ile korunur.

Parça kodu benzersizdir; müşteri/tedarikçi kodu kendi türünde benzersizdir. Para C# tarafında decimal, SQLite'ta tam sayı kuruştur. Satış anındaki ad ve fiyat snapshot olarak saklanır. Satış başlığı, bütün satırlar, stok ve hareketler tek SaveChanges transaction'ında kaydedilir. Yetersiz bir satır bütün sepeti reddeder. RequestId tekrar isteğinde çift kayıt oluşmasını, Part.Version kayıt anındaki çakışmayı önler. Genel depo çıkışı satış geliri oluşturmaz. Geçmişi olan müşteri/parça silinemez. AI henüz uygulanmadı; tedarikçi kartları CRUD içindir, satın alma/cari hesap modülü yoktur.

## Sürüm kontrolü ve gizli bilgiler

Her tamamlanmış, anlamlı değişiklik doğrulanıp commit ve push yapılır. Geçmiş geriye dönük üretilmez. API anahtarları, gerçek bağlantı dizeleri, parolalar, kullanıcı verisi ve DevExpress özel NuGet akışı depoya eklenmez. Çalışan veritabanı yerel kalır; şema ve sentetik başlangıç verileri kodla oluşturulacak. Özel depoya öğretmen erişimi teslimden önce verilmelidir.

## Yapay zekâ kullanımı beyanı

Geliştirmede ChatGPT/Codex ile gereksinim analizi, kod yazımı ve açıklama desteği alınmaktadır. Öğrenci kodu inceleyerek, tasarımı kendisi yaparak ve canlı demoda mimariyi açıklayarak ilerler. Uygulama içindeki model entegrasyonu ayrıca raporlanacaktır.
