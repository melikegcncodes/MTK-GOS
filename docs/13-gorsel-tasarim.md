# Referans görsele göre arayüz düzenlemesi

Bu belge önceki geliştirme aşamasını kaydeder. 1.1.0 işlevleri, güncel test sayıları ve kurulum doğrulaması için [son sürüm kaydına](14-son-surum-ve-dogrulama.md) bakınız.

Mevcut DevExpress ekranlarına lacivert yüzeyler, ince panel çerçeveleri, çizgi ikonlar ve ortak yazı biçimi uygulandı. Açık, Koyu ve Mavi tema tercihleri korunur; Mavi tema referans görseldeki lacivert palete en yakın seçenektir. Kullanıcı Tema düğmesinden tercihini değiştirir ve seçim sonraki açılışta korunur.

## Uygulama

Sunum kodu `src/MTKGOS.WinForms/MainForm.VisualStyle.cs` dosyasındadır. Designer tarafından oluşturulan kontrol adları, mevcut kontrollerin ebeveynleri ve Dock değerleri değiştirilmedi. Satış sepeti ortada, giriş alanları sağda, tamamlanan satışlar altta kalır. Satış listesinin üstüne yalnızca açıklayıcı bir başlık eklendi. Kayıt, stok, satış, araç uyumluluğu, AI ve PDF iş kodları bu düzenleme kapsamında değiştirilmedi.

Sol menüde açık sayfa mavi vurguyla gösterilir. Müşteriler ve Tedarikçiler aynı paneli kullansa da ilgili menü ayrı vurgulanır. Satış tamamlama yeşil, birincil kayıt/ekleme işlemleri mavi, silme işlemleri kırmızı işaretlerle ayrılır. İkonlar SVG olarak kodda tanımlıdır; DevExpress'in DPI ölçeklemesi iki kez uygulanmaz. Yazı tipleri form kapandığında serbest bırakılır.

Tablo veri kaynakları, MainView, sütun tanımları, düzenleme izinleri ve filtreler korunur. Referanstaki ek istatistik kartları veya yeni işlev gerektiren sekmeler eklenmedi.

`MainForm.WindowFrame.cs`, XtraForm'un `CreateFormBorderPainter` metodundan `ThemeFormPainter` döndürür. Çizici yalnız başlık arka planını ve yazısını aynı paletle boyar. DevExpress skin düğmeleri, standart pencere çerçevesi ve etkileşim mekanizması korunur. Tema değişiminde istemci dışı başlık da yeniden çizdirilir. Yüksek karşıtlıkta temel skin çizimi kullanılır.

## Doğrulama

- Alan modeli: 9/9; gerçek geçici SQLite: 40/40; ağsız AI HTTP: 15/15 senaryo başarılı.
- Windows: 10/10 tema/PDF/görünüm senaryosu başarılı; üç temada ölçekli başlık düğmeleri, seçili menü, mevcut tablo ebeveyni/Dock/MainView/veri kaynağının korunması kontrol edildi. Gerçek test penceresinin başlık çizimindeki renk, üç paletle ve handle yenilendikten sonra karşılaştırıldı.
- Windows derlemesi: 0 hata. Hazırlık ortamında DevExpress değerlendirme/lisans uyarıları bulunur.
- Üç temanın satış ekranı ayrı bir test formunda sentetik verilerle çizdirilerek incelendi. Bu görüntüler kullanıcının gerçek kayıtlarıyla yapılmış canlı kabul denemesi değildir. Üretim veritabanı veya gerçek AI API isteği kullanılmaz.
- Yazılı raporun 22 Aralık modül görüntüleri `ReportEvidence` aracının açtığı uygulama formundan, mevcut kayıtlar listelenerek alınmıştır. Bu araç satış tamamlamaz veya AI yanıtı istemez. Rapor önceki gerçek AI yanıtı ve kurulum görüntülerini kendi tarihlerinde korur.

Sentetik görsel kontrol komutu (Windows):

```powershell
dotnet run --project tests/MTKGOS.WinForms.Scenarios -- --visual-preview "$env:TEMP\mtkgos-navy-ui-preview"
```

Gerçek kullanım için uygulamayı yeniden açıp Tema → Mavi veya Koyu seçilir. Sonrasında Parça Kataloğu, Satışlar ve diğer sayfalarda mevcut iş akışlarıyla kısa bir canlı kontrol yapılabilir.
