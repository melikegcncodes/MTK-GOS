# Müşteri, tedarikçi ve satış: teknik tasarım

Müşteri ve tedarikçi aynı paneli kullanır; servis türüne göre kayıtlar ayrı listelenir. Satış ekranı müşteri seçimi, çok satırlı sepet ve satış geçmişini içerir. Contacts, Sales ve SaleLines migration ile eklenir; stok hareketi SaleId ile satışına bağlanır. Şema yükseltmesi mevcut stok ve geçmişi korur.

## Kayıt ekranının panelleri

| Sıra | (Name) | Üst öğe | Dock | Boyut | BorderStyle |
| --- | --- | --- | --- | --- | --- |
| 1 | pnlContacts | pnlContent | Fill | Otomatik | NoBorder |
| 2 | pnlContactsToolbar | pnlContacts | Top | Height=52 | NoBorder |
| 3 | pnlContactEditor | pnlContacts | Right | Width=320 | NoBorder |

## Kayıt araç çubuğu — pnlContactsToolbar

| Kontrol türü | (Name) | Text | Location | Size |
| --- | --- | --- | --- | --- |
| SearchControl | searchContacts | Boş | 16;10 | 400;32 |
| SimpleButton | btnNewContact | Yeni Kayıt | 432;10 | 140;32 |
| SimpleButton | btnRefreshContacts | Yenile | 584;10 | 120;32 |

## Açıklamalar — pnlContactEditor

| (Name) | Text | Location | Size |
| --- | --- | --- | --- |
| lblContactEditorTitle | Kayıt Bilgileri | 16;16 | 288;28 |
| lblContactCodeCaption | Kayıt Kodu | 16;56 | 288;24 |
| lblContactNameCaption | Ad / Unvan | 16;124 | 288;24 |
| lblContactPhoneCaption | Telefon (isteğe bağlı) | 16;192 | 288;24 |
| lblContactEmailCaption | E-posta (isteğe bağlı) | 16;260 | 288;24 |

## TextEdit girişleri — pnlContactEditor

| (Name) | Location | Size |
| --- | --- | --- |
| txtContactCode | 16;80 | 288;30 |
| txtContactName | 16;148 | 288;30 |
| txtContactPhone | 16;216 | 288;30 |
| txtContactEmail | 16;284 | 288;30 |

## İşlem düğmeleri — pnlContactEditor

| (Name) | Text | Location | Size |
| --- | --- | --- | --- |
| btnSaveContact | Kaydet | 16;340 | 136;40 |
| btnDeleteContact | Sil | 168;340 | 136;40 |

## Satış panel yapısı

| Sıra | (Name) | Üst öğe | Dock | Boyut |
| --- | --- | --- | --- | --- |
| 1 | pnlSales | pnlContent | Fill | Otomatik |
| 2 | pnlSalesToolbar | pnlSales | Top | Height=52 |
| 3 | pnlSalesEditor | pnlSales | Right | Width=320 |
| 4 | pnlSalesLists | pnlSales | Fill | Otomatik |
| 5 | pnlSaleHistory | pnlSalesLists | Bottom | Height=230 |

## Satış araç çubuğu — pnlSalesToolbar

| Tür | (Name) | Text | Location | Size |
| --- | --- | --- | --- | --- |
| LabelControl | lblSaleCustomerCaption | Müşteri | 16;14 | 80;24 |
| LookUpEdit | lookUpSaleCustomer | Veritabanından | 112;10 | 340;32 |
| SimpleButton | btnRefreshSales | Yenile | 468;10 | 120;32 |
| SimpleButton | btnViewSale | Satış Detayı | 604;10 | 160;32 |

## Satış açıklamaları — pnlSalesEditor

| (Name) | Text | Location | Size |
| --- | --- | --- | --- |
| lblSaleEditorTitle | Sepete Parça Ekle | 16;16 | 288;28 |
| lblSalePartCaption | Parça | 16;56 | 288;24 |
| lblSaleQuantityCaption | Adet | 16;124 | 288;24 |
| lblSalePriceCaption | Birim Fiyat | 16;192 | 288;24 |
| lblSaleUnitPriceValue | — | 16;216 | 288;36 |
| lblSaleTotalCaption | Sepet Toplamı | 16;448 | 288;24 |
| lblSaleTotalValue | 0,00 TL | 16;476 | 288;40 |

## Satış girişleri ve düğmeleri — pnlSalesEditor

| Tür | (Name) | Text / başlangıç | Location | Size |
| --- | --- | --- | --- | --- |
| LookUpEdit | lookUpSalePart | Veritabanından | 16;80 | 288;30 |
| SpinEdit | spinSaleQuantity | 1 | 16;148 | 288;30 |
| SimpleButton | btnAddToCart | Sepete Ekle | 16;272 | 288;40 |
| SimpleButton | btnRemoveCartLine | Seçileni Çıkar | 16;328 | 288;40 |
| SimpleButton | btnClearCart | Sepeti Temizle | 16;384 | 288;40 |
| SimpleButton | btnCompleteSale | Satışı Tamamla | 16;540 | 288;44 |

## Sentetik doğrulama verileri

| Kod | Ad | Fiyat (TL) | Kritik eşik |
| --- | --- | --- | --- |
| DEMO-A | Satış Denemesi A | 100,00 | 2 |
| DEMO-B | Satış Denemesi B | 50,00 | 2 |

## Kod ve OOP kavramları

| Dosya / kavram | Açıklama |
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

## Yerleşim

```text
pnlContent
└── pnlContacts
    ├── grdContacts
    ├── pnlContactEditor
    │   └── Beş açıklama, dört TextEdit, Kaydet ve Sil
    └── pnlContactsToolbar
        └── searchContacts, btnNewContact, btnRefreshContacts
```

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

```sh
dotnet run --project tests/MTKGOS.Domain.Scenarios
dotnet run --project tests/MTKGOS.Infrastructure.Scenarios
dotnet ef migrations has-pending-model-changes --project src/MTKGOS.Infrastructure
```

`grdContacts`, pnlContacts altında Dock=Fill yerleşir. `lblSaleHistoryTitle`, pnlSaleHistory altında Dock=Top ve Height=28; `grdSalesHistory` aynı panelde Dock=Fill; `grdSaleCart`, pnlSalesLists altında Dock=Fill kullanır. Ana sayfalar çalışma başlangıcında gizlidir; menü yalnız seçili sayfayı gösterir. LabelControl AutoSizeMode=None; editörler AutoHeight=False kullanabilir. Location üst öğeye göre, Size piksel ve Font.Size punto cinsindendir. Metinler Segoe UI 10, bölüm başlıkları 14 kalın, tutarlar 18 kalın referansına sahiptir.

## Kayıt ve satış davranışları

Mevcut kayıt kodu salt okunurdur; Yeni Kayıt formu temizler. Telefon ve e-posta isteğe bağlıdır, girilen e-posta doğrulanır. Müşteri ve tedarikçi kodları kendi türlerinde benzersizdir.

Aynı parça sepette tek satırda birleştirilir. Birim fiyat ve toplam etiketleri kod tarafından doldurulur. Sepete ekleme, satır çıkarma ve sepeti temizleme stok değiştirmez; stok yalnız satışın tamamlanmasıyla düşer. Tamamlanan satış bu sürümde silinemez veya iade edilemez. Geçmiş fiyat/ad snapshot olarak korunur. Aynı RequestId ile yeniden gönderim ikinci satış oluşturmaz; yeni sepetin bilinçli tamamlanması ayrı satıştır. Eğitim amaçlı kayıt, resmi e-fatura veya ödeme tahsilatı değildir.

## Doğrulama senaryoları

| Senaryo | Beklenen davranış |
| --- | --- |
| M001 / Demo Müşteri; T001 / Demo Tedarikçi | Ayrı tür listelerinde CRUD, arama ve kalıcılık |
| Boş/yinelenen kod veya hatalı e-posta | Kayıt reddedilir |
| DEMO-A: 10 stok, 100 TL; DEMO-B: 5 stok, 50 TL | Sentetik başlangıç durumu |
| A'dan 1 ve ardından 2 adet; B'den 2 adet | A tek satırda 3 adet / 300 TL; B 100 TL; toplam 400 TL |
| Satışın tamamlanması | A=7, B=3; iki satış çıkışı; geçmişte 400 TL; günlük hareket 2 ve satış 400 TL artar |
| Sepet oluşturulduktan sonra B'nin genel depo çıkışıyla 0 olması | Satış reddedilir; A=7 ve B=0 kalır; yeni satış veya satış hareketi oluşmaz |
| Boş sepet veya müşteri seçilmemiş sepet | Anlamlı uyarı |
| Katalog fiyatının 100 TL'den 120 TL'ye değişmesi | Eski satış fiyatı 100 TL kalır; yeni sepet güncel fiyatı kullanır |
| Satış geçmişi olan müşteri silinmesi | Silme reddedilir |
| Yeniden açılış | Kayıtlar, satış geçmişi, satır fiyatları ve stoklar korunur |

## Teknik doğrulama ve kapsam

İlk satış paketi hazırlığında 26/26 SQLite ve 6/6 alan modeli senaryosu başarılıdır. CRUD, sepet birleştirme, iki satırlı satış, tekrar isteği, yetersiz stokta tam ret, satış satırı INSERT arızasında geri alma, snapshot ve geçmişli müşteri koruması kapsanır. Eski stok sürümünden migration geçişinde stok 7 ve geçmişin korunması sınanmıştır. Canlı UI kanıtları [doğrulama kaydındadır](07-dogrulama-kaydi.md). Tedarikçi kartları CRUD içindir; satın alma siparişi, cari hesap ve tahsilat bu sürümde yoktur.

Kod dosyaları: Domain/Entities/BusinessContact.cs ve Sale.cs; Application/Contacts ve Sales; Infrastructure/Contacts ve Sales; WinForms/MainForm.Contacts.cs, MainForm.Sales.cs ve MainForm.Navigation.cs.
