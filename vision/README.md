# Gri dokuma yakın planı

**Etkin servis grey-r18-v3-loc2** · [Açık ve koyu delik karşılaştırması](experiments/holes-loc2.md) · P3 fotoğraflarında 28/97 konum eşleşti. Düşük dokulu açıklıklar skoru yükseltebilir. Model skoru olasılık olarak yorumlanmaz.

**Kumaşa özel referans** · [Ölçüm](experiments/fabric-reference.md) · KM-042 dışındaki partiler ERP'deki Kumaşı tanıt ekranından 3–10 sağlam fotoğrafla tanıtılır. Referanslar weights/profiles altında, depo dışında durur. Klasör silinirse kumaş yeniden tanıtılmalıdır.

**Önceki sürüm grey-r18-v3-loc1** — [Konum denetimi](localization.py) maske alanı %90 veya üzerine çıktığında çevresine göre belirgin koyu, kenara bağlı olmayan izleri arar. Aday yoksa bölgeler boş kalır ve görüntü skoru korunur. SET-0010 örneğinde geliştirildi. Önceki v2 ve v3 için en düşük hücre skoru 1,7599 iken piksel eşiği 1,6697 idi. Her iki sürüm de tam kare döndürdü. Ek denetim ikisinde de 512 karede (250,197,26,72) üretti. 80 gri test karesinde v3 ile bulgu sayıları ve IoU aynı kaldı. Gerçek delik çeşitlerinde bağımsız ölçüm bekliyor.

27 Aralık 2026 · 8000 portunda v3 canlı istekle doğrulandı. Ağırlıklar başlangıçta belleğe alınır. Sürüm değiştiğinde servisi yeniden başlat ve analiz yanıtındaki model_version değerine bak. Önceki tahmine bağlı yönetici kararı korunur.

**Temel model grey-r18-v3** · [Soluk çizgi deneyi](experiments/grey-v3.md) PatchCore ile uzun pencereli OpenCV taramasını birleştirir. Mevcut gri grupta 9/9 çizgi, 55/59 kusur ve 1/21 yanlış alarm görüldü. Bu örnekler geliştirme sırasında incelendi. Kat dışı yanlış alarm 21/288. Görülmemiş [sarı kumaşta](experiments/yellow-transfer.md) v3 genel olarak v2'yi geçmedi. [v2 kaydı](experiments/grey-v2.md) korunuyor.

Proje kökünde [data/wfdd-v1](../data/wfdd-v1) bu Mac'teki yerel veri dizinine bağlanır. Yeni kurulumda WFDD v1 grubunu aynı yol altında hazırla. [Kaynak ve lisans](../docs/VERI_VE_MODEL.md) ile SHA256SUMS kaydını kontrol et.

## Çalıştırma

İlk kurulum için proje kökünden aşağıdaki komutları çalıştır. ResNet18 ağırlıkları ilk kullanımda Torch önbelleğine alınır. Eğitim yerel grey.pt, grey-v2.pt ve grey-v3.pt dosyalarını yeniden oluşturur. Eğitim öncesinde servisi durdur.

```sh
python3.11 -m venv vision/.venv
vision/.venv/bin/python -m pip install -r vision/requirements.txt
vision/.venv/bin/python vision/model.py
vision/.venv/bin/python vision/evaluate.py
```

Hazır modelle sonraki açılışlarda ilk terminalde servisi başlat.

```sh
cd vision
.venv/bin/python -m uvicorn api.app.main:app --host 127.0.0.1 --port 8000
```

İkinci terminalde proje kökünden MVC uygulamasını başlat.

```sh
dotnet run --project src/Quality.Web --launch-profile http
```

[Personel](http://localhost:5016/Analysis/Upload) bekleyen gri dokuma kontrolünü seçer ve kareyi yükler. [Yönetici](http://localhost:5016/Analysis) özgün görüntüyü, bölge kutularını ve eşik bilgisini inceleyip kararı onaylar. İlk demo kaydı IE-0001 / SET-0010. Karar kalıcıdır ve aynı kontrol ikinci kez yüklemeye kapanır. Kaggle görseli ile ERP seri bağlantısı kurgusaldır.

## Deney grey-r18-v1

OpenCV kareyi 256 × 256 boyutuna getirir. ResNet18'in iki katmanından elde edilen özelliklerle basitleştirilmiş PatchCore uygulanır. Her normal referans karesinden 64 bölge aday alınır. Rastgele izdüşümde en uzak örnekler seçilerek 1.024 kayıtlık bellek oluşturulur. Model 32 × 32 uzaklık haritasını yumuşatır. En yüksek değer görüntü skorudur. Skorun olasılık yorumu yoktur.

288 normal görüntü sabit 42 tohumu ile karıştırıldı. 230 görüntü bellek için, 58 görüntü doğrulama için kullanıldı. Görüntü eşiği normal doğrulama maksimumlarının yüzde 95'lik dilimi, bölge eşiği tüm normal doğrulama hücrelerinin yüzde 99,9'luk dilimi. 80 test karesi eğitimden ayrı tutuldu.

| Test grubu | Uyarı | Toplam |
|---|---:|---:|
| Normal | 1 | 21 |
| Kirlenme | 17 | 20 |
| Benek | 12 | 14 |
| Çizgi | 3 | 9 |
| İplik | 15 | 16 |

Duyarlılık 47/59 (%79,7), kesinlik 47/48 (%97,9). 59 kusurlu karede ortalama maske IoU 0,199. Uyarısız kusurlara sıfır verildi. Bu ölçüm ekrandaki dikdörtgenlerden önceki eşiklenmiş haritayı kullanır. Çizgi kusurlarının altısı kaçtı. Eğitim PNG ve test JPEG farkı, çekim grupları ve yakın kopyalar ayrıca incelenmeli. İzmir'de performansı değerlendirmek için farklı günlerde ve partilerde uzman etiketli yerel çekimler gerekir. Test oranları fabrikanın kusur sıklığını temsil etmez.

## Entegrasyon

[.NET çalışanı](../src/Quality.Web/Controllers/AnalysisController.cs) yerel PostgreSQL kuyruğundan kilitleyerek tek iş alır. Her iki saniyede bir kuyruğa bakar. Servis çağrısı sırasında kilit tutulur. Süre aşımı 15 saniyedir. Kesinti ve zaman aşımında aynı istek kimliğiyle en fazla üç deneme yapılır. Başarısız analiz elle incelemeye düşer. Tahmin ve yönetici kararı ayrı saklanır. Doğrulanan bulgu rapora girer. Kararı veren hesabın anahtarı (demo-manager) kayda yazılır.

[Deney kaydı](experiments/README.md) · [Sözleşme](../contracts/README.md) · [Kabul senaryoları](tests/README.md)

[Delik konumu deneyi](experiments/holes.md) · 97 P3 fotoğrafında dört konum eşleşti. Açık renk ve kenar kontrolünde insan incelemesi gerekli.
