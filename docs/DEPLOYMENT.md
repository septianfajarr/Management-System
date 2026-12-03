# DEPLOYMENT.md — Deployment dan Operasional

> Status: Draft
> Terakhir diperbarui: 2026-12-03
> Disetujui oleh: Pengguna (topology satu VM + PostgreSQL existing disetujui; menunggu verifikasi server)

## 1. Prasyarat server

| Kebutuhan | Keterangan |
|---|---|
| OS | Ubuntu Server 22.04 LTS (atau 24.04 LTS) |
| Docker Engine + Compose v2 | Terpasang dan berjalan; Portainer opsional |
| Topology | Satu VM; tidak ada service `db` di Compose |
| Database | PostgreSQL 16 existing, container `postgres_db`, port `2121`, database `db_data` |
| Domain + DNS | Opsional; akses IP `http://192.168.50.21` dulu, HTTPS setelah domain/cert siap |
| Port | 80, 443, dan 22; API `127.0.0.1:5555` hanya untuk Nginx; `5432/2121` tidak dibuka publik |
| Pengguna deploy | Anggota grup `docker`, bukan root untuk operasi harian |

## 2. Isolasi dari container lain

| Aturan | Penerapan |
|---|---|
| Namespace Compose | `name: projectplanner` |
| Nama container | Semua berprefix `projectplanner-` |
| Network | `name: projectplanner-network`, tidak menyentuh network lain |
| Volume | Nama eksplisit `projectplanner-*` |
| Port | `HTTP_PORT` / `HTTPS_PORT` dari `.env` |
| Perintah terlarang | `docker system prune -a`, `docker volume prune`, `docker network prune`, `docker compose down -v` |

Cek port sebelum deploy:

```bash
ss -ltnp | grep -E ':80|:443'
```

Docker menembus UFW. Batasi akses lewat chain `DOCKER-USER` agar hanya 22, 80, dan 443 yang dapat diakses dari luar.

Docker tidak digunakan untuk integration test lokal; database test ada di PostgreSQL Laragon.

## 3. Konfigurasi `.env`

`.env` berisi secret, permission `600`, tidak masuk Git. `.env.example` berisi placeholder.

| Variabel | Isi |
|---|---|
| `POSTGRES_HOST` | `postgres_db` (setelah `postgres_db` di-connect ke `projectplanner-network`) |
| `POSTGRES_PORT` | `5432` (port container Postgres) |
| `POSTGRES_DB` | `db_data` |
| `APP_DB_USER` / `APP_DB_PASSWORD` | Role aplikasi di PostgreSQL existing (boleh sementara `sfrp-2`, idealnya role terpisah) |
| `MIGRATOR_DB_USER` / `MIGRATOR_DB_PASSWORD` | Role migrasi |
| `BACKUP_DB_USER` / `BACKUP_DB_PASSWORD` | Role backup |
| `API_BIND_ADDRESS` / `API_PORT` | `127.0.0.1` / `5555` untuk Nginx |
| `PUBLIC_ORIGIN` | `http://192.168.50.21` untuk CORS |

Tidak ada `POSTGRES_USER/POSTGRES_PASSWORD` untuk service `db` karena Compose tidak menjalankan PostgreSQL. Role aplikasi dibuat di instance PostgreSQL existing.
| `JWT_ISSUER` / `JWT_AUDIENCE` | Identitas token |
| `HTTP_PORT` / `HTTPS_PORT` | Default 80/443 |
| `ATTACHMENT_MAX_BYTES` | 26214400 |

JWT signing key disimpan sebagai Docker secret (`secrets/jwt_signing_key.txt`, permission `600`), tidak di `.env`.

### Koneksi PostgreSQL existing (pilihan A — aktif)

Service `db` dihapus dari Compose. `postgres_db` harus berada di network Compose `projectplanner-network`.

```bash
# Sambungkan sekali (jika belum)
docker network connect projectplanner-network postgres_db

# Verifikasi
docker inspect postgres_db --format '{{json .NetworkSettings.Networks}}'
```

Di `.env`: `POSTGRES_HOST=postgres_db`, `POSTGRES_PORT=5432`, `POSTGRES_DB=db_data`. Koneksi lewat port container **5432** (bukan port host 2121). 

Pastikan `db_data` ada, user/password benar (`sfrp-2` sementara atau role terpisah), `listen_addresses` dan `pg_hba.conf` mengizinkan koneksi dari subnet `projectplanner-network`. Port host `2121` tetap boleh publish untuk akses host/alat lain, tapi dari container Compose pakai **5432**.

## 4. Service Compose

| Service | Peran | Port |
|---|---|---|
| `nginx` | Reverse proxy + static frontend + TLS | 80/443 |
| `api` | ASP.NET Core Web API | `127.0.0.1:5555` + internal 8080 |
| `migrator` | Migration one-shot (profile `tools`) | — |
| `backup` | `pg_dump` PostgreSQL 16 (profile `tools`) | — |

`api` hanya membuka port lokal untuk Nginx. Postgres tetap di container `postgres_db`; koneksi dari Compose memakai `postgres_db:5432` di dalam network Docker (port host 2121 tidak digunakan oleh container Compose).

## 5. Urutan deploy

```bash
# 1. Build image dengan tag commit
docker compose build

# 2. Terapkan migration
docker compose --profile tools run --rm migrator

# 3. Jalankan aplikasi
docker compose up -d

# 4. Verifikasi
docker compose ps
curl -fsS https://<domain>/healthz
curl -fsS https://<domain>/api/auth/me -o /dev/null -w '%{http_code}\n'
```

Smoke test wajib: login, buka satu proyek, buka satu task.

## 6. Nginx

| Location | Perilaku |
|---|---|
| `/api/` | Proxy ke `http://api:8080` (service Compose); API juga tersedia `127.0.0.1:5555`; `client_max_body_size 26m`; teruskan `X-Forwarded-For/Proto/Host` |
| `/` | Static Blazor; `try_files $uri $uri/ /index.html`; MIME `application/wasm` |
| `/.well-known/acme-challenge/` | Dari volume `projectplanner-acme`, tanpa redirect |
| `/storage`, `/backups` | `deny all` |
| `/healthz` | `200 OK` |
| Header | HSTS, `nosniff`, `frame-ancestors 'none'`, `Referrer-Policy: no-referrer` |
| Cache | `index.html` no-cache; aset ber-hash `immutable`; gzip untuk `.wasm`, `.dll`, `.json` |

## 7. TLS

- Sertifikat Let's Encrypt; volume `projectplanner-certs`.
- Perpanjangan lewat cron host, lalu `docker compose exec nginx nginx -s reload`.
- Redirect 80 → 443 kecuali jalur ACME.

## 8. Backup

```bash
docker compose --profile tools run --rm backup \
  sh -c 'pg_dump -Fc -f /backups/projectplanner-$(date +%F).dump'
```

| Parameter | Nilai |
|---|---|
| Format | `pg_dump -Fc` |
| Jadwal | Harian 02.00 (cron host) |
| Retensi | 30 hari |
| Enkripsi | `gpg` sebelum keluar server |
| Off-site | `rclone`/`rsync` |
| Uji restore | Bulanan, dicatat di tabel uji |
| RPO / RTO | 24 jam / 2 jam |

### Uji restore

```bash
createdb projectplanner_restore
pg_restore -d projectplanner_restore /backups/projectplanner-2026-12-01.dump
# verifikasi jumlah proyek, task, komentar, dan aktivitas terhadap sumber
```

Backup yang belum pernah direstore dianggap belum teruji.

## 9. Retensi dan pembersihan

| Data | Kebijakan |
|---|---|
| `notifications` dibaca | dihapus setelah 90 hari |
| `notifications` belum dibaca | dihapus setelah 180 hari |
| `audit_logs` | 365 hari |
| `project_activities` | selama proyek ada (append-only) |
| File tanpa metadata | dilaporkan script, dihapus setelah verifikasi manual |
| Metadata tanpa file | dihapus setelah file dipastikan tidak ada (idempoten) |

Script di `scripts/`: `backup-db`, `restore-db`, `cleanup-notifications.sql`, `find-orphan-attachments.sql`.

## 10. Penghapusan permanen (runbook)

Hanya administrator, hanya untuk data yang memang harus hilang:

1. Pastikan backup terbaru tersedia dan teruji.
2. Catat alasan dan identitas pelaku di `audit_logs` (`admin.purge`).
3. Jalankan penghapusan dengan role `projectplanner_migrator` (role aplikasi tidak punya `DELETE`).
4. Untuk task: hapus attachment di storage lebih dulu, lalu metadata (cascade), lalu task.
5. Verifikasi tidak ada FK yatim.
6. Catat hasil di log operasi.

## 11. Rollback

1. Hentikan API: `docker compose up -d --no-deps api` dengan image tag sebelumnya.
2. Migration **tidak** dibalik otomatis. Perubahan skema harus kompatibel mundur, atau rollback memerlukan restore backup.
3. Verifikasi healthcheck dan smoke test.

## 12. Monitoring minimum

| Hal | Cara |
|---|---|
| Container hidup | `docker compose ps`, healthcheck |
| API sehat | `GET /health` (liveness + database) |
| Disk | `df -h`; peringatan pada 80% |
| Log | `docker compose logs --tail=200`, rotasi 10 MB × 3 |
| Backup | keberadaan file harian + hasil uji restore bulanan |
