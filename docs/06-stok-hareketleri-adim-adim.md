# Stok hareketleri: teknik tasarım ve doğrulama

Stok girişi ve genel depo çıkışı, finansal satış tutarı oluşturmaz. Stok ve hareket geçmişi aynı transaction içinde saklanır; Version alanı çakışan güncellemeleri korur. Migration eski stok verilerini koruyarak şemayı yükseltir.

## Ana panel — üst öğe pnlContent

| Özellik | Değer |
| --- | --- |
| (Name) | pnlStock |
| Dock | Fill |
| BorderStyle | NoBorder |
| Visible | Çalışma başlangıcında False |

## Alt paneller — üst öğe pnlStock

| Özellik | Üst panel | Sağ panel |
| --- | --- | --- |
| (Name) | pnlStockToolbar | pnlStockEditor |
| Dock | Top | Right |
| Boyut | Height=52 | Width=320 |
| BorderStyle | NoBorder | NoBorder |

## Araç çubuğu — pnlStockToolbar

| Kontrol türü | (Name) | Location | Size | Text |
| --- | --- | --- | --- | --- |
| SearchControl | searchStockMovements | 16;10 | 400;32 | Boş |
| SimpleButton | btnRefreshStock | 432;10 | 140;32 | Yenile |

## Açıklamalar — pnlStockEditor

| (Name) | Text | Location | Size |
| --- | --- | --- | --- |
| lblStockEditorTitle | Yeni Stok Hareketi | 16;16 | 288;28 |
| lblStockPartCaption | Parça | 16;56 | 288;24 |
| lblAvailableStockCaption | Mevcut Stok | 16;124 | 288;24 |
| lblSelectedStockValue | — | 16;148 | 288;36 |
| lblMovementQuantityCaption | İşlem Miktarı | 16;204 | 288;24 |
| lblMovementReferenceCaption | Açıklama / Belge No | 16;272 | 288;24 |

## Giriş alanları — pnlStockEditor

| Kontrol türü | (Name) | Location | Size | Başlangıç |
| --- | --- | --- | --- | --- |
| LookUpEdit | lookUpStockPart | 16;80 | 288;30 | Boş |
| SpinEdit | spinMovementQuantity | 16;228 | 288;30 | 1 |
| MemoEdit | memoMovementReference | 16;296 | 288;80 | Text boş |

## İşlem düğmeleri — pnlStockEditor

| (Name) | Text | Location | Size |
| --- | --- | --- | --- |
| btnReceiveStock | Stok Girişi | 16;408 | 136;40 |
| btnIssueStock | Stok Çıkışı | 168;408 | 136;40 |

## Kod dosyaları ve kavramlar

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

## Kontrol hiyerarşisi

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

## İşleyiş

`grdStockMovements`, pnlStock altında Dock=Fill yerleşir. Ana panel çalışma başlangıcında gizlidir; menü sayfalar arasında tek görünüm açar. Arama; parça kodu, ad, işlem türü ve açıklamada çalışır. Yenile güncel stok ve geçmişi yükler. LookUpEdit parça listesi ve sütunlarını koddan alır. İşlem miktarı pozitif tam sayıdır; açıklama boş olamaz ve en fazla 200 karakterdir. Seçilen stoğu gösteren etiket giriş alanı değildir. Başarılı işlemden sonra açıklama temizlenir ve miktar 1 olur. Hareket geçmişi bu ekrandan düzenlenmez veya silinmez. Editörlerde AutoHeight=False, etiketlerde AutoSizeMode=None serbest ölçülendirmeyi sağlar.

## Doğrulama senaryoları

| Senaryo | Beklenen davranış |
| --- | --- |
| Başlangıç stoğu 0 olan parçaya 10 giriş | Stok 10; geçmişte bir giriş |
| Aynı parçadan 3 çıkış | Stok 7; geçmişte +10 ve -3 olmak üzere iki hareket |
| Mevcut 7 iken 8 çıkış | Anlamlı uyarı; stok ve geçmiş değişmez |
| Boş açıklama, geçersiz miktar veya seçilmemiş parça | Kayıt reddedilir |
| Kritik eşik 5, stok 7 | Parça kritik sayılmaz |
| İki depo işlemi sonrası ana ekran | Günlük hareket sayısı 2 artar; günlük satış artmaz |
| Yeniden açılış | Stok 7 ve iki hareket korunur |
| Geçmişi olan parçanın silinmesi | Silme reddedilir |

İlk stok paketi hazırlığında 15/15 SQLite ve 6/6 alan modeli senaryosu başarılıdır. Bunlar kalıcı 10→7 akışı, doğrulamalar, taşma, hareket INSERT arızasında geri alma, iki context çakışması, katalog-stok çakışması, defter toplamı ve eski şemadan veri koruyarak yükseltmeyi kapsar. Windows hedefli derleme 0 hatayla tamamlanmıştır; hazırlık makinesinde değerlendirme/lisans uyarıları vardır. Güncel canlı sonuçlar [doğrulama kaydındadır](07-dogrulama-kaydi.md).

Kaynaklar: [EF Core transaction davranışı](https://learn.microsoft.com/en-us/ef/core/saving/transactions), [concurrency token](https://learn.microsoft.com/en-us/ef/core/saving/concurrency), [DevExpress GridControl başlatma](https://docs.devexpress.com/WindowsForms/DevExpress.XtraGrid.GridControl.ForceInitialize).
