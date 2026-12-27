# Gri dokumada çizgi kusurları · 27 Aralık 2026

[İlk model](../README.md) 512 × 512 kareyi 256 × 256 boyutuna getiriyor. 32 × 32 özellik haritasında bir hücrenin adımı özgün karede 16 piksel. Dokuz çizgi maskesinden altısının dış kutusu yalnızca 16 piksel yüksekliğinde. İki katmandaki yerel ortalama ve son yumuşatma ince izleri zayıflatabilir. Kaçan 003, 005 ve 009'da en yüksek değer köşede, 007'de sol kenardaydı. 001 ve 006 şüpheli alana yakın skor üretti. Bu altı görüntünün tümü 1,8094 eşiğinin altında kaldı.

## Kontrollü karşılaştırma

OpenCV her satırın parlaklığını dar ve geniş Gauss filtreleriyle karşılaştırır. Aynı yönde 49 piksel boyunca ortalama alıp mutlak değeri kullanır. Dikey tarama için görüntüyü transpoze eder. Gri gruptaki 288 normal eğitim görüntüsünün her yön için en yüksek yanıtı o yönün sınırı oldu. Yatay 8,0903 ve dikey 11,3457 ölçüldü. Kaynak dokunun dikey değişimleri ortak eşiği yükseltiyor. Aşağıdaki satırlar yalnız yönlü algılayıcıyı gösterir.

| Giriş | Eşik | Çizgi uyarısı | 21 sağlamda yanlış alarm |
|---|---|---:|---:|
| 256 × 256 | Ortak | 5/9 | 0 |
| 256 × 256 | Yöne göre | 8/9 | 0 |
| 512 × 512 | Ortak | 5/9 | 0 |
| 512 × 512 | Yöne göre | 8/9 | 0 |

İki boyutta da 49 piksel kullanıldığı için fiziksel tarama uzunluğu değişiyor. Bu karşılaştırmada yön ayrımı üç kare kazandırdı. Çözünürlüğün tek başına etkisini ayırmak için eşdeğer görüş alanıyla ayrıca ölçüm gerekir. 58 normal doğrulama karesini JPEG kalite 90 ile yeniden kodladığımızda PatchCore medyan skoru 1,539'dan 1,559'a ve uyarı sayısı 3'ten 4'e çıktı. Gerçek test sıkıştırmasının kaçırmalara katkısı bilinmiyor.

## Serviste grey-r18-v2

PatchCore belleği ve eşikleri v1 ile aynı. Yönlü skor kendi normal sınırını aşınca bu skor görüntü eşiğiyle çarpılıyor. İki yöntemin yüksek skoru ve işaretlediği alanların birleşimi kullanılıyor. Uyarı insan kontrolüne yardımcı oluyor. Kararı yönetici kaydediyor.

| Örnek | İlk skor | Yatay yanıt | v1 uyarı | v2 uyarı |
|---|---:|---:|---|---|
| 001 | 1,741 | 35,79 | Yok | Var |
| 002 | 1,882 | 22,33 | Var | Var |
| 003 | 1,663 | 8,81 | Yok | Var |
| 004 | 1,869 | 9,02 | Var | Var |
| 005 | 1,716 | 15,85 | Yok | Var |
| 006 | 1,790 | 28,12 | Yok | Var |
| 007 | 1,749 | 7,66 | Yok | Yok |
| 008 | 2,144 | 27,42 | Var | Var |
| 009 | 1,708 | 9,77 | Yok | Var |

Sekiz uyarının her birinde dönen kutulardan en az biri uzman maskesiyle kesişti. Bu, kusurun tamamının işaretlendiğini göstermez. 007 boyunca yayılmış soluk izde 49 piksellik yerel yanıt normal dokunun sınırında kaldı.

| Ölçü | v1 | v2 |
|---|---:|---:|
| Çizgi | 3/9 | 8/9 |
| Kirlenme | 17/20 | 17/20 |
| Benek | 12/14 | 12/14 |
| İplik | 15/16 | 15/16 |
| Yanlış alarm | 1/21 | 1/21 |
| Kaçan kusur | 12/59 | 7/59 |
| Ortalama piksel IoU | 0,1994 | 0,2231 |

Geliştirmede dokuz test görüntüsü ve maskeleri incelendi. Eşikler sağlam eğitim karelerinden türetildi. Bu tablo geliştirme karşılaştırmasıdır. Bir sonraki bağımsız ölçüm için yeni bir gri kumaş çekim grubunu ayırıp sürümü sabitle. Çizgi kalınlığını, yönünü, ışığı ve normal karelerdeki yanlış uyarıları ayrı kaydet.

## Tekrar çalıştırma

Proje kökünde mevcut v1 ağırlığıyla aşağıdaki komutlar yeterli. Servis sürümünü güncellemek için [çalıştırma rehberini](../README.md) izle.

```sh
cd vision
.venv/bin/python -c 'import model; model.upgrade()'
.venv/bin/python diagnose.py
.venv/bin/python evaluate.py
```
