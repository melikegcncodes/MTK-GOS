# MTK-GOS | Araç Yedek Parça Otomasyon Sistemi

Nesne Tabanlı Programlama dersi için geliştirilmekte olan bireysel masaüstü projesi. Hedef: araç-parça uyumluluğu, stok, satış ve yapay zekâ destekli stok değerlendirmesini bir araya getirmek.

## Durum

Gereksinim analizi ve ilk alan modeli aşamasındadır. Henüz çalışan WinForms uygulaması, veritabanı veya canlı yapay zekâ entegrasyonu yoktur. BOS, iş akışı açısından referanstır; bağlantıdaki özel sistemin iç ekranları incelenememiştir. TOFAŞ ile bağlantılı bir ürün değildir.

## Teknolojiler

- Hedef: Windows, Visual Studio 2026, C#, WinForms ve DevExpress.
- İlk alan modeli: .NET 10. DevExpress WinForms projesi kurulurken yüklü sürümün .NET 10 uyumluluğu doğrulanacak (25.2 veya sonrası).
- Planlanan veri erişimi: Entity Framework Core ve SQLite (föy SQLite kullanımını kabul eder).
- Planlanan yapay zekâ: HttpClient üzerinden bir bulut modeli; sağlayıcı ve model henüz seçilmedi.

## Şu an çalıştırılabilen bölüm

.NET 10 SDK ile depo kökünde:

```sh
dotnet build MTKGOS.sln
dotnet run --project tests/MTKGOS.Domain.Scenarios
```

Bu komutlar yalnızca arayüzden bağımsız alan modelini ve iş kuralı senaryolarını doğrular. Masaüstü çalıştırma yönergesi Windows projesi eklendiğinde yazılacak. Formlar kullanıcı tarafından Visual Studio Designer, Toolbox ve Properties ile tasarlanacak; iş kodu ayrı dosyalarda tutulacak.

17 Aralık 2026 doğrulaması: derleme 0 hata/0 uyarı; altı stok ve doğrulama senaryosunun tamamı başarılı. Windows, veritabanı ve canlı AI doğrulaması henüz yapılmadı.

## Belgeler

- [Föy gereksinimleri ve kabul ölçütleri](docs/01-gereksinimler.md)
- [Beş günlük kapsam ve mimari planı](docs/02-plan-ve-mimari.md)
- [Tasarım ölçüleri ve ilk Designer adımı](docs/03-tasarim-rehberi.md)
- [Kod açıklamaları, rapor ve sunum hazırlığı](docs/04-ogrenme-ve-sunum.md)

## Sürüm kontrolü ve gizli bilgiler

Her tamamlanmış, anlamlı değişiklik doğrulanıp commit ve push yapılır. Geçmiş geriye dönük üretilmez. API anahtarları, gerçek bağlantı dizeleri, parolalar, kullanıcı verisi ve DevExpress özel NuGet akışı depoya eklenmez. Çalışan veritabanı yerel kalır; şema ve sentetik başlangıç verileri kodla oluşturulacak. Özel depoya öğretmen erişimi teslimden önce verilmelidir.

## Yapay zekâ kullanımı beyanı

Geliştirmede ChatGPT/Codex ile gereksinim analizi, kod yazımı ve açıklama desteği alınmaktadır. Öğrenci kodu inceleyerek, tasarımı kendisi yaparak ve canlı demoda mimariyi açıklayarak ilerler. Uygulama içindeki model entegrasyonu ayrıca raporlanacaktır.
