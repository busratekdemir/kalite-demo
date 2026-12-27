# Soluk çizgiler ve kat dışı ölçüm · 27 Aralık 2026

[v2](grey-v2.md) sonuçları birebir yeniden üretildi. 8/9 çizgi, 52/59 kusur, 1/21 yanlış alarm, IoU 0,2231. SHA256SUMS denetiminde uyuşmazlık yok.

## Veride bulunanlar

- **Normal etiketli karelerde çizgi var.** `train/good` içindeki 233 ve 028 numaralı karelerde gözle görülen soluk yatay iz bulunuyor. v2'nin yatay sınırı 8,0903 doğrudan 233'ten geliyordu. 007'nin yanıtı 7,66 olduğu için bu sınırın altında kaldı. Kareler silinmedi, etiketleri değiştirilmedi. Uzman doğrulaması yok.
- **Eğitim ve test arasında örtüşme var.** `test/good/021` ile `train/good/036` aynı yüzeyin yaklaşık (132, 71) piksel kaymış kareleri. Faz korelasyonu taramasında başka belirgin çift çıkmadı. Döndürülmüş, farklı ölçekli veya çok az örtüşen çiftler bu taramada kaçabilir. 021 bağımsız negatif sayılmamalı.
- v2 sınırları 288 karenin tamamından alındığı için bu karelerdeki sıfır yanlış alarm bilgi vermiyordu.

## Yöntem

Pencere 49 yerine 97 ve 257 piksel. Yaklaşık ±1,7 dereceye kadar beş eğim taranır. Tek tük koyu noktalar kırpılır, yanıt karenin kendi gürültüsüne bölünür. Sınır, en yüksek normal kare yerine normal tepe değerlerinin yüzde 99'luk diliminden alınır. PatchCore belleği ve eşikleri v1 ile aynı.

Seçim yalnız normal eğitim kareleri ve bunlara eklenen sentetik çizgilerle yapıldı. Test grubu ayar donduktan sonra çalıştırıldı. Ancak 007'nin kaçtığı ve çizgilerin görünümü önceden biliniyordu.

## Kat dışı ölçüm

[crossval.py](../crossval.py) her normal kareyi, onu görmeyen dört katla kurulan bellek ve sınırlarla puanlar. Çizgiler **sentetik**, yatay, 150–512 piksel uzunlukta ve 5–20 gri düzeyi kontrastta. Sentetik oranlar gerçek kusur başarısı değildir.

| Yöntem | Yanlış alarm /288 | JPEG 90 yanlış alarm /288 | Sentetik çizgi /288 | Kontrast 10 altı /89 |
|---|---:|---:|---:|---:|
| PatchCore | 17 | 17 | 20 | 3 |
| Çizgi v2 | 2 | 2 | 113 | 2 |
| Çizgi v3 | 4 | 4 | 235 | 42 |
| Birleşik v2 | 19 | 19 | 120 | 4 |
| **Birleşik v3** | **21 (%7,3)** | 21 | **237** | **44** |

Çizgi v3'ün dört uyarısı 028, 153, 233 ve 238. İkisi yukarıdaki şüpheli kareler. Yanlış alarmların çoğu PatchCore'un yüzde 95'lik eşiğinden geliyor. JPEG kalite 90 çizgi sonucunu değiştirmedi. Kontrastı 10'un altındaki sentetik çizgilerin yarısından fazlası hâlâ kaçıyor.

## Gerçek test grubu · geliştirme karşılaştırması

| Ölçü | v1 | v2 | v3 |
|---|---:|---:|---:|
| Çizgi | 3/9 | 8/9 | 9/9 |
| Kirlenme | 17/20 | 17/20 | 18/20 |
| Benek | 12/14 | 12/14 | 12/14 |
| İplik | 15/16 | 15/16 | 16/16 |
| Yanlış alarm | 1/21 | 1/21 | 1/21 |
| Kaçan kusur | 12/59 | 7/59 | 4/59 |
| Ortalama piksel IoU | 0,1994 | 0,2231 | 0,2375 |

007 çizgi oranı 1,48 ile uyarı verdi (sınır 1). İşaret, maskenin sütunlarının yüzde 83'ünü kapsıyor. Dokuz çizginin her birinde en az bir kutu maskeyle kesişti. Kaçanlar contaminated 008 ve 020, flecked 002 ve 012. Çizgi taraması bu Mac'te kare başına medyan 17 ms ekliyor.

**Bu tablo bağımsız başarı ölçümü değildir.** Aynı görüntüler önceki sürümlerde incelendi. Gerçek ve görülmemiş çizgi kusurlarında ölçüm hâlâ eksik.

## Bağımsız ölçüm için seçenekler

1. Yeni gri kumaş çekimleri. v3 sürümünü doğrudan ölçen tek yol. Farklı top ve günlerden, uzman etiketli kusurlu ve sağlam kareler gerekir.
2. WFDD `yellow_cloth` grubu. 949 normal eğitim, 95 normal ve 95 kusurlu test karesi, yaklaşık 160 MB. Kullanıcı onayıyla indirildi ve [ölçüldü](yellow-transfer.md). v3 orada v2'ye genel üstünlük sağlamadı. Sınırlar o kumaşın normal karelerinden yeniden alınır, yöntem ayarları değişmez. Yöntemin başka kumaşa taşınmasını ölçer, gri kumaş başarısını ölçmez.

## Tekrar çalıştırma

```sh
cd vision
.venv/bin/python -c 'import model; model.upgrade_long()'
.venv/bin/python crossval.py
.venv/bin/python evaluate.py
.venv/bin/python -m unittest tests/test_lines.py
```
