# FastAPI görüntü servisi

[main.py](main.py) uygulama başında modeli yükler. [Kurulum ve deney](../../README.md) ile [sözleşme](../../../contracts/README.md) aynı fabric profilini kullanır. JPEG veya PNG en fazla 5 MiB olmalı. OpenCV görüntüyü çözer ve modelin uzamsal skorlarına göre kutular üretir. API yalnızca yerel adreste çalıştırılır.
