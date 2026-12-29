# Gerçek uygulama denemeleri ve ekran görüntüleri

## Parça kataloğu — 18 Aralık 2026

Windows’ta parça eklemeyi, aramayı, güncellemeyi ve silmeyi denedim. Uygulamayı kapatıp yeniden açtığımda kayıtların korunduğunu gördüm. Boş kod, yinelenen kod ve eksik kategori için verilen uyarıları kontrol ettim. Aşağıya uygulamadan aldığım iki ekran görüntüsünü ekledim.

### Katalog listesi

![Parça kataloğunda FLT-001 kaydı](screenshots/katalog-listesi.png)

Katalogda `FLT-001` kodlu Yağ filtresini Filtre kategorisine ekledim. Bu görüntüyü aldığımda fiyat 150,75 TL, stok 0 ve kritik stok eşiği 5’ti.

### Yinelenen kod uyarısı

![Aynı parça koduyla yeni kayıt denemesi reddediliyor](screenshots/yinelenen-kod-uyarisi.png)

Aynı `FLT-001` koduyla ikinci bir parça eklemeyi denedim. Uygulama uyarı verdi ve kaydı reddetti.

## Stok hareketleri — 18 Aralık 2026

10 adet stok girişi ve 3 adet çıkış yaptım. Katalogda 7 adet kaldığını gördüm. Ardından 8 adet çıkış yapmayı denediğimde uygulama yetersiz stok uyarısı verdi.

![Genel bakışın stok denemesi sonrası hali](screenshots/stok-genel-bakis.png)

![Katalogda stok 7](screenshots/stok-7-katalog.png)

![Mevcut 7 iken 8 çıkış reddediliyor](screenshots/stok-yetersiz-cikis.png)

## Müşteri/tedarikçi ve çok satırlı satış — 20 Aralık 2026

Windows uygulamasından aldığım beş ekran görüntüsünü değiştirmeden depoya ekledim. Kopyaların SHA-256 değerleri arşivdeki dosyalarla eşleşti.

### Kart listeleri

![M001 / Demo Müşteri kaydı](screenshots/satis-ve-kayitlar/01-musteri-listesi.png)

![T001 / Demo Tedarikçi kaydı](screenshots/satis-ve-kayitlar/02-tedarikci-listesi.png)

Müşteri ve tedarikçi kartlarını ekledim, güncelledim ve silme işlemini denedim. Uygulamayı yeniden açtığımda kayıtları kontrol ettim. İlk görüntüde `demo@example.test` adresini yanlışlıkla Telefon alanına yazdığım için bu görüntü e-posta doğrulamasını göstermiyor.

### İki satırlı sepet

![DEMO-A: 3 × 100; DEMO-B: 2 × 50; toplam 400 TL](screenshots/satis-ve-kayitlar/03-iki-satirli-sepet-400-tl.png)

Görüntüde iki farklı parça, satır toplamları 300 ve 100 TL, genel toplam 400 TL görülür. Bu görüntü sepet hesabını belgeler; satış tamamlanması aşağıdaki ayrı görüntüdedir.

### Tamamlanan satışın detayı

![Kaydedilmiş satışın iki satırı ve 400 TL toplamı](screenshots/satis-ve-kayitlar/04-tamamlanan-satis-detayi.png)

`S-20261219205336310-EAE25B` satışında Demo Müşteri, DEMO-A için 3 × 100, DEMO-B için 2 × 50 ve toplam 400 TL görünür. Uygulamanın gösterdiği işlem zamanı 19.12.2026 23:53:36, görüntünün alınma zamanı 20 Aralık 00:33'tür.

### Son kayıt sırasında yetersiz stok

![DEMO-B mevcut 0 iken 1 adetlik istek reddediliyor](screenshots/satis-ve-kayitlar/05-yetersiz-stok-uyarisi.png)

Gerçek uyarı: “DEMO-B: Yetersiz stok. Mevcut: 0, istenen: 1.” Arkada iki satırlı 170 TL'lik yeni deneme sepeti ve geçmişteki 400 TL satış görünür. Görüntü son kayıt sırasında anlamlı uyarı gösterildiğini kanıtlar; DB'nin bütün alanlarında kısmi değişiklik olmadığını tek başına kanıtlamaz. Bu özellik otomatik SQLite transaction senaryolarıyla ayrıca doğrulandı.

Bu denemede müşteri ve tedarikçi kartlarını, iki parçalı satışı ve stok yetersiz kaldığında verilen uyarıyı kontrol ettim.

## Araç uyumluluğu kod doğrulaması

- Alan modeli: 9/9 senaryo geçti.
- Gerçek geçici SQLite: 40/40 senaryo geçti; önceki 26 senaryo da korunuyor.
- Yeni kapsam: araç CRUD ve harf/boşlukla yinelenen model; çoktan çoğa ilişki; ilk/son yıl dahil filtre; çakışan aralık; eski sürümle güncelleme; silme/FK koruması; doğrudan DB yazımında trigger; eşzamanlı oluşturma.
- Önceki `ContactsAndSales` şemasından yeni migration'a geçişte müşteri, 400 TL satış, 7/3 stoklar ve dört hareket korunarak araç/ilişki eklendi.
- `dotnet ef migrations has-pending-model-changes`: model ile migration arasında bekleyen fark yok.
- Mac üzerinde Windows hedefli WinForms derlemesi: 0 hata, iki DevExpress değerlendirme/lisans uyarısı.

Bu testleri geçici SQLite dosyalarında çalıştırdım. Araç uyumluluğu için kullandığım senaryoları [teknik belgede](09-dorduncu-gun-arac-uyumlulugu.md) açıkladım. Güncel [Araç Uyumluluğu ekranını](screenshots/son-surum/10-arac-uyumlulugu.png) rapora Şekil 10 olarak ekledim.


## Araç uyumluluğu tasarım ve kayıt incelemesi — 21 Aralık 2026

`33c5f97` tasarım sürümündeki 21 zorunlu kontrolün türü/adı, tek ebeveyne bağlı olması, 7 panelin hiyerarşisi, ölçüleri, Dock sırası ve iki GridView doğrulandı. Derleme 0 hata ve iki DevExpress değerlendirme/lisans uyarısıyla tamamlandı. Alan modeli 9/9, SQLite 40/40 senaryo yeniden geçti.

Çalışan Windows SQLite dosyasının inceleme kopyasında `integrity_check=ok`, foreign key hatası 0 bulundu. Kaynak DB'deki deneme verileri değiştirilmedi. Kayıt sayıları: 3 parça, 2 müşteri/tedarikçi kartı, 1 satış, 2 satış satırı, 10 stok hareketi, 3 araç ve 3 uyumluluk. VehicleCompatibility migration'ı uygulanmıştı.

| Parça | Araç | Motor | Yıllar |
|---|---|---|---|
| DEMO-A | DEMO / Araç-A | Demo 1.6 | 2015–2020 |
| DEMO-B | DEMO / Araç-B | Demo 1.6 | 2015–2020 |
| FLT-001 | DEMO / Geçici Araç | Demo 1.6 | 2015–2020 |

Bu kayıtlar kalıcı eşleştirmeyi gösterir. Mevcut örnek veri, bir parçanın iki araca ve bir aracın iki parçaya bağlanmasını henüz aynı anda göstermez. Geçici Araç ilişkisiz değildir; FLT-001 bağı nedeniyle silme koruması beklenir. Güncelleme/silme/filtre/çakışma gibi bütün canlı UI adımları bu incelemede gözlenmedi; yeni uyumluluk görüntüsü arşivde bulunmadı. M001 için Telefon içinde @ bulunmuyor ve E-posta dolu; önceki alan karışıklığı düzelmiş.

## AI hazırlık doğrulaması — 21 Aralık 2026

IStockAdvisor, veri anlık görüntüsü, OpenAiStockAdvisor ve MainForm.AI bağlantıları eklendi. 15/15 ağsız HTTP senaryosu geçti: veri kapsamı, çok parçalı metin yanıtı, boş veri/anahtar, HTTP 400/401/403/404/429/500, bağlantı, bozuk/boş/kısmi yanıt, zaman aşımı ve iptal. 21 Aralık’taki bu testlerde gerçek API isteği göndermedim. WinForms kodu hatasız derlendi. Canlı denemeyi 29 Aralık’ta yaptım.


## Son tema kapsamı ve gerçek görüntüler 22 Aralık 2026

Tema seçeneklerini Açık, Koyu ve Mavi ile sınırladım. Bu aşamada ad, logo, serbest renk seçimi ve Excel/PDF dışa aktarma seçeneklerini kaldırdım. `16cd84b` tema düzeltmesi Windows projesine aktarıldı. Ayrı yerel klondan derleme 0 hata; 9/9 alan modeli, 40/40 SQLite, 15/15 ağsız AI HTTP ve 7/7 Windows tema kontrolü başarılıdır. Yeni kontroller eski tercih dosyasına uyumu, bozuk/aşırı büyük JSON'u, yazma kilidini ve farklı ölçeklerde düğmenin başlık sınırları içinde kalmasını kapsar. Bu testlerde çalışma veritabanımı değiştirmedim.

Mavi temayı seçip Genel Bakış ve Parça Kataloğu ekranlarının görüntülerini aldım. Depoya eklediğim iki dosyanın SHA-256 değerleri arşivdeki asıllarıyla eşleşti.

![Mavi temada Genel Bakış](screenshots/tema/genel-bakis-mavi.png)

Dört kartta toplam 3 parça, 1 kritik parça, bugünkü satış 0 TL ve bugünkü hareket 0 görünür. Kartlar zeminden ayrılır. Sağ üstte yalnız Tema düğmesi vardır ve yazısı tam görünür.

![Mavi temada Parça Kataloğu](screenshots/tema/parca-katalogu-mavi.png)

DEMO-A stok 7/eşik 10 ile kritik; DEMO-B 5/2 ve FLT-001 7/5 ile kritik değildir. Bu görüntüler yeni tema görünümünü belgeler; bütün iş akışlarının yeniden canlı denenmesi anlamına gelmez. Yeni resimler raporun güncel sürümüne eklenmiştir.

## PDF raporu ve kurulum doğrulaması - 22 Aralık 2026

Rapor şablonundaki PDF ve setup koşulları için `PdfReportExporter`, ortak PDF düğmesi ve `installer/MTKGOS.iss` eklendi. Bu ekleme önceki Excel/PDF kapsamının kaldırılmasından sonraki ayrı çalışmadır; Excel, ad/logo ve serbest renk özelliği eklenmedi.

Alan modeli 9/9, geçici SQLite 40/40, ağsız AI HTTP 15/15 ve Windows tema/PDF 8/8 senaryo geçti. PDF senaryosu geçerli filtreyi, boş tablonun reddini ve kilitli hedef dosyasının korunmasını doğruladı. Gerçek katalog tablosundan 3 kayıtlı PDF oluşturulup metni ve görünümü incelendi; DevExpress değerlendirme yazısı korunuyor.

Windows x64 self-contained yayın ve Inno Setup 6.7.4 kurulumu tamamlandı. Windows 11 ARM64 üzerinde x64 emülasyonuyla kurulum çıkış kodu 0; kurulu DLL ile yayın DLL'sinin SHA-256 değerleri eşleşti ve kurulu uygulama açıldı. Kurulum adımları ile gerçek tema penceresi ve modül görüntüleri yazılı raporda yer alıyor. Fiziksel x64 ve farklı Windows sürümleri denenmiş sayılmaz. Değerlendirme lisansı uyarısı devam ediyor; lisanslı dağıtım hakkı verilmiş değildir.

## 29 Aralık 2026 — 1.1.0 teslimi

Kategori CRUD, tedarikçili stok girişi, sürüm denetimi, tam satış iptali ve AI soru alanı eklendi. Sonuçlar: alan modeli 9/9, gerçek geçici SQLite 66/66, ağsız AI HTTP 16/16, Windows UI/PDF 21/21. İki mimari setup üretildi; ARM64 gerçek kurulumu ve mevcut iş kayıtlarının korunması doğrulandı. Güncel kapsam, kanıtlar ve sınırlar [son sürüm kaydındadır](14-son-surum-ve-dogrulama.md).

## 29 Aralık 2026 — 1.1.1 ikinci inceleme

Türkçe kategori karşılaştırması için önce üç yeni test başarısız oldu (66/69); düzeltmeden sonra SQLite 69/69, AI taklit HTTP 16/16, alan modeli 9/9 geçti. Kayıt sonrası okuma hatası ve onaydan vazgeçme iki Windows regresyon testiyle doğrulandı. Son Windows UI/PDF sonucu 24/24, güncel teslim ekranları 4/4’tür. Üç temada seçili Durum hücreleri gerçek pencere pikselleriyle denetlendi. İlk erişim denemesinde canlı yanıt alamadım. Aynı gün saat 17.40’ta yaptığım başarılı denemeyi aşağıda belgeledim. Ayrıntı: [ikinci inceleme kaydı](15-ikinci-inceleme-ve-1.1.1.md).


## 29 Aralık 2026, 17:40 — canlı AI bağlantısı doğrulandı

1.1.1 sürümünde örnek stok verileriyle **Öneri Al** düğmesini denedim. Model erişim kontrolü HTTP 200 döndü. Tek bir canlı istekle gpt-6-luna’dan 667 karakterlik Türkçe bir yanıt aldım. Kişisel iş verisi göndermedim. Canlı yanıt tükenen Fren Balatası’nı, kritik Yağ Filtresi’nden önceledi. Aynı denemede dört ekran ve PDF kontrolü de geçti. Rapor ve README’ye [canlı yanıtın ekran görüntüsünü](screenshots/canli-ai-2026-12-29/01-canli-yanit.png) ekledim. Anahtar, yetkilendirme başlığı ve özel API cevap dosyaları depoya eklenmedi. Bu belge güncellemesi için tekrar canlı istek gönderilmedi.
