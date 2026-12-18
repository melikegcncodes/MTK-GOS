# Ana ekranı Toolbox ve Properties ile hazırlama

Bu belge hedef yerleşimdir. Görsel kavramsal referanstır; kesin ölçüler bu tablodur. Henüz çalışan DevExpress ekranının görüntüsü değildir. Ölçüler 100% ekran ölçeklendirmesinde, 1360 × 840 istemci alanına göredir. Daha küçük ekran için pencereyi büyüt; Windows DPI ayarını değiştirmeden önce hangi ölçekte çalıştığını kaydet. İlk turda sadece ana formun iskeletini yapacağız.

![Ana ekran tasarım referansı](design/ana-ekran-referans.png)

## Özelliklerin anlamı

- `(Name)`: Kodun kontrolü bulduğu ad; örneğin pnlNavigation. `Text` ise kullanıcıya görünen yazıdır.
- `ClientSize`: Başlık çubuğu/kenarlık hariç formun iç alanı. `Size`: Kontrolün genişlik ve yüksekliği, piksel.
- `Location`: İçinde bulunduğu üst kontrolün sol üst köşesine göre X ve Y. Form koordinatı ile panel içi koordinatı karıştırma.
- `Font`: Yazı tipi, punto ve kalınlık. DevExpress'te çoğunlukla `Appearance.Font` altındadır; gerekirse `Appearance.Options.UseFont = True`.
- `BackColor` / `ForeColor`: Zemin / yazı rengi. DevExpress'te Appearance altında olabilir ve skin bazı renkleri yönetebilir.
- `Dock`: Kontrolün üst öğenin bir kenarına yerleşip alanı takip etmesi. Dock kullanılan eksende Location/Size yerine yerleşim sistemi belirleyicidir.
- `Anchor`: Pencere boyutu değiştiğinde hangi kenarlara uzaklığın sabit kalacağı.
- `Padding`: İç boşluk; `Margin`: Yerleşim panelinin kontrol etrafında bıraktığı dış boşluk.
- `TabIndex`: Klavyedeki Tab ile gezinme sırası.

## 1. Proje ve form

Windows'ta Visual Studio 2026 → Create a new project → DevExpress WinForms proje şablonu. Şablon ismi sürüme göre değişebilir; form tabanı `XtraForm` olmalı. Depodaki mevcut solution'a `MTKGOS.WinForms` adlı proje olarak, `src/MTKGOS.WinForms` altına eklenecek. DevExpress sürümünü görmeden özel paket veya feed adresi paylaşma. .NET 10 için DevExpress 25.2 veya sonrası uyumluluğu resmi tablodan doğrulanmalı.

Form dosya adı `MainForm.cs`. Solution Explorer → form → View Designer. Properties F4; Toolbox Ctrl+Alt+X. C# iş kodları ilerleyen adımlarda `MainForm.cs` ve servis sınıflarına yazılacak; Designer'ın ürettiği `InitializeComponent` içine yapıştırılmayacak.

| Form özelliği | Değer |
| --- | --- |
| (Name) | MainForm |
| Text | MTK-GOS · Araç Yedek Parça Yönetimi |
| ClientSize | 1360; 840 |
| MinimumSize | 1180; 760 |
| StartPosition | CenterScreen |
| Font | Segoe UI; 10pt |
| AutoScaleMode | Font |
| WindowState | Normal |

## 2. İlk turda ekleyeceğin kontroller

İlk üç kontrolü forma sürükle. Dock ve ekleme sırasına göre Fill alanını Document Outline ile kontrol et.

| Toolbox kontrolü | (Name) | Üst öğe | Properties |
| --- | --- | --- | --- |
| PanelControl | pnlNavigation | MainForm | Dock=Left; Width=220; BorderStyle=NoBorder; Appearance.BackColor=#142C45 |
| PanelControl | pnlHeader | MainForm | Dock=Top; Height=72; BorderStyle=NoBorder |
| PanelControl | pnlContent | MainForm | Dock=Fill; BorderStyle=NoBorder; Appearance.BackColor=#F3F6FA |
| LabelControl | lblBrand | pnlNavigation | Location=24;24; Text=MTK-GOS; Appearance.Font=Segoe UI 20 Bold; mevcut açık zeminde ForeColor=Black |
| LabelControl | lblTagline | pnlNavigation | Location=24;72; Text=YEDEK PARÇA YÖNETİMİ; mevcut açık zeminde ForeColor=Black |
| AccordionControl | accNavigation | pnlNavigation | Location=12;112; Size=196;640; Anchor=Top,Bottom,Left,Right |
| LabelControl | lblPageTitle | pnlHeader | Location=24;22; Text=Genel Bakış; Font=Segoe UI 18 Bold |
| LabelControl | lblWorkspace | pnlHeader | Location=690;26; Text=Demo çalışma alanı; Font=Segoe UI 10 |

AccordionControl smart tag → element düzenleyicisi ile bir grup ve şu Item türündeki öğeleri ekle: Genel Bakış, Parça Kataloğu, Araç Uyumluluğu, Stok Hareketleri, Satışlar, Müşteriler, Tedarikçiler, Yapay Zekâ Asistanı. Menü tıklama olayları sonraki adımda bağlanacak; ilk turda görünüş yeterli.

18 Aralık düzeltmesi: Mevcut arayüz açık renkli gezinme alanı ve SimpleButton menüsü kullanıyor. Başlıkların üstünü kapatan, kullanılmayan `panelControl2` kaldırıldı; yazılar açık zemin için siyah yapıldı. İleride lacivert zemin uygulanırsa başlık rengi beyaz, alt açıklama açık renk yapılmalı. `lblBrand` ve `lblTagline`, doğrudan `pnlNavigation` altında kalmalı; üstlerine boş panel eklenmemeli.

## 3. İç alan hedefi (ikinci tasarım turu)

Aşağıdaki Location değerlerinin tamamı `pnlContent` içindir; panel formda (220,72) noktasında başlar. Kontrolün pnlContent içine düştüğünü Document Outline ile kontrol et.

| Kontrol / ad | Location | Size | Yazı |
| --- | --- | --- | --- |
| PanelControl / pnlPartsMetric | 24;24 | 261;112 | Toplam Parça / 248 |
| PanelControl / pnlCriticalMetric | 301;24 | 261;112 | Kritik Stok / 12 |
| PanelControl / pnlSalesMetric | 578;24 | 261;112 | Bugünkü Satış / ₺18.450 |
| PanelControl / pnlMovementMetric | 855;24 | 261;112 | Bugünkü Hareket / 36 |
| LabelControl / lblStockTitle | 24;164 | 300;28 | Stok ve Parça Özeti |
| SearchControl / searchParts | 24;204 | 520;36 | Parça adı veya OEM kodu ara |
| SimpleButton / btnNewPart | 564;204 | 208;36 | Yeni Parça |
| GridControl / grdParts | 24;256 | 748;448 | GridView: Kod, Parça Adı, Stok, Kritik Eşik, Raf |
| PanelControl / pnlAi | 796;164 | 320;540 | İç kontroller aşağıda |

Kart içindeki başlık LabelControl: Location=16;16, Font=Segoe UI 10. Değer LabelControl: Location=16;44, Font=Segoe UI 25 Bold. Görseldeki sayılar temsili; gerçek değerler DB'den gelecek. İç kart kontrolleri için Location karta göredir.

`pnlAi` içinde LabelControl `lblAiTitle`: Location=20;20, Text=Stok Asistanı, Font=Segoe UI 15 Bold. MemoEdit `memoAiResponse`: Location=20;64, Size=280;380, Properties.ReadOnly=True. SimpleButton `btnAnalyzeStock`: Location=20;464, Size=280;40, Text=Stokları Yorumla. MemoEdit için WordWrap ve çok satır görünümünü açık tut.

GridView: OptionsBehavior.Editable=False; OptionsView.ShowGroupPanel=False; satır seçimi açık. CRUD düzenleme ayrı formda yapılacak. Sonradan genişleyen pencere için GridControl Anchor=Top,Bottom,Left,Right; pnlAi Anchor=Top,Bottom,Right. Sabit koordinatlarla başlayan yerleşim, küçük ekran desteği gerektiğinde LayoutControl ile düzenlenecek.

## Renkler

Gezinme #142C45; vurgu #087F8C; zemin #F3F6FA; kart #FFFFFF; ana yazı #172B4D; ikincil yazı #65758B; kritik stok #B54708. Stok durumu yalnız renkle anlatılmaz; yazılı durum da gösterilir. DevExpress skin'i nedeniyle gerekirse Appearance.Options.UseBackColor/UseForeColor etkinleştirilir.
