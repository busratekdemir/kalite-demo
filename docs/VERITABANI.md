# PostgreSQL ve Entity Framework Core ile üretim takibi

27 Aralık 2026 · PostgreSQL 18.4 · EF Core 10.0.16 · Npgsql EF sağlayıcısı 10.0.4

**İlk deney.** [IE-0001 ayrıntısında](http://localhost:5016/?code=IE-0001) 120 planlanan ve 10 üretilen set görüyoruz. Peki 11 kontrol nasıl yapılmış olabilir? Sekizinci set düzeltmeden sonra yeniden incelendi. Aşağıdaki adımlarda bu ayrımın kodda nasıl korunduğunu inceleyebilirsin.

## 1. Önce bir satırın anlamını belirle

Bir iş emri, bir model ve kumaş partisi için planlanan işi gösterir. Bir üretim seti tek pantolonluk parçaları temsil eder. Bir kontrol ise o setin bir operasyonundaki tek incelemedir. Böylece bir ürün tekrar incelendiğinde yalnızca yeni bir kontrol satırı eklenir.

Her tabloda `Id` adında PostgreSQL tarafından üretilen bir `bigint` birincil anahtar var. Bu değer satırı tanımlar. Örneğin `ProductionUnits.WorkOrderId` başka bir tablonun anahtarını tutar ve buna yabancı anahtar denir. Operatörün gördüğü `IE-0001` iş emri kodu ve `SET-0008` seri numarası ayrı, benzersiz alanlardır.

## 2. Tabloları bağla

19 uygulama tablosu ve 20 yabancı anahtar var. EF'in uygulanan sürümleri takip ettiği `__EFMigrationsHistory` bu sayıya dahil değil.

```mermaid
erDiagram
    ProductModels ||--o{ WorkOrders : model
    FabricLots ||--o{ WorkOrders : parti
    ProductionLines ||--o{ WorkOrders : plan
    WorkOrders ||--o{ ProductionUnits : uretim
    ProductionUnits ||--o{ OperationRuns : operasyon
    ProductionLines ||--o{ Assignments : hat
    Machines ||--o{ Assignments : makine
    Employees ||--o{ Assignments : gorevli
    Shifts ||--o{ Assignments : vardiya
    Assignments ||--o{ OperationRuns : atama
    OperationRuns ||--o{ Inspections : kontrol
    Inspections ||--o| Reviews : karar
    Reviews ||--o{ ConfirmedDefects : bulgu
    DefectTypes ||--o{ ConfirmedDefects : tur
    Reviews ||--o| Reworks : duzeltme
    Reworks |o--o| Inspections : tekrar
    Inspections ||--o{ AuditEvents : gecmis
    Inspections ||--o{ AnalysisJobs : analiz
    AnalysisJobs ||--o| Predictions : tahmin
    Predictions |o--o{ Reviews : gorulen
```

| İlişki | Veritabanındaki karşılığı | Bu projedeki anlamı |
|---|---|---|
| Bire çok | Aynı `WorkOrderId` birçok sette kullanılabilir. | 120 adet hedefli emre şu anda 10 set bağlı. |
| Bire sıfır veya bir | `Reviews.InspectionId` benzersizdir. | Karar bekleyen kontrolün henüz kararı yok. Aynı kontrole iki karar eklenemez. |
| Zaman içinde çoka çok | `Assignments` çalışan ve makineyi hat ve vardiyayla birlikte saklar. | MK-01'de sabah Ali Demir, akşam Fatma Durmaz çalışabilir. |
| İsteğe bağlı bağlantı | `Reviews.PredictionId` boş kalabilir. | Model çalışmadan elle karar verilebilir. Bir tahmin oluştuğunda kendiliğinden karar yazılmaz. |

Üretim sınıfları [WorkOrder.cs](../src/Quality.Domain/Production/WorkOrder.cs) ve [Assignment.cs](../src/Quality.Domain/Production/Assignment.cs) içinde. [Inspection.cs](../src/Quality.Domain/QualityControl/Inspection.cs) kararları, doğrulanmış kusurları ve düzeltmeleri tanımlar. [AnalysisJob.cs](../src/Quality.Domain/QualityControl/AnalysisJob.cs) analiz isteğini ve model sonucunu tanımlar. Son iki analiz tablosu boş. Henüz çalışan bir model yok.

## 3. C# sınıflarından şema oluştur

[QualityDbContext](../src/Quality.Infrastructure/Persistence/QualityDbContext.cs) bir veritabanı oturumunda tabloları sorgulayıp yapılan değişiklikleri kaydeder. Örneğin `db.WorkOrders` iş emirlerine erişim sağlar. EF Core, `WorkOrderId` ve `WorkOrder` gibi isimlerden yabancı anahtarı ve nesne bağlantısını tanır. Özel kuralları `OnModelCreating` içinde ekledik.

- `HasIndex(...).IsUnique()` aynı seri numarasının tekrar yazılmasını engeller.
- `HasCheckConstraint` miktarın pozitif olmasını, zaman aralığının geçerli olmasını ve düzeltme veya ayırma kararında gerekçe girilmesini denetler.
- `DeleteBehavior.Restrict` bağlı kayıt varken üst kaydın silinmesini engeller. Makine silme denemesiyle kontrol edildi.
- [İlk migration](../src/Quality.Infrastructure/Persistence/Migrations/20261226222443_InitialQuality.cs) içindeki PostgreSQL kuralları aynı makineye çakışan atamaları engeller. Bitiş anı aralığın dışındadır. 14.15'te biten atamanın yerine tam 14.15'te yenisi başlayabilir. Operasyon eklenirken atamanın zamanı ve hattı, tekrar kontrolde ise aynı operasyonun tamamlanmış düzeltmesi kontrol edilir.

**Migration** şemayı değiştiren sürümlü bir tariftir. `Up` değişiklikleri uygular. `Down` geri dönüşü tanımlar. [Model anlık görüntüsü](../src/Quality.Infrastructure/Persistence/Migrations/QualityDbContextModelSnapshot.cs) bir sonraki değişikliği hesaplamak içindir. PostgreSQL'e özgü ek SQL kuralları otomatik model karşılaştırmasının dışında kalır. Bu kurallar değişirse yeni migration içinde açıkça güncellenmeli.

## 4. Yerel kurulum ve tekrar çalıştırma

Bu Mac'te rol ve iki veritabanı oluşturuldu. Mevcut PostgreSQL sunucusunun ayarları değiştirilmedi. Aşağıdaki üç komut **yalnızca boş bir yerel PostgreSQL kurulumu** içindir. Bu makinede tekrar çalıştırmaya gerek yok.

```sh
createuser -h /tmp --no-superuser --no-createdb --no-createrole quality_demo_app
createdb -h /tmp -O quality_demo_app quality_demo
createdb -h /tmp -O quality_demo_app quality_demo_tests
```

Bu Mac'te PostgreSQL yerel Unix soketi üzerinden parola sormadan bağlanmaya izin veriyor. Geliştirme ayarı [appsettings.Development.json](../src/Quality.Web/appsettings.Development.json) içinde. Farklı bir sunucuda `ConnectionStrings__Quality` ve testlerde `QUALITY_TEST_CONNECTION` ortam değişkenleri kullanılabilir. Test veritabanının adı `quality_demo_tests` olmalı. Sunucuda `btree_gist` eklentisi bulunmalı. Bu kurulum geliştirme içindir. Canlı kullanımda şema sahibi ile uygulama rolünü ayırmak gerekir.

Proje kökünde önce `dotnet tool restore` ve `dotnet restore` çalıştırılır. İlk migration zaten oluşturuldu. Mevcut dosyaları uygulamak ve örneği yüklemek için şu komutlar yeterli.

```sh
dotnet ef database update --project src/Quality.Infrastructure --startup-project src/Quality.Web -- --environment Development
dotnet run --project src/Quality.Web --launch-profile http -- --seed-demo
```

[DemoData.cs](../src/Quality.Infrastructure/Persistence/DemoData.cs) yalnızca açıkça çağrıldığında çalışır. İlk örneği `IE-0001` koduyla kurar. [Genişletme](../src/Quality.Infrastructure/Persistence/DemoData.Expanded.cs) eski iki çalışanın görünen adlarını günceller ve ilk emrin eksik sipariş bilgisini doldurur. `IE-0002` varsa ek örnekleri tekrar yüklemez. [İstasyon örnekleri](../src/Quality.Infrastructure/Persistence/DemoData.Stations.cs) MK-04 yoksa IE-0003 için kabul edilmiş sabah setlerine akşam kesim, dikiş ve ütü işlemleri bağlar. Yeni set oluşturulmaz. Bu işlem eksik kayıtları onarmaz. Başlangıçta veritabanı silinmez veya yeniden yaratılmaz.

[ProductionPlanning](../src/Quality.Infrastructure/Persistence/Migrations/20261227031023_ProductionPlanning.cs) ürün başına standart süreyi (1–420 dk), sipariş numarası, müşteri, geliş ve teslim tarihi ile önceliği ekler. İlk sürümde tek sipariş tek iş emrine bağlıdır. Sipariş numarası benzersizdir. Plans tablosu ayrı bir senaryo kopyası tutar. JSONB içindeki iş emri ve çalışan değerleri sonradan değişse bile geçmiş senaryodaki bilgiler korunur.

[ManagerWorkflow](../src/Quality.Infrastructure/Persistence/Migrations/20261227041140_ManagerWorkflow.cs) modelin kumaş, renk, kalıp ve görsel numarasını, işin başlangıç gününü, iş emri ve çalışanın durumuyla nedenini ekler. [Yönetici örnekleri](../src/Quality.Infrastructure/Persistence/DemoData.Manager.cs) eski demo vardiyalarını ve ilişkili zamanları işlem içinde taşır. Saatler İstanbul yerel saatinde 06.00–14.15 ve 14.15–ertesi gün 00.15 olur. On vardiya, 45 atama, 16 ürün, 8 iş emri, 9 çalışan ve 6 makine vardır. Eski planlar saklanır. Arayüz yeni kurallara uygun sürüm 2 planlarını kullanır.

[SupplyAndPhotos](../src/Quality.Infrastructure/Persistence/Migrations/20261227115351_SupplyAndPhotos.cs) sipariş numarası benzersiz olan SupplyRequests tablosunu, ürünlerde ImageKey ve ImageData alanlarını ekler. Yeni siparişler ürün kimliğine bağlıdır. Bağlantı iş emrine benzersiz sipariş numarasıyla kurulur. Önceki CustomerName sütunu korunup arayüzde sevkiyat noktası olarak kullanılır. Ürün fotoğrafları bytea türünde saklanır. Tek fotoğraf en fazla 5 MB olabilir.

[FabricReference](../src/Quality.Infrastructure/Persistence/Migrations/20261227181949_FabricReference.cs) FabricLots tablosuna referans adını, fotoğraf sayısını ve tanıtma zamanını ekler. Üçü birlikte dolu veya birlikte boştur. Var olan kayıtlar değişmez.

[Yıllık veri](../src/Quality.Infrastructure/Persistence/DemoData.Year.cs) 2026'da 50 hafta boyunca pazartesi sabahı ve çarşamba akşamı için 24–36 setlik kurgusal örnekler ekler. Çakışan atama, seri veya emir varsa ilgili gün atlanır. 22–26 Aralık'taki 534 setlik yoğun senaryo korunur. Çakışmasız yüklemede 108 emir, 100 yeni atama ile toplam 145 atama, 3.534 set, 3.787 kontrol ve 304 bulgu vardır. Sekiz yeni sipariş iş emrine dönüştürülmeyi bekler. [HTTP testleri](../tests/Quality.Web.Tests/WorkflowPageTests.cs) onay, bildirim ve dosya yükleme işlemlerini geçici test şemasında sınar.

Yeni bir şema değişikliği gerektiğinde önce sınıf ve kurallar güncellenir. Sonra örneğin `dotnet ef migrations add AddMachineMaintenance --project src/Quality.Infrastructure --startup-project src/Quality.Web` ile yeni migration oluşturulur. Bu örnek komutu şimdilik çalıştırma. Üretilen SQL incelendikten sonra `database update` uygulanır.

## 5. MVC içinde veriyi oku

1. [Program.cs](../src/Quality.Web/Program.cs) PostgreSQL sağlayıcısını kaydeder ve her web isteğine kendi DbContext nesnesini sağlar.
2. [HomeController](../src/Quality.Web/Controllers/HomeController.cs) kod ile [IWorkOrderReader](../src/Quality.Application/Production/IWorkOrderReader.cs) üzerinden sorgu ister. Ana sayfa tüm emirleri kapsar. İş emri gerektiren diğer bölümlerde varsayılan kod `IE-0001`. Bilinmeyen kod HTTP 404 döndürür.
3. [WorkOrderReader](../src/Quality.Infrastructure/Persistence/WorkOrderReader.cs) iş emri özetini, son üretim tarihini, atamaları ve seçilen setlerin kontrollerini okur. Set ve kontrol adetlerini ayrı hesaplar.
4. [Razor görünümü](../src/Quality.Web/Views/Home/Index.cshtml) seçilen paneli gösterir. Personel bölümünde kurgusal görevli adları bulunur. CSV'de personel alanı yoktur.

## 6. Ürün geçmişini kendin incele

```sh
psql -h /tmp -U quality_demo_app -d quality_demo -f docs/URUN_GECMISI.sql
```

[Sorgu](URUN_GECMISI.sql) bir satırda bir kontrol gösterir. `LEFT JOIN` henüz kararı olmayan kontrolü de korur. Kusurlar her karar için bir araya getirilir. Böylece iki kusuru olan bir set iki kez sayılmaz.

| Seri | Görevli | Kontrol | Karar | Kusur | Yapılan işlem |
|---|---|---|---|---|---|
| SET-0008 | Fatma Durmaz | 1 | Düzeltme | Leke | Ön panel değiştirildi |
| SET-0008 | Fatma Durmaz | 2 | Kabul | — | — |

İlk kontrolde 7 kabul, 2 düzeltme ve 1 bekleyen set var. İlk geçiş 7/9, yani %77,8. Tekrar kontrolden sonra toplam kabul 8'e çıkar. Üretim 10 sette kalır. Bunlar kurgusal üretim verileridir.

## 7. Doğrulama ve sınırlar

`dotnet test Quality.slnx` her çalışmada [geçici bir test şeması](../tests/Quality.Web.Tests/PostgresFixture.cs) oluşturur, migration'ı uygular ve örnek veriyi yükler. Test sonrasında yalnızca bu şemayı kaldırır. [Veritabanı testleri](../tests/Quality.Web.Tests/DatabaseTests.cs) ilişki ve sayım kurallarını, [MVC testleri](../tests/Quality.Web.Tests/HomePageTests.cs) ise gerçek sorgunun sayfaya yansımasını denetler.

Bu aşamada kullanıcıdan karar alan bir yazma ekranı yok. Bir sonraki iş, karar, bulgu ve olay kaydını tek işlemde yazmak. Düzeltmede en az bir doğrulanmış kusur bulunması ve seçilen tahminin aynı kontrole ait olması gibi tablolar arası kurallar henüz tam uygulanmadı. Kimlik doğrulama ve Python servisi ayrı aşamalar.

Teknik başvuru için [EF Core migration belgeleri](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/), [Npgsql sağlayıcısı](https://www.npgsql.org/efcore/) ve [PostgreSQL zaman aralıkları](https://www.postgresql.org/docs/18/rangetypes.html) kullanılabilir.

**Kumaş uyumu · 27 Aralık 2026** · Örnek ürünler, KM-043–045 açıklamaları ve sekiz iş emrinin partisi kısa süre gri ve sarı dokumaya uyarlandı, ardından ilk hâline döndürüldü. Örnek veri yükleyicisinde bu adım yok. Yedekler `~/Datasets/HugoBoss_Demo/backups` altında.
