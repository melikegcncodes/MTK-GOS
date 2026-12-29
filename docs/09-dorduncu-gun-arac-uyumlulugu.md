# Araç modelleri ve parça uyumluluğu: teknik tasarım

Araç kartları marka/model bilgisini, uyumluluk ilişkileri parça/araç/motor ve yıl aralığını saklar. Domain, EF eşlemeleri, migration ve form olayları kodda bulunur. Mevcut stok ve satış verileri korunur. Designer ekranındaki 21 gerekli kontrol, ebeveynler ve Dock sırası 21 Aralık 2026'da doğrulandı; kalıcı DB'de 3 araç ve 3 ilişki görüldü. Bütün canlı UI kabul senaryoları henüz bağımsız olarak gözlenmedi. Sentetik eşleştirmeler gerçek üretici uyumluluk kataloğu değildir.

## Proje gereksinimleri ve durum

| Föyün şartı | Projedeki karşılığı | Durum |
|---|---|---|
| Visual Studio 2026, C#, Windows Forms | Windows'taki çözüm; `net10.0-windows` hedefi | Kullanılıyor |
| DevExpress | `XtraForm`, `PanelControl`, `GridControl/GridView`, `LookUpEdit`, `TextEdit`, `SpinEdit`, `SimpleButton` | Gerçek DevExpress bileşenleri kullanılıyor |
| Access dışı ilişkisel DB | SQLite; EF Core 10.0.16; foreign key, migration | Kullanılıyor; SQLite föyde açıkça kabul ediliyor |
| CRUD ve birden fazla ilişkili tablo | Parça, müşteri/tedarikçi; stok/satış; araç ve uyumluluk | Uygulanıyor |
| OOP, interface, soyut sınıf, koleksiyon, hata yönetimi | `Entity`, `BusinessContact → Customer/Supplier`, `IPartCatalog`, `ICompatibilityService`, sepet ve iş kuralları | Kullanılıyor; somut kod örnekleri mevcut |
| GitHub, düzenli commit, README | Gerçek geliştirme geçmişi ve çalıştırma belgesi | Geliştirme geçmişi mevcut; öğretmen erişimi teslim gereksinimi |
| Uygulama içi yapay zekâ | Stok asistanı, OpenAI yanıtı ve bağlantı hatalarının yönetimi | Windows’ta 29 Aralık 2026’da aldığım [canlı yanıtı](screenshots/canli-ai-2026-12-29/01-canli-yanit.png) rapora Şekil 14 olarak ekledim. |
| Yazılı rapor, sunum/demo | Föydeki başlıklar ve uygulama ekranları | Raporu [Word](MTK-GOS%20Proje%20Raporu.docx) ve [PDF](MTK-GOS%20Proje%20Raporu.pdf) olarak hazırladım. |
| Bireysel çalışma ve konu başına en fazla 3 kişi | Projemin konusunu ve kodun işleyişini açıklamam | Konu dağılımı sınıf listesinden kontrol edilir. |
| Yapay zekâ kullanım beyanı | Geliştirme desteği ve uygulamadaki stok asistanı | Her ikisini de [README’de](../README.md) ve raporun “Yapay Zekâ Kullanım Beyanı” bölümünde açıkladım. |

## Panel yapısı

| Sıra | (Name) | Üst öğe | Dock | Boyut |
|---|---|---|---|---|
| 1 | pnlCompatibility | pnlContent | Fill | Otomatik |
| 2 | pnlCompatibilityToolbar | pnlCompatibility | Top | Height=52 |
| 3 | pnlVehicleCatalog | pnlCompatibility | Bottom | Height=240 |
| 4 | pnlVehicleEditor | pnlVehicleCatalog | Right | Width=360 |
| 5 | pnlVehicleList | pnlVehicleCatalog | Fill | Otomatik |
| 6 | pnlCompatibilityBody | pnlCompatibility | Fill | Otomatik |
| 7 | pnlCompatibilityEditor | pnlCompatibilityBody | Right | Width=360 |

## Araç çubuğu — pnlCompatibilityToolbar

| Toolbox türü | (Name) | Text / başlangıç | Location | Size |
|---|---|---|---|---|
| SearchControl | searchCompatibility | Boş | 16;10 | 300;32 |
| LookUpEdit | lookUpVehicleFilter | Veritabanından | 332;10 | 250;32 |
| LabelControl | lblCompatibilityYearFilterCaption | Yıl (0=tümü) | 598;14 | 96;24 |
| SpinEdit | spinCompatibilityFilterYear | 0 | 700;10 | 80;32 |
| SimpleButton | btnNewCompatibility | Yeni Uyumluluk | 800;10 | 150;32 |
| SimpleButton | btnRefreshCompatibility | Yenile | 966;10 | 110;32 |
| SimpleButton | btnClearCompatibilityFilters | Filtreleri Temizle | 1092;10 | 138;32 |

## Uyumluluk açıklamaları — pnlCompatibilityEditor

| (Name) | Text | Location | Size |
|---|---|---|---|
| lblCompatibilityEditorTitle | Parça - Araç Eşleştirme | 16;10 | 328;28 |
| lblCompatibilityPartCaption | Parça | 16;44 | 328;22 |
| lblCompatibilityVehicleCaption | Araç Modeli | 16;104 | 328;22 |
| lblCompatibilityEngineCaption | Motor Bilgisi | 16;164 | 328;22 |
| lblCompatibilityYearFromCaption | İlk Yıl | 16;224 | 152;22 |
| lblCompatibilityYearToCaption | Son Yıl | 192;224 | 152;22 |
| lblCompatibilityHint | İlk ve son yıl aralığa dahildir. | 16;356 | 328;24 |

## Uyumluluk girişleri — pnlCompatibilityEditor

| Tür | (Name) | Text / başlangıç | Location | Size |
|---|---|---|---|---|
| LookUpEdit | lookUpCompatibilityPart | Veritabanından | 16;66 | 328;30 |
| LookUpEdit | lookUpCompatibilityVehicle | Veritabanından | 16;126 | 328;30 |
| TextEdit | txtCompatibilityEngine | Boş | 16;186 | 328;30 |
| SpinEdit | spinCompatibilityYearFrom | 2015 | 16;246 | 152;30 |
| SpinEdit | spinCompatibilityYearTo | 2020 | 192;246 | 152;30 |
| SimpleButton | btnSaveCompatibility | Kaydet | 16;302 | 152;40 |
| SimpleButton | btnDeleteCompatibility | Sil | 192;302 | 152;40 |

## Araç açıklamaları — pnlVehicleEditor

| (Name) | Text | Location | Size |
|---|---|---|---|
| lblVehicleEditorTitle | Araç Modeli | 16;8 | 328;28 |
| lblVehicleBrandCaption | Marka | 16;40 | 328;22 |
| lblVehicleModelCaption | Model | 16;100 | 328;22 |
| lblVehicleEditorHint | Yeni kart için Yeni Araç düğmesini kullan. | 16;216 | 328;20 |

## Araç girişleri — pnlVehicleEditor

| Tür | (Name) | Text / başlangıç | Location | Size |
|---|---|---|---|---|
| TextEdit | txtVehicleBrand | Boş | 16;64 | 328;30 |
| TextEdit | txtVehicleModel | Boş | 16;124 | 328;30 |
| SimpleButton | btnNewVehicle | Yeni Araç | 16;176 | 104;36 |
| SimpleButton | btnSaveVehicle | Kaydet | 128;176 | 104;36 |
| SimpleButton | btnDeleteVehicle | Sil | 240;176 | 104;36 |

## Sentetik araç verileri

| Marka | Model | Amaç |
|---|---|---|
| DEMO | Araç-A | Birinci model |
| DEMO | Araç-B | İkinci model |
| DEMO | Geçici Araç | İlişkisiz silme denemesi |

## Sentetik ilişki verileri

| Parça | Araç | Motor | İlk yıl | Son yıl |
|---|---|---|---|---|
| DEMO-A | DEMO / Araç-A | Demo 1.6 | 2015 | 2020 |
| DEMO-B | DEMO / Araç-A | Demo 1.6 | 2015 | 2020 |
| DEMO-A | DEMO / Araç-B | Demo 1.6 | 2015 | 2020 |

## Kod ve OOP kavramları

| Kod / kavram | Açıklama |
|---|---|
| VehicleModel | Marka/model kartı; aynı araç için her parçada yeniden metin yazmayız |
| PartVehicleCompatibility | Parça ile araç arasındaki çoktan çoğa ilişkinin motor/yıl ayrıntısı |
| Guid Id ve foreign key | İsim değişse bile ilişkiler kimlikle korunur; olmayan araca bağlanamaz |
| private set ve UpdateDetails | İş kuralından geçmeden alanlar değiştirilemez; hatalı giriş eski nesneyi yarım değiştirmez |
| ICompatibilityService / EfCompatibilityService | Form iş akışı ister; EF uygulaması SQLite'a kaydeder. Interface üzerinden çağrı çok biçimliliği gösterir |
| Normalleştirilmiş BrandKey/ModelKey/EngineKey | Görünen ad korunurken boşluk ve harf farkıyla yinelenen kayıt engellenir |
| Yıl aralığı kontrolü | İlk ve son yıl dahil; aynı parça/araç/motorun çakışan aralıkları reddedilir |
| SQLite trigger | İki eşzamanlı istek ön kontrolden geçse bile DB çakışan aralığı yazmaz |
| Version | Eski formda düzenlenen bilginin daha yeni kaydın üzerine yazmasını engeller |
| Migration | Mevcut satış/stok tablolarını silmeden şemaya iki yeni tablo ekler |
| Restrict / ilişkiyi ayrı silme | Bir uyumluluğu kaldırmak araç/parçayı silmez; bağlı kart yanlışlıkla silinmez |
| DTO ve koleksiyonlar | Ekrana gereken satırlar taşınır; UI alan nesnesinin stok setter'ına doğrudan müdahale etmez |

## Yerleşim ve kontrol ayarları

```text
pnlCompatibility
├── pnlCompatibilityToolbar              üst şerit, 52
├── pnlCompatibilityBody                 kalan alan
│   ├── grdCompatibility                 üst liste
│   └── pnlCompatibilityEditor           sağ form, genişlik 360
└── pnlVehicleCatalog                    alt bölüm, yükseklik 240
    ├── pnlVehicleList
    │   ├── lblVehicleListTitle           üst başlık, 28
    │   └── grdVehicles                   alt araç listesi
    └── pnlVehicleEditor                 sağ araç formu, genişlik 360
```

`pnlCompatibility`, pnlContent altında katalog/stok/müşteri/satış ile aynı seviyededir. Üst liste uyumluluğu, alt liste marka/model kartını düzenler; iki ayrı Kaydet/Güncelle ve Sil işlemi vardır. Ana sayfa çalışma başlangıcında gizlidir. Alt paneller görünürdür. PanelControl BorderStyle=NoBorder; etiketler AutoSizeMode=None; editörler AutoHeight=False kullanabilir. LookUpEdit verileri koddan yükler. Location X/Y ve Size genişlik/yükseklik üst öğeye göre piksel cinsindendir.

`lblVehicleListTitle`: pnlVehicleList altında, Text=Araç Modelleri, Dock=Top, Height=28. `grdVehicles`: aynı panelde Dock=Fill. `grdCompatibility`: pnlCompatibilityBody altında Dock=Fill. Her iki tablonun MainView değeri GridView'dır. DataSource/sütunlar koddan oluşur; Id ve Version gizlenir. Dock sırası ana sayfada Body → VehicleCatalog → Toolbar; üst gövdede grdCompatibility → Editor; alt bölümde VehicleList → VehicleEditor; araç listesinde grdVehicles → başlık şeklindedir.

## İş kuralları ve doğrulama senaryoları

| Senaryo | Beklenen davranış |
| --- | --- |
| Aynı marka/modelin harf veya boşluk farkıyla tekrarı | Yinelenen kart reddedilir; boş marka/model reddedilir |
| Araç güncellemesi | Yeni kart oluşturulmadan aynı kimlik korunur |
| Aynı parça farklı araçlara, aynı araç farklı parçalara bağlanması | Çoktan çoğa ilişki |
| Araç-A ve 2018 filtresi | İlgili iki sentetik ilişki görünür |
| 2015 ve 2020 uç yılları | Aralığa dahildir |
| 2014 veya 2021 filtresi | 2015–2020 örnekleri için sonuç boş |
| Yıl 0 | Bütün yıllar; diğer filtreler korunur |
| Arama veya Filtreleri Temizle | Kod/ad/marka/model/motor araması; üç filtre birlikte temizlenir |
| Aynı parça/araç/motorda 2015–2020, 2018–2022 veya 2020–2022 | Çakışma nedeniyle ret |
| Önceki aralıktan sonra 2021–2024 | Çakışma yok; kayıt kabul edilir |
| Farklı motorla aynı yıl aralığı | Ayrı ilişki kabul edilir |
| Boş motor veya 2022–2018 aralığı | Ret; yıllar 1900–2100 aralığında olmalıdır |
| İlişkinin güncellenmesi veya silinmesi | Aynı ilişki güncellenir; silme araç/parçayı ve stoğu etkilemez |
| Bağlı araç veya yalnız uyumluluğu bulunan UYUM-SIL parçasının silinmesi | Foreign key/servis korumasıyla ret |
| İlişkisiz Geçici Araç veya ilişkisi kaldırılmış kullanılmamış parça | Silme kabul edilir |
| Yeniden açılış | Araç, ilişki, eski satış ve stoklar korunur |
| İki pencerede eski sürümle kayıt güncellemesi | Version çakışması; yeni veri üzerine yazılmaz |

Arama ve filtre değişimi DB kaydı silmez. Başarılı ilişki kaydından sonra filtreler temizlenir. Araç kartı alt formdan, uyumluluk üst formdan düzenlenir. Motor alanı metindir. Uyumluluk işlemleri stok hareketi veya satış oluşturmaz.

## Teknik doğrulama

Hazırlıkta 9/9 alan modeli ve 40/40 geçici SQLite senaryosu başarılıdır; migration/model uyumu kontrol edilmiştir. Önceki ContactsAndSales şemasından müşteri, 400 TL satış, 7/3 stok ve dört hareket korunarak yükseltme sınanmıştır. Bu sonuçlar canlı Windows Designer ekranının kabul denemelerinin geçtiği anlamına gelmez. Güncel kanıtlar [doğrulama kaydındadır](07-dogrulama-kaydi.md).

Dosyalar: Domain/Entities/VehicleModel.cs ve PartVehicleCompatibility.cs; Application/Compatibility/ICompatibilityService.cs; Infrastructure/Compatibility/EfCompatibilityService.cs ve VehicleCompatibility migration'ı; WinForms/MainForm.Compatibility.cs. Menü, sayfa geçişi ve parça silme koruması modüle bağlıdır.
