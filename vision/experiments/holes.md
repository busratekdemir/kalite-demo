# Delik konumu · grey-r18-v3-loc1 · 27 Aralık 2026

Yerel [P3](../../docs/VERI_VE_MODEL.md) arşivindeki tek etiketi Hole olan tüm dikdörtgenli fotoğraflar kullanıldı. Daha önce katalog için seçilmiş örneklerle sınırlanmadı. Bunlar P3'ün train dizininde. Model WFDD gri kumaşta hazırlandı. P3 için bu ilk tanısal denemede ağırlıklar ve eşikler sabit kaldı. Yakın kopyalar ve tartışmalı etiketler var. Renk grupları malzeme sınıfı değildir. Sonuçlar bağımsız fabrika doğrulaması sayılmaz.

Fotoğraf başına en iyi kutunun etiketle kesişim alanının birleşim alanına oranı en az 0,50 ise konum eşleşti. Son sütun ayrıca tek kutu istiyor. Etiket türü modelin girdi alanlarına girmiyor. Bir uyarı kusurun nedenini göstermez.

| Fotoğraf | Adet | En az bir kutu | Konum eşleşti | Yalnız tek doğru kutu |
|---|---:|---:|---:|---:|
| Tamamı | 97 | 59 | 4 | 0 |
| Kutu çevresindeki gri ton medyanı en az 170/255 | 25 | 20 | 3 | 0 |
| Kutunun en yakın kenara mesafesi ilgili boyutun en fazla %10'u | 11 | 6 | 0 | 0 |

İki alt grupta iki ortak görüntü var. Eşleşen dört kare sırasıyla 7, 9, 15 ve 5 kutu aldı. Ek kutuların doğruluğu ayrıca etiketlenmedi. Kullanıcının SET-0010 görüntüsü bu deneye katılmadı.

## Kontrollü konum deneyi

WFDD gri ve sarı test dizinlerinden alfabetik ilk altışar sağlam kareye 27 × 65 piksel elips eklendi. 8 bit parlaklık 10 veya 250, sol kenara boşluk sırasıyla 0, 2, 12 ve 232 piksel. 96 yapay varyasyon 12 arka planı paylaşıyor. Gerçek delik sayısına eklenmez.

| Kumaş ve iz | 0 px | 2 px | 12 px | 232 px |
|---|---:|---:|---:|---:|
| Gri, koyu | 0/6 | 0/6 | 0/6 | 0/6 |
| Gri, açık | 0/6 | 0/6 | 0/6 | 0/6 |
| Sarı, koyu | 0/6 | 0/6 | 5/6 | 5/6 |
| Sarı, açık | 0/6 | 0/6 | 0/6 | 0/6 |

[Konum kontrolü](../localization.py) %90 dolulukta yalnız koyu bölgeleri arıyor ve dört piksel kenar payı istiyor. Diğer karelerde özgün geniş kutular kalabiliyor. Gri dokumada 48 yapay örneğin her birinde kutu çıktı fakat örtüşme yetersizdi.

Proje kökünde ilk komut yerel görüntü ve kutu kayıtları üretir. İkinci komut adetleri hesaplar.

```sh
vision/.venv/bin/python vision/check_holes.py > /tmp/holes.csv
vision/.venv/bin/python vision/check_holes.py /tmp/holes.csv
vision/.venv/bin/python vision/experiments/holes-preview.py /tmp/holes.csv /tmp/holes.png
```

Önizleme bu Mac'teki Arial yazı tipini kullanır. Görüntüler Pulak Deb Roy, [Fabric Defect Detection P3 v1](https://www.kaggle.com/datasets/pulakdroy/fabric-defect-without-augmentation), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Önizleme boyutlandırma ve kutu çizimi içerir.
