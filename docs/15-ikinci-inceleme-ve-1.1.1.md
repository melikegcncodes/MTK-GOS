# İkinci inceleme ve 1.1.1 doğrulaması

29 Aralık 2026. 1.1.0 kodu, öğretmenin dönem projesi föyü/rapor şablonu ve Claude’un 94 puanlık incelemesi birlikte kontrol edildi. Bu dosya 1.1.0 kaydını değiştirmez; sonraki düzeltmeleri belgeler.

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

## Canlı AI sınırı

29 Aralık erişim kontrolünde bilgisayardaki anahtar ile OpenAI HTTP 401 döndürdü. Yeni sürümde canlı başarı yanıtı alınmış gibi gösterilmedi. Önceki 21 Aralık yanıtı raporda tarihi belirtilerek korunur. Ağsız 16 test sağlayıcının hata/yanıt sözleşmesini denetler; geçerli anahtar, model erişimi ve kotayla yapılacak canlı denemenin yerini tutmaz. Anahtar, HTTP yetkilendirme başlığı veya özel API cevap dosyaları depoya/teslime eklenmez.

## Teslim ve kalan sınırlar

Güncel kaynak sürümü 1.1.1’dir. ARM64/x64 self-contained ReadyToRun setup, kaynak ZIP, Word/PDF rapor ve örnek uygulama PDF’si aynı sürüm altında sunulur. ARM64 paketi kuruldu ve giriş ekranı açıldı; kurulu DLL, yayımlanan DLL ile eşleşti. Setup DB dosyasını değiştirmedi. İlk açılıştan sonra SQLite dosya özeti değiştiği için dokuz iş tablosundaki tüm satır/alanlar ayrı karşılaştırıldı ve korundukları doğrulandı. integrity_check=ok; foreign_key_check=0. Kurulum ekranları güncel rapora eklendi. Fiziksel x64 kabul denemesi yapılmadı. Dar pencere boyutunda araç uyumluluğu araç çubuğundaki sağ düğmeler taşabilir; farklı fiziksel ekran/DPI kabul denemesi gerekir. Büyük MainForm’u teslim öncesinde yeniden yazma riski alınmadı; partial dosyalar ayrı sınıf değildir ve bu sınırlama rapor 4.1’de korunur.

## Puanlamanın yorumu

Föyde sunum 10 puanla temel 100’e dahildir; yapay zekâ ayrıca +10’dur. Bu yüzden sunum yapılmadan kesin bir 100 üzerinden not verilemez. 1.1.0 için Claude’un yaklaşık 94/100 teknik değerlendirmesi makuldür. Hatalar düzeltildikten sonra yerel kaynak/teslim kalitesi yaklaşık 95–97/100 aralığındadır; bu oran hocanın rubrik notu değildir. Geçerli canlı AI gösterimi ve kodu açıklayabilme sunumda hâlâ belirleyicidir. Yeni canlı AI kanıtı eksikliği kapanmış sayılmaz.
