# Kumaşa özel referans · 27 Aralık 2026

Yönetici bir partinin 3–10 sağlam fotoğrafını yükler. [reference.py](../reference.py) bunlardan referans kurar, o partinin sonraki görüntüleri yalnız bununla karşılaştırılır. KM-042, 288 kareyle hazırlanan modelini korur.

## Yöntem

Fotoğrafın kısa kenarı ikiye bölünür. Her karede v3 ile aynı ResNet18 özellikleri çıkarılır, bellek rastgele 2.048 bölgeye indirilir. Her fotoğraf diğerleriyle karşılaştırılır, eşik bu skorların en yükseğinin 1,1 katıdır. Ortancanın 1,5 katını aşan fotoğraf reddedilir. Kutular loc2 adımından geçer. Yönlü çizgi taraması bu yolda yoktur.

Bölme sayısı ve 1,1 katsayısı WFDD gri grupta seçildi. Sarı grup aynı ölçüm turunda çalıştı, seçimde kullanılmadı. Katsayı 1,0 daha çok kusur yakalıyor ama yanlış alarmı artırıyordu.

## Sonuç

Üç rastgele seçimin toplamı. Sağlam kareler eğitim klasöründen ayrılmış 30 karedir, benzer kareler bulunabilir. Sarı grupta kusurların yarısı kullanıldı.

| Fotoğraf | Gri yanlış alarm | Gri kusur | Sarı yanlış alarm | Sarı kusur |
|---:|---:|---:|---:|---:|
| 3 | 7/90 | 98/177 | 1/90 | 32/144 |
| 5 | 2/90 | 76/177 | 0/90 | 38/144 |
| 10 | 1/90 | 76/177 | 0/90 | 33/144 |

Gri grupta hazır v3 modeli 55/59 yakalıyor. Az fotoğraf bunun yerini tutmaz. Çizgilerde 5 fotoğrafla 3/27.

[Kendi örneklerimizde](grey-samples.md) 4 ve 7 numaralı yırtık bulundu, 5 kaçtı (2,83, eşik 2,95). Pantolon fotoğrafında iki ayrı bölmede yanlış alarm 1/6 ve 0/6.

Referansa yanlışlıkla ince kusurlu kare karışırsa uyarı güvenilir değil. 5 fotoğraflı denemede gri grupta 3/15, sarı grupta 1/15 yakalandı. Bulanık veya başka kumaş gibi belirgin farklar yakalanıyor. Fotoğrafları yönetici gözle kontrol etmeli.

`cd vision && PYTHONPATH=. .venv/bin/python experiments/reference_eval.py grey` (ikinci grup için `yellow`)
