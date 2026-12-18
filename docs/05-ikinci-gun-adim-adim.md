# İkinci gün: parça kataloğu ve kalıcı kayıt

Bu rehberi sırayla uygula. Bir kontrol noktasında hata varsa sonraki bölüme geçme; hata metnini veya ilgili ekranı paylaş. Yeni projeler ve iş kodları hazırlandı; sen mevcut MainForm üzerinde kontrolleri yerleştireceksin. Kodları yeniden yazman veya .Designer.cs içine yapıştırman gerekmiyor.

## Bugünün bitirme ölçütü

Bir parçayı ekleyebilecek, listede bulabilecek, adını/fiyatını/kategorisini güncelleyebilecek ve kullanılmamış bir deneme kaydını silebileceksin. Uygulamayı kapatıp açınca kayıt korunacak. Genel Bakış ve Parça Kataloğu düğmeleri iki görünüm arasında geçiş yapacak. Diğer menüler sonraki modüller içindir; henüz açılmaları beklenmez.

Bugün tam satış sistemi veya AI bağlantısı tamamlanmış sayılmaz. Araç uyumluluğu ve kategori yönetimi için ayrı ekranlar sonraki adımdır; bu bölümde kategori tablosu ve başlangıç kategorileri vardır. Önce bir CRUD akışını eksiksiz çalıştıracağız.

## A. Windows'taki çalışmanı koru ve yeni kodu al

1. Çalışan beyaz uygulama penceresini X ile kapat. Visual Studio açık kalsın.
2. Visual Studio'da Ctrl+Shift+S ile bütün dosyaları kaydet.
3. Sağdaki Git Changes sekmesine tıkla. Changes altında dosya varsa, bu gece yaptığın kartlar henüz commit edilmemiş demektir. Mesaj alanına `feat: ana ekrana menu ve ozet kartlarini ekle` yazıp Commit All yap. Liste boşsa tekrar commit oluşturman gerekmez.
4. Önce üst menüden Git → Fetch seç. Fetch, uzaktaki yeni commit'leri öğrenir; dosyalarını birleştirmez. Bu paket main dalına gönderildiği için yerelde ve uzakta ayrı yeni commit olabilir.
5. Ardından Git → Pull seç. Yerel commit'in ile yeni kod farklı dosyalardaysa Git bunları birleştirir. Bir merge mesajı sorarsa varsayılan mesajı koruyabilirsin. Conflict/çakışma bildirirse burada dur; Accept All/Overwrite/Reset seçme, ekran görüntüsünü paylaş. Özellikle MainForm.cs üzerinde daha önce yanlışlıkla eklenen olaylar varsa birleştirmeyi birlikte çözeriz.
6. Çözümün dışarıdan değiştiğini söyleyen pencere çıkarsa Reload/Reload All seç. Paketlerin yüklenmesini bekle.
7. Git Changes üstündeki Push ile yerel commit'lerini ve varsa birleştirme commit'ini GitHub'a gönder.
8. Solution Explorer'da toplam altı proje görünmeli: Domain, Application, Infrastructure, WinForms, Domain.Scenarios ve Infrastructure.Scenarios. Solution klasörlerinin altındaki okları açarak görebilirsin.
9. MTKGOS.WinForms'a sağ tık → Set as Startup Project. Build → Build Solution seç.

Neden önce commit? GitHub'dan kod alırken kendi tasarım değişikliklerinin ayrı bir kayıt olarak korunmasını sağlar. Neden Pull sonra Push? Yeni kodları kendi ilerlemenle birleştirmeden eski dalı uzaktaki dalın üzerine gönderemezsin.

**Kontrol noktası A:** Derleme hatası olmamalı. Bu aşamada Parça Kataloğu düğmesi eksik kontrol adlarını söyleyebilir; henüz ekranı tasarlamadığın için bu beklenir. Ana ekranı tekrar oluşturma veya yeni bir WinForms projesi ekleme.

### Kodlar nerede?

| Dosya | Görevi | Senin yapacağın |
| --- | --- | --- |
| src/MTKGOS.Domain/Entities/Part.cs | Parça bilgileri, fiyat ve stok kuralları | Oku; forma kopyalama |
| src/MTKGOS.Domain/Entities/Category.cs | Parçanın sınıflandırıldığı kategori | Oku |
| src/MTKGOS.Application/Catalog/IPartCatalog.cs | Arayüzün isteyebileceği işlemler ve veri taşıma tipleri | Interface örneğini incele |
| src/MTKGOS.Infrastructure/Data/InventoryDbContext.cs | Tabloların ve ilişkilerin EF tanımı | İlişki/benzersiz kod kısmını incele |
| src/MTKGOS.Infrastructure/Data/Migrations | İlk şemayı ve kategori kayıtlarını oluşturan migration | Elle değiştirme |
| src/MTKGOS.Infrastructure/Catalog/EfPartCatalog.cs | Listeleme, ekleme, güncelleme ve silmenin DB karşılığı | Metot adlarını incele |
| src/MTKGOS.WinForms/MainForm.Catalog.cs | Düğmeleri servise bağlayan olay kodu | Hazır; tekrar yapıştırma |
| src/MTKGOS.WinForms/MainForm.cs | Constructor içinde InitializeCatalog çağrısı | Hazır |
| src/MTKGOS.WinForms/MainForm.Designer.cs | Senin yerleştirdiğin kontrollerin üretilen kodu | Yalnız Designer üzerinden değiştir |

`partial`, MainForm sınıfının birkaç dosyada tanımlanabilmesini sağlar. MainForm.cs ve MainForm.Catalog.cs çalışma anında aynı sınıftır; ayrı pencereler değildir.

## B. Tasarımda kullanacağımız kelimeler

| Özellik/kontrol | Ne anlama geliyor? |
| --- | --- |
| PanelControl | İçine başka kontroller koyduğumuz kutu |
| LabelControl | Kullanıcının okuduğu sabit yazı |
| TextEdit | Kullanıcının yazı yazdığı alan |
| SpinEdit | Sayısal giriş alanı |
| LookUpEdit | DB'deki kategoriyi listeden seçtiren alan |
| SearchControl | Listeyi süzen arama alanı |
| GridControl | Parçaların satır/sütun olarak gösterildiği tablo |
| GridView | GridControl içindeki sütun ve satır görünümü |
| SimpleButton | Tıklanan düğme/buton |
| (Name) | Kodun kontrolü bulduğu ad; tablolarımızdaki adla birebir aynı olmalı |
| Text | Kullanıcıya görünen yazı; her kontrol tipinde bulunmaz |
| Location | İçinde bulunduğu kutunun sol üst köşesine göre X;Y |
| Size | Kontrol kutusunun genişlik;yüksekliği; font boyutu değildir |
| Dock | Üst öğenin kenarını veya kalan alanını takip eden yerleşim |

Properties'te A–Z düğmesi özellikleri alfabetik sıralar. Paneli seçtiğinde Text bulamaman normal; kart yazısı eklemek için ayrı LabelControl gerekir. Name ve Text'i birbirinin yerine yazma.

## C. Yeni katalog panelini ekle

1. MainForm.cs'ye sağ tık → View Designer. Kod sekmesi yerine form görünür olmalı.
2. Üst menüden View → Other Windows → Document Outline aç. Bu pencere kontrollerin hangi panelin içinde bulunduğunu gösterir. İçinde `pnlContent` satırını bul.
3. Toolbox'ta PanelControl ara. Bir tane yeni PanelControl'ü dört kartın altındaki büyük boş alana sürükle.
4. Yeni panele bir kez tıkla → F4. `(Name) = pnlCatalog`, `Dock = Fill`, `BorderStyle = NoBorder` yap.
5. Document Outline'da pnlCatalog'un **pnlContent altında** olduğunu doğrula. Yanlış yerdeyse Document Outline'da pnlCatalog'u tutup pnlContent üzerine sürükle.

Yeni panel dört kartı kaplayabilir. Bu panel katalog ekranı, kartlar ise Genel Bakış ekranıdır. Kartları silme. Menü düğmeleri bu iki görünümü değiştirecek.

Şimdilik pnlCatalog'un `Visible = True` kalması tasarlamanı kolaylaştırır. Ekranı bitirince False yapacağız.

## D. Katalog panelini üç bölüme ayır

Şu sırayla iki PanelControl ekle; ikisini de **pnlCatalog içine** bırak. Properties'teki üst ad, o anda hangi kontrolü seçtiğini gösterir.

| Ekleme sırası | Toolbox kontrolü | (Name) | İçine bırakılacak panel | Ayarlar |
| --- | --- | --- | --- | --- |
| 1 | PanelControl | pnlCatalogToolbar | pnlCatalog | Dock=Top, Height=52, BorderStyle=NoBorder |
| 2 | PanelControl | pnlCatalogEditor | pnlCatalog | Dock=Right, Width=320, BorderStyle=NoBorder |

Dock=Top seçildikten sonra Size'ın solundaki + ile Height=52 gir. Dock=Right için Width=320 gir. Dock kullanılan kontrolde X/Y'yi elle ayarlaman gerekmez.

Hedef:

```text
pnlCatalog
┌──────────────────────────────────────────────────────┐
│ pnlCatalogToolbar: arama, yeni parça, yenile           │
├────────────────────────────────┬─────────────────────┤
│ grdParts                       │ pnlCatalogEditor    │
│ Parçaların listesi             │ Kod, ad, kategori   │
│                                │ fiyat, kritik eşik  │
│                                │ Kaydet / Sil        │
└────────────────────────────────┴─────────────────────┘
```

## E. Arama ve işlem düğmeleri

Toolbox'tan aşağıdaki üç kontrolü **pnlCatalogToolbar** içine sürükle. Her eklemeden sonra kontrole bir kez tıkla → F4; Name, Location ve Size değerlerini gir.

| Toolbox kontrolü | (Name) | Location | Size | Text |
| --- | --- | --- | --- | --- |
| SearchControl | searchParts | 16;10 | 400;32 | Boş bırak |
| SimpleButton | btnNewPart | 432;10 | 140;32 | Yeni Parça |
| SimpleButton | btnRefreshParts | 584;10 | 120;32 | Yenile |

searchParts içine tasarımda arama örneği yazma. Çalıştırdığında kod, ad veya kategoriyle arayacaksın. Düğmelere çift tıklayıp Click olayı oluşturma; kod bu adları bulup olayları kendisi bağlar.

**Ara commit:** Ctrl+Shift+S → Git Changes → mesaj `feat: parca katalog paneli ve arama araclarini tasarla` → Commit All → Push. Bu commit tasarımın ara aşamasıdır; CRUD tamamlandı anlamına gelmez.

## F. Sağdaki parça bilgi alanını tasarla

Bu bölümdeki her kontrolü **pnlCatalogEditor** içine bırak. Location değerleri bu sağ panele göredir. Örneğin 16;80, sağ panelin kendi sol üstünden 16 piksel sağ ve 80 piksel aşağıdır.

Önce açıklama yazılarını ekle. Her satır **yeni bir LabelControl** demektir:

| (Name) | Text | Location | Size |
| --- | --- | --- | --- |
| lblEditorTitle | Parça Bilgileri | 16;16 | 288;28 |
| lblCodeCaption | Parça Kodu | 16;56 | 288;24 |
| lblNameCaption | Parça Adı | 16;124 | 288;24 |
| lblCategoryCaption | Kategori | 16;192 | 288;24 |
| lblPriceCaption | Satış Fiyatı (TL) | 16;260 | 288;24 |
| lblCriticalEditorCaption | Kritik Stok Eşiği | 16;328 | 288;24 |

Her LabelControl'de **önce AutoSizeMode=None**, sonra Size gir. Aksi hâlde Size yazıya göre eski değerine dönebilir. Text alanı görünmüyorsa Properties üstünde LabelControl seçili olduğunu kontrol et.

Ardından kullanıcının giriş yapacağı alanları ekle. Bunlar LabelControl değildir; Toolbox'ta kontrol tipini ayrı ayrı arayacaksın:

| Toolbox'ta ara | (Name) | Location | Size |
| --- | --- | --- | --- |
| TextEdit | txtPartCode | 16;80 | 288;30 |
| TextEdit | txtPartName | 16;148 | 288;30 |
| LookUpEdit | lookUpCategory | 16;216 | 288;30 |
| SpinEdit | spinSalePrice | 16;284 | 288;30 |
| SpinEdit | spinCriticalStock | 16;352 | 288;30 |

TextEdit alanlarının Text değerini boş bırak. SpinEdit başlangıç değeri 0 olabilir. LookUpEdit'e Filtre/Fren gibi seçenekleri elle yazma; kategorileri kod veritabanından yükleyecek. Yanlışlıkla SearchLookUpEdit seçme; burada istenen tam tip LookUpEdit'tir.

Son olarak aynı sağ panele iki **SimpleButton** ekle:

| (Name) | Text | Location | Size |
| --- | --- | --- | --- |
| btnSavePart | Kaydet | 16;408 | 136;40 |
| btnDeletePart | Sil | 168;408 | 136;40 |

Burada ayrı bir Güncelle düğmesi eklemiyoruz. Listeden kayıt seçildiğinde Kaydet düğmesinin yazısı otomatik Güncelle olacak. Yeni Parça düğmesi giriş alanlarını temizleyip yeniden ekleme moduna geçirir.

### Fontu tekrar ayarlaman gerekirse

Bu ekranın ilk turunda varsayılan fontla devam edebilirsin; CRUD'un çalışması için fontu değiştirmen gerekmez. İstersen başlıkları Segoe UI 10 Normal yap. Kontrolü seç → F4 → Appearance satırındaki … → Font'un sol üçgeni → Name=Segoe UI, Size=10, Bold=False, Italic=False → Options altında UseFont=True → Apply.

`Segoe UI, 10 punto, Normal` ifadesini tek bir kutuya yapıştırma. Name, Size ve Bold ayrı özelliklerdir. Buradaki Font.Size punto, kontrolün Size özelliği pikseldir.

## G. Parça tablosunu ekle

1. Toolbox aramasına **GridControl** yaz.
2. Çıkan kontrolü pnlCatalog'un **sol tarafta kalan büyük boş alanına** sürükle. Sağdaki giriş alanına veya üst araç çubuğuna bırakma.
3. Yeni tabloya bir kez tıkla → F4.
4. `(Name)=grdParts`, `Dock=Fill` yap.
5. Document Outline'da grdParts, pnlCatalogEditor ve pnlCatalogToolbar'ın üçü de pnlCatalog'un doğrudan altında olmalı.
6. Grid'in oluşturduğu gridView1 adını değiştirmene gerek yok. Sütunları, DataSource'u veya alan adlarını elle ekleme; hazırlanan kod bunları yükler.

Tablo sağdaki giriş alanını kapatıyorsa üst öğeyi ve Dock sırasını kontrol et. Doğru üst öğede olduğu hâlde kapatıyorsa grdParts üzerinde sağ tık → Bring to Front/Öne Getir ile Fill alanını yeniden hesaplat; sorun sürerse Document Outline açıkken ekran görüntüsü paylaş. Kontrolleri silip baştan oluşturma.

## H. Başlangıç görünümünü ayarla

1. Document Outline'da **pnlCatalog** satırını seç → F4.
2. **Visible=False** yap. Böylece uygulama Genel Bakış kartlarıyla açılır; Parça Kataloğu'na tıklayınca katalog paneli görünür olur. Designer görünümü çalışma anından farklı davranabilir.
3. Ctrl+Shift+S ile kaydet.
4. Build → Build Solution. Hata yoksa F5 ile çalıştır.

**Kontrol noktası B:** Parça Kataloğu düğmesine tıklayınca sol tarafta boş tablo, sağ tarafta giriş alanları ve üstte arama düğmeleri görünmeli. Genel Bakış düğmesi kartları tekrar göstermeli. İlk başlangıçta migration uygulanır ve dört kategori oluşturulur; senden Access/SQL Server kurmanı veya elle tablo oluşturmanı istemez.

Eksik kontrol mesajı çıkarsa mesajdaki Name ve kontrol tipini bu tablolarla karşılaştır. `txtPartCode` yerine `textEdit1` bırakılması yaygın bir sebeptir. Aynı adı birden fazla kontrole verme. Designer'ın ürettiği koda manuel olay bağlantısı ekleme.

**Ara commit:** Mesaj `feat: parca katalog giris alanlarini ve GridControl tablosunu tasarla` → Commit All → Push.

## I. Gerçek verilerle işlemleri dene

Yalnızca sentetik deneme kayıtlarını kullan. Başlangıçta parça tablosu boş olabilir; bu hata değildir.

### 1. Ekleme (Create)

Yeni Parça'ya tıkla. Kod: `FLT-001`; ad: `Yağ filtresi`; kategori: `Filtre`; fiyat: `125,50`; kritik eşik: `5`. Windows sayı ayarında ondalık ayırıcı nokta ise 125.50 kullan. Kaydet'e bas. Başarı mesajı, tabloda yeni satır ve Genel Bakış'ta artmış parça sayısı görünmeli.

Yeni parçanın stoku 0'dır. Kritik eşik 5 olduğu için kritik kabul edilmesi doğrudur. Bu ekranda stok miktarı elle değiştirilmez; stok hareketlerini sonraki modülde ekleyeceğiz.

### 2. Listeleme ve arama (Read)

Üstteki arama alanına `FLT` yaz; kayıt görünmeli. İlgisiz bir metin yaz; liste boşalmalı. Aramayı temizle; kayıt geri gelmeli. Bu ilk sürümde küçük kataloğun araması bellekte yapılır; doğrudan SQL metni oluşturulmaz.

### 3. Güncelleme (Update)

Tablodaki FLT-001 satırına tıkla. Sağdaki alanlar dolmalı ve Kaydet yazısı Güncelle olmalı. Fiyatı `150,75` yap → Güncelle. Tabloda yeni tutar görünmeli. Parça kodu seçili kayıtta salt okunur olur; bu ilk sürümün bilinçli kuralıdır.

### 4. Doğrulama

Yeni Parça'ya tıkla. Kod alanını boş bırakıp diğer alanları doldurarak Kaydet'e bas: anlamlı uyarı çıkmalı. Yeniden Yeni Parça de; FLT-001 koduyla ikinci kayıt eklemeyi dene: yinelenen kod reddedilmeli. Kategori seçmeden kaydetmeyi dene: kategori uyarısı çıkmalı. Hatalı denemeler parça sayısını artırmamalı.

### 5. Kalıcılık

Uygulamayı X ile kapat, Visual Studio'da tekrar F5'e bas. Parça Kataloğu'na tıkla. FLT-001 ve güncel fiyatı hâlâ bulunmalı. Bu, kayıtların yalnızca ekrandaki listede değil DB dosyasında tutulduğunu gösterir.

### 6. Silme (Delete)

Yeni Parça ile `SIL-001` kodlu, `Silme denemesi` adlı ikinci bir parça oluştur. Tablodan SIL-001 satırını seç → Sil → onaya Evet. Yalnız o kayıt silinmeli. FLT-001'i bırak; sonraki testlerde kullanacağız. Stok/hareket geçmişi olan parçaların silinmesi servis ve foreign key kısıtıyla engellenir; stok modülü hazır olduğunda bunu UI'da da göstereceğiz.

### 7. Gün sonu kaydı

Uygulamayı kapat → Ctrl+Shift+S → Git Changes. Mesaj: `feat: parca katalog CRUD ekranini tamamla`. Commit All → Push. Deneme veritabanını commit'e ekleme; .gitignore bunu dışarıda tutar. GitHub'da son mesajın göründüğünü kontrol et. Uygulamanın gerçek ekran görüntüsünü ve hangi denemelerin geçtiğini sohbetten paylaş.

**Kontrol noktası C / ikinci gün tamamlanma ölçütü:** Ekleme, listeleme, arama, güncelleme, güvenli silme, boş/tekrarlı kod doğrulaması ve yeniden açınca verilerin korunması gerçekten denenmiş olmalı. Yalnızca ekranın güzel görünmesi bu aşama için yeterli değildir.

## J. Sol üstteki marka başlığı görünmüyorsa

18 Aralık'ta neden koddan doğrulandı: `pnlNavigation` içindeki boş `panelControl2`, `lblBrand` ve `lblTagline` kontrollerini kapatıyordu. Hiçbir iş kodunun kullanmadığı bu panel ve formdaki kullanılmayan küçük `panelControl1` kaldırıldı. İki başlık için açık zemine uygun `Appearance.ForeColor=Black` ve `Appearance.Options.UseForeColor=True` kaydedildi. Düzeltme Designer dosyasında olduğu için hem tasarımda hem çalışma sırasında uygulanır.

Windows'ta uygulamayı durdur, kendi bekleyen değişikliklerini kaydet/commit et ve Git → Pull yap. MainForm Designer'ını kapatıp yeniden aç. Sol üstte `MTK-GOS` ve `YEDEK PARÇA YÖNETİMİ` yazılarını kontrol et; F5 ile uygulamada da görünür olduklarını doğrula. Designer dosyasına eski kodu tekrar yapıştırma. Boş görünen başka bir kontrolü görevini incelemeden silme.

## K. Ne yaptık, neden yaptık? Sunumda anlatacakların

- **Veritabanı:** Uygulama kapanınca veriyi korur. Windows'ta dosya `%LOCALAPPDATA%\MTKGOS\mtkgos.db` yolundadır. Repo içindeki kaynak dosyası değildir; GitHub'a yüklenmez. Başka bilgisayar kendi DB'sini migration ile oluşturur.
- **EF Core:** C# sınıflarıyla tablolar arasında eşleme yapar. DbContext bu işin oturumudur; her işlem kısa ömürlü bir context açar. Formun içinde SQL yazmıyoruz.
- **Migration:** Tablo oluşturma/değiştirme adımlarının sürümlenmiş kodudur. Kod repoda saklanır; kişisel kayıt dosyası saklanmaz. İlk migration Categories, Parts ve StockMovements tablolarını ve başlangıç kategorilerini oluşturur.
- **Primary key / Id:** Bir kaydın benzersiz kimliği. Guid kullanıyoruz. Entity kimliği C# tarafında üretir; EF'ye ayrıca kimlik üretmemesi söylenmiştir.
- **Foreign key / CategoryId:** Parçanın hangi kategoriye bağlı olduğunu gösterir. Var olmayan bir kategoriye kayıt yapılamaz. Parts → Categories çoktan-bire ilişkidir.
- **Unique index / Code:** Aynı parça kodu ikinci kez kaydedilemez. Önce servis anlaşılır uyarı verir; DB kısıtı eşzamanlı denemelerde de son savunmadır.
- **CRUD:** Create=ekle, Read=oku/listele, Update=güncelle, Delete=sil. Dört işlem bu katalogda görünür biçimde uygulanır.
- **Kapsülleme:** Part'ın fiyat ve stok özellikleri private setter taşır; doğrulama metotlarından geçmeden değiştirilemez. Kullanıcı hatası BusinessRuleException ile anlatılır.
- **Interface:** Form IPartCatalog'a bağlıdır; EF sınıfını iş akışının her yerinde bilmez. EfPartCatalog bu sözleşmeyi uygular. Aynı sözleşmenin başka uygulaması kullanılabilir; bu çok biçimlilik için somut örnektir.
- **DTO / record:** Ekrana yalnız gerekli sütunları taşır. Form EF'nin izlediği nesneyi doğrudan düzenlemez. PartRow ve PartInput farklı amaçlara hizmet eder.
- **Para:** C# hesaplarında decimal; SQLite'ta kuruş olarak long. Örneğin 125,50 TL DB'de 12550 olarak tutulur, okununca TL'ye çevrilir. Böylece binary double yuvarlaması kullanılmaz.
- **Silme koruması:** Kullanılmamış deneme parçası silinebilir. Hareket geçmişi olan parça silinirse geçmiş bozulur; o nedenle reddedilir. Sonraki sürümde pasifleştirme eklenebilir.
- **Olay / event:** SimpleButton.Click kullanıcının eylemini yakalar. MainForm.Catalog.cs bu olayda servisi çağırır, sonucu tabloya yansıtır. Aynı olayı Designer'dan tekrar bağlamak iki kez kayıt denemeye yol açabilir.
- **async/await:** Metotlar veri erişimi tamamlandığında devam eder. Aynı anda iki kaydetme isteğini UI tarafında engelleyen meşgul bayrağı vardır. Bu, çok kullanıcılı satış işlemlerinin tam eşzamanlılık tasarımı yerine geçmez.

### Kendine soracağın altı soru

1. Text ile Name arasındaki fark nedir?
2. Form neden doğrudan veritabanına SQL göndermiyor?
3. CategoryId ile Code neden aynı şey değildir?
4. Uygulama kapanınca veriler neden kaybolmuyor?
5. Aynı kod iki kez eklenmeye çalışılırsa hangi iki katman bunu engeller?
6. Veritabanı dosyası neden GitHub'da değil, migration neden GitHub'dadır?

## L. Teknik doğrulama ve sınırlar

Hazırlık ortamında Domain için 6, gerçek geçici SQLite dosyası için 7 otomatik senaryo çalıştırıldı. Windows hedefli solution Mac'te `dotnet build MTKGOS.sln -p:EnableWindowsTargeting=true` ile derlendi. Bu, Windows'ta canlı UI testi yapıldığı anlamına gelmez: senin ekleyeceğin Designer kontrolleriyle I bölümündeki denemeler henüz yapılmalıdır. Hazırlık makinesinde DevExpress'in değerlendirme/lisans uyarıları vardır; derleme hatası yoktur. Windows'ta kurulu DevExpress deneme/lisans durumunu koru; lisans dosyasını repoya koyma.

Geliştirici komutları (normal kullanıcı adımlarında bunları yazman gerekmiyor):

```sh
dotnet run --project tests/MTKGOS.Domain.Scenarios
dotnet run --project tests/MTKGOS.Infrastructure.Scenarios
dotnet tool restore
dotnet ef migrations has-pending-model-changes --project src/MTKGOS.Infrastructure
```

Migration ve tablo oluşturma kodu hazırdır. Uygulamanın başlangıçtaki katalog yüklemesi schema güncellemesini otomatik uygular. Bu dersin tek kullanıcılı yerel uygulaması için seçilmiştir; üretimde birden fazla istemcinin aynı anda migration uygulaması ayrıca planlanmalıdır.

## Kaynaklar

- [EF Core migration yaklaşımı](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/)
- [SQLite sağlayıcı sınırlamaları](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations)
- [DevExpress GridView: seçili satır](https://docs.devexpress.com/WindowsForms/DevExpress.XtraGrid.Views.Base.ColumnView.GetFocusedRow)
- [DevExpress editör doğrulama metodu](https://docs.devexpress.com/WindowsForms/DevExpress.XtraEditors.BaseEdit.DoValidate)
