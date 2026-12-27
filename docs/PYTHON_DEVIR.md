# Python hata analizi için devir notu

27 Aralık 2026 · Bağımsız öğrenci demosu · [Mimari](MIMARI.md) · [Veri ve deney planı](VERI_VE_MODEL.md)

## Yeni konuşmada başlangıç

> [Çalıştırma ve ilk deney](../vision/README.md) adımlarını izle. Sonraki ölçümlerde yakın kopyalar, çizgi kusurları ve sıkıştırma etkisini incele.

[Analiz tasarımı](../vision/README.md) · [Deney şablonu](../vision/experiments/README.md) · [Sözleşme](../contracts/README.md) · [Kabul senaryoları](../vision/tests/README.md)

Yerel veri `~/Datasets/HugoBoss_Demo/wfdd-v1/WFDD/grey_cloth/` içinde hazır. 288 normal eğitim, 21 normal test, 59 kusurlu test görüntüsü ve 59 maske var. [Biçim farkına](VERI_VE_MODEL.md) dikkat et. Test görüntülerinin tamamı .png uzantılı JPEG. İçerik türünü dosya imzasından belirle. İlk ölçümler vision rehberinde.

## Bugün çalışan kısım

- Veritabanında her analiz işi için benzersiz bir istek kimliği ve en fazla bir tahmin var. Tahmin, insanın kalite kararını değiştirmez.
- [IVisionClient](../src/Quality.Application/Vision/IVisionClient.cs) ve [VisionClient](../src/Quality.Infrastructure/Vision/VisionClient.cs) MVC bağımlılıklarına kaydedildi. Varsayılan adres `http://127.0.0.1:8000/`. Yerel adresi `Vision__BaseUrl` ile değiştir. İstek zaman aşımı 15 saniye. HTTP yönlendirmeleri kapalı.
- [Sözleşme testleri](../tests/Quality.Web.Tests/VisionClientTests.cs) HTTP yanıtlarını taklit eder. Çalıştırmak için proje kökünde `dotnet test Quality.slnx --filter FullyQualifiedName~VisionClientTests` komutunu kullan. Bunlar gerçek model veya FastAPI sürecini sınamaz.
- Görsel yükleme, özel saklama, arka plan çalışanı, FastAPI ve yönetici karar formu birlikte sınandı. [Güncel komutlar](../vision/README.md).

## Servis sözleşmesi

FastAPI seçildi. Python PostgreSQL'e bağlanmaz. Ürün, müşteri, çalışan, makine ve orijinal dosya adı gönderilmez. Gerçek yükleme akışında görseli doğrula, boyut sınırı koy ve kimlik bilgisi içerebilecek EXIF alanlarını temizle.

- `GET /health/ready` model gerçekten hazırsa 200, yüklenmemişse 503 döndürür.
- `POST /v1/inspections/analyze` üç alanlı multipart/form-data kabul eder. `request_id` bir UUID, `model_profile` profil adı, `image` PNG veya JPEG dosyasıdır. Örnek profil `fabric`. Aynı istek kimliğiyle tekrar denemenin kurallarını .NET çalışanıyla birlikte test et.
- Başarı durumunda HTTP 200 ve aşağıdaki alanların tümünü döndür. Bu yalnızca sözleşme örneğidir.

```json
{
  "request_id": "4c42ac7b-1704-4494-9295-81879a8de6d0",
  "model_version": "example-only-v1",
  "score": 0.74,
  "threshold": 0.62,
  "regions": [{"x": 0.25, "y": 0.1, "width": 0.15, "height": 0.2}],
  "inference_ms": 47
}
```

Skor ve eşik sonlu sayılardır. Yüksek skor daha şüpheli anlamına gelir. Skoru olasılık olarak sunma. Eşiği doğrulama kümesinde seçip sürümle kaydet. `inference_ms` negatif olmayan tam sayıdır. Konum desteklenmiyorsa `regions` boş liste olmalı. Sol üst başlangıçlı orijinal görüntü koordinatlarını genişlik ve yüksekliğe böl. Kutunun boyutları pozitif ve tamamı birim karenin içinde olmalı. Kimlik uyuşmazlığı, eksik alan veya geçersiz kutu sonuç olarak kabul edilmez. Bozuk görsel 422, hazır olmayan model 503 döndürür. Hatalı yanıtı kusursuz ürün sayma.

## Canlı kontrol

[Kurulum ve çalıştırma](../vision/README.md) sonrasında 8000 portundaki hazır olma ucuna ve 5016 üzerinden personel yüklemesine bak. Testte PostgreSQL kopyaları kullanıldı. WFDD line grubunun 001 numaralı görüntüsünde model uyarı vermedi. Bu örnek kaçırılan bir kusurdur.

[Canlı sınama kaydı](../vision/tests/README.md) iki farklı bağlantı koşulunu kapsar. Personel ve yönetici yerel demo görünümleridir.

27 Aralık 2026 · [loc2 konum karşılaştırması](../vision/experiments/holes-loc2.md) ve önceki sürümle tekrar çalıştırma komutları eklendi. 8000 portunda grey-r18-v3-loc2 doğrulandı.
