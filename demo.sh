#!/bin/bash
# Demo ortamı. Asıl veritabanına (quality_demo) dokunmaz.
#   ./demo.sh           Demo verisini başa al, servisi ve paneli aç
#   ./demo.sh sifirla   Panel açıkken veriyi başa al
#   ./demo.sh kontrol   Demo öncesi son kontrol, hiçbir şeyi değiştirmez
set -euo pipefail
cd "$(dirname "$0")"
ROOT=$PWD
DB=quality_demo_show
BASE=quality_demo_show_base
PORT=5017
CONNECTION="Host=/tmp;Database=$DB;Username=quality_demo_app"
SETS="$HOME/Datasets/HugoBoss_Demo"
PHOTOS="$SETS/demo"
OUT="$ROOT/artifacts/demo"
export PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" ASPNETCORE_ENVIRONMENT=Development

exists() { [ "$(psql -d postgres -Atc "SELECT 1 FROM pg_database WHERE datname='$1'")" = 1 ]; }
ready() { curl -sf -m 5 "$1" -o /dev/null; }
build() { dotnet build src/Quality.Web --artifacts-path "$OUT" -v q --nologo; }
web() { (cd src/Quality.Web && dotnet "$OUT/bin/Quality.Web/debug/Quality.Web.dll" "$@"); }

photos() {
    local grey="$SETS/wfdd-v1/WFDD/grey_cloth/test" yellow="$SETS/wfdd-v1-yellow/WFDD/yellow_cloth"
    mkdir -p "$PHOTOS/kumas-tanit"
    # Gri test kareleri .png adlı JPEG dosyalarıdır.
    cp "$grey/contaminated/001.png" "$PHOTOS/1-lekeli.jpg"
    cp "$grey/good/001.png" "$PHOTOS/2-duzeltilmis.jpg"
    cp "$grey/contaminated/008.png" "$PHOTOS/3-kacirilan-kusur.jpg"
    for n in 723 564 041 788 118; do cp "$yellow/train/good/$n.png" "$PHOTOS/kumas-tanit/saglam-$n.png"; done
    cp "$yellow/test/defect/051.png" "$PHOTOS/4-tanitilan-kumas-kusurlu.png"
}

# Şema değiştiyse temel veritabanı yeniden kurulur.
base() {
    local wanted
    wanted=$(ls src/Quality.Infrastructure/Persistence/Migrations/*.cs | grep -v -e Designer -e Snapshot | tail -1 | xargs basename | sed 's/\.cs$//')
    if exists $BASE && [ "$(psql -d $BASE -Atc 'SELECT max("MigrationId") FROM "__EFMigrationsHistory"' 2>/dev/null)" = "$wanted" ] \
        && [ "$(psql -d $BASE -Atc 'SELECT count(*) FROM "ProductionUnits"')" -gt 3000 ]; then return; fi
    echo "Demo verisi ilk kez hazırlanıyor…"
    dropdb --if-exists --force $BASE
    createdb -O quality_demo_app $BASE
    build
    dotnet tool restore >/dev/null
    dotnet ef migrations script --idempotent --no-build --project src/Quality.Infrastructure --startup-project src/Quality.Web \
        --msbuildprojectextensionspath "$OUT/obj/Quality.Web" -o "$OUT/schema.sql" >/dev/null
    psql -qv ON_ERROR_STOP=1 -U quality_demo_app -d $BASE -f "$OUT/schema.sql" >/dev/null
    ConnectionStrings__Quality="Host=/tmp;Database=$BASE;Username=quality_demo_app" web --seed-demo >/dev/null
}

reset() {
    base
    if exists $DB; then
        # Yalnız demo sırasında yüklenen dosyalar ve demo kumaş referansları.
        psql -d $DB -Atc 'SELECT "ImageKey" FROM "Inspections" WHERE "ImageKey" IS NOT NULL' | while read -r key; do
            [[ $key =~ ^[0-9a-f]{32}\.(png|jpg)$ ]] && rm -f "src/Quality.Web/uploads/$key"
        done
        psql -d $DB -Atc 'SELECT "ReferenceProfile" FROM "FabricLots" WHERE "ReferenceProfile" IS NOT NULL' | while read -r name; do
            [[ $name =~ ^ref-[0-9a-f]{32}$ ]] && rm -f "vision/weights/profiles/$name.pt"
        done
        dropdb --force $DB
    fi
    createdb -O quality_demo_app -T $BASE $DB
    # Açık panel eski bağlantıları bıraksın.
    if lsof -nP -iTCP:$PORT -sTCP:LISTEN >/dev/null; then
        for _ in $(seq 10); do ready "http://localhost:$PORT/health/ready" && break; sleep .5; done
    fi
    echo "Demo verisi başa alındı."
}

check() {
    local bad=0
    say() { if [ "$2" = ok ]; then echo "  ✓ $1"; else echo "  ✗ $1"; bad=1; fi; }
    ready http://127.0.0.1:8000/health/ready && say "Analiz servisi (8000)" ok || say "Analiz servisi (8000)" no
    ready "http://localhost:$PORT/health/ready" && say "Demo paneli ($PORT)" ok || say "Demo paneli ($PORT)" no
    [ "$(psql -d $DB -Atc 'SELECT (SELECT count(*) FROM "AnalysisJobs")+(SELECT count(*) FROM "Plans")+(SELECT count(*) FROM "FabricLots" WHERE "ReferenceProfile" IS NOT NULL)' 2>/dev/null)" = 0 ] \
        && say "Demo verisi başlangıç hâlinde" ok || say "Demo verisi değişmiş, ./demo.sh sifirla çalıştır" no
    [ "$(psql -d $DB -Atc "SELECT count(*) FROM \"Inspections\" i JOIN \"OperationRuns\" o ON o.\"Id\"=i.\"OperationRunId\" JOIN \"ProductionUnits\" u ON u.\"Id\"=o.\"ProductionUnitId\" LEFT JOIN \"Reviews\" r ON r.\"InspectionId\"=i.\"Id\" WHERE u.\"SerialNumber\"='SET-0010' AND i.\"ImageKey\" IS NULL AND r.\"Id\" IS NULL" 2>/dev/null)" = 1 ] \
        && say "SET-0010 fotoğraf bekliyor" ok || say "SET-0010 fotoğraf bekliyor" no
    [ "$(find "$PHOTOS" -type f 2>/dev/null | wc -l | tr -d ' ')" -ge 9 ] && say "Demo fotoğrafları: $PHOTOS" ok || say "Demo fotoğrafları" no
    return $bad
}

start() {
    if lsof -nP -iTCP:$PORT -sTCP:LISTEN >/dev/null; then echo "$PORT kullanımda. Panel açıksa ./demo.sh sifirla yeterli."; exit 1; fi
    build
    reset
    photos
    if ! ready http://127.0.0.1:8000/health/ready; then
        echo "Analiz servisi açılıyor…"
        (cd vision && nohup .venv/bin/python -m uvicorn api.app.main:app --host 127.0.0.1 --port 8000 >"$OUT/vision.log" 2>&1 &)
        for _ in $(seq 60); do ready http://127.0.0.1:8000/health/ready && break; sleep .5; done
    fi
    echo "Demo paneli: http://localhost:$PORT   (kapatmak için Ctrl+C)"
    cd src/Quality.Web
    ConnectionStrings__Quality="$CONNECTION" Logging__LogLevel__Default=Warning \
        exec dotnet "$OUT/bin/Quality.Web/debug/Quality.Web.dll" --urls "http://localhost:$PORT"
}

case "${1:-}" in
    "") start ;;
    sifirla) reset ;;
    kontrol) check ;;
    *) sed -n '2,5p' "$0"; exit 1 ;;
esac
