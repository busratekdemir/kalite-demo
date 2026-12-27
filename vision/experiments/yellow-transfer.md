# Görülmemiş kumaşta aktarım ölçümü · WFDD yellow_cloth

## Tahminlerden önce sabitlenen kurallar · 27 Aralık 2026

- Kod donduruldu. lines.py SHA-256 26fdd51ae460aa11…, model.py 661e5e23aa9cc684…. Pencere, eğim ve yüzdelikler değişmez.
- Bellek ve sınırlar yalnız 949 normal eğitim karesinden alınır. Test kareleri ayar için kullanılmaz. Ölçüm bir kez çalıştırılır, sonuç ne olursa olsun kaydedilir.
- Çizgi tanımı yalnız maskeden gelir. En büyük parça en az 97 piksel uzun ve uzunluğu eninin en az 8 katı. Yatay veya dikeye 2 dereceden yakınsa düz, değilse eğik. v3 yaklaşık ±1,7 derece tarar. Eğiklerin zor olması beklenir ve ayrı yazılır.
- Kusurlu karelerin tamamı PNG, normallerin tamamı JPEG kalite 95. Biçim farkının kusur sanılmaması için ana ölçümde kusurlular da JPEG 95 yapılır. Özgün PNG sonucu ayrıca yazılır.
- Maskeler 127 üstünden ikiliye çevrilir. Eğitimle örtüşen test kareleri tahminden bağımsız olarak işaretlenir, sonuç onlarla ve onlarsız verilir.
- Bu ölçüm yöntemin başka kumaşa taşınmasını sınar. Gri kumaş başarısını göstermez.

## Sonuç

**v3, bu kumaşta v2'ye genel bir üstünlük sağlamadı.** Düze yakın çizgilerde daha iyi, eğik çizgilerde ve diğer kusurlarda daha zayıf kaldı, daha çok yanlış alarm verdi.

### Protokoldeki ölçüm · tek çalıştırma

| Grup | PatchCore | v2 | v3 |
|---|---:|---:|---:|
| Düz çizgi | 1/20 | 15/20 | **18/20** |
| Eğik çizgi | 23/33 | **28/33** | 25/33 |
| Diğer | 22/42 | **25/42** | 22/42 |
| Tüm kusurlar | 46/95 | **68/95** | 65/95 |
| Düz çizgide ortalama IoU | 0,014 | 0,043 | **0,340** |
| Sağlam karede uyarı, **bağımsız değil** | 3/95 | 3/95 | 9/95 |

Özgün PNG ile v3 sayıları aynı, v2'de bir eğik çizgi fazla. Biçim farkı sonucu belirlemedi.

### Protokolden sapma · yanlış alarm

`test/good` içindeki 95 karenin **tamamı** `train/good` içinde bayt bayt aynı. Kural örtüşenleri çıkarmayı gerektiriyordu, geriye sağlam test karesi kalmadı. Bu yüzden yanlış alarm, sonuç görüldükten sonra eklenen [transfer_crossval.py](../transfer_crossval.py) ile kat dışı ölçüldü. Kopyalar ayıklanınca 949 normalden 940 tekil kare kaldı. Kusur sayıları beş katın ortalamasıdır.

| Yöntem | Yanlış alarm /940 | Düz /20 | Eğik /33 | Diğer /42 |
|---|---:|---:|---:|---:|
| PatchCore | 63 (%6,7) | 1,6 | 22,2 | 21,0 |
| Çizgi v2 | 3 | 15,6 | 13,6 | 10,6 |
| Çizgi v2, v3'ün %99 kuralıyla | 10 | **19,0** | **18,0** | **13,0** |
| Çizgi v3 | 11 | 17,0 | 6,0 | 3,0 |
| Birleşik v2 | 66 (%7,0) | 15,8 | 29,2 | 24,6 |
| Birleşik v2, %99 kuralıyla | 73 (%7,8) | **19,0** | **31,0** | **25,6** |
| Birleşik v3 | 73 (%7,8) | 18,0 | 26,0 | 21,0 |

Benzer yanlış alarmda eski 49 piksellik pencere bu kumaşta uzun pencerelerden daha iyi. v3'ün düz çizgi kazancını yüzdelik eşik tek başına da sağlıyor. Gri kumaştaki sentetik ölçümde ise aynı kuralla uzun pencereler öndeydi. Bu nedenle yeni kural ayrı bir gözlemdir, sürüm olarak seçilmedi.

### Gözlem ve sınırlar

- Bakılan altı v3 yanlış alarmında kare doğal beyaz iplik dokusu taşıyor. Uzun pencere bu iplikleri çizgiye benzetiyor olabilir.
- Kaçan çizgilerden 041–044, 062 ve 065 birkaç dereceden fazla eğik. Kısa pencere eğime daha dayanıklı.
- 041, 042 ve 043 yan yana kumaş parçaları gibi görünüyor. Örtüşme taraması bitişik ama örtüşmeyen kareleri yakalamaz. Bağımsız kusur sayısı 95'ten az olabilir.
- 20 düz çizgi küçük bir örneklem. v2 ile v3 arasındaki 3 karelik fark kesin üstünlük sayılmaz.
- Bu grup artık görüldü. Yeni ayar burada seçilirse bağımsız ölçüm için başka veri gerekir.

## Tekrar çalıştırma

```sh
cd vision
.venv/bin/python transfer.py
.venv/bin/python transfer_crossval.py
```
