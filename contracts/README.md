# .NET ve Python arasında görüntü analizi v1

[İstemci](../src/Quality.Infrastructure/Vision/VisionClient.cs) ve [yanıt nesnesi](../src/Quality.Application/Vision/IVisionClient.cs) mevcut. [Örnek yanıt](../docs/PYTHON_DEVIR.md) yalnızca alan biçimlerini gösterir. Yerel FastAPI servisi .NET istemcisiyle doğrulandı.

| Alan veya uç | Kural |
|---|---|
| GET /health/ready | 200 hazır, 503 henüz hazır değil |
| POST /v1/inspections/analyze | multipart/form-data ile yalnızca `request_id`, `model_profile` ve `image` |
| POST /v1/profiles | multipart/form-data ile `profile_id` (UUID) ve 3–10 adet `images`. Yanıt `profile`, `photos`, `threshold`. 422 yanıtında `detail.reason` alanı `duplicate` veya `outlier` olabilir. `outlier` için `detail.photo` sıra numarasıdır. |
| Profil | `fabric` hazır gri dokuma modeli. `ref-` ile başlayan ad, tanıtılan kumaşın referansı. Bilinmeyen profil 422 döner. |
| İstek | Boş olmayan UUID, profil adı ve JPEG veya PNG. İlk öneri gri dokuma için `fabric`. Dosya adı istemcide sabitlenir. |
| Başarılı yanıt | 200 JSON. Aynı `request_id`, boş olmayan `model_version`, sonlu `score` ve `threshold`, dizi olarak `regions` ve negatif olmayan tam sayı `inference_ms` zorunlu. |
| Bölge | Özgün karede sol üstten başlayan `x`, `y` ve pozitif `width`, `height`. Yatay değerler genişliğe, düşey değerler yüksekliğe bölünür. Sağ ve alt sınır 1'i geçemez. Konum yoksa boş dizi. |
| Hata | Tasarımda geçersiz girdi 422, hazır olmayan servis 503. İstemci zaman aşımı 15 saniye. Çalışan, bağlantı hatası, zaman aşımı, 408, 429 ve 5xx için aynı `request_id` ile en fazla üç deneme yapar. İkinci ve üçüncü deneme, yüklemeden en az 20 ve 40 saniye sonra başlar. |

Örneğin 1.000 × 500 piksellik bir karede sol üstü (250, 50), genişliği 150 ve yüksekliği 100 piksel olan kutu (0,25 / 0,10 / 0,15 / 0,20) olarak aktarılır. Bu bir geometri örneğidir. v1 kusur türü, ısı haritası veya ürün kararı taşımaz.
