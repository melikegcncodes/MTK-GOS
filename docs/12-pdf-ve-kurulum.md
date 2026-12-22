# PDF raporu ve Windows kurulum paketi

PDF raporu `PdfReportExporter` tarafından DevExpress PrintingSystem ile üretilir. Başlıkta rapor adı, zaman ve satır sayısı bulunur. Yatay A4 çıktısına geçerli GridView filtresi, sıralaması ve görünür sütunları aktarılır. Boş tablo reddedilir. Geçici dosya başarılı üretimden sonra hedefe taşınır; erişim hatasında mevcut PDF korunur. Rapor almak iş verilerini değiştirmez.

Ana formun PDF düğmesi etkin sayfadaki dolu tabloları kullanır. Birden fazla tabloda kullanıcı bağlam menüsünden hedefi seçer. Dosya konumu standart Windows Kaydet penceresiyle belirlenir. Tema, uygulama adı ve logo kapsamı değişmemiştir; Excel dışa aktarma yoktur.

Kurulum kaynağı `installer/MTKGOS.iss` dosyasıdır. Inno Setup 6.7.4 ile derlenir; `PublishDir` self-contained `win-x64` yayın klasörünü, `OutputDir` kurulum çıktısının klasörünü belirtir. Yayın Windows x64 çalışma zamanını içerir. Kurulum kullanıcı düzeyinde `%LOCALAPPDATA%\Programs\MTK-GOS` altına yapılır. SQLite dosyası ve tema tercihleri ayrı kullanıcı klasöründe kalır; kaldırma betiği bunları silmez. API anahtarı, kullanıcı veritabanı ve özel NuGet ayarları pakete eklenmez.

Paket kod imzalı değildir. DevExpress değerlendirme lisansı uyarısı ve PDF değerlendirme yazısı korunur; dağıtım için geçerli DevExpress lisans koşullarının sağlanması gerekir. Windows 11 ARM64 üzerindeki x64 emülasyon denemesi, fiziksel x64/diğer Windows sürümlerinde kabul testi yerine geçmez.

Kaynak kod için .NET SDK ve DevExpress geliştirme erişimi gerekir; son kullanıcı self-contained kurulumunda Visual Studio veya ayrı SQLite sunucusu gerekmez.
