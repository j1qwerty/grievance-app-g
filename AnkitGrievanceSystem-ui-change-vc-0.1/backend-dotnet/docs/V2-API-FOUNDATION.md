# V2 API Foundation

## Status

Phase 1 establishes the V2 runtime boundary and compatibility foundation.

The V2 backend is the ASP.NET Core implementation under:

`backend-dotnet/`

The V2 frontend is:

`web/`

The Node API at `app/apps/api/` is a V1 reference only.

## Runtime boundary

V2 uses:

`web -> /api/v1 -> backend-dotnet`

The existing `/api/v1` route prefix is intentionally retained so the copied V1 web client can transition to .NET without a simultaneous route-version migration.

## Existing .NET foundation carried into V2

The current .NET stack already provides the core platform capabilities required by Phase 1:

- ASP.NET Core 10
- modular multi-project solution
- explicit domain/application/persistence/infrastructure separation
- cookie-based access/refresh session flow
- CSRF protection
- dynamic role/permission authorization
- jurisdiction and object-level case access
- protected identity policy
- audit logging
- file validation/scanning/storage lifecycle
- notification/outbox processing
- caching with Redis option and local fallback
- rate limiting
- security headers
- health endpoints
- OpenAPI + Scalar outside production
- compatibility with the V1 route and response contract

## Phase 1 frontend boundary

The final V1 React application is copied from:

`app/apps/web/`

to:

`web/`

The V1 source stays unchanged.

The V2 web build must not require the Node API.

## API contract rules

For endpoints reused by the V1 frontend:

- retain route paths and HTTP methods unless a breaking change is explicitly approved;
- retain response/error envelope semantics;
- retain authentication and CSRF cookie/header behavior;
- retain permission codes and server-side scope enforcement;
- retain public/internal timeline visibility rules;
- retain transfer and escalation semantics;
- retain report/export contract where the V2 scope uses it;
- document deliberate deviations.

## Environment/configuration

V2 development and CI must not depend on committed secrets.

Use environment configuration for:
- API URL;
- database/storage paths;
- cookie/security configuration;
- CORS;
- Redis;
- notification provider configuration;
- upload limits;
- Webex credentials when Phase 3 integration is implemented.

## Phase 1 completion criteria

- `web/` contains the final V1 frontend baseline.
- .NET is the only V2 backend.
- V2 CI builds the .NET solution.
- V2 CI installs the web app from its committed lockfile and runs typecheck, lint, test and build.
- The V2 web app keeps the existing design and application-shell structure.
- No V2 feature development continues in the Node API.
- The API contract and compatibility rules are documented.

## Next phase

Phase 2 will complete and validate the Grievance / CCMS flow against the .NET API before Case & Hearing work begins.