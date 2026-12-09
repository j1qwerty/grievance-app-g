# TODO — Hangfire, SignalR, and the Redis fix (grievance v2)

Created: 2026-10-22 16:26 CEST
Branch: `v2`
Status: **not started**
Applies to: `backend-dotnet` (.NET 10), `web` (React + Vite)

This document records the work required to put Hangfire, SignalR and a properly isolated Redis
in place. It is written so that a backend agent can start immediately, and so that a separate
frontend agent can be given the prompt in section 7 without needing to read the rest of this file.

---

## 0. How to read this

- Section 1 is the **verified current state**. Every statement in it was checked against the
  running system on 2026-10-22. Do not re-derive it; do not trust a comment that contradicts it.
- Section 2 is the **target topology**.
- Section 3 lists the **decisions** that have to be made, each with a recommendation.
- Section 4 is the **work items**, in dependency order, each with acceptance criteria.
- Section 7 is a **self-contained prompt for the frontend agent**. Hand it over as-is.
- Section 9 lists the **traps**. Read that before touching the auth or the CSRF middleware.

Ground rules that apply to everything here are in `docs/instructions.v2.md` (§16g on database
providers) and in `docs/plan-v2.md`. In particular:

- A change that silently produces wrong data is worse than a change that refuses.
- Do not enable SQL Server in any deployment. The provider is verified but still gated.
- Never commit credentials. On the VPS they live in root-only files under `/root/pmwds-secrets/`.

---

## 1. Verified current state

### 1.1 Redis

One Redis server is shared by **six services** on the current VPS, at `127.0.0.1:6379`.

| Service | Redis setting | Source |
|---|---|---|
| `pmwds-mssql.service` | `ConnectionStrings__Redis=127.0.0.1:6379` | env file |
| `pmwds-sqlite.service` | `ConnectionStrings__Redis=` (empty — disabled) | env file |
| `pmwds-v1.service` | `ConnectionStrings__Redis=127.0.0.1:6379` | env file |
| `recordroom-api.service` | `Redis__ConnectionString=127.0.0.1:6379,abortConnect=false` | env file |
| `grievance-dotnet.service` | `REDIS_CONNECTION="127.0.0.1:6379,abortConnect=false"`, `REDIS_INSTANCE_NAME="grievance-dotnet:"` | `/etc/grievance/grievance-dotnet.env` |
| `grievance-node.service` | `REDIS_CONNECTION="127.0.0.1:6379,abortConnect=false"`, `REDIS_INSTANCE_NAME="grievance-node:"` | `/etc/grievance/grievance-node.env` |

Server configuration, as checked on the VPS:

```
bind                 127.0.0.1 + ::1  (loopback only — not publicly exposed)
port                 6379
requirepass          (unset)
maxmemory            268435456 (256 MB)
maxmemory-policy     allkeys-lru
appendonly           no
save                 3600 1 300 100 60 10000   (RDB snapshots only)
```

**Why this must be fixed.** `allkeys-lru` on a shared server means any one product can evict
another's keys. That is survivable for a cache, but it is not survivable for a job queue: losing a
key means losing a job. The `grievance-dotnet:` / `grievance-node:` instance-name prefixes keep
key *names* apart, but they do nothing about eviction, and they do not stop a product that uses a
different prefix scheme (`pmwds-*`, `recordroom-*`) from colliding on a prefixless key. There is
also no password, so anything that reaches the loopback interface can read and flush every
product's cache. `dbsize` was `0` at the time of checking, which only means the keys had expired
(300s TTL), not that the server is idle.

### 1.2 Background jobs

There is **no job queue**. `Grievance.Infrastructure/Background/SchedulerService.cs` is an
in-process `BackgroundService` built on Cronos that runs three jobs on one loop:

| Job | Schedule | Notes |
|---|---|---|
| `escalation.RunAutomaticEscalation()` | `AUTO_ESCALATION_CRON` (deployed as `*/5 * * * *`) | |
| `notifications.ProcessOutboxAsync()` | every 1 minute | delivers queued notifications |
| `compliance.ProcessScheduledWork()` | every 5 minutes | skipped when the optional compliance module is disabled |

Consequences:

- No persistence. A restart loses the schedule; because all three are recurring that is survivable.
- **No mutual exclusion.** Two API instances run the auto-escalation job twice. This is recorded
  as a known issue in `docs/plan-v2.md` Stage 2.
- The jobs run in the web process, so a slow job competes with request handling.
- There is already a manual trigger for the first job:
  `POST /api/v1/admin/jobs/automatic-escalation/run`, which calls
  `escalation.RunAutomaticEscalation()` **inline**. When Hangfire lands, the manual endpoint and
  the scheduled job must run the *same* code path, or the two will drift.

### 1.3 Realtime updates

There is **no realtime transport**. No SignalR, no WebSocket, no Server-Sent Events. The frontend
polls:

| Where | Current behaviour |
|---|---|
| `web/src/components/NotificationBell.tsx` | `refetchInterval: 30_000` |
| `web/src/pages/internal/InternalDashboardPage.tsx` | `refetchInterval: 60000` |
| `web/src/pages/internal/NotificationsPage.tsx` | `refetchOnWindowFocus: true` |

`web/src/app/providers.tsx` sets TanStack Query defaults of `staleTime: 30000` and
`refetchOnWindowFocus: false`.

### 1.4 Authentication — this is the part that constrains the SignalR design

There is **no ASP.NET Core authentication middleware**. `AuthService.RequireActor` reads the
token itself:

```csharp
var token = Bearer(context.Request) ?? context.Request.Cookies["access_token"];
```

and validates it with `JwtService`. `AdminPolicy` then does the permission checks. Nothing calls
`AddAuthentication`, `AddCookie` or `UseAuthentication`.

Cookies are set in `Grievance.Infrastructure/Security/SessionService.cs`:

| Cookie | HttpOnly | Purpose |
|---|---|---|
| `access_token` | **yes** | JWT for internal and public actors |
| `refresh_token` | **yes** | JWT refresh |
| `csrf_token` | **no** | compared against the `X-CSRF-Token` header by `CsrfMiddleware` |

`CsrfMiddleware` rejects any non-`GET`/`HEAD`/`OPTIONS` request that carries an auth cookie
unless either the `Authorization` header starts with `Bearer `, or the `X-CSRF-Token` header
matches the `csrf_token` cookie.

**The consequence, which is the single most important fact in this document:** the browser
`WebSocket` API cannot set custom headers. A SignalR handshake therefore cannot carry
`X-CSRF-Token`, and `access_token` is `HttpOnly` so JavaScript cannot read it to build a
`Bearer` header. The `negotiate` call is a `POST` and carries the auth cookies, so **it will be
rejected by `CsrfMiddleware` as it stands.**

The decision, made on 2026-10-22, is to **change `CsrfMiddleware` to exempt the hub path** and
compensate with a server-side `Origin` check on every hub connection. Section 4.2.3 has the
detail. The exemption must be narrow, and the `Origin` check is what makes it safe, because the
browser does not apply the CORS policy to a WebSocket handshake at all.

### 1.5 CORS and the dev proxy

`Grievance.Api/Program.cs`:

```csharp
policy.SetIsOriginAllowed(origin => appOptions.CorsOrigins.Contains(origin, ...))
      .AllowCredentials().AllowAnyMethod()
      .WithHeaders("Content-Type", "Accept", "Authorization", "X-CSRF-Token", "X-Correlation-ID");
```

`Authorization` is already an allowed header, which is what makes the recommended SignalR token
approach work.

`web/vite.config.ts` proxies **only** `/api`:

```ts
server: { port: 5175, proxy: { '/api': { target: 'http://localhost:4000', changeOrigin: true } } }
```

A hub at `/hubs/...` is therefore **not** proxied in development and will 404 from the Vite dev
server unless the proxy is extended (section 7 covers this).

### 1.6 Ports

| Service | Port | Source |
|---|---|---|
| .NET API | 4000 | `backend-dotnet/.env` → `HOST=0.0.0.0`, `PORT=4000` |
| Web (Vite) | 5175 | `web/vite.config.ts` → `server.port` |
| Redis | 6379 | shared; see 1.1 |
| ClamAV (optional) | 3310 | `CLAMAV_PORT` in `.env` |
| Flow test harness API | 4199 | `Grievance.ApiTests/TestHost.cs` |

Note `backend-dotnet/.env` sets `CORS_ORIGINS=http://localhost:5173`, but the frontend actually
serves on **5175**. It works today only because the browser calls `/api` through the Vite proxy, so
the request is same-origin and CORS never applies. When the hub is added it is *not* same-origin
unless it is proxied the same way, and the allowed origin list must include 5175.
`AppOptions.FromEnvironment` already defaults to `http://localhost:5173,http://localhost:5175`.

### 1.7 Database state relevant to Hangfire

The deployed v2 stack still runs on **SQLite**
(`/var/lib/grievance-dotnet/database/grievance.sqlite`), and SQL Server is verified but not
enabled anywhere. The SQL Server port only became green on 2026-10-22; see `docs/plan-v2.md`
Stage 2 and the commits `79ddcd8`, `86af7f6`.

---

## 2. Target topology

### 2.1 Final production — one VPS per project

Each product gets its own VPS and therefore its own Redis, its own SQL Server and its own
deployment. The grievance VPS will carry:

```
grievance-v2-api        :4000     the .NET API, behind nginx on :8080
grievance-v2-web                  static build of web/, served by nginx
redis                   :6379     dedicated, this project's only Redis
sqlserver               :1433     dedicated, this project's only SQL Server
```

#### Audit of the shared host, 2026-10-28

Checked with `ssh contabo`, because "which VPS and when" needs facts rather than a guess. The
shared host is Contabo `vmi3609364`:

- 4 cores, 8 GB RAM (3.8 GB used, ~4.1 GB available), 96 GB disk with 12 GB used, load between
  0.35 and 0.78 over 9 days of uptime. CPU and disk are not the constraint. **RAM is.**
- What the used RAM is made of: `sqlservr` at **1.75 GB**, six `dotnet` processes between
  100 MB and 425 MB (grievance-dotnet, pmwds-mssql, pmwds-sqlite, pmwds-v1, recordroom-api and
  one more), `grievance-node` at ~150 MB — and a `mysqld` at 400 MB with `php-fpm` processes
  beside it, because the main website is a separate PHP/MySQL application sharing the box.
  The five known stacks are not alone on this host.
- nginx fronts `pmwds`, `pmwds-v1`, `grievance-dotnet`, `grievance-node` and the main
  `dharmaatribe` domain.
- The MSSQL instance already carries `grievance-v2`, `grievance-v2-e2e`, `PMWDS`,
  `PMWDS_Hangfire`, `pmwds-v1`, `pmwds-v1_Hangfire` and `RecordRoom`. The two `*_Hangfire`
  databases are the house pattern 3.1 follows, already in production use on this box.
- Redis on 6379 has the 256 MB cap and `allkeys-lru` described in 1.1, and is currently
  **completely empty** (`dbsize` 0), despite six services pointing at it with
  `abortConnect=false`. The isolation problem is latent rather than live today, and it stays
  latent only while nothing is cached — which is exactly why it is dealt with in 4.1 now,
  before the first real cache.

**Which VPS: not this one (accepted 2026-10-28).** An 8 GB host at 3.8 GB used is already
carrying five application stacks, a PHP site with its own MySQL, and 1.75 GB of SQL Server.
Adding grievance v2 production on top means two SQL Server engines, each wanting roughly 2 GB,
on one 8 GB box that also hosts everything else. It fits on paper and behaves badly under
memory pressure, which is the failure mode that surfaces in every service on the machine at
once.

**Spec for the grievance VPS: 4 vCPU / 8 GB RAM minimum, 60 GB+ disk.** With only one SQL
Server engine on the machine, that size gains the headroom this host cannot give. The `e2e`
scratch databases are not provisioned there.

**When: at the v2 production cutover, not before.** Nothing in 4.1–4.4 requires the new host —
the interim Redis isolation in 2.2 is what buys the time until it exists. The trigger for
provisioning is v2 going to production, which coincides with the SQL Server provider gate at
the top of this document. The cutover date itself remains a business decision; the technical
side of the move is 4.5.

One cleanup on the shared host: `grievance-v2-e2e` is test scratch and should be reset or
dropped after each run rather than left to accumulate alongside production databases.

### 2.2 Interim — the shared VPS, now

We cannot wait for separate VPSs, so the shared VPS has to carry the same shape as closely as it
can. The practical way to do that is **a separate Redis instance per project**, not a separate
logical database on the shared one.

> Redis logical databases (`SELECT 1`) are **not** isolation. They share one memory budget, one
> `maxmemory-policy` and one eviction domain, so `allkeys-lru` on `db 3` can still evict a key
> from `db 1`. Only a separate `redis-server` process with its own `maxmemory` and policy gives
> the isolation that the final per-project VPS will have.

So on the shared VPS, add a dedicated instance for grievance, and leave the PMWDS group on the
instance it already uses:

```
# PMWDS group - unchanged, keeps sharing the existing instance
6379   pmwds-mssql, pmwds-sqlite, pmwds-v1, recordroom-api

# grievance - its own instance
6380   grievance-dotnet, grievance-node
       dir          /var/lib/redis-grievance
       requirepass  <generated, root-only>
       maxmemory    256MB, policy chosen per 3.2
       databases    db0 cache, db1 signalr backplane, db2 hangfire (if Redis storage is chosen)
```

This is the split that was decided: **everything PMWDS-related keeps sharing one instance, and
grievance gets its own.** It keeps the shared server's 256 MB budget untouched for the PMWDS
group, and it means moving to a per-project VPS later is a port and a password change rather than
a redesign.

`grievance-node` is on the same instance as `grievance-dotnet` because it is the same platform
(see 4.5 on the node stack being out of scope for V2 feature work — it still shares the
infrastructure).

### 2.3 What this does to the "Redis is optional" model

Today Redis is optional and degrades silently: `Program.cs` registers
`AddStackExchangeRedisCache` only when `CACHE_ENABLED` is true and `REDIS_CONNECTION` is
non-empty, and `HybridCacheService` catches every Redis exception and falls back to the
process-local `IMemoryCache`. That is a deliberate and good property for a cache.

It stops being true for the other two features:

- **SignalR** needs Redis only as a **backplane**, and only when there is more than one API
  instance. On a single instance the in-process transport is enough.
- **Hangfire** needs a **storage** that is not optional at all. If that storage is Redis, Redis
  becomes a hard dependency of every scheduled job.

Decided: the storage is SQL Server in the dedicated `grievance-v2-hangfire` database (3.1), so
Redis stays optional for the cache and the backplane, exactly as written above.

---

## 3. Decisions to make before writing code

### 3.1 Hangfire storage: **SQL Server**, not Redis

**Recommendation: use SQL Server, in a separate `grievance-v2-hangfire` database.**

Reasons:

- PMWDS already does exactly this on this infrastructure: `PMWDS_Hangfire.mdf` and
  `pmwds-v1_Hangfire.mdf` are Hangfire storage databases. Following the house pattern is one
  fewer novel thing on this box.
- The SQL Server port is verified and the flow suite passes against it, so the storage engine is
  the one we actually trust.
- Job state in Redis is subject to the same eviction pressure as the cache. A `noeviction`
  policy on a shared instance is a footgun; a dedicated SQL Server database is not.
- Redis as job storage also wants `appendonly yes` and a much larger `maxmemory` than a cache.

Consequence: Redis stays **optional for the cache** and is **required only for the SignalR
backplane**, which is only needed at more than one instance. That preserves the graceful
degradation that exists today.

If SQL Server storage is rejected, the fallback is `Hangfire.RedisStorage` on `db2` of the
dedicated instance, with `maxmemory-policy noeviction` and `appendonly yes` set on that instance
and **not** shared with the cache database of the same instance — which means the cache and the
job queue need two separate instances, not two logical databases. Decide this before starting.

### 3.2 Redis eviction policy per instance

**Recommendation: `allkeys-lru` on the cache, `noeviction` on the job store.**

With SQL Server as the Hangfire storage (3.1), one instance is enough and `allkeys-lru` is
correct for it: the cache is disposable and the memory is bounded.

If the Redis-storage fallback is ever taken, the job store must be a **separate instance** with
`maxmemory-policy noeviction`, because an evicted job key is a lost job and `noeviction` turns
that into a loud write failure instead.

### 3.3 Which Redis instance does the SignalR backplane use?

**Recommendation: `db1` of the dedicated grievance instance.**

The backplane uses pub/sub, which `maxmemory` eviction does not affect, but it does keep a small
number of keys. Keeping it off `db0` makes the cache flushable without touching it.

### 3.4 Is the Hangfire dashboard exposed?

**Recommendation: no, not publicly.** This section explains what the dashboard is, because the
question "not exposed" is only meaningful if you know what is being given up.

#### What it is

The Hangfire dashboard is a **ready-made web page that the Hangfire library serves from your own
application**. It is not part of SQL Server and it is not part of SQL Server Management Studio.
It is an HTTP endpoint, by default `/hangfire`, served by the same ASP.NET process that serves
the API. You open it in a browser.

The one thing you can do in SQL Server Management Studio is look at the **tables** Hangfire uses
for its storage — `HangFire.Job`, `HangFire.State`, `HangFire.JobQueue`, `HangFire.Agent` and so
on. That is useful for diagnosing a stuck queue by hand, and it is *not* a job management
interface: you cannot retry a failed job from SSMS without writing SQL against Hangfire's own
internal state machine, which is a worse idea than it sounds.

#### What it lets you do

- **Dashboard**: live counters of jobs by state — Processing, Succeeded, Failed, Scheduled,
  Enqueued, Deleted, Awaiting — plus the list of workers with their heartbeat, their queues and
  how many jobs each has processed.
- **Jobs**: a filterable list of every job ever enqueued, with its state, name, queue and
  timestamps.
- **Job details**: the full serialised job payload, the complete state history with timestamps,
  the retry attempt count, the exception message and the **stack trace**, and which server ran it.
  This is the single most useful page: it is where you find out that a job has been throwing
  every five minutes for a week.
- **Failed jobs**: a list where you can **Retry** (re-enqueue a failed job) or **Delete**.
- **Recurring jobs**: every recurring job with its cron expression, next and last execution time.
  You can **Trigger** one immediately, **Remove** it, or **Upsert** a new one.
- **Scheduled jobs**: the delayed queue, where pending delayed jobs can be deleted.
- **Servers**: each worker instance with its version, heartbeat and queues. This is how you see
  that a second API instance is alive and working, which is directly relevant to the
  duplicate-run problem that Hangfire is being introduced to fix.

#### How you would access it

In a browser, at `https://<your-host>/hangfire`, subject to whatever authorisation you configure.

The important part: **the dashboard has its own authentication, separate from this application's.**
It is added with `AddHangfire` / `UseHangforceDashboard` and it authorises through ASP.NET Core's
authentication and authorisation system. This application does not have that system — see 1.4,
there is no `AddAuthentication` and no `UseAuthentication` — so if the dashboard is added without
wiring authorisation, **anyone who can reach the URL gets full access to retry, trigger and
delete every job on the platform**, including the auto-escalation job that moves grievances
between officers. That is the risk that drives the recommendation.

#### The three options, in order of preference

1. **Do not add the dashboard.** Add `Hangfire.Core` and `Hangfire.SqlServer` only, without
   `Hangfire.AspNetCore`, and drive job management through the application's own admin endpoints
   and the existing `POST /api/v1/admin/jobs/automatic-escalation/run`. Add two small endpoints
   behind the existing permission model — a "failed jobs" list carrying the exception and stack
   trace, and a "retry" action — and that covers the operational need for a fraction of the work
   and with no second admin surface.
2. **Expose it on a separate loopback-only port** and reach it through an SSH tunnel, exactly as
   the SQL Server is reached during testing. No public exposure, full feature set, and the access
   path is already a habit on this box.
3. **Expose it publicly behind an authorisation policy.** This is the most work and the most
   risk, because it means introducing ASP.NET Core authentication into an application that
   deliberately does not use it, and then getting the dashboard's authorisation policy to agree
   with `AdminPolicy`. If this is ever done, it needs its own deliberate decision.

**Do not** put it behind nginx on the public hostname without an explicit authorisation check.
A dashboard that can trigger the auto-escalation job is not a read-only view.

---

## 4. Work items

Do them in this order. Each depends on the one before it.

### 4.1 Redis — fix the isolation and the credentials

**Goal:** the grievance platform has a Redis that belongs to it, on the shared VPS now and on its
own VPS later, with a password, and with a policy that matches what it is asked to store.

Steps:

1. Install a dedicated instance on the shared VPS:
   - `redis-server` on port `6380`, own `dir`, own `pidfile`, own `logfile`.
   - `requirepass` set to a generated secret. **Do not commit it.** Put it in a root-only file
     alongside the other secrets (`/root/pmwds-secrets/`), mode `0600`, and reference it from
     the service env file the way the SQL Server connection string is referenced.
   - `bind 127.0.0.1`, `protected-mode yes`.
   - `maxmemory 256mb`, `maxmemory-policy allkeys-lru`.
   - `appendonly yes` if the Redis-storage fallback is ever taken; `no` is fine for a cache.
   - A `redis-grievance.service` systemd unit, mirroring `redis-server.service`.
2. Point the grievance services at it. `grievance-dotnet.env` and `grievance-node.env` move
   from `127.0.0.1:6379` to `127.0.0.1:6380` with the password in the connection string:
   `REDIS_CONNECTION="127.0.0.1:6380,password=<secret>,abortConnect=false"`.
   **Keep `abortConnect=false`** so that a Redis outage still degrades to the in-memory cache
   rather than preventing startup.
3. Keep `REDIS_INSTANCE_NAME` as it is. It is still what keeps the grievance keyspace separate
   from the other products.
4. Verify that the shared server on 6379 is still used by exactly the products that expect it,
   and that the grievance products are no longer on it.
5. Add a `redis-cli -p 6380 -a <secret> ping` check to whatever health page or deployment check
   already exists for this service.

**Acceptance criteria**

- `grievance-dotnet` and `grievance-node` are on `6380`; `pmwds-*` and `recordroom-api` are
  still on `6379` and are unaffected.
- `redis-cli -p 6380 -a <secret> ping` returns `PONG`; an unauthenticated `ping` on 6380 is
  refused.
- The API still starts and serves when Redis is stopped, and the log shows the expected
  "Redis cache read failed ... continuing without distributed cache" warnings rather than a
  startup failure.
- The credentials are not in the repository.

### 4.2 SignalR — backend

**Goal:** the API can push changes to connected clients, and the clients can receive them.

#### 4.2.1 The hub and its groups

Add `Microsoft.AspNetCore.SignalR` and map a hub, suggested path `/hubs/grievance`.

The application already has the shape of the audiences it needs. Group by:

- `user:{internalUserId}` — one internal user, for personal notifications and assignments.
- `public:{publicUserId}` — one public citizen, for their own grievance updates.
- `jurisdiction:{jurisdictionId}` — everyone scoped to a jurisdiction (case lists, dashboards).
- `organization:{organizationId}` — the tenant boundary the admin endpoints already enforce.
- `case:{grievanceId}` — everyone with access to one case, for the detail page.

**Do not invent a second authorisation model.** The hub must reuse `AdminPolicy` and the same
jurisdiction/role scoping that the HTTP endpoints use, because the existing endpoint checks are
what decide who may see a case. A user who may not read a case must not receive its events.

Decided on 2026-10-28: the hub carries **both** the user boundary and the tenant boundary.
The groups above are the design, not a menu — a push that ignored the organisation or
jurisdiction scope would deliver case data to clients that the HTTP API correctly refuses, so
the user-only shortcut is off the table, and group membership must be checked against the same
scope the endpoint projection uses.

#### 4.2.2 The events to publish

The application already produces the right events; they are written to the `notifications` table
and delivered by the outbox. The event-code inventory is large and already enumerated in the
service layer. The minimum useful set, which is also the set the frontend currently polls for:

| Event | Replaces |
|---|---|
| `notification` | the 30-second poll in `NotificationBell` |
| `case.status.changed` | part of the 60-second dashboard poll |
| `case.assigned`, `case.reassigned` | dashboard and case list polls |
| `case.escalated` | dashboard poll |
| `transfer.requested`, `transfer.decided` | case list poll |
| `hearing.scheduled`, `hearing.adjourned` | case detail poll |
| `compliance.obligation.changed` | compliance dashboard poll |
| `notice.issued` | notice list poll |
| `legal.assignment.changed` | legal management dashboard poll |

Publish these from the service layer at the point the change is committed, not from a poller.
The cleanest place is where the notification is enqueued (`NotificationService.Enqueue`) plus the
specific service methods that already write history rows, so that a push cannot drift from what
was written to the database.

Payloads should carry the identifiers the client needs to invalidate the right query — the
entity id, the event code, and the actor — not the whole row. The client refetches; the push is a
signal.

Decided on 2026-10-28: the hub does **not** replace the outbox. The outbox keeps delivering
email and SMS with its one-minute interval; the hub delivers in-app updates only. They are
different transports for different audiences, and making the hub do the outbox's job would put
notification costs and retry semantics on a channel with no delivery guarantee.

#### 4.2.3 Authentication, and the CSRF middleware change

See 1.4. The `negotiate` request is a `POST` that carries the auth cookies, and `CsrfMiddleware`
will reject it because the browser cannot set `X-CSRF-Token` on a WebSocket handshake and
`access_token` is `HttpOnly`.

**The decision: change the CSRF middleware to exempt the SignalR endpoints, and compensate with
an `Origin` check on the hub.**

1. Extend `Grievance.Api/Middleware/CsrfMiddleware.cs` so that the hub endpoints are exempt, the
   same way the login and OTP paths are exempt today. The middleware already has a
   `SessionPaths` set for exactly this purpose:

   ```csharp
   private static readonly HashSet<string> SessionPaths =
   [
       "/api/v1/auth/login",
       "/api/v1/public/auth/request-otp",
       "/api/v1/public/auth/verify-otp"
   ];
   ```

   Add the hub's `negotiate` path to it. The exemption must be **narrow**: match the specific
   path, not a prefix that would also exempt the API routes underneath it, and match the path
   exactly rather than by `StartsWith` on a string that could be extended by a query parameter.

2. The hub authenticates the connection from the `access_token` cookie, validated with
   `JwtService`, in `OnConnectedAsync`. That reuses the existing token and the existing
   `Actor`, so the hub inherits the same identity the HTTP endpoints see, with no second token
   format and no second secret.

3. **Because the hub path now bypasses CSRF, the `Origin` check is mandatory, not optional.**
   Validate the `Origin` header on every hub connection against `AppOptions.CorsOrigins` and
   refuse anything not on that list, logging the refusal. Without it, any page on the internet
   can open a WebSocket to the API with the victim's cookies and read their notifications. This
   is cross-site WebSocket hijacking, and CORS does not cover WebSockets — the browser does not
   apply the CORS policy to a WebSocket handshake at all, which is precisely why the check has to
   be made server-side.

   The `Origin` header is present on WebSocket handshakes from browsers and cannot be forged by
   page JavaScript, so this check is meaningful.

4. The check belongs in the hub's `OnConnectedAsync`, or in middleware placed before the hub
   mapping. Whichever is chosen, it must run for **every** hub connection and must fail closed.

**Why the middleware route rather than a separate hub token.** A short-lived hub token issued by
an authenticated endpoint and passed through `accessTokenFactory` is the other workable option,
and it needs no CSRF change at all, because `CsrfMiddleware` already exempts requests carrying an
`Authorization: Bearer` header. It was rejected in favour of the middleware change because it
introduces a second token type, a second lifetime and a second secret to reason about, in
exchange for not having to touch the middleware. The middleware change keeps one token type and
one authentication path, and the cost of it is the `Origin` check, which is needed either way.

Whatever is chosen, write it down in the commit message. This is the kind of change that is
reverted by a later contributor who does not know why the exemption exists.

#### 4.2.4 The backplane

Add the Redis backplane when there is more than one API instance:

```csharp
builder.Services.AddSignalR().AddRedisBackplane(options => {
    options.Configuration = appOptions.RedisConnection;   // the dedicated instance
    options.ChannelPrefix = "grievance-dotnet:signalr";     // unique per product
});
```

`ChannelPrefix` must be unique per product, because the shared Redis carries six services and
the backplane's pub/sub channels are global to the instance.

On a single instance the backplane is not required. Add it anyway but make it configurable, so
that the same configuration works on the shared VPS today and on a multi-instance VPS later.

#### 4.2.5 Other backend details

- `MapHub<T>()` in `Program.cs`.
- The existing rate limiter applies to the API; add an explicit cap on concurrent hub connections
  per user, so one client cannot open hundreds.
- SignalR's own `MaximumReceiveMessageSize` and the timeouts have sensible defaults; leave them
  unless a specific feature needs more.
- The `CacheInvalidationMiddleware` in the pipeline is a good model for "something changed, tell
  the clients": read it before writing the hub publisher, and follow its shape.

**Acceptance criteria**

- A connected client receives a `notification` event within a second of a notification being
  created, without any polling.
- A client that is not entitled to a case receives no events for that case.
- A `negotiate` request from a browser succeeds with the cookie session and fails without one.
- A hub connection from a disallowed `Origin` is refused.
- The CSRF exemption covers **only** the hub path. A `POST` to any other API route with an auth
  cookie and no CSRF header is still rejected. There must be a test for this, because the
  exemption is exactly the kind of change that later gets widened by accident.
- The API still starts if Redis is down (the backplane must not make Redis a startup dependency
  that takes the API down; if the backplane cannot be configured, log and continue rather than
  crash, or fail startup deliberately and say so).

### 4.3 Hangfire — backend

**Goal:** the three scheduled jobs run through a real job queue, with mutual exclusion, so that
more than one API instance does not run them twice.

#### 4.3.1 Packages and storage

- `Hangfire.Core` + `Hangfire.SqlServer` (no `Hangfire.AspNetCore` unless 3.4 says otherwise).
- Storage: a **separate** `grievance-v2-hangfire` database, as PMWDS does. Create it with the
  migrator login (`db_owner`) so Hangfire can create its own schema, and give the application
  login the rights Hangfire needs on that database. Add the connection string to the root-only
  secrets file, not to the repository.
- Decide whether Hangfire's schema lives in its own database or in a `dbo`-separate schema inside
  `grievance-v2`. **Own database**, matching PMWDS, so that the backup and restore of the
  grievance data is not entangled with the job queue.

#### 4.3.2 Replace `SchedulerService`

Move the three jobs onto recurring jobs:

| Current | Hangfire |
|---|---|
| `escalation.RunAutomaticEscalation()` on `AUTO_ESCALATION_CRON` | `RecurringJob.AddOrUpdate` with the same cron expression |
| `notifications.ProcessOutboxAsync()` every minute | `RecurringJob` every minute |
| `compliance.ProcessScheduledWork()` every 5 minutes | `RecurringJob` every 5 minutes, still gated on `OptionalModuleSettings` |

Things that must be right:

- **`[DisableConcurrentExecution]`.** Hangfire's recurring jobs are **not** mutually exclusive by
  default. Without this attribute the multi-instance duplicate-run problem that
  `SchedulerService` has today simply moves, it does not get fixed. This is the single most
  important line in this section.
- The job body must resolve its services from a scope. Hangfire creates the job in a separate
  scope from the request; do not capture scoped services in the closure.
- The cron expression comes from `AppOptions.AutoEscalationCron`, so the existing configuration
  keeps working and the deployment does not change.
- The compliance job must still skip when the optional module is disabled. That check is inside
  the job now; keep it inside the job.
- Keep `SchedulerService` until the Hangfire jobs are proven, then delete it. Do not run both —
  the jobs would run twice.

#### 4.3.3 The manual trigger

`POST /api/v1/admin/jobs/automatic-escalation/run` currently calls the service inline. Change it
to **enqueue the same job** that the recurring schedule uses, so that the manual path and the
scheduled path cannot drift, and so that the operator gets queue semantics (retries, failure
visibility) rather than a synchronous call that can time out.

The existing endpoint must keep its permission check (`ESCALATION_RULE_MANAGE`) and its audit
write.

#### 4.3.4 Operational surface

- Hangfire needs a way to see failures. Expose a **minimal** set through the application's own
  admin endpoints, behind the existing permission model: recent failed jobs, and a retry action.
  Do not expose the full Hangfire dashboard (3.4).
- Set `AutomaticRetryAttempts` and a `JobStorage` connection timeout deliberately rather than
  accepting the defaults, because the default retry behaviour on a transient SQL Server blip will
  silently mask an outage.
- Retention, decided 2026-10-28: rely on Hangfire's built-in expiration for succeeded and deleted
  jobs, and write **no custom cleanup job** until the storage database is actually observed
  growing. Failed jobs are the part worth keeping, and they are surfaced through the two admin
  endpoints above rather than expiring away.

**Acceptance criteria**

- All three jobs run on the schedule, visible in the Hangfire storage.
- With two API instances running, the auto-escalation job runs **once** per interval. Test this
  explicitly; it is the reason for the work.
- The manual escalation endpoint enqueues rather than runs inline, and the job still appears.
- Stopping the API does not stop the queue: the jobs resume when it comes back, and a job that
  failed is retried.
- The SQLite path still works. **This is a hard constraint**: the deployed stack runs on SQLite
  today, and Hangfire's SQL Server storage cannot be reached from it.

  Decided on 2026-10-28: **Hangfire runs against a dedicated `grievance-v2-hangfire` database on
  the shared server's SQL Server while the application data stays in SQLite.** The PMWDS stacks
  already run this house pattern — `PMWDS_Hangfire` and `pmwds-v1_Hangfire` sit on the shared
  MSSQL beside their application stores — so it is proven on this box. It keeps the job queue
  working before the provider gate lifts, and job queue contents are exactly the kind of data
  that should not wait for an app-data migration. When the gate lifts on the new VPS, the same
  `grievance-v2-hangfire` database moves with the stack; nothing is redone.

### 4.4 Frontend — realtime

Handed to a separate agent. See section 7 for the prompt.

### 4.5 Deployment to a separate VPS, and the node stack

#### The node stack is out of scope for V2

**Decided on 2026-10-22: the node stack stays as it is, and V2 does not care about it.**

`app/apps/api` (the TypeScript API) and the deployed `grievance-node.service` are **not** part of
V2. V2 is the .NET stack in `backend-dotnet` plus the shared frontend in `web/`. No Hangfire, no
SignalR and no feature work goes into the node stack, and the node stack does not need to be
kept in step with the .NET stack for V2's purposes.

This is now stated in the V2 documents as well:

- `docs/instructions.v2.md` §2 — the branch and source rules.
- `docs/plan-v2.md` — "Repository and UI organization".

What "out of scope" still requires:

- **Do not break it.** It shares Redis, the SQL Server instance and the database schema. The Redis
  move in 4.1 touches it, so its connection string has to be updated in the same change, or it
  will silently fall back to its in-memory cache and stop sharing cache state.
- **Do not delete it.** It stays deployed and it stays as it is.
- **Do not add V2 features to it**, and do not let this work's schema or contract changes assume
  it was updated.

Note the one place it does overlap: `web/` is shared between the node stack and the .NET stack.
The realtime work in 4.4 changes `web/`, so the node stack's frontend serving will pick it up.
Keep the change backward-compatible with a server that has no hub: the polling fallback in the
frontend prompt exists for exactly this reason.

#### The separate VPS

Not urgent — this is the end state, and section 2.2 is the interim. What to prepare now:

- The service configuration must already be able to point at a different Redis, a different SQL
  Server and a different hostname. It mostly can: everything is in
  `/etc/grievance/*.env` and the deploy script already reads credentials from
  `/root/pmwds-secrets/`.
- The deploy script has a per-stack provider selection today (`DbKind` of `mssql` or `sqlite`).
  Adding the Hangfire database and the dedicated Redis is a new stack parameter. Keep the same
  shape: a parameter, not a hard-coded path.
- When the SQL Server provider is finally enabled for the deployment, the Hangfire storage
  database must already exist and be migrated, or startup must fail loudly rather than silently
  falling back.

---

## 5. Sequencing

```
4.1 Redis isolation and credentials      (no dependencies; do it first)
     |
     +--> 4.2 SignalR backend            (needs the dedicated Redis for the backplane)
     |
     +--> 4.3 Hangfire backend           (needs the storage decision in 3.1; may not need Redis)
                |
                +--> 4.4 Frontend realtime   (needs the hub contract from 4.2)
```

4.5 is continuous and can be prepared in parallel.

---

## 6. Verification

The repository already has the machinery for this and it must be used.

```powershell
cd E:\fusion\grievance\backend-dotnet
dotnet build Grievance.sln -c Release --no-incremental
dotnet run -c Release --project Grievance.ApiTests --no-build
```

It must print all of these and exit 0:

```
Provider database error-code mapping passed.
SQL Server dialect rewrites passed.
Production configuration guardrails passed.
Endpoint coverage: 162/162 expected routes executed.
All sequential role flows completed successfully.
```

```powershell
cd E:\fusion\grievance\backend-dotnet
python -m unittest discover -s scripts -p 'test_*.py'
```

Expect `Ran 16 tests` and `OK (skipped=1)`.

For the frontend:

```powershell
cd E:\fusion\grievance\web
pnpm typecheck
pnpm lint
pnpm test
pnpm build
```

The flow suite must stay green on **SQLite** throughout. It is the production database until the
provider is signed off. If a change to the job or notification path breaks SQLite, that is a
regression and not a trade-off.

Note the harness gotchas that cost real time before: `dotnet run` defaults to Debug, so the
Release build must be forced; and the flow harness can now be pointed at SQL Server with
`--provider sqlserver`.

---

## 7. Prompt for the frontend agent

Hand this over as-is. It is self-contained.

---

> ### Task: realtime updates in the grievance web client
>
> You are working in `E:\fusion\grievance\web`, a React + Vite + TypeScript single-page app that
> uses TanStack Query for server state. The backend team is adding a SignalR hub. Your job is the
> client side: connect to the hub, and replace the polling with pushed updates.
>
> **Do not change the backend.** The backend team owns the hub, the event names and the payload
> shapes. If something you need is missing from the contract, say so in your final report rather
> than inventing it.
>
> **What exists today**
>
> - Dev server on **http://localhost:5175** (`web/vite.config.ts`, `server.port: 5175`).
> - The API is on **http://localhost:4000**, reached through a Vite proxy that forwards **only**
>   `/api` to it. `web/src/api/client.ts` is a `fetch` wrapper that sends `credentials: 'include'`,
>   reads the `csrf_token` cookie and sets `X-CSRF-Token` on writes.
> - Authentication is cookie-based. `access_token` and `refresh_token` are `HttpOnly`; `csrf_token`
>   is not. The client can read `csrf_token` only.
> - TanStack Query defaults are in `web/src/app/providers.tsx`: `staleTime: 30000`,
>   `refetchOnWindowFocus: false`.
> - These are the only polling sites, and they are what you are replacing:
>   - `web/src/components/NotificationBell.tsx` — `refetchInterval: 30_000`
>   - `web/src/pages/internal/InternalDashboardPage.tsx` — `refetchInterval: 60000`
>   - `web/src/pages/internal/NotificationsPage.tsx` — `refetchOnWindowFocus: true`
> - There is no existing WebSocket, EventSource or SignalR code anywhere in `web/`.
>
> **Authentication — read this carefully, it determines how you build the connection**
>
> The hub is authenticated by the **existing `access_token` cookie**, which the browser sends
> automatically. There is **no** new token to fetch and **no** `accessTokenFactory` to supply.
> The backend team has deliberately not introduced a separate hub token, so that there is one
> token type and one authentication path.
>
> Concretely:
>
> - Build the connection with `withCredentials: true` so the cookie is sent.
> - **Do not** try to read `access_token` — it is `HttpOnly` and you cannot. You do not need to.
> - **Do not** add an `accessTokenFactory` that returns a token. There is no endpoint for one.
> - **Do not** add `X-CSRF-Token` to the handshake. The browser cannot set headers on a WebSocket
>   handshake, and the backend has already exempted the hub path from its CSRF check because the
>   server validates the `Origin` header instead.
> - The connection is only established for a signed-in user. An anonymous visitor gets no hub
>   connection, and that is correct — there is nothing to push to them.
>
> **What to build**
>
> 1. **A realtime module.** Put it somewhere obvious such as `web/src/realtime/`. It should own
>    one shared connection for the whole app, not one per component. It needs to:
>    - start the connection only when there is a session, and stop it on logout;
>    - reconnect automatically with backoff when the connection drops, and surface the connection
>      state so the UI can show it;
>    - survive the API being down without throwing into React.
> 2. **Authentication.** Use the existing `access_token` cookie, which the browser sends
>    automatically, with `withCredentials: true`. There is no new token and no
>    `accessTokenFactory` — see the authentication note above. Start the connection only when
>    the user is signed in, and stop it on logout.
> 3. **Consuming events.** Provide a hook, for example `useHubEvent(eventName, handler)`, and a
>    way to invalidate TanStack Query keys when an event arrives. The preferred pattern is that a
>    push **invalidates** the affected queries and lets them refetch — do not try to splice new
>    rows into cached lists by hand. That keeps one code path for reading data.
> 4. **Replace the polling.** The three polling sites above should stop polling while the
>    connection is healthy. **Keep the polling as a fallback when the connection is down** — the
>    app must not go stale if the hub is unavailable. This is a hard requirement: do not regress
>    the app when realtime is broken.
> 5. **Reconnect behaviour.** On reconnect, refetch the queries that were invalidated while
>    disconnected. TanStack Query's `refetchOnReconnect` is the tool for this.
> 6. **The Vite proxy.** The proxy currently forwards only `/api`, so the hub path will 404 in
>    development. Extend `web/vite.config.ts` to proxy the hub path to the API as well, with
>    `ws: true` so the WebSocket upgrade works.
> 7. **User-visible connection state.** Where it genuinely helps — the notification bell, and the
>    internal dashboard — make it clear when updates are being received live and when the app has
>    fallen back to polling. Keep it subtle.
> 8. **i18n.** The app has `web/src/i18n`. Any new user-visible string goes through the existing
>    mechanism, in every locale that already exists. Do not hard-code English.
> 9. **Tests.** The repo has Vitest. Add tests for the realtime module that do not need a real
>    server: connection lifecycle, handler dispatch, and the fallback-to-polling behaviour.
>
> **Constraints**
>
> - TypeScript is strict and the build runs `tsc --noEmit`. No `any` without a reason, no unused
>   exports.
> - Do not add a second HTTP client. Extend `web/src/api/client.ts` and `web/src/api/endpoints.ts`
>   rather than writing parallel fetch calls.
> - Do not change the API contract of any existing endpoint.
> - `pnpm lint` runs with `--max-warnings=0`. It must pass.
> - Keep the package additions minimal. `@microsoft/signalr` is the expected one.
>
> **Definition of done**
>
> - `pnpm typecheck`, `pnpm lint`, `pnpm test` and `pnpm build` all pass.
> - With the backend hub running, a new notification appears in the bell without a page refresh,
>   and the internal dashboard updates without a 60-second wait.
> - With the backend hub stopped, the app still updates on its polling fallback, and the UI shows
>    that it has fallen back.
> - Reconnecting after a network drop brings the UI back up to date without a manual refresh.
>
> **Report back**
>
> - What you built and where.
> - The exact event names and payload shapes you consumed.
> - Anything the backend contract did not cover, and what you did about it.
> - Anything you could not verify because the backend side was not ready.

---

## 8. Risks and traps

1. **The CSRF middleware will reject the SignalR handshake**, and the decision is to change the
   middleware rather than work around it. See 1.4 and 4.2.3. This is the single most likely thing
   to cost a day, and the exemption must be narrow: it covers the hub path and nothing else.
2. **Cross-site WebSocket hijacking.** The `Origin` header must be checked on every hub
   connection. CORS does not cover WebSockets, and the browser does not apply the CORS policy to
   a WebSocket handshake at all. This check is what makes the CSRF exemption in 4.2.3 safe, so it
   is not optional and it must fail closed.
3. **Redis logical databases are not isolation.** See 2.2. Use separate instances.
4. **`allkeys-lru` on a shared server.** See 1.1. Any product can evict another's keys.
5. **Hangfire recurring jobs are not mutually exclusive by default.** Without
   `[DisableConcurrentExecution]` the duplicate-run problem is moved, not fixed.
6. **Do not run both `SchedulerService` and Hangfire.** The jobs would run twice.
7. **The SQLite path is production.** The flow suite must stay green on SQLite. Answer decided
   2026-10-28: Hangfire runs against the dedicated `grievance-v2-hangfire` MSSQL database while
   the application data stays in SQLite (§4.3 acceptance criteria). Do not touch the provider
   as part of this work.
8. **SQL Server is verified but not enabled.** Do not enable it as part of this work. The gate in
   `docs/plan-v2.md` Stage 2 stands.
9. **The SSH tunnel is unreliable** and it has died mid-run more than once during this work. Use
   `--provider sqlserver` against the local instance for fast iteration and reserve the VPS for
   confirmation runs.
10. **The local SQL Server already owns port 1433.** A tunnel on 1433 silently binds to the
    local server instead of the VPS, and every "VPS" test quietly runs against the local
    instance. Use a different local port, for example 14330, and check the server version
    (`16.00.4295` is the VPS, `16.00.1000` is local) before trusting a result.
11. **Credentials.** Redis passwords, Hangfire connection strings and the SQL Server migrator
    password belong in root-only files on the VPS. None of them may be committed, and none may
    appear in a log line.

---

## 9. Open questions

These need an answer from a human, not a guess from an agent.

**Already decided on 2026-10-22, and recorded here so the reasoning is not lost:**

- Redis split: **the PMWDS group keeps sharing one instance; grievance gets its own** (2.2).
- Hangfire storage: **SQL Server**, in a separate `grievance-v2-hangfire` database (3.1).
- Redis eviction policy: `allkeys-lru` for the cache; `noeviction` if and only if the Redis job
  store is ever used (3.2).
- SignalR backplane: `db1` of the dedicated grievance instance (3.3).
- Hangfire dashboard: **not exposed publicly** (3.4, which also explains what it is and what it
  gives up).
- CSRF: **change the middleware** to exempt the hub path, and make the `Origin` check mandatory
  in compensation (4.2.3).
- The **node stack is out of scope for V2**. It stays as it is. See 4.5.

Decided on 2026-10-28:

- Hub boundaries: **both** — user and organisation/jurisdiction (4.2.1).
- **Outbox stays** for email and SMS; the hub delivers in-app only (4.2.2).
- **Which VPS: a new one, not the shared host**, 4 vCPU / 8 GB minimum, provisioned at the v2
  production cutover. Facts in 2.1. The cutover date remains a business decision.
- **Hangfire runs against the dedicated `grievance-v2-hangfire` database now**, while the
  application data stays in SQLite — the PMWDS house pattern, already proven on the shared box
  (§4.3 acceptance criteria). Nothing is redone when the gate lifts.
- Job retention: **Hangfire's built-in expiration, no custom cleanup job**; failed jobs surface
  through the two admin endpoints (§4.3.4).

Still open:

1. **The cutover date.** The audit in 2.1 answers which VPS and why; when the business flips
   v2 to production is a human calendar decision, and it is the one remaining input this
   document cannot make.

---

## 10. Related documents

- `HANDOFF-sqlserver.md` — the SQL Server port brief, and the ground rules it records.
- `docs/plan-v2.md` — Stage 2 records the SQL Server provider state and the known issues,
  including the in-process cron that this work replaces.
- `docs/instructions.v2.md` — §16g on database providers; the agent standards that apply.
- `backend-dotnet/docs/ARCHITECTURE.md` and `backend-dotnet/docs/VALIDATION.md` — the current
  description of caching and the Redis degradation behaviour that 4.1 and 4.2 must preserve.
- `backend-dotnet/test.md` — how the flow harness is run, including the provider flag added by
  the SQL Server work.
