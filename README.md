# MTK-GOS | Araç Yedek Parça Otomasyon Sistemi

Nesne Tabanlı Programlama dersi için geliştirilmekte olan bireysel masaüstü projesi. Hedef: araç-parça uyumluluğu, stok, satış ve yapay zekâ destekli stok değerlendirmesini bir araya getirmek.

## Durum

DevExpress ana formu, katalog, stok, müşteri/tedarikçi, çok satırlı satış, araç uyumluluğu ve AI stok asistanı ekranları hazırdır. Öğrenci temel iş akışlarını, gerçek AI yanıtını ve bağlantı hatasını denediğini bildirdi; katalog/satış görüntüleri doğrulama kaydındadır. Araç uyumluluğunun 21 kontrolü, panel hiyerarşisi ve Dock sırası doğrulandı; bütün canlı UI kabul senaryoları bağımsız olarak gözlenmiş sayılmaz. Açık, Koyu ve Mavi tema seçimi vardır. Rapor şablonunun çıktı koşulu için filtre ve sıralamayı koruyan PDF raporu eklendi; uygulama adı/logo değiştirme ve Excel dışa aktarma bulunmaz. Windows kurulum betiği `installer/MTKGOS.iss` içindedir. Öğretmenin depo erişimi ve canlı demo provası teslim aşamasında kontrol edilmelidir. BOS iş akışı açısından referanstır; özel sistemin iç ekranları incelenememiştir. TOFAŞ ile bağlantılı bir ürün değildir.

Uygulama giriş ekranıyla açılır. İlk kullanımda admin hesabı oluşturulur; sonraki normal kayıtlar kullanıcı rolündedir. Kullanıcılar ürünleri arayabilir, sepetle satın alabilir ve kendi satın almalarını görebilir. Admin mevcut katalog, stok, müşteri/tedarikçi, satış, uyumluluk ve AI ekranlarını kullanır. Satın alma mevcut satış akışına kaydedilir ve stok aynı işlemde düşer. Şifreler kullanıcı veritabanında tuzlanmış PBKDF2 özeti olarak saklanır; hazır veya kod içine yazılmış giriş şifresi yoktur.

Güncel proje raporu: [PDF](docs/MTK-GOS%20Proje%20Raporu.pdf) ve [Word](docs/MTK-GOS%20Proje%20Raporu.docx). Giriş, admin/kullanıcı yetkileri ve alışveriş ekranları rapora işlenmiştir.

## Teknolojiler

- Hedef: Windows, Visual Studio 2026, C#, WinForms ve DevExpress.
- .NET 10; DevExpress WinForms 26.1.7 (kurulu 26.1 serisiyle derlendi).
- Veri erişimi: Entity Framework Core 10.0.16 ve SQLite.
- Yapay zekâ bağlantısı: HttpClient ile OpenAI Responses API; ortamdan model seçimi, varsayılan gpt-6-luna. Öğrenci canlı yanıt ve bağlantı kesintisi denemesini bildirdi.

## Windows'ta çalıştırma

1. Visual Studio 2026 ve .NET masaüstü geliştirme iş yükünü, DevExpress WinForms 26.1 bileşenlerini kur.
2. Depoyu klonla veya mevcut depoda kendi tasarımını commit ettikten sonra Git → Pull yap.
3. MTKGOS.sln dosyasını aç; NuGet paketlerinin yüklenmesini bekle.
4. MTKGOS.WinForms → Set as Startup Project → F5.

Veritabanı `%LOCALAPPDATA%\MTKGOS\mtkgos.db` yolunda oluşur. İlk katalog yüklemesi migration'ı uygular ve dört kategori ekler. Parçalar başlangıçta boş olabilir. UI tasarımı tamamlanmadan katalog düğmesi eksik kontrolleri bildirebilir. Anahtar veya sunucu bağlantı dizesi girilmesi gerekmez.

## Arayüzden bağımsız doğrulama

.NET 10 SDK ile depo kökünde:

```sh
dotnet build src/MTKGOS.Infrastructure
dotnet run --project tests/MTKGOS.Domain.Scenarios
dotnet run --project tests/MTKGOS.Infrastructure.Scenarios
```

Bu komutlar alan modelini ve gerçek geçici SQLite dosyasıyla veri erişimini doğrular. Öğrencinin çalışma veritabanını değiştirmez. Formlar öğrenci tarafından Visual Studio Designer, Toolbox ve Properties ile tasarlanır; iş kodu ayrı dosyalarda tutulur.

Tema ve PDF için Windows'ta `dotnet run --project tests/MTKGOS.WinForms.Scenarios`. Komut geçici ayar ve rapor dosyalarıyla çalışır. **18/18 Windows senaryosu başarılıdır.** PDF senaryosu filtrelemeyi, boş tabloyu ve kilitli hedef dosyasının korunmasını denetler. Görünüm kontrolü mevcut tabloların ebeveyn, Dock, MainView ve veri kaynağını koruduğunu; menü vurgusunun açık sayfayı izlediğini doğrular. XtraForm başlığının gerçek çizim rengi üç temada ve handle yenilendikten sonra kontrol edilir. Ayrı yerel klondan temiz Windows derlemesi 0 hatayla tamamlandı. Açık uygulama DLL dosyalarını kilitliyorsa önce kapatılmalı veya ayrı derleme çıktı klasörü kullanılmalıdır.

Hazırlık doğrulaması: **9/9 alan modeli, 40/40 SQLite ve 15/15 ağsız AI HTTP senaryosu başarılı.** Windows hedefli WinForms projesi Mac'te `dotnet build src/MTKGOS.WinForms -p:EnableWindowsTargeting=true` ile 0 hatayla derlendi; hazırlık makinesinde iki DevExpress değerlendirme/lisans uyarısı var. Kontroller arasında transaction arızası, çakışma, eski şemadan veri koruyarak yükseltme, çok satırlı satış, tekrar isteğinde çift kayıt oluşmaması, geçmiş satış fiyatı, araç CRUD, ilişki silme koruması, inclusive yıl filtresi ve eşzamanlı çakışan uyumluluğun DB tarafından reddedilmesi bulunur. Araç uyumluluğunun bütün canlı UI kabul denemeleri henüz bağımsız olarak gözlenmedi. Canlı AI yanıtı ve bağlantı kesintisi denemesi öğrencinin bildirimine ve sağladığı görüntülere dayanır. HTTP senaryoları taklit yanıtlarla çalışır, gerçek API isteği veya harcama oluşturmaz. Öğrencinin önceki UI sonuçları kendi bildirimine ve sağladığı görüntülere dayanır.

## Belgeler

- [Föy gereksinimleri ve kabul ölçütleri](docs/01-gereksinimler.md)
- [Proje kapsamı ve mimari](docs/02-plan-ve-mimari.md)
- [Ana ekran tasarım özellikleri](docs/03-tasarim-rehberi.md)
- [Sınıf yapısı, OOP ve rapor kapsamı](docs/04-ogrenme-ve-sunum.md)
- [Parça kataloğu: teknik tasarım ve doğrulama](docs/05-ikinci-gun-adim-adim.md)
- [Stok hareketleri: teknik tasarım ve doğrulama](docs/06-stok-hareketleri-adim-adim.md)
- [Gerçek katalog ekran görüntüleri ve doğrulama kaydı](docs/07-dogrulama-kaydi.md)
- [Müşteri, tedarikçi ve satış: teknik tasarım](docs/08-musteri-tedarikci-ve-satis-gorevleri.md)
- [Araç modelleri ve uyumluluk: teknik tasarım](docs/09-dorduncu-gun-arac-uyumlulugu.md)
- [AI stok asistanı: yapılandırma, veri sınırları ve kontrol sözleşmesi](docs/10-yapay-zeka-stok-asistani.md)

- [Tema seçimi ve kalıcılık](docs/11-tema-ayarlari.md)
- [PDF raporu ve Windows kurulum paketi](docs/12-pdf-ve-kurulum.md)
- [Referans görsele göre lacivert arayüz ve görsel doğrulama](docs/13-gorsel-tasarim.md)

## Şimdiki veri modeli

Categories → Parts → StockMovements; Customer → Sales → SaleLines ve Part → SaleLines ilişkileri vardır. BusinessContact temel sınıfından Customer/Supplier türetilir; EF tür ayrımıyla ortak Contacts tablosunda saklanır. Parts ve VehicleModels, motor ve ilk/son yıl içeren PartVehicleCompatibilities ile çoktan çoğa bağlanır. Aynı parça/araç/motorda çakışan yıl aralıkları servis ve DB trigger'ıyla reddedilir; bağlı araç/parça silinemez. Uyumluluk ilişkisini silmek kartları veya stoğu değiştirmez. Araç ve ilişki güncellemeleri Version ile korunur.

Parça kodu benzersizdir; müşteri/tedarikçi kodu kendi türünde benzersizdir. Para C# tarafında decimal, SQLite'ta tam sayı kuruştur. Satış anındaki ad ve fiyat snapshot olarak saklanır. Satış başlığı, bütün satırlar, stok ve hareketler tek SaveChanges transaction'ında kaydedilir. Yetersiz bir satır bütün sepeti reddeder. RequestId tekrar isteğinde çift kayıt oluşmasını, Part.Version kayıt anındaki çakışmayı önler. Genel depo çıkışı satış geliri oluşturmaz. Geçmişi olan müşteri/parça silinemez. AI servis kodu yalnız stok anlık görüntüsünden öneri ister; stok/satış yazmaz. OPENAI_API_KEY kullanıcı ortam değişkeninde, MTKGOS_AI_MODEL model seçimi içindir; anahtar repoya eklenmez. Öğrenci AI canlı yanıt ve bağlantı hatası denemelerini bildirdi. Tedarikçi kartları CRUD içindir, satın alma/cari hesap modülü yoktur.

## Sürüm kontrolü ve gizli bilgiler

Her tamamlanmış, anlamlı değişiklik doğrulanıp commit ve push yapılır. Geçmiş geriye dönük üretilmez. API anahtarları, gerçek bağlantı dizeleri, parolalar, kullanıcı verisi ve DevExpress özel NuGet akışı depoya eklenmez. Çalışan veritabanı yerel kalır; şema ve sentetik başlangıç verileri kodla oluşturulacak. Özel depoya öğretmen erişimi teslimden önce verilmelidir.

## Yapay zekâ kullanımı beyanı

Geliştirmede ChatGPT/Codex ile gereksinim analizi, kod yazımı ve açıklama desteği alınmaktadır. Öğrenci kodu inceleyerek, tasarımı kendisi yaparak ve canlı demoda mimariyi açıklayarak ilerler. Uygulama içindeki model entegrasyonu ayrıca raporlanacaktır.
