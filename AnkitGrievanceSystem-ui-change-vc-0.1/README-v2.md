# Grievance V2 — start here

V2 is the current version, developed on the `v2` branch from the final V1
implementation on `main`. The team can understand what is done, what is next,
how to run it and what the rules are by reading this file top to bottom.

## The stack

| Part | Code | Stack | Port (dev) |
| --- | --- | --- | --- |
| API | `backend-dotnet/` | ASP.NET Core (.NET 10) | 4000 |
| Web client | `web/` | React + Vite + TanStack Query | 5175 |

The V1 Node API (`app/apps/api`) and everything under `app/` are **reference
only and out of scope for V2** — no V2 feature work goes there and it is not
kept in step with the .NET stack. Two consequences that still need care
(`docs/instructions.v2.md` §2):

- The node stack shares Redis, the SQL Server instance and the database schema.
  A change to any of those must not break it, and a shared resource that moves
  must move for it in the same change.
- `web/` is shared between the node stack and the .NET stack. A frontend change
  for V2 must stay backward-compatible with a server that does not implement the
  new feature.

## Where the work stands

### Done

- The V2 API is implemented across all modules on the `v2` branch
  ([`docs/plan-v2.md`](docs/plan-v2.md) has the per-module scope and phase
  plan).
- The end-to-end flow suite executes **162/162 routes** green on SQLite and on
  a live SQL Server (Stage 2 dialect work and verification record are in
  `docs/plan-v2.md`).
- The frontend in `web/` is the V2 working copy of the final V1 application.

**Gate:** production deployments still run SQLite. Do not enable SQL Server in
a deployment as part of this work — the gate is recorded in
`docs/plan-v2.md` Stage 2.

### Next

[`TODO-2026-10-22-162600-hangfire-signalR.md`](TODO-2026-10-22-162600-hangfire-signalR.md)
is the active work plan — Hangfire, SignalR and Redis isolation, with every
decision recorded (updated 2026-10-28). The order:

1. §4.1 — a dedicated Redis instance for grievance on the shared VPS (PMWDS
   stacks keep the existing one).
2. §4.2 — the SignalR backend: hub and groups, CSRF middleware exemption, the
   mandatory `Origin` check.
3. §4.3 — Hangfire against the dedicated `grievance-v2-hangfire` MSSQL
   database, replacing `SchedulerService`.
4. §4.4 — frontend realtime, delegated with the self-contained prompt in §7.

Section 9 lists the single open question left: the production cutover date,
which requires a new VPS (4 vCPU / 8 GB minimum, facts in §2.1 of that
document).

## Read before development

In this order:

1. [`docs/plan-v2.md`](docs/plan-v2.md) — scope, phases, verification record
   and gate.
2. [`docs/v2-features-and-patterns.md`](docs/v2-features-and-patterns.md) —
   feature inventory and implementation patterns.
3. [`docs/instructions.v2.md`](docs/instructions.v2.md) — the full working
   rules.

When a requirement is unclear, inspect V1 on `main` first, assess the blast
radius, and ask for clarification before changing business behaviour.

## The rules in short

Full detail lives in [`docs/instructions.v2.md`](docs/instructions.v2.md);
these are the ones most commonly needed:

- **Branch:** all V2 work is on `v2`. Working paths: `backend-dotnet/` and
  `web/`.
- **Do not modify** `app/apps/web` or `app/apps/api` for V2. Do not delete
  them either.
- **Preserve** the V1 design, route organization, reusable UI patterns,
  authorization model, localization (English/Hindi), theme system and
  interaction style.
- **Public/internal/admin separation** is mandatory: citizen-facing modules
  under `web/src/pages/public`, operational under `internal`, configuration
  under `admin`.
- **Optional modules** — Advocate / Legal Adviser Management and Compliance &
  Contempt — are implemented but start disabled, and can be enabled only by a
  protected system administrator in System Settings. Disabling them does not
  disable core case/hearing, notice or shared document workflows.
- **Scope composition:** assigned scope and jurisdiction scope are
  alternatives, not cumulative — `AssertAccess` and the list projection must
  agree (`docs/instructions.v2.md` §16a).
- **V1 compatibility:** preserve route meaning, permission semantics, status
  names, public/internal separation, data visibility and notification
  behaviour. If V2 conflicts with V1, recommend the least disruptive fix and
  ask before a breaking change.

## Documentation map

Everything else is one of these files; there is deliberately no fourth place to
look.

**Plan and status**

| Doc | Covers |
| --- | --- |
| [`docs/plan-v2.md`](docs/plan-v2.md) | Per-module scope, phases, what has been verified, the SQL Server gate |
| [`TODO-2026-10-22-162600-hangfire-signalR.md`](TODO-2026-10-22-162600-hangfire-signalR.md) | The active Hangfire/SignalR/Redis work, decisions and sequencing |
| [`docs/instructions.v2.md`](docs/instructions.v2.md) | The complete working rules |
| [`docs/v2-features-and-patterns.md`](docs/v2-features-and-patterns.md) | Features and patterns |

**Backend — `backend-dotnet/`**

| Doc | Covers |
| --- | --- |
| [`backend-dotnet/README.md`](backend-dotnet/README.md) | Requirements, configuration, run, database commands, publish |
| [`backend-dotnet/docs/SETUP.md`](backend-dotnet/docs/SETUP.md) | Local setup, production guardrails, document integrity checks |
| [`backend-dotnet/docs/ARCHITECTURE.md`](backend-dotnet/docs/ARCHITECTURE.md) | Solution layout, dependencies, security-decision pipeline, transactions |
| [`backend-dotnet/docs/ENDPOINTS.md`](backend-dotnet/docs/ENDPOINTS.md) | The `/api/v1` endpoint inventory |
| [`backend-dotnet/docs/VALIDATION.md`](backend-dotnet/docs/VALIDATION.md) | The flow suite and how the implementation is validated |
| [`backend-dotnet/docs/V2-API-FOUNDATION.md`](backend-dotnet/docs/V2-API-FOUNDATION.md) | The V2 runtime boundary and API contract rules |
| [`backend-dotnet/docs/API-COMPATIBILITY.md`](backend-dotnet/docs/API-COMPATIBILITY.md) | Intentional implementation differences from V1 |
| [`backend-dotnet/docs/MIGRATION-NOTES.md`](backend-dotnet/docs/MIGRATION-NOTES.md) | Database and authentication conversion decisions |

**Frontend — `web/`**

| Doc | Covers |
| --- | --- |
| [`web/README.md`](web/README.md) | Development, validation, folder organization, CI |

**Deploy**

| Doc | Covers |
| --- | --- |
| [`deploy-grievance-v2.ps1`](deploy-grievance-v2.ps1) | V2 deployment; per-stack `DbKind` (`mssql` or `sqlite`) |
| [`deploy-grievance-v1.ps1`](deploy-grievance-v1.ps1) | V1 deployment, still serving the existing stacks on the shared VPS |

V1 background docs (scope, diagrams, phase notes) live under
[`docs/v1/`](docs/v1/) and the Node stack's docs are [`app/README.md`](app/README.md)
— for reference and V1-compatibility questions only.

## Run it locally

Backend (see [`backend-dotnet/README.md`](backend-dotnet/README.md) for the
configuration):

```powershell
cd backend-dotnet
dotnet run --project Grievance.Api -- db:init     # fresh database
dotnet run --project Grievance.Api -- db:seed
dotnet run --project Grievance.Api                # serves /api/v1 on port 4000
```

Frontend (proxies `/api` to `http://localhost:4000`):

```powershell
cd web
pnpm install
pnpm run dev                                          # http://localhost:5175
```

### Verify before you commit

The backend flow suite must stay green on SQLite:

```powershell
cd backend-dotnet
dotnet build Grievance.sln -c Release --no-incremental
dotnet run -c Release --project Grievance.ApiTests --no-build
python -m unittest discover -s scripts -p 'test_*.py'
```

The flow suite must print the endpoint coverage line (`162/162 expected routes
executed`) and the sequential role-flow line, and the Python suite must end
`OK (skipped=1)`.

The frontend gate (CI runs the same thing):

```powershell
cd web
pnpm check     # typecheck + lint + test + build
```
