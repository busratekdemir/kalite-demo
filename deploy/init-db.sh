#!/bin/bash
# Yalnız veritabanı ilk kez oluşurken çalışır. Panel yönetici olmayan hesapla bağlanır.
set -euo pipefail
psql -v ON_ERROR_STOP=1 -v password="$APP_PASSWORD" -U postgres -d quality <<'SQL'
CREATE ROLE quality_app LOGIN PASSWORD :'password';
ALTER DATABASE quality OWNER TO quality_app;
ALTER SCHEMA public OWNER TO quality_app;
SQL
psql -qv ON_ERROR_STOP=1 -U quality_app -d quality -f /demo.sql >/dev/null
