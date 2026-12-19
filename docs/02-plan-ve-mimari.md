# Beş günlük uygulama planı

## Öncelikli özellikler

| Modül | Davranış | Öncelik |
| --- | --- | --- |
| Parça kataloğu | Parça kodu, ad, kategori, satış fiyatı, kritik stok; CRUD ve arama | Temel; OEM/raf sonraki sürüm |
| Araç uyumluluğu | Marka/model/motor/yıl aralığı ile parça eşleştirmesi | Temel |
| Stok | Giriş/çıkış hareketi ve açıklaması; negatif stok engeli, kritik stok listesi | Temel |
| Müşteri ve tedarikçi | Sentetik kayıtlarla CRUD; işlem geçmişine bağlı silme koruması | Temel |
| Satış | Müşteri, çok satırlı sepet, tutar; stok ve satışın tek transaction ile kaydı | Temel |
| Ana ekran | Parça sayısı, kritik parça sayısı, günlük satış, son hareketler | Temel |
| Yapay zekâ asistanı | Kritik stok özeti ve yeniden tedarik önerisi; yalnızca verilen stok verisi üzerinden | Zorunlu AI için öneri |
| Dışa aktarma | Stok listesi Excel/PDF, basit grafik | Süre kalırsa |
| İlave özellikler | Barkod okuyucu, satın alma siparişi, iadeler, kullanıcı rolleri, birden fazla depo | Sonraki sürüm |

Beş gün içinde tam ERP hedeflenmez. Temel akış tamamlanmadan ek modüllere geçilmez. Satış belgesi eğitim amaçlıdır; resmi e-fatura değildir.

## Günlere göre sonuç — güncellenen sıra

1. Gün: Gereksinimler, GitHub, Windows/DevExpress sürüm kontrolü, alan modeli, ana form tasarımı. Bitirme ölçütü: Windows'ta DevExpress form açılması; stok kurallarının doğrulanması.
2. Gün: EF Core/SQLite, migration, sentetik kategori seed'i, parça CRUD ve arama. Bitirme ölçütü: kapatıp açınca kayıt korunur; benzersiz kod ve kategori doğrulaması çalışır. Araç uyumluluğu öğrencinin güncel isteğiyle 4. güne ayrıldı.
3. Gün: Müşteri/tedarikçi, stok hareketleri, çok satırlı satış. Bitirme ölçütü: yetersiz stoklu sepet tamamen reddedilir; hiçbir kısmi stok düşüşü oluşmaz.
4. Gün: Araç modeli CRUD; motor/yıl aralığıyla parça ilişkisi; araç/yıl/arama filtresi; çakışma, ilişkili silme ve kalıcılık. Kod ve DB testleri hazır; öğrenci Designer ve canlı kabul denemelerini yapacak. Ayrıntılar: [4. gün rehberi](09-dorduncu-gun-arac-uyumlulugu.md).
5. Gün / sonraki paket: Canlı AI çağrısı, zaman aşımı/iptal/hata yönetimi ve stok değerlendirmesi. Bitirme ölçütü: gerçek yanıt gösterilir; internet yokken açıklayıcı mesaj çıkar.
Teslim aşaması: Temiz kurulum denemesi, hata düzeltmeleri, sekiz başlıklı rapor, ekran görüntüleri, demo provası ve hoca erişimi. İlk beş günlük planın sırası güncellendi; teslim işleri AI gününe sığmazsa ayrıca zaman ayrılacak. Son aşamada yeni büyük modül eklenmez.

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

## Uygulanan ilişkiler

```mermaid
erDiagram
    Category ||--o{ Part : contains
    Part ||--o{ PartVehicleCompatibility : fits
    VehicleModel ||--o{ PartVehicleCompatibility : accepts
    Part ||--o{ StockMovement : records
    Customer ||--o{ Sale : buys
    Sale ||--|{ SaleLine : includes
    Part ||--o{ SaleLine : sold_as
```

Uyumluluk ara tablosu yıl başlangıcı/bitişi ve motor bilgisini taşır. Yıl uçları dahildir; aynı parça/araç/motorun çakışan aralıklarını servis ve SQLite trigger'ları engeller. İlişkili kartlar silinemez; ilişki ayrı kaldırılır. Parça kodu benzersizdir. Para decimal ile hesaplanır; SQLite'ta tam sayı kuruş saklanır. Satış satırında işlem anındaki fiyat ve ad saklanır; güncel kart değişince geçmiş değişmez. Hareket/satış/uyumluluk geçmişi olan parça fiziksel silinemez; kullanılmamış katalog kaydı silinebilir. Pasifleştirme özelliği bu sürümde yoktur. Satışın kaydı ve stok değişiklikleri tek SaveChanges transaction'ında yürütülür; Version ve RequestId eşzamanlılık/tekrar isteği koruması sağlar. Tedarikçi kartları ortak Contacts tablosundadır; stok hareketine tedarikçi foreign key'i henüz eklenmedi. İlk alan sınıfı tek başına kalıcılık veya eşzamanlılık garantisi vermez.

## AI sınırları ve demo

İlk model girdisi: parça kodu, stok, kritik eşik ve varsa satış özeti. İsim/telefon gibi müşteri verileri gönderilmez. Stok değeri uygulamada hesaplanır; AI yorum ve öneri üretir, doğrudan satış veya stok kaydı yapmaz. Öneride kullanılan veri zamanı ekranda gösterilecek. İnternet kesilince geçmiş/sentetik cevap canlı model yanıtı gibi sunulmaz.

Sağlayıcı, model adı, maliyet ve API sözleşmesi entegrasyon gününde güncel resmi belgelerden doğrulanır. Anahtar sohbet üzerinden istenmez; Windows'ta yerel ortam değişkeninden okunur. Dağıtılacak gerçek bir üründe merkezi servis üzerinden anahtar korunması ayrıca tasarlanmalıdır.

## Kaynaklar

- [DevExpress sürüm ve .NET uyumluluğu](https://docs.devexpress.com/WindowsForms/8092/prerequisites)
- [EF Core SQLite sınırlamaları](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations)
- [Kullanıcının BOS referansı](https://bosqa.tofas.com.tr/bos/login.jsf): 17 Aralık 2026 tarihli erişim denemesi başarısız; iç ekranlar incelenmedi.
