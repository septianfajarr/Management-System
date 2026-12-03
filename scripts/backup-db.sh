#!/bin/sh
# Backup harian pg_dump -Fc. Retensi 30 hari. Role backup.
# Jalankan di host: docker compose --profile tools run --rm backup sh scripts/backup-db.sh
# atau pada service backup: sh /scripts/backup-db.sh (mount ./scripts:/scripts:ro).
set -eu

BACKUP_DIR="${BACKUP_DIR:-/backups}"
STAMP="$(date +%F)"
OUT="${BACKUP_DIR}/projectplanner-${STAMP}.dump"

mkdir -p "$BACKUP_DIR"

pg_dump \
  --format=custom \
  --file="$OUT" \
  "${PGDATABASE:-db_data}" \
  --host="${PGHOST:-postgres_db}" \
  --port="${PGPORT:-5432}" \
  --username="${PGUSER:-projectplanner_backup}" \
  --no-password

echo "backup written: $OUT"

# Retensi 30 hari (hanya file produksi kita).
find "$BACKUP_DIR" -maxdepth 1 -type f -name 'projectplanner-*.dump' -mtime +30 -print -delete

# Verifikasi file ada & non-kosong.
test -s "$OUT"

echo "OK"
