
# V2 Features and V1 Patterns

## Purpose

This document records the final V1 frontend/backend patterns that V2 must preserve and extend. Main is the baseline.

## V1 frontend structure

Reference: app/apps/web/src

Important areas:
- app: routing and providers
- api: API client, endpoint map, API types
- auth: authentication and route guards
- components: shared visual primitives
- help: contextual help registry
- hooks: shared hooks
- i18n: English/Hindi localization
- layouts: PublicLayout and InternalLayout
- pages/public: citizen-facing pages
- pages/internal: operations pages
- pages/admin: configuration/admin pages
- pages/common: forbidden/not-found
- theme: ThemeProvider/themes
- styles.css: global tokens/styles
- utils: formatting

V2 frontend is web/src after copying the final V1 web app.

## Current V1 product surfaces

### Public

Current examples:
- Public home
- Public login/OTP
- Public dashboard
- Submit grievance
- My grievances
- Track grievance
- Public grievance/case detail
- Timeline/reopen
- Notifications
- Help/FAQ

Reference files:
- app/apps/web/src/pages/public/PublicHomePage.tsx
- app/apps/web/src/pages/public/PublicLoginPage.tsx
- app/apps/web/src/pages/public/PublicDashboardPage.tsx
- app/apps/web/src/pages/public/SubmitGrievancePage.tsx
- app/apps/web/src/pages/public/MyGrievancesPage.tsx
- app/apps/web/src/pages/public/TrackGrievancePage.tsx
- app/apps/web/src/pages/public/PublicCaseDetailPage.tsx

### Internal

Current examples:
- Internal dashboard
- Case list
- Assigned/jurisdiction queues
- Escalated queue
- SLA-breached queue
- Case detail
- Helpdesk grievance creation
- Reports
- Notifications
- Profile

Reference files:
- app/apps/web/src/pages/internal/InternalDashboardPage.tsx
- app/apps/web/src/pages/internal/CaseListPage.tsx
- app/apps/web/src/pages/internal/CaseDetailPage.tsx
- app/apps/web/src/pages/internal/HelpdeskSubmissionPage.tsx
- app/apps/web/src/pages/internal/ReportsPage.tsx

### Admin

Current examples:
- Organizations/configuration
- Jurisdictions
- Designations
- Users
- Roles
- Permissions
- Categories
- Priorities/SLA
- Routing rules
- Escalation rules
- Notification templates
- Audit logs
- Reports
- Settings

Reference files:
- app/apps/web/src/pages/admin/AdminResourcePage.tsx
- app/apps/web/src/pages/admin/UsersPage.tsx
- app/apps/web/src/pages/admin/RolesPage.tsx
- app/apps/web/src/pages/admin/AuditLogsPage.tsx
- app/apps/web/src/pages/admin/SettingsPage.tsx

## Route pattern

Routes are centrally defined in app/apps/web/src/app/App.tsx.

Current route namespaces:
- /public
- /department
- /admin

Keep the same application shells and attach V2 modules to the correct surface.

Do not create a second router or a separate visual application for each module.

## Authorization pattern

Frontend route protection uses:
- actor type: public/internal
- optional permission code

The backend is authoritative.

V1 also has:
- dynamic roles;
- dynamic permissions;
- jurisdiction hierarchy;
- object-level grievance access;
- protected identities and roles;
- transfer-specific permissions;
- escalation-specific permissions.

V2 extends this model to cases, hearings, notices, documents, legal and compliance.

Never replace permission-based rules with role-name checks when the permission model can express the rule.

## Optional module availability

Advocate / Legal Adviser Management and Compliance & Contempt are implemented but **disabled by default**. Their persisted setting keys are `modules.legalManagement` and `modules.complianceManagement`, each shaped as `{"enabled":false}` by default. Only a protected system administrator can change these flags through the existing audited System Settings endpoint.

The API must enforce the flags on complete module route groups; hiding menu entries is not authorization. Direct frontend routes must fail closed, and compliance scheduled/manual processing must not run while Compliance & Contempt is disabled. Missing or malformed setting values mean disabled. Default seeding is idempotent and must not reset an administrator's explicit choice.

These flags do not disable Case & Hearing Management, Summons & Notice Management, the shared Legal Document Repository, or general notifications. Dashboard/MIS must only include legal/compliance-specific metrics and reports when the relevant optional module is enabled. Existing permissions, jurisdiction/assignment scopes and audits still apply after enablement.

## API client pattern

Reference: app/apps/web/src/api/client.ts

Preserve:
- VITE_API_URL base path;
- cookie credentials;
- CSRF header;
- automatic refresh after 401;
- ApiError handling;
- download helper;
- unwrap;
- queryString.

Reference: app/apps/web/src/api/endpoints.ts

Keep endpoint paths centralized.

Reference: app/apps/web/src/api/types.ts

Keep request/response types centralized and predictable.

## UI system

Reference: app/apps/web/src/components/ui.tsx

Important reusable primitives:
- Button
- Card
- GlassPanel
- GlassCard
- PageHeader
- HelpButton
- Label
- Input
- Select
- Textarea
- Modal
- StatusBadge
- LoadingScreen
- EmptyState
- ErrorState
- SearchInput
- MetricCard

Also use existing DataTable, Filters and Timeline components.

Do not create one-off copies of shared primitives.

## Modal pattern

Current modal:
- centered fixed dialog;
- backdrop;
- sticky header;
- bounded width;
- scrollable body;
- shared radius/border/shadow tokens;
- close button.

V2 large workflows should compose inside this existing modal system.

## Theme pattern

Reference:
- app/apps/web/src/theme/ThemeProvider.tsx
- app/apps/web/src/theme/themes.ts
- app/apps/web/src/styles.css

V1 uses CSS custom properties and theme IDs.

Themes include:
- sky
- purple
- emerald
- yellow
- red
- dark
- midnight
- cosmic

V2 must preserve the theme system and use tokens instead of hard-coded component colors.

## Localization pattern

Reference:
- app/apps/web/src/i18n/LanguageProvider.tsx
- app/apps/web/src/i18n/translations.ts
- app/apps/web/src/i18n/translator.ts
- app/apps/web/src/i18n/DocumentTranslator.tsx

V2 supports English/Hindi.

New UI must:
- use translation keys;
- preserve Hindi line-height/accessibility behavior;
- avoid permanent English-only strings;
- keep labels/status/messages consistent.

## Help pattern

Reference: app/apps/web/src/help/registry.ts

V2 should use helpKey/HelpButton for complex workflows. Do not add a separate tooltip/help system.

## Data display pattern

Use:
- DataTable
- Filters
- cursor/page pagination as appropriate
- StatusBadge
- PageHeader
- MetricCard
- Timeline
- Loading/Empty/Error states

Use these patterns for case, hearing, notice, legal, compliance and report queues.

## V1 grievance behavior to preserve

The current workflow includes:
- reference number;
- public submission;
- internal/helpdesk submission;
- assignment/reassignment;
- status changes;
- remarks;
- information requests;
- transfer request/decision;
- direct transfer;
- escalation;
- resolution;
- review;
- close;
- reopen;
- citizen update acknowledgement;
- history/timeline;
- documents;
- notifications;
- SLA queues;
- jurisdiction queues;
- permission-based access.

Current status values include:
OPEN, ASSIGNED, IN_PROGRESS, MORE_INFO_REQUIRED, TRANSFERRED, ESCALATED, RESOLVED, UNDER_REVIEW, CLOSED, REOPENED, REJECTED.

Do not casually rename/change them. A status change affects state validation, UI actions, history, reporting, notifications and access.

## Transfer pattern

V1 transfer is more than an assignee swap.

It can include:
- target jurisdiction;
- target category;
- target designation;
- eligible assignee;
- request;
- manager decision;
- direct transfer;
- immutable transfer history;
- notification;
- public message.

Preserve the distinction between requested transfer, approval/decision and completed transfer.

## Escalation pattern

Escalation can be:
- manual;
- automatic.

It uses:
- manager/reporting hierarchy;
- designation rank;
- jurisdiction hierarchy;
- escalation levels;
- audit/history;
- notification.

V2 compliance escalation should use a similar auditable pattern but remain a separate business rule.

## Document pattern

V1 documents have:
- uploader;
- original/stored name;
- MIME type;
- size;
- SHA-256;
- document type;
- visibility;
- scan status;
- storage status.

Extend this security pattern for legal documents rather than creating unsecured file handling.

## Notification pattern

V1 supports:
- in-app;
- SMS;
- email;
- templates;
- delivery state;
- outbox/queued processing;
- retries;
- read state.

New modules use the shared notification mechanism. Do not call SMS/email directly from a case endpoint.

## Audit pattern

V2 must audit important state/data mutations, including:
- assignment;
- transfer;
- escalation;
- status changes;
- approvals/decisions;
- notice issue;
- hearing changes;
- case updates;
- compliance decisions;
- admin configuration;
- document actions where appropriate.

## Case & Hearing online meeting pattern

Case hearings may be physical or online. For online hearings, V2 supports two meeting-link modes:

1. **Webex integration** — when configured and authorized, the backend creates the scheduled Webex meeting and stores the returned meeting information/link against the hearing. Webex officially provides a Meetings REST API with create/manage meeting operations and an authorization scope for scheduled meeting writes.
2. **Manual link** — an authorized user can enter an external meeting URL directly. This path must remain fully functional without Webex credentials or availability.

The hearing record should retain the selected mode and link so the rest of the case workflow does not depend on the provider.

## WhatsApp hearing invitation pattern

For V2 hearings, WhatsApp sending is deliberately **not** implemented through the WhatsApp API.

The application should:
- generate a ready-to-send invitation/reminder message from the hearing data;
- include case/hearing date, time, venue or online mode, and the permitted meeting link;
- provide a script-assisted/manual send action using the deployment's approved external script/process;
- record the send/preparation state for audit where applicable.

Do not place WhatsApp automation details inside the core case/hearing domain. The external script mechanism must remain replaceable.

Official Webex references:
- https://developer.webex.com/en-us/docs/api/v1/meetings/create-meeting.html
- https://developer.webex.com/meeting/docs/meetings

## V2 UI folder organization

Use:
- web/src/pages/public/grievance
- web/src/pages/public/case
- web/src/pages/internal/grievance
- web/src/pages/internal/case-management
- web/src/pages/internal/notices
- web/src/pages/internal/documents
- web/src/pages/internal/legal
- web/src/pages/internal/compliance
- web/src/pages/admin/access
- web/src/pages/admin/master-data
- web/src/pages/admin/workflow
- web/src/pages/admin/notifications
- web/src/pages/admin/reports

Shared logic remains under components/hooks/api/utils.

## V2 .NET module organization

Use the existing modular-monolith solution with business-oriented module folders.

Recommended:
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

Case + Hearing stay together.

## Administrative tenant boundaries

- Every update-by-ID operation must load the authoritative target record and verify organization ownership before changing it. Do not trust IDs supplied by the client or rely on list filtering.
- Global `system_settings` values and the global organization directory are protected-system-administrator operations. A permission grant alone must not make global data visible or writable to a scoped administrator.
- Jurisdiction parent changes must keep the hierarchy inside one organization and reject self-parenting or moving a node below its own descendant.
- Negative security tests must be paired with in-scope success checks: prove that an own-organization update still works while cross-organization writes and global settings access are denied.

### Rule configuration references

- Routing and escalation rules are tenant-owned records. Their jurisdiction, category, priority and target designation references must belong to the same organization.
- Foreign keys validate that referenced IDs exist; they do not enforce tenant ownership across related records. Validate organization IDs on both create and update before writing a rule.
- Centralize the checks, use fixed internal table names, and test each reference type independently on create and update.

## Important anti-patterns

Do not:
- duplicate API clients;
- hard-code role names;
- rely on UI authorization;
- duplicate theme colors;
- create separate modal systems;
- encode core business rules only in React;
- expose internal data to public actors;
- bypass scope rules in reports;
- call external notification providers inside core database transactions;
- silently change V1 status semantics;
- modify app/apps/web for V2;
- continue feature work in app/apps/api for V2;
- add unapproved features.

## Blast-radius checklist

Before modifying an existing feature, inspect:
1. route/navigation;
2. page/component;
3. API endpoint;
4. backend authorization;
5. database entities;
6. history/audit;
7. notifications;
8. reports/exports;
9. all direct consumers;
10. tests;
11. localization/help;
12. related modules.

If the change has a business-rule impact, ask before implementing.

## High-value V1 reference files

Frontend:
- app/apps/web/src/app/App.tsx
- app/apps/web/src/layouts/PublicLayout.tsx
- app/apps/web/src/layouts/InternalLayout.tsx
- app/apps/web/src/components/ui.tsx
- app/apps/web/src/styles.css
- app/apps/web/src/theme/themes.ts
- app/apps/web/src/api/client.ts
- app/apps/web/src/api/endpoints.ts
- app/apps/web/src/api/types.ts

Backend:
- app/apps/api/src/modules/cases/routes.ts
- app/apps/api/src/lib/workflow.ts
- app/apps/api/src/lib/case-access.ts
- app/apps/api/src/lib/admin-access-policy.ts
- app/apps/api/src/services/case.service.ts
- app/apps/api/src/services/file.service.ts
- app/apps/api/src/services/notification.service.ts
- app/apps/api/src/database/schema.sql

.NET reference:
- backend-dotnet/docs/ARCHITECTURE.md
- backend-dotnet/docs/API-COMPATIBILITY.md
- backend-dotnet/Grievance.Application
- backend-dotnet/Grievance.Persistence
- backend-dotnet/Grievance.Infrastructure
- backend-dotnet/Grievance.Api


## Backup and restore operations

- Back up SQLite through its online backup API rather than copying a live database file; a committed transaction may still be present in the WAL.
- Treat the database and upload storage as a paired recovery set. Their snapshots are not atomic together, so quiesce upload and delete operations while producing the pair.
- Store a manifest with a database checksum and checksums for each regular storage file. Verify the database integrity and exact storage inventory, and test a restore to a clean, separate path.
- A successful artifact verification is not production recovery sign-off. Start an isolated instance on the restored paths and check readiness plus a representative database-backed workflow and authorized upload download.

## Approved document download integrity

- On download, reload the approved document record and resolve only a plain stored filename beneath the configured approved storage directory.
- Reject symlink/reparse-point files and an approved directory that is itself a reparse point. A path being inside the lexical storage root is not enough if filesystem links redirect it.
- Recompute SHA-256 and compare it with the value recorded at upload/scan time before serving grievance-document bytes. If the file is missing, redirected, unreadable, or modified, fail closed without exposing filesystem paths.
- Pin both content-tampering and byte-identical symlink attempts in the existing end-to-end download flow.
