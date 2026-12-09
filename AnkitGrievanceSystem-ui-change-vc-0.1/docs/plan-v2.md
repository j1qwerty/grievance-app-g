
# Grievance V2 Implementation Plan

## Purpose

V2 is the next production-oriented version of the Grievance platform, based on the final V1 state on main.

V2 must:
- preserve correct V1 behavior;
- preserve the current UI language, visual system, layouts, navigation style, reusable components, and interaction patterns;
- use the .NET API only;
- copy the final V1 React web app from app/apps/web to root web for V2 work;
- add the Commission case/hearing, notice and document workflows without turning V2 into an unrelated redesign;
- keep Advocate / Legal Adviser Management and Compliance & Contempt as optional modules, disabled by default;
- implement only the approved V2 scope.

## Source baseline

V1 reference:
- app/apps/web
- app/apps/api
- backend-dotnet

V2 working paths:
- web = copied V1 React app used for V2
- backend-dotnet = V2 API
- app/apps/web = V1 reference only
- app/apps/api = Node V1 reference only; no V2 feature development

## V2 scope

### 1. Grievance Management / CCMS
- Citizen registration/authentication
- OTP and public session flow
- Grievance filing
- Complaint/reference number
- Public tracking
- Citizen grievance list/detail
- Assignment/reassignment
- Status workflow
- Remarks
- Information requests
- Transfer request and decision
- Direct transfer
- Automatic/manual escalation
- SLA monitoring and breach handling
- Resolution, review, close and reopen
- Citizen update acknowledgement
- Grievance documents
- Timeline/history
- Audit
- Notifications

### 2. Case & Hearing Management
Case and hearing are one business module.
- Case registration
- Link case to a grievance when applicable
- Case lifecycle/status
- Case diary/timeline
- Hearing scheduling
- Hearing date/time/venue
- Hearing reschedule and adjournment
- Hearing completion
- Proceedings/notes
- Orders/rulings
- Next hearing date
- Hearing reminders
- Case access rules
- Case queues and detail pages
- Webex meeting integration for online hearings, when configured
- Manual meeting-link entry as a fallback/parallel option
- Meeting-link lifecycle tied to the hearing record
- WhatsApp hearing invitation/reminder workflow using script-assisted or manual sending; do not use the WhatsApp API in V2

### 3. Summons & Notice Management
- Notice/summons templates
- Dynamic field population
- Hearing notices
- Adjournment notices
- Compliance notices
- Reminder notices
- Notice generation
- Issue history
- Delivery state
- Recipient tracking
- Links to grievance/case/hearing
- Access control and audit

### 4. Legal Document Repository / EDMS
- Central document records
- Categories
- Grievance/case/hearing/notice/compliance associations
- Secure upload/download
- Visibility
- Versioning
- Metadata
- Hash/integrity
- Search and filters
- Existing file scan/quarantine/security pattern extended
- Download authorization and audit

### 5. Optional module — Advocate / Legal Adviser Management

This feature set remains available in the codebase but is **disabled by default**. Its persisted flag is `modules.legalManagement` with `{"enabled":false}`. Only a protected system administrator can enable it in System Settings. When disabled, adviser-management pages, APIs, adviser-only dashboard metrics and module-specific notifications are unavailable. Core Case & Hearing Management, Summons & Notices, and the shared Legal Document Repository remain available.

- Advocate/legal adviser master records
- Case assignments
- Scoped access
- Assigned-case dashboard
- Hearing schedule
- Pending actions
- Legal documents
- Legal opinion/action submission
- Progress updates
- Compliance visibility
- Closure actions

### 6. Optional module — Compliance & Contempt Management

This feature set remains available in the codebase but is **disabled by default**. Its persisted flag is `modules.complianceManagement` with `{"enabled":false}`. Only a protected system administrator can enable it in System Settings. When disabled, compliance pages/APIs, dashboards, report sections/exports, module-specific notifications and scheduled compliance processing are unavailable. Core Case & Hearing, Summons & Notices, notifications and document workflows remain independent.

- Compliance obligations
- Due dates
- Action Taken Reports
- Compliance status
- Reminder rules
- Overdue detection
- Escalation
- Repeat-defaulter indicators
- High-priority and critical flags
- Contempt candidate flags
- Legal-action tracking
- Analytical views

Automation may flag or recommend. Final legal decisions remain with authorized users.

### 7. Workflow & Access Management
- Dynamic roles
- Dynamic permissions
- Protected identities/roles
- Jurisdiction-scoped access
- Object-level case access
- Assignment hierarchy
- Transfer permissions
- Escalation permissions
- Module-specific permissions
- Server-side authorization

### 8. Dashboard & Analytics
- Role-aware dashboards
- Grievance KPIs
- Pending/closed/in-progress counts
- SLA/overdue counts
- Escalations
- Hearings
- Case & Hearing metrics for authorized case-management users
- Advocate/legal-adviser metrics only when Advocate / Legal Adviser Management is enabled
- Compliance and contempt indicators only when Compliance & Contempt Management is enabled
- Date, jurisdiction, category, officer and legal filters where permitted
- Charts and drill-downs using existing UI patterns

### 9. MIS & Reporting
- Daily register
- Monthly report
- Annual report
- Jurisdiction/district summary
- Category analysis
- Officer performance
- Hearing schedule report
- Case & Hearing report
- Advocate/legal-adviser report sections only when Advocate / Legal Adviser Management is enabled
- Compliance report sections/exports only when Compliance & Contempt Management is enabled
- Disposal report
- Pending report
- Search/filter combinations
- PDF
- XLSX
- CSV where useful
- Scheduled reporting where approved
- Permission-aware report data

### 10. Notifications
- In-app
- WhatsApp script-assisted/manual delivery for hearing invitations and reminders; no WhatsApp API
- SMS
- Email
- OTP
- Registration
- Complaint acknowledgement
- Assignment/forwarding/transfer
- Status changes
- Hearing reminders
- Notice/reminder delivery
- Compliance reminders only when Compliance & Contempt Management is enabled
- Advocate/legal-adviser notifications only when Advocate / Legal Adviser Management is enabled
- Password/session messages
- Durable outbox/retry processing

### 11. Administration & Configuration
- Users
- Roles
- Permissions
- Jurisdictions
- Designations
- Categories
- Priorities
- Routing rules
- Escalation rules
- Notification templates
- Settings
- Audit logs
- V2 module configuration

### 12. Cross-cutting Security, Audit & Operations
- Authentication/session security
- CSRF
- Secure cookies
- Refresh rotation/revocation
- Rate limiting
- Security headers
- Input validation
- File validation/scanning
- Audit logging
- Correlation/error handling
- Health endpoints
- OpenAPI/Scalar
- Production configuration
- Backup/restore considerations
- Security review readiness

## Optional module activation policy

The following modules are optional and must remain **off by default**:

| Module | Persisted setting | Default |
|---|---|---|
| Advocate / Legal Adviser Management | `modules.legalManagement` | `{"enabled":false}` |
| Compliance & Contempt Management | `modules.complianceManagement` | `{"enabled":false}` |

System Settings exposes explicit controls for a protected system administrator. The backend is authoritative: disabled module endpoints return not found, navigation and direct links are guarded, and compliance background processing is skipped. A missing or malformed setting is interpreted as disabled. Defaults are seeded idempotently and must never overwrite an explicit choice on an existing deployment. Pending optional-module notifications are not delivered or shown while the relevant module is disabled.

Each module can also be driven from the environment, so a stack can be turned on without touching the database:

| Module | Persisted setting | Environment override |
|---|---|---|
| Advocate / Legal Adviser Management | `modules.legalManagement` | `MODULE_LEGAL_MANAGEMENT` |
| Compliance & Contempt Management | `modules.complianceManagement` | `MODULE_COMPLIANCE_MANAGEMENT` |

Precedence: when the environment variable is set it is authoritative for that module and the System Settings value is ignored, so `MODULE_LEGAL_MANAGEMENT=false` keeps Phase 5 off even if an administrator previously enabled it. When the variable is absent the stored System Settings value applies, which is what the in-app toggle writes. The two variables are independent, so one module can be on while the other stays off. Accepted true values are `true`, `1`, `yes` and `on`, case-insensitive; anything else, including an unrecognised value, resolves to disabled so a typo fails closed rather than silently enabling a module. The deploy script writes both keys as `false` on first run and never rewrites them, so an operator's choice survives a redeploy.

Do not gate Case & Hearing, Summons & Notice, the shared Legal Document Repository or shared grievance/notice notifications. Case and hearing metrics remain available to authorized Case & Hearing users even when Advocate / Legal Adviser Management is disabled. Optional-only adviser data and Compliance & Contempt sections are included only when the relevant module is enabled and the user has the corresponding permissions.

## Deferred from V2

Do not implement unless separately approved:
- Android citizen app
- iOS citizen app
- Android official/officer app
- iOS official/officer app
- generic standalone file-tracking outside V2 case/document workflows
- generic back-office automation outside approved workflows
- AI features
- unrelated redesigns or feature expansion

Mobile is a later version.

## Repository and UI organization

V2 frontend starts by copying app/apps/web to root web.

Keep app/apps/web unchanged for V2.

The node stack is out of scope for V2.

`app/apps/api` and the deployed `grievance-node.service` stay exactly as they are. V2 is the .NET
stack in `backend-dotnet` plus the shared frontend in `web/`. No V2 feature work goes into the
node stack, it is not kept in step with the .NET stack, and it is not deleted.

The node stack still shares Redis, the SQL Server instance and the database schema with the .NET
stack, so a change to any of those must not break it, and a shared resource that moves must move
for it in the same change. `web/` is shared between the two, so a frontend change for V2 must
remain backward-compatible with a server that does not implement the new feature.

Use the current public/internal/admin separation and module folders.

Recommended web structure:

    web/
      src/
        api/
        app/
        auth/
        components/
        help/
        hooks/
        i18n/
        layouts/
        pages/
          public/
            grievance/
            case/
          internal/
            grievance/
            case-management/
            notices/
            documents/
            legal/
            compliance/
          admin/
            access/
            master-data/
            workflow/
            notifications/
            reports/
          common/
        theme/
        utils/

Rules:
- citizen-safe pages live under public;
- operational workflows live under internal;
- configuration/access pages live under admin;
- module-specific files live in module subfolders;
- shared components remain shared;
- do not duplicate shared primitives.

## .NET module organization

Continue the existing modular-monolith solution under backend-dotnet.

Use business-oriented modules inside the existing projects:
- Grievance
- CaseManagement
- NoticeManagement
- LegalManagement
- ComplianceManagement
- Notifications
- Reporting
- Administration
- Identity/Security
- Audit

Case and Hearing stay together in CaseManagement.

Do not create generic repository/UoW/MediatR/AutoMapper/shared-kernel layers just for pattern completeness.

## Phase plan

### Phase 0 — Baseline and branch preparation
- Work only on v2.
- Treat main as final V1 reference.
- Copy app/apps/web to web.
- Freeze V1 behavior and design baseline.
- Confirm routes, permissions, API contracts, shared components, theme, i18n and help patterns.
- Do not modify app/apps/web.

Exit:
- V2 paths established;
- V1 reference unchanged;
- V2 docs linked.

### Phase 1 — .NET API foundation and contract
- Make .NET the only V2 API.
- Establish the V2 database target/schema strategy.
- Preserve /api/v1 contract where the copied web app depends on it unless a documented breaking change is approved.
- Establish auth/session/cookie/CSRF behavior.
- Establish standard response/error/correlation behavior.
- Establish authorization, jurisdiction and object-level access.
- Establish audit, documents, notifications and health infrastructure.
- Establish module boundaries.
- Maintain API documentation.

Exit:
- auth/authorization stable;
- core web-consumed contracts available in .NET;
- module boundaries fixed.

### Phase 2 — Grievance / CCMS
Backend:
- port/refactor V1 grievance behavior;
- citizen registration/auth;
- submission/tracking;
- assignment/reassignment;
- workflow transitions;
- remarks/info requests;
- transfers;
- escalation;
- SLA;
- resolution/review/close/reopen;
- public/internal timeline rules;
- documents;
- notifications;
- audit.

Frontend:
- point web to .NET;
- preserve V1 screens;
- fix required logic gaps;
- no redesign.

Exit:
- public and internal grievance flows work end-to-end with .NET;
- no Node API dependency in V2 web.

### Phase 3 — Case & Hearing
- case registration/lifecycle;
- grievance-to-case links;
- case diary;
- hearing schedule/change/adjournment/completion;
- online/physical hearing mode;
- Webex integration for generating scheduled meeting links when enabled;
- configurable Webex credentials/integration state;
- manual meeting-link entry when Webex is unavailable or not configured;
- store the selected meeting method and link with the hearing;
- proceedings;
- orders;
- next hearing;
- reminders;
- hearing invitation content;
- WhatsApp script-assisted/manual sending of the invitation/reminder without using the WhatsApp API;
- case permissions;
- queues and detail views.

Frontend:
- create case-management module folder;
- reuse list/detail/table/timeline/modal patterns.

Exit:
- authorized users can manage the full case and hearing lifecycle;
- online hearings can use a Webex-generated link when integration is configured;
- a manual link can always be entered as a fallback;
- hearing invitations/reminders can be prepared and sent through the approved script/manual WhatsApp workflow.

### Phase 4 — Summons, Notices and Documents
- templates;
- generation;
- hearing/adjournment/compliance notices;
- reminders;
- delivery tracking;
- history;
- repository;
- categories/metadata/versioning;
- access controls;
- scanning/storage lifecycle.

Exit:
- notices and documents are linked, secure and auditable.

### Phase 5 — Advocate / Legal Adviser
- advocate records;
- assignments;
- scoped access;
- case dashboard;
- hearings;
- documents;
- legal opinions/actions;
- progress;
- compliance;
- closure.

Exit:
- advocate users see only assigned/permitted work.

### Phase 6 — Compliance & Contempt
- compliance obligations;
- ATR;
- due dates;
- reminders;
- overdue;
- escalation;
- repeat defaulter logic;
- critical/high priority;
- contempt flags;
- legal action;
- dashboards/reports.

Exit:
- compliance lifecycle is auditable and overdue/non-compliant records are surfaced.

### Phase 7 — Dashboard, MIS and Notifications
- role-aware dashboard APIs;
- KPI aggregation;
- charts/filters;
- MIS reports;
- PDF/XLSX/CSV;
- scheduled reports if approved;
- templates;
- in-app/SMS/email;
- durable outbox/retries.

Exit:
- analytics/reporting respect permissions and match source data.

### Phase 8 — Administration, Security and Hardening
- users/roles/permissions;
- master data;
- routing/escalation;
- notification templates;
- audit;
- settings;
- security controls;
- file security;
- error/correlation;
- health;
- Scalar/OpenAPI;
- production config;
- backup/recovery;
- security audit preparation.

Exit:
- no server-side authorization bypasses;
- no cross-scope data leakage;
- deployable.

### Phase 9 — Frontend integration and UX validation
- verify routes against .NET;
- loading/error/empty states;
- forms/modals;
- responsive behavior;
- Hindi/English;
- themes;
- help;
- permission-aware navigation/actions;
- public/internal/admin separation;
- remove V1 Node-only assumptions from web.

Exit:
- web works completely with .NET only.

### Phase 10 — Regression, UAT and release
- API tests;
- UI tests;
- public-to-officer-to-admin flow;
- permission matrix;
- document security;
- notifications;
- reports/exports;
- failure/recovery;
- migration/seed;
- release checklist.

Exit:
- V2 acceptance criteria passed.

## Implementation rules

### Existing behavior first
Extend working V1 patterns rather than inventing competing patterns.

### UI preservation
Keep current theme, spacing, components, layouts, navigation, localization and light/dark theme behavior.

### Server-side authorization
UI visibility is not security. Every protected operation must verify authentication, permission, jurisdiction/scope, object access and workflow transition.

### API discipline
Before changing an endpoint, inspect every frontend caller, related permission, response type, data model, audit/history, notification and tests.

### No silent business-rule assumptions
When business behavior is ambiguous, inspect V1 and ask. Provide a recommendation based on existing code.

### Mandatory blast-radius analysis
Before a significant change inspect:
- routes/navigation;
- frontend callers/shared components;
- permissions;
- database entities;
- related modules;
- notifications;
- audit/history;
- reports/exports;
- tests;
- localization/help.

## Definition of done

A V2 feature is complete only when all applicable layers are consistent:
- business rules;
- authorization;
- data model;
- API;
- audit/history;
- notifications;
- UI;
- loading/error/empty states;
- localization/help;
- tests;
- documentation.

## Implementation status

- [x] Phase 0 — V2 baseline and branch preparation
- [x] Phase 1 — .NET API foundation and frontend boundary
- [x] Phase 2 — Grievance / CCMS completion
- [x] Phase 3 — Case & Hearing Management
- [x] Phase 4 — Summons, Notices and Documents
- [x] Phase 5 — Advocate / Legal Adviser
- [x] Phase 6 — Compliance & Contempt
- [x] Phase 7 — Dashboard, MIS and Notifications
- [ ] Phase 8 — Administration, Security and Hardening
- [ ] Phase 9 — Frontend integration and UX validation
- [ ] Phase 10 — Regression, UAT and release

## Related documents
- README-v2.md
- instructions-v2.md
- docs/instructions.v2.md
- docs/v2-features-and-patterns.md


## Webex and WhatsApp integration decision

### Webex
V2 should support an optional Webex Meetings integration for case hearings. The Webex REST API supports creating and managing scheduled meetings; the Meetings API exposes a Create a Meeting operation and requires the appropriate Webex authorization/scope. The integration must therefore be configurable and fail safely when credentials, account permissions, or the Webex service are unavailable. See the official Webex developer references: https://developer.webex.com/en-us/docs/api/v1/meetings/create-meeting.html and https://developer.webex.com/meeting/docs/meetings.

Implementation requirements:
- generate a Webex meeting for an online hearing when integration is enabled and authorized;
- persist the meeting/link against the hearing;
- allow regeneration/update only to authorized users;
- keep the meeting link visible only to actors allowed to see the hearing;
- provide a manual meeting-link field that works independently of Webex integration;
- manual mode must remain fully usable when Webex is disabled/unavailable.

### WhatsApp
V2 must not integrate with the WhatsApp API for this workflow. The application should prepare a hearing invitation/reminder message using the case/hearing data and expose a script-assisted/manual sending workflow. The stored record should capture whether the message was prepared/sent manually or through the configured script workflow, together with the timestamp/user where appropriate. The exact external script mechanism is an implementation/deployment detail and must not be hard-coded into the core domain.

### Phase 7 — Dashboard, MIS and Notifications implementation notes
- Replaced hard-coded dashboard statistics with live, permission-scoped grievance trends, priority/status distributions, jurisdiction performance, resolution-time buckets and officer workload/disposal figures.
- Added module-aware legal-case, hearing and compliance dashboard metrics.
- Added the MIS API for daily, monthly and yearly windows with date/jurisdiction filters, jurisdiction/category/officer breakdowns, legal and hearing summaries, optional compliance summary, and CSV/XLSX/PDF exports.
- Export endpoints require `REPORT_EXPORT` and add audit entries. Dashboard/report scope helpers deny unbound non-protected actors rather than defaulting to global access.
- Active notification templates are rendered per organization, event code and channel with grievance/case/hearing/recipient context. When no active template matches, existing caller-provided content remains the fallback.
- Notification outbox processing now leases eligible jobs for five minutes to prevent simultaneous workers from processing the same row, and clears the lease after success or retry.
- API flow tests exercise MIS JSON and all three export formats and verify that the seeded citizen submission template is rendered.

### Phase 6 — Compliance & Contempt implementation notes
- Compliance obligations inherit organization and jurisdiction from their linked legal case.
- Action Taken Reports have separate report IDs, compliance results, review status, reviewer metadata, optional case-linked supporting documents, and audit events.
- Organization-scoped rules control due-soon reminders, overdue escalation timing, contempt-candidate timing, repeat-defaulter threshold, and reminder/auto-escalation switches.
- Scheduled processing detects overdue obligations, records escalation/repeat-defaulter events, and queues idempotent daily reminders.
- Automated contempt handling only flags potential candidates for authorized review. It never automatically confirms a contempt finding.
- District managers do not receive state-wide compliance visibility. API reads and writes enforce organization, jurisdiction, legal-case assignment, and permission scope.


## Phase 8 implementation progress — production configuration guardrails

The first Phase 8 hardening change adds startup validation for production JWT secrets and credentialed CORS origins, plus an explicit IP allow-list for forwarded headers. `TRUST_PROXY=true` must not mean trusting arbitrary clients. The same-host Nginx deploy script sets `TRUSTED_PROXIES=127.0.0.1,::1`.

Production startup continues to support the current HTTP demo deployment while warning when secure cookies are disabled or OTP values are returned in-band. This is a partial Phase 8 delivery; administration workflow review, broader security testing, backup/restore verification and release readiness remain open. Keep the Phase 8 checkbox incomplete until its full exit criteria pass.


## Phase 8 implementation progress — administrative tenant boundaries

- Global organization-directory reads and database-backed system settings are restricted to protected system administrators, even if a scoped role is accidentally granted `SETTINGS_MANAGE`.
- Notification-template updates load the target row and deny cross-organization IDs to non-protected administrators without disclosing the foreign record.
- Jurisdiction updates require the selected parent to belong to the same organization and reject moving a jurisdiction beneath one of its descendants.
- Added end-to-end regression coverage for allowed same-organization template updates and denied cross-organization/global-configuration actions.

This is incremental Phase 8 work, not completion. Keep Phase 8 unchecked until the remaining administration review, broader security testing, backup/restore verification and release criteria pass.


## Phase 8 implementation progress — rule reference tenant isolation

- Routing and escalation rule create/update flows validate optional jurisdiction, category, priority and target designation references against the rule's requested or stored organization.
- Cross-organization references are rejected before database writes; existing target role/user checks remain in place.
- API flow tests cover successful same-organization rule creation and cross-organization references for all four master-data fields during create and update.
- Phase 8 remains incomplete pending broader security review, backup/restore verification and release readiness.


## Phase 8 implementation progress — backup and restore verification

- Added an operator utility that snapshots SQLite through the online backup API, including committed WAL data, alongside the configured upload-storage directory.
- The backup manifest records database and per-file SHA-256 hashes. Verification checks SQLite integrity, exact storage inventory and file hashes; it also restores into a temporary isolated directory.
- CI tests cover a live WAL-mode writer, restore fidelity, later writes remaining outside the earlier snapshot, storage tamper detection, refusal to overwrite a restore destination and rejection of symbolic links.
- The tool validates backup artifacts and performs a local restore drill. A deployment still needs an operator-run isolated restore, API readiness check and grievance/document smoke test before recovery readiness can be signed off.

## Phase 8 implementation progress — verified document downloads

- Approved grievance-document downloads now validate the stored filename, reject approved-directory and file symlinks/reparse points, and keep the resolved file path inside the approved storage directory.
- The download path recomputes the uploaded SHA-256 and refuses files whose bytes differ from the hash recorded at upload/scan time. The same checks cover public and internal grievance-document download routes through the shared file service.
- End-to-end API coverage proves a modified document is no longer downloadable and a symlink to byte-identical content is rejected.
- This is one storage-security control, not the complete file-security review. Phase 8 remains open pending other security checks and release readiness.

Phase 8 remains incomplete pending the broader administration/security review and final release-readiness checks.


## Phase 9 plan — SQL Server as the primary database, SQLite retained

The intended final deployment runs on Microsoft SQL Server. SQLite stays supported for local
development, the isolated SQLite deployment stack (`v2-sqlite`), and automatic fallback when no
SQL Server is configured. Both engines run the same application code.

### Stage 1 (this change) — provider-neutral seam and startup resolution

- All data access moved behind `IDb`; services, endpoints and the scheduler take `IDb`, and
  transaction callbacks use `DbConnection`/`DbTransaction`. No provider type appears above the
  persistence layer.
- `DatabaseProviderResolver` chooses the engine once at startup and records why, in
  `DatabaseSelection`. The resolved engine is logged, returned by `/health/ready` and available
  through `IDb.ProviderName`.
- Configuration: `DB_PROVIDER` (`sqlite` | `sqlserver`), `DB_CONNECTION_STRING`, and the
  `DB_FORCE_SQLITE` / `--sqlite` force switch. The force switch is enforced in both `AppOptions`
  and the resolver.
- Resolution rules are asymmetric on purpose. An explicit `DB_PROVIDER=sqlserver` never falls
  back: startup fails if the server is unreachable, because silently writing grievance records to
  a local file is not a recovery. Fallback applies only when the provider was inferred from the
  presence of a connection string, and is reported with a warning, a production `LogCritical`, and
  `fellBackToSqlite` on the readiness endpoint.
- Verified: the full API flow suite passes unchanged against SQLite, so the seam is behaviour
  neutral. The provider rules are asserted directly and were each confirmed to fail under a
  deliberate mutation.

### Stage 2 (in progress) — complete and verify the SQL Server provider

The provider has now been executed against a live SQL Server instance and the full flow suite passes
there. It is **still not enabled anywhere**, and the gate below is not lifted.

Verified against a live instance (SQL Server 2022), on a throwaway database, with the application
started by `DB_PROVIDER=sqlserver` and an explicit connection string:

```
Provider database error-code mapping passed.
SQL Server dialect rewrites passed.
Production configuration guardrails passed.
Engine under test: provider=sqlserver location=sqlserver
Endpoint coverage: 162/162 expected routes executed.
All sequential role flows completed successfully.
```

`/health/ready` reported `provider=sqlserver` with `fellBackToSqlite=false` for the whole run, so no
part of the suite was answered by SQLite. The SQLite suite remains green and unchanged: the only
production code touched is the SQL Server dialect, plus four statements whose SQL was not portable
(see below).

Done and verified:

- **Schema.** `schema.sqlserver.sql` is generated from `schema.sql` by
  `scripts/generate_sqlserver_schema.py` and applied to a live database: 49 tables, all 61 indexes,
  and the one filtered index keeping its `WHERE` predicate. The database needs a case-sensitive
  collation (`SQL_Latin1_General_CP1_CS_AS`) to match SQLite's text comparison.
- **Provider resolution.** `DB_FORCE_SQLITE` always wins; an explicit `DB_PROVIDER=sqlserver` never
  falls back and fails startup if unreachable; only an inferred provider may fall back to SQLite.
- **Translator.** Beyond the rewrites already listed, these were added and are each pinned by an
  assertion:
  - `GROUP BY` expansion for the fifteen statements that group by one key and select sibling
    columns. Only bare column references are added, never aggregates or expressions.
  - Hoisting of the fourteen inline `IN (WITH RECURSIVE descendants(id) AS (...))` subqueries, which
    T-SQL cannot express at all, with renaming when one statement uses the same name twice for two
    different walks.
  - `UNION` to `UNION ALL` between the anchor and the recursive member of a recursive CTE, which
    SQL Server requires.
  - `julianday` differences to a scaled `DATEDIFF_BIG`, because SQL Server refuses to subtract two
    `datetime2` values.
  - `date`, `datetime` and `strftime` over nested arguments, which a pattern cannot delimit.
  - `CURRENT_TIMESTAMP` to `SYSUTCDATETIME()`, because this schema stores timestamps as text and
    SQL Server would otherwise try to convert an offset-bearing ISO 8601 string to `datetime`.
  - `substr` to `LEFT`/`SUBSTRING`, and `||` to `+`, which T-SQL has no operator for.
  - `GROUP_CONCAT` to `STRING_AGG` with a separator and an unbounded cast.
  - `INSERT OR IGNORE` wrapped so that a duplicate-key error is swallowed, matching SQLite, which
    ignores a uniqueness violation of any constraint and not only the primary key.
- **Harness.** The flow runner accepts `--provider`, resolves the engine through the production
  resolver, and asserts that the API reports the provider the run asked for. It refuses to run
  against a SQL Server database that already holds grievance rows, because leftover state produces
  failures that look like translation defects.

Four application statements were changed because their SQL was not portable, and each change is
behaviour-preserving on SQLite:

- The dashboard and MIS trend queries grouped by the select-list alias `bucket`. SQLite accepts
  grouping by an alias; T-SQL does not, and resolves it to a column that does not exist. They now
  group by the expression.
- The dashboard resolution buckets grouped by the alias `name`, over a long `CASE`. That query now
  derives the bucket in a subquery and groups by the resulting column.
- The compliance event list ordered by `e.rowid`, SQLite's implicit row id, which SQL Server does not
  have. It now orders by `e.id`, which is random rather than insertion-ordered, but `created_at` is
  written with sub-second precision so the ordering stays deterministic.

Known issues, not fixed:

- Two unique indexes exceed SQL Server's 1700-byte nonclustered key limit: `notification_templates`
  (1928 bytes) and `compliance_reminders` (1828 bytes). The generator maps every `TEXT` column to
  `NVARCHAR(450)`, so a three-column unique constraint over long columns cannot be created. The
  indexes exist, so the insert fails only when the indexed columns actually hold long values.
- The `SchedulerService` runs its cron in-process, so more than one API instance would run the
  auto-escalation job more than once.

**Gate:** still not lifted. Do not merge a PR that enables SQL Server in any deployed environment
until the flow suite has also been run against the deployment instance itself, and the two oversized
unique indexes have been dealt with.

Phase 8 remains incomplete pending the broader administration/security review and final
release-readiness checks.
