# Grievance V2 Web

This is the V2 frontend, copied from the final V1 application at `app/apps/web`.

## Development

```bash
pnpm install
pnpm dev
```

The application uses `VITE_API_URL` for the API base URL. V2 uses the .NET API.

## Validation

```bash
pnpm typecheck
pnpm lint
pnpm test
pnpm build
```

## Organization

- `src/pages/public` — citizen-facing modules
- `src/pages/internal` — operational modules
- `src/pages/admin` — administration/configuration
- `src/components` — shared UI
- `src/api` — API client, endpoints and types
- `src/auth` — authentication and route guards
- `src/i18n` — English/Hindi
- `src/theme` — theme system

New V2 modules must remain organized under the public/internal/admin boundaries and use the existing V1 design patterns.

This application is the V2 working copy. Do not edit `app/apps/web` for V2 work.

CI runs on Node.js 22 and pnpm 10.13.1. It installs from the committed
`pnpm-lock.yaml` with `--frozen-lockfile` and then runs `pnpm check`
(typecheck, lint, test, build), so all four must pass before a change lands on
`v2`.
