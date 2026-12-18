# MTK-GOS | Araç Yedek Parça Otomasyon Sistemi

Nesne Tabanlı Programlama dersi için geliştirilmekte olan bireysel masaüstü projesi. Hedef: araç-parça uyumluluğu, stok, satış ve yapay zekâ destekli stok değerlendirmesini bir araya getirmek.

## Durum

Öğrenci Windows'ta DevExpress ana formunu, parça kataloğunu ve stok ekranını tasarladı; katalog CRUD/kalıcılık/doğrulama ve stok görevlerini tamamladığını bildirdi. Gerçek katalog görüntüleri doğrulama kaydındadır. Müşteri/tedarikçi CRUD ve çok satırlı satışın kodları, migration'ı ve UI bağlantıları hazırlandı; öğrenci yeni ekran kontrollerini yerleştirip canlı Windows kabul denemelerini yapacak. Canlı AI entegrasyonu henüz yoktur. BOS iş akışı açısından referanstır; özel sistemin iç ekranları incelenememiştir. TOFAŞ ile bağlantılı bir ürün değildir.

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

Hazırlık doğrulaması: 6/6 alan modeli ve 26/26 SQLite senaryosu başarılı. Windows hedefli WinForms projesi Mac'te `dotnet build src/MTKGOS.WinForms -p:EnableWindowsTargeting=true` ile 0 hatayla derlendi; tam derlemede hazırlık makinesinin DevExpress değerlendirme/lisans uyarıları görülebilir. Kontroller arasında transaction arızası, çakışma, eski şemadan veri koruyarak yükseltme, çok satırlı satış, tekrar isteğinde çift kayıt oluşmaması ve geçmiş satış fiyatının korunması bulunur. Yeni müşteri/tedarikçi ve satış UI kabul denemeleri ile AI doğrulaması henüz yapılmadı. Öğrencinin önceki UI sonuçları kendi bildirimine ve sağladığı görüntülere dayanır.

## Belgeler

- [Föy gereksinimleri ve kabul ölçütleri](docs/01-gereksinimler.md)
- [Beş günlük kapsam ve mimari planı](docs/02-plan-ve-mimari.md)
- [Tasarım ölçüleri ve ilk Designer adımı](docs/03-tasarim-rehberi.md)
- [Kod açıklamaları, rapor ve sunum hazırlığı](docs/04-ogrenme-ve-sunum.md)
- [İkinci gün: nereye tıklayacağın, kontrol ölçüleri, CRUD denemeleri ve nedenleri](docs/05-ikinci-gun-adim-adim.md)
- [Stok hareketleri: toplu tasarım görevleri ve 10 giriş / 3 çıkış denemesi](docs/06-stok-hareketleri-adim-adim.md)
- [Gerçek katalog ekran görüntüleri ve doğrulama kaydı](docs/07-dogrulama-kaydi.md)
- [Müşteri/tedarikçi ve satış: toplu tasarım görevleri, ölçüler ve kabul denemeleri](docs/08-musteri-tedarikci-ve-satis-gorevleri.md)

## Şimdiki veri modeli

Categories → Parts → StockMovements; Customer → Sales → SaleLines ve Part → SaleLines ilişkileri vardır. BusinessContact temel sınıfından Customer/Supplier türetilir; EF tür ayrımıyla ortak Contacts tablosunda saklanır. Parça kodu benzersizdir; müşteri/tedarikçi kodu kendi türünde benzersizdir. Para C# tarafında decimal, SQLite'ta tam sayı kuruştur. Satış anındaki ad ve fiyat snapshot olarak saklanır. Satış başlığı, bütün satırlar, stok ve hareketler tek SaveChanges transaction'ında kaydedilir. Yetersiz bir satır bütün sepeti reddeder. RequestId tekrar isteğinde çift kayıt oluşmasını, Part.Version kayıt anındaki çakışmayı önler. Genel depo çıkışı satış geliri oluşturmaz. Geçmişi olan müşteri/parça silinemez. Araç uyumluluğu ve AI henüz uygulanmadı; tedarikçi kartları CRUD içindir, satın alma/cari hesap modülü yoktur.

## Sürüm kontrolü ve gizli bilgiler

Her tamamlanmış, anlamlı değişiklik doğrulanıp commit ve push yapılır. Geçmiş geriye dönük üretilmez. API anahtarları, gerçek bağlantı dizeleri, parolalar, kullanıcı verisi ve DevExpress özel NuGet akışı depoya eklenmez. Çalışan veritabanı yerel kalır; şema ve sentetik başlangıç verileri kodla oluşturulacak. Özel depoya öğretmen erişimi teslimden önce verilmelidir.

## Yapay zekâ kullanımı beyanı

Geliştirmede ChatGPT/Codex ile gereksinim analizi, kod yazımı ve açıklama desteği alınmaktadır. Öğrenci kodu inceleyerek, tasarımı kendisi yaparak ve canlı demoda mimariyi açıklayarak ilerler. Uygulama içindeki model entegrasyonu ayrıca raporlanacaktır.
