#!/bin/bash
# Sunucuda çalışır. Görüntü inceleme sayfasından seçilen kartı siler: analiz, kutular ve fotoğraf.
# Setin kararı ve düzeltme geçmişi kalır. Önce veritabanı yedeklenir.
#   sudo bash kart-sil.sh
set -euo pipefail
cd "$(dirname "$0")"
in_db() { docker compose exec -T db "$@"; }
[ -z "${TEST_DB:-}" ] || in_db() { "$@"; }
DB=${TEST_DB:-quality}; DBUSER=${TEST_USER:-quality_app}
sql() { in_db psql -X -v ON_ERROR_STOP=1 -U "$DBUSER" -d "$DB" "$@"; }

CARDS='SELECT j."Id" AS "No", u."SerialNumber" AS "Set", round(p."Score"::numeric,2) AS "Skor",
  jsonb_array_length(p."RegionsJson") AS "Kutu", coalesce(v."Decision"||$$ · $$||coalesce(v."Reason",$$$$),$$Karar yok$$) AS "Karar"
  FROM "AnalysisJobs" j JOIN "Inspections" i ON i."Id"=j."InspectionId" JOIN "OperationRuns" r ON r."Id"=i."OperationRunId"
  JOIN "ProductionUnits" u ON u."Id"=r."ProductionUnitId" LEFT JOIN "Predictions" p ON p."AnalysisJobId"=j."Id"
  LEFT JOIN "Reviews" v ON v."InspectionId"=i."Id"'
sql -c "$CARDS ORDER BY 1 DESC LIMIT 50" </dev/null
read -rp "Silinecek kartın No değeri: " ID
[[ $ID =~ ^[0-9]+$ ]] || { echo "Sayı yazılmadı, hiçbir şey silinmedi."; exit 1; }
[ "$(sql -Atc "SELECT count(*) FROM \"AnalysisJobs\" WHERE \"Id\"=$ID" </dev/null)" = 1 ] || { echo "Bu numarada kart yok, hiçbir şey silinmedi."; exit 1; }
sql -c "$CARDS WHERE j.\"Id\"=$ID" </dev/null
read -rp "Bu kart ve fotoğrafı kalıcı olarak silinsin mi? (evet/hayır): " ANSWER
[ "$ANSWER" = evet ] || { echo "Vazgeçildi, hiçbir şey silinmedi."; exit 0; }

BACKUP=yedek-$(date +%Y%m%d-%H%M%S).sql
(umask 077; in_db pg_dump -U "$DBUSER" "$DB" </dev/null > "$BACKUP")
KEY=$(sql -Atc "SELECT i.\"ImageKey\" FROM \"Inspections\" i JOIN \"AnalysisJobs\" j ON j.\"InspectionId\"=i.\"Id\"
  WHERE j.\"Id\"=$ID AND (SELECT count(*) FROM \"AnalysisJobs\" x WHERE x.\"InspectionId\"=i.\"Id\")=1" </dev/null)
sql -q -1 <<SQL
UPDATE "Reviews" SET "PredictionId"=NULL WHERE "PredictionId" IN (SELECT "Id" FROM "Predictions" WHERE "AnalysisJobId"=$ID);
UPDATE "Inspections" i SET "ImageKey"=NULL FROM "AnalysisJobs" j WHERE j."Id"=$ID AND j."InspectionId"=i."Id"
  AND (SELECT count(*) FROM "AnalysisJobs" x WHERE x."InspectionId"=i."Id")=1;
DELETE FROM "Predictions" WHERE "AnalysisJobId"=$ID;
DELETE FROM "AnalysisJobs" WHERE "Id"=$ID;
SQL
if [[ $KEY =~ ^[0-9a-f]{32}\.(png|jpg)$ ]]; then
    [ -n "${TEST_DB:-}" ] && echo "test: $KEY" || docker compose exec -T web rm -f "/app/uploads/$KEY" </dev/null
fi
echo "Silindi. Yedek: $PWD/$BACKUP"
