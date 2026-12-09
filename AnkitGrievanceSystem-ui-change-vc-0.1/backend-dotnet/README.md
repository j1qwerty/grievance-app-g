# Grievance Redressal API — ASP.NET Core Conversion

This directory contains the parallel .NET 10 conversion of the original Node.js grievance backend. The original backend remains unchanged at the repository root.

The conversion preserves the existing `/api/v1` routes, SQLite schema, flat environment-variable names, cookie names, authentication/session model, dynamic permissions, jurisdiction scope, workflow behavior, response envelopes, file security, reports, notifications, and automatic escalation behavior.

## Requirements

- .NET 10 SDK
- Optional: Docker
- Optional: ClamAV `clamd` for production file scanning

## Configure

```bash
cp .env.example .env
```

Replace `JWT_ACCESS_SECRET` and `JWT_REFRESH_SECRET` with values containing at least 32 characters. Review database/storage paths, CORS origins, cookie security, notification webhooks, and ClamAV settings.

## Restore and run

```bash
dotnet restore Grievance.sln
dotnet run --project Grievance.Api -- db:init
dotnet run --project Grievance.Api -- db:seed
  
```

Development startup applies the idempotent schema and seed data automatically.

Default endpoints:

```text
API              http://localhost:4000
Liveness         http://localhost:4000/health/live
Readiness        http://localhost:4000/health/ready
Scalar reference http://localhost:4000/reference
OpenAPI JSON     http://localhost:4000/openapi.json
```

Scalar and OpenAPI are disabled when `NODE_ENV=production`.

## Database commands

```bash
dotnet run --project Grievance.Api -- db:init
dotnet run --project Grievance.Api -- db:migrate
dotnet run --project Grievance.Api -- db:seed
dotnet run --project Grievance.Api -- db:reset
dotnet run --project Grievance.Api -- db:case_seed
```

`db:migrate` runs the idempotent compatibility initializer. It does not create a separate EF Core migration history.

## Build and publish

```bash
dotnet build Grievance.sln -c Release
dotnet publish Grievance.Api/Grievance.Api.csproj -c Release -o publish
NODE_ENV=production dotnet publish/Grievance.Api.dll
```

PowerShell example:

```powershell
$env:NODE_ENV = "production"
dotnet .\publish\Grievance.Api.dll
```

## Docker

```bash
docker build -t grievance-api-dotnet .
docker run --rm -p 4000:4000 \
  -e JWT_ACCESS_SECRET='replace-with-at-least-32-characters' \
  -e JWT_REFRESH_SECRET='replace-with-at-least-32-characters' \
  -e CORS_ORIGINS='https://your-frontend.example' \
  -v grievance-data:/data \
  -v grievance-storage:/storage \
  grievance-api-dotnet
```

The image defaults to production mode. Configure a reachable ClamAV service before accepting production uploads.

## Documentation

- `docs/ARCHITECTURE.md`
- `docs/SETUP.md`
- `docs/API-COMPATIBILITY.md`
- `docs/MIGRATION-NOTES.md`
- `docs/ENDPOINTS.md`
- `docs/VALIDATION.md`

## Root-level multi-project solution

```text
Grievance.Domain/          Domain rules, identities, options, and abstractions
Grievance.Application/     Application policies, workflow services, cache and notification contracts
Grievance.Persistence/     SQLite access, schema initialization, and idempotent seeders
Grievance.Infrastructure/  Authentication, sessions, files, notifications, jobs, and Redis cache
Grievance.Api/             ASP.NET Core host, middleware, endpoints, Scalar, health checks
Grievance.ApiTests/        Sequential black-box API flow runner and route-coverage gate
```

No application project is nested below a `src` directory.

## Redis caching

Start only Redis:

```bash
docker compose up -d redis
```

Or start Redis and the API together:

```bash
docker compose up --build
```

Configuration:

```text
CACHE_ENABLED=true
REDIS_CONNECTION=localhost:6379,abortConnect=false
REDIS_INSTANCE_NAME=grievance:
CACHE_DEFAULT_SECONDS=300
```

The cache implementation keeps a short local memory layer and falls back safely when Redis is unavailable. This prevents a cache outage from becoming an API outage.

## Full API flow tests

```bash
dotnet run --project Grievance.ApiTests
```

See [`test.md`](test.md) for role order, coverage, existing-server mode, Redis options, and generated test artifacts.
