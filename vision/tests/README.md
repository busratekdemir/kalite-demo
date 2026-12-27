# Kabul senaryoları

İlk canlı denemede analiz, onay, yinelenen istek ve kesinti sınandı. Diğer satırlar kabul planıdır.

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
