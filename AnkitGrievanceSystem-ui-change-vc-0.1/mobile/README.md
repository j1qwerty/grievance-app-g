# Grievance Connect Mobile

Capacitor + React mobile frontend, kept separate from the existing `web/` client. The mobile shell provides citizen OTP access, public tracking, grievance submission with photo/document attachment, citizen case list and timeline, and a role-aware staff workspace.

## Navigation and current mobile scope

- **Citizens:** Home, My cases, Notifications, Profile. Submit and public tracking remain available from Home.
- **Staff:** Work, Operations, Alerts, Profile. Work includes assigned, jurisdiction (when permitted), escalated, SLA warning, SLA breached and all accessible queues.
- **Operations:** Hearings/cause list, notices, file movements, document repository, legal management, compliance, reports/MIS and helpdesk intake. Entries are filtered by the signed-in permissions; legal and compliance also follow `/system/modules` flags. Lists and dashboards use the existing API routes.
- **Case detail:** Citizens can review updates and attach evidence. Staff can open case details; the existing mobile status action starts work (`IN_PROGRESS`). Other staff workflows continue to be enforced by the API and still need dedicated mobile forms before the app can claim full action parity with the web client.

The separate workflow and demo cases are in [`docs/Mobile-Demo-Workflow-and-Test-Cases.md`](docs/Mobile-Demo-Workflow-and-Test-Cases.md). Admin screens are intentionally excluded from the mobile navigation.

## Local development

1. Start the .NET API on `http://localhost:4000` with demo seed data and `DEV_RETURN_OTP=true`.
2. From this folder run `pnpm install` and `pnpm dev`.
3. Open the Vite URL in a browser, or use the platform setup below.

The Vite server proxies `/api` to the local .NET API. For a phone on the same network or a native release build, set `VITE_API_URL` to the reachable API base, for example `https://demo.example.gov.in/api/v1` (see `.env.example`).

## Capacitor platforms

```sh
pnpm exec cap add android
pnpm exec cap add ios
pnpm build
pnpm exec cap sync
pnpm exec cap open android
```

Run `cap add ios` on macOS with Xcode installed. With the configured HTTPS localhost scheme, add `https://localhost` to the backend's production `CORS_ORIGINS` allow-list, and use HTTPS outside local development. The API CORS policy allows `X-Client-Platform`.

## Cloud Android APK release

The Android platform project is checked in at `android/`. GitHub Actions builds it on an Ubuntu runner, so contributors do not need the Android SDK installed locally. Releases are triggered only by pushing tags matching `mobile-v*`; ordinary branch pushes do not create a GitHub Release. The action uploads a debug APK to the Actions run and attaches it to the tag's GitHub Release.

The current tag build defaults to `http://147.93.155.185:8081` and adds `/api/v1`. You can override this with the repository Actions variable `MOBILE_API_URL` or the manual workflow's `api_url` input. Add `https://localhost` to the backend CORS allow-list for Capacitor Android requests.

**Temporary HTTP warning:** this demo build allows cleartext and mixed-content requests so its HTTPS WebView can call the supplied HTTP API. Login OTPs, access tokens, refresh tokens, and grievance data are not encrypted in transit and could be read or altered on the network. Use this only for temporary testing on a trusted network. Before production use, put the API behind HTTPS, change `MOBILE_API_URL` to the HTTPS address, and remove the Android cleartext/mixed-content allowances from `capacitor.config.ts`.

After configuration, a release can be created from a checkout with:

```sh
git tag mobile-v1.0.0
git push origin mobile-v1.0.0
```

The resulting `GrievanceConnect-1.0.0-debug.apk` can be downloaded from the GitHub Release and installed on an Android device. This debug APK is suitable for device testing; Play Store distribution needs a separately signed release build and signing-key management.

## Native authentication

Send `X-Client-Platform: mobile` on OTP verify, staff login, refresh, and logout. Sign-in responses then include a bearer access token and rotating refresh token under `data.session`; existing web clients that omit the header keep the cookie-only response. The API accepts bearer authorization on existing routes and skips CSRF checks for bearer-authenticated state changes.

This starter keeps the session in memory. Closing/restarting the app requires signing in again. Before production distribution, add a Keychain/Android Keystore vault and persist only the rotating refresh token there. Never move tokens to ordinary web local storage. Demo OTP values are shown only if the backend's `DEV_RETURN_OTP` mode is enabled; disable that setting in production.

## Production readiness

The operations area is a mobile navigation and read-view foundation; it does not yet reproduce every web workflow action. Before claiming full operational parity, add permission-gated forms for assignment, transfer, resolution/review/closure, hearing proceedings and orders, notice issue/delivery, file custody actions, repository uploads/versions, legal assignments/opinions, compliance ATR review, and report export/schedules. Push registration/delivery is not implemented because the backend has no APNs/FCM provider configured.
