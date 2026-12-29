# Tema ayarları

Bu belge önceki geliştirme aşamasını kaydeder. 1.1.0 işlevleri, güncel test sayıları ve kurulum doğrulaması için [son sürüm kaydına](14-son-surum-ve-dogrulama.md) bakınız.

Görünüm kapsamında Açık, Koyu ve Mavi tema seçimi bulunur. Sağ üstteki Tema düğmesi seçim penceresini açar. Kaydet uygular ve kalıcılaştırır; Vazgeç mevcut tercihi korur. Uygulama adı MTK-GOS olarak sabittir. Logo, serbest renk ve Excel dışa aktarma yoktur. Rapor şablonunun PDF koşulu için dışa aktarma ayrı özellik olarak yeniden eklenmiştir; teknik sözleşmesi [PDF ve kurulum belgesindedir](12-pdf-ve-kurulum.md).

## Kalıcılık ve uyumluluk

`%LOCALAPPDATA%\MTKGOS\appearance\appearance.json` yalnız Theme alanını saklar. Önceki sürümün ad/logo/renk alanları okunurken yok sayılır; geçerli tema korunur. Daha önce oluşturulmuş kullanıcı çıktıları veya logo dosyaları kendiliğinden silinmez. İş veritabanı ve API ayarları bu işlemden bağımsızdır.

Geçersiz, bozuk veya aşırı büyük JSON dosyasında açıklayıcı uyarıyla açık tema kullanılır; kaynak dosya kendiliğinden üzerine yazılmaz. Kaydet önce aynı klasörde geçici dosya üretir, ardından eski tercih dosyasını değiştirir. Yazma hatasında eski tercih korunur.

## Arayüz

DevExpress skin uygulamasına ek olarak başlık, gezinme, içerik ve dört özet kartına tema renkleri uygulanır. Koyu temada kartlar ana zeminden açık ve metinler yüksek kontrastlıdır. Tema düğmesinin konumu, gerçek başlık yüksekliği ve yazı ölçüsünden her yerleşimde yeniden hesaplanır. Ekran ölçeği ikinci kez çarpılmadığı için düğme altı kesilmez. Yeni kontrol çalışma anında eklenir; mevcut Designer kontrolleri korunur.

## Doğrulama

22 Aralık 2026: Windows'ta 7/7 tema senaryosu geçti. 9/9 alan modeli, 40/40 SQLite ve 15/15 ağsız AI HTTP senaryosu da başarılıdır. Ayrı yerel klondan çözüm 0 hatayla derlendi. DevExpress değerlendirme lisansı uyarısı bulunur. Görsel son kontrol, düzeltilmiş uygulamadan alınan gerçek ekran görüntüleriyle ayrıca yapılır.

`dotnet run --project tests/MTKGOS.WinForms.Scenarios` ayrı geçici tercih dosyasında varsayılanı, kalıcılığı, eski ayar uyumluluğunu, geçersiz/bozuk/aşırı büyük JSON'u, üç temayı, kart ayrımını, farklı ölçeklerde üst düğmenin sınırlarını, kaldırılan kontrollerin yokluğunu ve yazma kilidinde dosya korunmasını denetler. Kullanıcının çalışma veritabanını ve gerçek tema dosyasını değiştirmez.
