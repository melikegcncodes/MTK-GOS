# 4. gün: Araç modelleri ve parça uyumluluğu

Bu günün tamamı bu belgededir. Yeni bir proje veya form açmayacaksın. Mevcut `MainForm.cs [Design]` üzerinde, önceki ekranların yanına bir sayfa ekleyeceksin. Domain, servis, EF Core eşlemeleri, migration ve form olaylarının kodları hazırdır; C# kodunu tekrar yapıştırma.

Bugünün sonucu: araç modeli ekleme/güncelleme/silme; parçayı araç, motor ve yıl aralığına bağlama; ilişkileri listeleme/arama/filtreleme; yinelenen/çakışan kayıt ve ilişkili silme koruması. Stok ve eski satış bilgileri aynı veritabanında korunur.

## 1. Şu ana kadar ne tamamlandı, hocanın şartları ne durumda?

3. günün müşteri/tedarikçi ve çok satırlı satış temel kapsamı tamamlandı. Kullanıcının sağladığı gerçek görüntülerde M001 müşterisi, T001 tedarikçisi, 3 × 100 + 2 × 50 = 400 TL sepet, aynı toplamlı satış detayı ve son kayıt sırasında yetersiz stok uyarısı görülüyor. Bunlar kullanıcı tarafından yürütülen denemelerdir. Otomatik veritabanı testleri ayrıca kısmi stok düşüşü olmamasını, geçmiş fiyatı, yeniden gönderilen isteği ve migration ile veri korumayı denetler.

Önceki görüntüde küçük bir deneme verisi düzeltmesi var: `demo@example.test` Telefon alanına yazılmış. Müşteriler → M001 satırı → sağdaki Telefon'u boşalt → E-posta'ya `demo@example.test` yaz → Güncelle. Bunu yeni uyumluluk tasarımından önce düzelt; satış geçmişini silme.

| Föyün şartı | Projedeki karşılığı | Durum |
|---|---|---|
| Visual Studio 2026, C#, Windows Forms | Windows'taki çözüm; `net10.0-windows` hedefi | Kullanılıyor |
| DevExpress | `XtraForm`, `PanelControl`, `GridControl/GridView`, `LookUpEdit`, `TextEdit`, `SpinEdit`, `SimpleButton` | Gerçek DevExpress bileşenleri kullanılıyor |
| Access dışı ilişkisel DB | SQLite; EF Core 10.0.16; foreign key, migration | Kullanılıyor; SQLite föyde açıkça kabul ediliyor |
| CRUD ve birden fazla ilişkili tablo | Parça, müşteri/tedarikçi; stok/satış; bugün araç ve uyumluluk | Uygulanıyor |
| OOP, interface, soyut sınıf, koleksiyon, hata yönetimi | `Entity`, `BusinessContact → Customer/Supplier`, `IPartCatalog`, `ICompatibilityService`, sepet ve iş kuralları | Kullanılıyor; raporda örnekleri açıklanacak |
| GitHub, düzenli commit, README | Gerçek geliştirme geçmişi ve çalıştırma belgesi | Devam ediyor; hocanın repo erişimi teslimde kontrol edilecek |
| Uygulama içi yapay zekâ | Gerçek model çağrısı, yanıt gösterimi ve bağlantı hatası yönetimi | **Henüz tamamlanmadı; sonraki aşamanın zorunlu işi** |
| Yazılı rapor, sunum/demo | Föyün sekiz rapor başlığı, gerçek görüntüler, canlı anlatım | Son aşamada tamamlanacak |
| Bireysel çalışma ve konu başına en fazla 3 kişi | Konu listesi ve öğrencinin kodu açıklaması | Sınıf listesini öğrenci doğrulayacak |
| AI yardımını belirtme | README'de kod yardımı beyanı; raporda da belirtilecek | Sürdürülüyor |

Föyün kapak, 2.5 ve rubrik bölümleri AI'ı zorunlu sayıyor; bölüm 5'teki opsiyonel ifadesine dayanıp AI'ı atlamıyoruz. Kod hazırlamada AI desteği almak ile uygulamanın gerçek bir modele bağlanması ayrı konulardır. API anahtarıyla bir bulut modeli çağırmak föyde kabul edilen bir yöntemdir. Anahtar sohbet veya GitHub'a konmayacak.

**Takvim güncellemesi:** İlk plandaki araç uyumluluğu bu güne kaldığı için 4. günü bu modüle ayırıyoruz. Sonraki paket canlı AI entegrasyonu; ardından rapor, temiz kurulum, öğretmen erişimi ve demo kontrolleri olacak. Araç uyumluluğu bitince projenin bütün teslim şartlarının tamamlandığını söylemeyeceğiz.

## 2. Önce güncel kodu al

1. Çalışan uygulamayı kapat veya Visual Studio'da **Debug → Stop Debugging** seç.
2. **Ctrl + Shift + S** ile açık dosyaları kaydet.
3. **Git → Git Changes** aç. Kendi bekleyen tasarım değişikliklerin varsa onları anlamlı mesajla commit et. Veritabanı dosyasını ekleme.
4. **Git → Pull** seç. Güncel kodda `MainForm.Compatibility.cs` ve `VehicleCompatibility` migration'ı gelecek.
5. Merge/çakışma uyarısı çıkarsa dosyanın bir tarafını rastgele seçme; o ekranda durup durumu paylaş. `Reset`, `Discard All` veya force push kullanma.
6. **Build → Build Solution** seç. Tasarım henüz eklenmemiş olsa bile kod derlenir. Araç Uyumluluğu düğmesi bu aşamada eksik kontrol listesi gösterebilir; bu, aşağıdaki tasarımın henüz bitmediği anlamına gelir.
7. Solution Explorer'da **MTKGOS.WinForms → MainForm.cs → sağ tık → View Designer** aç. `MainForm.Compatibility.cs` dosyasını Designer ile açmaya çalışma; o, iş akışı kodudur.

Migration uygulama açılınca mevcut veritabanına iki yeni tablo ekler. DB'yi silme, yeni boş DB oluşturma ve eski kayıtları yeniden yazma gerekmiyor. Testler çalışan DB'n yerine geçici dosyalar kullanır.

## 3. Kontrolleri nasıl ekleyeceksin?

1. **View → Other Windows → Document Outline** aç. Ağaçta `MainForm` görünmeli; başka bir kod dosyasının metotları görünüyorsa önce form tasarımına tıkla.
2. `MainForm` satırını genişletip `pnlContent` seç. Bu, soldaki menü ve üst başlık dışındaki ana içerik alanıdır.
3. **View → Toolbox** aç. İstenen türü arat. **Önce Document Outline'da hedef paneli seç, sonra Toolbox'taki kontrol sonucuna çift tıkla.** Sürüklemek zorunda değilsin.
4. Yeni kontrolü seçip **F4** ile Properties aç. **(Name)** kodun kullandığı addır; **Text** ekrandaki yazıdır. İkisini karıştırma.
5. Yanlış panelin içine eklendiyse yeni kontrolü Outline'dan seç → **Ctrl + X** → doğru hedef paneli seç → **Ctrl + V**. Mevcut eski ekranları yeniden adlandırma.
6. Toolbox'taki kontrol adına çift tıklamak kontrol ekler. Tasarım ekranındaki mevcut bir kontrole çift tıklamak olay metodu oluşturabilir; olayları kod zaten bağlıyor.

`Location = X;Y`, `Size = genişlik;yükseklik`. Properties'te Size'ın yanındaki oku açarak Width/Height'ı ayrı girebilirsin. Dock seçim kutusunda orta alan Fill, üst Top, alt Bottom, sağ kenar Right'tır.

Yeni ana panel eski sayfanın arkasında kalırsa Outline'da `pnlCompatibility` seç → tasarımda sağ tık → **Bring to Front / Öne Getir**. Tasarım yaparken seçili ana paneli görünür tut; yanlışlıkla eski kataloğun üstüne kontrol eklememek için her eklemeden önce Outline'daki hedefi kontrol et.

**LabelControl:** Boyut yazmadan önce `AutoSizeMode = None` yap. **TextEdit/LookUpEdit/SpinEdit/SearchControl:** Yükseklik tekrar 20 oluyorsa Properties listesindeki **Properties** satırını genişlet → `AutoHeight=False` → Size'ı gir. Font değiştirmek bu modül için şart değil.

**LookUpEdit:** Text aramana ve seçenek yazmana gerek yok. `EditValue` değerini boş bırak; model ve parçaları kod yükler. `SearchLookUpEdit` yerine tam olarak `LookUpEdit` seç.

## 4. Ekranın yerleşimi

Üstte arama ve filtre şeridi; onun altında solda uyumluluk listesi, sağda eşleştirme formu; en altta solda araç modelleri listesi, sağda araç kartı formu bulunacak.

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

`pnlCompatibility`, `pnlContent` altında eski katalog/stok/müşteri/satış panelleriyle aynı seviyede olmalı. **Üst liste uyumluluğu; alt liste aracın marka/model kartını düzenlemek içindir.** Bu yüzden iki ayrı Kaydet/Güncelle ve Sil düğmesi olacak.

### 4.1. PanelControl'leri bu sırayla ekle

Hepsi DevExpress **PanelControl**. Her birinde `BorderStyle=NoBorder` yap.

| Sıra | (Name) | İçine ekleneceği panel | Dock | Boyut |
|---|---|---|---|---|
| 1 | pnlCompatibility | pnlContent | Fill | Otomatik |
| 2 | pnlCompatibilityToolbar | pnlCompatibility | Top | Height=52 |
| 3 | pnlVehicleCatalog | pnlCompatibility | Bottom | Height=240 |
| 4 | pnlVehicleEditor | pnlVehicleCatalog | Right | Width=360 |
| 5 | pnlVehicleList | pnlVehicleCatalog | Fill | Otomatik |
| 6 | pnlCompatibilityBody | pnlCompatibility | Fill | Otomatik |
| 7 | pnlCompatibilityEditor | pnlCompatibilityBody | Right | Width=360 |

Sağa dock edilen panelde yalnızca **Width=360** önemlidir; Height otomatik değişir. Alt bölümde yalnızca **Height=240** önemlidir. Tasarlarken `pnlCompatibility.Visible=True` olabilir. Diğer alt panelleri gizleme; bütün ekran tamamlanınca yalnızca ana `pnlCompatibility` için False yapacağız. Kod da çalışma başlangıcında bu sayfayı gizleyip menüden açar.

### 4.2. Üst şerit

Aşağıdakilerin **hepsi `pnlCompatibilityToolbar` içinde**, Dock=None:

| Toolbox türü | (Name) | Text / başlangıç | Location | Size |
|---|---|---|---|---|
| SearchControl | searchCompatibility | Boş | 16;10 | 300;32 |
| LookUpEdit | lookUpVehicleFilter | Elle girme | 332;10 | 250;32 |
| LabelControl | lblCompatibilityYearFilterCaption | Yıl (0=tümü) | 598;14 | 96;24 |
| SpinEdit | spinCompatibilityFilterYear | 0 | 700;10 | 80;32 |
| SimpleButton | btnNewCompatibility | Yeni Uyumluluk | 800;10 | 150;32 |
| SimpleButton | btnRefreshCompatibility | Yenile | 966;10 | 110;32 |
| SimpleButton | btnClearCompatibilityFilters | Filtreleri Temizle | 1092;10 | 138;32 |

Arama; parça kodu/adı, marka, model ve motorda çalışır. Araç filtresinde bir model seçildiğinde yalnızca onun eşleştirmeleri görünür. Yıl filtresindeki **0 bütün yıllar** anlamına gelir. Örneğin 2018 yazarsan 2018'i kapsayan kayıtlar görünür. Filtreleri Temizle, üç filtreyi birlikte sıfırlar. Filtre değiştirmek DB kaydını silmez.

### 4.3. Sağ üstteki uyumluluk formu: açıklama yazıları

Her satır **LabelControl**, hedef **`pnlCompatibilityEditor`**, `AutoSizeMode=None`, Dock=None:

| (Name) | Text | Location | Size |
|---|---|---|---|
| lblCompatibilityEditorTitle | Parça - Araç Eşleştirme | 16;10 | 328;28 |
| lblCompatibilityPartCaption | Parça | 16;44 | 328;22 |
| lblCompatibilityVehicleCaption | Araç Modeli | 16;104 | 328;22 |
| lblCompatibilityEngineCaption | Motor Bilgisi | 16;164 | 328;22 |
| lblCompatibilityYearFromCaption | İlk Yıl | 16;224 | 152;22 |
| lblCompatibilityYearToCaption | Son Yıl | 192;224 | 152;22 |
| lblCompatibilityHint | İlk ve son yıl aralığa dahildir. | 16;356 | 328;24 |

### 4.4. Sağ üstteki giriş alanları ve düğmeler

Hedef yine **`pnlCompatibilityEditor`**, Dock=None. Açıklama etiketlerinin yerine bunları koyma; bunlar ayrı kontrollerdir.

| Tür | (Name) | Text / başlangıç | Location | Size |
|---|---|---|---|---|
| LookUpEdit | lookUpCompatibilityPart | Elle girme | 16;66 | 328;30 |
| LookUpEdit | lookUpCompatibilityVehicle | Elle girme | 16;126 | 328;30 |
| TextEdit | txtCompatibilityEngine | Boş | 16;186 | 328;30 |
| SpinEdit | spinCompatibilityYearFrom | 2015 | 16;246 | 152;30 |
| SpinEdit | spinCompatibilityYearTo | 2020 | 192;246 | 152;30 |
| SimpleButton | btnSaveCompatibility | Kaydet | 16;302 | 152;40 |
| SimpleButton | btnDeleteCompatibility | Sil | 192;302 | 152;40 |

Motor metnini sen girersin; örneğin **Demo 1.6**. Yıl alanları 1900–2100 aralığındadır ve başlangıç bitişten büyük olamaz. Üst listede bir satırı seçince alanlar dolar, Kaydet düğmesi Güncelle olur. Yeni ilişki eklemeden önce üst şeritte Yeni Uyumluluk seç.

### 4.5. Sağ alttaki araç kartı: açıklamalar

Hedef **`pnlVehicleEditor`**. Hepsi LabelControl, AutoSizeMode=None, Dock=None:

| (Name) | Text | Location | Size |
|---|---|---|---|
| lblVehicleEditorTitle | Araç Modeli | 16;8 | 328;28 |
| lblVehicleBrandCaption | Marka | 16;40 | 328;22 |
| lblVehicleModelCaption | Model | 16;100 | 328;22 |
| lblVehicleEditorHint | Yeni kart için Yeni Araç düğmesini kullan. | 16;216 | 328;20 |

### 4.6. Sağ alttaki araç girişleri ve düğmeler

Hedef **`pnlVehicleEditor`**, Dock=None:

| Tür | (Name) | Text / başlangıç | Location | Size |
|---|---|---|---|---|
| TextEdit | txtVehicleBrand | Boş | 16;64 | 328;30 |
| TextEdit | txtVehicleModel | Boş | 16;124 | 328;30 |
| SimpleButton | btnNewVehicle | Yeni Araç | 16;176 | 104;36 |
| SimpleButton | btnSaveVehicle | Kaydet | 128;176 | 104;36 |
| SimpleButton | btnDeleteVehicle | Sil | 240;176 | 104;36 |

Araç kartını buradan oluşturursun; kaydedilen model üstteki araç seçim listelerine gelir. Alt listeden bir aracı seçersen yalnızca bu alt form düzenleme moduna geçer. Araç kartını güncellemek üstteki uyumluluk Kaydet düğmesiyle yapılmaz.

### 4.7. İki tabloyu ekle

1. Document Outline'da **pnlVehicleList** seç. Toolbox'tan **LabelControl** ekle: `(Name)=lblVehicleListTitle`, `Text=Araç Modelleri`, `AutoSizeMode=None`, `Dock=Top`, `Size → Height=28`.
2. Yine **pnlVehicleList** seç. **GridControl** ekle: `(Name)=grdVehicles`, `Dock=Fill`. Otomatik gelen GridView adını değiştirmek zorunda değilsin.
3. Document Outline'da **pnlCompatibilityBody** seç. **GridControl** ekle: `(Name)=grdCompatibility`, `Dock=Fill`.
4. GridControl kullan; GridView tek başına Toolbox'tan bir ana tablo gibi eklenmez. Her iki GridControl'ün MainView değeri GridView olmalı.
5. DataSource ve sütunları elle doldurma. Kod Marka/Model ve Parça/Araç/Motor/Yıl sütunlarını oluşturacak; Id ve Version gibi teknik alanları gizleyecek.
6. Ağaçta `grdCompatibility` ile `pnlCompatibilityEditor` aynı seviyede; `grdVehicles` ile `lblVehicleListTitle` aynı seviyede olmalı.

**Dock sırasını son kez düzelt:** Outline'dan sırayla `pnlCompatibilityBody`, `pnlVehicleList`, `grdCompatibility` ve `grdVehicles` seçip her biri için **Bring to Front / Öne Getir** uygula. Her işlem yalnızca o kontrolün kendi kardeşleri arasındaki sırasını değiştirir. Böylece Fill alanı üst/alt/sağ panelin kalan alanını kullanır. Ağaçta aynı ebeveyn altındaki sıra şu olmalı: ana sayfada Body → VehicleCatalog → Toolbar; üst gövdede grdCompatibility → Editor; alt bölümde VehicleList → VehicleEditor; araç listesinde grdVehicles → başlık. Üst şerit veya sağ form gizlenirse önce bu sırayı ve ebeveyni kontrol et; kontrolleri yeniden oluşturma.

## 5. İlk çalıştırma

1. Outline'da **pnlCompatibility** seç → F4 → **Visible=False**. Alt bölüm olan `pnlVehicleCatalog` veya araç/uyumluluk editörlerini gizleme.
2. **Ctrl + Shift + S**.
3. **Build → Build Solution**. Hata varsa önce Error List'teki gerçek hatayı incele. DevExpress trial/lisans uyarısı, C# derleme hatasıyla aynı şey değildir.
4. **F5** ile çalıştır. Uygulama Genel Bakış ile açılmalı.
5. Soldan **Araç Uyumluluğu** seç. Üstte eşleştirmeler, altta araç modelleri görünecek. İlk açılışta iki liste de boş olabilir; model bilgisi senin kayıtlarınla oluşur.
6. Eksik kontrol uyarısı varsa listedeki ad ve türü tablolara göre kontrol et. Örneğin Text'i Kaydet olan bir düğmenin `(Name)` değeri `simpleButton1` kalmışsa kod onu bulamaz.

## 6. Bütün canlı denemeler

Deneme verileri sentetiktir; gerçek bir üretici kataloğundan doğrulanmış araç/parça uyumluluğu oldukları iddia edilmez. Araçta görünmeyen bir parça, yalnızca bu uygulamada ilgili eşleştirme bulunamadığını gösterir.

### 6.1. Üç araç kartı oluştur

Sağ alt formda Yeni Araç seçip sırasıyla kaydet:

| Marka | Model | Amaç |
|---|---|---|
| DEMO | Araç-A | Birinci model |
| DEMO | Araç-B | İkinci model |
| DEMO | Geçici Araç | İlişkisiz silme denemesi |

Alt listede üç kayıt görünmeli. `demo` / `araç-a` ile aynı modeli tekrar oluşturmayı dene: yinelenen kayıt reddedilmeli. Boş marka veya boş model de reddedilmeli. Araç-B satırını seçip modelini Araç-B Güncel yap, alttaki Güncelle'ye bas; yeni satır oluşturulmadan aynı kart güncellenmeli. İstersen tekrar Araç-B yap.

### 6.2. Üç ilişki ekle

Daha önceki DEMO-A ve DEMO-B parçalarını kullanabilirsin. Stoklarının sıfır olması eşleştirmeye engel değildir; bu ekran stok hareketi oluşturmaz.

Her ilişki için **Yeni Uyumluluk** seç; sağ üst alanları doldur; **sağ üstteki Kaydet** düğmesine bas:

| Parça | Araç | Motor | İlk yıl | Son yıl |
|---|---|---|---|---|
| DEMO-A | DEMO / Araç-A | Demo 1.6 | 2015 | 2020 |
| DEMO-B | DEMO / Araç-A | Demo 1.6 | 2015 | 2020 |
| DEMO-A | DEMO / Araç-B | Demo 1.6 | 2015 | 2020 |

Üst listede üç satır görünmeli. Bu, **bir parçanın birden fazla araca, bir aracın birden fazla parçaya** bağlanmasını gösterir. Kaydetme sonrası filtreler, kaydın görünmesi için otomatik temizlenir.

### 6.3. Araç, yıl ve arama filtresi

1. Üst şeritteki araç filtresinden Araç-A seç: iki ilişki görünmeli.
2. Yıla 2018 yaz: iki ilişki görünmeli.
3. 2015 ve 2020'yi ayrı ayrı dene: uç yıllar da dahil olduğundan iki ilişki görünmeli.
4. 2014 veya 2021 yaz: bu üç kayıt için sonuç boş olmalı.
5. Yılı 0 yap: bütün yıllar gelir. Araç-A filtresi hâlâ varsa yalnızca onun kayıtları gelir.
6. Aramaya DEMO-B yaz: o parçanın uygun kaydı görünmeli. Motor veya model adından bir bölümle de ara.
7. **Filtreleri Temizle**: üç satır yeniden görünmeli.

### 6.4. Çakışan yıl ve farklı motor

1. Yeni Uyumluluk ile DEMO-A / Araç-A / Demo 1.6 / 2015–2020'yi tekrar eklemeyi dene: reddedilmeli.
2. Aynı parça/araç/motorda **2018–2022** dene: yıllar çakıştığı için reddedilmeli.
3. **2020–2022** de reddedilir; 2020 ilk kayıtta zaten dahildir.
4. **2021–2024** eklenebilir; önceki kaydın bitişinden sonraki yıldır.
5. Motoru **Demo 2.0** yaparsan 2015–2020 aynı araç/parça için ayrı bir motor kaydı olarak eklenebilir.
6. Boş motor ve ilk yıl 2022 / son yıl 2018 ile hatalı aralık dene: kaydedilmemeli.

Bir parça aynı araçta gerçekten farklı motorlara uyabiliyorsa bunu ayrı ilişkiyle gösteriyoruz. Motor alanı yalnızca sayı değildir; metin olarak motor sürümünü de taşıyabilir.

### 6.5. Üst ilişkiyi güncelle ve sil

Üstten ilk 2015–2020 kaydını seç. Son yılı 2019 yapıp sağ üst Güncelle'ye bas. Yeni satır oluşmadan aynı ilişki değişmeli. Sonra tekrar 2020'ye döndürebilirsin. Çakışan bir aralığa güncellemeyi denersen eski kayıt korunmalı.

Üst listeden DEMO-B / Araç-A kaydını seç → sağ üst **Sil** → onayla. Yalnızca ilişki kalkmalı. Parça Kataloğu'ndaki DEMO-B ve alt araç listesindeki Araç-A durmalı; stok değerleri değişmemeli. Son görüntü için ilişkiyi tekrar ekleyebilirsin.

### 6.6. İlişkili silme koruması

1. Alt araç listesinden Araç-A seç → **sağ alttaki Sil**: bağlı ilişkileri olduğu için silme reddedilmeli.
2. Geçici Araç'ı seç → sağ alttaki Sil: ilişkisiz kart silinebilmeli.
3. Parça korumasını ayrı göstermek için Parça Kataloğu'nda **UYUM-SIL** koduyla stok/hareket geçmişi olmayan geçici bir parça ekle.
4. Bu parçayı Araç-B'ye bağla. Katalogdan parçayı silmeyi dene: uyumluluk ilişkisi nedeniyle engellenmeli.
5. Önce üst listeden bu ilişkiyi kaldır, sonra parçayı katalogdan sil: kullanılmamış parça silinebilmeli.

Mevcut DEMO-A/B satış geçmişine sahip olabilir; onları silmeye çalışmak öncelikle stok/geçmiş korumasını gösterir. Bu nedenle yalnızca uyumluluk korumasını sınamak için ayrı UYUM-SIL parçası kullanıyoruz.

### 6.7. Kalıcılık ve sayfalar arasında geçiş

Uygulamayı kapatıp yeniden aç. Araçlar ve ilişkiler durmalı. Genel Bakış → Araç Uyumluluğu → Parça Kataloğu → Müşteriler → Satışlar arasında geçiş yap; tek sayfa görünmeli ve üst başlık değişmeli. Önceki 400 TL satışın detayı ve mevcut stokların da yerinde olduğunu kontrol et. Uyumluluk ekleme/güncelleme/silme stok düşürmez veya yeni satış oluşturmaz.

İki farklı uygulama penceresinde aynı kaydı düzenlersen eski sürümün kaydı üzerine yazması engellenir; uyarıdan sonra Yenile'ye basıp satırı yeniden seç. Bu deneme ek ileri kontrol olarak yapılabilir.

## 7. Bitirme ölçütü ve görüntüler

Bu beş gerçek görüntüyü al: araç listesiyle birlikte üç ilişkili ana ekran; araç/yıl filtresi sonucu; çakışan yıl uyarısı; ilişkili araç silme uyarısı; güncellenmiş bir uyumluluk kaydı. Bunları mevcut masaüstü ekran arşivine ekleyeceğiz.

4. gün; araç ve ilişki CRUD, filtre, çakışma, ilişki koruması, kalıcılık ve sayfa geçişi denemeleri geçince tamamlanır. Tasarımın derlenmesi tek başına bu denemelerin geçtiği anlamına gelmez.

Uygulamayı kapat → Ctrl + Shift + S → Git Changes. Yeni tasarım kaynakları için mesaj:

```text
feat: arac uyumlulugu ekranini tasarla ve dogrula
```

Commit All → Push. Yalnızca DB deneme verisi değiştiyse yeni kaynak commit'i gerekmez. MainForm.Designer.cs ve gerekli kaynak değişiklikleri kaydedilmeli; `.db` dosyaları Git'e eklenmemeli.

## 8. Neyi neden yaptık? Sunumda nasıl açıklarsın?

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

Hazır kod dosyaları: Domain'da VehicleModel.cs ve PartVehicleCompatibility.cs; Application'da ICompatibilityService.cs; Infrastructure'da EfCompatibilityService.cs ve VehicleCompatibility migration'ı; WinForms'ta MainForm.Compatibility.cs. Mevcut menü, sayfa geçişi ve parça silme koruması da yeni modüle bağlandı.

Hazırlıkta 9/9 alan modeli ve 40/40 gerçek geçici SQLite senaryosu geçmiştir. Migration/model uyumu kontrol edilmiştir. Bu sonuçlar yeni ekranın senin Windows tasarımında canlı olarak denendiği anlamına gelmez; yukarıdaki kabul denemelerini sen yapacaksın.
