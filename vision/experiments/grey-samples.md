# Kendi gri kumaş örneklerimiz · 27 Aralık 2026

**Mevcut model tanımadığı kumaşın sağlam karelerinin tamamına uyarı verdi (32/32). Her kumaş kendi sağlam bölgeleriyle tanıtıldığında dört kusurun üçü bulundu.** Örnek sayısı çok küçük. Bu bir ön deneme, başarı oranı değildir. Canlı servis değiştirilmedi.

## Veri

Dört farklı kumaştan birer kusurlu fotoğraf (3, 4, 5, 7) ve proje sahibinin sağlam pantolon fotoğrafı (8). Koltuk, üç boyutlu çizim ve aynı giysinin ikinci karesi elendi. Fotoğraflar görüntü genişliğinin üçte biri kadar karelere bölündü. Kusurlu kare kusurun çevresinden alındı, filigranlı köşe atıldı. 8'in yalnız net bölümünden 250 piksellik 15 kare çıktı. Toplam 4 kusurlu, 32 sağlam kare. Kırpma kuralı ve kutular tahminlerden önce belirlendi. Görüntüler depoda değil, `~/Datasets/HugoBoss_Demo/gri-ornek-v1` altında. 3, 4, 5 ve 7'nin kullanım izni bilinmiyor.

## Sonuç

Kendi referansı yönteminde bellek aynı fotoğrafın kusura değmeyen karelerinden kurulur. Eşik, her sağlam kare diğerleriyle karşılaştırıldığında çıkan en yüksek skordur.

| Kare | loc2 uyarı | loc2 IoU | Kendi referansı uyarı | Kendi referansı en iyi IoU |
|---|---|---:|---|---:|
| 3 | Evet | 0,03 | Hayır | – |
| 4 | Evet | 0,19 | Evet | 0,52 |
| 5 | Evet | Kutu yok | Evet | 0,15 |
| 7 | Evet | 0,23 | Evet | 0,58 |
| Sağlam kareler | 32/32 | | Aşağıda | |

8 numarada referans ve eşik bazı satırlardan, deneme ayrılan satırdan alındığında yanlış alarm 0/6 ve 2/6. Diğer kumaşlarda eşik aynı sağlam karelerden seçildiği için ayrı yanlış alarm ölçülemedi. 3 numarada yalnız iki sağlam kare vardı ve ikisi de kırışıktı, eşik bu yüzden yüksek kaldı.

## Sınırlar

Referans ve deneme aynı fotoğraftan geliyor. Farklı ışık, gün veya çekim sınanmadı. Kırpma kusuru kareye ortalıyor ve arka planı çıkarıyor, tam fotoğraftan kolaydır. Kutular gözle verildi.

`cd vision && .venv/bin/python ~/Datasets/HugoBoss_Demo/gri-ornek-v1/hazirla.py /tmp/kirpik.png`
