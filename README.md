# MTK-GOS — Araç Yedek Parça Yönetimi

Bu projeyi YMH219 Nesne Tabanlı Programlama dersi için geliştirdim. Parça kataloğunu, araç uyumluluğunu, stok giriş/çıkışlarını ve satışları tek bir Windows masaüstü uygulamasında birleştirdim. Giriş yapan hesabın rolüne göre yönetim veya alışveriş ekranı açılır.

![Genel Bakış](docs/screenshots/son-surum/01-genel-bakis.png)

## İndir ve çalıştır

**Güncel sürüm: 1.1.2.** Araç Uyumluluğu ekranında Kaydet ve Sil düğmeleri sabit alt alanda görünür kalır; kısa pencerede giriş alanları kaydırılabilir. Raporun teslim bağlantıları ve Şekil 10 güncellendi. [Sürüm dosyaları ve kurulum paketleri](https://github.com/melikegcncodes/MTK-GOS/releases/tag/v1.1.2).

- Intel/AMD Windows bilgisayarda `MTK-GOS-Setup-1.1.2-win-x64.exe` kullanılır.
- Windows 11 ARM64 / Apple Silicon üzerinde Parallels için `MTK-GOS-Setup-1.1.2-win-arm64.exe` kullanılır.
- Güncel kaynak kod: `MTK-GOS-Kaynak-Kod-1.1.2.zip`. Derleme/çalıştırma adımları aşağıdadır.
- Raporun güncel revizyonu aşağıdaki depo bağlantılarındadır; 29 Aralık 17:40 canlı AI kanıtını içerir.
- [Proje raporu — PDF](docs/MTK-GOS%20Proje%20Raporu.pdf) · [Düzenlenebilir Word raporu](docs/MTK-GOS%20Proje%20Raporu.docx)
- [Uygulamanın ürettiği örnek katalog PDF’si](docs/MTK-GOS-Parca-Katalogu.pdf)

Setup, uygulama bileşenlerini ve .NET çalışma zamanını içerir; son kullanıcı için Visual Studio veya veritabanı sunucusu kurulmaz. İlk açılışta kendi admin hesabınızı oluşturun. Sonraki **Kayıt Ol** işlemleri yalnız normal kullanıcı hesabı açar. Hazır/kod içine yazılmış giriş şifresi bulunmaz. Mevcut kullanıcı verileri kurulum güncellemesinde korunur.

## Özellikler

| Bölüm | Yapılan işlemler |
|---|---|
| Genel Bakış | Toplam parça, kritik stok, bugünkü aktif satış tutarı, hareket sayısı ve kritik stok listesi |
| Parça Kataloğu | CRUD, metin arama, fiyat/eşik/kategori seçimi, kategori ekleme/yeniden adlandırma/silme |
| Stok Hareketleri | Manuel veya tedarikçi bağlantılı giriş; genel depo çıkışı; izlenebilir hareket geçmişi |
| Satışlar | Çok satırlı sepet, güncel stok/fiyat kontrolü, satış geçmişi, gerekçeli tam satış iptali |
| Araç Uyumluluğu | Araç kartları; parça–araç–motor–yıl eşleştirmesi; çakışan yılların reddi |
| Müşteri / Tedarikçi | Ayrı listeler, doğrulanmış kart bilgileri, ilişkili kaydın silinmesini önleme |
| Kullanıcı Alışverişi | Ürün arama, sepet, satın alma, yalnız kendi satın almaları ve iptal durumları |
| Yapay Zekâ | Kritik stok değerlendirmesi ve kritik stoklar hakkında kısa soru; düz metin yanıt, iptal/hata yönetimi |
| Tema / PDF | Açık, Koyu, Mavi tema; ikonlar; renkli ve yazılı stok durumları; filtre/sıralamayı koruyan PDF |

Stok durumları **Tükendi / Kritik / Yeterli** metinleriyle ve yalnız Durum hücresinde kırmızı/sarı/yeşil renklerle gösterilir. Renkler açık/koyu temaya uyarlanır; seçim ve PDF sırasında korunur. Kritik olma koşulu `Stok <= Kritik Eşik` şeklindedir.

Satış kaydı, satırları, stok ve hareketler aynı transaction’da kaydedilir. Başarısızlıkta tamamı geri alınır. Aynı `RequestId` tekrarında ikinci satış oluşmaz. Kayıt başarılı olup sonraki liste okuması başarısız olursa kullanıcıya satış numarasıyla başarı ve ayrı yenileme uyarısı gösterilir. Admin tam satış iptalinde gerekçe girer; ilk satış silinmez, ürünler stoğa bir kez döner ve iptal durumu geçmişte görünür. Bu akış banka/kart tahsilatı veya para iadesi yapmaz.

## Teknolojiler ve mimari

C# / .NET 10, Visual Studio 2026, DevExpress WinForms 26.1.7, EF Core 10.0.16, SQLite, HttpClient / OpenAI Responses API ve Inno Setup kullanılır.

| Proje | Sorumluluk |
|---|---|
| `MTKGOS.Domain` | Entity, Part, Sale, BusinessContact, UserAccount; doğrulama ve stok kuralları |
| `MTKGOS.Application` | Servis interface’leri, DTO’lar, SaleCart, AI anlık görüntüsü ve yanıt biçimlendirme |
| `MTKGOS.Infrastructure` | EF Core/SQLite, migration, hesap/rol doğrulama, HTTP uygulaması |
| `MTKGOS.WinForms` | DevExpress formları, olaylar, sayfa gezinmesi, tema ve PDF |

Kapsülleme: `StockQuantity` dışarıdan değiştirilemez. Kalıtım: `BusinessContact → Customer/Supplier`. Çok biçimlilik: temel sınıf üzerinden çağrılan `ValidateOperation`, müşteriyi satışa, tedarikçiyi stok girişine uygunluk bakımından farklı doğrular. Interface’ler ekranı veri erişiminden ayırır; `Dictionary<Guid, CartRow>` sepeti yönetir. Tekrarlanan kontrol bulma kodu ortak yardımcıya taşınmıştır.

## Veriler ve hesaplar

Veritabanı `%LOCALAPPDATA%\MTKGOS\mtkgos.db` yolundadır. Dokuz iş tablosu vardır:

`Categories`, `Parts`, `StockMovements`, `Contacts`, `Sales`, `SaleLines`, `VehicleModels`, `PartVehicleCompatibilities`, `UserAccounts`.

`Customer` ve `Supplier`, tür ayracıyla `Contacts` içinde tutulur. `StockMovements.SupplierId` tedarikçili girişleri bağlar. `UserAccounts.CustomerId` normal kullanıcıyı kendi müşterisine bağlar; admin için boştur. Şifreler rastgele tuzlu PBKDF2-SHA256 özeti olarak saklanır. Rol kayıt ekranından seçilmez; veritabanından okunur. Kategori adları sabit Türkçe karşılaştırmayla büyük/küçük harften bağımsız denetlenir; eşzamanlı kategori yazmaları transaction ile sıralanır. Yönetim servisleri her çağrıda etkin admin oturumunu doğrular. Oturumu kapatmak yetkiyi iptal eder.

Para C#’ta `decimal`, SQLite’ta tam sayı kuruştur. Satış anındaki ad/fiyat korunur. Foreign key, CHECK ve benzersizlik kısıtları vardır. Formun okuduğu `Version`, katalog ve müşteri/tedarikçi güncellemelerinde denetlenir; eski ekran yeni değişikliğin üzerine yazamaz. Araç/uyumluluk/kategori ve satış iptali de sürüm denetimi kullanır. Uygulama açılışında migration mevcut kayıtları koruyarak uygulanır.

Tema tercihi `%LOCALAPPDATA%\MTKGOS\appearance\appearance.json` içindedir. Veritabanını yedeklemek için uygulamayı kapatın; açık uygulamada yalnız `.db` dosyasını kopyalamak WAL yan dosyalarını dışarıda bırakabilir.

## Yapay zekâyı bağlama

Windows kullanıcı ortam değişkenlerinde:

- `OPENAI_API_KEY`: kendi API anahtarınız.
- `MTKGOS_AI_MODEL`: hesabınızın erişebildiği, Responses API ve istekteki ayarlarla uyumlu model. Kodun mevcut varsayılanı `gpt-6-luna`dır; erişime göre değiştirilebilir.

Değişkenlerden sonra uygulamayı ve gerekiyorsa Visual Studio’yu yeniden açın. API kullanımı için internet, model erişimi ve kullanılabilir kota gerekir; yerel kayıt işlemleri internetsiz çalışır.

AI’ye en fazla 30 kritik parçanın kodu, adı, stok/eşik miktarı, veri zamanı ve yazılan soru gönderilir. Soruya kişisel veya gizli bilgi yazmayın. Hesap/şifre, müşteri iletişimi, satış geçmişi ve fiyatlar otomatik gönderilmez. Asistan öneri verir; stok değiştirmez, sipariş oluşturmaz. HTTP hataları, kota, zaman aşımı ve kullanıcı iptali ayrı ele alınır. Markdown işaretleri temizlenir ve satır sonları Windows biçimine çevrilir. Soru alanı yalnız kritik stokları kapsar; kritik parça yoksa API çağrılmaz.

29 Aralık 2026 saat 17:40’ta güncellenen anahtarla model erişimi HTTP 200 döndü; 1.1.1 uygulamasında gpt-6-luna ile tek canlı stok önerisi alındı. Sentetik veride stok 0 olan Fren Balatası, stok 2/eşik 5 olan Yağ Filtresi’nden önce önerildi. Yanıt düz metindir; Markdown başlığı/kalın işaretleri içermez. Anahtar veya kişisel iş verileri paylaşılmadı. [Güncel canlı yanıt görüntüsü](docs/screenshots/canli-ai-2026-12-29/01-canli-yanit.png) ve rapor bu denemeyle güncellendi. API erişimi her zaman geçerli anahtar, model erişimi, internet ve kullanılabilir kota gerektirir.

## Kaynak koddan çalıştırma

1. Windows’ta Visual Studio 2026, .NET 10 SDK / masaüstü geliştirme bileşenleri ve DevExpress WinForms 26.1 geliştirme erişimini kurun.
2. Depoyu klonlayın veya sürümün kaynak ZIP’ini açın.
3. `MTKGOS.sln` dosyasını açıp NuGet paketlerini yükleyin.
4. `MTKGOS.WinForms` projesini başlangıç projesi seçip F5 ile çalıştırın.

```sh
dotnet build MTKGOS.sln
dotnet run --project tests/MTKGOS.Domain.Scenarios
dotnet run --project tests/MTKGOS.Infrastructure.Scenarios
dotnet run --project tests/MTKGOS.WinForms.Scenarios
```

Son komut Windows gerektirir. Testler geçici, sentetik veritabanları kullanır; kişisel çalışma veritabanına yazmaz. AI HTTP testleri taklit yanıtlarla çalışır, gerçek API çağrısı/harcama oluşturmaz. Test sonuçları ve canlı AI kanıtı [teknik doğrulama kaydındadır](docs/15-ikinci-inceleme-ve-1.1.1.md).

## Kurulum paketini yeniden üretme

Windows PowerShell’de `scripts/Build-Setup.ps1 -Runtime win-x64` veya `-Runtime win-arm64` çalıştırılır. Betik self-contained / ReadyToRun yayın üretir ve Inno Setup 6 `ISCC.exe` ile paketler. Gerekirse derleyici yolu `-IsccPath` ile verilir. Ayrıntılar: [PDF ve kurulum](docs/12-pdf-ve-kurulum.md).

## Kapsam ve sınırlar

Yerel bilgisayarda eğitim amaçlı kullanılır. Kısmi iade, banka ödemesi, e-fatura, cari hesap, satın alma siparişi, merkezi sunucu, adminin hesap/şifre sıfırlama yönetimi ve otomatik yedekleme ekranı bulunmaz. Tedarikçi bağlantılı stok girişi bir satın alma sipariş sistemi değildir. Araç eşleşmeleri demo verisidir; üretici onaylı uyumluluk belgesi sayılmaz. Ana form modülleri partial dosyalarla ayrılır; hepsi bağımsız UserControl olarak yeniden yazılmamıştır.

DevExpress değerlendirme lisansı uyarıları korunmuştur. Deneme bildiriminin kapatılması gerekebilir. Geliştirme/dağıtım için uygun DevExpress lisans koşulları geçerlidir; bu depo lisans sağlamaz.

## Geliştirme ve yapay zekâ desteği beyanı

İlk ekran yerleşimlerini Visual Studio Designer ile oluşturdum ve uygulamanın temel akışlarını denedim. Gereksinim analizi, iş kuralları ve servis kodlarının hazırlanması, hesap/yetki ve alışveriş ekranları, testler, hata çözümü, sonraki görsel düzenlemeler ve rapor hazırlığında ChatGPT/Codex’ten kapsamlı destek aldım. Kodun tamamını tek başıma yazdığımı iddia etmiyorum. Değerlendirmede Claude’un incelemesinden de yararlandım. Kodun işleyişini öğrenmek ve sunumda açıklamak benim sorumluluğumdadır. Uygulama içindeki OpenAI stok asistanı bu geliştirme desteğinden ayrı bir özelliktir.

API anahtarları, gerçek parolalar, çalışan kullanıcı veritabanı ve DevExpress kişisel lisansı kaynak arşivine veya sürüm dosyalarına eklenmez. Proje TOFAŞ ile bağlantılı bir ürün değildir.
