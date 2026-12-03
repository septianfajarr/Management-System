# ProjectPlanner — Dokumentasi Teknis

> Status: Draft
> Terakhir diperbarui: 2026-12-01
> Disetujui oleh: —

ProjectPlanner adalah pusat pengelolaan aktivitas perusahaan: perencanaan, pembagian pekerjaan, pengawasan progres, dan pelaporan hasil pekerjaan. Setiap pekerjaan memiliki konteks proyek, penanggung jawab, status, prioritas, dan jadwal.

## 1. Ruang lingkup

| Parameter | Keputusan |
|---|---|
| Model organisasi | Single Organization — tanpa `OrganizationId`, tanpa tenant filter |
| Pengguna | Multiple users |
| Proyek | Multiple projects |
| Backend | ASP.NET Core Web API (.NET 10 LTS) |
| Frontend | Blazor WebAssembly (.NET 10) |
| Database | PostgreSQL 18 |
| ORM | Entity Framework Core + Npgsql |
| Authentication | ASP.NET Core Identity + JWT + refresh token |
| Authorization | Role-based (global) + resource-based (proyek) |
| Arsitektur | Modular monolith, Clean Architecture |
| Deployment | Ubuntu Server + Docker Compose + Nginx |

### Fitur versi pertama

Dashboard, Project Management, Task Management, Kanban Board, Planner & Calendar, Team Management, Comments, File Attachments, Notifications, Project Activity, Reports, User Management, Role & Permission.

### Di luar lingkup versi pertama

Multi-company, chat real-time, video conference, integrasi akuntansi/ERP, AI project assistant, workflow automation kompleks, subtask.

Fitur di luar daftar ini tidak boleh dikerjakan tanpa persetujuan eksplisit.

## 2. Prasyarat

| Kebutuhan | Versi |
|---|---|
| .NET SDK | 10.0.404 (dikunci lewat `global.json`) |
| Node.js | 20+ (build Tailwind/aset frontend) |
| Docker + Docker Compose | v2 (untuk deployment; integration test memakai PostgreSQL lokal) |
| PostgreSQL (lokal, opsional) | 18 |
| Git | 2.40+ |

## 3. Struktur repositori

```
ProjectPlanner/
├── src/
│   ├── backend/    Api, Application, Domain, Infrastructure, Contracts
│   └── frontend/   Client (Blazor WebAssembly)
├── tests/          UnitTests, IntegrationTests
├── deployment/     docker/, compose.yaml
├── docs/           9 dokumen teknis (folder ini)
├── scripts/        backup, restore, maintenance
├── Directory.Build.props
├── Directory.Packages.props
├── ProjectPlanner.sln
└── global.json
```

## 4. Menjalankan proyek

### 4.1 Lingkungan lokal

```bash
# 1. Pulihkan tool lokal (dotnet-ef versi 10)
dotnet tool restore

# 2. Jalankan PostgreSQL lokal via Laragon (Start All / PostgreSQL), port 5432

# 3. Terapkan migrasi
dotnet ef database update --project src/backend/ProjectPlanner.Infrastructure \
  --startup-project src/backend/ProjectPlanner.Api

# 4. Jalankan API
dotnet run --project src/backend/ProjectPlanner.Api

# 5. Pasang dependency frontend dan build Tailwind
cd src/frontend/ProjectPlanner.Client
npm install
npm run css:build
cd ../../..

# 6. Jalankan frontend (http://localhost:5083)
dotnet run --project src/frontend/ProjectPlanner.Client
```

Base URL API untuk frontend diatur di `src/frontend/ProjectPlanner.Client/wwwroot/appsettings.json` (`Api:BaseUrl`, default `http://localhost:5223`). Origin frontend harus ada di `Cors:AllowedOrigins` pada `appsettings.Development.json` API.

### 4.2 Akun administrator pertama

Tidak ada registrasi publik. Akun administrator dibuat lewat CLI:

```bash
dotnet run --project src/backend/ProjectPlanner.Api -- create-admin \
  --user-id <uniqueId> --email admin@example.com --password-file ./secrets/admin-password.txt
```

Password dibaca dari file, bukan argumen, agar tidak tersimpan di riwayat shell. Password wajib diganti saat login pertama. Akun administrator memiliki `UserName` = unique login id (mis. `0122.4656k`) dan `Email` = `admin@example.com`. Login menggunakan unique id tersebut (email bersifat opsional).

## 5. Pengujian

```bash
dotnet build
dotnet test
```

Integration test memakai PostgreSQL lokal — bukan provider InMemory dan bukan Testcontainers. Fixture membuat database sementara (`projectplanner_test_<acak>`) per run, menjalankan seluruh migration, lalu menghapusnya. Pastikan PostgreSQL berjalan di mesin test, atau set env `PROJECTPLANNER_TEST_CONNECTION_STRING`. Lihat `DEVELOPMENT.md` bagian Testing.

## 6. Dokumentasi

| Dokumen | Isi |
|---|---|
| [ARCHITECTURE.md](ARCHITECTURE.md) | Layer, dependency, batas modul |
| [DATABASE.md](DATABASE.md) | Tabel, kolom, index, constraint — satu-satunya sumber detail skema |
| [ERD.md](ERD.md) | Diagram ERD final |
| [AUTHORIZATION.md](AUTHORIZATION.md) | Role, permission, policy |
| [API.md](API.md) | Endpoint dan kontrak response |
| [SECURITY.md](SECURITY.md) | Authentication, keamanan, audit |
| [DEVELOPMENT.md](DEVELOPMENT.md) | Aturan pengembangan dan urutan fase |
| [DEPLOYMENT.md](DEPLOYMENT.md) | Docker, Nginx, backup, operasional |

Dokumen di folder ini adalah acuan utama. Perubahan arah arsitektur wajib memperbarui dokumen lebih dulu dan mendapat persetujuan.
