# Beş günlük uygulama planı

## Öncelikli özellikler

| Modül | Davranış | Öncelik |
| --- | --- | --- |
| Parça kataloğu | Parça kodu, OEM kodu, ad, kategori, satış fiyatı, raf, kritik stok; CRUD ve arama | Temel |
| Araç uyumluluğu | Marka/model/motor/yıl aralığı ile parça eşleştirmesi | Temel |
| Stok | Giriş/çıkış hareketi ve açıklaması; negatif stok engeli, kritik stok listesi | Temel |
| Müşteri ve tedarikçi | Sentetik kayıtlarla CRUD; işlem geçmişine bağlı silme koruması | Temel |
| Satış | Müşteri, çok satırlı sepet, tutar; stok ve satışın tek transaction ile kaydı | Temel |
| Ana ekran | Parça sayısı, kritik parça sayısı, günlük satış, son hareketler | Temel |
| Yapay zekâ asistanı | Kritik stok özeti ve yeniden tedarik önerisi; yalnızca verilen stok verisi üzerinden | Zorunlu AI için öneri |
| Dışa aktarma | Stok listesi Excel/PDF, basit grafik | Süre kalırsa |
| İlave özellikler | Barkod okuyucu, satın alma siparişi, iadeler, kullanıcı rolleri, birden fazla depo | Sonraki sürüm |

Beş gün içinde tam ERP hedeflenmez. Temel akış tamamlanmadan ek modüllere geçilmez. Satış belgesi eğitim amaçlıdır; resmi e-fatura değildir.

## Günlere göre sonuç

1. Gün: Gereksinimler, GitHub, Windows/DevExpress sürüm kontrolü, alan modeli, ana form tasarımı. Bitirme ölçütü: Windows'ta DevExpress form açılması; stok kurallarının doğrulanması.
2. Gün: EF Core/SQLite, migration, sentetik seed, parça/kategori/araç uyumluluğu CRUD. Bitirme ölçütü: kapatıp açınca kayıt korunur; benzersiz kod ve ilişki kısıtları çalışır.
3. Gün: Müşteri/tedarikçi, stok hareketleri, çok satırlı satış. Bitirme ölçütü: yetersiz stoklu sepet tamamen reddedilir; hiçbir kısmi stok düşüşü oluşmaz.
4. Gün: Canlı AI çağrısı, zaman aşımı/iptal/hata yönetimi, dashboard; süre kalırsa dışa aktarma. Bitirme ölçütü: gerçek yanıt gösterilir; internet yokken açıklayıcı mesaj çıkar.
5. Gün: Temiz kurulum denemesi, hata düzeltmeleri, rapor, ekran görüntüleri ve demo provası; hoca erişimi. Son gün yeni büyük modül eklenmez.

## Mimari

```mermaid
flowchart LR
    UI[MTKGOS.WinForms / DevExpress] --> APP[MTKGOS.Application / iş akışları ve interface'ler]
    APP --> DOMAIN[MTKGOS.Domain / iş kuralları]
    INFRA[MTKGOS.Infrastructure / EF Core, SQLite, HttpClient] --> APP
    INFRA --> DOMAIN
    UI -. Başlangıçta bağımlılıkları bağlama .-> INFRA
```

Domain Windows'a bağımlı olmaz. Application servisleri stok ve satış kurallarını koordine eder; form olayları bu servislere çağrı yapar. Infrastructure kalıcılığı ve model sağlayıcısını uygular. Repository soyutlaması ihtiyaç oldukça eklenir; gereksiz generic repository yazılmaz. WinForms Designer kodu öğrenciye aittir; .Designer.cs elle düzenlenmez.

## Planlanan ilişkiler

```mermaid
erDiagram
    Category ||--o{ Part : contains
    Part ||--o{ PartVehicleCompatibility : fits
    VehicleModel ||--o{ PartVehicleCompatibility : accepts
    Part ||--o{ StockMovement : records
    Supplier o|--o{ StockMovement : supplies
    Customer ||--o{ Sale : buys
    Sale ||--|{ SaleLine : includes
    Part ||--o{ SaleLine : sold_as
```

Uyumluluk ara tablosu yıl başlangıcı/bitişi ve motor bilgisini taşır. Parça kodu benzersizdir. Para decimal ile hesaplanır; EF Core eşlemesi seçilen SQLite sürümünde doğrulanır. Satış satırında işlem anındaki fiyat saklanır; güncel fiyat değişince geçmiş değişmez. Hareket geçmişi olan parçalar fiziksel silinmek yerine pasifleştirilir; kullanılmamış katalog kayıtları silinebilir. Satışın kaydı ve stok değişiklikleri tek DB transaction içinde yürütülecek; eşzamanlılık kontrolü veri katmanında ayrıca ele alınacak. İlk alan sınıfı tek başına kalıcılık veya eşzamanlılık garantisi vermez.

## AI sınırları ve demo

İlk model girdisi: parça kodu, stok, kritik eşik ve varsa satış özeti. İsim/telefon gibi müşteri verileri gönderilmez. Stok değeri uygulamada hesaplanır; AI yorum ve öneri üretir, doğrudan satış veya stok kaydı yapmaz. Öneride kullanılan veri zamanı ekranda gösterilecek. İnternet kesilince geçmiş/sentetik cevap canlı model yanıtı gibi sunulmaz.

Sağlayıcı, model adı, maliyet ve API sözleşmesi entegrasyon gününde güncel resmi belgelerden doğrulanır. Anahtar sohbet üzerinden istenmez; Windows'ta yerel ortam değişkeninden okunur. Dağıtılacak gerçek bir üründe merkezi servis üzerinden anahtar korunması ayrıca tasarlanmalıdır.

## Kaynaklar

- [DevExpress sürüm ve .NET uyumluluğu](https://docs.devexpress.com/WindowsForms/8092/prerequisites)
- [EF Core SQLite sınırlamaları](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations)
- [Kullanıcının BOS referansı](https://bosqa.tofas.com.tr/bos/login.jsf): 17 Aralık 2026 tarihli erişim denemesi başarısız; iç ekranlar incelenmedi.
