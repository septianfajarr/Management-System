# SECURITY.md — Authentication dan Keamanan

> Status: Draft
> Terakhir diperbarui: 2026-12-02
> Disetujui oleh: —

Aturan di dokumen ini tidak boleh dikurangi saat implementasi.

## 1. Authentication

| Aspek | Keputusan |
|---|---|
| Penyimpanan password | Hash oleh ASP.NET Core Identity (PBKDF2), bukan kolom sendiri |
| Access token | JWT, umur 15 menit, dikirim lewat header `Authorization: Bearer` |
| Refresh token | Opaque 256-bit, umur 30 hari, disimpan sebagai SHA-256 di `user_refresh_tokens` |
| Lokasi refresh token | Cookie `HttpOnly`, `Secure`, `SameSite=Strict`, path `/api/auth` |
| Lokasi access token | Memori frontend. **Dilarang** di `localStorage`/`sessionStorage` |
| Rotasi | Setiap refresh menerbitkan token baru; token lama diisi `revoked_at` dan `replaced_by_token_hash` |
| Deteksi reuse | Token yang sudah dicabut dipakai lagi → seluruh rantai dicabut, paksa login ulang, catat `auth.refresh.reuse_detected` |
| Logout | Mencabut refresh token dari cookie; endpoint anonim + antiforgery (access token tidak diperlukan) |

Access token memuat claim `sub`, `sstamp`, `roles`, dan `permission`. Permission global dibaca dari token; perubahan role atau permission berlaku paling lambat setelah access token diperbarui (≤15 menit).

### Akun nonaktif

1. Menonaktifkan user mengisi `revoked_at` pada seluruh refresh token-nya dan memperbarui `SecurityStamp`.
2. Access token memuat klaim `sstamp`.
3. `JwtBearerEvents.OnTokenValidated` membandingkan `sstamp` dengan database melalui cache 60 detik.
4. Refresh token milik user nonaktif selalu ditolak.

Batas maksimum akses setelah dinonaktifkan: **60 detik**.

### Password dan lockout

- Minimal 12 karakter; tidak ada aturan komposisi wajib.
- Lockout 5 percobaan gagal / 15 menit.
- Pesan gagal login selalu generik: "user ID atau password salah".
- Akun administrator pertama dibuat lewat CLI `create-admin`, wajib ganti password saat login pertama. CLI: `dotnet run --project src/backend/ProjectPlanner.Api -- create-admin --user-id <uniqueId> --email <email> --password-file <path>`. Password dibaca dari file, bukan argumen, agar tidak tersimpan di riwayat shell. Password wajib diganti saat login pertama.
- Tidak ada registrasi publik.

## 2. CSRF dan CORS

| Proteksi | Penerapan |
|---|---|
| CSRF | Hanya relevan pada endpoint yang memakai cookie: `/api/auth/refresh` dan `/api/auth/logout`. Dilindungi token antiforgery double-submit |
| Token antiforgery | Diterbitkan lewat `GET /api/auth/antiforgery` dan pada setiap respons login/refresh; klien menyimpannya **di memori** dan mengirim header `X-CSRF-TOKEN` |
| Cookie antiforgery | `HttpOnly`, `SameSite=Strict`, tidak dibaca JavaScript; request token tidak dapat diambil penyerang lintas origin |
| Logout | Tidak memakai access token; cukup cookie refresh + header antiforgery, sehingga token anonim dari login tetap valid |
| SameSite | `Strict`, tetapi tidak diandalkan sendirian |
| CORS | Origin frontend persis dari `Cors:AllowedOrigins`, tanpa wildcard. Policy `Frontend` tanpa credentials; policy `FrontendAuth` dengan `AllowCredentials` hanya untuk `/api/auth/*` |
| Header | Access token tidak disimpan di cookie, sehingga endpoint lain bebas CSRF |

## 3. Otorisasi

Lihat `AUTHORIZATION.md`. Ringkasan:

- Setiap endpoint memiliki policy eksplisit; tidak ada endpoint tanpa atribut.
- Di dalam proyek, `project_role` menentukan; role global hanya untuk aksi di luar proyek.
- Resource di luar jangkauan → 404, bukan 403.
- Query list difilter server-side.

## 4. File attachment

| Aturan | Implementasi |
|---|---|
| Tipe file | Ditentukan dari magic bytes, bukan ekstensi atau `Content-Type` klien |
| Allowlist | PDF, PNG, JPEG, DOCX, XLSX, ZIP |
| Ditolak | SVG, HTML, JS, executable — SVG dapat mengeksekusi skrip bila disajikan inline |
| Ukuran | 25 MB, ditegakkan di API **dan** `client_max_body_size` Nginx |
| Nama simpan | UUID; nama asli hanya di database |
| Lokasi | Volume terpisah, di luar `wwwroot`, tidak dilayani Nginx |
| Unduh | Streaming lewat API ber-otorisasi, `Content-Disposition: attachment`, `X-Content-Type-Options: nosniff` |
| Upload | Streaming ke disk, tidak menampung seluruh file di memori |
| Antivirus | Tidak ada di v1 — risiko diterima, ClamAV kandidat v2 |

## 5. Header keamanan

| Header | Nilai |
|---|---|
| `Strict-Transport-Security` | `max-age=31536000; includeSubDomains` |
| `X-Content-Type-Options` | `nosniff` |
| `Referrer-Policy` | `no-referrer` |
| `Content-Security-Policy` | `default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; img-src 'self' data:; frame-ancestors 'none'` |
| `X-Frame-Options` | `DENY` |

`'wasm-unsafe-eval'` wajib ada agar Blazor WASM berjalan. CSP tanpa directive ini membuat aplikasi gagal total.

## 6. Database

| Aturan | Implementasi |
|---|---|
| PostgreSQL tidak terbuka ke internet | Service `db` tanpa `ports` |
| Akun aplikasi | `projectplanner_app`: `SELECT/INSERT/UPDATE`, tanpa DDL, tanpa `UPDATE`/`DELETE` pada `project_activities` dan `audit_logs` |
| Migrasi | `projectplanner_migrator`, hanya saat deploy |
| Maintenance | `projectplanner_maintenance`: `DELETE` hanya pada `notifications` |
| Backup | `projectplanner_backup`: `SELECT` |
| Query | EF Core parameterized; `FromSqlRaw` dengan interpolasi dilarang |
| Superuser | Tidak dipakai aplikasi |

## 7. Secret

- Disimpan di environment atau Docker secret, tidak pernah di Git.
- `.env` dengan permission `600`; `.env.example` berisi placeholder.
- Dev memakai `dotnet user-secrets`.
- Signing key ≥ 32 byte, header `kid`, rotasi 12 bulan dengan masa tenggang.
- Validasi konfigurasi saat startup (`ValidateOnStart`) agar aplikasi gagal cepat bila secret tidak ada.

## 8. Audit

| Kejadian | Tabel |
|---|---|
| Login berhasil/gagal | `audit_logs` |
| Perubahan role, aktivasi/nonaktivasi user | `audit_logs` |
| Pembuatan proyek, perubahan anggota | `project_activities` + `audit_logs` untuk aksi admin |
| Perubahan status task | `project_activities` |
| Pengarsipan/penghapusan data | `project_activities` (arsip), `audit_logs` (hard delete admin) |
| Reuse refresh token terdeteksi | `audit_logs` |

Activity dan audit bersifat append-only dan ditegakkan trigger + hak akses database.

## 9. Logging

- Structured logging dengan `ILogger`, menyertakan `traceId`.
- Dilarang mencatat password, token, isi file, atau header `Authorization`.
- `actor_identifier` (email) adalah PII; hanya dibaca Administrator.
- Stack trace hanya masuk log, tidak pernah ke respons.

## 10. Batas request

| Batas | Nilai |
|---|---|
| Body JSON | 1 MB |
| Upload | 25 MB, 20 request/menit |
| Login | 5/menit per IP dan per akun |
| Umum | 300/menit per user |

## 11. Model ancaman ringkas

| Ancaman | Mitigasi |
|---|---|
| IDOR | Route-derived `project_id`, query difilter, 404 |
| XSS melalui komentar | Teks biasa; `MarkupString` dilarang kecuali disanitasi |
| CSRF | SameSite + antiforgery pada endpoint cookie |
| Pencurian token | Access token di memori, refresh HttpOnly, rotasi + reuse detection |
| Upload berbahaya | Magic bytes, allowlist, disimpan di luar webroot, header unduh |
| Brute force | Rate limit + lockout + pesan generik |
| Kebocoran konfigurasi | Secret di luar Git, validasi startup |
| Akses setelah nonaktif | Security stamp + pencabutan token (≤ 60 detik) |
