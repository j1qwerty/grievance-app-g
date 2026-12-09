# Mobile client session contract

Native clients send `X-Client-Platform: mobile` during sign-in, refresh, and logout. The public and staff authentication URLs remain the same as the browser API. This opt-in header changes token transport only; it does not change authentication checks, role permissions, case assignment, jurisdiction scope, workflow transitions, audit writes, or notifications.

## Sign in

Citizen flow: request OTP as usual, then verify with the platform header.

```http
POST /api/v1/public/auth/verify-otp
X-Client-Platform: mobile
Content-Type: application/json

{"mobile":"9876543210","otp":"123456","fullName":"Ankit Demo Citizen"}
```

Staff sign-in continues to use `POST /api/v1/auth/login` with `{ "username": "lucknow.officer", "password": "..." }` and the same header.

Both mobile sign-in responses include `data.session`:

```json
{
  "accessToken": "<short-lived JWT>",
  "refreshToken": "<rotating opaque token>",
  "accessTokenExpiresInSeconds": 86400,
  "refreshTokenExpiresInSeconds": 604800
}
```

Use `Authorization: Bearer <accessToken>` for protected calls. Existing endpoints already accept bearer authentication; bearer mutations do not need the browser double-submit CSRF token. Existing web clients without the platform header continue to receive their access, refresh, and CSRF cookies and do not receive tokens in the response body.

## Refresh and logout

```http
POST /api/v1/auth/refresh
X-Client-Platform: mobile
Content-Type: application/json

{"refreshToken":"<current refresh token>"}
```

Refresh returns a replacement access and refresh token pair. The previous refresh token is revoked in the same transaction. Persist the replacement refresh token before discarding the old one. Store it only in platform secure storage (iOS Keychain / Android Keystore).

```http
POST /api/v1/auth/logout
X-Client-Platform: mobile
Authorization: Bearer <access token>
Content-Type: application/json

{"refreshToken":"<current refresh token>"}
```

Logout revokes the refresh token. It is safe to clear the local session even if the network request fails, though server-side revocation then cannot be confirmed.

## CORS and deployment

The API CORS policy permits the `X-Client-Platform` header. Add the app origin to `CORS_ORIGINS`; with the included Capacitor scheme settings the local app origin is `https://localhost`. For example: `CORS_ORIGINS=https://portal.example.gov.in,https://localhost`. Keep the allow-list explicit in production and serve the API over HTTPS. The Vite mobile development origin is `http://localhost:5176` and is included in the non-production defaults.

## API additions deferred

The mobile starter does not register push devices. Add APNs/FCM device registration, removal, preferences, and a configured push delivery provider when push notifications are commissioned. No grievance business endpoint or domain transition is added for the initial mobile app.
