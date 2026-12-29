# Föy incelemesi ve kabul ölçütleri

Kaynak: Kullanıcının sağladığı Donem_Projesi_Foyu_NTP.pdf, dört sayfanın tamamı metin ve görüntü olarak incelendi. Özgün PDF depoya yüklenmedi. Aşağıda föy gereksinimleri, kullanıcının istekleri ve bizim uygulama önerilerimiz ayrı tutulur.

## Föyün gereksinimleri

| Gereksinim | Bölüm / sayfa | Nasıl doğrulanacak? |
| --- | --- | --- |
| Bireysel proje; aynı konuda sınıfta en fazla 3 kişi | 1, 4 / 1, 3 | Öğrenci konu listesini kontrol eder |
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

## API sorusunun yanıtı ve belgedeki tutarsızlık

Sayfa 2, 2.5: OpenAI, Azure OpenAI, Google Gemini ve Anthropic Claude servislerinin HttpClient ile çağrılması açıkça örneklenmiştir. Dolayısıyla API anahtarıyla bulut modeli entegrasyonu kabul edilir; kendi modelini eğitme şartı yoktur. ML.NET, DevExpress AI kontrolleri ve Ollama da alternatiflerdir. Metin birebir "API key ile yapabilirsiniz" demez; bulut API yaklaşımını açıkça kabul eder, ayrıca anahtarların depoya yüklenmemesini ister.

Sayfa 3, bölüm 5 AI için opsiyonel/bonus derken kapak, 2.5 ve sayfa 4 rubrik zorunlu der. Kullanıcının hocadan aldığı ek bilgi de zorunludur: AI zorunlu uygulanacak. Rubrik normal ölçütleri 100, AI'ı zorunlu +10 listeler; puan hesabı yoruma açık olduğundan öğretmene sorulabilir, fakat uygulamayı bekletmez.

## Değerlendirme

İşlevsellik 25, OOP 20, veritabanı 15, DevExpress 10, GitHub 10, rapor 10, sunum 10 = 100; ayrıca AI zorunlu +10 olarak yazılmıştır. Çalışan stok-satış akışı ve açıklanabilir OOP tasarımı önceliklidir.

## Kullanıcının ek istekleri

- Konu: Araç Yedek Parça Otomasyon Sistemi; BOS benzeri iş akışı.
- Beş günde geliştirme; C# .NET ve kapsamlı masaüstü uygulaması.
- Her anlamlı değişiklikte GitHub'a yükleme.
- İlk ekran yerleşimleri Visual Studio Designer ile oluşturuldu. Gereksinim analizi, iş kuralları ve servis kodları, hesap/yetki ve alışveriş ekranları, testler, hata çözümü, sonraki görsel düzenlemeler ve raporda ChatGPT/Codex’ten kapsamlı destek alındı; kodun tamamının öğrenci tarafından tek başına yazıldığı iddia edilmez. Claude değerlendirmesinden de yararlanıldı. Kodun işleyişini öğrenmek ve sunumda açıklamak öğrencinin sorumluluğudur.
- Tasarım görseli, Size/Font/Location ölçüleri ve kısa açıklamalar.
- Sunumda kodu, mimariyi ve kararları açıklayabilmek için adım adım öğrenme.

## Bizim önerilerimiz

SQLite, EF Core, katmanlı mimari, aşağıdaki kapsam ve ekran yerleşimi uygulama kararlarıdır; hocanın özel olarak istediği ürün özellikleri değildir. Gerçek şirket verisi, üretim sistemi bağlantısı ve resmi BOS entegrasyonu kapsamda değildir.

## 1.1.0 teslim güncellemesi

İncelemeler üzerine kategori yönetimi, tedarikçi bağlantılı stok girişi, admin satış iptali, eski ekran sürüm denetimi, kritik stok listesi/renkleri ve stok sorusu eklendi. Bunlar proje kapsamını geliştiren kararlardır; hocanın föyünde her birinin ayrı zorunlu ürün özelliği olduğu iddia edilmez. Güncel sonuçlar docs/14-son-surum-ve-dogrulama.md dosyasındadır.
