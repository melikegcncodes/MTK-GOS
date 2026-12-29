# 1.1.0 sürümü ve doğrulama kaydı

Bu sürümde incelemelerde işaretlenen eksikler mevcut akışlar üzerinde düzeltildi:

- Katalog ve müşteri/tedarikçi güncellemesi, ekranda okunan Version değerini denetler. Eski kaydın üzerine yazılmaz.
- Kategori ekleme, yeniden adlandırma ve silme penceresi vardır. Bağlı kategori silinemez.
- Tedarikçili stok girişinde SupplierId saklanır; bağlı tedarikçi silinemez. Açılış/manuel giriş için tedarikçi seçimi isteğe bağlıdır.
- Admin tam satış iptali yapar. İlk kayıt/satırlar kalır; iptal gerekçesi/zamanı, stok iadesi ve iptal durumu tek transaction’da yazılır. İptal günlük aktif satış tutarından çıkar. Kısmi iade ve para iadesi uygulanmaz.
- BusinessContact.ValidateOperation farklı alt türlerde farklı kural uygular. Ortak kontrol bulma yardımcısı tek yere taşındı.
- Genel Bakış kritik stok listesi ve katalogda yazılı/renkli üç stok durumu vardır.
- Stok sorusu en fazla 400 karakterdir. AI yanıtı düz metne ve Windows satır sonlarına dönüştürülür. Gerçek AI çağrısı yapılmadan başarı yanıtı üretilmez.
- Yeni CategoryDialog ve diğer güncel ekranlar sentetik verilerle belgelenir. Yağ filtresi Filtre kategorisindedir; tekrar eden tema görseli farklı bir güncel görüntüyle değiştirildi.

## Çalıştırılan testler

| Kontrol | Sonuç |
|---|---|
| Alan modeli | 9/9 |
| Gerçek geçici SQLite | 66/66 |
| Taklit HTTP ile AI | 16/16 |
| Windows arayüz / PDF | 21/21 |
| Ek teslim ekranı ve PDF kanıtı | 3/3 |
| Mac üzerinde Windows hedefiyle çözüm derlemesi | 0 hata; DevExpress değerlendirme uyarıları |

SQLite senaryoları önceki şemalardan yükseltmeyi, eski satışların iptal edilebilmesini, eski ekran güncellemelerinin reddini, yetkisiz yeni servis çağrılarını ve iptal hareketi INSERT arızasında geri almayı kapsar. Önceki sürüm şeması yeni modelle taklit edilmez; ilgili migration’a yükseltilen DB’ye eski kolonlarla sentetik kayıt eklenir.

Windows 11 ARM64 üzerinde arayüz testleri çalıştırılmıştır. Deneme bildiriminin kapatılması gerekebilir. Testler kişisel çalışma DB’sine dokunmaz. AI testleri gerçek API isteği göndermez. Fiziksel x64 donanımında ayrı canlı kabul denemesi yapılmamıştır.

İki kurulum paketi güncel ve hash ile eşleştirilen kaynaklardan üretildi. ARM64 paketi Windows 11’e kurulup açıldı; yayımlanan DLL ile kurulu DLL eşleşti. Kurulum öncesi kişisel DB yedeklendi. Kurulum dosyayı değiştirmedi; ilk açılıştaki migration sonrasında iş tablolarının kayıt sayıları korundu. Kurulum sihirbazı ve kurulu giriş ekranı güncel rapora eklendi.

## İncelemeye karşılık gelen kapsam

Ana formdaki iş akışları partial dosyalarda kalır; ortak kontrol bulma kodu birleştirilmiş ve Genel Bakış ayrı partial dosyaya ayrılmıştır. Bütün modüllerin UserControl olarak baştan yazılması teslim için zorunlu görülmemiştir. Genel Bakış için grafik yerine güncel kritik stok listesi seçilmiştir. Kullanıcı yönetiminde rol/şifre sıfırlama, merkezi sunucu ve kısmi iade sonraki geliştirmelerdir.

## Sürüm dosyaları

Kurulum, kaynak kod ZIP’i, raporun Word/PDF sürümleri, uygulamadan üretilen PDF ve SHA256 dosyası v1.1.0 GitHub Release altında birlikte sunulur. Kaynak ZIP’i bu etiketin commit’inden git archive ile üretilir; bin/obj, gerçek DB, ortam değişkenleri veya kişisel lisans içermez.
