# Conversion and Migration Notes

## Database decision

No fresh EF Core migration history was created. The existing SQLite schema and column names are retained, and the exact schema file is copied into the .NET project. `db:init` and `db:migrate` both apply the idempotent initializer.

This avoids an unsafe second source of truth for the same database. A later move to SQL Server or a redesigned schema should be handled as a separate, approved data migration with explicit mapping, rehearsal, backup, and rollback procedures.

## Authentication decision

The conversion preserves the source behavior rather than silently redesigning authentication:

- access and refresh JWT semantics remain separate;
- refresh tokens remain random, hashed, rotating, and revocable;
- cookies and CSRF behavior remain compatible;
- Argon2 hashes remain readable by both implementations;
- role/permission revocation takes effect on the next protected request.

## Serious improvements to consider before production

- replace demonstration credentials and secrets;
- integrate an approved SMS provider and disable development OTP return;
- deploy ClamAV or an approved enterprise scanner;
- add centralized structured logging and OpenTelemetry export;
- use a production database when write concurrency or multi-instance deployment requires it;
- store files in controlled object storage with retention and backup policies;
- add distributed job coordination before running multiple API instances;
- complete deployment-specific penetration, authorization, restore, and load testing.
