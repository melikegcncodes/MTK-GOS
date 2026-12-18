# Stok hareketleri: tasarım görevleri ve denemeler

Amaç: 10 adet giriş yap, 3 adet çıkış yap, kalan 7 adedi ve iki hareketi gör. 8 adet çıkış denemesi reddedilmeli; kalan miktar ve hareket geçmişi değişmemeli. Bu modül satış tutarı oluşturmaz. Parça Kataloğu ekranını yeniden yapmayacağız; yanına ayrı bir Stok Hareketleri görünümü ekleyeceğiz.

Kodlar hazır. MainForm.Stock.cs olayları bağlar; EfStockService veritabanına kaydeder; Part iş kurallarını uygular. Yeni kontrol isimlerini birebir yazman yeterli. MainForm.Designer.cs içine kod yapıştırma, Click olaylarını çift tıklayarak yeniden oluşturma.

## 1. Hazırlık: kodları al

1. Çalışan uygulamayı X ile kapat. Debug hata noktasında bekliyorsa üstteki kırmızı kareyle durdur.
2. Ctrl+Shift+S ile bütün dosyaları kaydet.
3. Git Changes'ta Changes altında dosya varsa mevcut katalog tasarımını anlamlı mesajla Commit All yap. Liste boşsa commit adımını atla. Parça ekleme gibi veritabanı denemeleri kaynak kod değişikliği değildir.
4. Git → Fetch, ardından Git → Pull. Merge/Rebase sorusu çıkarsa Merge seç. Çakışma çıkarsa durup ekranı paylaş; reset/üzerine yazma yapma.
5. Reload/Reload All sorusuna yeniden yükleme seçeneğiyle devam et. Paketlerin yüklenmesini bekle.
6. Git Changes → yukarı ok Push. Sonra Build → Build Solution.

Yeni migration mevcut tabloya Version alanı ekler ve stok çıkış türüne izin verir. Migration otomatik uygulanır. Mevcut SQLite dosyanı silme veya yeni veritabanı oluşturmaya çalışma. Eski veriyi koruyarak yükseltme otomatik senaryoyla ayrıca sınandı.

Bu aşamada Stok Hareketleri'ne basınca eksik kontrol listesi çıkması normal; ekran henüz tasarlanmadı. Genel Bakış ve Parça Kataloğu çalışmaya devam etmeli.

## 2. Toolbox ve Document Outline'ı doğru ekranda aç

1. Solution Explorer'da MTKGOS.WinForms → MainForm.cs üzerine sağ tık → View Designer.
2. Ortada form göründüğünde boş bir yerine bir kez tıkla.
3. View → Other Windows → Document Outline aç. MainForm, pnlContent, pnlCatalog gibi kontrol isimleri görünmeli. CreateAsync gibi metotlar görünüyorsa kod sekmesi aktiftir; MainForm.cs [Design] sekmesine dön.
4. View → Toolbox ile araç kutusunu aç. Kontrolleri burada tür adlarıyla arayacağız.

## 3. Stok ekranının ana panelini ekle

Document Outline'da pnlContent'i seç. Toolbox'ta PanelControl ara; yeni paneli pnlContent alanına sürükle. Yeni panele tek tık → F4:

| Özellik | Değer |
| --- | --- |
| (Name) | pnlStock |
| Dock | Fill (şeklin ortası) |
| BorderStyle | NoBorder |
| Visible | Tasarlarken True; bitince False |

**pnlStock, pnlCatalog'un içine değil pnlContent'in içine eklenecek.** Yeni panelin kartları/kataloğu örtmesi beklenir; bunları silme. Yerleşimi Document Outline'dan kontrol et:

```text
MainForm
└── pnlContent
    ├── pnlStock
    ├── pnlCatalog
    ├── pnlPartsMetric
    ├── pnlCriticalMetric
    ├── pnlSalesMetric
    └── pnlMovementMetric
```

Yanlış yere bırakırsan Document Outline'da pnlStock'u tutup pnlContent satırının üzerine bırak.

## 4. Üst çubuğu ve sağ giriş panelini ekle

İki **yeni PanelControl** ekle; ikisini de pnlStock içine bırak. Sırayla ayarla:

| Özellik | Önce ekleyeceğin üst panel | Sonra ekleyeceğin sağ panel |
| --- | --- | --- |
| (Name) | pnlStockToolbar | pnlStockEditor |
| Dock | Top | Right |
| Boyut | Size → Height=52 | Size → Width=320 |
| BorderStyle | NoBorder | NoBorder |

Sağ panelde Size'ın ikinci sayısının otomatik 699 gibi görünmesi normaldir. 320 yalnız genişliktir; Size'ın solundaki + ile Width gir. Sağ panelin yüksekliğini zorla 320 yapma.

## 5. Üst çubuğa arama ve yenile ekle

Aşağıdakileri **pnlStockToolbar içine** bırak. Kontrole tek tık → F4. İkisinde de Dock=None.

| Toolbox'ta ara | (Name) | Location | Size | Text |
| --- | --- | --- | --- | --- |
| SearchControl | searchStockMovements | 16;10 | 400;32 | Boş |
| SimpleButton | btnRefreshStock | 432;10 | 140;32 | Yenile |

Arama; parça kodu, parça adı, işlem türü veya açıklamada çalışır. Yenile DB'deki güncel stokları ve geçmişi yeniden yükler.

**Yükseklik eski değere dönüyorsa:** SearchControl/TextEdit/SpinEdit/LookUpEdit seçiliyken F4 → Properties adlı satırın solundaki + → AutoHeight=False → sonra Size gir. Bu, LabelControl'ün AutoSizeMode ayarından farklıdır. Yüksekliğin 20 kalması iş kurallarını etkilemez; önce Name ve doğru panelin içinde olmasına odaklan.

Ara kontrol: pnlStockToolbar'ın pnlStock altında ve bu iki kontrolün toolbar altında olduğundan emin ol. Ctrl+Shift+S. Bu aşamada Changes varsa `feat: stok ekraninin panel ve arama alanini tasarla` mesajıyla Commit All → Push yapabilirsin.

## 6. Sağ paneldeki açıklama yazıları

Her satır için Toolbox'tan **ayrı bir LabelControl** ekle. Hepsini **pnlStockEditor içine** bırak. Önce AutoSizeMode=None yap, sonra Size gir.

| (Name) | Text | Location | Size |
| --- | --- | --- | --- |
| lblStockEditorTitle | Yeni Stok Hareketi | 16;16 | 288;28 |
| lblStockPartCaption | Parça | 16;56 | 288;24 |
| lblAvailableStockCaption | Mevcut Stok | 16;124 | 288;24 |
| lblSelectedStockValue | — | 16;148 | 288;36 |
| lblMovementQuantityCaption | İşlem Miktarı | 16;204 | 288;24 |
| lblMovementReferenceCaption | Açıklama / Belge No | 16;272 | 288;24 |

lblSelectedStockValue, seçtiğin parçanın stok adedini gösterecek; bu bir yazı kontrolüdür, miktar girdiğin alan değildir. Parça seçilmeden önce — görünmesi doğru.

Fontlar ilk turda varsayılan kalabilir. İstersen normal açıklamaları Segoe UI 10 Normal, mevcut stok sayısını Segoe UI 18 Kalın yap. Appearance → … → Font'un sol üçgeni → Name/Size/Bold ayrı ayrı gir → Options → UseFont=True → Apply. Normal=Bold False; Kalın=Bold True. Font.Size punto, kontrolün Size'ı pikseldir.

## 7. Sağ panele kullanıcının dolduracağı alanları ekle

Bu üç kontrol LabelControl değildir. Toolbox'ta türünü ayrı ayrı arayıp **pnlStockEditor içine** sürükle:

| Toolbox'ta ara | (Name) | Location | Size | Başlangıç |
| --- | --- | --- | --- | --- |
| LookUpEdit | lookUpStockPart | 16;80 | 288;30 | Seçim yapma |
| SpinEdit | spinMovementQuantity | 16;228 | 288;30 | 1 |
| MemoEdit | memoMovementReference | 16;296 | 288;80 | Text boş |

LookUpEdit, mevcut parçaları DB'den yükler; kod/ad/stok sütunları kodla eklenmiştir. Parça isimlerini veya sütunlarını Designer'da elle girme. EditValue is null yazması tasarımda normaldir.

SpinEdit'te yalnız pozitif tam sayı kabul edilir; sınırları hazır kod ayarlar. MemoEdit çok satırlı açıklama kutusudur; TextEdit veya LabelControl yerine **MemoEdit** seçmelisin. En fazla 200 karakter, boş olmayan açıklama gereklidir.

İki yeni **SimpleButton** ekle; yine pnlStockEditor içine:

| (Name) | Text | Location | Size |
| --- | --- | --- | --- |
| btnReceiveStock | Stok Girişi | 16;408 | 136;40 |
| btnIssueStock | Stok Çıkışı | 168;408 | 136;40 |

İkisinde de Dock=None. Giriş stoğu artırır, çıkış azaltır. Açıklamada alış irsaliyesi, servis kullanımı gibi sentetik bir gerekçe yazılabilir. Henüz gerçek satış faturası veya müşteri işlemi oluşturmuyoruz.

## 8. Hareket tablosunu ekle

1. Toolbox'ta GridControl ara.
2. Yeni GridControl'ü pnlStock'un **solda kalan büyük boş alanına** bırak. Sağdaki editörün veya toolbar'ın içine bırakma.
3. Kontrolü seç → F4 → (Name)=grdStockMovements, Dock=Fill.
4. Otomatik oluşan gridView1/gridView2 gibi görünümün adını değiştirmene gerek yok. Sütunları veya DataSource'u elle ekleme.
5. Document Outline'da hiyerarşi şu olmalı:

```text
pnlContent
└── pnlStock
    ├── grdStockMovements
    │   └── gridView...
    ├── pnlStockEditor
    │   ├── lookUpStockPart
    │   ├── lblSelectedStockValue
    │   ├── spinMovementQuantity
    │   ├── memoMovementReference
    │   ├── btnReceiveStock
    │   ├── btnIssueStock
    │   └── Açıklama yazıları…
    └── pnlStockToolbar
        ├── searchStockMovements
        └── btnRefreshStock
```

Üç ana bölüm pnlStock altında **aynı seviyede** olmalı. Yanlış üst öğede olan kontrolü Document Outline'dan doğru panelin üzerine sürükle. Dock=Fill tablonun kalan alanı doldurmasını sağlar; sağ paneli kapatmamalıdır.

## 9. Açılışı ayarla ve çalıştır

1. Document Outline'da pnlStock'u seç → F4 → Visible=False.
2. pnlCatalog için de Visible=False olmalı. Böylece açılış Genel Bakış olur.
3. Ctrl+Shift+S → Build → Build Solution → hata yoksa F5.
4. Soldaki **Stok Hareketleri** butonuna tıkla. Kod; paneli açar, parça listesini ve mevcut geçmişi yükler.
5. Genel Bakış ve Parça Kataloğu düğmelerine gidip tekrar stok ekranına dön. İki büyük panel aynı anda üst üste açık kalmamalı.

Eksik kontrol mesajı çıkarsa mesajdaki ismi tablolarla karşılaştır. Tek bir yanlış Name kodun kontrolü bulamamasına yol açar. İsim doğru ama tip yanlışsa (örneğin MemoEdit yerine TextEdit), kontrol tipini de düzelt. Hata satırında bekliyorsa önce kırmızı kareyle uygulamayı durdur, sonra Designer'da değiştir.

Bu ekran ilk kez açıldığında boş tablo görünebilir; henüz stok hareketi yoktur. Tasarımın eski dosyasını yeniden oluşturma. Görünümün ekran genişliği nedeniyle kesilmesi hâlinde Designer'ın alttaki yatay kaydırıcısını kullan.

## 10. Denemeler: hangi sonucu bekliyoruz?

### A. Giriş

Parça listesinden FLT-001 / Yağ filtresi seç. Mevcut stok 0 olmalı; başka test yaptıysan sıfır stoklu yeni bir sentetik parça oluştur.

- İşlem Miktarı: **10**
- Açıklama: **Açılış stok girişi**
- **Stok Girişi** butonuna bas.

Başarı mesajından sonra mevcut stok 10 olmalı. Tabloda Giriş ve stok değişimi 10 olan bir kayıt görünmeli. Açıklama temizlenir, miktar 1'e döner; aynı işlemi yanlışlıkla tekrar göndermeyi azaltır.

### B. Çıkış

Aynı parçayı seçili bırak. Miktar **3**, açıklama **Servis kullanımı** yaz → Stok Çıkışı. Kalan stok **7** olmalı. Geçmişte iki satır bulunmalı: +10 giriş ve -3 çıkış. Sayısal pozitif girişte + işareti görünmeyebilir; 10, pozitif değişimdir.

### C. Yetersiz stok

Miktar **8**, açıklama **Yetersiz stok denemesi** → Stok Çıkışı. **Yetersiz stok** uyarısı gelmeli. Kalan 7 değişmemeli; geçmişte üçüncü hareket oluşmamalı.

### D. Diğer doğrulamalar

- Açıklamayı boşaltıp 1 adet giriş dene: açıklama uyarısı gelmeli; kayıt oluşmamalı.
- Miktar kutusunu oklarla azalt: 1'in altına inmemeli. Bu kontrolde bir hareket kaydetmen gerekmez.
- Hiç parça seçmeden işlem denemek istersen ekranı yeni açıp seçim yapmadan butona bas: parça seçme uyarısı gelmeli.

### E. Ekranların tutarlılığı ve kalıcılık

- Parça Kataloğu'na git: aynı parçanın stok sütunu 7 görünmeli.
- Genel Bakış'a git: Bugünkü Hareket kartı bu iki işlem için 2 artmalı. Bu **hareket sayısıdır**, giren/çıkan toplam adet 13 değildir.
- Kritik eşik 5 ise stok 7 olan parça kritik değildir; Kritik Stok sayısı buna göre güncellenir.
- Bugünkü Satış değeri bu depo işlemleriyle artmamalı; henüz finansal satış yapmadık.
- Uygulamayı kapatıp tekrar aç. Stok 7 ve iki hareket korunmalı.
- Katalogdan bu parçayı silmeyi dene: stoğu/hareket geçmişi olduğu için reddedilmeli. Geçmiş, bu ekranda değiştirilemez veya silinemez.

## 11. Commit ve rapor kaydı

Tasarım bittiğinde uygulamayı kapat → Ctrl+Shift+S → Git Changes. Changes varsa mesaj: `feat: stok hareketleri giris cikis ekranini tasarla` → Commit All → Push. Liste boş ve sayaç 0/0 ise zaten kayıtlıdır; sırf commit sayısı için dosya değiştirme.

Şu iki gerçek ekran görüntüsünü sakla: (1) 10 giriş/3 çıkış sonrası geçmiş ve kalan 7, (2) yetersiz stok uyarısı. Bunlar katalog görüntülerinin yanına rapora eklenecek. Masaüstündeki 18 Aralık 10.31 tarihli katalog görüntüleri [doğrulama kaydına](07-dogrulama-kaydi.md) eklendi.

## 12. Bu modülün kodları ve sunum açıklamaları

| Dosya / kavram | Ne işe yarıyor? |
| --- | --- |
| MainForm.Stock.cs | Kontrolleri adlarıyla bulur, buton olaylarını servise bağlar, tabloyu doldurur |
| IStockService.cs | Stok servisinin sözleşmesi ve hareket satırlarının DTO'su |
| EfStockService.cs | Her işlemde güncel parçayı okur; domain metodunu çağırır; SaveChanges ile kaydeder |
| Part.ReceiveStock / IssueStock | Pozitif miktar, açıklama, taşma ve yetersiz stok kuralları |
| StockMovementType | Giriş, satış çıkışı ve genel depo çıkışını ayıran enum |
| Version | Aynı eski kaydı okuyan iki işlemden birinin diğerinin üzerine yazmasını engelleyen concurrency token |
| SaveChanges transaction'ı | Stok güncellemesi ve hareket eklenmesini tek bütün olarak kaydeder; hata olursa ikisi de geri alınır |
| UTC / yerel saat | DB zamanı UTC saklar; ekranda yerel saate çevrilir; bugünkü hareket yerel gün sınırlarıyla sayılır |

Örnek sunum cümlesi: "Stok setter'ı private. Kullanıcı çıkış istediğinde Part.IssueStock miktarı doğruluyor. EF aynı SaveChanges içinde stoğu ve hareketi kaydediyor. 8 adet çıkış denemesinde mevcut stok 7 olduğu için hata atılıyor, veritabanında değişiklik olmuyor."

Stok çıkışı finansal satış sayılmaz. Sonraki satış modülü müşteri, fiyat ve satış satırlarını ayrıca saklayacak. Version desteği çakışan kayıt güncellemelerini korur; bunun varlığı bütün çok kullanıcılı ERP senaryolarının tamamlandığı anlamına gelmez.

Hazırlık ortamında 15/15 veritabanı ve 6/6 alan modeli senaryosu geçti. Kalıcı 10→7 akışı, hatalı miktar/açıklama, yetersiz stok, tamsayı taşması, hareket INSERT arızasında geri alma, iki context çakışması, katalog güncellemesinin stokla çakışması, defter toplamı ve eski şemadan veri koruyarak yükseltme sınandı. Windows hedefli WinForms derlemesi 0 hatayla tamamlandı; hazırlık makinesinde iki DevExpress değerlendirme/lisans uyarısı var. Canlı Windows UI kontrolleri yukarıdaki denemelerle öğrenci tarafından ayrıca yapılır.

Kaynaklar: [EF Core transaction davranışı](https://learn.microsoft.com/en-us/ef/core/saving/transactions), [concurrency token](https://learn.microsoft.com/en-us/ef/core/saving/concurrency), [DevExpress GridControl başlatma](https://docs.devexpress.com/WindowsForms/DevExpress.XtraGrid.GridControl.ForceInitialize).
