# API Compatibility

The ASP.NET Core service preserves the Node service's public contract:

- `/api/v1` route prefixes and HTTP methods
- success/error response envelopes
- cookie names and CSRF header
- refresh-token rotation and revocation behavior
- public OTP and internal password session separation
- public/internal timeline separation
- dynamic permission codes and scope-based access checks
- transfer request, transfer decision, direct transfer, and escalation flows
- CSV, XLSX, and PDF report endpoints
- `/health/live`, `/health/ready`, `/reference`, and `/openapi.json`

The conversion contains all 93 application endpoints exposed by the source backend, plus the same two health endpoints.

## Intentional implementation differences

- ASP.NET Core middleware, rate limiting, hosted services, and OpenAPI generation replace Fastify plugins.
- Direct `Microsoft.Data.Sqlite` commands replace `better-sqlite3` calls.
- `ClosedXML` replaces ExcelJS for XLSX output.
- A compact internal PDF writer replaces PDFKit for the current tabular export.
- The .NET CLI uses `dotnet run -- ...` instead of pnpm scripts.

These implementation differences do not intentionally change endpoint paths or core workflow behavior.
