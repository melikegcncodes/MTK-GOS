# 1.1.1 teknik doğrulama kaydı

29 Aralık 2026. Bu belge 1.1.1 sürümündeki teknik düzeltmeleri, test sonuçlarını, kurulum ve canlı AI kanıtlarını kaydeder. Önceki sürümün doğrulama kaydı ayrı belgede korunur.

## Doğrulanan ve giderilen bulgular

- **Türkçe kategori adları:** SQLite `upper()` ile .NET kültür dönüşümünün farklılığı yeniden üretildi. Filtre/filtre ve Ateşleme/ateşleme artık sabit `tr-TR` karşılaştırmasıyla aynı sayılır. Kontrol ve yazma Serializable SQLite transaction içinde yapılır. Yeniden adlandırma ve eşzamanlı ekleme de kapsanır. Mevcut yinelenmiş iş kayıtları otomatik birleştirilmez; şema değiştirilmez.
- **Kayıt sonucu ve liste yenilemesi:** İncelemede ayrıca satın alma/satış/iptal tamamlandıktan sonra liste okuma hatasının başarıyı gölgelemesi bulundu. Artık kaydedilmiş işlem, numarası ve ayrı yenileme uyarısıyla bildirilir. Satın alma onayından vazgeçilirse sepet korunur ve bekleme yazısı temizlenir.
- **Stok durumları:** Renk yalnız Durum hücresine uygulanır. Seçim ve PDF çıktısında korunur. Açık temada açık kırmızı/sarı/yeşil; koyu temalarda okunur koyu tonlar kullanılır. Durum metni renge alternatif bilgi sağlar.
- **Araç çubuğu:** Kategoriler ve Satışı İptal Et düğmeleri Yenile ile aynı boyut/hizaya getirilir. İptal düğmesinin ayrıntısı ipucundadır.
- **AI kapsamı:** Soru ipucu açıkça kritik stokları belirtir. En fazla 30 kritik parça ve kısa soru gönderilir; tüm stokları bildiği iddia edilmez.
- **Belgeler:** Gereksinim belgesindeki geliştirme desteği ifadesi README/rapordaki dürüst beyanla eşleştirildi. Araç uyumluluğu, müşteri, tedarikçi, satış ve hesap ekranları güncellendi. Sınıf diyagramına CancelAsync ve alt tür ValidateOperation davranışları; kullanım durumuna gerekçeli satış iptali eklendi. Giriş görüntülerinden biri kullanıcı adı girilmiş hâli gösterir.
- **Git geçmişi:** Eski tek büyük commit parçalanmadı ve geçmiş yeniden yazılmadı. Bu düzeltmeler ayrı, anlamlı commit’lerle sunulur.

## Test ve kanıtlar

| Kontrol | Önce | Sonra |
|---|---:|---:|
| Alan modeli | 9/9 | 9/9 |
| Gerçek geçici SQLite | Yeni testlerle 66/69 | 69/69 |
| Taklit HTTP ile AI | 16/16 | 16/16 |
| Windows UI/PDF | Satış geri bildirim testleriyle 21/23 | 24/24 |
| Güncel teslim ekranları/PDF | — | 4/4 |

Yeni SQLite testleri Türkçe/İngilizce geçerli kültür, kategori yeniden adlandırma ve iki eşzamanlı yazmayı içerir. İki yeni satış UI testi kayıt sonrası zorlanmış okuma hatasını ve onaydan vazgeçmeyi sınar. Ek görsel test, üç temada üç stok durumunu seçip gerçek Windows pencere görüntüsündeki hücre pikselini beklenen renkle karşılaştırır; düğmeleri farklı ölçeklerde denetler. PDF’ler ayrıca açılarak kontrol edilir. Testler kişisel DB yerine sentetik geçici DB kullanır.

## Canlı AI doğrulaması — 29 Aralık 2026, 17:40

İlk kontroldeki HTTP 401 erişim hatası yeni API anahtarıyla giderildi. Model erişimi HTTP 200 döndü; 29.12.2026 17:40:56’da 1.1.1 uygulamasındaki Öneri Al işlemi gpt-6-luna ile gerçek yanıt üretti. Tek canlı istekte yalnız sentetik stoklar kullanıldı: Fren Balatası stok 0/eşik 3, Yağ Filtresi stok 2/eşik 5. Yanıt tükenen parçayı önceledi; düz metin ve satır sonları doğrulandı. Canlı kanıt çalıştırmasındaki dört ekran/PDF kontrolü de 4/4 geçti.

[Güncel canlı yanıt](screenshots/canli-ai-2026-12-29/01-canli-yanit.png) rapora eklendi; boş AI ekranı ve eski 21 Aralık yanıtı yerine tek güncel görüntü kullanıldı. Ağsız 16 HTTP testi bu canlı denemeden ayrıdır; taklit testler gerçek API çağrısı/harcama oluşturmaz. Canlı deneme API kullanımıdır. Anahtar, yetkilendirme başlığı veya kişisel iş verileri depoya/teslime eklenmedi. Gelecekteki erişim anahtar/model/kota ve ağ durumuna bağlıdır.

## Teslim ve kalan sınırlar

Güncel kaynak sürümü 1.1.1’dir. ARM64/x64 self-contained ReadyToRun setup, kaynak ZIP, Word/PDF rapor ve örnek uygulama PDF’si aynı sürüm altında sunulur. ARM64 paketi kuruldu ve giriş ekranı açıldı; kurulu DLL, yayımlanan DLL ile eşleşti. Setup DB dosyasını değiştirmedi. İlk açılıştan sonra SQLite dosya özeti değiştiği için dokuz iş tablosundaki tüm satır/alanlar ayrı karşılaştırıldı ve korundukları doğrulandı. integrity_check=ok; foreign_key_check=0. Kurulum ekranları güncel rapora eklendi. Fiziksel x64 kabul denemesi yapılmadı. Dar pencere boyutunda araç uyumluluğu araç çubuğundaki sağ düğmeler taşabilir; farklı fiziksel ekran/DPI kabul denemesi gerekir. Büyük MainForm’u teslim öncesinde yeniden yazma riski alınmadı; partial dosyalar ayrı sınıf değildir ve bu sınırlama rapor 4.1’de korunur.

## Rapor revizyonu

29 Aralık 17:40 canlı denemesinden sonra yalnız belgeler ve kanıt görseli güncellendi; uygulama kaynakları ve kurulum sürümü 1.1.1 olarak kaldı. Güncel rapor/README main dalındadır. v1.1.1 etiketi ve ilk teslim release dosyaları tarihsel kayıt olarak korunur. Raporun bütün ana başlıkları, teknolojiler için 1.4 sırası ve öğretmen şablonu korunur.
