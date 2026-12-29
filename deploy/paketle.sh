#!/bin/bash
# Sunucuya gönderilecek klasörü hazırlar: artifacts/yayin
#   deploy/paketle.sh kalite.ornek.com
set -euo pipefail
cd "$(dirname "$0")/.."
SITE=${1:?Kullanım: deploy/paketle.sh alan-adi}
[[ $SITE =~ ^[a-zA-Z0-9.-]+$ ]] || { echo "Yalnız alan adını yaz. https:// ekleme."; exit 1; }
OUT=artifacts/yayin
SETS="$HOME/Datasets/HugoBoss_Demo"
BASE=quality_demo_show_base
mkdir -p $OUT/deploy $OUT/vision/weights $OUT/samples/fabric-defect-p3-v1/train/images

rsync -a --delete --exclude bin --exclude obj --exclude uploads src $OUT/
rsync -a vision/*.py vision/requirements.txt $OUT/vision/
rsync -a --delete --exclude __pycache__ vision/api $OUT/vision/
cp vision/weights/grey-v3.pt $OUT/vision/weights/
cp deploy/{web.Dockerfile,vision.Dockerfile,compose.yaml,Caddyfile,init-db.sh,kart-sil.sh} $OUT/deploy/

# Yalnız panelin gösterdiği örnek kareler.
for set in wfdd-v1/WFDD/grey_cloth wfdd-v1-yellow/WFDD/yellow_cloth; do
    mkdir -p "$OUT/samples/$set"
    rsync -a "$SETS/$set/test" "$SETS/$set/ground_truth" "$OUT/samples/$set/"
done
python3 -c 'import json; print("\n".join(s["file"] for s in json.load(open("src/Quality.Web/App_Data/fabric-samples.json"))))' \
    | rsync -a --files-from=- "$SETS/fabric-defect-p3-v1/train/images/" $OUT/samples/fabric-defect-p3-v1/train/images/

# Kurgusal örnek veri. Kendi kayıtların (quality_demo) gönderilmez.
pg_dump --no-owner --no-acl --no-comments $BASE > $OUT/deploy/demo.sql

# Hesap parolaları ilk pakette üretilir ve ekrana yazılır. Yenilemek için deploy/parola.py çalıştır.
ACCOUNTS=$OUT/deploy/accounts.env
[ -f $ACCOUNTS ] || python3 deploy/parola.py

# Veritabanı parolaları bir kez üretilir. Sonraki paketlerde aynı kalmalı.
ENV=$OUT/deploy/.env
[ -f $ENV ] || (umask 077; printf 'DB_PASSWORD=%s\nDB_ADMIN_PASSWORD=%s\n' "$(openssl rand -hex 24)" "$(openssl rand -hex 24)" > $ENV)
sed -i '' '/^SITE_ADDRESS=/d' $ENV
echo "SITE_ADDRESS=$SITE" >> $ENV
chmod -R u+rwX,go+rX $OUT/samples $OUT/deploy
chmod 600 $ENV $ACCOUNTS
echo "Hazır: $OUT ($(du -sh $OUT | cut -f1)) · $SITE"
