# Görünüm ve tablo dışa aktarma

Görünüm penceresi uygulama adı, alt başlık, üç DevExpress teması (Açık/Koyu/Mavi), vurgu rengi ve PNG/JPG logosu sunar. Kaydet değişiklikleri uygular; Vazgeç kayıt yapmaz. Varsayılanlar da Kaydet ile uygulanır. Logo sol marka alanında gösterilir; uzun uygulama adlarında yazı boyutu küçülür ve gerekirse tam ad ipucunda görünür.

## Kalıcılık

Tercihler `%LOCALAPPDATA%\MTKGOS\appearance\appearance.json` dosyasındadır. SQLite iş kayıtlarından ve API yapılandırmasından ayrıdır. Logo seçildiğinde en fazla 5 MB, 4096 piksel kenar ve 12 milyon piksel sınırlarıyla doğrulanır; aynı klasöre benzersiz adla PNG kopyası alınır. Kaynak dosyanın taşınması uygulama logosunu bozmaz. Logo kaldırma kaynak resmi silmez.

Ad/tema/renk ve yönetilen logo adı doğrulanır. Ayarlar önce geçici dosyaya yazılır, ardından eski dosyanın yerine taşınır. Okunamayan veya bozuk ayarda varsayılan görünüm ve açıklayıcı uyarı kullanılır; bozuk kaynak dosya kendiliğinden üzerine yazılmaz. Eksik logo ayarın diğer alanlarını engellemez.

## Excel ve PDF

Üst başlıktaki Excel'e Aktar ve PDF'ye Aktar düğmeleri açık veri ekranını kullanır. İki dolu tablo varsa kullanıcı hedef tabloyu seçer. Genel Bakış veya boş filtrede düğmeler devre dışıdır. Katalog, stok hareketleri, müşteri/tedarikçi, araç modelleri/uyumluluk, satış sepeti/geçmişi ve AI kritik stok tablosu desteklenir.

- XLSX: DevExpress DataAware dışa aktarma; görünür sütunlar, mevcut filtre ve sıralama korunur. Fiyat/miktar hücreleri sayısaldır. Teknik gizli kimlikler dışa aktarılmaz.
- PDF: DevExpress PrintingSystem/PrintableComponentLink; yatay sayfa, sayfaya sığdırılan sütunlar, uygulama adı, tablo başlığı, tarih ve kayıt sayısı.
- Yalnız `.xlsx` / `.pdf` uzantıları kabul edilir. Dosya seçicide üzerine yazma onayı vardır. Çıktı önce hedef klasörde geçici dosyada oluşturulur; başarılı olunca hedefe taşınır. Boş tabloda mevcut dosya değiştirilmez. Yazdırma sütun genişliği ayarı işlem sonunda eski değerine döner.

## Kod sorumlulukları

`AppAppearance` tercihleri doğrular. `AppearanceStore` JSON ve yönetilen logo dosyalarını saklar. `AppearanceDialog` düzenleme/taslak arayüzüdür. `MainForm.Personalization` düğmeleri ve tema uygulamasını bağlar. `GridExportService` çıktı üretir. Ana Designer dosyasına ek kontrol yazılmaz; yeni kontroller formun Shown olayında oluşturulur ve mevcut panellere bağlanır.

## Doğrulama

21 Aralık 2026: 12/12 Windows görünüm/dışa aktarma, 9/9 alan modeli, 40/40 SQLite ve 15/15 ağsız AI HTTP senaryosu geçti. Windows derlemesi 0 hata ile tamamlandı. Sentetik iki satırlı PDF sayfası render edilerek başlık, Türkçe karakterler, filtre sonucu ve sütunların sayfaya sığması da incelendi. DevExpress değerlendirme lisansı uyarısı PDF altında yer alır; uygulama bu lisans davranışını değiştirmez.

Windows'ta `dotnet run --project tests/MTKGOS.WinForms.Scenarios` ayrı geçici klasörde görünüm ve çıktı senaryolarını çalıştırır. Çalışan kullanıcı veritabanını veya gerçek tercih dosyasını kullanmaz; gerçek API isteği göndermez. Senaryolar kalıcılık, bozuk ayarlar, hatalı girdiler, kaynak logo silindikten sonra kopya, eksik/büyük/bozuk resim, üç tema, form markası ve filtreli XLSX/PDF çıktısını kapsar. Sentetik tablodaki formül benzeri metin, sayısal fiyat, gizli kimlik ve filtre dışında kalan satır ayrıca kontrol edilir.

Bu otomatik kontroller, öğrencinin kendi verileriyle tema ve çıktı dosyalarını açıp değerlendirmesinden ayrıdır. Yeni özelliklerin canlı kullanıcı ekran görüntüleri ayrıca arşivlenmelidir.

DevExpress API başvuruları: [Skins](https://docs.devexpress.com/WindowsForms/2399/Build-an-Application/Skins), [XLS/XLSX export](https://docs.devexpress.com/WindowsForms/17733/Controls-and-Libraries/Data-Grid/Export-and-Printing/Export-to-XLS-and-XLSX-Formats).
