#!/bin/sh
# Uji restore backup ke database sementara. JANGAN restore ke database produksi!
# Buat database baru lalu pg_restore. Verifikasi jumlah tabel + data.
# Usage: sh scripts/restore-db.sh <dump-file> [target-db]
set -eu

DUMP="${1:?usage: restore-db.sh <dump-file> [target-db]}"
TARGET_DB="${2:-projectplanner_restore}"

test -f "$DUMP"

# createdb target (hapus dulu bila ada, hanya database uji restore).
psql \
  --host="${PGHOST:-postgres_db}" \
  --port="${PGPORT:-5432}" \
  --username="${PGUSER:-projectplanner_backup}" \
  --no-password \
  --dbname="${PGDATABASE:-db_data}" \
  --command="DROP DATABASE IF EXISTS \"$TARGET_DB\";" \
  --command="CREATE DATABASE \"$TARGET_DB\";" 2>/dev/null || true

pg_restore \
  --host="${PGHOST:-postgres_db}" \
  --port="${PGPORT:-5432}" \
  --username="${PGUSER:-projectplanner_backup}" \
  --no-password \
  --dbname="$TARGET_DB" \
  --no-owner --no-privileges \
  "$DUMP"

echo "restored to $TARGET_DB; verify counts against source manually (projects/tasks/project_activities)."
