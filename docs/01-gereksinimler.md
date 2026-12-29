# Föy incelemesi ve kabul ölçütleri

Dönem projesi föyünün (`Donem_Projesi_Foyu_NTP.pdf`) dört sayfasındaki metinleri ve görselleri inceledim. Föydeki şartları, proje için belirlediğim hedefleri ve teknik tercihlerimi ayrı başlıklarda topladım. Föyün aslını depoya eklemedim.

## Föyün gereksinimleri

| Gereksinim | Bölüm / sayfa | Nasıl doğrulanacak? |
| --- | --- | --- |
| Bireysel proje; aynı konuda sınıfta en fazla 3 kişi | 1, 4 / 1, 3 | Sınıfın konu listesini kontrol ederim |
| Visual Studio 2026, C#, masaüstü Windows Forms | Kapak, 2.1 / 1 | Windows üzerinde solution açılır, uygulama çalışır |
| DevExpress; standart WinForms kontrolleri tek başına yetmez | 2.2 / 1 | GridControl, editörler ve gezinme kontrolleri kullanılır |
| Access dışındaki bir veritabanı | 2.3 / 2 | SQLite ve ilişkili tablolar; kalıcı kayıt gösterilir |
| ADO.NET veya EF Core; EF Core önerilir | 2.3 / 2 | Veri erişimi ayrı katmanda |
| Düzenli anlamlı commit, açıklayıcı README, hoca erişimi | 2.4, 6.1 / 2, 3 | GitHub geçmişi ve temiz kurulum yönergesi |
| API anahtarları, parolalar, bağlantı dizeleri repoya konmaz | 2.4, 8 / 2, 4 | Yerel yapılandırma ve .gitignore |
| Yapay zekâ desteği | 2.5 / 2 | Uygulamada gerçek model çağrısı ve hata senaryosu |
| Anlamlı sınıflar, kapsülleme, uygun kalıtım/çok biçimlilik, interface/soyut sınıf, koleksiyon/generic | 3 / 2 | Sınıf-kavram eşleştirmesi ve kod anlatımı |
| İstisna yönetimi; katmanlı yapı tavsiye | 3 / 3 | Doğrulama, kullanıcı mesajı, arayüzden ayrı iş mantığı |
| Ekle, listele, güncelle, sil; birden fazla ilişkili tablo | 5 / 3 | Parça ve diğer kataloglarda CRUD; ilişkili kaydı silme kuralı |
| Girdi doğrulama, anlamlı hata/uyarı | 5 / 3 | Boş kod, negatif tutar, yinelenen kod, yetersiz stok denemesi |
| Raporlama föyde opsiyonel, rapor şablonunda PDF zorunlu | Föy 5 / 3 ve rapor şablonu 3.3 | Uygulama tablosundan PDF çıktısı |
| Yazılı rapor ve canlı sunum/demo | 6 / 3, 4 | Sekiz başlık, ekran görüntüleri, gerçek uygulama senaryosu |
| Kod desteği ve uygulama özelliği olarak AI kullanımını raporda belirtme | 8 / 4 | Açık geliştirme desteği beyanı |

## AI entegrasyonu gereksinimi

Sayfa 2, 2.5: OpenAI, Azure OpenAI, Google Gemini ve Anthropic Claude servislerinin HttpClient ile çağrılması açıkça örneklenmiştir. Dolayısıyla API anahtarıyla bulut modeli entegrasyonu kabul edilir; kendi modelini eğitme şartı yoktur. ML.NET, DevExpress AI kontrolleri ve Ollama da alternatiflerdir. Metin birebir "API key ile yapabilirsiniz" demez; bulut API yaklaşımını açıkça kabul eder, ayrıca anahtarların depoya yüklenmemesini ister.

Föyün kapağında, 2.5 bölümünde ve değerlendirme ölçütlerinde yapay zekâ kullanımı zorunlu tutuluyor. Bu şartı hocamla da doğruladım ve projeye yapay zekâ destekli stok asistanını ekledim.

## Föydeki değerlendirme ölçütleri

İşlevsellik 25, OOP 20, veritabanı 15, DevExpress 10, GitHub 10, rapor 10, sunum 10 = 100; ayrıca AI zorunlu +10 olarak yazılmıştır. Çalışan stok-satış akışı ve açıklanabilir OOP tasarımı önceliklidir.

## Proje için belirlediğim hedefler

- Konu: Araç Yedek Parça Otomasyon Sistemi; BOS benzeri iş akışı.
- Beş günde geliştirme; C# .NET ve kapsamlı masaüstü uygulaması.
- Her anlamlı değişiklikte GitHub'a yükleme.
- İlk ekran yerleşimlerini Visual Studio Designer ile oluşturdum. Gereksinim analizi, iş kuralları ve servis kodları, hesap yönetimi, yetkilendirme ve alışveriş ekranları, testler, hata çözümü, sonraki görsel düzenlemeler ve rapor hazırlığında ChatGPT/Codex’ten kapsamlı destek aldım. Kodun tamamını tek başıma yazdığımı iddia etmiyorum. Claude’un değerlendirmesinden de yararlandım. Kodun işleyişini öğrenmek ve sunumda açıklamak benim sorumluluğumda.
- Tasarım görseli, Size/Font/Location ölçüleri ve kısa açıklamalar.
- Sunumda kodu, mimariyi ve kararları açıklayabilmek için adım adım öğrenme.

## Teknik tercihlerim

Verileri SQLite’ta saklamayı, veri erişiminde EF Core kullanmayı ve uygulamayı katmanlara ayırmayı seçtim. Ekran yerleşimlerini projenin iş akışına göre belirledim. Uygulamayı örnek verilerle denedim. Uygulamanın BOS veya şirketin üretim sistemleriyle bağlantısı yok.

## 1.1.0 teslim güncellemesi

İncelemelerden sonra kategori yönetimini, tedarikçi seçilebilen stok girişini, yönetici için satış iptalini ve kayıt sürümü kontrolünü ekledim. Kritik stokları listede renklerle gösterdim ve asistana stokla ilgili soru sorma özelliğini ekledim. Bu sürümün [doğrulama sonuçlarını](14-son-surum-ve-dogrulama.md) ayrıca kaydettim.
