# Grievance Connect — Mobile Demo Workflow and Test Cases

## 1. Demo objective

Demonstrate a phone-first client for the existing grievance backend: a citizen signs in with OTP, files and tracks a grievance, then an officer uses the role-aware work queue and operations hub. The app calls existing `/api/v1` business endpoints. The only API behavior added for this client is an opt-in mobile session response; normal cookie sessions remain unchanged.

## 2. Prerequisites

- .NET backend running at `http://localhost:4000` and seeded with demo data.
- Set `DEV_RETURN_OTP=true` for a local/demo run only. OTP will be available in the response body.
- Run the mobile client from `mobile/` (`pnpm install`, `pnpm dev`) or build and sync a Capacitor platform.
- Import the collection and environment from `mobile/postman/` in Postman. Set `baseUrl` to the API origin and `sampleFilePath` to `backend-dotnet/docs/postman/sample-evidence.pdf`.
- Seed references used: Lucknow district `JUR_LUCKNOW`, pothole category `CAT_POTHOLE`, high priority `PRI_HIGH`; citizen demo mobile `9876543210`; officer username `lucknow.officer` (enter the locally configured demo password in Postman).

Avoid running the OTP collection repeatedly against one mobile number. The API allows five OTP requests per ten minutes per number. Use the seeded demo number or a test number permitted by your SMS setup.

## 3. Presenter walkthrough

| Step | Screen / action | Presenter narration | Expected result |
|---|---|---|---|
| 1 | Home | Explain submit, track, and three-step public workflow. | Clear entry points; tracking is available without a session. |
| 2 | Citizen OTP sign-in | Enter demo mobile, request OTP, verify it. | App receives bearer session because it sends `X-Client-Platform: mobile`; no cookie dependency for API calls. |
| 3 | Home and My cases | Show the citizen’s recent cases. | Public dashboard/case list is scoped to the signed-in citizen. |
| 4 | New grievance | Select district/category/priority, title, incident date/location, description, and optional evidence. | Required fields are validated; lookups come from the backend. |
| 5 | Submit | Submit the case and wait for any attachment scan. | API routes the grievance using existing rules and returns its reference. Uploaded file uses the existing quarantine/scan flow. |
| 6 | Case details | Open the submitted case. | Citizen sees public history only; no internal remarks or confidential staff files. |
| 7 | Track without sign-in | Enter the reference and verified mobile. | Same case is returned through the public tracking endpoint. |
| 8 | Officer sign-in | Sign in as `lucknow.officer`. | App loads role/permission data from `/auth/me`; unauthorized actions remain unavailable and backend permissions remain authoritative. |
| 9 | Staff navigation | Show Work, Operations, Alerts and Profile. Switch to Operations. | Staff sees a compact task-first navigation; Admin is absent. |
| 10 | Work queue | Switch between assigned, jurisdiction (if allowed), escalated, SLA warning, breached and all accessible cases. Open a grievance. | Each queue uses its existing scoped API route and the backend remains authoritative. |
| 11 | Operations hub | Open hearings, notices, file movement, repository, reports/MIS and any enabled legal/compliance area. | Entries are filtered by permissions and optional module flags; each view loads from its existing API. These module views are currently list/dashboard views. |
| 12 | Mark in progress | On an eligible case add an optional operational note and choose “Mark in progress”. | Existing status endpoint enforces valid transition, records history, audit, and citizen notification. |
| 13 | Sign out | Sign out from profile. | Mobile refresh session is revoked and tokens are cleared from app memory. |

## 4. Presentation test cases

| ID | Scenario | Steps / sample | Expected result |
|---|---|---|---|
| MOB-01 | Public lookups load | Launch app with API available. | Districts, categories and priorities load; form can be completed. |
| MOB-02 | OTP sign-in | Request OTP for `9876543210`, use response `debugOtp` in demo mode, verify. | `data.session.accessToken` and `refreshToken` returned; `/auth/me` succeeds with bearer token. |
| MOB-03 | New citizen registration | Use an unused test mobile; include a full name during OTP verification. | Citizen is created and signed in; name required for first-time registration. |
| MOB-04 | Invalid OTP | Submit an incorrect or expired code. | API returns unauthorized; app shows a recoverable error and does not open signed-in screens. |
| MOB-05 | Grievance required fields | Omit district/category/priority, use short title or description. | Client blocks submission and explains required input. |
| MOB-06 | Grievance creation | Use Lucknow, pothole category, high priority, realistic title and 20+ character description. | API returns created grievance/reference; it appears in My cases. |
| MOB-07 | Evidence attachment | Attach `sample-evidence.pdf` or a phone image before submission. | Existing document endpoint accepts upload and scan result; case submission remains visible. |
| MOB-08 | Citizen case privacy | Open case while signed in as citizen. | Only citizen-safe history/details render; internal-only staff note is absent. |
| MOB-09 | Public reference tracking | Enter created reference and same mobile without login. | Case is found; wrong mobile/reference shows a safe error. |
| MOB-10 | Officer queue and permission | Sign in as seeded officer and open assigned queue. | Only authorized work is returned; case detail loads through internal endpoint. |
| MOB-11 | Officer starts processing | On assigned/open case choose “Mark in progress”. | State becomes `IN_PROGRESS`; public timeline gains an update; audit/notifications use existing workflow. |
| MOB-12 | Refresh rotation | With mobile token session, call `/auth/refresh` with current refresh token and mobile header. | New access and refresh tokens returned; old refresh token cannot be reused. |
| MOB-13 | Logout revokes refresh | Call logout with current refresh token, then attempt refresh. | Logout succeeds; refresh fails as unauthorized. |
| MOB-14 | Non-mobile compatibility | Use existing web login/OTP without `X-Client-Platform`. | Response remains cookie-based and does not expose token body. |
| MOB-15 | API unavailable | Stop API, then load list or submit. | App reports a readable network error and remains navigable; no false success confirmation. |
| MOB-16 | Permission-aware operations | Sign in with roles that differ in module permissions. | Restricted operation cards are hidden; queue and API remain role-scoped. |
| MOB-17 | Optional module flags | Disable legal/compliance in system module settings and sign in. | Disabled modules do not appear; enabled modules require the corresponding view permission. |
| MOB-18 | Staff mobile navigation | Inspect bottom navigation and Operations hub on a phone-sized viewport. | Work, Operations, Alerts and Profile remain reachable; no admin feature is exposed. |

## 5. API map used by the mobile client

| Use | Existing API route |
|---|---|
| Public form lookups | `GET /api/v1/lookups/public` |
| OTP request / verify | `POST /api/v1/public/auth/request-otp`, `POST /api/v1/public/auth/verify-otp` |
| Staff password login / identity | `POST /api/v1/auth/login`, `GET /api/v1/auth/me` |
| Citizen cases / submission / detail / history | `GET, POST /api/v1/public/grievances`, `GET /api/v1/public/grievances/{id}`, `GET /api/v1/public/grievances/{id}/timeline` |
| Evidence | `POST /api/v1/public/grievances/{id}/documents` as multipart form (`documentType`, `file`) |
| Public tracking | `GET /api/v1/public/track/{referenceNo}?mobile={mobile}` |
| Officer queue / detail / status | `GET /api/v1/cases/assigned`, `GET /api/v1/cases/{id}`, `PATCH /api/v1/cases/{id}/status` |
| Mobile session refresh/logout | `POST /api/v1/auth/refresh`, `POST /api/v1/auth/logout` with `X-Client-Platform: mobile` |

### Mobile session contract

The opt-in `X-Client-Platform: mobile` header changes only how session credentials are returned. Login and OTP verification include `data.session` with `accessToken`, `refreshToken`, `accessTokenExpiresInSeconds`, and `refreshTokenExpiresInSeconds`. Refresh accepts `{ "refreshToken": "..." }`, rotates it, and returns the same session shape. Logout accepts the current refresh token and revokes it. Existing role checks, jurisdiction scoping, workflow transitions, notifications, audit, file scanning, and cookie sessions are unchanged.

## 6. Known demo boundaries

- The operations hub currently provides permission-filtered module entry and list/dashboard views. Complete web action parity still needs mobile forms for manager/reviewer decisions, helpdesk creation, hearing proceedings/orders, notice issue/delivery, file custody, repository upload/versioning, legal assignment/opinions, compliance ATR review, and report exports/schedules. Keep these workflow forms on web until their mobile implementation is delivered.
- Native credentials are held in memory, so restarting the app requires login. Add platform secure storage (iOS Keychain / Android Keystore) before production rollout.
- Push notifications need separate APNs/FCM device registration and delivery integration; this demo uses in-app API capabilities only.
- No backend draft or resumable upload endpoint is added. Drafts can be re-entered and the existing multipart upload path is used.
