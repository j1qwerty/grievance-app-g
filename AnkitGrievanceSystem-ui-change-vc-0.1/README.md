# Repo entry — read README-v2.md for V2

Configurable grievance redressal workflow with a citizen portal (`/public`), an
operations portal (`/internal`) and an admin console (`/admin`).

## V2 — the current version

V2 is developed on the `v2` branch. The stack is the .NET API in
`backend-dotnet/` (ASP.NET Core, port 4000) plus the frontend in `web/`
(React + Vite, port 5175). The V1 Node API in `app/` is reference only and out
of scope for V2.

**Everything about V2 is in one place:** [`README-v2.md`](README-v2.md) — what
is done, what is next, the documentation map, the working rules and how to run
it locally.

## V1 (deployed on the shared VPS, reference only)

V1 is the implementation on `main`, still serving the existing stacks behind
nginx on `147.93.155.185`, and remains the compatibility reference for V2.

- V1 scope and background docs: [`docs/v1/`](docs/v1/)
- Node stack docs: [`app/README.md`](app/README.md)

Both V1 APIs implement the same `/api/v1` routes, cookie session model and
health endpoints (`/health/live`, `/health/ready`), served by nginx together
with the shared React client (`app/apps/web`).
