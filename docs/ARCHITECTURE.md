# ARCHITECTURE.md — Arsitektur ProjectPlanner

> Status: Draft
> Terakhir diperbarui: 2026-12-01
> Disetujui oleh: —

## 1. Gaya arsitektur

| Aspek | Keputusan |
|---|---|
| Gaya | Modular monolith, Clean Architecture |
| Proses deploy | Satu API, satu frontend statis |
| Batas modul | Logis (`Features/`), bukan fisik |
| Database | Satu PostgreSQL, satu `DbContext` |
| Multi-tenant | Tidak ada — Single Organization |

Modul tidak memakai database terpisah dan tidak berkomunikasi lewat jaringan. Memecahnya menjadi service adalah perubahan arsitektur yang butuh persetujuan.

## 2. Layer dan arah dependency

```mermaid
flowchart TD
    CLIENT[ProjectPlanner.Client] -.->|HTTP| API[ProjectPlanner.Api]
    CLIENT --> CONTRACTS[ProjectPlanner.Contracts]
    API --> APP[ProjectPlanner.Application]
    API --> INFRA[ProjectPlanner.Infrastructure]
    API --> CONTRACTS
    APP --> DOMAIN[ProjectPlanner.Domain]
    APP --> CONTRACTS
    INFRA --> APP
    INFRA --> DOMAIN
    DOMAIN --> CONTRACTS
```

| Proyek | Boleh mereferensikan | Dilarang |
|---|---|---|
| `Domain` | `Contracts` | EF Core, ASP.NET, Infrastructure |
| `Application` | `Domain`, `Contracts`, EF Core (abstraksi) | Infrastructure, ASP.NET, Npgsql |
| `Infrastructure` | `Application`, `Domain` | Api |
| `Api` | `Application`, `Infrastructure`, `Contracts` | — |
| `Contracts` | **Tidak ada** | Semua proyek dan semua package selain `System.Text.Json` |
| `Client` | `Contracts` | `Api`, `Application`, `Domain`, `Infrastructure` |

Aturan ini ditegakkan otomatis oleh architecture test (`tests/ProjectPlanner.UnitTests/Architecture`), bukan hanya oleh review.

`Client` tidak pernah mereferensikan assembly backend. Komunikasi hanya lewat HTTP.

## 3. Tanggung jawab tiap layer

| Layer | Tanggung jawab | Tidak boleh |
|---|---|---|
| `Domain` | Entity, enum, aturan invarian, value object | Akses database, HTTP, I/O |
| `Application` | Use case per fitur, validasi, otorisasi data, mapping ke DTO | Bergantung pada Npgsql, Blazor, controller |
| `Infrastructure` | EF Core, Identity store, storage file, implementasi interface Application | Business logic |
| `Api` | Routing, model binding, policy authorization, error handling terpusat | Business logic, query database langsung |
| `Contracts` | DTO request/response lintas backend dan frontend | EF Core, ASP.NET, I/O |
| `Client` | UI, state tampilan, pemanggilan API | Menghitung hak akses sendiri, akses database |

## 4. Alur satu request

```
HTTP → Controller → Policy Authorization → Feature Service (Application)
     → IApplicationDbContext / Infrastructure service → PostgreSQL
     → DTO (Contracts) → Envelope JSON
```

Controller tidak memuat query, perhitungan, atau aturan akses. Yang ia lakukan: menerima input, meminta service, mengembalikan hasil.

## 5. Keputusan arsitektural

| Keputusan | Alasan | Konsekuensi |
|---|---|---|
| Tanpa MediatR/CQRS | Tidak ada kebutuhan nyata; menambah indireksi pada tim kecil | Feature memakai service + interface |
| Tanpa repository generik | `IRepository<T>` menyembunyikan `Include`, proyeksi, transaksi | `IApplicationDbContext` untuk query; repository khusus hanya bila perlu |
| Satu `DbContext` | Modular monolith, satu database | Batas modul dijaga disiplin + test, bukan database |
| `AppDbContext` menurunkan `IdentityDbContext<ApplicationUser, ApplicationRole, Guid>` | Identity memakai UUID | Tabel Identity tidak dibuat manual |
| Nama tabel `snake_case` | Ramah `psql`, backup script, dan SQL manual | Pakai `EFCore.NamingConventions`; C# tetap PascalCase |
| `ProjectTask` untuk entity `Tasks` | Menghindari tabrakan dengan `System.Threading.Tasks.Task` | Nama tabel tetap `tasks` |
| Enum disimpan sebagai string + CHECK | Mudah dibaca, tervalidasi database | Perubahan nilai enum butuh migration |
| UUIDv7 sebagai PK | Index lebih rapat daripada UUIDv4 | Dibuat di aplikasi lewat `Guid.CreateVersion7()` |
| Soft delete lewat `ArchivedAt` | Data historis tidak hilang | Global query filter; `IgnoreQueryFilters()` hanya untuk admin/operasi |
| `AuditLogs` terpisah dari `ProjectActivities` | Beda audiens dan retensi | Aksi admin tidak muncul di feed proyek |

## 6. Modul dan fitur

| Modul (`Features/`) | Isi |
|---|---|
| `Authentication` | Login, refresh, logout, me, ganti password |
| `Users` | CRUD user, aktivasi, penugasan role |
| `Roles` | Daftar role dan permission |
| `Projects` | CRUD proyek, arsip, anggota, activity |
| `Tasks` | CRUD task, status, perpindahan Kanban, arsip |
| `Comments` | Komentar task |
| `Attachments` | Metadata dan unduh file |
| `Teams` | CRUD tim dan anggotanya |
| `Planner` | Event kalender lintas proyek |
| `Dashboard` | Ringkasan |
| `Reports` | Laporan proyek dan task |
| `Notifications` | Daftar, tandai dibaca |

## 7. Batas modul

- Modul tidak memanggil `DbContext` modul lain secara langsung; query lintas modul dilakukan lewat service Application yang jelas tujuannya.
- Tabel tidak diakses dari controller.
- Nama tabel dimiliki satu modul. Tabel bersama (`tasks`, `project_members`) dimiliki modulnya sendiri dan dibaca modul lain lewat service read-only.
- Menambah modul baru: folder `Features/<Nama>` + controller + DTO di `Contracts`. Tidak menambah proyek baru tanpa persetujuan.

## 8. Aturan `Contracts`

`ProjectPlanner.Contracts` dipakai backend dan frontend, sehingga:

- Tidak boleh mereferensikan proyek lain.
- Tidak boleh memakai package selain `System.Text.Json`.
- Tidak boleh memuat entity EF, atribut ASP.NET, atau akses I/O.
- Hanya berisi DTO, enum kontrak, dan konstanta yang dipakai kedua sisi.

Pelanggaran membuat frontend ikut membawa dependensi server dan memperbesar bundle WASM.
