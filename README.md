# Tekstil üretiminde görsel kalite kontrolü

**Canlı demo** · [kalite-demo.austriaeast.cloudapp.azure.com](https://kalite-demo.austriaeast.cloudapp.azure.com) (giriş gerektirir)

**Tanıtım videosu** · [Türkçe](https://youtu.be/dban6Ofj5k8) · [English](https://youtu.be/A8vAc_W0qeo) (yaklaşık 4 dakika)

HUGO BOSS staj başvurusu için bağımsız öğrenci projesi. Şirketin iç sistemlerine veya üretim verilerine erişim yok. [ERP paneli](http://localhost:5016/) kurgusal üretim ve kontrol kayıtlarını PostgreSQL'den okuyor. Dokuz bölümde ürün ve iş emri yönetimi, planlama, makine bazında personel karşılaştırması, ürün geçmişi, filtreler ve CSV indirme çalışıyor. Gri kumaşta model tahmini ve yönetici onayı çalışıyor. Yönetici ve personel için iki [demo hesabı](docs/DEMO.md#giriş) var. Arayüz Türkçe ve İngilizce.

**Sunum** · `./demo.sh` ayrı bir veritabanıyla demo panelini açar. [90 saniyelik anlatım ve modelin sınırları](docs/DEMO.md). [İngilizce teknik özet](docs/TECHNICAL_SUMMARY.md).

**Üretim demosu** · [Ürünler](http://localhost:5016/Operations/Products) → [İş emirleri](http://localhost:5016/Operations/Orders) → [Planlama](http://localhost:5016/Operations/Planning). 16 temsili modelden birini incele. Ürün formunda bilgisayardan görsel seç. İş emri açarken listeden bir sipariş seç. Planlanmamış işlerden 28 Aralık 2026 başlangıçlı haftalık öneriyi oluştur. Yalnızca **Onayla ve kaydet** ile geçerli plan değişir. Onaylı plandan **Yeni öneri** ile başka dağılım dene. Teslim takviminde bir işi açıp kimin hangi saatte çalışacağını gör. Teslim önceliği ile geliş sırasını karşılaştır. [Personel](http://localhost:5016/Operations/Staff) ekranından aynı makinedeki iki operatörün verilerini karşılaştır. Ana sayfadaki üç sayı ilgili gün ve iş emirlerini açar. [Makineler](http://localhost:5016/Operations/Machines) ekranında vardiya dağılımını inceleyebilirsin.

**Yönetici görünümü** · [Üretim](http://localhost:5016/?section=production) 3.534 seti, [Kalite Kontrol](http://localhost:5016/?section=quality) tekrarlar dahil 3.787 kontrolü gösterir. [Leke örneğini](http://localhost:5016/?section=quality&q=SET-0008) açıp ilk kontrolün kumaş görüntüsünü maskeyle karşılaştır. [Raporlar](http://localhost:5016/?section=reports) için gün, hafta, ay, yıl veya özel aralık seç. [2026 yılının tamamında](http://localhost:5016/?section=reports&from=2026-01-01&to=2026-12-31) 108 iş emri, üretimi başlamış 104 emir ve 304 doğrulanmış bulgu var. Genel Bakış son atama haftasıyla açılır. Yılı seçmek için takvimde Yıl ve Uygula düğmelerini kullan. Sabah vardiyası 06.00–14.15, akşam vardiyası 14.15–ertesi gün 00.15. Akşam kayıtları vardiyanın başladığı güne yazılır.

**[Operatör istasyonu](http://localhost:5016/Operations/Station)** · Mola ve duruşu operatör bildirir. Yönetici sonucu personel, iş emri ve planlama ekranlarında görür. Personel hesabı yalnız istasyon, görüntü yükleme ve düzeltme ekranlarını açar.

**Kalite demosu** · [IE-0001 ayrıntısında](http://localhost:5016/?code=IE-0001) Akşam vardiyasını seç. Ctrl+K veya ⌘K ile aramayı açıp `0008` yaz ve Enter'a bas. İlk kontrolde leke görülen setin düzeltmeden sonra kabul edildiğini görebilirsin. [Panel rehberi](docs/ERP_PANELI.md) hesapları ve kod akışını açıklar.

## Yerelde çalıştırma

Gereksinim [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Bu Mac'te ARM64 SDK, kullanıcı hesabındaki `~/.dotnet` dizinine kuruldu. Yeni zsh oturumlarında komut otomatik bulunur. Kurulumdan önce açık olan Terminal'de gerekirse `source ~/.zshrc` çalıştır.

PostgreSQL 18.4 üzerinde bu Mac için geliştirme ve test veritabanları kuruldu. Başka bir makinede önce [veritabanı kurulumunu](docs/VERITABANI.md) incele. Sunucu açıksa [yerel sayfayı](http://localhost:5016/) aç. Aşağıdaki komutlar proje kökünden çalışır.

```sh
cd ~/Desktop/kalite-demo
dotnet --version
dotnet tool restore
dotnet restore Quality.slnx
dotnet build Quality.slnx --no-restore
dotnet ef database update --project src/Quality.Infrastructure --startup-project src/Quality.Web --no-build -- --environment Development
dotnet run --project src/Quality.Web --launch-profile http --no-build -- --seed-demo
dotnet test Quality.slnx --no-build
dotnet run --project src/Quality.Web --launch-profile http --no-build
```

- [global.json](global.json) bu çözümde SDK 10.0.405'i ve aynı 10.0.4xx bandındaki sonraki yamaları seçer. [Quality.slnx](Quality.slnx) beş projeyi birlikte derlemeyi sağlar.
- `restore` NuGet paketlerini indirir. `build` C# ve Razor kodunu derler. `database update` bekleyen migration'ları uygular. `--seed-demo` örnek veriyi yükleyip çıkar. `test` ayrı PostgreSQL veritabanında ilişkileri ve MVC yanıtlarını sınar. Son komut sunucuyu başlatır. Kendi terminalinde çalışan sunucuyu Ctrl+C ile durdurabilirsin.
- Kod değişikliğinden sonra tek komut olarak `dotnet run --project src/Quality.Web --launch-profile http` kullanabilirsin. Bu komut gerektiğinde derler. HTTP profili yerel örnek içindir. HTTPS profili bu aşamada denenmedi.

## İlk MVC örneğini okuma sırası

1. [Program.cs](src/Quality.Web/Program.cs) MVC hizmetlerini kaydeder. Varsayılan rota, `/` isteğini `HomeController.Index` metoduna yollar.
2. [HomeController.cs](src/Quality.Web/Controllers/HomeController.cs) açılışta [fabrika sorgusunu](src/Quality.Infrastructure/Persistence/ComparisonService.cs) çağırır. İş emri seçildiğinde [emir ayrıntısını](src/Quality.Infrastructure/Persistence/WorkOrderReader.cs) getirir. EF Core, veritabanından gelen verilerle ekranı besler.
3. [DashboardViewModel.cs](src/Quality.Web/ViewModels/DashboardViewModel.cs) tarih, menü ve durum etiketlerini hazırlar. Bu sınıfı veritabanına kaydetmiyoruz.
4. [Summary.cshtml](src/Quality.Web/Views/Home/Summary.cshtml) yönetici özetini, [Index.cshtml](src/Quality.Web/Views/Home/Index.cshtml) iş emri ayrıntısını gösterir. [Ortak şablon](src/Quality.Web/Views/Shared/_Layout.cshtml) sayfa başlığını, stilleri ve JavaScript dosyasını ekler.
5. [HomePageTests.cs](tests/Quality.Web.Tests/HomePageTests.cs) fabrika özetini, personel ve makine sayısını, CSV toplamlarını ve seçilen iş emrini doğrular.

## Bir ürünün hikâyesi

Bir pantolon iş emrindeki parçanın kumaşında küçük bir düzensizlik var. Kontrol görevlisi görüntüyü büyütüp modelin işaretlediği bölgeyi inceliyor. Kusuru doğrularsa parça ayrılıyor. Hat sorumlusu aynı partide benzer bulguların tekrarlanıp tekrarlanmadığına bakıyor. Düzeltmeden sonra aynı ürün yeniden kontrol ediliyor. İlk bulgu geçmişte kalıyor, üretilen adet artmıyor.

Bu, ilk sürüm için **önerilen** akış. 16 başlangıç görseli temsilidir. Kendi ürün fotoğrafların yerel PostgreSQL veritabanına kaydedilir. Kusur örnekleri ve maskeler yerel Kaggle WFDD verisinden gelir. Eşleşmeyen kusurlar için örnek gösterilmez. Seriyle eşleştirmeler kurgusaldır. Tam pantolon fotoğrafı üzerinden kontrol ayrı bir veri problemi.

**Görüntü analizi** · [Personel yüklemesi](http://localhost:5016/Analysis/Upload) → FastAPI ve PatchCore → [Yönetici onayı](http://localhost:5016/Analysis). Gri dokuma verisi proje içindeki `data/wfdd-v1` bağlantısıyla açılır. [Python kurulumu ve ölçümler](vision/README.md).

## Proje rehberi

Genel Bakış veya Kalite Kontrol sayfasında sağ üstteki **Üretim Yöneticisi** menüsünden **Kumaş görüntüsü yükle** ile doğrudan forma ulaşabilirsin.

| İhtiyaç | Belge |
|---|---|
| ASP.NET Core MVC, Python servisi, veri modeli ve raporlar | [Mimari](docs/MIMARI.md) |
| 19 tablo, anahtarlar, örnek kayıt ve test ortamı | [Veritabanı rehberi](docs/VERITABANI.md) |
| Python servisi ile iletişim, örnek yanıt ve kalan işler | [Python devir notu](docs/PYTHON_DEVIR.md) |
| Görsel kontrolün adımları ve mevcut istemciyle uyum | [Analiz tasarımı](vision/README.md) · [Servis sözleşmesi](contracts/README.md) |
| Kaggle seçenekleri, lisanslar ve model değerlendirmesi | [Veri ve model planı](docs/VERI_VE_MODEL.md) |

**Yerel demo** · Yönetici ve personel ekranları aynı yerel uygulamadadır. Oturum doğrulama ve rol yetkilendirmesi bekliyor.

[Gri dokuma v3 deneyi](vision/experiments/grey-v3.md) · Geliştirmede incelenen dokuz çizgi kusurunun dokuzu işaretlendi, 21 sağlam karede bir yanlış alarm çıktı. 288 normal karede kat dışı yanlış alarm 21. Görülmemiş [sarı kumaşta](vision/experiments/yellow-transfer.md) v3 65/95, v2 68/95 kusur yakaladı. Gri kumaşta bağımsız ölçüm bekliyor.

[Konum karşılaştırması](vision/experiments/holes-loc2.md) · grey-r18-v3-loc2 geniş uyarılarda hem açık hem koyu izleri inceler. Son karar yöneticiye ait.

[Delik konumu sınaması](vision/experiments/holes.md) · P3 ve kontrollü WFDD örneklerinde yakın kenar ve açık izler incelendi. Karedeki uyarı tek başına deliğin yerini doğrulamaz.
