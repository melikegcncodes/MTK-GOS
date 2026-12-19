# Kodları anlama ve teslim hazırlığı

## İlk kod dosyaları nereye yerleşecek?

`src/MTKGOS.Domain` bir Class Library projesidir; form değildir. Entity.cs temel kimliği, Part.cs parça bilgisi ve stok kurallarını, StockMovement.cs hareket geçmişinin tek kaydını tanımlar. Exceptions/BusinessRuleException.cs kullanıcıya gösterilebilecek iş kuralı ihlalini temsil eder. Solution'a eklenmişlerdir; aynı kodu form içine tekrar yapıştırma.

`tests/MTKGOS.Domain.Scenarios` arayüz gerektirmeyen doğrulama programıdır. Gerçek veritabanı testinin veya Windows UI demosunun yerine geçmez. Parça kodu, fiyat ve stok kurallarını sınar.

## İlk aşamada açıklayabilmen gerekenler

| Kavram | Örnek | Nasıl açıklarsın? |
| --- | --- | --- |
| Sınıf/nesne | Part ve new Part(...) | Parçanın ortak özelliklerini sınıf, tek parçayı nesne temsil eder |
| Kapsülleme | StockQuantity private set | Stok doğrudan değişmez; kurallı metotlardan geçer |
| Soyut sınıf ve kalıtım | Entity → Part, StockMovement | Ortak kimlik temel sınıfta bulunur; Entity tek başına oluşturulmaz |
| Koleksiyon/generic | IReadOnlyList<StockMovement> | Hareketlerin türü bellidir; dışarıdan listeye müdahale engellenir |
| İstisna | BusinessRuleException | Yetersiz stok veya çakışan yıl işlemi durdurur; UI anlamlı mesaj gösterir |
| Interface/çok biçimlilik | IPartCatalog, IStockService, ICompatibilityService | Form interface üzerinden çağırır; EF uygulaması somut veri erişimini yapar |
| Soyut sınıf/kalıtım | BusinessContact → Customer/Supplier | Ortak kod/ad/telefon/e-posta ve doğrulamalar temel sınıftadır; Customer/Supplier bu davranışı miras alır |
| Çoktan çoğa ilişki | PartVehicleCompatibility | Parça ve aracı motor/yıl ayrıntısıyla bağlar; bir ilişkiyi silmek kartları silmez |
| Katmanlar | Domain/Application/Infrastructure/WinForms | İş kuralı form görünümünden ve veritabanından ayrılır |

Interface'ler ve EF uygulamaları kullanımdadır; AI model sağlayıcısı henüz uygulanmadı. Her adımda belge gerçek kod durumuyla güncellenir. EF için parametresiz private constructor ve private setter, ORM'nin veriyi yüklemesine olanak tanır; kullanıcı kodu açık constructor/metotlarla kurallara uyar. DB foreign key, benzersizlik, CHECK, transaction ve uyumluluk çakışma trigger'larıyla ayrıca korunur.

## Raporun zorunlu başlıkları

1. Kapak: ad soyad, öğrenci numarası, proje adı.
2. Özet ve amaç.
3. Kullanılan teknolojiler: Visual Studio, DevExpress, veritabanı, AI.
4. Veritabanı tabloları, ilişkiler ve ER şeması.
5. Sınıflar/mimari ve hangi OOP kavramının nerede kullanıldığı.
6. Gerçek ekran görüntüleriyle uygulama tanıtımı.
7. Karşılaşılan gerçek zorluklar ve çözümleri.
8. Sonuç, GitHub bağlantısı ve kaynaklar.

Geliştirmede kullanılan kod yardımını ve uygulama içi AI özelliğini ayrı ayrı açıkla. Hazır raporda yapılmamış test veya özellik varmış gibi yazma.

## Önerilen canlı demo (hocanın süre sınırı verilmemiştir)

1. Ana ekranı ve mimariyi kısa tanıt.
2. Yeni bir parça ekle; kategori/araç uyumluluğunu göster.
3. Hatalı fiyat veya boş kodla doğrulamayı göster.
4. Stoğa 10 adet al, 3 adet sat; stokta 7 kaldığını göster.
5. 8 adet satmayı dene; satışın ve stoğun değişmediğini göster.
6. Uygulamayı yeniden aç; kayıtların korunduğunu göster.
7. Kritik stok listesinden canlı AI önerisi al; modelin sadece öneri verdiğini açıkla.
8. GitHub geçmişini, ER şemasını ve bir kapsülleme örneğini göster.

Hazırlık soruları: Neden SQLite? Stok setter'ı neden private? Foreign key ne sağlar? Transaction neden gerekir? AI yanılırsa ne olur? Anahtar nerede saklanır? Formdan doğrudan SQL yazmak neden tercih edilmedi? Bunlar uyguladığımız adımlarla birlikte açıklanacak.

## Son kontrol

- Konu seçimi en fazla üç kişi sınırına uyuyor mu?
- DevExpress trial teslim ve sunum gününde kullanılabilir mi?
- Öğretmen özel depoya erişebiliyor mu?
- Temiz Windows ortamında kurulum adımları denenmiş mi?
- Repo, commit geçmişi, rapor ve demo aynı özellikleri anlatıyor mu?
- Canlı AI bağlantısı çalışıyor mu, bağlantı hatası anlaşılır mı?
- Kişisel veri ve gizli anahtarlar depodan uzak tutulmuş mu?
