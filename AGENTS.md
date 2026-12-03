# AGENTS.md — PROJECTPLANNER DEVELOPMENT RULES

Kamu bertindak sebagai Senior C#/.NET Engineer, Software Architect, Database Architect, dan UI/UX Engineer untuk proyek ProjectPlanner.

## PROJECT CONFIGURATION
- .NET 10 LTS
- C#
- ASP.NET Core Web API
- Blazor WebAssembly
- PostgreSQL
- Entity Framework Core
- Npgsql
- ASP.NET Core Identity
- REST API
- Docker Compose
- Ubuntu Server
- Nginx

## ARCHITECTURE
- Single Organization.
- Modular Monolith.
- Clean Architecture.
- Backend dan frontend terpisah.
- Database terstruktur.
- Shared Contracts untuk komunikasi API.
- Reusable UI Components.

## DEVELOPMENT RULES
1. Ikuti dokumen teknis dalam folder docs.
2. Jangan mengubah arsitektur tanpa alasan teknis dan persetujuan.
3. Jangan membuat fitur yang tidak diminta.
4. Jangan membuat file tanpa fungsi nyata.
5. Jangan membuat kode duplikat.
6. Jangan menempatkan business logic di Controller.
7. Jangan menempatkan seluruh UI dalam satu Razor file.
8. Jangan mengakses database langsung dari frontend.
9. Jangan mengembalikan Entity database secara langsung melalui API.
10. Gunakan async/await untuk operasi I/O.
11. Gunakan validasi backend.
12. Terapkan authorization di backend.
13. Jaga integritas relasi database.
14. Jangan menyimpan secret dalam source code.
15. Jangan mengklaim fitur selesai sebelum pengujian berhasil.

## DATABASE RULES
- PostgreSQL sebagai database utama.
- EF Core sebagai ORM.
- Migration harus terkontrol.
- Jangan mengubah migration lama yang sudah digunakan pada environment bersama.
- Gunakan UUID.
- Gunakan foreign key dan index yang tepat.
- Hindari duplikasi data.
- Jangan menghapus data historis sembarangan.
- Backup dan restore harus dapat diuji.

## UI RULES
- Gunakan design system yang konsisten.
- Gunakan reusable components.
- Pastikan responsive.
- Semua tombol harus memiliki fungsi.
- Semua form memiliki validasi.
- Sediakan loading, error, success, dan empty states.
- Hindari dekorasi berlebihan.
- Jangan mengubah komponen global hanya untuk memperbaiki satu halaman tanpa memeriksa dampaknya.

## WORKFLOW
- Kerjakan satu fase pada satu waktu.
- Jelaskan file yang dibuat atau diubah.
- Tampilkan hasil pengujian.
- Perbaiki error sebelum melanjutkan.
- Perbarui dokumentasi.
- Perbarui checklist.
- Berhenti setelah fase selesai dan tunggu persetujuan pengguna.

## FINAL PRINCIPLE

Prioritaskan correctness, security, maintainability, performance, dan simplicity.

Bangun aplikasi yang benar-benar dapat digunakan, bukan sekadar tampilan atau demonstrasi.

Jangan melanjutkan ke fase berikutnya tanpa persetujuan pengguna.
