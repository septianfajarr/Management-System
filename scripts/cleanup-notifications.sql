-- Retensi notifikasi (docs/DEPLOYMENT.md §9).
-- read: 90 hari; unread: 180 hari. Jalankan via cron host + role migrator/backup.
BEGIN;

DELETE FROM notifications
WHERE read_at IS NOT NULL
  AND read_at < now() - interval '90 days';

DELETE FROM notifications
WHERE read_at IS NULL
  AND created_at < now() - interval '180 days';

COMMIT;
