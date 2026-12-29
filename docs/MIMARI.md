# Üretim ve kalite modülü için mimari

27 Aralık 2026 · [ERP paneli](ERP_PANELI.md) MVC ve EF Core ile çalışıyor. Aşağıdaki diyagram hedef mimariyi gösteriyor.

**Mevcut durum.** [Quality.slnx](../Quality.slnx) içinde Domain sınıfları, Application sorgu arayüzü, Infrastructure veri erişimi, Web ve Web.Tests projeleri var. Örnek iş emri PostgreSQL'den okunuyor. [Uygulanan veritabanı tasarımı](VERITABANI.md) 19 tablo ve 20 yabancı anahtar içeriyor. Ürün, iş emri ve planlar PostgreSQL'e kaydedilir. [Python istemcisi](PYTHON_DEVIR.md) sözleşme testleriyle hazır. [Personel yüklemesi, arka plan analizi ve yönetici kararı](../vision/README.md) gri dokuma için bağlandı. [Çalıştırma ve kod okuma sırası](../README.md).

Kullanıcının sabit tercihleri .NET MVC ve Python ile görüntü analizi. İlk deney için WFDD gri dokuma, OpenCV ile ön işleme ve karşılaştırma, PatchCore ile anomali tespiti ve FastAPI ile yerel servis seçildi. Kararlar ile [uygulama planı](../vision/README.md) ayrı izleniyor.

[Canlı deney](../vision/README.md) yerel FastAPI ile çalışıyor. Yönetici demo hesabından kararı onaylar. Personel dosya yükler.

## 1. Sistem sınırı

İlk sürüm bir dizüstünde çalışacak. İş emri, üretim, personel ataması, kalite ve raporlama tek .NET uygulamasında kalacak. Bu modüller aynı ürün kaydını ve işlemleri paylaşıyor. Python, görüntü işleme bağımlılıklarını ve model yüklemeyi .NET'ten ayıran tek ek servis olacak.

```mermaid
flowchart LR
    U["Operatör · Kalite · Hat sorumlusu"] --> V["Razor Views"]
    subgraph NET["ASP.NET Core MVC"]
      V --> C["Controllers"]
      C --> A["Application · Kullanım senaryoları"]
      A --> D["Domain · İş kuralları"]
      A --> I["Infrastructure · EF Core ve dosyalar"]
      W["BackgroundService"] --> A
      A --> H["Görüntü analizi istemcisi"]
    end
    I --> DB[("PostgreSQL")]
    I --> FS["Özel görsel klasörü"]
    H -->|"HTTP · görüntü, istek kimliği, model profili"| P["Python · FastAPI"]
    P --> M["OpenCV ve PatchCore"]
    T["WFDD · çevrimdışı deney"] -.->|"Sürümlü model"| M
```

**Teknoloji önerisi.** [ASP.NET Core MVC ve Razor Views](https://learn.microsoft.com/en-us/aspnet/core/mvc/overview?view=aspnetcore-10.0) ile sunucuda HTML üret. [.NET 10 LTS](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) kullan. PostgreSQL ile raporları ilişkisel sorgular üzerinden kur. Python servisini yalnızca yerelde çalıştır. İlk aşamada ek mesaj sunucusuna ihtiyaç yok.

| Katman | Sorumluluk ve örnek |
|---|---|
| Model | Domain nesneleri üretim ve karar kurallarını uygular. Uygulama katmanı bir ürünü kaydetme, inceleme açma ve rapor alma işlemlerini yürütür. |
| View | Razor, yalnızca ekran için gereken ViewModel'i kullanır. Örneğin inceleme ekranına resim, model durumu ve izin verilen eylemler gelir. |
| Controller | Kullanıcı yetkisini ve formu kontrol eder, ilgili uygulama işlemini çağırır, sonucu View veya yönlendirme olarak döndürür. Oran hesaplamaz. |
| Altyapı | EF Core ve Npgsql ile veri erişimi, özel dosya saklama, Python HTTP istemcisi ve servis yapılandırması. |
| Python | Görüntüyü çözer, modele hazırlar, skor ve varsa konum üretir. Üretim veritabanına erişmez. Eğitim ayrı bir çevrimdışı işlem. |

### Klasörler ve hedef sorumlulukları

[Görsel analiz tasarımı](../vision/README.md) ve [ortak sözleşme](../contracts/README.md) için klasörler açıldı. Bu iki dizin Python ve sözleşme dosyalarını içeriyor. Aşağıdaki .NET sorumluluklarından görüntü saklama ve arka plan işi de henüz uygulanmadı.

```text
src/
  Quality.Web/              Controllers, Views, ViewModels, Workers, wwwroot
  Quality.Application/      Production, Inspections, Reporting, dış servis arayüzleri
  Quality.Domain/           Ürün, operasyon, inceleme ve durum kuralları
  Quality.Infrastructure/   Persistence, ImageStorage, VisionClient
vision/
  api/app/                  Tahmin ve sağlık uçları
  experiments/              Veri denetimi, eğitim, değerlendirme
  tests/                    Python birim ve sözleşme testleri
contracts/                  Ortak API kuralları ve örnek yanıta bağlantı
tests/                      .NET birim ve entegrasyon testleri
docs/                       Araştırma, tasarım ve deney kayıtları
```

Bağımlılıklar Web → Application → Domain ve Infrastructure → Application yönünde. Web başlangıçta somut altyapı sınıflarını arayüzlere bağlar. Domain, veritabanı ve HTTP ayrıntılarını bilmez. İlk çalışan sürüm için sınıfları ihtiyaç oldukça ekle.

## 2. ERP panelinde kim ne yapar?

Mevcut arayüz Üretim Yöneticisi için tasarlandı. Yönetici tüm hatları izler, iş emirlerini düzenler, durumları izler ve planlama senaryolarını karşılaştırıp onaylar. [Operatör istasyonunda](http://localhost:5016/Operations/Station) seçilen iş emri ve çalışanın durumu birlikte kaydedilir. Mola ve duruşun nedeni zorunludur. Yönetici formunda bu alanlar yer almaz. [Giriş ve yetki](../src/Quality.Web/Startup.cs) çerezle çalışır. İşaretlenmemiş her ekran yalnız yöneticiye açıktır, personel ekranları tek tek açılır. Giriş denemeleri ziyaretçi başına dakikada 10 ile sınırlıdır. Development dışında çerezler yalnız HTTPS ile gider. Güvenlik başlıkları satır içi betiği engeller, yeni betikler `wwwroot/js` altına yazılır. [Çeviri](../src/Quality.Web/Localization/Texts.cs) yalnız ekranda yapılır, veritabanı değerleri Türkçe kalır. [FactoryLogReader](../src/Quality.Infrastructure/Persistence/FactoryLogReader.cs) kumaş kontrolü atamalarından aynı filtrelerle set, kontrol ve rapor görünümlerini üretir. Üretim ve raporlama set başına son durumu, kalite ise her kontrolü ayrı gösterir.

Tablo hedef sorumlulukları gösterir. D05 kararıyla ilk demoda sonuçları üretim yöneticisi onaylar. Ayrı kalite uzmanı hesabı tanımlanmadı. Sonraki aşamada sonuç görüntüleme ve karar verme izinleri birbirinden ayrılabilir.

| Ekran | Kullanıcı ve işlem | Çıktı |
|---|---|---|
| Üretim / İş emirleri | Planlama görevlisi ürün modeli, parti, hedef adet ve hattı seçer. Operatör ürün koduna operasyon kaydı girer. | Hedef, üretilen, inceleme bekleyen, kabul edilen birbirinden ayrı görünür. |
| Kaynaklar / Hatlar ve makineler | Hat sorumlusu makine kodu, türü, durumu ve vardiyadaki görevliyi kaydeder. | Tarihli görev geçmişi. Makine ve çalışan değişse de önceki kayıt korunur. |
| Kontrol istasyonu | Operatör ürün kodunu seçer, görüntü yükler, orijinali büyütür, işaret katmanını açar. | Görüntü ve üretim bağlamıyla tek inceleme kaydı. |
| Kalite / İnceleme kuyruğu | İnceleyen kişi bekleyenleri önceliğe göre açar. Model önerisini doğrular, reddeder veya eksik kusur ekler. | Karar, gerekçe, kusur türü, inceleyen ve zaman. |
| Kalite / Düzeltme | Karar veren kişi yeniden işlem açar. Operatör işlem sonucunu kaydeder. Yeni görüntüyle tekrar inceleme yapılır. | Aynı seri numarası altında önceki ve sonraki kontrol. |
| Raporlar / Vardiya özeti | Hat sorumlusu tarih, vardiya, hat, makine, parti, ürün modeli ve operasyona göre filtreler. | Oran, pay ve payda, kusur dağılımı, ilgili ürün listesi ve aynı filtrelerle CSV. |

Genel Bakış tüm tesisin günlük üretimini ve kalite dağılımını gösterir. [Personel ve makineler](ERP_PANELI.md) aynı atamaları farklı eksenlerde gruplar. İş emri ayrıntısı ayrı bir ekrandır. Kurgusal veriler ekranda ve dışa aktarımda işaretlenir. Ürün geçmişi, durum etiketleri, raporlar, ürün ve iş emri yönetimi, operatör karşılaştırması ve günlük, haftalık, aylık ve yıllık planlama çalışıyor. Yetkilendirme, fiilî atama ve yeni kalite kararı girişi hedef tasarımdır. Bu sürümde filtreler üretim günü ve kumaş kontrolünün bağlı olduğu vardiyayı seçer. Seçilen setlerin geçmişi, sonraki güne uzanan düzeltme olsa da korunur. Akşam vardiyasının 00.00–00.15 aralığı önceki üretim gününe aittir. Kontrolün gerçekleştiği bağımsız takvim gününe göre raporlama ayrı aşamadır.

### Siparişten onaylı plana

1. [Sipariş havuzu](../src/Quality.Infrastructure/Persistence/DemoData.Requests.cs) uygun talepleri sağlar. Yönetici bir talep seçer. Kaydetme sırasında sunucu kodu üretir, sevkiyat noktasını siparişten alır ve ürün eşleşmesini denetler. Hattın son kontrol makinesi formda bilgi amaçlıdır. Vardiyadaki kesin makineyi planlayıcı seçer.
2. [Planlanmamış işler](../src/Quality.Web/Views/Operations/Unplanned.cshtml) açık işlerden onaylı dağılımın karşıladığı setleri düşer. Öneri sayfasına GET isteği tüm açık işlerin olası yeni dağılımını hesaplar. Bu sırada veri yazılmaz.
3. [Onay işlemi](../src/Quality.Infrastructure/Persistence/PlanningService.cs) eski plan zamanı, girdiler ve dağılım üzerinden oluşturulan özeti yeniden hesaplar. Kaynaklar veya son plan değiştiyse eski öneri kaydedilmez. Onaylar PostgreSQL işlemi içinde sıraya alınır. Sürüm 3 kayıtlarında seçilen senaryo saklanır. Önceki sürümlerdeki deneme planları onaylı sayılmaz. Gerçekleşmiş görevler korunur.

## 3. Veri modeli ve izlenebilirlik

İlk senaryoda birim, seri numarası verilen **tek pantolonluk üretim seti**. Kontrol edilen bölge örneğin ön panel kumaşı. Bu aşamadaki kabul, yalnızca bu operasyonu kapsar. Üretilen set, sevk edilebilir bitmiş pantolon anlamına gelmez.

```mermaid
erDiagram
    ProductModel ||--o{ WorkOrder : model
    FabricLot ||--o{ WorkOrder : parti
    ProductionLine ||--o{ WorkOrder : plan
    WorkOrder ||--o{ ProductionUnit : set
    ProductionLine ||--o{ Assignment : hat
    Machine ||--o{ Assignment : makine
    Employee ||--o{ Assignment : gorevli
    Shift ||--o{ Assignment : vardiya
    Assignment ||--o{ OperationRun : baglam
    ProductionUnit ||--o{ OperationRun : gecmis
    OperationRun ||--o{ Inspection : kontrol
    Inspection ||--o{ AnalysisJob : analiz
    AnalysisJob ||--o| Prediction : sonuc
    Inspection ||--o| Review : karar
    Inspection ||--o{ AuditEvent : olay
    Prediction |o--o{ Review : gorulen
    DefectType ||--o{ ConfirmedDefect : tur
    Review ||--o{ ConfirmedDefect : bulgu
    Review ||--o| Rework : duzeltme
    Rework |o--o| Inspection : tekrar
```

| Kayıt | Kritik alanlar ve kural |
|---|---|
| WorkOrder, ProductionUnit | Emir kodu, model, parti, hedef, benzersiz seri, üretim zamanı. İlk sürümde bir emre tek kumaş partisi atanır. |
| Plans | Senaryo tarihi, kayıt zamanı ve iki farklı sıralamadaki vardiya dağılımının JSONB kopyası. [Hesap ve sınırlar](ERP_PANELI.md). |
| Assignment | Hat, makine, vardiya örneği, personel kodu, başlangıç ve bitiş. Aynı istasyonda aynı anda tek sorumlu varsayılır. Atama değişince eski aralık kapatılır. |
| OperationRun | Ürün, operasyon türü, gerçekleşme zamanı ve o anda geçerli atama. Geçmiş rapor, makinenin bugünkü personeline göre hesaplanmaz. |
| Inspection | Operasyon kaydı, kontrol sırası, incelenen bölge, görüntü anahtarı ve varsa önceki düzeltme kimliği. Ürün ve operasyon türü içinde sıra benzersiz. |
| AnalysisJob, Prediction | İstek kimliği, deneme sayısı, durum, sürüm, ham skor, eşik, bölge ve süre. Aynı istek için tek sonuç. Yeni modelle tekrar analiz ayrı iş kaydı açar. |
| Review, ConfirmedDefect | Kontrol başına tek kesinleşmiş karar, karar veren kullanıcı, zaman, neden ve sıfır veya daha fazla doğrulanmış kusur. Karar anında görülen tahmin kimliği boş olabilir. |
| Rework, AuditEvent | Düzeltme gerekçesi, yapılan işlem, tamamlanma zamanı ve bağlantılı yeni kontrol. Durum değişiklikleri için kim, ne zaman, hangi kayıtta, neyi değiştirdi bilgisi tutulur. |

Oturum hesabı ile üretimdeki görevli farklı kavramlar. ASP.NET Core Identity ve rol yetkileri öneriliyor. Sadece kurgusal personel kodu, görünen ad ve görev kullanılacak. Görevli ayrıntısını yetkili kullanıcı görecek. Genel rapor ve CSV'de çalışan adı olmayacak. Birlikte görülen hatalar tek başına kusurun sebebini göstermez.

## 4. Görüntüden karara

1. MVC, aktif operasyonu ve kullanıcının yetkisini doğrular. JPEG veya PNG dosyasının türü, boyutu ve çözülebilirliği denetlenir. Görsel, rastgele anahtarla web kökü dışında saklanır. Yetkili istekle okunur.
2. .NET, incelemeyi ve analiz işini aynı veritabanı işleminde oluşturur. İşlem başarısızsa sahipsiz dosyayı temizler. Kullanıcı durum ekranına döner.
3. .NET arka plan çalışanı sıradaki işi sahiplenir. Görüntüyü Python'a yollar. Tarayıcı durum bilgisini kısa aralıklarla MVC'den alır. Yarım kalan işler süre dolunca yeniden alınabilir.
4. Python, model sürümünü, skorunu, eşiği ve destekleniyorsa konumu döndürür. .NET sonucu doğrular ve kaydeder. Yüksek skor yalnızca kuyruk önceliğini değiştirir. Düşük skorlu örnek de insan incelemesine açıktır.
5. İnceleyen kişi **Kabul**, **Düzeltmeye gönder** veya **Ayır** seçer. Son iki karar için en az bir doğrulanmış kusur ve gerekçe gerekir. Okunamayan fotoğraf için yeni çekim istenir ve kusur sayılmaz. Düzeltme tamamlanınca aynı ürün için yeni bir kontrol açılır.
6. Karar ve olay kaydı birlikte yazılır. Tekrar gönderilen form, eşzamanlı ikinci kullanıcı veya geç gelen model yanıtı eski kararı ezemez. Raporlar kaydedilmiş gerçek kararlardan sorgulanır.

**İki bağımsız durum.** Analiz sırası bekliyor → işleniyor → tamamlandı veya başarısız. Kalite kontrolü inceleme bekliyor → kabul, düzeltme veya ayırma. Servis kapalıysa ekran “Analiz alınamadı, elle incele” der. Bu durumda otomatik kabul olmaz.

### Önerilen servis sözleşmesi

| İşlem | Sözleşme |
|---|---|
| GET /health/ready | Model yüklüyse 200, hazır değilse 503. |
| POST /v1/inspections/analyze | Multipart alanları `request_id`, `image`, `model_profile`. İş emri, makine ve personel bilgisi gönderilmez. |
| Başarılı yanıt | Aynı `request_id`, `model_version`, `score`, `threshold`, `regions`, `inference_ms`. Yüksek skor daha şüpheli görüntü demektir. Skor ölçeği sürüme bağlıdır. |
| Konum | Bölge varsa orijinal görselde sol üst köşeden itibaren 0–1 aralığında x, y, genişlik, yükseklik. Anomali haritasından türetilebilir. Sınıflandırmada alan boş kalır. |
| Hatalar | 422 geçersiz görselde kullanıcıya düzeltme göster. Zaman aşımı ve 503 için sınırlı yeniden deneme yap. Deneme sayısı ve süreyi ilk yerel ölçümden sonra belirle. |

Her iki tarafta aynı örnek istek ve yanıtlarla sözleşme testi çalışacak. Kimlik uyuşmazlığında veya aralık dışı koordinatlarda sonuç gösterilmeyecek. [v1](../contracts/README.md) kutuları taşır. Piksel haritası ve referans maskesi [çevrimdışı deneyde](../vision/experiments/README.md) kalır. [Kabul senaryoları](../vision/tests/README.md) canlı bağlantı kurulunca sınanacak.

## 5. Raporlama ve kabul testleri

İlk geçiş raporu seçilen operasyonun **ilk kontrolü** belirtilen vardiyaya düşen ürünleri izler. Üretim adedi için üretim zamanı, kuyruk için anlık durum kullanılır. Zamanlar UTC saklanır, vardiya sınırları Europe/Istanbul ile gösterilir. Gece yarısını geçen vardiyalar tek kayıttır.

| Gösterge | Formül |
|---|---|
| Üretilen adet | Dönemde üretimi kaydedilmiş benzersiz set sayısı |
| İnceleme bekleyen | İlgili kontrolü henüz karara bağlanmamış benzersiz setler |
| İlk geçiş oranı | İlk kontrolünde kabul edilen set / ilk kontrol kararı verilen set |
| İlk kontrolde kusurlu oranı | İlk kontrolünde düzeltmeye gönderilen veya ayrılan set / ilk kontrol kararı verilen set |
| Kusur dağılımı | Seçilen kontrol grubundaki doğrulanmış bulgu sayısı, türe göre azalan sırada. Aynı sette birden fazla kusur olabilir. |
| Düzeltme sonrası kabul | Tekrar kontrolünde kabul edilen set / tekrar kontrolü sonuçlanmış set. Birden fazla tekrar varsa rapor anındaki son sonuç kullanılır. |

Payda sıfırsa “Veri yok” yaz. Oranla birlikte pay ve paydayı göster. Çok az örnek olan makineyi otomatik riskli ilan etme. Model performansı için [bağımsız test protokolünü](VERI_VE_MODEL.md) kullan.

**Sentetik doğrulama örneği.** 10 üretilmiş setin 7'si ilk kontrolde kabul, 2'si düzeltmede, 1'i karar bekliyor. İlk geçiş 7/9 (%77,8), ilk kusurlu oranı 2/9 (%22,2). İki sette toplam üç bulgu olabilir. Biri düzeltilip kabul edilince üretim 10 ve ilk geçiş 7/9 kalır. Toplam kabul 8, tekrar kontrolünde kabul 1/1 olur. Bu sayılar test verisidir.

İlk teslimde çift gönderim, vardiya değişimi, yetkisiz görüntü erişimi, boş rapor, reddedilen alarm ve Python kesintisi sınanacak. Panel ile filtrelenmiş CSV aynı toplamları vermeli. Onaylanan kurala göre teknik kesinti manuel kararı engellemez. Tahminin kendisi ve yanlış alarm personele kusur olarak yazılmaz.

## 6. Kapsam sınırı

İlk teslimin sonunda tek bir iş emri üzerinden üretim, analiz, insan kararı ve rapor gösterilebilir olmalı. Kamera akışı, gerçek ERP bağlantısı, otomatik hat durdurma, çoklu tesis ve otomatik yeniden eğitim sonraki değerlendirmelere bırakıldı. Bu kapsam tercihleri kullanıcı reddi sayılmaz.

## Gri dokuma tahmini

[grey-r18-v3](../vision/experiments/grey-v3.md) PatchCore ve yönlü OpenCV taramasını birlikte çalıştırır. .NET aynı sözleşmede model sürümü, skor, eşik ve normalleştirilmiş kutuları alır. Sürümler arası skorlar doğrudan karşılaştırılmaz.

27 Aralık 2026 · [Konum denetimi](../vision/localization.py) FastAPI içinde kutular hesaplanmadan önce çalışır. Ayrıştırma başarısızsa yüksek skor ve boş bölge listesiyle elle inceleme gerekir.
- 27 Aralık 2026 · [loc2](../vision/experiments/holes-loc2.md) aynı API sözleşmesiyle çalışır. Skor, görüntü anomalisi ile yerel çekirdek kontrastının eşik ölçeğindeki maksimumudur. Maske ve kutular özgün kareye göre ölçeklenir. Önceki kayıtlar kendi sürümleriyle korunur.
