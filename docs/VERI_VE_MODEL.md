# Kaggle veri seçimi ve model deneyi

27 Aralık 2026 · [Kaggle kataloğu](https://www.kaggle.com/api/v1/datasets/list?search=fabric%20defect) ve yayıncı kayıtları incelendi. Beş adayın kartları ile dosya listeleri karşılaştırıldı. Seçimden sonra yalnız WFDD v1 gri dokuma grubu yerel kullanıma hazırlandı. Dosya denetimi görüntü kalitesini veya model başarısını göstermez.

**Seçim** · [IE-0001](../src/Quality.Infrastructure/Persistence/DemoData.cs) iş emrinin KM-042 gri dokuma partisi için WFDD'nin `grey_cloth` grubuyla başlanacak. İzmir araştırması pantolon senaryosunu destekliyor. Ön panel, ışık düzeni ve malzeme eşleşmesi demo varsayımı. WFDD'nin gri grubunu WEIQIAO Textile sağlamış. Görüntüdeki gerçek kumaşın bir HUGO BOSS ürünü veya kesilmiş pantolon parçası olduğu iddia edilemez.

## Yerel veri ve kaynak kaydı

Proje içinden [data/wfdd-v1](../data/wfdd-v1) ile erişilir. Depo kuralları veri, eğitim belleği ve yüklemeleri sürüm denetiminin dışında tutar.

27 Aralık 2026 · [Kaggle WFDD v1](https://www.kaggle.com/datasets/hodinhtrieu/the-woven-fabric-defect-detection-wfdd/versions/1) aktarımından gri grubun tamamı çıkarıldı. Diğer gruplar saklanmadı. Kaynak [Chen, Luo, Lv ve Zhang, GLASS, ECCV 2024](https://github.com/cqylunlun/GLASS). Yazarların [MIT lisansı](https://github.com/cqylunlun/GLASS/blob/HEAD/LICENSE) veri klasöründe `LICENSE-GLASS.txt` olarak korundu. Görüntüler dönüştürülmedi.

Bu Mac'te veri kökü `~/Datasets/HugoBoss_Demo/wfdd-v1/`. İçindeki `WFDD/grey_cloth/` altında katalogla adı ve bayt boyutu eşleşen 427 dosya var. Toplam 126.865.058 bayt. `SHA256SUMS` ile 427 dosya doğrulandı. 368 görüntü arasında bayt düzeyinde bire bir kopya bulunmadı. Yakın kopya taramasında bir örtüşen çift bulundu: test/good/021 ve train/good/036.

| Dizin | Adet | Dosya içeriği | Boyut |
|---|---:|---|---|
| train/good | 288 | PNG, RGB | 512 × 512 |
| test | 80 | **JPEG, uzantısı .png** | 512 × 512 |
| ground_truth | 59 | PNG, gri tonlu maske | 512 × 512 |

**Eğitim ve test arasında biçim farkı var.** Dosya türü ve HTTP içerik türü gerçek içerikten belirlenmeli. Test dosyalarına uzantılarına bakarak PNG denmemeli. Sıkıştırmanın skoru etkileyip etkilemediğini yalnızca normal doğrulama görüntülerinin kontrollü JPEG kopyalarıyla araştır. Özgün dosyaları koru. Bu kopyaları bağımsız örnek sayma ve test grubunu ayar seçmek için kullanma.

## Kaggle karşılaştırması

| Öncelik | Kaynak ve lisans beyanı | Görüntü ve etiket | Uygun görev |
|---|---|---|---|
| 1 · Seçildi | [Kaggle WFDD v1](https://www.kaggle.com/datasets/hodinhtrieu/the-woven-fabric-defect-detection-wfdd) · 12 Ekim 2024 · [GLASS, ECCV 2024](https://github.com/cqylunlun/GLASS) · MIT | Dört grupta 4.101 dokuma görüntüsü ve ayrıca 241 piksel maskesi. Gri grupta 368 görüntü var. | Kusursuz dokuyu öğrenme, şüpheli bölgeyi gösterme ve konumunu ölçme. |
| 2 · Dikiş aşaması | [Kaggle StitchingNet v6](https://www.kaggle.com/datasets/hyungjung/stitchingnet-dataset) · [Jung ve arkadaşları, 2025](https://doi.org/10.1093/jcde/qwaf037) · [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/) | 14.565 adet 224 × 224 dikiş yakın planı. Normal ve 10 kusur sınıfı, 11 kumaş türü. Atlanan dikiş, kopuk dikiş ve eğri dikiş örnekleri var. | Önce normal veya kusurlu ayrımı, ardından hata türü. Sınıf etiketinden gerçek konum kutusu çıkarılamaz. |
| Yedek · Leke | [Kaggle Fabric Stain Dataset v1](https://www.kaggle.com/datasets/priemshpathirana/fabric-stain-dataset) · 16 Temmuz 2020 · CC0 | 398 lekeli, 68 kusursuz görüntü. Pamuk ve polyesterde mürekkep, yağ ve kir örnekleri. | İki sınıflı leke deneyi. Çoğunluk sınıfı baskın. Her leke türü için ayrı etiket varsayma. |
| Ek sınama | [Kaggle AITEX v1](https://www.kaggle.com/datasets/nexuswho/aitex-fabric-image-database) · 9 Haziran 2023 · [AITEX / AFID, 2019](https://www.aitex.es/afid/) · Kaggle kartı CC BY-NC-ND 4.0 | Yayıncı 7 kumaş, 140 normal ve 105 kusurlu görüntü, 4096 × 256 piksel ve maske bildiriyor. Kaggle listesi farklı. | Başka bir çekim düzeni için ayrı deney. Önce dosya ve kullanım koşullarını doğrula. Aynı uzun şeritten kırpılan parçalar tek grupta kalmalı. |
| Kaynak kontrolü bekliyor | [Kaggle Multi-Class Fabric Defect Detection v3](https://www.kaggle.com/datasets/ziya07/multi-class-fabric-defect-detection-dataset) · 19 Mayıs 2025 · kartta CC0 | Delik, leke ve kopuk dikiş dahil 9 klasör. Kartta 3.077 görüntü, listede 3.067 dosya var. | ERP kusur türleriyle benzerlik cazip. Aşağıdaki kaynak örtüşmesi nedeniyle bağımsız test veya birleşik eğitim için şimdilik kullanma. |

**Seçim gerekçesi.** WFDD ile “Model gerçekten kusura mı baktı?” sorusunu maskeyle sınayabiliyoruz. StitchingNet, makineden çıkan dikişleri inceleme fikrine daha yakın. İlk görev konum göstermekse WFDD, ilk görev dikiş türü söylemekse StitchingNet uygun. İkisi de tüm pantolondaki her üretim hatasını bulma iddiasını desteklemiyor.

**Kaynak ve kullanım.** WFDD için [Kaggle kartı](https://www.kaggle.com/api/v1/datasets/view/hodinhtrieu/the-woven-fabric-defect-detection-wfdd) ve özgün depo MIT diyor. Kullanılan sürümün lisans metnini ve atıfları koru. Özgün depo pembe çiçekli grubu ayrı bir kaynağa bağlıyor. O grubu eklemeden önce kaynağını ayrıca incele. [StitchingNet kaydı](https://www.kaggle.com/api/v1/datasets/view/hyungjung/stitchingnet-dataset) atıf ve ticari olmayan kullanım koşulu taşıyor. Ticari entegrasyon için izin varsayma. Her deneyde sürümü, yazarları, değişiklikleri, ağırlıkların kaynağını ve kullanım koşullarını kaydet.

## Dosya listesi denetimi

27 Aralık 2026 tarihinde Kaggle'ın herkese açık dosya listeleri sayfada 200 kayıtla tarandı. Aşağıdaki sayımlar dosya yollarına dayanıyor. Bağlantılar güncel ilk sayfayı açar. Deney sırasında sürümü tekrar doğrula.

| [WFDD v1 · 22 sayfa](https://www.kaggle.com/api/v1/datasets/list/hodinhtrieu/the-woven-fabric-defect-detection-wfdd?pageSize=200) | Eğitim, normal | Test, normal | Test, kusurlu | Ayrı maskeler |
|---|---:|---:|---:|---:|
| grey_cloth | 288 | 21 | 59 | 59 |
| grid_cloth | 2.132 | 55 | 55 | 55 |
| pink_flower | 288 | 32 | 32 | 32 |
| yellow_cloth | 949 | 95 | 95 | 95 |
| Toplam | 3.657 | 203 | 241 | 241 |

4.342 benzersiz yol bulundu. Her kusurlu test dosyasının grup, alt klasör ve dosya köküyle eşleşen tek bir `_mask.png` kaydı var. Gri grupta `contaminated` 20, `flecked` 14, `line` 9 ve `string` 16 örnek içeriyor. Bunlar test sonuçlarını kırmak için kullanılabilir. [ERP'deki](../src/Quality.Infrastructure/Persistence/DemoData.Expanded.cs) LEKE, DELIK, IPLIK ve DOKUMA kodlarıyla bire bir eşleşme kurulmayacak. Örneğin `line` bir görünümü tarif ediyor, hatanın nedenini söylemiyor.

- [StitchingNet v6 · 24 Şubat 2025](https://www.kaggle.com/api/v1/datasets/list/hyungjung/stitchingnet-dataset?pageSize=200) için ilk 1.400 yol incelendi. Toplam görüntü sayısı makaleden alındı. İleride dikiş deneyi yapılırsa aynı kumaş ve iplik kombinasyonundan ardışık çekimlerin gruplar arası sızmasını denetle.
- [Fabric Stain · 5 sayfa](https://www.kaggle.com/api/v1/datasets/list/priemshpathirana/fabric-stain-dataset?pageSize=200) içinde 466 JPG ve adları eşleşen 466 TXT var. Metin dosyalarının biçimi ve koordinat içerip içermediği henüz bilinmiyor.
- [AITEX · 2 sayfa](https://www.kaggle.com/api/v1/datasets/list/nexuswho/aitex-fabric-image-database?pageSize=200) içinde 141 normal, 106 kusurlu dosya ve 107 maske var. `0100_025_08.png` için aynı kökte maske görünmüyor. `0044_019_04` ve `0097_030_03` için ikişer maske var. Arşivi görmeden kayıt silme veya maskeleri birleştirme.
- [Multi-Class · 16 sayfa](https://www.kaggle.com/api/v1/datasets/list/ziya07/multi-class-fabric-defect-detection-dataset?pageSize=200) içinde 2.917 JPG ve 150 PNG var. 398 leke dosyasının adı ve bayt boyutu Fabric Stain ile, 328 dikiş dosyasınınki StitchingNet örnekleriyle eşleşti. Bu güçlü bir örtüşme işareti. Bire bir kopya ancak içerik kontrolüyle anlaşılır. Karttaki lisans beyanı için de kaynak zinciri araştırılmalı.

## Deney 01 · Gri dokuma kumaş

1. **Piksel denetimi.** Dosya ve boyut kontrolü tamamlandı. Python aşamasında tüm dosyaların tam çözülebildiği ve maskelerin boş olmadığı doğrulanacak. Etiketlerin doğruluğu henüz incelenmedi.
2. **Veri ayrımı.** Yayıncının test grubu son değerlendirmeye kadar kapalı kalacak. Normal eğitim görüntülerinden bir doğrulama grubu ayrılacak. Aynı top, çekim serisi veya örtüşen kırpımlar biliniyorsa tek grupta tutulacak. Kaynak kimliği yoksa yakın kopya kontrolü yapılacak ve kalan belirsizlik yazılacak. Artırma yalnızca eğitim grubunda.
3. **Karşılaştırma.** Önce OpenCV ile yerel doku farkına dayalı basit bir yöntem denenecek. Ardından [PatchCore, Roth ve ark., 2021–2022](https://arxiv.org/abs/2106.08265) adayı önceden eğitilmiş bir ağdan alınan normal kumaş bölgesi özelliklerini saklayıp yeni bölgelerin bu örneklerden uzaklığını hesaplayacak. İki yöntem aynı ayrımla sınanacak. Bellek ve süre cihazda ölçülecek. Başka veri setlerinde yayımlanan sonuçlar bu deneye aktarılmayacak.
4. **Eşik.** İlk denemede normal doğrulama skorlarının 95. yüzdelik değeri görüntü eşiği adayı. Bölge eşiği ayrıca normal doğrulama haritalarından belirlenecek. Bu bir deney başlangıcı, fabrika standardı veya %95 doğruluk iddiası değil. Eşikler, ön işleme ve sürüm testten önce sabitlenecek.
5. **Sunum.** Özgün görüntü ve tahmin katmanı birlikte gösterilecek. Test maskesi yalnızca değerlendirme ekranında karşılaştırma için açılabilecek. Tahmin servisi maskeyi, sınıfı veya etiketi açığa çıkaran dosya yolunu almayacak. Anomali skoru olasılık gibi yazılmayacak. Kusur türünü ilk sürümde insan seçecek.

## Ne ölçülecek?

| Soru | Ölçüm |
|---|---|
| Gerçek kusurların kaçı yakalandı? | Duyarlılık = TP / (TP + FN). Kaçırılan kusur sayısını da göster. |
| Uyarıların kaçı doğru? | Kesinlik = TP / (TP + FP). Ayrıca her 100 normal görüntü için yanlış alarm = 100 × FP / (FP + TN). |
| İşaret doğru yerde mi? | Kusurlu görüntülerde tahmin maskesi ile referans maskenin kesişim alanı / birleşim alanı (IoU). Hiç işaretlenmeyen kusur sıfır alır. |
| Kullanıcı ne kadar bekliyor? | Aynı cihazda tek görüntü için model süresi ve yüklemeden sonuca kadar toplam sürenin medyanı ve 95. yüzdelik değeri. İlk yüklemeyi ayrıca ölç. |

TP ve TN doğru kusurlu ve doğru normal tahminlerdir. FP yanlış alarm, FN kaçırılan kusurdur. Sıfır paydada sonuç tanımsız gösterilir. Test görüntüleri üzerinde ayar değişikliği yapılırsa bu grubu sonraki sonuçlarda bağımsız test diye adlandırma.

**Örneklem sınırı** · Gri test grubunda tek yanlış alarm oranı yaklaşık 4,76 yüzde puan, tek kaçırma duyarlılığı yaklaşık 1,69 yüzde puan değiştirir. Ham adetleri göster. Testteki 59/80 kusurlu oranı fabrika sıklığı olarak yorumlanamaz. Sahada uyarıların ne kadarının doğru olacağı gerçek kusur sıklığına da bağlıdır.

[Deney kayıt şablonunu](../vision/experiments/README.md) her çalışmada ayrı doldur. Operasyon panelindeki insan kararları ayrı raporlanacak. Yalnızca incelenen alarmlar üzerinden modelin kaçırdığı kusur oranı hesaplanamaz.

## Üretim verisi

Kaggle görselleri gerçek hat, çalışan veya iş emri kimliği sağlamıyor. [Kurgusal örnekler](ERP_PANELI.md) iki vardiya, görev değişimi, birden çok kusuru olan bir set ve düzeltme sonrası ikinci kontrol içeriyor. Gerçek görüntü ile eşleştirme ve modelin yanlış alarm örneği [Python aşamasında](PYTHON_DEVIR.md) bekliyor. Görüntü kaynağı ve kurgusal bağlantılar ekranda ayrılacak. Bu kayıtlarla model başarısı veya personel performansı ölçülmeyecek.

## Araştırma geçmişi

- 26 Aralık 2026 · İlk üç kart ile WFDD ve StitchingNet'in ilk 200'er dosya yolu incelendi.
- 27 Aralık 2026 · Beş kart, dosya listeleri, GLASS, StitchingNet, AITEX ve PatchCore kaynakları gözden geçirildi. WFDD'nin gri alt grubu için sayımlar ve küçük örneklem sınırı kaydedildi.
- 27 Aralık 2026 · WFDD, OpenCV, PatchCore ve FastAPI onaylandı. Gri grubun yerel denetiminde eğitim ve test arasındaki biçim farkı saptandı. Eşikler ölçüm bekliyor.

## ERP'deki örnek görseller · 27 Aralık 2026

Ürün kartlarındaki 16 temsili görsel ve kullanıcının yüklediği fotoğraflar eğitim ve değerlendirme verisinin dışında tutulur. Kusur galerisinde yalnızca Kaggle WFDD örnekleri kullanılır. Gri dokuma grubunda delik için eşleşen sınıf bulunmadığı için o kayıtlarda açıklama gösterilir. [Eşleştirme](../src/Quality.Application/Production/FabricSamples.cs) ürünün kumaşına bakar. Gri dokuma ürünler `grey_cloth`, sarı dokuma ürünler `yellow_cloth` kusurlarını gösterir. Kumaş veya kusur eşleşmezse örnek gösterilmez. Gri grupta `contaminated`, `line` ve `string` klasörleri sırasıyla leke, dokuma hatası ve iplik hatası için benzer örnektir. Sarı grupta tek `defect` klasörü olduğundan 16 kare gözle seçilip türlere ayrıldı. Bu ayrım veri setinin etiketi değildir.

K44'te denenen gri ve sarı katalog geri alındı. WFDD örnekleri yalnız kumaşı ve rengi bu iki dokumayla tam eşleşen ürünlerde görünür, şu an böyle ürün yok.

Kayıtlarla görüntülerin bağlantısı temsilidir. Aynı örnek farklı serilerde görülebilir. Beyaz bölge veri kümesindeki referans maskesidir. Bu ekranda model çalıştırılmıyor. Bu test örnekleri eğitim, eşik seçimi veya model ayarı için kullanılmamalı. Yüklenen ürün fotoğrafları PostgreSQL içinde tutulur. Kaggle fotoğrafları ve maskeleri proje deposuna kopyalanmaz. Yerel veri yoksa ilgili örnek kullanılamaz.
- 27 Aralık 2026 · [İlk model sonuçları](../vision/README.md) kaydedildi. Kaynak veriye proje kökünde data/wfdd-v1 üzerinden erişilir. 427 dosyanın özeti eşleşti. OpenCV ile görüntüler ve 59 maske çözüldü. Testte 12 kusur kaçtı.
- 27 Aralık 2026 · WFDD v1 gri dokuma maskeleri ve HB-09 senaryosu yeniden incelendi. [Yönlü tarama](../vision/experiments/grey-v2.md) sonuçları ve sıkıştırma kontrolü eklendi. Çizgi grubu geliştirmede görüldüğü için yeni çekimlerle bağımsız ölçüm bekliyor.
- 27 Aralık 2026 · Gri grupta yakın kopya taraması yapıldı. test/good/021 ile train/good/036 örtüşüyor. train/good 028 ve 233 karelerinde soluk çizgi görüldü. Kaggle dosya listesi yeniden sayıldı, adetler değişmemiş. Bağımsız ölçüm adayı yellow_cloth yaklaşık 160 MB. [v3 kaydı](../vision/experiments/grey-v3.md).
- 27 Aralık 2026 · Kullanıcı onayıyla WFDD v1 yellow_cloth indirildi (1.234 dosya, 159,7 MB, `~/Datasets/HugoBoss_Demo/wfdd-v1-yellow`, proje içinden data/wfdd-v1-yellow). Boyutlar Kaggle listesiyle eşleşti, yerel SHA256SUMS üretildi. test/good karelerinin 95'i de train/good içinde birebir var. Kusurlular PNG, normaller JPEG. Yayıncının bu gruptaki sağlam test ayrımı yanlış alarm ölçmeye uygun değil. [Aktarım ölçümü](../vision/experiments/yellow-transfer.md).

## Farklı renkte kumaş adayları · 27 Aralık 2026

Kaggle kataloğu, dosya listeleri ve önizleme sayfaları incelendi. İlk aday kullanıcı onayıyla indirildi. Denetim aşağıda.

| Aday | Lisans beyanı | İçerik | Uygunluk |
|---|---|---|---|
| [Fabric defect without augmentation v1](https://www.kaggle.com/datasets/pulakdroy/fabric-defect-without-augmentation) · 14 Haziran 2025 | CC BY 4.0 | 1.909 görüntü, 104 MB. Delik, leke, düğüm ve iplik hatası, YOLO kutuları | **İlk aday.** [Roboflow önizlemesinde](https://universe.roboflow.com/pulak-deb-roy/fabric-defect-detection-p3/browse) lacivert, lacivert kareli, siyah, antrasit, haki, kahve ve vizon kumaş görüldü. |
| [Ten Fabrics Dataset v1](https://www.kaggle.com/datasets/saharshakir/ten-fabrics-dataset-tfd) · 6 Ocak 2022 | Belirtilmemiş | 10 kumaş, 27 kusur türü, 444 MB | İçerik güçlü, kullanım izni belirsiz. |
| [FabricSpotDefect](https://www.kaggle.com/datasets/abrahimahmedsowrov/fabric-defect-ds) · 27 Ağustos 2025 | Apache 2.0 | Denim, keten, ipek. Yalnız leke, 945 MB | Tek kusur türü, telefonla çekilmiş ev kumaşları. |
| [Fabric Defects Dataset v1](https://www.kaggle.com/datasets/nexuswho/fabric-defects-dataset) · 9 Şubat 2025 | CC BY 4.0 | Delik, leke, çizgi, 2,2 GB | Başka setlerin birleşimi. AITEX kaynağının lisansı daha kısıtlı. |

İlk adayın sınırları: bazı kareler düşük çözünürlüklü ekran görüntüsü, işaretler maske yerine kutu, kumaşın renk etiketi ve çekim kaynağı yok. ERP'de kusur örneği göstermeye uygun. Model ölçümünde kullanmadan önce kopya ve kaynak denetimi gerekir.

## Fabric defect detection P3 v1 denetimi · 27 Aralık 2026

Kaynak Pulak Deb Roy. Kaggle kartı, README ve data.yaml CC BY 4.0 diyor. Atıf zorunlu, ekranda gösteriliyor. Görüntülerin ilk çekim kaynağı belirtilmemiş, birçok dosya adı ekran görüntüsü. Yerel yol `~/Datasets/HugoBoss_Demo/fabric-defect-p3-v1`. Arşiv SHA-256 `275eb400…70ff7`. K52 kapsamında kullanıcı isteğiyle sınırlı konum tanısında da kullanıldı. Eğitim ve eşik seçimi dışında tutuldu.

- 1.909 görüntü ve 1.909 etiket dosyası var, hepsi okundu. Kutuların tamamı kare içinde. 8 satır kutu yerine çokgen biçiminde.
- 585 kare kutusuz, 298 karenin kısa kenarı 150 pikselden küçük, 251 karede birden çok tür var. Bunlar ve diğer uygunsuzlar çıkınca 745 aday kaldı.
- Sınıf başına 24 rastgele kare ve 745 adayın tamamı kutularıyla gözle tarandı. Kutu koordinatlarında kayma görülmedi. Etiketler tutarsız olabiliyor: aynı iz bir karede leke, diğerinde düğüm. Belirgin delik görünmeyen delik etiketleri var.
- Bayt düzeyinde kopya yok ama aynı sahnenin farklı parlaklıkta kopyaları var. Seçilen 132 kare en çok 106 farklı sahne.
- Tür eşlemesi projeye ait: Hole delik, Spot leke, Knot-slub iplik hatası, Thick-Missing yarn dokuma hatası. Renk adları ölçüm ve gözle verildi, veri setinin etiketi değildir.

| Renk | Delik | İplik | Leke | Dokuma | Toplam |
|---|---:|---:|---:|---:|---:|
| Siyah | 1 | 1 | 0 | 0 | 2 |
| Koyu gri | 16 | 10 | 1 | 3 | 30 |
| Gri | 9 | 13 | 9 | 9 | 40 |
| Beyaz | 9 | 7 | 6 | 3 | 25 |
| Lacivert | 2 | 2 | 5 | 2 | 11 |
| Haki ve zeytin | 0 | 1 | 1 | 1 | 3 |
| Kahve | 0 | 0 | 1 | 0 | 1 |
| Kum | 0 | 0 | 4 | 5 | 9 |
| Bej ve taş | 1 | 0 | 3 | 6 | 10 |
| Açık mavi denim | 1 | 0 | 0 | 0 | 1 |
| İndigo denim, kadife, ekose | 0 | 0 | 0 | 0 | 0 |

Tablo ilk seçimi gösterir. Ürünlerle yan yana ikinci kontrolde deseni veya tonu uymayan 10 kare daha çıkarıldı: balıksırtı, kareli, noktalı ve çizgili dokular, açık kahve, sarımsı bej, morumsu gri ve soluk mavi. **Kullanılan 122 kare.** Kahve ve denimde örnek kalmadı. 304 bulgunun 173'ünde örnek, 131'inde yalnız açıklama görünür. Bu 173 bulgu 68 farklı fotoğraf kullanır. [Seçim listesi](../src/Quality.Web/App_Data/fabric-samples.json) yalnız dosya adı ve kutu içerir, görüntü depoda değildir.
- 27 Aralık 2026 · SET-0010 üzerindeki yükleme ve WFDD gri grup yeniden incelendi. [Konum doğrulaması](../vision/README.md) için tek yükleme gözle kontrol edildi. Gri grupta 55/59 ve 1/21 yanlış alarm korundu. Yüklenen fotoğrafın piksel etiketi yok.
- 27 Aralık 2026 · Yerel P3 v1 ve WFDD gri ile sarı arşivleri [delik konumu için](../vision/experiments/holes.md) incelendi. Benzer kareler ve etiket belirsizliği nedeniyle sonuçlar tanısaldır. Dış erişim tarihleri korunmuştur.
- 27 Aralık 2026 · K53 · Aynı yerel P3 ve WFDD örnekleriyle [loc2](../vision/experiments/holes-loc2.md) geliştirildi. P3 artık geliştirme karşılaştırmasıdır. Parametreler bu örnekler incelenirken değişti. PatchCore belleği yalnız WFDD gri kumaşa dayanıyor. Yeni bağımsız kareler gerekli. Dış kaynak erişim tarihleri değişmedi.
