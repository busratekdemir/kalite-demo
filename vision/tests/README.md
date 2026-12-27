# Kabul senaryoları

İki yerel deneme aşağıda kayıtlı. Bu kayıtlarda geçmeyen satırlar kabul planıdır.

| Senaryo | Beklenen sonuç |
|---|---|
| Model paketi eksik, bozuk veya hazır | Hazır olma ucu ilk iki durumda 503, hazır durumda 200 verir. |
| Boş, bozuk veya desteklenmeyen görsel, bilinmeyen profil | 422 döner. İş otomatik kabul edilmez. |
| JPEG ve PNG, yatay ve dikey kare, kenarda kusur | Görselin yönü, ölçek ve dolgu geri çevrilir. Kutular özgün kareyi taşırmaz ve doğru alana düşer. |
| WFDD test dosyası, .png uzantılı JPEG | İstemci gerçek biçimi doğrular ve JPEG içeriğini `image/jpeg` olarak gönderir. |
| Skor eşikte, kutu yok | Uyarı görünür. Konum bilinmiyor olarak gösterilir. |
| Yanlış istek kimliği, eksik alan veya geçersiz kutu | .NET geçersiz tahmini kaydetmez. |
| 503, süre aşımı, aynı işi iki kez teslim, çalışan kesintisi | Sınırlı tekrar aynı kimlikle yapılır. Tek işte en fazla bir sonuç saklanır. Elle inceleme sürer. |
| Yanlış alarm ve kaçan kusur | Uyarı reddedilebilir veya eksik kusur eklenebilir. Aynı insan kararı için model uyarısı olsa da olmasa da personel raporu ve CSV aynı kalır. |
| Kesinti ve geç yanıt | Servis kapalıyken tahmin kimliği olmadan elle karar kaydedilir. Sonradan gelen skor kararı ve çalışan göstergelerini değiştirmez. |
| Yönetici akışı önerisi uygulanırsa | Özetten gelen bekleyenler listesi tarih aralığını ve tüm iş emirlerini korur. Tek bir iş emrinden gelindiğinde o iş emri seçilir. |
| Başka kontrole ait tahmin veya iki eşzamanlı karar | Yanlış bağlantı reddedilir. Aynı kontrol için tek karar kalır. |
| Kapsam dışı parti, yeniden kontrol | Gri profil farklı partiye uygulanmaz. Düzeltmeden sonra aynı set için ayrı kontrol açılır. |

## Yerel kabul kaydı · 27 Aralık 2026

- Normal bağlantıda SET-0010 için line/001.png yüklendi. Özgün dosya HTTP 200 verdi. Model 1,74 skor ve 1,81 eşik döndürdü. Kusurlu test karesinde uyarı kaçtı. Akışı sınamak için kopyada kabul seçildi. Bu kurgusal karar deney etiketini değiştirmez.
- İkinci kopyada servis adresi kapalı 8099 portuna yönlendirildi. İş başarısız olarak işaretlendi. İki ardışık kabul gönderiminde tek karar ve boş tahmin bağlantısı doğrulandı.
- Canlı serviste contaminated/001.png uyarı verdi. Bozuk girdi 422 döndü. Mevcut 46 .NET testi geçti.

## Uçtan uca deneme · 27 Aralık 2026

Canlı veritabanının kopyası, iki panel örneği, gerçek v3-loc2 servisi ve hata üreten ara servis kullanıldı. Üretim setleri kurgusaldır.

| Deneme | Gözlenen sonuç |
|---|---|
| Dosyasız, boş, metin, yarım JPEG, WebP, 5 MB üstü | Bildirimle reddedildi. İş veya dosya oluşmadı. 7 MB gönderimde bağlantı kesildi, bildirim gösterilmedi. |
| İmzası doğru içi bozuk JPEG, 25 megapiksel PNG | Kabul edildi, analiz başarısız oldu ve elle incelemeye düştü. Aynı kontrole yeni dosya yüklenemiyor. |
| 503, yanlış kimlik, taşan kutu, eksik skor, HTML yanıt | Tahmin kaydedilmedi, elle incelemeye düştü. |
| Yeniden deneme | İlk turda yoktu. Eklendikten sonra 10 saniyelik kesintide iş ikinci denemede tamamlandı. Sürekli 503'te üç denemeden sonra başarısız oldu. Bozuk görüntü ve geçersiz yanıt yeniden denenmez. |
| 20 saniyelik gecikme | 15 saniye sınırında başarısız. Elle verilen kabul geç yanıttan sonra değişmedi. |
| Servis kapalı | Elle düzeltme kararı tahminsiz kaydedildi. |
| Çalışanın analiz sırasında çökmesi | İş sırada kaldı, yeniden açılınca tek sonuçla tamamlandı. |
| İki çalışan, altı iş | Altı çağrı, yinelenen yok. |
| Eşzamanlı 12 karar | Tek karar ve tek denetim kaydı. |
| Eşzamanlı yükleme | Eski kodda tek panelde iki istek üç denemenin üçünde iki iş açtı. Satır kilidinden sonra 10 denemenin 10'unda tek iş. |
| 10 set, 7 kabul, 2 düzeltme, 1 bekleyen | İlk kabul 7/9, %77,78. Kalite, rapor, üretim ve günlük çıktılar uyumlu. |
| Aynı kararlarla tüm alarmlar açık ve kapalı | Personel, makine, günlük, kalite ve rapor çıktıları birebir aynı. |
| Düzeltme sonrası tekrar kontrol | İlk turda ekranı yoktu. Eklendikten sonra toplam kabul 8, ilk kabul 7/9. İkinci düzeltmeden sonra üçüncü kontrol açıldı. Fotoğraf ve elle karar aynı anda gönderildiğinde altı denemenin altısında yalnız biri kaydedildi. |
