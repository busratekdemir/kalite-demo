# Demo rehberi

Demo kendi veritabanında çalışır. Asıl kayıtlar (5016) değişmez. Demo paneli **http://localhost:5017**.

## Başlamadan önce

```bash
./demo.sh
```

Demo verisini başa alır, analiz servisi kapalıysa açar ve paneli başlatır. Bu terminal açık kalmalı. Başka bir terminalde son kontrol:

```bash
./demo.sh kontrol
```

Beş satırın hepsinde ✓ olmalı. Her provadan sonra başa dönmek için (yaklaşık 1 saniye):

```bash
./demo.sh sifirla
```

## Giriş

| Hesap | Kullanıcı adı | Parola | Gördüğü ekranlar |
|---|---|---|---|
| Yönetici | `yonetici` | `demo-2026` | Hepsi |
| Personel | `personel` | `demo-2026` | Operatör istasyonu, görüntü yükleme, düzeltmeyi bitirme |

Bunlar yalnız bu bilgisayardaki demo için. Başka bir yerde kullandığın parolayı yazma. Sağ üstteki **TR / EN** düğmesi dili değiştirir, seçim hatırlanır. Anlatımı yönetici hesabıyla tek seferde yapabilirsin.

Yetki ayrımını göstermek için personel hesabıyla gir ve [Görüntü inceleme](http://localhost:5017/Analysis) adresini aç. İstasyona dönersin ve "Bu ekran yalnızca yönetici hesabına açık" yazar.

## Sekmeler

Tarayıcıda şu sekmeleri sırayla aç:

1. [İş emri özeti](http://localhost:5017/?code=IE-0001&day=2026-12-24)
2. [Kumaş görüntüsü yükle](http://localhost:5017/Analysis/Upload)
3. [Görüntü inceleme](http://localhost:5017/Analysis)
4. [Düzeltmeyi bitir](http://localhost:5017/Operations/Reworks)

Fotoğraflar `~/Datasets/HugoBoss_Demo/demo` klasöründe. Dosya penceresinde kolay bulmak için klasörü Finder kenar çubuğuna sürükle.

## 90 saniyelik anlatım

| Süre | Ekranda yap | Söyle |
|---|---|---|
| 0–15 | Sekme 1. İlk geçiş %77,8 | "Tekstilde kumaş kusurları çoğunlukla gözle aranıyor ve uzun vardiyalarda bazıları gözden kaçabiliyor. Bu proje, kontrol personeline ikinci bir göz oluyor. Gördüğünüz üretim kayıtları kurgusal." |
| 15–35 | Sekme 2. SET-0010 seç, `1-lekeli.jpg`, **Analize gönder** | "Personel kumaşın fotoğrafını yüklüyor. Görüntü sıraya giriyor ve Python'daki yapay zekâ servisi inceliyor. Servis kapansa bile kontrol durmuyor, elle devam ediyor." |
| 35–55 | Sekme 3'ü yenile. Kırmızı kutuyu göster. Düzeltmeye gönder, Leke, **Kararı onayla** | "Model yalnızca sağlam kumaşı öğrendi, ona benzemeyen yeri işaretliyor. Ama kararı o vermiyor. Son söz yöneticide." |
| 55–75 | Sekme 4'ü yenile. SET-0010 seç, "Ön panel değiştirildi" yaz, gönder. Sekme 3'ü yenile, Tekrar kontrol'de **Kabul** seç, **Kararı onayla** | "Düzeltilen set tekrar kontrole dönüyor. İlk karar silinmiyor, bütün geçmiş izlenebiliyor." |
| 75–90 | Sekme 1'i yenile. İlk geçiş %70, kabul 9 | "Set kabul edildi ama ilk geçiş oranı %77,8'den %70'e indi. Yani düzeltme, kalite sorununu raporda gizlemiyor. Paneli .NET, analizi Python ile geliştirdim." |

## Süren varsa göster

- **Düzeltilmiş fotoğraf.** Tekrar kontrolde karar vermeden önce sekme 2'den `2-duzeltilmis.jpg` yükle. Uyarı çıkmaz.
- **Kumaşı tanıt.** [Ekranı](http://localhost:5017/Analysis/Fabrics) aç, KM-045'i ve `kumas-tanit` klasöründeki beş fotoğrafı seç. Ardından sekme 2'de KM-045'ten bir sete `4-tanitilan-kumas-kusurlu.png` yükle.
- **Modelin kaçırdığı kusur.** Sekme 4'te SET-0009'un düzeltmesini bitir, sekme 2'den `3-kacirilan-kusur.jpg` yükle. Kusur var ama "Uyarı yok" çıkar. Son kararın neden insanda olduğunu en iyi bu gösterir.

## Modelin sınırları

- Gri test grubunda 59 kusurlu karenin 55'inde uyarı verdi, 21 sağlam karenin 1'inde yanlış alarm çıktı. **Bu kareler geliştirme sırasında incelendi. Bağımsız başarı oranı değildir.**
- Kutu her zaman kusura oturmuyor. Farklı kumaşlardaki 97 delik fotoğrafında yeri yeterince doğru gösterdiği kare sayısı 28.
- Birkaç fotoğrafla tanıtılan kumaşta kusurların çoğu kaçıyor: 5 fotoğrafla gri 76/177, sarı 38/144. Belirgin yırtıklarda daha iyi.
- Kırışıklık, dikiş, desen ve arka plan modeli yanıltıyor. Kumaş düz ve yakından çekilmeli.
- Model kusurun türünü söylemiyor. Türü yönetici seçiyor.
- Gerçek fabrikada denenmedi. İki demo hesabı var, kullanıcı yönetimi ve parola değiştirme yok.

## Sorulabilecekler

| Soru | Kısa cevap |
|---|---|
| Neden yalnız sağlam kumaşla öğreniyor? | Kusur çeşidi çok, örneği az. Sağlam kumaş örneği bulmak kolay. |
| Yanlış alarm personelin puanını düşürür mü? | Hayır. Raporlar yalnız yöneticinin kararını sayar. Alarmları açıp kapatarak denedim, raporlar değişmedi. |
| Gerçek veri mi? | Üretim ve personel kayıtları kurgusal. Kumaş fotoğrafları gerçek, açık WFDD veri setinden. |
| Demodaki fotoğrafları nasıl seçtin? | Modelin doğru bildiği örnekler. Kaçırdığı bir örneği de hazırladım. |
| Sıradaki adım ne olurdu? | Gerçek üretim hattından farklı gün ve partilerde çekilmiş, uzman etiketli fotoğraflarla ölçmek. |

Demo kareleri [WFDD](VERI_VE_MODEL.md) setinden. Kaynağını sunumda belirt.
