# ProjectPlanner

Sistem manajemen proyek dan pekerjaan untuk satu organisasi: proyek, task, Kanban, planner, tim, laporan, dan notifikasi.

| Aspek | Keputusan |
|---|---|
| Backend | ASP.NET Core Web API (.NET 10 LTS) |
| Frontend | Blazor WebAssembly (.NET 10) |
| Database | PostgreSQL 18 |
| ORM | Entity Framework Core + Npgsql |
| Auth | ASP.NET Core Identity + JWT + refresh token |
| Arsitektur | Modular monolith, Clean Architecture |
| Deployment | Ubuntu Server + Docker Compose + Nginx |

## Menjalankan

```bash
dotnet tool restore
dotnet build
dotnet test

# API (http://localhost:5223)
dotnet run --project src/backend/ProjectPlanner.Api

# Frontend (http://localhost:5083) — build Tailwind sekali di awal
cd src/frontend/ProjectPlanner.Client
npm install
npm run css:build
dotnet run
```

Base URL API untuk frontend diatur di `src/frontend/ProjectPlanner.Client/wwwroot/appsettings.json`.

Integration test memakai PostgreSQL lokal lewat Laragon, bukan Docker. Fixture membuat database test sementara per run. Pastikan PostgreSQL berjalan di `localhost:5432`, atau set env `PROJECTPLANNER_TEST_CONNECTION_STRING`. Lihat `docs/DEVELOPMENT.md` bagian Testing.

Panduan lengkap: [docs/README.md](docs/README.md).

## Dokumentasi

| Dokumen | Isi |
|---|---|
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Layer dan dependency |
| [docs/DATABASE.md](docs/DATABASE.md) | Skema database |
| [docs/ERD.md](docs/ERD.md) | Diagram ERD |
| [docs/AUTHORIZATION.md](docs/AUTHORIZATION.md) | Role dan hak akses |
| [docs/API.md](docs/API.md) | Kontrak API |
| [docs/SECURITY.md](docs/SECURITY.md) | Keamanan |
| [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) | Aturan pengembangan |
| [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) | Deployment dan operasional |

Status dokumen: `Draft` sampai disetujui.
