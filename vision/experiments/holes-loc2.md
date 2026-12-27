# Delik konumu · loc1 ve loc2 · 27 Aralık 2026

**Yeni sürüm 97 fotoğrafta 28 deliği doğru konumlandırdı.** [Önceki deneydeki](holes.md) dört doğru konum korundu. Aynı testte 24 yeni eşleşme bulundu. Bu fotoğraflar geliştirme sırasında incelendiği için bağımsız bir üretim başarısı ölçmek için yeni çekimler gerekli.

## Yöntem

Gri dokuma için v3 ağırlıkları, referans belleği ve PatchCore eşikleri korundu. [OpenCV adımı](../localization.py) değişti. En boy oranı korunarak uzun kenar 512 piksele getirilir. Açık ve koyu izler iki ölçekte çevredeki dokuya göre değerlendirilir. Yaygın veya köşelere dağılmış alarmlarda tek bir bölge seçilir. Görüntü kenarına değen adayın yalnız görünür çevresi hesaplamaya katılır. Küçük ve tek parça olan mevcut işaretler korunabilir.

Keskin sınırlı ve düşük dokulu bir bölgenin çevreyle kontrastı yeterince yüksekse bu kol kendi başına da uyarı verebilir. Skor, eski skor ile yerel kontrast oranının görüntü eşiğiyle çarpımının en büyüğüdür. Sürümler arasında salt skor karşılaştırması yapma. Düzgün parlak desenler bu ikinci kuralı yanıltabilir. Yeni ağırlık eğitilmedi.

## Eşleştirme

Loc1 eski kayıtla 193 satırda birebir yeniden üretildi. [Denetim kodu](../check_holes.py) FastAPI fonksiyonunu yerel çağırdı. Dosya, sıra, etiket kutusu, ton, zemin ve kenar mesafesi aynı kaldı. IoU en iyi tahmin ile etiketin kesişiminin birleşimine oranıdır. En az 0,50 eşleşme sayıldı. Kutu çıkmadığında oran sıfırdır. Alt kümeler örtüşür.

| Gerçek P3 fotoğrafı | Adet | loc1 eşleşme | loc2 eşleşme | loc2 tek kutu ve eşleşme |
|---|---:|---:|---:|---:|
| Tümü | 97 | 4 | 28 | 28 |
| Açık kumaş, çevre gri ton medyanı ≥ 170 | 25 | 3 | 11 | 11 |
| Kenar mesafesi ilgili boyutun en fazla %10'u | 11 | 0 | 3 | 3 |
| İz çevresine göre daha açık, yüzdelik karşılaştırması | 30 | 3 | 10 | 10 |
| Açık kumaş ve açık iz birlikte | 5 | 3 | 4 | 4 |

97 fotoğrafta 345 kutudan 79 kutuya inildi. Önceki sürüm 38 karede kutu vermedi, 55 karede yalnız yetersiz kutular verdi. Yeni sürümde 18 karede kutu çıkmadı, 51 karede örtüşme yetersiz kaldı. 18 karenin en iyi IoU değeri geriledi. Özellikle açık izlerde hatalı veya yetersiz kutu görülen kareler 9'dan 19'a yükseldi. Bu grup yalnız delik etiketli kareler içeriyor. Sağlam üründeki yanlış alarm ayrı ölçülür.

**Örnekleri okuma** · 22'de açık iz, 42'de üst kenardaki delik, 90'da alt kenara yakın delik tek kutuda eşleşti. 89'da kutu beyaz açıklığı çevreledi ancak etiket aşağı uzanan iplikleri de kapsadığı için IoU 0,44. 92'de desen sınırı işaretlendi. Kullanıcının SET-0010 fotoğrafı bu 97 kareye dahil edilmedi. Yeniden çalıştırıldığında özgün 506 × 620 fotoğrafta yaklaşık x=247, y=239, genişlik=26, yükseklik=87 korundu.

## Yapay varyasyonlar ve kontroller

12 gri ve sarı sağlam WFDD karesinde aynı 96 varyasyon kullanıldı. Açık izlerde 0/48 → 48/48, koyuda 10/48 → 48/48. Soldan 0 veya 2 piksel uzaktakiler 0/48 → 48/48. Dört mesafenin her birinde 24/24. Elipslerin içi tek parlaklık değerine sahip. Bu özellik düşük dokulu çekirdek aramasını kolaylaştırıyor. 96 varyasyon 12 arka planı paylaşır.

WFDD gri testinde 55/59 uyarı ve 1/21 yanlış alarm korundu. 59 referans maskesinde ortalama piksel IoU 0,2375 → 0,2467. Sarı grupta gri profil sağlam 95 karenin tamamına iki sürümde de uyarı verdi. Bu grupta normal test karelerinin eğitim kopyaları olduğu [önceden belgelendi](yellow-transfer.md). ERP'deki gri parti kısıtı sürüyor. Sarı kumaşa otomatik kalite kararı uygulanmamalı.

## Tekrarlama

Proje kökünden çalıştır. Eski sürümün işaretleme kodu karşılaştırma amacıyla [loc1.py](loc1.py) içinde saklı. Çıktıları proje dışında tut. Galeri her örneğin kutularını ve kaynak adını gösterir. PNG özetleri macOS Arial yazı tipini kullanır.

```sh
cd vision
.venv/bin/python check_holes.py --loc1 > /tmp/loc1.csv
.venv/bin/python check_holes.py > /tmp/loc2.csv
.venv/bin/python check_holes.py /tmp/loc2.csv
PYTHONPATH=. .venv/bin/python experiments/holes_compare.py /tmp/loc1.csv /tmp/loc2.csv /tmp/karsilastirma
.venv/bin/python -m unittest discover -s tests
.venv/bin/python evaluate.py
```

[Pulak Deb Roy, P3 v1](https://www.kaggle.com/datasets/pulakdroy/fabric-defect-without-augmentation), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Görüntüler boyutlandırıldı, kutular eklendi ve önizleme sıkıştırıldı. [WFDD](../../docs/VERI_VE_MODEL.md) arka planlarına yapay elips eklendi. İlk çekim kaynağı ve etiketlerin güvenilirliği sınırlı. Yeni ölçüm için farklı çekim serileri, gerçek kenar delikleri, dikişler ve hatasız desenliler ayrılmalı.
