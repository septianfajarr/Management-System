# AUTHORIZATION.md — Role, Permission, dan Hak Akses

> Status: Draft
> Terakhir diperbarui: 2026-12-02
> Disetujui oleh: —

## 1. Tiga role global

| Role | Tanggung jawab |
|---|---|
| `Administrator` | Mengelola keseluruhan sistem |
| `ProjectManager` | Mengelola proyek yang menjadi tanggung jawabnya |
| `Member` | Melaksanakan pekerjaan dan berpartisipasi dalam proyek |

Role global **bukan** satu-satunya penentu akses.

## 2. Dua dimensi yang tidak boleh dicampur

1. **Di dalam proyek**, `project_members.project_role` adalah penentu. Role global tidak menambah hak di dalam proyek.
2. **Di luar proyek**, role global menentukan pembuatan proyek, pengelolaan user/role/sistem, dan pengelolaan tim.

Konsekuensi: user dengan role global `Member` yang tercatat sebagai `Manager` di Project B boleh mengarsipkan Project B. Ia tetap tidak boleh mengarsipkan Project A tempat ia hanya `Member`.

Contoh:

| User | Role global | Project A | Project B | Hak di A | Hak di B |
|---|---|---|---|---|---|
| Anggota 1 | Member | Member | Manager | Lihat, kerjakan | Lihat, kelola, arsipkan |
| PM 1 | ProjectManager | Manager | — (bukan anggota) | Lihat, kelola | Tidak ada (404) |
| Admin | Administrator | — | — | Penuh | Penuh |

`ProjectManager` tanpa baris `project_members` tidak dapat mengakses proyek tersebut.

## 3. Permission global (claim)

Disimpan di `asp_net_role_claims`.

| Permission | Administrator | ProjectManager | Member |
|---|---|---|---|
| `user.manage` | ya | — | — |
| `role.manage` | ya | — | — |
| `project.create` | ya | ya | — |
| `project.view.all` | ya | — | — |
| `team.manage` | ya | ya | — |
| `report.view` | ya | ya | ya |

Permission disimpan sebagai role claim bertipe `permission` di `asp_net_role_claims`. Saat login permission disalin ke access token sebagai claim `permission`, sehingga otorisasi endpoint tidak melakukan query database per request. Konsekuensinya perubahan permission baru berlaku saat access token diperbarui (maksimum 15 menit). Matriks di atas didefinisikan satu kali di `PermissionMatrix` (Infrastructure) dan dipakai oleh seeder serta test.

## 4. Matriks akses per aktivitas

| Aktivitas | Syarat |
|---|---|
| Melihat dashboard | Login; data difilter ke proyek yang boleh diakses |
| Melihat semua proyek | `project.view.all` |
| Membuat proyek | `project.create` |
| Mengedit proyek | Administrator, atau `project_role = Manager` |
| Mengarsipkan / memulihkan proyek | Administrator, atau `project_role = Manager` |
| Mengelola anggota proyek | Administrator, atau `project_role = Manager` |
| Melihat task | Administrator, atau anggota proyek |
| Membuat task | Administrator, atau anggota proyek |
| Mengedit task | Administrator, Manager, atau Member yang assignee/pembuat task |
| Mengubah status task | Sama dengan mengedit task |
| Mengubah `assigned_to` | Administrator, atau `project_role = Manager` |
| Mengarsipkan task | Administrator, atau `project_role = Manager` |
| Membuat komentar | Administrator, atau anggota proyek |
| Mengubah/menghapus komentar | Penulis komentar, atau Manager proyek |
| Mengunggah attachment | Administrator, atau anggota proyek |
| Menghapus attachment | Administrator, Manager, atau pengunggah |
| Melihat laporan | `report.view` dan anggota proyek |
| Mengelola pengguna | `user.manage` |
| Mengatur role global | `role.manage` |
| Mengelola tim | `team.manage` |

## 5. Policy

| Policy | Syarat internal |
|---|---|
| `CanViewProject` | Administrator **atau** ada baris `project_members` |
| `CanManageProject` | Administrator **atau** `project_role = Manager` |
| `CanManageProjectMembers` | Idem `CanManageProject` |
| `CanViewTask` | `CanViewProject` untuk proyek task tersebut |
| `CanCreateTask` | `CanViewProject` |
| `CanUpdateTask` | Manager, atau Member yang assignee/pembuat |
| `CanDeleteTask` | Administrator atau Manager |
| `CanCommentTask` | `CanViewProject` |
| `CanManageAttachment` | Manager, atau Member pengunggah |
| `CanViewReports` | `report.view` **dan** `CanViewProject` |
| `CanManageUsers` | `user.manage` |
| `CanManageRoles` | `role.manage` |
| `CanViewTask` | `CanViewProject` (anggota proyek / admin) + service-level |
| `CanCreateTask` | anggota proyek / admin + service-level |
| `CanUpdateTask` | Manager, atau Member assignee/pembuat + service-level `CanEditTask` |
| `CanDeleteTask` | Administrator atau `project_role = Manager` (`CanArchiveTask`) |

Implementasi:

- `PermissionAuthorizationHandler` memeriksa claim global `permission` pada access token.
- `ProjectAccessAuthorizationHandler` memakai `IProjectAccessService` (Application) yang diimplementasikan di Infrastructure dan mengambil `projectId` dari route.
- `ApiAuthorizationResultHandler` menulis ProblemDetails: proyek di luar jangkauan → **404** `project.not_found`, hak kurang → **403** `auth.forbidden`.
- Untuk endpoint berbasis id tunggal (`/api/tasks/{id}`), handler akan memuat task lebih dulu untuk mendapatkan `project_id` (Fase 07).

Policy yang terdaftar dan teruji pada Fase 04: `CanViewProject`, `CanManageProject`, `CanManageProjectMembers`, `CanCreateProject`, `CanViewReports`, `CanManageUsers`, `CanManageRoles`, `CanManageTeams`. Policy task Fase 07 `CanViewTask`, `CanCreateTask`, `CanUpdateTask`, `CanDeleteTask` **ditambahkan** (mewajibkan login; otorisasi sebenarnya di `TaskService` lewat `ProjectAccessService` + `ProjectAccessRules`). `CanCommentTask`, `CanManageAttachment` ditambahkan bersama endpoint comment/attachment. Aturan tingkat baris `ProjectAccessRules.CanEditTask` / `CanAssignTask` / `CanArchiveTask` tersedia dan diuji unit.

## 6. Capability untuk frontend

Frontend tidak menghitung hak akses sendiri.

`GET /api/auth/me`:

```json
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

`GET /api/projects/{id}` menambahkan:

```json
{
  "myProjectRole": "Manager",
  "capabilities": ["project.view", "project.edit", "project.archive", "member.manage", "task.create", "task.update", "task.assign", "task.archive", "comment.create", "attachment.upload", "report.view"]
}
```

Daftar capability: `project.view`, `project.edit`, `project.archive`, `member.manage`, `task.create`, `task.update`, `task.assign`, `task.archive`, `comment.create`, `comment.edit`, `comment.delete`, `attachment.upload`, `attachment.delete`, `report.view`, `activity.view`.

Menyembunyikan tombol bukan pengamanan. API tetap menolak permintaan tanpa capability.

## 7. IDOR

| Situasi | Respons |
|---|---|
| Resource berada di proyek yang tidak boleh diakses | **404** — jangan membocorkan keberadaan data |
| Resource boleh dilihat, aksi terlarang | **403** |
| Route memuat id orang lain (mis. `/api/users/{id}` oleh non-admin) | 403 untuk endpoint ber-policy global |

Aturan tambahan:

- `project_id` selalu berasal dari route, tidak dari body/query untuk endpoint proyek.
- Query list selalu difilter ke proyek yang boleh diakses, bukan memercayai filter dari klien.
- Mengganti id pada URL tidak pernah menjadi jalan mendapatkan data.

## 8. Invarian

| Invarian | Penegakan |
|---|---|
| Owner proyek selalu Manager dan tidak bisa dikeluarkan | Application layer; respons 409 `project_member.owner_manager` / `project_member.owner_cannot_remove` bila dilanggar |
| Proyek selalu punya minimal satu Manager | Application layer; respons 409 `project_member.last_manager` bila dilanggar |
| Assignee task wajib anggota proyek | FK komposit `(project_id, assigned_to)` + validasi Application |
| User nonaktif tidak bisa login dan tokennya dicabut | `is_active` + security stamp + revocation |

## 9. Status implementasi (Fase 04)

| Komponen | Lokasi | Keterangan |
|---|---|---|
| Konstanta role, permission, capability | `Application/Authorization` | `GlobalRoles`, `Permissions`, `ProjectCapabilities` |
| Matriks role → permission | `Infrastructure/Identity/PermissionMatrix.cs` | Sumber tunggal untuk seeder dan test |
| Seeder role + role claim | `Infrastructure/Identity/IdentitySeeder.cs` | Idempotent, dijalankan saat startup; tidak membuat user |
| Resolusi akses proyek | `Application/Authorization/IProjectAccessService.cs` + `Infrastructure/Authorization/ProjectAccessService.cs` | Admin bypass; proyek tidak ada → tanpa akses; proyek arsip tetap dikenali untuk operasi restore, query proyek biasa tetap menyaringnya (Fase 06) |
| Aturan capability & tingkat baris | `Application/Authorization/ProjectAccessRules.cs` | Tanpa I/O, diuji unit |
| Requirement & handler | `Api/Authorization` | Permission global dan akses proyek |
| Policy & result handler | `Api/Authorization/ApiAuthorizationRegistration.cs`, `ApiAuthorizationResultHandler.cs` | 8 policy; 403/404 ProblemDetails |
| Pengujian | `UnitTests/Authorization`, `IntegrationTests/Authorization` | Matriks, aturan, seeder, 401/403/404 per peran |

Pengujian otorisasi memakai endpoint uji yang hanya didaftarkan dari assembly test; API produksi tidak memuat endpoint tersebut.
