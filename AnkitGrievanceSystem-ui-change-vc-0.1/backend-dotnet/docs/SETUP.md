# ASP.NET Core Setup

## Local development

```bash
cp .env.example .env
dotnet restore Grievance.sln
dotnet run --project Grievance.Api -- db:reset
dotnet run --project Grievance.Api
```

The working directory matters for relative `DATABASE_PATH` and `STORAGE_PATH` values. Run commands from `backend-dotnet/`, or use absolute paths.

## Existing SQLite database

To use the database created by the original Node backend:

```bash
DATABASE_PATH=/absolute/path/to/grievance.sqlite dotnet run --project Grievance.Api
```

The initializer uses `CREATE TABLE IF NOT EXISTS` and idempotent compatibility inserts. Back up the database before first use and do not run concurrent Node and .NET writers against the same local SQLite file.

## Production baseline

Set at least:

```text
NODE_ENV=production
COOKIE_SECURE=true
CORS_ORIGINS=https://approved-frontend.example
JWT_ACCESS_SECRET=<strong secret of at least 32 characters>
JWT_REFRESH_SECRET=<different strong secret of at least 32 characters>
DATABASE_PATH=/persistent/data/grievance.sqlite
STORAGE_PATH=/persistent/storage
DEV_RETURN_OTP=false
DEV_FILE_SCANNER=deny
CLAMAV_HOST=<scanner host>
CLAMAV_PORT=3310
TRUST_PROXY=true
TRUSTED_PROXIES=127.0.0.1,::1
```

Terminate TLS at the application or a trusted reverse proxy. Set `TRUST_PROXY=true` only when forwarded headers are supplied by a controlled proxy.


## Phase 8: production configuration guardrails

When `NODE_ENV=production`, startup rejects missing/example JWT secrets, identical access and refresh secrets, missing `CORS_ORIGINS`, wildcard credentialed origins, and malformed CORS origin entries. Each CORS value must be a single HTTP(S) origin (scheme, host and optional port).

When `TRUST_PROXY=true`, forwarded headers are honored only from the IP addresses listed in `TRUSTED_PROXIES`. The default allow-list is loopback (`127.0.0.1,::1`), which matches the bundled same-host Nginx proxy. Add the actual proxy IPs if the reverse proxy runs on another host; do not clear the framework's known-proxy restrictions.

The current deployment helper deliberately supports the HTTP demo endpoint. In production mode the API logs a warning when `COOKIE_SECURE=false` or `DEV_RETURN_OTP=true`; after TLS is enabled, set `COOKIE_SECURE=true`, and disable in-band OTP responses for a hardened deployment.


## Approved document integrity checks

Approved grievance-document downloads verify the content SHA-256 recorded when the file was scanned and stored. The API refuses files whose content has changed, whose filesystem entry is a symlink/reparse point, or whose approved directory itself has been redirected. Treat STORAGE_PATH/approved as application-managed storage, not a location for hand-maintained symlinks. Keep write access to the storage tree restricted to the service account and trusted operators.

## Backup and restore verification

The application data is split between the SQLite database (DATABASE_PATH) and uploaded files (STORAGE_PATH); back up and restore both.

Use Python 3.9+ (standard library only) and run the commands from backend-dotnet/. The backup directory must be new and must be stored outside the live database and storage paths.

    python3 scripts/backup_restore.py create \
      --database /persistent/data/grievance.sqlite \
      --storage /persistent/storage \
      --output /secure-backups/grievance-2026-10-14

    python3 scripts/backup_restore.py verify \
      --backup-dir /secure-backups/grievance-2026-10-14

    python3 scripts/backup_restore.py restore \
      --backup-dir /secure-backups/grievance-2026-10-14 \
      --destination /persistent/restore-drills/grievance

The create operation uses SQLite's online backup API so committed transactions in WAL mode are included; do not copy only the live .sqlite file while the application is running. It records a SHA-256 checksum for the database and each stored file. Verification checks SQLite PRAGMA integrity_check, file checksums and the exact storage inventory, then performs an isolated temporary restore. Restore always targets a new directory and refuses to overwrite an existing one.

SQLite and file storage cannot be snapshotted atomically as one transaction. Quiesce uploads and other file-changing operations, or put the service into maintenance mode, for the duration of the paired backup. The tool refuses symbolic links and special files in storage so a backup cannot silently follow an unexpected path.

After a restore drill, configure a separate test instance with DATABASE_PATH pointing to the restored database.sqlite and STORAGE_PATH pointing to the restored storage directory. Start it in isolation, check /health/ready, and smoke-test a representative grievance and an authorized document download. Never run db:reset against a restored database. Only switch production configuration after the restore has been validated.

Backup bundles contain sensitive grievance and personal data. Restrict filesystem access and protect them at rest and in transit; this utility does not encrypt backups.
