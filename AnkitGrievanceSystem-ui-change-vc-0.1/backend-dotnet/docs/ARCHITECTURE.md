# ASP.NET Core Architecture

## Solution layout

The converted backend is a root-level, multi-project modular monolith. No .NET project is nested below a `src` directory.

```text
backend-dotnet/
├── Grievance.Domain/
├── Grievance.Application/
├── Grievance.Persistence/
├── Grievance.Infrastructure/
├── Grievance.Api/
├── Grievance.ApiTests/
└── Grievance.sln
```

## Project responsibilities

### Grievance.Domain

Contains framework-independent domain concepts:

- application options and stable identifiers;
- authenticated actor model;
- common application exceptions;
- password-service abstraction;
- grievance status-transition rules;
- invariant conversion helpers.

### Grievance.Application

Contains reusable workflow and authorization services:

- administration hierarchy and protected-identity policy;
- grievance access and workflow orchestration;
- automatic escalation decisions;
- cache and notification contracts.

The application does not introduce generic repositories, repository factories, Unit of Work wrappers, MediatR, AutoMapper, or a shared-kernel project. The conversion retains direct, explicit SQL because the source backend depends on an established SQLite schema, recursive CTEs, scope-sensitive queries, and transaction-specific workflow writes.

### Grievance.Persistence

Owns database concerns:

- `Microsoft.Data.Sqlite` connection and command handling;
- safe positional-parameter conversion;
- explicit transactions;
- idempotent schema initialization;
- original schema copy;
- master-data and demonstration-data seeders.

No EF Core migration history is added, so the existing Node and .NET implementations continue to use the same table and column contract.

### Grievance.Infrastructure

Implements external and host-dependent capabilities:

- JWT access and refresh sessions;
- Argon2 password compatibility;
- audit logging;
- file quarantine, validation, hashing, and scanning;
- notification outbox dispatch;
- scheduled escalation processing;
- Redis-backed distributed cache with process-local fallback.

### Grievance.Api

Acts as the composition root and HTTP boundary:

- Minimal API route groups;
- request validation and response envelopes;
- exception, CSRF, CORS, rate-limit, security-header, and cache-invalidation middleware;
- Scalar/OpenAPI;
- health endpoints;
- database CLI commands;
- optional frontend static-file fallback.

### Grievance.ApiTests

Provides a sequential black-box API runner that starts an isolated API and SQLite database, logs in as each required role, persists cookies and CSRF state automatically, validates workflow state changes, downloads generated files, and enforces complete route-manifest coverage.

## Dependency direction

```text
Grievance.Domain
    ↑
Grievance.Persistence
    ↑
Grievance.Application
    ↑
Grievance.Infrastructure
    ↑
Grievance.Api

Grievance.ApiTests -> running Grievance.Api process over HTTP
```

`Grievance.Application` currently references the persistence project for the explicit SQL-based compatibility layer. This is intentional for the conversion: replacing mature source SQL with artificial repository abstractions would increase schema and behavior drift. Framework and integration implementations remain outside the API project.

## Security decision pipeline

```text
authenticated session
  -> active account reload
  -> active database role/permission reload
  -> protected identity policy
  -> organisation and jurisdiction scope
  -> grievance object access
  -> workflow transition validation
  -> transactional action
```

The protected administrator role is identified through `roles.is_protected`; authorization never relies on its mutable display name.

## Transaction boundaries

Workflow operations update the grievance, history, transfer/escalation records, remarks, and related state through explicit SQLite transactions. Notifications are written through the notification/outbox service and delivered independently so an external SMS or email failure does not roll back the grievance action.

## Caching

Public lookup data is cached through `ICacheService`. The infrastructure implementation uses Redis when enabled and reachable, keeps a short process-local copy for fast repeat reads, and degrades safely when Redis is unavailable. Administration mutations invalidate the affected lookup key.
