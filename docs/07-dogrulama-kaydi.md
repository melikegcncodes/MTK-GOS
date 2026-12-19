# Gerçek uygulama denemeleri ve ekran görüntüleri

## Parça kataloğu — 18 Aralık 2026

Öğrenci, Windows üzerinde parça ekleme/güncelleme/silme, uygulamayı yeniden açınca kalıcılık, arama, boş kod, yinelenen kod ve kategori doğrulaması denemelerinin çalıştığını sohbetten bildirdi. Aşağıdaki iki görüntü öğrenci tarafından sağlandı; oluşturulmuş tasarım görseli değildir. Görüntüler değiştirilmeden, açıklayıcı dosya adlarıyla kopyalandı.

### Katalog listesi

![Parça kataloğunda FLT-001 kaydı](screenshots/katalog-listesi.png)

Görüntüde FLT-001 / Yağ filtresi, Filtre kategorisi, 150,75 TL fiyat, stok 0 ve kritik eşik 5 görülür. Bu, gerçek uygulamanın liste ekranı için kullanılabilir. Tek ekran görüntüsü tek başına kapatıp açma veya silme davranışını kanıtlamaz; bu sonuçlar öğrencinin canlı deneme bildirimine dayanır.

### Yinelenen kod uyarısı

![Aynı parça koduyla yeni kayıt denemesi reddediliyor](screenshots/yinelenen-kod-uyarisi.png)

Görüntü, mevcut FLT-001 koduyla yeni kayıt ekleme denemesinde anlamlı uyarı gösterildiğini belgelemek için uygundur. Uyarı penceresi açıkken arkadaki alanların soluk görünmesi normaldir.

## Stok hareketleri — 18 Aralık 2026

Öğrenci stok görevlerini tamamladığını bildirdi. Gerçek görüntülerde katalogdaki stok 7 ve mevcut 7 iken 8 çıkış isteğinin reddedilmesi görülür. 10 giriş / 3 çıkışın bütün adımları tek bir görüntüden çıkarılamaz; kalan stok ve uyarı doğrudan gözlenebilir.

![Genel bakışın stok denemesi sonrası hali](screenshots/stok-genel-bakis.png)

![Katalogda stok 7](screenshots/stok-7-katalog.png)

![Mevcut 7 iken 8 çıkış reddediliyor](screenshots/stok-yetersiz-cikis.png)

## Müşteri/tedarikçi ve çok satırlı satış — 20 Aralık 2026

Öğrencinin Windows uygulamasından çektiği görüntüler, masaüstündeki `MTK-GOS - Ekran Görüntüleri` arşivinden değiştirilmeden kopyalandı; kaynak ve kopya SHA-256 değerleri eşleşti. Bunlar tasarım maketi veya üretilmiş test görseli değildir.

### Kart listeleri

![M001 / Demo Müşteri kaydı](screenshots/satis-ve-kayitlar/01-musteri-listesi.png)

![T001 / Demo Tedarikçi kaydı](screenshots/satis-ve-kayitlar/02-tedarikci-listesi.png)

Müşteri görüntüsünde `demo@example.test` Telefon alanına yazılmış, E-posta alanı boştur. Bu deneme verisi sonraki düzenlemede e-posta alanına taşınmalıdır: Müşteriler → M001 satırı → sağdaki Telefon'u boşalt → E-posta'ya `demo@example.test` yaz → Güncelle. Mevcut görüntü e-posta doğrulamasının geçtiğini göstermez. Listeler ekleme ve görüntülemeyi gösterir; bütün CRUD/yeniden açma sonuçları öğrencinin bildirimine dayanır.

### İki satırlı sepet

![DEMO-A: 3 × 100; DEMO-B: 2 × 50; toplam 400 TL](screenshots/satis-ve-kayitlar/03-iki-satirli-sepet-400-tl.png)

Görüntüde iki farklı parça, satır toplamları 300 ve 100 TL, genel toplam 400 TL görülür. Bu görüntü sepet hesabını belgeler; satış tamamlanması aşağıdaki ayrı görüntüdedir.

### Tamamlanan satışın detayı

![Kaydedilmiş satışın iki satırı ve 400 TL toplamı](screenshots/satis-ve-kayitlar/04-tamamlanan-satis-detayi.png)

`S-20261219205336310-EAE25B` satışında Demo Müşteri, DEMO-A için 3 × 100, DEMO-B için 2 × 50 ve toplam 400 TL görünür. Uygulamanın gösterdiği işlem zamanı 19.12.2026 23:53:36, görüntünün alınma zamanı 20 Aralık 00:33'tür.

### Son kayıt sırasında yetersiz stok

![DEMO-B mevcut 0 iken 1 adetlik istek reddediliyor](screenshots/satis-ve-kayitlar/05-yetersiz-stok-uyarisi.png)

Gerçek uyarı: “DEMO-B: Yetersiz stok. Mevcut: 0, istenen: 1.” Arkada iki satırlı 170 TL'lik yeni deneme sepeti ve geçmişteki 400 TL satış görünür. Görüntü son kayıt sırasında anlamlı uyarı gösterildiğini kanıtlar; DB'nin bütün alanlarında kısmi değişiklik olmadığını tek başına kanıtlamaz. Bu özellik otomatik SQLite transaction senaryolarıyla ayrıca doğrulandı.

3. günün temel müşteri/tedarikçi ve satış akışı, öğrencinin denemeleri ve bu kanıtlarla tamamlandı. Yanlış alandaki e-posta deneme verisi düzeltilecektir. Yeni araç uyumluluğu için henüz canlı Windows ekran görüntüsü yoktur.

## 4. gün kod doğrulaması

- Alan modeli: 9/9 senaryo geçti.
- Gerçek geçici SQLite: 40/40 senaryo geçti; önceki 26 senaryo da korunuyor.
- Yeni kapsam: araç CRUD ve harf/boşlukla yinelenen model; çoktan çoğa ilişki; ilk/son yıl dahil filtre; çakışan aralık; eski sürümle güncelleme; silme/FK koruması; doğrudan DB yazımında trigger; eşzamanlı oluşturma.
- Önceki `ContactsAndSales` şemasından yeni migration'a geçişte müşteri, 400 TL satış, 7/3 stoklar ve dört hareket korunarak araç/ilişki eklendi.
- `dotnet ef migrations has-pending-model-changes`: model ile migration arasında bekleyen fark yok.
- Mac üzerinde Windows hedefli WinForms derlemesi: 0 hata, iki DevExpress değerlendirme/lisans uyarısı.

Bu testler öğrencinin çalışan SQLite dosyası yerine geçici dosyalarda yapıldı. Yeni Designer ekranının kabul denemeleri [4. gün rehberinde](09-dorduncu-gun-arac-uyumlulugu.md); henüz geçmiş sayılmıyor. Canlı AI, rapor ve teslim kontrolü de bekliyor.
