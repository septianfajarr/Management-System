# API.md — Kontrak API

> Status: Draft
> Terakhir diperbarui: 2026-12-02
> Disetujui oleh: —

Base path: `/api`. Format: JSON, properti `camelCase`. Tanggal/waktu: ISO 8601 UTC.

## 1. Format response

### Sukses

```json
{
  "success": true,
  "code": "project.created",
  "message": "Project berhasil dibuat",
  "data": { "id": "0198...", "name": "Internal IT Development" }
}
```

- `code` dipakai program; `message` untuk manusia.
- `success: false` dengan HTTP 2xx dilarang.
- `204 No Content` tidak memakai envelope.

### Error

RFC 9457 `ProblemDetails`:

```json
{
  "type": "https://projectplanner.local/errors/validation.failed",
  "title": "Data yang dikirim tidak valid.",
  "status": 400,
  "detail": "Data yang dikirim tidak valid.",
  "instance": "/api",
  "code": "validation.failed",
  "errors": { "name": ["Nama proyek wajib diisi"] }
}
```

Stack trace tidak pernah dikirim ke klien. Header `Authorization` tidak pernah dicatat di log.

## 2. Pagination, filter, sorting

Request: `?page=1&pageSize=20&sort=dueDate:asc&search=...`

- `page` default 1, `pageSize` default 20, maksimum 100.
- `sort` hanya menerima kolom whitelist per endpoint; nilai lain → 400.

Response `data`:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 20,
  "totalCount": 0,
  "totalPages": 0
}
```

| Endpoint | Whitelist `sort` |
|---|---|
| `/api/users` | `userName`, `email`, `fullName`, `createdAt` |
| `/api/projects` | `name`, `status`, `priority`, `startDate`, `dueDate`, `createdAt` |
| `/api/tasks` | `title`, `status`, `priority`, `dueDate`, `sortOrder`, `createdAt` |
| `/api/teams` | `name`, `createdAt` |
| `/api/notifications` | `createdAt` |
| `/api/reports/tasks` | `dueDate`, `priority`, `status` |

Filter utama:

| Endpoint | Filter |
|---|---|
| `/api/projects` | `status`, `priority`, `ownerId`, `memberId`, `includeArchived` |
| `/api/tasks` | `projectId`, `status`, `priority`, `assignedTo`, `assignedToMe`, `dueFrom`, `dueTo`, `search`, `includeArchived` |
| `/api/users` | `isActive`, `role`, `search` |
| `/api/teams` | `search`, `includeArchived` |
| `/api/notifications` | `unreadOnly` |
| `/api/planner/events` | `from`, `to` (wajib) |

## 3. Status code

| Code | Penggunaan |
|---|---|
| 200 | Berhasil |
| 201 | Resource dibuat, disertai header `Location` |
| 204 | Berhasil tanpa isi (hapus, arsip) |
| 400 | Validasi atau parameter salah |
| 401 | Tidak terautentikasi / token kedaluwarsa |
| 403 | Terautentikasi tetapi tidak berhak |
| 404 | Tidak ada **atau** berada di luar jangkauan (IDOR) |
| 409 | Konflik: duplikat, versi usang, pelanggaran invarian |
| 413 | File melebihi batas |
| 415 | Tipe file ditolak |
| 429 | Rate limit, disertai `Retry-After` |

403 memakai `code` `auth.forbidden`. 404 untuk resource proyek yang tidak boleh diakses memakai `project.not_found` agar keberadaan data tidak bocor. Body error selalu ProblemDetails tanpa stack trace.

## 4. Endpoint

### Auth

| Method | Path | Akses |
|---|---|---|
| POST | `/api/auth/login` | Anonim, rate limited |
| GET | `/api/auth/antiforgery` | Anonim; menerbitkan request token CSRF |
| POST | `/api/auth/refresh` | Cookie refresh + header `X-CSRF-TOKEN` |
| POST | `/api/auth/logout` | Cookie refresh + header `X-CSRF-TOKEN` (tanpa access token) |
| GET | `/api/auth/me` | Terautentikasi |
| POST | `/api/auth/change-password` | Terautentikasi |

### Users

| Method | Path | Akses |
|---|---|---|
| GET | `/api/users` | `CanManageUsers` |
| POST | `/api/users` | `CanManageUsers` |
| GET | `/api/users/{id}` | `CanManageUsers` |
| PUT | `/api/users/{id}` | `CanManageUsers` |
| POST | `/api/users/{id}/activate` | `CanManageUsers` |
| POST | `/api/users/{id}/deactivate` | `CanManageUsers` |
| PUT | `/api/users/{id}/roles` | `CanManageRoles` |

### Roles

| Method | Path | Akses |
|---|---|---|
| GET | `/api/roles` | `CanManageRoles` |
| GET | `/api/permissions` | `CanManageRoles` |

### Projects

| Method | Path | Akses |
|---|---|---|
| GET | `/api/projects` | Login; difilter ke proyek yang boleh diakses |
| POST | `/api/projects` | `project.create` |
| GET | `/api/projects/{id}` | `CanViewProject` |
| PUT | `/api/projects/{id}` | `CanManageProject` |
| POST | `/api/projects/{id}/archive` | `CanManageProject` |
| POST | `/api/projects/{id}/restore` | `CanManageProject` |
| GET | `/api/projects/{id}/members` | `CanViewProject` |
| POST | `/api/projects/{id}/members` | `CanManageProjectMembers` (`ProjectRole` `Manager`/`Member`, user harus aktif; `409 project_member.already_member`) |
| PUT | `/api/projects/{id}/members/{userId}` | `CanManageProjectMembers` (`409 project_member.owner_manager`, `409 project_member.last_manager`, `404 project_member.not_member`) |
| DELETE | `/api/projects/{id}/members/{userId}` | `CanManageProjectMembers` (`409 project_member.owner_cannot_remove`, `409 project_member.last_manager`, `204`; task assigned di-unassign) |
| GET | `/api/projects/{id}/activities` | `CanViewProject` |

### Tasks

| Method | Path | Akses |
|---|---|---|
| GET | `/api/tasks` | `CanViewTask`; login; difilter ke proyek yang boleh diakses (`projectId`, `status`, `assignedTo`, `page`, `pageSize`, `includeArchived`) |
| POST | `/api/tasks` | `CanCreateTask` (anggota proyek) |
| GET | `/api/tasks/{id}` | `CanViewTask` |
| PUT | `/api/tasks/{id}` | `CanUpdateTask` (Manager/Admin; Member hanya task yang ia kerjakan; `assignedTo` change membutuhkan `CanAssignTask` Manager/Admin) |
| PATCH | `/api/tasks/{id}/status` | `CanUpdateTask` |
| PATCH | `/api/tasks/{id}/move` | `CanUpdateTask` (status + `sortOrder` sekaligus; optimistic concurrency `xmin` → `409` `task.concurrency.conflict`) |
| POST | `/api/tasks/{id}/archive` | `CanDeleteTask` (Manager/Admin) |
| POST | `/api/tasks/{id}/restore` | `CanDeleteTask` (Manager/Admin) |

**Envelope** sama dengan proyek: `{ success, code, message, data }`. `POST /api/tasks` `201` (`task.created`); update `200` (`task.updated`/`task.status.updated`/`task.moved`); archive/restore `204`. `GET /api/tasks` `PagedResponse<TaskResponse>` (`task.list`); detail `task.fetched`. **Status** `ToDo|InProgress|Review|Completed|Cancelled`; **priority** `Low|Medium|High|Critical`; `dueDate ≥ startDate`. `status` `Completed` set `completedAt`, keluar dari Completed membersihkannya (`ck_tasks_completed_at`). `assignedTo` **wajib anggota proyek** → `400` `task.assignee.not_member`. Task arsip `404`/`task.not_found` di query normal; restore `IgnoreQueryFilters`. Error `400 validation.failed`, `403 auth.forbidden`/`task.role.insufficient`, `404 task.not_found`, `409 task.concurrency.conflict`.

Contoh create:

```http
POST /api/tasks
Authorization: Bearer eyJ...

{ "projectId": "0198...", "title": "Kerjakan login", "description": "...", "assignedTo": "0198...", "priority": "High", "startDate": "2026-12-01", "dueDate": "2026-12-05" }
```

```json
{ "success": true, "code": "task.created", "message": "Task berhasil dibuat", "data": { "id": "0198...", "projectId": "0198...", "title": "Kerjakan login", "description": "...", "status": "ToDo", "priority": "High", "sortOrder": 0, "startDate": "2026-12-01", "dueDate": "2026-12-05", "completedAt": null, "assignedTo": "0198...", "createdBy": "0198...", "createdAt": "...", "updatedAt": "...", "archivedAt": null } }
```

### Comments

| Method | Path | Akses |
|---|---|---|
| GET | `/api/tasks/{id}/comments` | `CanViewTask` |
| POST | `/api/tasks/{id}/comments` | `CanCommentTask` |
| PUT | `/api/comments/{id}` | Penulis atau Manager |
| DELETE | `/api/comments/{id}` | Penulis atau Manager |

### Attachments

| Method | Path | Akses |
|---|---|---|
| GET | `/api/tasks/{id}/attachments` | `CanViewTask` |
| POST | `/api/tasks/{id}/attachments` | `CanCommentTask` (anggota proyek) |
| GET | `/api/attachments/{id}/download` | `CanViewTask` |
| DELETE | `/api/attachments/{id}` | `CanManageAttachment` |

### Teams

| Method | Path | Akses |
|---|---|---|
| GET | `/api/teams` | Terautentikasi |
| POST | `/api/teams` | `team.manage` (nama wajib; `409 team.name.conflict`) |
| GET | `/api/teams/{id}` | Terautentikasi |
| PUT | `/api/teams/{id}` | `team.manage` |
| POST | `/api/teams/{id}/archive` | `team.manage` (`204`; proyek memakai proyek sendiri) |
| GET | `/api/teams/{id}/members` | Terautentikasi |
| POST | `/api/teams/{id}/members` | `team.manage` (`TeamRole` `Lead`/`Member`; `409 team_member.already_member`, `404 user.not_found`) |
| DELETE | `/api/teams/{id}/members/{userId}` | `team.manage` (`204`, `404 team_member.not_member`) |

### Planner, Reports, Dashboard

| Method | Path | Akses |
|---|---|---|
| GET | `/api/planner/events` | Login; difilter ke proyek yang boleh diakses; `from`, `to` (wajib, `from <= to`, `YYYY-MM-DD`); `projectId` opsional. **Fase 08** |
| GET | `/api/reports/projects` | `[Authorize]`; `report.view` + filter proyek akses di service (`CanViewReports` memerlukan `projectId` route; endpoint list tidak punya id) |
| GET | `/api/reports/tasks` | `[Authorize]`; `report.view` + filter proyek akses di service |
| GET | `/api/dashboard` | Login; data difilter |

### Notifications

| Method | Path | Akses |
|---|---|---|
| GET | `/api/notifications` | Pemilik |
| PATCH | `/api/notifications/{id}/read` | Pemilik |
| POST | `/api/notifications/read-all` | Pemilik |

## 5. Contoh

### Login

```http
POST /api/auth/login
Content-Type: application/json

{ "userId": "anggota1", "password": "••••••••" }
```

`userId` adalah unique identifier login (wajib, pola `^[A-Za-z0-9][A-Za-z0-9._-]+$`). `email` bersifat opsional dan hanya dipakai sebagai alternatif bila `userId` kosong. Response-nya sama seperti sebelumnya; `user.email` pada response tetap dikembalikan dari data user.

```json
// 200 OK
{
  "success": true,
  "code": "auth.login",
  "message": "Login berhasil",
  "data": {
    "accessToken": "eyJ...",
    "expiresAt": "2026-12-01T08:15:00Z",
    "antiforgeryToken": "CfDJ8...",
    "user": {
      "id": "0198...",
      "fullName": "Anggota 1",
      "email": "anggota1@example.com",
      "roles": ["Member"],
      "permissions": ["report.view"]
    }
  }
}
```

Refresh token dikirim sebagai cookie `HttpOnly` (path `/api/auth`), tidak muncul di body. `antiforgeryToken` disimpan klien **di memori** dan dikirim pada header `X-CSRF-TOKEN` untuk `POST /api/auth/refresh` dan `POST /api/auth/logout`.

### Token antiforgery

```http
GET /api/auth/antiforgery
```

```json
// 200 OK
{
  "success": true,
  "code": "auth.antiforgery",
  "message": "Token antiforgery diterbitkan",
  "data": { "requestToken": "CfDJ8..." }
}
```

Endpoint ini juga dipakai saat aplikasi dimuat untuk memulihkan sesi dari cookie refresh. Login dan refresh selalu mengembalikan `antiforgeryToken` baru; klien wajib mengganti token lamanya.

### Logout

```http
POST /api/auth/logout
X-CSRF-TOKEN: CfDJ8...
Cookie: refreshToken=...
```

Logout tidak memerlukan access token: server mencabut refresh token dari cookie. Header `X-CSRF-TOKEN` wajib ada; tanpa itu respons `400` `validation.failed`.

### CORS

- Origin diambil dari konfigurasi `Cors:AllowedOrigins` (tanpa wildcard).
- Policy `Frontend` (default, tanpa credentials) untuk endpoint biasa.
- Policy `FrontendAuth` (`AllowCredentials`) hanya untuk `/api/auth/*` agar cookie refresh dapat dikirim.
- Header yang diizinkan mencakup `Authorization`, `Content-Type`, dan `X-CSRF-TOKEN`.
- Development: `http://localhost:5083` dan `https://localhost:7091`.

### Data user saat ini

```http
GET /api/auth/me
Authorization: Bearer eyJ...
```

```json
// 200 OK
{
  "success": true,
  "code": "auth.me",
  "message": "Data user berhasil diambil",
  "data": {
    "user": {
      "id": "0198...",
      "fullName": "Anggota 1",
      "email": "anggota1@example.com",
      "roles": ["Member"],
      "permissions": ["report.view"]
    }
  }
}
```

Role menentukan hak di luar proyek; capability di dalam proyek dikirim pada detail proyek (Fase 06).

### Membuat proyek

```http
POST /api/projects
Authorization: Bearer eyJ...

{
  "name": "Internal IT Development",
  "description": "Pengembangan sistem internal",
  "startDate": "2026-12-01",
  "dueDate": "2027-03-31",
  "priority": "High"
}
```

```json
// 201 Created, Location: /api/projects/0198...
{
  "success": true,
  "code": "project.created",
  "message": "Project berhasil dibuat",
  "data": {
    "id": "0198...",
    "name": "Internal IT Development",
    "description": "Pengembangan sistem internal",
    "startDate": "2026-12-01",
    "dueDate": "2027-03-31",
    "status": "Planning",
    "priority": "High",
    "ownerId": "0198...",
    "ownerName": "Admin",
    "createdAt": "2026-12-02T00:00:00+00:00",
    "updatedAt": "2026-12-02T00:00:00+00:00",
    "archivedAt": null,
    "myProjectRole": "Manager",
    "capabilities": ["project.view", "project.edit", "project.archive", "member.manage", "task.create", "task.update", "task.assign", "task.archive", "comment.create", "comment.edit", "comment.delete", "attachment.upload", "attachment.delete", "report.view", "activity.view"]
  }
}
```

Pembuat proyek menjadi `Manager` di `project_members` dalam satu transaksi. `priority`: `Low|Medium|High|Critical` (default `Medium`); `status` proyek baru `Planning`. Payload tidak valid → `400` `validation.failed` (mis. `name` kosong, `dueDate < startDate`, `priority` tidak dikenal).

### Daftar proyek

```http
GET /api/projects?page=1&pageSize=20&status=&priority=&ownerId=&memberId=&includeArchived=&sort=
Authorization: Bearer eyJ...
```

```json
// 200 OK
{
  "success": true,
  "code": "project.list",
  "message": "Project berhasil diambil",
  "data": {
    "items": [ { "id": "0198...", "name": "Internal IT Development", "status": "Planning", "priority": "High", "description": null, "startDate": null, "dueDate": null, "ownerId": "0198...", "ownerName": "Admin", "createdAt": "...", "updatedAt": "...", "myProjectRole": "Manager", "capabilities": [] } ],
    "page": 1,
    "pageSize": 20,
    "totalCount": 1,
    "totalPages": 1
  }
}
```

Hanya proyek yang boleh diakses user (atau semua proyek untuk Administrator) yang dikembalikan. `page` ≥ 1; `1 ≤ pageSize ≤ 100` (default 20); keduanya salah → `400` `validation.failed`. `status` / `priority` match nama enum (case-insensitive). `ownerId` / `memberId` filter owner dan keanggotaan. `includeArchived=true` menyertakan proyek arsip (untuk Administrator; proyek arsip milik user biasa tetap tidak muncul). `sort` opsional (mis. `name`, `status`, `priority`, `startDate`, `dueDate`, `createdAt`); default `createdAt` menurun.

### Detail proyek

```http
GET /api/projects/0198...
Authorization: Bearer eyJ...
```

```json
// 200 OK
{ "success": true, "code": "project.fetched", "message": "Project berhasil diambil", "data": { "id": "0198...", "name": "...", "description": null, "startDate": null, "dueDate": null, "status": "Planning", "priority": "Medium", "ownerId": "0198...", "ownerName": "Admin", "createdAt": "...", "updatedAt": "...", "archivedAt": null, "myProjectRole": "Manager", "capabilities": [] } }
```

Detail menyertakan `myProjectRole` (`Manager`/`Member`/`Administrator`) dan `capabilities`. Proyek di luar jangkauan atau tidak ada → `404` `project.not_found`. Proyek arsip → `404` (`project.not_found`); pulihkan dulu sebelum membuka detailnya.

### Memperbarui proyek

```http
PUT /api/projects/0198...
Authorization: Bearer eyJ...

{
  "name": "Internal IT Development",
  "description": "Pengembangan sistem internal",
  "startDate": "2026-12-01",
  "dueDate": "2027-03-31",
  "priority": "High",
  "status": "Active"
}
```

```json
// 200 OK
{ "success": true, "code": "project.updated", "message": "Project berhasil diperbarui", "data": { "id": "0198...", "name": "Internal IT Development", "status": "Active", "priority": "High" } }
```

Update penuh (full update): `name` wajib; `description`, `startDate`, `dueDate` opsional (`null` membersihkan); `priority` opsional `Low|Medium|High|Critical` (`null` dipertahankan); `status` opsional `Planning|Active|OnHold|Completed|Cancelled` (`null` dipertahankan). Hanya Administrator / `Manager` proyek. Tidak valid → `400` `validation.failed`; tidak dijangkau → `404` `project.not_found`; kurang hak → `403` `auth.forbidden`.

### Mengarsipkan / memulihkan proyek

```http
POST /api/projects/0198.../archive
POST /api/projects/0198.../restore
Authorization: Bearer eyJ...
```

```http
// 204 No Content
```

Archive menyetel `archived_at`, restore membersihkannya; proyek arsip hilang dari query normal (global query filter) dan daftar default. Proyek arsip tidak bisa diedit/diarsipkan lagi → `404` `project.not_found`. Proyek tidak ada / di luar jangkauan → `404`; kurang hak → `403` `auth.forbidden`.

### Mengubah urutan/status Kanban

```http
PATCH /api/tasks/0198.../move
{ "status": "InProgress", "sortOrder": 3 }
```

Versi usang → `409` berisi data terbaru.

### Upload attachment

```http
POST /api/tasks/0198.../attachments
Content-Type: multipart/form-data; boundary=...

file=@spesifikasi.pdf
```

`413` bila > 25 MB, `415` bila tipe tidak termasuk allowlist.

## 6. Kode error

Pola: `<modul>.<entity>.<alasan>`

| Code | HTTP |
|---|---|
| `auth.credentials.invalid` | 401 |
| `auth.account.inactive` | 401 |
| `auth.token.expired` | 401 |
| `auth.refresh.reuse_detected` | 401 |
| `auth.forbidden` | 403 |
| `validation.failed` | 400 |
| `project.not_found` | 404 |
| `project.member.already_exists` | 409 |
| `project.member.has_tasks` | 409 |
| `project.owner.cannot_remove` | 409 |
| `task.assignee.not_member` | 409 |
| `task.project.immutable` | 409 |
| `task.version.conflict` | 409 |
| `attachment.too_large` | 413 |
| `attachment.type.not_allowed` | 415 |
| `rate_limit.exceeded` | 429 |

## 7. Rate limit

| Endpoint | Batas |
|---|---|
| Login | 5/menit per IP |
| Refresh | 10/menit per IP |
| Upload | 20/menit per user |
| Lainnya | 300/menit per user |

Respons 429 menyertakan `Retry-After` dalam detik.
