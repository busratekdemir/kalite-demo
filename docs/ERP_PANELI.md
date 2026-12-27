# ERP paneli nasıl çalışıyor?

27 Aralık 2026 · [Yerel panel](http://localhost:5016/) · Bağımsız öğrenci demosu

## 1. Tasarım ve ekran düzeni

Genel Bakış ve Kalite Kontrol sayfalarında **Üretim Yöneticisi** menüsündeki dördüncü seçenek kumaş görüntüsü yükleme formunu, beşinci seçenek operatör istasyonunu açar.

Açık zemin ve beyaz menü üzerindeki mavi seçimler, yeşil kabul, turuncu bekleyen kontrol, mercan düzeltme ve gri ayrılan setleri gösterir. Etiket ve sayılar renkten bağımsız okunabilir. Inter yazı tipi ve Lucide simgeleri yerel dosyalardan yüklenir. Dar ekranlarda menü kapanır, özet iki sütuna, grafikler tek sütuna geçer.

Bu tasarım şirkete ait bir yazılımın ekranı değildir. Araştırmadaki HB-02 ve HB-03 kayıtları makine, atama ve ürün geçmişini aynı akışa almamıza, HB-05 ve HB-06 ise hat verilerini kontrol sonuçlarına bağlamamıza dayanak oldu.

### Yönetici için ilk bakış

[Genel Bakış](http://localhost:5016/) son atamayı içeren takvim haftası için bütün iş emirlerini bir arada gösterir. Gün, hafta, ay ve yıl kısayolları başlangıç tarihini içeren dönemi seçer. Özel aralık en fazla 366 gündür. Uzun dönemlerde sütunlar haftalara veya aylara göre gruplanır. Üç sayıdan birine dokununca gün ve iş emri listesi açılır. İndirme düğmesi günlük toplamları CSV olarak verir. Kişi isimleri dışa aktarılmaz.

[Yıllık görünüm](http://localhost:5016/?from=2026-01-01&to=2026-12-31) için dönem düğmesiyle takvimi aç. Başlangıç veya bitiş alanına dokunarak hangi tarihi değiştireceğini seçebilirsin. Ay ve yıl menüleri doğrudan geçiş sağlar. Tarihi seçtikten sonra Uygula düğmesini kullan. Formlardaki tek tarih alanı gün seçince kapanır.

2026 yılı için 100 tamamlanmış örnek iş emri 50 haftaya yayıldı. 3.000 yeni setin yanı sıra son haftadaki yoğun senaryo da korunduğu için Aralık grafikte yüksek görünür. Toplam 108 emirden dördünde henüz üretim yok.

22–26 Aralık 2026 örneğinde 534 setin son kumaş kontrolünde 465 kabul, 19 bekleyen, 23 düzeltme ve 27 ayrılan set var. Günlük üretim çizgisi sırasıyla 114, 111, 84, 114 ve 111 set gösterir. Halka son durumu, personel ayrıntısındaki ilk kabul oranı ilk kararı kullanır.

Özet çubukları, listede işi olan ilk dört kişiyi ve ilk dört makineyi gösterir. Tümü bağlantısı tarihleri korur. Çubuk uzunluğu o listedeki en yüksek saatlik değere göre çizilir. Yüzde veya hedef anlamına gelmez.

### Yönetici olarak inceleme

Sağ üstteki Üretim Yöneticisi menüsünden iş emirlerine, planlamaya ve raporlara ulaşılır. Yönetici tüm hatları birlikte izler. İş emrinin ve personelin operatör tarafından bildirilen son durumunu okur. Bunlar tarihsel vardiya kaydı veya canlı makine sinyali değildir.

- [Üretim](http://localhost:5016/?section=production) 3.534 seti ve her birinin son kararını, [Kalite Kontrol](http://localhost:5016/?section=quality) tekrarlarla 3.787 kontrolü listeler. İlk sürümdeki üstten iş emri seçimi kaldırıldı. Seri, ürün, iş emri, parti ve çalışan aranabilir. Durum, tarih, hat, makine, iş emri, vardiya ve kusur filtreleri birlikte kullanılabilir.
- [Leke filtresi](http://localhost:5016/?section=quality&defect=Leke&from=2026-12-22&to=2026-12-26) ile 22–26 Aralık döneminde 20 kontrol kalır. Satırdan ürün görselini ve örnek kumaşı aç. Kusur maskesi ile kumaş arasında geçiş yap. [Görsel kaynakları](VERI_VE_MODEL.md) kurgusal seriyle temsilî olarak eşleştirildi. Delik için eşleşen WFDD örneği olmadığından yalnız açıklama gösterilir.
- [Raporlar](http://localhost:5016/?section=reports) son durum, zaman, hat, vardiya, kusur ve makine dağılımlarını aynı filtrelerle hesaplar. Son kararı kabul olsa bile ilk kontroldeki kusur sayılır. 304 bulgu 304 farklı set anlamına gelmez. CSV, süzülmüş satırları personel adı olmadan verir.
- Yönetici Genel Bakış veya Kalite Kontrol üzerinden [sonuçları](http://localhost:5016/Analysis) açar. [Personel](http://localhost:5016/Analysis/Upload) yalnızca bekleyen KM-042 kontrolüne bir görüntü yükler. Yönetici kabul, düzeltme veya ayırma kararı verir. Son iki karar için kusur seçilir. Demo hesabı sabittir.

**Onaylanmış çalışma kuralları** · Servis çalışmazsa manuel karar açık kalacak. Uyarı sayısı ve kontrol bekleyen ürün sayısı ayrı tutulacak. Model tahmini personelin kusur sayısını veya ilk kabul oranını doğrudan değiştirmeyecek. [Mevcut hesap](../src/Quality.Infrastructure/Persistence/ComparisonService.cs) insan kararını ve doğrulanmış bulguları kullanıyor. İleride ayrı kalite yetkisi tanımlanırsa aynı ekranı kullandırabiliriz.

**Yönetici akışı** · Personel operatör istasyonundan dosya yükler. Genel Bakış ve Kalite Kontrol ekranlarındaki bağlantılar tüm dönemlerdeki analizleri açar. İnceleme ekranı son 50 kaydı gösterir ve bekleyenlere öncelik verir. Kabulde kusur boş kalır. Düzeltme ve ayırma kararlarında doğrulanmış bulgu gerekir.

## 2. Veritabanından ekrana

Ana sayfa [ComparisonService](../src/Quality.Infrastructure/Persistence/ComparisonService.cs) üzerinden gerçekleşen atamaları ve benzersiz üretim setlerini ayrı hesaplar. [Summary](../src/Quality.Web/Views/Home/Summary.cshtml) özet grafikleri gösterir. [İş emri ayrıntısı](http://localhost:5016/?code=IE-0001) için akış aşağıdadır.

1. [HomeController](../src/Quality.Web/Controllers/HomeController.cs) adres çubuğundaki kodu, günü, vardiyayı ve bölümü okur.
2. [WorkOrderReader](../src/Quality.Infrastructure/Persistence/WorkOrderReader.cs) EF Core ile o iş emrine bağlı üretim setlerini, kumaş kontrollerini ve makine atamalarını getirir. Varsayılan tarih seçili emrin son üretim günüdür. Saatler İzmir saatine çevrilir.
3. [ProductionReport](../src/Quality.Application/Production/IWorkOrderReader.cs) ilk kararları, doğrulanmış kusurları ve kontrol geçmişini hesaplar. [DashboardViewModel](../src/Quality.Web/ViewModels/DashboardViewModel.cs) etiket ve sayı biçimlerini hazırlar.
4. [Index](../src/Quality.Web/Views/Home/Index.cshtml) menü ve filtreleri oluşturur. Özet, grafikler, kontrol tablosu, bölüm içerikleri ve diyaloglar ayrı Razor dosyalarındadır.
5. [CSS](../src/Quality.Web/wwwroot/css/site.css) sayfa düzenini, [JavaScript](../src/Quality.Web/wwwroot/js/site.js) seri aramasını, grafik geçişini, pencereleri ve liste filtrelerini yönetir. Tarih ve vardiya değiştiğinde sunucu yeniden sorgulanır.

## 3. IE-0001 iş emrinde demo akışı

Sunum için [demo rehberini](DEMO.md) kullan. Aşağıdaki sayılar demo panelinin (5017) başlangıç hâline aittir. Çalışma panelinde (5016) SET-0010 için karar verildiğinden sayılar farklıdır.

| İşlem | Beklenen sonuç |
|---|---|
| 24 Aralık 2026, tüm vardiyalar | 10 set, %77,8 ilk geçiş, 3 doğrulanmış kusur, 1 bekleyen kontrol |
| Üretim akışını saatliğe geçir | 06.00–07.00 arasında beş, 14.00–15.00 arasında dört, 15.00–16.00 arasında bir set. Saat etiketi aralığın sonunu gösterir. |
| Akşam vardiyasını seç | 5 set, 4 ilk karar ve 2 ilk kabul. İlk geçiş %50. |
| Ctrl+K veya ⌘K ile 0008 ara, Enter'a bas | Leke, ön panel değişimi ve ardından kabul edilen ikinci kontrol görünür. |
| Kalite dağılımında Bekleyen'i seç | Üretim listesinde SET-0010 görünür. |
| Kalite Kontrol'de IE-0001 ve Kusur bulunanlar filtrelerini uygula | SET-0008 ve SET-0009 için birer kusurlu kontrol. Toplam üç bulgu var. |
| Rapor indir | Kalite Kontrol bölümünde kontrol, diğer bölümlerde set başına bir CSV satırı. Tarih, vardiya ve etkin durum filtresi korunur. Personel kodları dosyaya girmez. |

İlk geçiş 7/9 ile son kabul dağılımı 8/10 farklı sorulara cevap verir. Birincisi ilk incelemesi sonuçlanan setleri, ikincisi her setin son durumunu sayar. Plan adedi iş emrinin tamamına aittir. İş Emirleri filtresi, başlangıç–teslim aralığı seçilen dönemle kesişen işleri getirir. Bir işin gerçekleşen miktarı tüm dönem içindir. Seri araması yalnızca seçili üretim dönemini kapsar.

## 4. Ürün ve iş emri yönetimi

1. [Ürünler](http://localhost:5016/Operations/Products) ekranında model kodu, ürün adı ve set başına standart süreyi gir. Kumaş, renk ve kalıp girilebilir. Dosya seç sistemin dosya yöneticisini açar. En fazla 5 MB JPEG, PNG veya WebP desteklenir. Yeni fotoğraf seçilmezse mevcut görsel korunur. Görseli değiştirirken önizlemesi formda açılır. Örneğin 9 dakikalık bir modelden sabah vardiyasında 55 tam set çıkar.
2. [İş Emirleri](http://localhost:5016/Operations/Orders) ekranında İş emri ekle ve Sipariş seç ile havuzu aç. Kod otomatik üretilir. Siparişten model, sevkiyat noktası, miktar ve tarihler gelir. Başlangıcı, hattı, kumaş partisini ve kontrol bölgesini kontrol et. Hat üretim istasyonlarını gruplar. Listede son kullanılan makine gösterilir. Plan kesin makine ve vardiya önerisini üretir. İlk sürümde bir sipariş tek iş emriyle temsil edilir. Öncelik aynı teslim gününde devreye girer.
3. [OperationsController](../src/Quality.Web/Controllers/OperationsController.cs) formları doğrular. [CatalogService](../src/Quality.Infrastructure/Persistence/CatalogService.cs) benzersiz kodları ve bağlantıları denetler. Kayıt değişiklikleri doğrulama belirteçli POST istekleriyle yapılır. Başarılı işlemden sonra listeye dönülür.
4. Arama kutusundan sevkiyat noktasını veya siparişi bul. İş emri koduna tıklayarak o emrin son üretim gününü gör. Demo hakkında içinden [Operatör istasyonunu](http://localhost:5016/Operations/Station) aç. Çalışanı, işi ve durumu seç. Molada ve Duraklatıldı için neden zorunludur. Mola etiketi sarı renkte yumuşakça yanıp söner. Hareketi azaltma tercihi açıksa sabit kalır.
5. Silme onay ister. Bir iş emrine bağlı ürün ve üretim geçmişi olan iş emri silinemez. Üretim başladıktan sonra kod, model, hat ve parti sabit kalır. Hedef gerçekleşen miktarın altına inemez.

### Kumaşı tanıt

Yönetici **Görüntü inceleme → Kumaşı tanıt** ekranında partiyi seçer ve 3–10 sağlam fotoğraf yükler. Parti bundan sonra personelin yükleme listesine girer. Yeniden tanıtma eski kararları ve tahminleri değiştirmez. KM-042 hazır modelini kullanır, bu ekrandan değiştirilemez.

### Düzeltme ve tekrar kontrol

1. Operatör istasyonunda **Düzeltmeyi bitir** ekranını aç, seti seç ve yapılan işlemi yaz.
2. Aynı operasyona yeni bir kontrol açılır. İlk kontrolün kararı değişmez, ilk kabul oranı aynı kalır.
3. Yönetici **Görüntü inceleme** sayfasındaki Tekrar kontrol bölümünde kararını verir. Gri dokumada istenirse önce fotoğraf yüklenir.

## 5. Aynı makinede iki operatör

[Personel](http://localhost:5016/Operations/Staff) sayfasında MK-01 için 22–26 Aralık 2026 tarihlerini seç. Başlangıçta tüm çalışanlar görünür. Çalışan ve makine filtrelerini birlikte kullanabilirsin. Satırı genişletince gün, vardiya saatleri, hat, makine, işlem, ürün, iş emri, adet ve varsa ilk kabul açılır. [Sorgu](../src/Quality.Infrastructure/Persistence/ComparisonService.cs) o aralıkta başlayan atamaları tüm iş emirlerinden toplar.

| Kurgusal operatör | Atama süresi | Set | Set / saat | İlk kabul / karar | İlk geçiş | Kusur |
|---|---:|---:|---:|---:|---:|---:|
| Ali Demir | 44,75 sa | 87 | 1,94 | 71 / 83 | %85,54 | 12 |
| Fatma Durmaz | 46,5 sa | 77 | 1,66 | 59 / 72 | %81,94 | 14 |

Makine ortalaması 164 / 91,25 ≈ 1,80 set/sa. Bir setin kumaş kontrolü operasyonu bir kez sayılır. Kararı beklenen setler ilk geçiş paydasına girmez. Tekrar kontrolleri ayrı üretim sayılmaz. Kusur sayısı tüm kontrollerdeki doğrulanmış bulguları kapsar. Atama süresinde mola ve duruşlar bulunabilir. Ürün zorluğu, parti ve vardiya koşulları farklı olabilir. Bu nedenle veriler bir kişisel sıralama veya kusurun nedeni olarak yorumlanamaz.

[Makineler](http://localhost:5016/Operations/Machines) aynı kayıtları makineye göre gruplar. MK-01–03 kumaş kontrolü yapar. MK-04 otomatik kesim, MK-05 düz dikiş ve MK-06 buharlı ütüdür. Deniz Aydın, İrem Şahin ve Murat Koç bu üç istasyonda dönüşümlü çalışır. Bir set her aşamada bir işlem olarak görünür. Fabrika üretim toplamına yalnız bir kez eklenir. Hız hesabı işlemlerin görev saatine oranıdır. Gerçek çalışma süresi, duruşlar ve hedef çevrim hızı bilinmediği için OEE ölçülmez.

## 6. Planlama demosu

Plan kumaş kontrolü deneyimi olan altı operatör ve üç kontrol masasıyla sınırlıdır. Takip eden aşamalar kontrol kapasitesini artırmaz.

[Planlama](http://localhost:5016/Operations/Planning) ekranında 28 Aralık 2026 başlangıçlı örnek planı aç. Bir hafta seç ve İşleri planla düğmesine bas. Teslim takviminde her işin başlangıcı, teslimi, kalan miktarı ve riski görünür. Satırı açınca operatör, makine, saat aralığı ve miktar gelir. Planları karşılaştır bölümünden diğer senaryoya geç.

- [Planlama servisi](../src/Quality.Infrastructure/Persistence/PlanningService.cs) üretimi açık siparişlerin kalan setlerini alır. Aktif makinenin başlangıç öncesi son tamamlanan atamasından hattı belirler. Daha önce o makinede çalışmış ve müsait operatörler arasından planda daha az dakika atanmış kişi seçilir. Eşitlikte kimlik sırası kullanılır.
- [Algoritma](../src/Quality.Application/Production/Scheduler.cs) seçilen başlangıçtan itibaren bir gün, hafta, ay veya yıl için iki vardiyayı tarar. Sabah 06.00–14.15 toplam 495, akşam 14.15–ertesi gün 00.15 toplam 600 brüt dakikadır. Günde kişi başına en fazla bir vardiya varsayılır. Mevcut görevleri olan çalışanlar o gün, dolu makineler o vardiyada dışarıda kalır. Başlamış vardiyalar yeni planlara alınmaz.
- Siparişin hem geliş hem iş başlangıcı dikkate alınır. Duraklatılmış iş ve çalışan plan dışı kalır. Geçici molanın bir sonraki vardiyaya kadar biteceği varsayılır. En yakın teslim önceliklidir. Tarih eşitse önce öncelik, ardından iş emri kodu kullanılır. Aynı vardiyada birden fazla sipariş işlenebilir. Karşılaştırma için aynı kaynaklarla geliş tarihi ve kod sırası da denenir.
- Risk, termin günü dahil o tarihe kadar tamamlanamayan setlerdir. Dönem sonrasında teslim edilecek işler bu riske girmez. Takvime hiç sığmayan setler ayrıca gösterilir. Kapasite kullanımı planlanan dakika toplamının uygun makine ve vardiyalar için hesaplanan brüt dakikaya oranıdır.
- **28 Aralık 2026 örneği** · 896 kalan setten 766 tanesi planlandı. IE-0007 için kumaş partisi onayı beklendiğinden 130 set plana girmedi. Altı operatörle brüt kapasite kullanımı %32. Geliş sırası 235, teslim önceliği 225 seti riske bırakıyor. Üç işin termin riski var. Plan dışında kalan miktarla teslim riski farklı ölçülerdir.
- **İşleri planla** yalnız öneri oluşturur. Vazgeç düğmesi kaydetmeden geri döner. Onayla ve kaydet seçilen dağılımı geçerli plan yapar. Onaylı planı gör → Yeni öneri üzerinden eşit yükteki çalışanların önceliğini değiştirerek alternatif oluşturabilirsin. Yeni öneri tüm açık işleri birlikte ele alır. Onaydan önce eski plan korunur. Fiilî atamalar değişmez.

## 7. Sınırlar

Plan bir kapasite tahminidir. İzin, bakım, resmi tatil, yetkinlik belgesi ve model değişim süreleri hesaba katılmaz. Fiilî atamalar değişmez. Deneyim koşulunu sağlayan uygun operatör veya iş yoksa atama yapılmaz. Yöntem en iyi sonucu garanti etmez. Kurgusal standart süreler geçmişte ölçülmüş hızlar değildir.

Üretim Yöneticisi görünümü gerçek oturum açmaz. Rol denetimi, insanın karar girişi ve canlı [Python çıkarımı](PYTHON_DEVIR.md) bekliyor. Büyük veri kümelerinde kayıt ayrıntıları istek üzerine getirilmeli ve listeler sayfalanmalı.
