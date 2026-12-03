-- Attachment metadata vs file symmetry (read-only report; no deletion).
-- `storage_key` (storage path) + `file_name`. File symmetry vs storage checked by script.
SELECT
    a.id,
    a.storage_key,
    a.file_name,
    a.file_size,
    a.task_id,
    a.uploaded_by,
    'check_storage_key_on_filesystem' AS note
FROM task_attachments a
ORDER BY a.created_at DESC;
