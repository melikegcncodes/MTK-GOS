# Yapay zekâ stok asistanı: teknik tasarım

## Kapsam ve doğrulanmış durum

Yapay zekâ ekranını `MainForm.AI.cs` üzerinden `IStockAdvisor` arayüzüne bağladım. `OpenAiStockAdvisor` sınıfı OpenAI Responses API’ye istek gönderir. Taklit HTTP yanıtlarıyla yapılan 16 testin tamamı geçti. 29 Aralık 2026’da Windows’ta örnek stoklarla **Öneri Al** düğmesini denedim. Asistan önce tükenen fren balatasının, ardından kritik seviyedeki yağ filtresinin tedarik edilmesini önerdi. [Canlı yanıtı](screenshots/canli-ai-2026-12-29/01-canli-yanit.png) rapora Şekil 14 olarak ekledim.

AI servisi stok/satış yazan metot içermez. Öneriler otomatik satın alma veya talep tahmini değildir. Katalog her istek öncesinde yeniden okunur. Yanıt kaynak veri anıyla birlikte gösterilir; veri yenilenince eski yanıt temizlenir. Başka sayfaya geçişte veya form kapanışında bekleyen istek iptal edilir.

## Veri ve maliyet sınırları

- Yalnız `StockQuantity <= CriticalStockLevel` olan parçalar alınır.
- Eşiğe farkı büyük olan kayıtlar öncelikli olmak üzere en fazla 30 parça gönderilir. Toplam/kritik/kapsanan kayıt sayıları gösterilir.
- Alanlar: parça kodu/adı, stok, kritik eşik, eşiğe fark; ayrıca veri zamanı ve sayımlar. Müşteri/tedarikçi iletişimi, kimlikler, fiyatlar ve satış geçmişi gönderilmez.
- Satış hızı ve teslim süresi bulunmadığından kesin sipariş miktarı veya talep tahmini istenmez.
- Çıktı üst sınırı 1200 token, zaman aşımı 45 saniyedir. Otomatik retry veya periyodik API çağrısı yoktur; her istek kullanıcı tarafından başlatılır.
- Boş kritik liste için API çağrılmaz. Hata/iptalde eski veya sentetik yanıt canlı yanıt olarak gösterilmez.
- İptal, sağlayıcının o ana kadar yaptığı işlem için ücret alınmayacağı garantisi vermez.

## Bağlantı ve yapılandırma

| Ayar | Değer / kaynak |
|---|---|
| Sağlayıcı | OpenAI |
| HTTPS adresi | `https://api.openai.com/v1/responses` |
| Anahtar | Windows kullanıcı ortam değişkeni `OPENAI_API_KEY` |
| Model | `MTKGOS_AI_MODEL`; varsayılan `gpt-6-luna` |
| Seçenekler | `store=false`, `reasoning.effort=none`, `max_output_tokens=1200` |
| Yanıt | `status=completed`; bütün `message/content/output_text` parçaları okunur |

Anahtar kaynak dosyası, ekran görüntüsü, rapor, Git veya log içinde saklanmaz. Kullanıcı anahtarına dayalı yerel eğitim uygulamasıdır; çok kullanıcılı dağıtımda anahtarın merkezi backend üzerinden korunması ayrıca tasarlanmalıdır. Model erişimi ve kota API hesabına bağlıdır. ChatGPT ile API faturalandırması ayrıdır; varsa promosyon kredisi API hesabında ayrıca doğrulanır. Model değiştirilirse Responses ve `reasoning=none` desteği de doğrulanmalıdır.

## Designer kontrol sözleşmesi

Bütün paneller `PanelControl`, `BorderStyle=NoBorder` kullanır. Ana sayfa `pnlContent` altındaki diğer sayfaların kardeşidir. Mevcut `btnAiAssistant` menü düğmesi kullanılır. Olaylar koddan bağlanır.

| Kontrol | Üst öğe | Dock | Boyut |
|---|---|---|---|
| pnlAiAssistant | pnlContent | Fill | Otomatik |
| pnlAiToolbar | pnlAiAssistant | Top | Height=64 |
| pnlAiData | pnlAiAssistant | Left | Width=460 |
| pnlAiOutput | pnlAiAssistant | Fill | Otomatik |

Kardeş sırası Output → Data → Toolbar. Alt paneller görünürdür; ana sayfa başlangıçta koddan gizlenir.

### Araç çubuğu — pnlAiToolbar

Hepsi Dock=None:

| Tür | (Name) | Text | Location | Size |
|---|---|---|---|---|
| SimpleButton | btnRefreshAiData | Verileri Yenile | 16;16 | 144;32 |
| SimpleButton | btnAskAi | Öneri Al | 176;16 | 144;32 |
| SimpleButton | btnCancelAi | İptal | 336;16 | 120;32 |
| LabelControl | lblAiStatus | Hazır | 472;8 | 758;48 |

`lblAiStatus`: AutoSizeMode=None, Appearance.TextOptions.WordWrap=Wrap. İptal yalnız istek sürerken etkindir; aynı anda ikinci istek başlatılmaz.

### Sol veri paneli — pnlAiData

| Tür | (Name) | Dock | Özellik |
|---|---|---|---|
| LabelControl | lblAiDataTime | Top | Height=64; Text=Veri zamanı; AutoSizeMode=None; WordWrap=Wrap |
| GridControl | grdAiStock | Fill | MainView=GridView; veri/sütunlar koddan |

Kardeş sırası grdAiStock → lblAiDataTime. Salt okunur sütunlar: Parça Kodu, Parça Adı, Stok, Kritik Eşik, Eşiğe Fark.

### Sağ yanıt paneli — pnlAiOutput

| Tür | (Name) | Dock | Özellik |
|---|---|---|---|
| LabelControl | lblAiOutputCaption | Top | Height=44; AutoSizeMode=None; Text=AI Önerisi — karar öncesi güncel stokları kontrol edin. |
| MemoEdit | memoAiResult | Fill | Text boş; Properties.ReadOnly=True |

Kardeş sırası memoAiResult → lblAiOutputCaption. Yanıt düz metindir; HTML veya çalıştırılabilir komut olarak yorumlanmaz.

## Hatalar ve kabul ölçütleri

401 anahtar, 403 erişim, 404 model, 429 kota/istek sınırı, 400 model/istek uyumu ve diğer sunucu hataları anlaşılır mesaj verir. Ham hata gövdesi/anahtar gösterilmez. Bağlantı, zaman aşımı ve kullanıcı iptali ayrıdır. Bozuk JSON, boş metin ve `incomplete` yanıt başarılı öneri sayılmaz.

| Durum | Beklenen |
|---|---|
| Kritik kayıt yok | Boş tablo ve açıklama; API isteği yok |
| DEMO-A stok 7, eşik 10 | Tabloda stok 7, eşik 10, fark 3 |
| Anahtar eksik | Yerel yapılandırma mesajı; ağ isteği yok |
| Geçerli anahtar/model ve internet | Gerçek model metni, model adı ve yanıt zamanı |
| İnternet/erişim/kota sorunu | Açıklayıcı durum mesajı; sahte yanıt yok |
| Beklerken İptal veya başka sayfa | Bekleyen işlem iptal edilir; geç gelen yanıt gösterilmez |
| Eşik değişiminden sonra veri yenileme | Güncel eşik/fark/zaman; önceki yanıt temizlenir |
| Öneri öncesi/sonrası | Stok, satış ve hareket sayıları değişmez |

21 Aralık 2026 inceleme kopyasında DEMO-A 7/2, DEMO-B 5/2 ve FLT-001 7/5 (stok/eşik) değerlerindedir; kritik kayıt yoktur. Stok düşürmeden analiz örneği oluşturmak için katalogdaki eşik canlı denemede değiştirilebilir. Bu belgedeki örnek bir bulut yanıtı üretilmiş veya doğrulanmış değildir.

## Kaynaklar — 21 Aralık 2026 tarihinde kontrol edildi

- [OpenAI developer quickstart](https://developers.openai.com/api/docs/quickstart)
- [Responses ile metin üretimi ve yanıt parçalarının okunması](https://developers.openai.com/api/docs/guides/text)
- [GPT-6 Luna: model ve reasoning desteği](https://developers.openai.com/api/docs/models/gpt-6-luna)
- [ChatGPT ve API faturalandırmasının ayrılığı](https://help.openai.com/en/articles/9039756-managing-billing-for-chatgpt-and-the-api-platform)
