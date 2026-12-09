# Full API Flow Test Guide

The `Grievance.ApiTests` project is an executable black-box integration test runner. It exercises the API through HTTP in a real persisted workflow rather than calling endpoint methods directly.

## What the runner tests

The flow is intentionally sequential because later workflow APIs require data produced by earlier steps.

1. **Anonymous/service checks**
   - Liveness and readiness
   - OpenAPI JSON
   - Scalar reference page
   - Public lookup payload and cached repeat request
2. **Public citizen**
   - OTP request and verification
   - Automatic storage of access, refresh, and CSRF cookies
   - Current session and public dashboard
   - Grievance list, creation, detail, update, timeline, tracking, document upload/download, and reopen
   - Notification list, unread count, read-one, and read-all
   - Refresh rotation and logout
3. **Grievance officer**
   - Internal login and current session
   - Internal lookups and dashboard
   - Assigned queues and case detail/history
   - Status update, internal/public remarks, document upload/download, and citizen-update acknowledgement
   - Transfer request
   - Resolution submission for review
   - Profile update and password change
   - Logout, login using the changed password, restore the original seed password, refresh, and logout
4. **District manager**
   - Jurisdiction queue
   - Transfer-request eligible assignees
   - Transfer approval and reassignment
5. **Reviewer**
   - Review a submitted resolution and approve it
6. **Protected super administrator**
   - All configuration list/create/update APIs
   - Users, roles, permissions, manager and assignee lookups
   - Helpdesk case creation
   - Assignment, direct transfer, escalation, and closure
   - Case queues, reports, CSV/XLSX/PDF exports, audit logs, notifications, and manual automatic-escalation job trigger
   - Refresh and logout

The runner maintains a route-coverage manifest. It fails when any expected HTTP method/path mapping is not exercised.

## Requirements

- .NET 10 SDK
- The packages referenced by `Grievance.sln`
- Redis is optional for the standard test run. The runner disables distributed caching unless `CACHE_ENABLED=true` is supplied

## Recommended run

From `backend-dotnet/`:

```bash
dotnet restore Grievance.sln
dotnet build Grievance.sln -c Debug
dotnet run --project Grievance.ApiTests
```

The test runner will:

- start the API on `http://127.0.0.1:4199`;
- create an isolated SQLite database at `.test-artifacts/grievance.e2e.sqlite`;
- create isolated uploaded-file storage under `.test-artifacts/storage`;
- enable development OTP return and the development file-scanner adapter;
- preserve HTTP cookies and the CSRF token automatically for every role session;
- save only **masked** session-cookie values under `.test-artifacts/sessions` for troubleshooting;
- terminate the API process when the flow finishes.

Real access tokens and refresh tokens are not printed or written in plain text.

## Run with Redis

Start Redis first:

```bash
docker compose up -d redis
```

Then run:

```bash
CACHE_ENABLED=true \
REDIS_CONNECTION='localhost:6379,abortConnect=false' \
dotnet run --project Grievance.ApiTests
```

PowerShell:

```powershell
$env:CACHE_ENABLED = "true"
$env:REDIS_CONNECTION = "localhost:6379,abortConnect=false"
dotnet run --project Grievance.ApiTests
```

This run enables Redis explicitly. If Redis becomes unavailable after startup, the cache service continues with the process-local in-memory layer.

## Test an already-running API

Start the API yourself:

```bash
dotnet run --project Grievance.Api
```

Run the test against it without spawning another process:

```bash
dotnet run --project Grievance.ApiTests -- \
  --start-api false \
  --base-url http://127.0.0.1:4000
```

Equivalent environment variables:

```text
TEST_START_API=false
TEST_BASE_URL=http://127.0.0.1:4000
```

The existing API must be in development mode with the seed data applied and `DEV_RETURN_OTP=true`.

## Show API process logs

```bash
TEST_SHOW_API_LOGS=true dotnet run --project Grievance.ApiTests
```

PowerShell:

```powershell
$env:TEST_SHOW_API_LOGS = "true"
dotnet run --project Grievance.ApiTests
```

## Reset only the normal development database

The E2E runner does not use the normal development database. To reset the normal database separately:

```bash
dotnet run --project Grievance.Api -- db:reset
```

## Expected success output

The final lines should include:

```text
Endpoint coverage: <count>/<count> expected routes executed.
All sequential role flows completed successfully.
```

Any non-success API response, missing authentication cookie, invalid JSON response, empty exported file, incomplete route coverage, or failed workflow transition causes a non-zero process exit code.
