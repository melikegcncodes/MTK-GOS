# Sınıf yapısı, OOP ve rapor kapsamı

## Alan modeli dosyaları

`src/MTKGOS.Domain` bir Class Library projesidir; form değildir. Entity.cs temel kimliği, Part.cs parça bilgisi ve stok kurallarını, StockMovement.cs hareket geçmişinin tek kaydını tanımlar. Exceptions/BusinessRuleException.cs kullanıcıya gösterilebilecek iş kuralı ihlalini temsil eder. Solution'a eklenmişlerdir.

`tests/MTKGOS.Domain.Scenarios` arayüz gerektirmeyen doğrulama programıdır. Gerçek veritabanı testinin veya Windows UI demosunun yerine geçmez. Parça kodu, fiyat ve stok kurallarını sınar.

## OOP kavramları

| Kavram | Örnek | Açıklama |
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

Interface'ler ve EF uygulamaları kullanımdadır. IStockAdvisor ve HttpClient kullanan OpenAiStockAdvisor uygulanmıştır; öğrencinin sağladığı canlı yanıt ve bağlantı hatası ekranları raporda yer alır. AI önerisi stok yazmaz ve müşteri iletişim bilgisi göndermez. Her adımda belge gerçek kod durumuyla güncellenir. EF için parametresiz private constructor ve private setter, ORM'nin veriyi yüklemesine olanak tanır; kullanıcı kodu açık constructor/metotlarla kurallara uyar. DB foreign key, benzersizlik, CHECK, transaction ve uyumluluk çakışma trigger'larıyla ayrıca korunur.

## Raporun zorunlu başlıkları

1. Kapak: ad soyad, öğrenci numarası, proje adı.
2. Özet ve amaç.
3. Kullanılan teknolojiler: Visual Studio, DevExpress, veritabanı, AI.
4. Veritabanı tabloları, ilişkiler ve ER şeması.
5. Sınıflar/mimari ve hangi OOP kavramının nerede kullanıldığı.
6. Gerçek ekran görüntüleriyle uygulama tanıtımı.
7. Karşılaşılan gerçek zorluklar ve çözümleri.
8. Sonuç, GitHub bağlantısı ve kaynaklar.

Föy, geliştirmedeki kod yardımının ve uygulama içi AI özelliğinin raporda belirtilmesini gerektirir. Raporun özellik ve test bilgileri uygulamanın doğrulanmış durumuyla tutarlı olmalıdır.
