# DEVELOPMENT.md — Aturan Pengembangan

> Status: Draft
> Terakhir diperbarui: 2026-12-02
> Disetujui oleh: Pengguna (Fase 02 dan Fase 03 disetujui; Tailwind CSS disetujui)

## 1. Prasyarat

| Kebutuhan | Versi |
|---|---|
| .NET SDK | 10.0.404 (`global.json` mengunci) |
| Node.js | 20+ |
| Docker + Compose | v2 (untuk deployment; integration test memakai PostgreSQL lokal) |
| PostgreSQL | 18 (lokal via Laragon; deployment tetap Docker) |
| dotnet-ef | 10.0.15, dipasang lewat `dotnet tool restore` |

### 1.1 Frontend (Tailwind CSS)

Tailwind v4 dibangun lewat CLI Node, bukan CDN:

```bash
cd src/frontend/ProjectPlanner.Client
npm install
npm run css:build   # build produksi (minify)
npm run css:watch   # saat mengembangkan UI
```

Hasil build disimpan di `wwwroot/css/app.css`, sehingga `dotnet build`/`dotnet run` tidak memerlukan Node. Jalankan `npm run css:build` setiap menambah atau mengubah class Tailwind di file `.razor`/`.cs`. `node_modules/` tidak masuk repositori.

Base URL API dibaca dari `wwwroot/appsettings.json` (`Api:BaseUrl`). Development memakai `http://localhost:5223` (API) dan `http://localhost:5083` (frontend); keduanya harus terdaftar di `Cors:AllowedOrigins` milik API.

## 2. Standar kode

| Aturan | Detail |
|---|---|
| Satu class, satu tanggung jawab | Satu tipe publik per file; nama file = nama tipe |
| Namespace | Mengikuti folder |
| I/O | `async`/`await`; dilarang `.Result`, `.Wait()`, `async void` |
| CancellationToken | Diteruskan controller → service → EF |
| DTO | Input/output memakai tipe dari `ProjectPlanner.Contracts` |
| Entity | Tidak pernah dikembalikan dari API |
| DI | Semua dependency lewat interface; tidak ada `new` untuk service |
| Validasi | FluentValidation di Application; controller tidak memvalidasi |
| Repository | Tanpa `IRepository<T>` generik; `IApplicationDbContext` untuk query |
| Pagination | Wajib pada semua endpoint list |
| Secret | Tidak ada di Git |
| Waktu | `TimeProvider`, bukan `DateTime.Now`; UTC |
| Query terarsip | `IgnoreQueryFilters()` hanya di kode admin/operasi, dengan komentar alasan |
| Test | Nama `Method_Scenario_Expected`; integration memakai PostgreSQL lokal |

Konfigurasi analyzer: `Nullable=enable`, `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`.

## 3. Penamaan

| Elemen | Contoh |
|---|---|
| Entity | `ProjectTask`, `ProjectMember` |
| Service Application | `ProjectService`, `TaskService` |
| Interface | `IProjectAccessService` |
| DTO request | `CreateProjectRequest` |
| DTO response | `ProjectResponse`, `ProjectSummaryResponse` |
| Policy | `CanManageProject` |
| Permission | `project.create` |
| Activity type | `task.status.changed` |
| Error code | `task.assignee.not_member` |

## 4. Validasi dan error

- Validasi request di Application lewat FluentValidation.
- Validasi tetap dijalankan meskipun frontend sudah memvalidasi.
- Exception domain dipetakan terpusat ke `ProblemDetails` oleh middleware.
- 400 untuk validasi, 403 untuk aksi terlarang di resource yang boleh dilihat, 404 untuk resource di luar jangkauan, 409 untuk konflik.

## 5. Testing

| Jenis | Isi | Alat |
|---|---|---|
| Unit test | Aturan domain, perhitungan (mis. progress), validator | xUnit |
| Integration test | Endpoint + database nyata, otorisasi per peran | xUnit + `WebApplicationFactory` + PostgreSQL lokal (fixture membuat/menghapus database sementara) |
| Architecture test | Arah dependency dan kemurnian `Contracts` | xUnit membaca `*.csproj` |
| Komponen UI | Fase 05 tidak memakai bUnit: architecture test melarang proyek test mereferensikan `Client`. Verifikasi lewat build + smoke manual | — |
| Manual | Alur end-to-end di browser | — |

Provider InMemory tidak dipakai untuk integration test karena perilakunya berbeda dari PostgreSQL (constraint, FK, tipe data).

Integration test memakai PostgreSQL lokal (mis. via Laragon) — bukan Testcontainers dan bukan InMemory. Fixture membuat database sementara, menjalankan migrasi, lalu menghapusnya, sehingga test tidak mengotori database development. Bila PostgreSQL lokal tidak dapat dihubungi, test dilarang; tidak ada jalur pengganti server ringan untuk keperluan ini.

Test wajib menyertai fase pembuatannya. Fase 11 adalah hardening, bukan pengujian pertama.

## 6. Git

- Branch: `main` (stabil), `feat/<modul>`, `fix/<ringkas>`.
- Commit kecil dan bermakna; jangan mencampur refactor dengan fitur.
- Migration ikut dalam commit fitur yang membutuhkannya.
- Jangan mengubah migration yang sudah diterapkan di environment bersama.

## 7. Menambah modul baru

1. Buat folder `Application/Features/<Nama>` (service + validator + mapping).
2. Tambah DTO di `Contracts`.
3. Tambah controller di `Api/Controllers`.
4. Tambah policy bila modul punya aturan akses baru.
5. Tulis integration test minimal: boleh, terlarang, tidak ditemukan.
6. Perbarui `API.md` dan `AUTHORIZATION.md` bila kontrak berubah.
7. Perbarui checklist fase.

## 8. Urutan implementasi resmi

| Fase | Pekerjaan | Hasil | Medium uji |
|---|---|---|---|
| 00 | Dokumentasi | 9 dokumen `Approved` | Review |
| 01 | Project Foundation | Solution build bersih | `dotnet build` + architecture test |
| 02 | Database Foundation | PostgreSQL dan migration berjalan | Integration + PostgreSQL |
| 03 | Authentication | Login, logout, token berfungsi | Integration API |
| 04 | Authorization | Role dan akses proyek teruji | Integration: 403/404 per peran |
| 05 | Frontend Foundation | Layout dan design system | Manual + bUnit |
| 06 | Project Management | CRUD proyek | Integration + UI |
| 07 | Task Management | CRUD dan Kanban | Integration + UI |
| 08 | Planner & Calendar | Kalender dari data aktual | Integration + UI |
| 09 | Team Management | Anggota dan pembagian kerja | Integration + UI |
| 10 | Reports & Notifications | Laporan dan notifikasi | Integration + UI |
| 11 | Testing & Optimization | Regression dan perbaikan | Seluruh test |
| 12 | Deployment | Berjalan di Ubuntu Docker | Smoke test server |

Urutan tidak diubah tanpa alasan teknis yang jelas dan persetujuan.

## 9. Kriteria kelulusan setiap fase

1. Kode berhasil di-build.
2. Fitur berhasil diuji (test otomatis + manual bila relevan).
3. Dokumentasi diperbarui.
4. Pengguna menyetujui untuk melanjutkan.

Pekerjaan tidak dianggap selesai hanya karena file sudah dibuat.

## 10. Checklist per fase

Setiap fase menutup checklist berikut di bagian akhir laporan:

- [ ] `dotnet build` tanpa warning
- [ ] `dotnet test` hijau
- [ ] Validasi backend ada dan teruji
- [ ] Otorisasi diuji untuk peran yang berhak dan tidak berhak
- [ ] State UI: loading, error, empty, success (bila menyentuh UI)
- [ ] Migration dibuat dan diterapkan (bila menyentuh skema)
- [ ] `API.md` / `AUTHORIZATION.md` / `DATABASE.md` diperbarui bila berubah
- [ ] Tidak ada secret di source
- [ ] Persetujuan pengguna diterima sebelum fase berikutnya

## 11. Perubahan dokumen

- Perubahan arsitektur, skema, atau hak akses wajib memperbarui dokumen lebih dulu.
- Dokumen berstatus `Draft` sampai disetujui, lalu `Approved`.
- Bila kode dan dokumen berbeda, dokumen dianggap benar sampai ada persetujuan perubahan.

## 12. Status implementasi

| Fase | Status | Catatan |
|---|---|---|
| 00 Dokumentasi | Menunggu persetujuan | 9 dokumen berstatus `Draft` |
| 01 Project Foundation | Selesai, menunggu persetujuan | Build bersih, 9 architecture test lulus |
| 02 Database Foundation | Selesai, disetujui | Build bersih; 18 tabel + migration + trigger + test PostgreSQL lulus (9 unit + 10 integration di PostgreSQL 18.2 Laragon) |
| 03 Authentication | Selesai, disetujui | Build bersih; 14 unit (5 JwtTokenService) + 16 integration (6 auth: login/invalid/me/refresh tanpa cookie/logout tanpa antiforgery/rate limit) lulus; endpoint /api/auth/login, /refresh, /logout, /me; JWT HS256 + refresh token rotasi + reuse detection; antiforgery double-submit; rate limit auth.login 5/min/IP, auth.refresh 10/min/IP |
| 04 Authorization | Selesai, disetujui | Build bersih; 29 unit (14 authorization) + 30 integration (7 auth, 10 otorisasi, 2 seeder, 9 skema DB, 1 health, 1 rate limit) lulus; role global + permission claim, `IProjectAccessService`, 8 policy, 403 `auth.forbidden` / 404 `project.not_found`, capability per role proyek |
| 05 Frontend Foundation | Selesai, menunggu persetujuan | Tailwind v4 + layout responsif (sidebar, header, auth layout) + halaman login; access token & token antiforgery di memori, auto-refresh 2 menit sebelum kedaluwarsa, pemulihan sesi via cookie + `/me`, route guard `returnUrl`, state loading/error/empty; CORS `Frontend`/`FrontendAuth`; logout berbasis cookie refresh. Build 0 warning/0 error; 29 unit + 38 integration lulus; smoke HTTP static (index/CSS/appsettings 200). bUnit ditunda karena architecture test melarang proyek test mereferensikan `Client`; smoke browser login via `create-admin` + login by unique id (`userId`) + UI bahasa Inggris telah dijalankan dan lolos; fase 05 menunggu persetujuan penutup |
| 06 Project Management | Selesai, menunggu persetujuan | Build bersih; **37 unit + 46 integration** lulus (8 unit validator baru + 8 integration CRUD proyek baru); backend `/api/projects` CRUD + archive/restore (`ProjectsController`, `IProjectService`/`ProjectService`, `CreateProjectRequestValidator`/`UpdateProjectRequestValidator`, `ProjectException`→`ProblemDetails` middleware, `project.not_found`, `validation.failed`, `CanViewProject`/`CanManageProject`/`CanCreateProject`, create→owner `Manager`, list terfilter ke proyek akses, `myProjectRole` + `capabilities`, `PagedResponse`, `ProjectAccessService` menghormati proyek arsip untuk restore); frontend halaman `/projects` + `ProjectService` + `ApiClient`, NavMenu; API.md diperbarui |
| 07 Task Management | Selesai, menunggu persetujuan | Build bersih; **46 unit + 56 integration** lulus; backend `/api/tasks` CRUD + `PATCH /api/tasks/{id}/status` + Kanban `PATCH /api/tasks/{id}/move` (status + sortOrder, `xmin` optimistic concurrency → `409 task.concurrency.conflict`) + archive/restore (`IgnoreQueryFilters`); `TasksController`, `ITaskService`/`TaskService`, `TaskException`, `TaskExceptionHandler`, `CreateTaskRequestValidator`/`UpdateTaskRequestValidator`/`UpdateTaskStatusRequestValidator`/`MoveTaskRequestValidator`, `TaskResponse`; `CanViewTask`/`CanCreateTask`/`CanUpdateTask`/`CanDeleteTask`; otorisasi service-level `ProjectAccessRules.CanEditTask/CanAssignTask/CanArchiveTask`; `task.not_found`, `task.assignee.not_member`, `task.role.insufficient`, `validation.failed`, `auth.forbidden`; `assigned_to` wajib anggota proyek; `ck_tasks_completed_at` ditegakkan; archived `404`; `ProjectAccessService` arsip + restore; API.md/AUTHORIZATION.md diperbarui |
| 08 Planner & Calendar | Selesai, menunggu persetujuan | Build bersih; **46 unit + 62 integration** lulus; `GET /api/planner/events` (login, filter proyek akses; `from`/`to` wajib `from <= to`, `projectId` opsional; `validation.failed`); `PlannerController`, `IPlannerService`/`PlannerService`, `PlannerEvent`; kalender **dari data aktual** (event `task` + `project`, tanggal start/due, non-archived, overlap `eventStart <= to && eventEnd >= from`, `startDate ?? dueDate` fallback, urut); **tidak ada tabel event baru**; admin vs member; API.md diperbarui |
| 09 Team Management | Selesai, menunggu persetujuan | Build bersih; **46 unit + 70 integration** lulus; **keanggotaan proyek** `GET/POST/PUT/DELETE /api/projects/{projectId}/members` (`CanViewProject`/`CanManageProjectMembers`, `ProjectMemberResponse`, `AddProjectMemberRequest`, `UpdateProjectMemberRoleRequest`, `ProjectRole Manager/Member`, user active, `project_member.already_member/not_member` `project.role.insufficient`, `user.not_found`); **invarian**: proyek selalu ≥1 Manager (`project_member.last_manager` 409), Owner selalu Manager + tidak dikeluarkan (`project_member.owner_manager`/`owner_cannot_remove` 409), **assigned task di-unassign** saat member keluar (FK komposit aman); **Teams** `GET/POST/PUT /api/teams`, `POST /api/teams/{id}/archive`, `GET /api/teams/{id}/members`, `POST .../members`, `DELETE .../members/{userId}` (`CanManageTeams` `team.manage`, `TeamRole Lead/Member`, `ux_teams_name` `team.name.conflict` 409, non-archived, `team.not_found`, `team_member.*`); `ProjectMemberService`, `TeamService`, `ProjectMembersController`, `TeamsController`, `TeamMemberExceptionHandler`, `AddInfrastructureTeams`; API.md diperbarui |
| 10 Reports & Notifications | Selesai, menunggu persetujuan | Build bersih; **46 unit + 76 integration** lulus; **Reports** `GET /api/reports/projects` + `GET /api/reports/tasks` (`[Authorize]`, filter proyek akses; `ProjectReport`/`TaskReport`: total/completed/open/overdue/progress, per-status; non-archived; admin/member; no `projectId`→`CanViewReports` policy mismatch diatasi service-level); **Notifications** `GET /api/notifications?unreadOnly`, `PATCH /api/notifications/{id}/read`, `POST /api/notifications/read-all` (`[Authorize]`, pemilik; `NotificationResponse`; `notification.not_found`; `notification.read(_all)`; hanya read, tidak membuat notifikasi baru); **ProjectActivity** `GET /api/projects/{id}/activities` `CanViewProject` append-only (trigger); `INotificationService`, `NotificationService`, `IReportingService`, `IProjectActivityService`, `ReportingService`, `NotificationExceptionHandler`, `AddInfrastructureReporting`; `Reporting`; API.md diperbarui |
| 11 Testing & Optimization | Selesai, menunggu persetujuan | Hardening (bukan fitur baru): `dotnet clean` + **clean rebuild** 0 warning / 0 error (`TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, `AnalysisLevel latest`, `Nullable`); full regression **46 unit + 76 integration = 122 lulus**; architecture tests (dependency rules + Contracts purity) tetap hijau; **tidak ada secret di source** (scan; secret di env/Docker secret/user-secrets per SECURITY.md); tidak ada migration baru |
| 12 Deployment | Menunggu verifikasi server | Ubuntu + Docker Compose v2 + Nginx; **satu VM + PostgreSQL 16 existing** (container `postgres_db`, port `2121`, DB `db_data`, no Compose `db`, `POSTGRES_HOST/PORT` env); `compose.yaml` (`name: projectplanner`, `projectplanner-*`, `projectplanner-network`, volumes `projectplanner-storage/backups/acme/certs`, API `127.0.0.1:5555:8080`, `migrator`+`backup` profile `tools`, `xmin`, PostgreSQL 16 backup); `.env.example` (+`.env` 600/gitignored; `secrets/` gitignored); `deployment/docker/api.Dockerfile`, `nginx.Dockerfile`, `migrator.Dockerfile`, `backup.Dockerfile`, `nginx.conf`, (`frontend.Dockerfile`); frontend `appsettings.Production.json` same-origin API; `scripts/backup-db.sh`, `restore-db.sh`, `cleanup-notifications.sql`, `find-orphan-attachments.sql`; health `GET /health` + `/healthz`; **migration one-shot `migrator`**; JWT secret env/Docker secret; app user non-root; smoke-on-server + backup/restore restore-uji wajib di Ubuntu; Docker tidak tersedia di mesin Windows ini; `dotnet build`+`test` dijalankan ulang |
| **12** | **Semua fase 00–12 implementasi selesai; adjustment satu VM + PostgreSQL existing** | **Build/test lokal hijau; verifikasi Docker/Ubuntu + smoke/backup restore belum diklaim selesai; menunggu persetujuan** |

Fase 02 **tidak boleh** ditandai selesai sebelum test skema database benar-benar berjalan dan lulus.
