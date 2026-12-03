# ERD.md — Entity Relationship Diagram

> Status: Draft
> Terakhir diperbarui: 2026-12-01
> Disetujui oleh: —

Diagram final. Detail kolom, tipe, index, dan constraint ada di `DATABASE.md` — dokumen ini tidak mengulanginya.

## 1. Diagram

```mermaid
erDiagram
    USERS ||--o{ USER_REFRESH_TOKENS : owns
    USERS ||--o{ PROJECTS : owns
    USERS ||--o{ PROJECT_MEMBERS : participates
    PROJECTS ||--|{ PROJECT_MEMBERS : contains
    USERS ||--o{ TEAM_MEMBERS : joins
    TEAMS ||--|{ TEAM_MEMBERS : contains
    PROJECTS ||--o{ TASKS : contains
    USERS ||--o{ TASKS : assigned_to
    USERS ||--o{ TASKS : created_by
    TASKS ||--o{ TASK_COMMENTS : has
    USERS ||--o{ TASK_COMMENTS : writes
    TASKS ||--o{ TASK_ATTACHMENTS : contains
    USERS ||--o{ TASK_ATTACHMENTS : uploads
    PROJECTS ||--o{ PROJECT_ACTIVITIES : records
    USERS ||--o{ PROJECT_ACTIVITIES : performs
    USERS ||--o{ NOTIFICATIONS : receives
    PROJECTS o|--o{ NOTIFICATIONS : relates_to
    TASKS o|--o{ NOTIFICATIONS : relates_to
    USERS o|--o{ AUDIT_LOGS : acts

    USERS {
        uuid id PK "asp_net_users.id"
        string user_name
        string email
        string full_name
        boolean is_active
        timestamptz created_at
        timestamptz updated_at
    }

    USER_REFRESH_TOKENS {
        uuid id PK
        uuid user_id FK
        char token_hash
        timestamptz expires_at
        timestamptz created_at
        timestamptz revoked_at "nullable"
        string revoked_reason "nullable"
        char replaced_by_token_hash "nullable"
        string device_info "nullable"
        inet ip_address "nullable"
    }

    TEAMS {
        uuid id PK
        string name
        text description "nullable"
        timestamptz created_at
        timestamptz updated_at
        timestamptz archived_at "nullable"
    }

    TEAM_MEMBERS {
        uuid team_id PK,FK
        uuid user_id PK,FK
        string team_role
        timestamptz joined_at
    }

    PROJECTS {
        uuid id PK
        uuid owner_id FK
        string name
        text description "nullable"
        date start_date "nullable"
        date due_date "nullable"
        string status
        string priority
        timestamptz created_at
        timestamptz updated_at
        timestamptz archived_at "nullable"
    }

    PROJECT_MEMBERS {
        uuid project_id PK,FK
        uuid user_id PK,FK
        string project_role
        timestamptz joined_at
    }

    TASKS {
        uuid id PK
        uuid project_id FK
        uuid assigned_to FK "nullable"
        uuid created_by FK
        string title
        text description "nullable"
        string status
        string priority
        int sort_order
        date start_date "nullable"
        date due_date "nullable"
        timestamptz completed_at "nullable"
        timestamptz created_at
        timestamptz updated_at
        timestamptz archived_at "nullable"
    }

    TASK_COMMENTS {
        uuid id PK
        uuid task_id FK
        uuid user_id FK
        text content
        timestamptz created_at
        timestamptz updated_at
        timestamptz archived_at "nullable"
    }

    TASK_ATTACHMENTS {
        uuid id PK
        uuid task_id FK
        uuid uploaded_by FK
        string file_name
        string storage_key
        string content_type
        bigint file_size
        char sha256
        timestamptz created_at
    }

    PROJECT_ACTIVITIES {
        uuid id PK
        uuid project_id FK
        uuid user_id FK
        string activity_type
        string entity_type "nullable"
        uuid entity_id "nullable"
        jsonb metadata "nullable"
        string description "nullable"
        timestamptz created_at
    }

    NOTIFICATIONS {
        uuid id PK
        uuid user_id FK
        uuid project_id FK "nullable"
        uuid task_id FK "nullable"
        string type
        string title
        text message
        string target_url "nullable"
        timestamptz created_at
        timestamptz read_at "nullable"
    }

    AUDIT_LOGS {
        uuid id PK
        uuid actor_user_id FK "nullable"
        string actor_identifier "nullable"
        string action
        string entity_type "nullable"
        uuid entity_id "nullable"
        string outcome
        inet ip_address "nullable"
        string user_agent "nullable"
        jsonb metadata "nullable"
        timestamptz created_at
    }
```

## 2. Catatan kardinalitas

| Relasi | Arti |
|---|---|
| `PROJECTS ||--|{ PROJECT_MEMBERS` | Setiap proyek wajib punya minimal satu anggota (owner sebagai Manager) |
| `USERS ||--o{ PROJECT_MEMBERS` | Satu user boleh menjadi anggota banyak proyek dengan role berbeda |
| `PROJECTS ||--o{ TASKS` | Task selalu milik satu proyek |
| `USERS ||--o{ TASKS` (`assigned_to`) | Assignee boleh kosong; bila terisi wajib anggota proyek (FK komposit) |
| `TASKS ||--o{ TASK_COMMENTS`, `TASK_ATTACHMENTS` | Menempel pada task, ikut cascade bila task dihapus fisik oleh administrator |
| `PROJECTS o|--o{ NOTIFICATIONS`, `TASKS o|--o{ NOTIFICATIONS` | Notifikasi sistem umum boleh tanpa proyek/task |
| `USERS o|--o{ AUDIT_LOGS` | Login gagal tidak punya user, hanya `actor_identifier` |

## 3. Tabel Identity yang tidak digambar

`asp_net_roles`, `asp_net_user_roles`, `asp_net_user_claims`, `asp_net_role_claims`, `asp_net_user_logins`, `asp_net_user_tokens` dikelola ASP.NET Core Identity. `USERS` di atas adalah `asp_net_users`.

## 4. Eksplisit tidak ada

| Tabel | Alasan |
|---|---|
| `organizations` | Single Organization |
| `calendars` / `events` | Planner memakai tanggal proyek dan task |
| `permissions` | Permission disimpan di `asp_net_role_claims` |
| `project_progress` | Progress dihitung dari task |
| `subtasks` / `task_subtasks` | Ditunda; nanti cukup `parent_task_id` nullable |
