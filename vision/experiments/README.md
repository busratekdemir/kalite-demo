# Deney 01 kayıt şablonu

**Durum** · [Ölçümler](../README.md) kaydedildi. [Kaynak sayımları ve metrikler](../../docs/VERI_VE_MODEL.md)

İlk PatchCore deneyi WFDD v1 gri dokumada tamamlandı. OpenCV ile bağımsız karşılaştırma bekliyor. Önerilen başlangıç ayrımı 288 normal örnekten yaklaşık 230'unu referans öğrenmeye, 58'ini eşik seçimine ayırmak. Aynı çekim grubunu bölmemek için adetler değişebilir. 21 normal ve 59 kusurlu test görüntüsü son değerlendirmeye ayrılır. Test maskeleri yalnızca tahminler sabitlendikten sonra puanlama için açılır.

| Her deney için doldur | Kaydedilecek bilgi |
|---|---|
| Kaynak | Sürüm, indirme tarihi, arşiv özeti, lisans, atıf, maske ve kopya kontrolü |
| Ayrım | Grup anahtarı, rastgelelik tohumu, bölümlerin gerçek sayıları, çıkarılan örnekler ve gerekçeleri |
| Tekrarlanabilirlik | Kod ve ortam sürümleri, cihaz, giriş çözünürlüğü, renk işlemleri, aşırı küçültmede kaybolabilecek kusurlar |
| Yöntem | OpenCV yerel doku farkı veya PatchCore. Özellik çıkarıcı, ağırlık kaynağı, normal örnek belleğinin boyutu |
| Karar ayarları | Görüntü ve piksel eşikleri, kutu çıkarma kuralı, ayarların sabitlendiği tarih |
| Sonuç | TP, FP, TN, FN, duyarlılık, kesinlik, 100 normalde yanlış alarm, kusurlularda ortalama maske IoU, alt klasör başına kaçırma |
| Maliyet | İlk yükleme, bellek, tek kare çıkarımı ve uçtan uca sürenin medyanı ve 95. yüzdeliği |
| Hata incelemesi | Yanlış alarm ve kaçan kusurların yerel örnek kimlikleri, gözlem, olası neden, belirsizlik |

İki yöntem için ayarları testten önce dondur. Aynı test örneklerinde ikisini de raporla. Teste bakarak seçilen sürüm için yeni ve bağımsız bir değerlendirme gerekir. Piksel IoU modelin haritasını ölçer. Panelde görülen kutuların doğru yere çizildiğini ayrıca orijinal boyutta sınamak gerekir.
