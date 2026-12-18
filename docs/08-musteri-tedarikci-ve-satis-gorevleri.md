# Toplu görev paketi: müşteri, tedarikçi ve çok satırlı satış

Bu pakette iki ekran tasarlayacaksın: (A) müşteri/tedarikçi için ortak kayıt ekranı, (B) satış sepeti ve geçmişi. Kaynak kodu hazırlandı. Kontrol isimlerini doğru girince olaylar otomatik bağlanır. Yeni proje veya form oluşturmayacaksın; mevcut MainForm üzerinde çalışacaksın. MainForm.Designer.cs içine kod yapıştırma ve butonlara çift tıklayarak Click olayı ekleme.

## 0. Başlamadan önce kodları al

1. Çalışan uygulamayı kapat; hata noktasında bekliyorsa Visual Studio üstündeki kırmızı kareye bas.
2. Ctrl+Shift+S ile dosyaları kaydet.
3. Sağdaki Git Changes'ta dosya değişikliği varsa mevcut stok tasarımını commit et. Changes boşsa yeni commit oluşturma.
4. Git → Fetch, ardından Git → Pull. Sorarsa Merge, çözüm değişikliği sorarsa Reload All seç. Conflict çıkarsa durup ekranını paylaş; üzerine yazma/reset seçme.
5. Yerel commit'in varsa birleştirmeden sonra Push yap. Sonra Build → Build Solution.
6. Yeni dosyalar arasında MainForm.Contacts.cs, MainForm.Sales.cs ve MainForm.Navigation.cs görünmeli.

Yeni migration Contacts, Sales ve SaleLines tablolarını ekler; stok hareketinin hangi satıştan geldiğini SaleId ile bağlar. Uygulama bunu otomatik uygular. SQLite dosyanı silme. Eski stok sürümünden yükseltmenin parçayı, stok 7'yi ve giriş/çıkış geçmişini koruduğu otomatik test edildi.

## 1. Her tasarım adımında kullanacağın yöntem

- Solution Explorer → MTKGOS.WinForms → **MainForm.cs** sağ tık → View Designer. MainForm.Catalog.cs kod sekmesi tasarım ekranı değildir.
- Form görünürken View → Other Windows → Document Outline aç. Panel ve kontrol adları görünmeli. Metot adları görünüyorsa önce MainForm.cs [Design] sekmesine dön.
- View → Toolbox aç; tabloda belirtilen kontrol türünü arayıp doğru panelin içine sürükle.
- Kontrole **bir kez tıkla → F4**. `(Name)` kod adı, `Text` ekranda görünen yazıdır.
- Location her zaman **içinde bulunduğu panelin** sol üstüne göredir. X yatay, Y dikey uzaklıktır.
- LabelControl'de **önce AutoSizeMode=None**, sonra Size gir. Font.Size yazının punto boyutudur; kontrolün Size'ı değildir.
- TextEdit, SearchControl, LookUpEdit ve SpinEdit yüksekliği 20'ye dönüyorsa Properties satırını + ile aç → AutoHeight=False → Size gir. Yükseklik 20 kalsa da işlem çalışır; önce isim ve üst öğe doğru olsun.
- İlk turda varsayılan fontları kullanabilirsin. İstersen açıklamalar Segoe UI 10 Normal, ekran içi başlıklar 14 Kalın, tutar 18 Kalın. Appearance → … → Font'u genişlet → Name/Size/Bold ayrı ayarlar; Options → UseFont=True → Apply.

## A. Müşteri ve tedarikçi için tek ekran

Müşteriler menüsü aynı paneli müşteri türünde, Tedarikçiler menüsü tedarikçi türünde açar. Görünüşü iki kez yapmayacağız. Kod, listeleri birbirinden ayrı tutar.

### A1. Paneller

Document Outline'da pnlContent'i seç. Toolbox'tan yeni PanelControl'ü onun içine bırak. Sırasıyla aşağıdaki üç paneli oluştur:

| Sıra | (Name) | İçine bırak | Dock | Boyut | BorderStyle |
| --- | --- | --- | --- | --- | --- |
| 1 | pnlContacts | pnlContent | Fill | Otomatik | NoBorder |
| 2 | pnlContactsToolbar | pnlContacts | Top | Height=52 | NoBorder |
| 3 | pnlContactEditor | pnlContacts | Right | Width=320 | NoBorder |

pnlContacts, pnlCatalog ve pnlStock ile **aynı seviyede** olmalı; onların içine konmamalı. Tasarlarken Visible=True kalabilir; aşama sonunda False yapacağız. Fill kalan alanı, Right sağ kenarı, Top üst kenarı takip eder. Sağ panelin yüksekliğinin otomatik olması normaldir; 320 yalnız Width değeridir.

### A2. Üst çubuk

Şu üç kontrolü **pnlContactsToolbar içine** ekle. Hepsinde Dock=None:

| Toolbox'ta ara | (Name) | Text | Location | Size |
| --- | --- | --- | --- | --- |
| SearchControl | searchContacts | Boş | 16;10 | 400;32 |
| SimpleButton | btnNewContact | Yeni Kayıt | 432;10 | 140;32 |
| SimpleButton | btnRefreshContacts | Yenile | 584;10 | 120;32 |

### A3. Sağ paneldeki yazılar

Her satır için ayrı **LabelControl** ekle; hepsini **pnlContactEditor içine** bırak. AutoSizeMode=None:

| (Name) | Text | Location | Size |
| --- | --- | --- | --- |
| lblContactEditorTitle | Kayıt Bilgileri | 16;16 | 288;28 |
| lblContactCodeCaption | Kayıt Kodu | 16;56 | 288;24 |
| lblContactNameCaption | Ad / Unvan | 16;124 | 288;24 |
| lblContactPhoneCaption | Telefon (isteğe bağlı) | 16;192 | 288;24 |
| lblContactEmailCaption | E-posta (isteğe bağlı) | 16;260 | 288;24 |

### A4. Sağ paneldeki giriş alanları

Bu dört satır **yeni TextEdit kontrolleridir**, açıklama yazısı değildir. pnlContactEditor içine bırak. Text boş, Dock=None:

| (Name) | Location | Size |
| --- | --- | --- |
| txtContactCode | 16;80 | 288;30 |
| txtContactName | 16;148 | 288;30 |
| txtContactPhone | 16;216 | 288;30 |
| txtContactEmail | 16;284 | 288;30 |

Aynı sağ panele iki **SimpleButton** ekle:

| (Name) | Text | Location | Size |
| --- | --- | --- | --- |
| btnSaveContact | Kaydet | 16;340 | 136;40 |
| btnDeleteContact | Sil | 168;340 | 136;40 |

### A5. Liste tablosu

Toolbox'tan **GridControl** ekle. pnlContacts'ın sol tarafta kalan boş alanına bırak; sağ editörün veya toolbar'ın içine bırakma. `(Name)=grdContacts`, `Dock=Fill` yap. Oluşan GridView adını değiştirme; sütun veya DataSource ekleme.

```text
pnlContent
└── pnlContacts
    ├── grdContacts
    ├── pnlContactEditor
    │   └── Beş açıklama, dört TextEdit, Kaydet ve Sil
    └── pnlContactsToolbar
        └── searchContacts, btnNewContact, btnRefreshContacts
```

### A6. Çalıştırma ve kayıt denemesi

1. Document Outline'dan pnlContacts seç → F4 → Visible=False. pnlCatalog ve pnlStock da başlangıçta False kalsın.
2. Ctrl+Shift+S → Build → Build Solution → F5.
3. Soldan **Müşteriler** seç → Yeni Kayıt. Kod M001, ad Demo Müşteri, e-posta demo@example.test gir. Kaydet.
4. Satırı seç; adını Demo Müşteri Güncel yap → Güncelle. Kaydı arama alanından bul.
5. Yeni Kayıt'a basıp aynı M001 koduyla yeni kayıt dene: uyarı gelmeli. Kodu boş bırakmayı ve hatalı e-postayı dene: kayıt yapılmamalı.
6. Yeni Kayıt ile M-SIL / Silme Denemesi adlı geçici müşteri ekle. Satırını seç → Sil → Evet. M001 kaydını bırak.
7. Soldan **Tedarikçiler** seç → Yeni Kayıt. T001 / Demo Tedarikçi ekle. Müşteriler listesinde görünmemeli; M001 de tedarikçiler listesinde görünmemeli.
8. Tedarikçi kaydını güncellemeyi dene. Ayrı geçici bir tedarikçi ekleyip sil; T001'i bırak.
9. Uygulamayı kapatıp açınca M001 ve T001 kayıtlarının korunmasını kontrol et.

Kayıt kodu mevcut satır seçildiğinde salt okunurdur. Yeni Kayıt, alanları temizler ve yeni kod girmeni sağlar. Telefon/e-posta zorunlu değildir; girilen e-posta biçimi doğrulanır. Gerçek kişi bilgileri yerine sentetik deneme verisi kullan.

**Kontrol noktası A:** Müşteri ve tedarikçi CRUD, arama, doğrulama ve kalıcılık çalışmalı. Tasarım değişikliklerini `feat: musteri ve tedarikci ortak kayit ekranini tasarla` mesajıyla Commit All → Push yap. Değişiklik yoksa boş commit oluşturmaya çalışma.

## B. Çok satırlı satış ekranı

Bu ekranda müşteri seçilir, parçalar sepete eklenir ve satışın tamamı kaydedilir. Sepet, tamamlanan satışlar ve sağdaki giriş bölümü aynı sayfada görünür. Stok ekranındaki genel çıkış işlemi gelir yaratmaz; bu ekrandaki tamamlanmış satış gelir yaratır.

### B1. Ana panelleri bu sırayla oluştur

Hepsi PanelControl. İçine bırakılacak paneli Document Outline'dan kontrol et; isimleri benzer olsa da eski panelleri yeniden adlandırma.

| Sıra | (Name) | İçine bırak | Dock | Boyut |
| --- | --- | --- | --- | --- |
| 1 | pnlSales | pnlContent | Fill | Otomatik |
| 2 | pnlSalesToolbar | pnlSales | Top | Height=52 |
| 3 | pnlSalesEditor | pnlSales | Right | Width=320 |
| 4 | pnlSalesLists | pnlSales | Fill | Otomatik |
| 5 | pnlSaleHistory | pnlSalesLists | Bottom | Height=230 |

Hepsinde BorderStyle=NoBorder. pnlSales tasarlarken Visible=True; bitince False olacak.

```text
pnlSales
┌────────────────────────────────────────────────────────────┐
│ Müşteri seçimi      Yenile      Satış Detayı                 │
├──────────────────────────────────┬─────────────────────────┤
│ Sepet tablosu                    │ Parça seçimi            │
│                                  │ Adet, birim fiyat       │
│                                  │ Sepete Ekle             │
├──────────────────────────────────┤ Seçileni Çıkar / Temizle│
│ Tamamlanan satışlar              │ Sepet Toplamı           │
│                                  │ Satışı Tamamla          │
└──────────────────────────────────┴─────────────────────────┘
```

### B2. Üst çubuk kontrolleri

Hepsini **pnlSalesToolbar içine** ekle. Dock=None. LabelControl'de AutoSizeMode=None:

| Tür | (Name) | Text | Location | Size |
| --- | --- | --- | --- | --- |
| LabelControl | lblSaleCustomerCaption | Müşteri | 16;14 | 80;24 |
| LookUpEdit | lookUpSaleCustomer | Elle girme | 112;10 | 340;32 |
| SimpleButton | btnRefreshSales | Yenile | 468;10 | 120;32 |
| SimpleButton | btnViewSale | Satış Detayı | 604;10 | 160;32 |

Müşteri listesi A bölümündeki kayıtları yükler. Kategorilerde olduğu gibi seçenek ve sütunları elle yazma.

### B3. Sağ paneldeki açıklamalar ve tutar yazıları

Hepsi **yeni LabelControl**, üst öğe **pnlSalesEditor**, AutoSizeMode=None:

| (Name) | Text | Location | Size |
| --- | --- | --- | --- |
| lblSaleEditorTitle | Sepete Parça Ekle | 16;16 | 288;28 |
| lblSalePartCaption | Parça | 16;56 | 288;24 |
| lblSaleQuantityCaption | Adet | 16;124 | 288;24 |
| lblSalePriceCaption | Birim Fiyat | 16;192 | 288;24 |
| lblSaleUnitPriceValue | — | 16;216 | 288;36 |
| lblSaleTotalCaption | Sepet Toplamı | 16;448 | 288;24 |
| lblSaleTotalValue | 0,00 TL | 16;476 | 288;40 |

lblSaleUnitPriceValue ve lblSaleTotalValue kullanıcı tarafından yazılacak alanlar değildir. Kod, seçilen parçanın fiyatını ve sepet toplamını buraya yazar. İstersen bu iki tutarı 18 punto Kalın yap; önce varsayılan fontla çalıştırabilirsin.

### B4. Sağ panelin girişleri ve butonları

Hepsini **pnlSalesEditor içine** bırak, Dock=None:

| Tür | (Name) | Text / başlangıç | Location | Size |
| --- | --- | --- | --- | --- |
| LookUpEdit | lookUpSalePart | Elle seçenek ekleme | 16;80 | 288;30 |
| SpinEdit | spinSaleQuantity | 1 | 16;148 | 288;30 |
| SimpleButton | btnAddToCart | Sepete Ekle | 16;272 | 288;40 |
| SimpleButton | btnRemoveCartLine | Seçileni Çıkar | 16;328 | 288;40 |
| SimpleButton | btnClearCart | Sepeti Temizle | 16;384 | 288;40 |
| SimpleButton | btnCompleteSale | Satışı Tamamla | 16;540 | 288;44 |

Seçileni Çıkar, sepet tablosunda seçilen satırı kaldırır; veritabanında tamamlanmış satış silmez. Sepeti Temizle, henüz kaydedilmemiş sepeti boşaltır. Sepete Ekle henüz stok düşmez; stok ancak Satışı Tamamla ile düşer.

### B5. İki GridControl ekle

1. Toolbox'tan **LabelControl** ekleyip **pnlSaleHistory içine** bırak. `(Name)=lblSaleHistoryTitle`, `Text=Tamamlanan Satışlar`, `AutoSizeMode=None`, `Dock=Top`, `Size → Height=28` yap.
2. **GridControl** ekleyip **pnlSaleHistory içine** bırak. `(Name)=grdSalesHistory`, `Dock=Fill`. Bu, tamamlanmış satış listesidir.
3. Bir **GridControl daha** ekle; **pnlSalesLists içindeki üstte kalan boş alana** bırak. `(Name)=grdSaleCart`, `Dock=Fill`. Bu, henüz kaydedilmemiş sepettir.
4. İkisinde de otomatik oluşan GridView adlarını değiştirme. DataSource ve sütunları kod hazırlar.

Doğru hiyerarşi:

```text
pnlContent
├── pnlContacts
├── pnlSales
│   ├── pnlSalesLists
│   │   ├── grdSaleCart
│   │   └── pnlSaleHistory
│   │       ├── grdSalesHistory
│   │       └── lblSaleHistoryTitle
│   ├── pnlSalesEditor
│   │   └── Parça, adet, tutar yazıları ve dört buton
│   └── pnlSalesToolbar
│       └── Müşteri yazısı, müşteri seçimi, Yenile, Satış Detayı
├── pnlCatalog
├── pnlStock
└── Dört Genel Bakış kartı…
```

### B6. Açılış ve ara commit

Document Outline'da pnlSales seç → F4 → Visible=False. pnlContacts, pnlCatalog ve pnlStock da False olmalı. Ctrl+Shift+S → Build → Build Solution → F5. Soldan Satışlar'a tıklayınca yeni ekran açılmalı; Genel Bakış, Müşteriler, Tedarikçiler ve Stok Hareketleri arasında geçişte üst üste paneller kalmamalı.

Eksik kontrol uyarısında adı ve türü tabloyla karşılaştır. LabelControl yerine TextEdit kullanmak veya Name'i değiştirmeyi unutmak yaygın sebeptir. Kontrolleri bulmak için kod dosyasını değil MainForm tasarımını etkinleştirip Document Outline'a bak.

Tasarım hazırsa `feat: cok satirli satis sepeti ve gecmis ekranini tasarla` mesajıyla Commit All → Push yap. Kayıt denemeleri DB dosyasını değiştirir; bu yüzden denemelerden sonra Commit All'ın pasif olması normaldir.

## C. Gerçek satış denemeleri

### C1. Test verisini hazırla

Müşteriler ekranında M001 kayıtlı olsun. Parça Kataloğu'ndan iki **yeni sentetik parça** oluştur:

| Kod | Ad | Fiyat (TL) | Kritik eşik |
| --- | --- | --- | --- |
| DEMO-A | Satış Denemesi A | 100,00 | 2 |
| DEMO-B | Satış Denemesi B | 50,00 | 2 |

Bir kategori seçmeyi unutma. Stok Hareketleri ekranından DEMO-A'ya 10, DEMO-B'ye 5 adet giriş yap; açıklamalarını doldur. Mevcut FLT-001 kaydını veya eski denemelerini silmen gerekmez.

### C2. Sepet ve başarılı satış

1. Satışlar'a gir, müşteri olarak M001'i seç.
2. DEMO-A, adet 1 → Sepete Ekle. Sonra aynı parçaya adet 2 → Sepete Ekle. Tek satırda toplam 3 adet ve 300 TL görünmeli.
3. DEMO-B, adet 2 → Sepete Ekle. Sepet iki farklı satır, toplam 400 TL olmalı.
4. Satışı Tamamla → müşteri/tutarı kontrol et → Evet.
5. Satış numarası ve 400 TL başarı mesajı çıkmalı. Sepet boşalmalı; alttaki geçmişte bir satış görünmeli.
6. Geçmişte satışı seç → üstte Satış Detayı. A için 3×100, B için 2×50, toplam 400 görünmeli.
7. Parça Kataloğu'nda stoklar A=7, B=3 olmalı.
8. Stok Hareketleri'nde iki yeni **Satış çıkışı** kaydı ve satış numarası görünmeli.
9. Genel Bakış'ta Bugünkü Satış 400 TL artmalı. Daha önce satış yoksa toplam 400 olur. Bugünkü Hareket iki artar; sepet satırı adedi kadar hareket oluşur, satılan toplam adet kadar değil.

### C3. Yetersiz stoklu sepetin tamamının reddedilmesi

Sepete stoktan fazla eklemeye çalışırsan daha eklerken uyarı alırsın. Son kayıt anındaki kontrolü de şöyle gösterebiliriz:

1. Satışlar'da yeni sepete DEMO-A'dan 1, DEMO-B'den 1 ekle; müşteri seçili kalsın. **Satışı henüz tamamlama.**
2. Sol menüden Stok Hareketleri'ne git. DEMO-B'deki kalan 3 adedi `Sepet dışı stok denemesi` açıklamasıyla genel çıkış yap; B=0 olsun.
3. Satışlar'a dön. Sepetin iki satırı korunmalı. Satışı Tamamla → Evet.
4. B için yetersiz stok uyarısı çıkmalı. A **7 olarak kalmalı**, B **0 olarak kalmalı**. Yeni satış, satış satırı veya satış çıkışı oluşmamalı. Önceki elle yaptığın genel stok çıkışı geçmişte kalır; o test hazırlığıdır.
5. Satış geçmişindeki satış sayısı ve günlük satış tutarı değişmemeli.
6. Sepeti Temizle ile bu deneme sepetini boşalt.

### C4. Diğer denemeler

- Boş sepetle Satışı Tamamla: uyarı gelmeli.
- Müşteri seçmeden dolu sepeti tamamla: uyarı gelmeli. Bunun için ekranı ilk açtığında seçim yapmadan deneyebilirsin.
- Sepet satırını seç → Seçileni Çıkar; toplam düşmeli. Sepeti Temizle → Evet; toplam sıfır olmalı. Bu işlemler stok değiştirmemeli.
- Katalogda DEMO-A fiyatını 120 TL yap. Satış geçmişindeki eski 400 TL'lik satışın detayında A hâlâ 100 TL olmalı. Yeni sepete eklendiğinde yeni fiyat kullanılır.
- Müşteriler'de M001'i silmeyi dene: satış geçmişi bulunduğu için reddedilmeli.
- Uygulamayı kapatıp aç: müşteri/tedarikçi kayıtları, satış geçmişi, satır fiyatları ve stoklar korunmalı.

Bu ekran eğitim amaçlı satış kaydı tutar; resmi e-fatura veya ödeme tahsilatı değildir. Tamamlanan satışları bu sürümde silme/iade işlemi yoktur. Aynı başarılı isteğin teknik olarak tekrar gelmesi ikinci kez stok düşürmez; ancak kullanıcının yeni bir sepet oluşturup bilinçli olarak yeniden tamamlaması yeni satıştır.

## D. Rapor ve gün sonu kontrolü

Şu görüntüleri sakla: müşteri listesi, tedarikçi listesi, iki satırlı sepet ve toplam 400, tamamlanan satış detayı, son kayıt sırasında yetersiz stok uyarısı. Ekran görüntüleri gerçek denemeye ait olsun. Hangi denemelerin geçtiğini not et. Yeni kod/tasarım değişikliği varsa anlamlı commit/push yap; sadece DB verisi değiştiyse yeni kaynak commit'i gerekmez.

Bu paketin tamamlanma ölçütü: iki kayıt türünde CRUD, iki satırlı satış, stok/tutar/geçmiş tutarlılığı, yetersiz sepetin tamamen reddi ve kalıcılık. Müşteri/tedarikçi ve satış ekranı hatasız çalışınca bu iş paketi tamamlanır. Araç uyumluluğu, AI entegrasyonu, son rapor ve sunum işleri ayrıca devam eder.

## E. Kodları ve OOP kararlarını anlamak

| Dosya / kavram | Nasıl açıklarsın? |
| --- | --- |
| BusinessContact → Customer / Supplier | Ortak kod/ad/telefon/e-posta doğrulaması temel sınıfta; iki farklı iş türü kalıtımla temsil edilir |
| EF discriminator / ContactKind | Aynı tabloda hangi satırın müşteri, hangisinin tedarikçi olduğunu ayırır |
| IContactService / ISalesService | Formların veri erişimi uygulamasından bağımsız çağırdığı sözleşmeler |
| SaleCart | Dictionary ile aynı parçayı tek satırda birleştirir; sepet toplamını ve miktarı kontrol eder |
| Sale / SaleLine | Satış başlığı ve birden fazla ilişkili satır; müşteri ve parçalar foreign key ile bağlıdır |
| Snapshot | Satış anındaki ad ve fiyatın kopyası; sonradan katalog fiyatı değişince geçmiş değişmez |
| Transaction | Başlık, bütün satırlar, stoklar ve stok hareketleri tek SaveChanges içinde birlikte kaydedilir |
| RequestId | Aynı tamamlanmış isteğin tekrarında ikinci satış oluşturmamak için benzersiz işlem kimliği |
| Part.Version | Kayıt sırasında başka stok/fiyat güncellemesi olursa çakışmayı tespit eder |
| SaleId | Stok hareketinin hangi satışa ait olduğunu doğrudan bağlar |

Kodların yerleri: Domain/Entities/BusinessContact.cs ve Sale.cs; Application/Contacts ve Sales; Infrastructure/Contacts ve Sales; WinForms/MainForm.Contacts.cs, MainForm.Sales.cs, MainForm.Navigation.cs. Bunlar projeye eklendi; yeniden oluşturman veya kodları forma yapıştırman gerekmez.

Örnek sunum cümlesi: "Satış tamamlanırken her parçanın güncel stoğunu ve fiyatını yeniden okuyorum. B parçası yetmezse hiç SaveChanges çağrılmıyor. Kayıt sırasında hata olursa EF transaction'ı bütün değişiklikleri geri alıyor. Bu yüzden A'nın stoğu tek başına düşmüyor."

## F. Hazırlık doğrulaması ve sınırları

Hazırlık ortamında 26/26 gerçek SQLite senaryosu ve 6/6 alan modeli senaryosu başarılıdır. Satış ve kayıtlar için yeni testler; CRUD, sepet birleştirme, iki satırlı 400 TL satış, tekrar isteğinin aynı sonucu dönmesi, yetersiz stokta kısmi kayıt oluşmaması, satış satırı INSERT arızasında tam geri alma, fiyat/ad snapshot'ı ve geçmişli müşteri silme korumasını içerir. Stok sürümünden yeni migration'a geçerken mevcut stok 7 ve giriş/çıkış geçmişinin korunduğu ayrıca sınandı. Windows hedefli WinForms projesi derlendi. Öğrencinin ekleyeceği yeni Designer kontrolleriyle canlı Windows kabul denemeleri henüz yapılmalıdır.

```sh
dotnet run --project tests/MTKGOS.Domain.Scenarios
dotnet run --project tests/MTKGOS.Infrastructure.Scenarios
dotnet ef migrations has-pending-model-changes --project src/MTKGOS.Infrastructure
```

Tedarikçi kartları bu sürümde CRUD içindir; satın alma siparişi, cari hesap veya tahsilat modülü eklenmedi. Mevcut envanter/katalog ekranlarıyla satışın ilişkisi tamamlandı; genel ERP'nin bütün işlevlerinin bittiği anlamına gelmez.
