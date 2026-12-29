# PDF raporu ve Windows kurulumu

Güncel sürüm **1.1.2**: [GitHub Release](https://github.com/melikegcncodes/MTK-GOS/releases/tag/v1.1.2).

1.1.2 paketleri, araç uyumluluğu filtre düğmelerinin görünürlük düzeltmesini ve başarılı stok girişinden sonra tedarikçi seçiminin temizlenmesini içerir. Güncellenmiş Word/PDF raporu ve aynı commit’ten üretilen kaynak ZIP’i sürüme eklenir.

PdfReportExporter, DevExpress PrintingSystem ile geçerli GridView filtresini, sıralamasını ve görünür sütunlarını yatay A4 PDF’ye aktarır. Başlık, zaman ve satır sayısı vardır. Boş tablo reddedilir. Önce geçici dosya oluşturulur; yazma hatası mevcut raporu bozmaz. PDF almak iş verisi değiştirmez. Ana form PDF düğmesi yalnız admin yetkisiyle, kayıt içeren açık tabloyu kullanır. Birden fazla tablo varsa seçim menüsü açılır.

Kurulum kaynağı `installer/MTKGOS.iss`, yeniden üretme betiği `scripts/Build-Setup.ps1` dosyasıdır. Inno Setup 6 ile derlenir. Windows PowerShell örnekleri:

```powershell
.\scripts\Build-Setup.ps1 -Runtime win-x64
.\scripts\Build-Setup.ps1 -Runtime win-arm64 -IsccPath 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
```

Yayın self-contained ve ReadyToRun’dır. Intel/AMD için x64, Windows 11 ARM64/Parallels için arm64 kurulum dosyası kullanılır. Son kullanıcı Visual Studio veya ayrı SQLite sunucusu kurmaz. DevExpress geliştirme erişimi kaynak kodu derleyen bilgisayarda gerekir; lisans/değerlendirme uyarıları kaldırılmaz.

Kurulum kullanıcı düzeyinde `%LOCALAPPDATA%\Programs\MTK-GOS` konumuna yapılır. Veritabanı `%LOCALAPPDATA%\MTKGOS\mtkgos.db`, görünüm tercihi `%LOCALAPPDATA%\MTKGOS\appearance\appearance.json` konumundadır. Setup iş verisini veya API anahtarını içermez; kaldırma kullanıcı veritabanını silmez. Güncellemeden önce uygulama kapatılır; veri dosyası kapalı uygulamada yedeklenir.

İlk açılışta migration uygulanır ve hesap yoksa ilk admin oluşturulur. Normal kayıt yalnız User açar. Eski sürümlerdeki katalog, müşteri, satış ve hesap kayıtları korunur. Yeni stok hareketi türü satış iptal iadesidir; eski satışlara sürüm belirteci atanır. Ayrıntılı test kapsamı `docs/14-son-surum-ve-dogrulama.md` içindedir.

Paket kod imzalı değildir. DevExpress değerlendirme filigranı/uyarısı korunur. Fiziksel x64 ve farklı Windows sürümleri için ayrıca kabul testi gerekir.
