# Parça kataloğu: teknik tasarım ve doğrulama

Parça kataloğu; CRUD, kategori seçimi, arama, girdi doğrulama ve SQLite üzerinde kalıcı kayıt sağlar. `partial` MainForm sınıfının görünüm ve iş akışını farklı dosyalarda tutar.

## Kod dosyaları

| Dosya | Görevi |
| --- | --- |
| src/MTKGOS.Domain/Entities/Part.cs | Parça bilgileri, fiyat ve stok kuralları |
| src/MTKGOS.Domain/Entities/Category.cs | Parçanın sınıflandırıldığı kategori |
| src/MTKGOS.Application/Catalog/IPartCatalog.cs | Arayüzün isteyebileceği işlemler ve veri taşıma tipleri |
| src/MTKGOS.Infrastructure/Data/InventoryDbContext.cs | Tabloların ve ilişkilerin EF tanımı |
| src/MTKGOS.Infrastructure/Data/Migrations | İlk şemayı ve kategori kayıtlarını oluşturan migration |
| src/MTKGOS.Infrastructure/Catalog/EfPartCatalog.cs | Listeleme, ekleme, güncelleme ve silmenin DB karşılığı |
| src/MTKGOS.WinForms/MainForm.Catalog.cs | Düğmeleri servise bağlayan olay kodu |
| src/MTKGOS.WinForms/MainForm.cs | Constructor içinde InitializeCatalog çağrısı |
| src/MTKGOS.WinForms/MainForm.Designer.cs | Kontrol yerleşiminin üretilen kodu |

## Kontrol ve özellik terimleri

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

## Katalog panel yapısı

| Sıra | Kontrol türü | (Name) | Üst öğe | Ayarlar |
| --- | --- | --- | --- | --- |
| 1 | PanelControl | pnlCatalogToolbar | pnlCatalog | Dock=Top, Height=52, BorderStyle=NoBorder |
| 2 | PanelControl | pnlCatalogEditor | pnlCatalog | Dock=Right, Width=320, BorderStyle=NoBorder |

## Üst araç çubuğu — pnlCatalogToolbar

| Kontrol türü | (Name) | Location | Size | Text |
| --- | --- | --- | --- | --- |
| SearchControl | searchParts | 16;10 | 400;32 | Boş |
| SimpleButton | btnNewPart | 432;10 | 140;32 | Yeni Parça |
| SimpleButton | btnRefreshParts | 584;10 | 120;32 | Yenile |

## Açıklama etiketleri — pnlCatalogEditor

| (Name) | Text | Location | Size |
| --- | --- | --- | --- |
| lblEditorTitle | Parça Bilgileri | 16;16 | 288;28 |
| lblCodeCaption | Parça Kodu | 16;56 | 288;24 |
| lblNameCaption | Parça Adı | 16;124 | 288;24 |
| lblCategoryCaption | Kategori | 16;192 | 288;24 |
| lblPriceCaption | Satış Fiyatı (TL) | 16;260 | 288;24 |
| lblCriticalEditorCaption | Kritik Stok Eşiği | 16;328 | 288;24 |

## Giriş alanları — pnlCatalogEditor

| Kontrol türü | (Name) | Location | Size |
| --- | --- | --- | --- |
| TextEdit | txtPartCode | 16;80 | 288;30 |
| TextEdit | txtPartName | 16;148 | 288;30 |
| LookUpEdit | lookUpCategory | 16;216 | 288;30 |
| SpinEdit | spinSalePrice | 16;284 | 288;30 |
| SpinEdit | spinCriticalStock | 16;352 | 288;30 |

## İşlem düğmeleri — pnlCatalogEditor

| (Name) | Text | Location | Size |
| --- | --- | --- | --- |
| btnSavePart | Kaydet | 16;408 | 136;40 |
| btnDeletePart | Sil | 168;408 | 136;40 |

## Ek yerleşim bilgileri

`pnlCatalog`, `pnlContent` altında Dock=Fill, BorderStyle=NoBorder kullanır; çalışma başlangıcında Visible=False değerindedir. `grdParts`, `pnlCatalog` altında Dock=Fill yerleşir. GridView sütunları ve veri kaynağı kodla oluşturulur. Kaydet düğmesi seçili kayıtta Güncelle davranışına geçer; parça kodu salt okunur olur. Yeni Parça girişleri temizler. Sayısal alanların sınırları ve LookUpEdit kategorileri kodda atanır. LabelControl için AutoSizeMode=None, editörlerin serbest yüksekliği için AutoHeight=False kullanılır; Font.Size punto, Size piksel cinsindendir.

## Doğrulama senaryoları

| Senaryo | Beklenen davranış |
| --- | --- |
| FLT-001 / Yağ filtresi / Filtre / 125,50 TL / kritik eşik 5 | Yeni kayıt görünür; başlangıç stoğu 0 ve kritik durumu doğrudur |
| Kod, ad veya kategori araması | Eşleşen kayıtlar listelenir; arama temizlenince bütün liste görünür |
| Fiyatın 150,75 TL olarak güncellenmesi | Aynı kayıt yeni fiyatı gösterir |
| Boş veya yinelenen kod; seçilmemiş kategori | Anlamlı uyarı; yeni kayıt oluşmaz |
| Uygulamanın yeniden açılması | FLT-001 ve güncel fiyatı korunur |
| Kullanılmamış SIL-001 kaydının silinmesi | Yalnızca seçili kayıt silinir |
| Stok/hareket geçmişi bulunan parçanın silinmesi | Silme reddedilir |

## İşleyiş ve kavramlar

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

## Başlık görünürlüğü düzeltmesi

18 Aralık'ta neden koddan doğrulandı: `pnlNavigation` içindeki boş `panelControl2`, `lblBrand` ve `lblTagline` kontrollerini kapatıyordu. Hiçbir iş kodunun kullanmadığı bu panel ve formdaki kullanılmayan küçük `panelControl1` kaldırıldı. İki başlık için açık zemine uygun `Appearance.ForeColor=Black` ve `Appearance.Options.UseForeColor=True` kaydedildi. Düzeltme Designer dosyasında olduğu için hem tasarımda hem çalışma sırasında uygulanır.

## Teknik doğrulama

İlk hazırlıkta 6 alan modeli ve 7 SQLite senaryosu çalıştırılmış, Windows hedefli çözüm Mac üzerinde derlenmiştir. Bu sayılar ilk katalog paketine aittir; güncel sonuçlar [doğrulama kaydındadır](07-dogrulama-kaydi.md). Otomatik testler canlı Windows UI doğrulaması yerine geçmez. Migration uygulama başlangıcında şemayı günceller; üretimde birden fazla istemcinin aynı anda migration uygulaması ayrıca tasarım gerektirir.

```sh
dotnet run --project tests/MTKGOS.Domain.Scenarios
dotnet run --project tests/MTKGOS.Infrastructure.Scenarios
dotnet tool restore
dotnet ef migrations has-pending-model-changes --project src/MTKGOS.Infrastructure
```

## Kaynaklar

- [EF Core migration yaklaşımı](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/)
- [SQLite sağlayıcı sınırlamaları](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations)
- [DevExpress GridView: seçili satır](https://docs.devexpress.com/WindowsForms/DevExpress.XtraGrid.Views.Base.ColumnView.GetFocusedRow)
- [DevExpress editör doğrulama metodu](https://docs.devexpress.com/WindowsForms/DevExpress.XtraEditors.BaseEdit.DoValidate)
