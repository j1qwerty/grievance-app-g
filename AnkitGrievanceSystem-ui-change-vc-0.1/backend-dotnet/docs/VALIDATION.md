# Conversion Validation

This document records the validation completed for the updated root-level multi-project ASP.NET Core backend.

## Source preservation

- The original Node.js backend remains at the repository root.
- Existing Node package scripts and run instructions remain in the root `README.md`.
- The .NET implementation is isolated under `backend-dotnet/`.

## Solution structure

Validated projects:

```text
Grievance.Domain
Grievance.Application
Grievance.Persistence
Grievance.Infrastructure
Grievance.Api
Grievance.ApiTests
```

- Every project is directly below `backend-dotnet/`.
- There is no .NET `src` wrapper.
- All project references resolve to existing project files.
- All project files are valid XML.
- `docker-compose.yml` parses successfully.
- All checked JSON configuration files parse successfully.

## API route inventory

- Source application routes, including health endpoints: **96 unique method/path pairs**.
- ASP.NET Core mapped routes, including health endpoints: **96 unique method/path pairs**.
- The API-flow manifest adds `/openapi.json` and `/reference`, for **98 expected HTTP checks** in development.
- Static comparison found no missing or extra mapped application routes.
- `Grievance.ApiTests` contains an invocation for every route in the expected manifest.

See `ENDPOINTS.md` for the mapped endpoint list and `../test.md` for the execution flow.

## Workflow assertions in the API runner

The sequential HTTP runner verifies more than status codes. It also asserts that:

- public login stores access, refresh, and CSRF cookies;
- logout clears stored cookies;
- a newly created public grievance returns its persisted ID and reference number;
- the officer status update persists `IN_PROGRESS`;
- resolution submission persists `UNDER_REVIEW`;
- transfer approval persists `TRANSFERRED` and assigns the selected reviewer;
- reviewer approval persists `RESOLVED`;
- super-administrator closure persists `CLOSED`;
- uploaded and exported files are non-empty;
- every expected route is exercised.

## Database compatibility

The .NET persistence project contains an exact copy of the original SQLite `schema.sql`.

```text
SHA-256: d71eefd302ad976ca425ffd6578a484a50ba6702529a3da9fb4c520d56e49034
```

Validation results:

- schema executed successfully in an isolated SQLite database;
- resulting application schema contains 27 tables;
- 191 statically discoverable SQL statements prepared successfully against the schema;
- 250 SQL calls were checked for positional-placeholder/argument parity;
- 46 dynamic-array calls were reviewed separately by the static checker;
- zero placeholder/argument mismatches were found;
- no EF Core migration-history table is introduced.

## Locale-safety validation

All `Convert.ToString`, `Convert.ToInt32`, `Convert.ToInt64`, `Convert.ToDouble`, and `Convert.ToDecimal` calls in the .NET backend were scanned with balanced-parenthesis parsing.

Result: **zero single-argument conversion calls**.

The specifically reported paths now use `CultureInfo.InvariantCulture`:

- `AdminPolicy.AssertCanCreateUserAt(...)`
- `CaseEndpoints.NotifyCitizen(...)`

Date/time serialization, numeric parsing, CSV generation, XLSX string conversion, and PDF numeric offsets also use invariant formatting where data crosses a persistence or wire-format boundary.

## Redis and cache behavior

- Redis is registered through `Microsoft.Extensions.Caching.StackExchangeRedis`.
- Public lookup data is cached through `ICacheService`.
- Successful administration mutations invalidate the public lookup key.
- The cache implementation retains a process-local fallback and catches distributed-cache failures so a Redis outage does not make the API unavailable.
- Docker Compose includes Redis with persistent storage and a health check.

## Build limitation in this workspace

This execution environment did not contain a .NET SDK, C# compiler, or Docker runtime, and executable SDK downloads were unavailable. Therefore `dotnet restore`, `dotnet build`, and the HTTP API-flow runner could not be executed inside this workspace.

Run the following after extraction on a machine with the .NET 10 SDK:

```bash
dotnet restore Grievance.sln
dotnet build Grievance.sln -c Release
dotnet run --project Grievance.ApiTests
```

The API runner uses a separate database and storage directory under `.test-artifacts`; it does not reset or mutate the normal development database.
