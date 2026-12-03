# DATABASE.md — Struktur Database ProjectPlanner

> Status: Draft
> Terakhir diperbarui: 2026-12-01
> Disetujui oleh: —

Dokumen ini adalah **satu-satunya sumber detail skema**. `ERD.md` hanya memuat diagram dan kardinalitas.

## 1. Konvensi

| Konvensi | Nilai |
|---|---|
| Nama tabel & kolom di PostgreSQL | `snake_case` (dipetakan oleh `EFCore.NamingConventions`) |
| Nama tipe & properti di C# | `PascalCase` |
| Primary key | `uuid`, dibuat aplikasi dengan `Guid.CreateVersion7()` |
| Waktu | `timestamptz`, selalu UTC |
| Tanggal (tanpa jam) | `date` |
| Enum | `varchar` + `CHECK` berisi daftar nilai yang sama dengan enum C# |
| Soft delete | Kolom `archived_at` (nullable); global query filter |
| Nama FK | `fk_<tabel>_<kolom>` |
| Nama index | `ix_<tabel>_<kolom>` / `ux_` untuk unique |
| Nama constraint | `ck_<tabel>_<aturan>` |

Entity C# `ProjectTask` dipetakan ke tabel `tasks`. Jangan memberi nama entity `Task`.

Jumlah tabel: **18** — 7 tabel Identity + 11 tabel domain.

## 2. Tabel Identity

Dikelola `IdentityDbContext<ApplicationUser, ApplicationRole, Guid>`. Tidak dibuat manual.

`asp_net_users` ditambah kolom profil:

| Kolom | Tipe | Null | Keterangan |
|---|---|---|---|
| `full_name` | `varchar(200)` | tidak | Nama tampilan |
| `is_active` | `boolean` | tidak, default `true` | `false` = tidak bisa login dan token dicabut |
| `created_at` | `timestamptz` | tidak, default `now()` | |
| `updated_at` | `timestamptz` | tidak | |

`PasswordHash` disimpan oleh Identity. Tidak ada kolom password sendiri.

Tabel lain: `asp_net_roles`, `asp_net_user_roles`, `asp_net_user_claims`, `asp_net_role_claims`, `asp_net_user_logins`, `asp_net_user_tokens`.

Permission disimpan sebagai claim di `asp_net_role_claims` (lihat `AUTHORIZATION.md`).

## 3. `user_refresh_tokens`

| Kolom | Tipe | Null | Keterangan |
|---|---|---|---|
| `id` | `uuid` | tidak | PK |
| `user_id` | `uuid` | tidak | FK `asp_net_users` |
| `token_hash` | `char(64)` | tidak | SHA-256 dari token; token mentah tidak pernah disimpan |
| `expires_at` | `timestamptz` | tidak | |
| `created_at` | `timestamptz` | tidak | |
| `revoked_at` | `timestamptz` | ya | Terisi saat logout, rotasi, atau reuse terdeteksi |
| `revoked_reason` | `varchar(40)` | ya | `Logout`, `Rotated`, `ReuseDetected`, `UserDeactivated` |
| `replaced_by_token_hash` | `char(64)` | ya | Membentuk rantai token |
| `device_info` | `varchar(256)` | ya | Untuk daftar sesi |
| `ip_address` | `inet` | ya | |

Index: `ux_user_refresh_tokens_token_hash` (unique), `ix_user_refresh_tokens_user_id_expires_at`.

## 4. `teams` dan `team_members`

### `teams`

| Kolom | Tipe | Null | Keterangan |
|---|---|---|---|
| `id` | `uuid` | tidak | PK |
| `name` | `varchar(100)` | tidak | |
| `description` | `text` | ya | |
| `created_at` | `timestamptz` | tidak | |
| `updated_at` | `timestamptz` | tidak | |
| `archived_at` | `timestamptz` | ya | |

Unique: `ux_teams_name` pada `lower(name)` dengan filter `archived_at IS NULL`.

### `team_members`

| Kolom | Tipe | Null | Keterangan |
|---|---|---|---|
| `team_id` | `uuid` | tidak | PK, FK `teams` |
| `user_id` | `uuid` | tidak | PK, FK `asp_net_users` |
| `team_role` | `varchar(20)` | tidak | `Lead`, `Member` |
| `joined_at` | `timestamptz` | tidak | |

PK komposit `(team_id, user_id)`. Index: `ix_team_members_user_id`.

Keanggotaan tim **tidak** memberi akses proyek. Akses hanya lewat `project_members`.

## 5. `projects`

| Kolom | Tipe | Null | Keterangan |
|---|---|---|---|
| `id` | `uuid` | tidak | PK |
| `name` | `varchar(200)` | tidak | |
| `description` | `text` | ya | |
| `owner_id` | `uuid` | tidak | FK `asp_net_users`, `ON DELETE RESTRICT` |
| `start_date` | `date` | ya | |
| `due_date` | `date` | ya | |
| `status` | `varchar(20)` | tidak | `Planning`, `Active`, `OnHold`, `Completed`, `Cancelled` |
| `priority` | `varchar(20)` | tidak | `Low`, `Medium`, `High`, `Critical` |
| `created_at` | `timestamptz` | tidak | |
| `updated_at` | `timestamptz` | tidak | |
| `archived_at` | `timestamptz` | ya | |

Constraint:
- `ck_projects_name_not_blank`: `length(btrim(name)) > 0`
- `ck_projects_date_range`: `due_date IS NULL OR start_date IS NULL OR due_date >= start_date`
- `ck_projects_status`, `ck_projects_priority`

Index: `ix_projects_owner_id`, `ix_projects_status`, `ix_projects_due_date`, `ix_projects_active` pada `(status, due_date)` dengan filter `archived_at IS NULL`.

## 6. `project_members`

| Kolom | Tipe | Null | Keterangan |
|---|---|---|---|
| `project_id` | `uuid` | tidak | PK, FK `projects` |
| `user_id` | `uuid` | tidak | PK, FK `asp_net_users` |
| `project_role` | `varchar(20)` | tidak | `Manager`, `Member` |
| `joined_at` | `timestamptz` | tidak | |

PK komposit `(project_id, user_id)`. Index: `ix_project_members_user_id`.

Invarian: setiap proyek memiliki minimal satu `Manager`, dan `owner_id` selalu memiliki baris `Manager`. Ditegakkan di Application layer dalam transaksi yang sama.

## 7. `tasks`

| Kolom | Tipe | Null | Keterangan |
|---|---|---|---|
| `id` | `uuid` | tidak | PK |
| `project_id` | `uuid` | tidak | FK `projects`, `ON DELETE RESTRICT` |
| `assigned_to` | `uuid` | ya | FK `asp_net_users` |
| `created_by` | `uuid` | tidak | FK `asp_net_users` |
| `title` | `varchar(200)` | tidak | |
| `description` | `text` | ya | |
| `status` | `varchar(20)` | tidak | `ToDo`, `InProgress`, `Review`, `Completed`, `Cancelled` |
| `priority` | `varchar(20)` | tidak | `Low`, `Medium`, `High`, `Critical` |
| `sort_order` | `integer` | tidak, default `0` | Urutan Kanban per status |
| `start_date` | `date` | ya | |
| `due_date` | `date` | ya | |
| `completed_at` | `timestamptz` | ya | |
| `created_at` | `timestamptz` | tidak | |
| `updated_at` | `timestamptz` | tidak | |
| `archived_at` | `timestamptz` | ya | |

Constraint:
- `ck_tasks_title_not_blank`
- `ck_tasks_date_range`
- `ck_tasks_completed_at`: `status <> 'Completed' OR completed_at IS NOT NULL`
- `ck_tasks_status`, `ck_tasks_priority`

Foreign key komposit: `(project_id, assigned_to)` → `project_members (project_id, user_id)`, `ON DELETE RESTRICT`. PostgreSQL memakai `MATCH SIMPLE`, sehingga baris dengan `assigned_to IS NULL` tidak diperiksa — task tanpa penanggung jawab tetap valid.

`project_id` **immutable**: memindahkan task antar proyek merusak FK assignee dan ditolak di Application layer.

Index:
| Index | Filter | Kegunaan |
|---|---|---|
| `ix_tasks_project_status_sort` pada `(project_id, status, sort_order)` | `archived_at IS NULL` | Kanban & daftar task proyek |
| `ix_tasks_project_assigned` pada `(project_id, assigned_to)` | tanpa filter | Pendukung FK komposit; harus melihat task terarsip |
| `ix_tasks_assigned_status` pada `(assigned_to, status)` | `archived_at IS NULL` | Halaman "tugas saya" |
| `ix_tasks_due_date` pada `(due_date)` | `archived_at IS NULL` | Planner, Calendar, laporan terlambat |

## 8. `task_comments`

| Kolom | Tipe | Null | Keterangan |
|---|---|---|---|
| `id` | `uuid` | tidak | PK |
| `task_id` | `uuid` | tidak | FK `tasks`, `ON DELETE CASCADE` |
| `user_id` | `uuid` | tidak | FK `asp_net_users` |
| `content` | `text` | tidak | |
| `created_at` | `timestamptz` | tidak | |
| `updated_at` | `timestamptz` | tidak | |
| `archived_at` | `timestamptz` | ya | |

Constraint: `ck_task_comments_content_not_blank`.
Index: `ix_task_comments_task_id_created_at`.

Komentar dirender sebagai teks biasa (tanpa HTML) untuk mencegah XSS.

## 9. `task_attachments`

| Kolom | Tipe | Null | Keterangan |
|---|---|---|---|
| `id` | `uuid` | tidak | PK |
| `task_id` | `uuid` | tidak | FK `tasks`, `ON DELETE CASCADE` |
| `uploaded_by` | `uuid` | tidak | FK `asp_net_users` |
| `file_name` | `varchar(255)` | tidak | Nama asli, hanya untuk ditampilkan |
| `storage_key` | `varchar(200)` | tidak | UUID, unik; tidak memakai nama asli |
| `content_type` | `varchar(150)` | tidak | Hasil deteksi, bukan dari klien |
| `file_size` | `bigint` | tidak | |
| `sha256` | `char(64)` | tidak | Verifikasi integritas |
| `created_at` | `timestamptz` | tidak | |

Constraint: `ck_task_attachments_size`: `file_size > 0 AND file_size <= 26214400` (25 MB).
Index: `ux_task_attachments_storage_key` (unique), `ix_task_attachments_task_id`.

File fisik tidak disimpan di database.

## 10. `project_activities`

| Kolom | Tipe | Null | Keterangan |
|---|---|---|---|
| `id` | `uuid` | tidak | PK |
| `project_id` | `uuid` | tidak | FK `projects`, `ON DELETE RESTRICT` |
| `user_id` | `uuid` | tidak | FK `asp_net_users`, pelaku |
| `activity_type` | `varchar(60)` | tidak | `project.created`, `member.added`, `task.status.changed`, dst. |
| `entity_type` | `varchar(40)` | ya | `task`, `member`, `attachment` |
| `entity_id` | `uuid` | ya | Id entity terkait |
| `metadata` | `jsonb` | ya | Perubahan terstruktur, mis. `{"from":"ToDo","to":"InProgress"}` |
| `description` | `varchar(500)` | ya | Ringkasan untuk ditampilkan |
| `created_at` | `timestamptz` | tidak | |

Index: `ix_project_activities_project_id_created_at` pada `(project_id, created_at DESC)`.

**Append-only.** Trigger `trg_project_activities_append_only` menolak `UPDATE` dan `DELETE`, dan role aplikasi tidak diberi hak `UPDATE`/`DELETE` pada tabel ini.

`entity_id` bukan FK karena polimorfik; integritas dijaga di Application layer.

## 11. `notifications`

| Kolom | Tipe | Null | Keterangan |
|---|---|---|---|
| `id` | `uuid` | tidak | PK |
| `user_id` | `uuid` | tidak | FK `asp_net_users`, penerima |
| `project_id` | `uuid` | ya | FK `projects`, `ON DELETE SET NULL` |
| `task_id` | `uuid` | ya | FK `tasks`, `ON DELETE SET NULL` |
| `type` | `varchar(60)` | tidak | `task.assigned`, `comment.created`, dst. |
| `title` | `varchar(200)` | tidak | |
| `message` | `text` | tidak | |
| `target_url` | `varchar(500)` | ya | Tujuan saat diklik |
| `created_at` | `timestamptz` | tidak | |
| `read_at` | `timestamptz` | ya | `NULL` = belum dibaca |

Constraint: `ck_notifications_title_not_blank`, `ck_notifications_read_at`.
Index:
- `ix_notifications_user_created` pada `(user_id, created_at DESC)`
- `ix_notifications_unread` pada `(user_id, created_at DESC)` dengan filter `read_at IS NULL`

Tidak ada kolom `is_read`; status baca diturunkan dari `read_at`.

Retensi: sudah dibaca 90 hari, belum dibaca 180 hari.

## 12. `audit_logs`

| Kolom | Tipe | Null | Keterangan |
|---|---|---|---|
| `id` | `uuid` | tidak | PK |
| `actor_user_id` | `uuid` | ya | Null untuk login gagal/anonim |
| `actor_identifier` | `varchar(256)` | ya | Email yang dicoba; PII, hanya Administrator |
| `action` | `varchar(100)` | tidak | `auth.login.succeeded`, `user.role.changed`, dst. |
| `entity_type` | `varchar(40)` | ya | |
| `entity_id` | `uuid` | ya | |
| `outcome` | `varchar(10)` | tidak | `Success`, `Failure` |
| `ip_address` | `inet` | ya | |
| `user_agent` | `varchar(512)` | ya | |
| `metadata` | `jsonb` | ya | Tanpa password/token |
| `created_at` | `timestamptz` | tidak | |

Index: `ix_audit_logs_created_at` pada `(created_at DESC)`, `ix_audit_logs_actor_created` pada `(actor_user_id, created_at DESC)`, `ix_audit_logs_action_created` pada `(action, created_at DESC)`.

**Append-only**, hanya dibaca Administrator. Retensi 365 hari.

## 13. Kebijakan integritas dan penghapusan

| Entitas | Penghapusan |
|---|---|
| Proyek | Arsip saja. Tidak ada endpoint hard delete |
| User | Tidak pernah dihapus fisik; `is_active = false` |
| Task | "Hapus" = arsip. Hard delete hanya lewat runbook administrator |
| Komentar | Arsip |
| Attachment | Hapus file storage → hapus metadata. File yatim dibersihkan script |
| Activity & audit | Tidak dapat dihapus lewat aplikasi |
| Notification | Dibersihkan script retensi |

| Relasi | `ON DELETE` |
|---|---|
| `tasks.project_id` → `projects` | `RESTRICT` |
| `tasks.assigned_to` → `asp_net_users` | `RESTRICT` |
| `tasks (project_id, assigned_to)` → `project_members` | `RESTRICT` |
| `task_comments.task_id` → `tasks` | `CASCADE` |
| `task_attachments.task_id` → `tasks` | `CASCADE` |
| `team_members.team_id` → `teams` | `CASCADE` |
| `notifications.project_id` / `task_id` | `SET NULL` |
| Semua FK ke `asp_net_users` | `RESTRICT` |

## 14. Perhitungan turunan

### Progress proyek

```
Eligible  = tasks WHERE archived_at IS NULL AND status <> 'Cancelled'
Completed = tasks WHERE archived_at IS NULL AND status = 'Completed'
Progress  = Eligible = 0 ? 0 : round(Completed / Eligible * 100, 2)
```

Tidak disimpan sebagai kolom. Kasus tepi wajib diuji: proyek tanpa task → 0%, semua task `Cancelled` → 0%, task terarsip keluar dari pembilang dan penyebut.

Untuk daftar proyek di dashboard, progress dihitung dengan satu query `GROUP BY project_id`, bukan N+1 per kartu.

## 15. Migration

- Migration pertama bernama `InitialCreate` dan memuat seluruh 18 tabel (database belum berisi data).
- Setelah Fase 02 selesai, perubahan skema wajib migration incremental.
- Migration lama yang sudah diterapkan di environment bersama tidak boleh diubah.
- Migration dijalankan oleh role `projectplanner_migrator`, bukan role aplikasi.
- Seed hanya untuk data referensi (role, permission). Akun administrator dibuat lewat CLI, bukan seed dengan password default.

### Catatan implementasi migration awal

| Hal | Implementasi |
|---|---|
| Nama tabel Identity | Ditulis eksplisit `asp_net_users`, `asp_net_roles`, `asp_net_user_roles`, `asp_net_user_claims`, `asp_net_role_claims`, `asp_net_user_logins`, `asp_net_user_tokens` karena Identity menetapkan nama tabel sendiri |
| Konkurensi optimistis | Shadow property `xmin` dengan `IsRowVersion()`, dipetakan ke kolom sistem PostgreSQL; tidak dibuat sebagai kolom biasa |
| Unique nama tim | `ux_teams_name` pada `lower(name)` dengan filter `archived_at IS NULL`, dibuat lewat SQL migration karena bukan index expression yang didukung konfigurasi EF biasa |
| Append-only | Function `projectplanner_prevent_append_only_change()` + trigger `trg_project_activities_append_only` dan `trg_audit_logs_append_only` |
| Hak role | Pencabutan `UPDATE`/`DELETE` untuk role aplikasi dilakukan saat provisioning database, bukan di migration (role bersifat environment-specific) |

`xmin` hanya dipakai pada tabel yang dapat berubah. `project_activities` dan `audit_logs` tidak memakai konkurensi optimistis karena append-only.
