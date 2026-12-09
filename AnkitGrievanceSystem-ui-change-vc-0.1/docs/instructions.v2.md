
# V2 Detailed Execution Instructions

## 1. Working agreement

V2 starts from the final V1 code on main.

Do not treat V2 as a greenfield rewrite.

The goals are:
- reuse correct V1 behavior;
- make .NET the only V2 backend;
- preserve the current React UI;
- add only approved V2 modules;
- keep clear module boundaries.

## 2. Branch and source rules

All V2 work is on v2.

Reference:
- main
- app/apps/web
- app/apps/api
- backend-dotnet

V2 working paths:
- web
- backend-dotnet

Do not modify app/apps/web for V2.
Do not continue V2 feature development in app/apps/api.

**The node stack is out of scope for V2.** `app/apps/api` and the deployed `grievance-node.service`
stay exactly as they are. V2 is the .NET stack in `backend-dotnet` plus the shared frontend in
`web/`. Do not add V2 features to the node stack, do not keep it in step with the .NET stack, and
do not delete it.

Two consequences that do need care:

- The node stack shares Redis, the SQL Server instance and the database schema. A change to any of
  those must not break it. When a shared resource moves, the node stack's configuration moves with
  it in the same change.
- `web/` is shared between the node stack and the .NET stack. A frontend change for V2 must stay
  backward-compatible with a server that does not implement the new feature, so the frontend keeps
  working against the node stack.

## 3. First task for every module

Before implementation:
1. Read docs/plan-v2.md.
2. Read docs/v2-features-and-patterns.md.
3. Inspect related V1 frontend routes/pages.
4. Inspect V1 API behavior and contracts.
5. Inspect current .NET compatibility implementation.
6. Identify database entities.
7. Identify permissions.
8. Identify audit/history.
9. Identify notifications.
10. Identify reports/exports.
11. Identify localization/help.
12. write down blast radius.
13. ask about unresolved business rules.

Do not begin with new UI files/endpoints before this inspection.

## 4. Ask vs recommend

Ask for clarification when the decision changes:
- workflow semantics;
- legal/compliance decisions;
- sensitive-data visibility;
- status transitions;
- retention;
- document visibility;
- approvals;
- hearing or notice lifecycle;
- advocate access;
- case/grievance relationship.

For implementation choices that do not change business behavior, follow V1 patterns and recommend the least disruptive option.

Never invent business behavior silently.

## 5. Blast-radius exploration

Before changing an existing feature inspect the full impact.

Frontend:
- route and navigation;
- imports;
- shared components;
- hooks;
- endpoint map;
- API types;
- permission checks;
- translations;
- help;
- theme;
- tests.

Backend:
- endpoint;
- authorization;
- business service;
- database entities/columns;
- workflow state machine;
- history/audit;
- notifications;
- scheduled jobs;
- reporting/export;
- object-level access;
- .NET compatibility behavior.

Contract:
- all callers;
- response shape;
- error shape;
- status codes;
- pagination;
- field naming;
- permission behavior.

If the blast radius is larger than expected, reassess before implementation.

## 6. Frontend organization

Public:
- web/src/pages/public/grievance
- web/src/pages/public/case

Internal:
- web/src/pages/internal/grievance
- web/src/pages/internal/case-management
- web/src/pages/internal/notices
- web/src/pages/internal/documents
- web/src/pages/internal/legal
- web/src/pages/internal/compliance

Admin:
- web/src/pages/admin/access
- web/src/pages/admin/master-data
- web/src/pages/admin/workflow
- web/src/pages/admin/notifications
- web/src/pages/admin/reports

Shared:
- web/src/components
- web/src/hooks
- web/src/api
- web/src/utils

Use module folders. Do not mix public/admin/internal workflows in one giant file.

## 7. Backend organization

Keep the existing .NET multi-project solution.

Business module groups:
- Grievance
- CaseManagement, including Hearing
- NoticeManagement
- LegalManagement, including documents and advocates
- ComplianceManagement
- Reporting
- Notifications
- Administration
- Identity/Security
- Audit

A separate .NET project is not required per module.

Do not add generic repository/UoW/MediatR/AutoMapper/shared-kernel layers merely for abstraction.

## 8. UI rules

Reuse:
- PageHeader
- Card/GlassCard/GlassPanel
- Button
- Modal
- Input/Select/Textarea
- StatusBadge
- LoadingScreen
- EmptyState
- ErrorState
- SearchInput
- MetricCard
- DataTable
- Filters
- Timeline

Preserve:
- current theme;
- current layouts;
- current navigation;
- current spacing;
- current responsive behavior;
- English/Hindi;
- help system;
- current modal style.

Use theme tokens. Avoid page-level hard-coded theme colors.

## 9. API rules

Keep endpoint URLs centralized in the V2 API endpoint map.

For each module:
- define endpoints once;
- define types;
- validate inputs;
- authenticate;
- authorize by permission;
- authorize by jurisdiction/object scope;
- validate workflow transition;
- write audit/history;
- queue notifications;
- return the standard response contract.

Do not create page-specific API clients.

## 10. Workflow and data security

Never trust client-provided:
- role;
- permission;
- assignee;
- jurisdiction;
- ownership;
- hidden fields.

Reload authoritative records on the server.

Do not accept arbitrary statuses.

Keep state transitions explicit.

## 11. Documents

Every document action must consider:
- actor;
- owner;
- association;
- visibility;
- MIME/type;
- size;
- hash;
- scan state;
- storage state;
- authorization;
- download authorization;
- audit.

Do not expose raw storage URLs.

## 12. Case hearing meeting links

For online hearings, support two paths:
- Webex integration when configured and authorized;
- manual meeting-link entry as the always-available fallback.

Keep provider-specific logic outside the core hearing business rules as much as practical. The hearing owns the selected meeting mode and link, while Webex is a provider integration.

Do not make V2 dependent on Webex availability for ordinary hearing management.

For WhatsApp hearing invitations/reminders, do not use the WhatsApp API. Prepare the message in the application and invoke the approved external script/manual workflow. Keep this mechanism replaceable and auditable.

## 13. Notifications

All module notifications use the shared notification service.

Never call SMS/email providers directly from core transaction code.

Core transaction success must not depend on an external delivery provider.

Each new event needs:
- event code;
- template;
- recipient rule;
- channel;
- delivery state;
- auditability.

## 14. Reporting

Reports and exports are data-access operations.

Apply the same permission, jurisdiction and object-level rules as normal endpoints.

Never create a report query that silently bypasses data visibility.

## 15. Testing

**Tests are part of the feature, not follow-up work.** Every change that adds or alters behaviour
lands with its tests in the same commit. Never merge a feature or a PR that leaves the suite
untouched for a behaviour it introduced.

**Pair every rejection assertion with a positive case for the same path.** A block of tests that
only asserts `403`/`404`/`409` also passes against an implementation that rejects *everything* on
that path, or that compares against the wrong organization. Where a change adds a new validation,
assert both that the invalid input is refused and that valid same-tenant input still succeeds on
the same route. Confirm the assertion has teeth by mutating the code to the wrong-but-plausible
behaviour and checking that only the positive case fails.

**A green Linux CI run does not mean the suite passes everywhere.** Run new suites locally on the
platforms contributors use before trusting CI. Leaked file handles and case-sensitivity are the
usual culprits: unlinking an open file succeeds on Linux but fails on Windows, and a test that
holds a handle open will pass in CI while breaking every Windows run. In Python, `with
sqlite3.connect(...)` ends the transaction but does **not** close the connection, so it needs
`contextlib.closing`. Where a behaviour is inherently platform-specific (creating a symbolic
link, for example), skip explicitly with a reason rather than letting the test pass vacuously.

Required when adding any feature or module:

- register every new route in `Grievance.ApiTests/EndpointCoverage.Expected`. `AssertComplete` fails
  both on an expected route that was never exercised and on a route exercised but never registered,
  so an untallied endpoint cannot hide;
- add the new flow to `ApiFlowRunner` and keep the numbered step output accurate;
- update `web/src/**/__tests__` for any frontend behaviour, guard or permission change;
- run `pnpm check` (typecheck, lint, test, build) and
  `dotnet run --project Grievance.ApiTests` locally, and confirm both actually ran on CI rather than
  trusting a green tick.

**Access-control coverage is mandatory.** For any new module that scopes data by permission,
jurisdiction or assignment, add negative cross-role assertions: a user inside the scope must succeed,
and a user in a different jurisdiction must be denied both directly and through the list projection.
Two separate defects shipped in V2 precisely because a whole feature flow ran solely as the super
administrator, who holds the state-wide scope and therefore bypasses every scoping branch.

When reviewing or merging:

- merge the base branch into the feature branch first, then validate. A green check on a stale base
  proves nothing about the merged result;
- treat a GitHub auto-merge of `ApiFlowRunner`, `DatabaseSeeder` or `DatabaseInitializer` as
  high-risk and re-read the merged file. These have auto-merged cleanly and still been wrong;
- prove each fix has teeth by reverting it in isolation and confirming the suite fails, then restore.

Major modules should cover:
- happy path;
- invalid input;
- unauthorized action;
- out-of-scope object;
- protected identity;
- invalid workflow transition;
- notification behavior;
- audit/history;
- document security.

V2 end-to-end acceptance should cover:
public user -> grievance submission -> tracking;
internal officer -> assignment -> workflow -> resolution;
transfer request -> decision;
escalation;
hearing creation/update;
notice issue;
legal case;
advocate access;
compliance overdue;
contempt flag;
reports/exports;
admin configuration.

## 16. V1 compatibility

Preserve:
- route meaning;
- permission semantics;
- status names;
- public/internal separation;
- data visibility;
- notification behavior.

If V2 conflicts with V1:
1. identify the conflict;
2. inspect blast radius;
3. recommend the least disruptive solution;
4. ask for confirmation before a breaking change.

## 16a. Scope composition rules

- Assigned scope and jurisdiction scope are **alternatives, not cumulative**. `AssertAccess` and the
  list projection must agree on this. Combining them with AND, or returning early on one of them,
  hides records the user is entitled to see.
- A role holding the state-wide scope bypasses scoping entirely, so a suite that only ever runs as
  that role exercises nothing. Always include at least one scoped role.
- Do not give a sub-state role a state-wide read scope. `DISTRICT_MANAGER` sits below the state in
  the designation hierarchy and receives only the `*_JURISDICTION` and `*_ASSIGNED` variants.
- Deny by default when no scope resolves, including when the jurisdiction permission is held but no
  jurisdiction is set.
- A helper that exists but is never called is not protection. Confirm every scoping helper has a call
  site; one list endpoint shipped with an access-scope helper that had zero call sites.

## 16b. Persistence and schema changes

- `DatabaseInitializer.Initialize` is the migration mechanism and runs on **every startup**, not only
  the first. `DatabaseSeeder.Seed` calls it before seeding.
- Every grant in both is `INSERT OR IGNORE`, which can never remove a permission. A correction to a
  permission set must be an idempotent `DELETE`, or it will not apply to an already-seeded database
  and will be silently re-applied on the next boot.
- **Fixing only the seeder is not a fix.** The initializer re-grants the same permissions
  independently, so an existing deployment keeps the old behaviour and re-breaks it on every restart.
  Change every grant site.
- On a fresh database the initializer's role-permission grants are a no-op, because it runs before
  the roles and permissions exist. That is why a seeder-only fix can appear to work locally while
  doing nothing in production. Verify against a database that is already seeded.
- Additive column changes go through `AddColumnIfMissing`, which uses the provider-neutral
  `IDb.ColumnNames` rather than `PRAGMA`.

## 16c. Optional module activation policy

Advocate / Legal Adviser Management and Compliance & Contempt are implemented optional modules, **disabled by default**. Their settings are `modules.legalManagement` and `modules.complianceManagement`, each stored as `{"enabled":false}` by default. Only a protected system administrator can change these settings through the audited System Settings flow.

Availability must be enforced server-side across each module's complete route group and any related manual/background processing. Navigation hiding alone is insufficient. Missing or invalid settings must fail closed. Default initialization must be idempotent and must not overwrite an explicit setting on an existing database.

Do not gate Case & Hearing, Summons & Notices, the shared Legal Document Repository, or shared notifications. Preserve existing authorization, jurisdiction, assignment, auditing and tests when an optional module is enabled. Dashboard/MIS integrations must omit optional module sections when disabled.

## 16d. Administrative tenant boundaries

- For every administrative update by ID, reload the target record on the server and validate organization ownership before applying changes. Return a non-disclosing not-found response for cross-organization targets.
- Global system settings and the organization directory must require a protected system administrator; do not rely on `SETTINGS_MANAGE` alone for global data with no tenant ownership field.
- Jurisdiction parent updates must require a parent in the same organization and prevent cycles in the hierarchy.
- Add flow tests that prove both the permitted same-tenant case and the forbidden cross-tenant/global cases. Ensure route coverage includes each added regression request.
- A shared "may this actor configure this organization" validator that raises forbidden is correct on **create**, where the organization comes from the request body and the caller can already name any value. It is wrong on **update**, where the organization is read back from the stored record: there, forbidden confirms to a caller probing arbitrary IDs that the record exists in another tenant. Update-by-ID handlers must raise their own not-found check before any other authorization decision.
- Check organization ownership **before** rank, ceiling, or hierarchy checks. A record that belongs to another organization must return not-found even when the actor would also have failed a later check for an unrelated reason; otherwise the two cases are indistinguishable to the caller.
- For routing and escalation configuration, validate jurisdiction, category, priority and target designation organization IDs against the rule's organization on both create and update. Foreign keys do not ensure tenant consistency across related rows.
- When the server narrows an endpoint to a class of actor that permissions alone cannot express (a protected system administrator, an owning tenant, an unauthenticated caller), the client gate must be widened to the same rule in the same change. A page gated only on a permission the actor holds but the endpoint refuses becomes a screen that can only fail, and the user is sent to it deliberately by the navigation and by the post-login landing path. Expose the deciding fact in the session contract (`/auth/me`), not as a separate probe, and pin it with an API test: if the flag ever drifts, the client silently renders the forbidden page again.

## 16e. Backup and restore verification

- Back up the live SQLite database with SQLite's online backup API so committed WAL transactions are included; do not copy only the database file while it is active.
- Back up the configured upload-storage tree with the database as a paired recovery set. Quiesce upload/delete operations during the pair because two separate filesystem resources are not snapshotted atomically.
- Include a manifest containing the database checksum and per-file storage checksums. Verify SQLite integrity, the exact storage inventory and a restore into a new path.
- Never overwrite a live or existing restore directory by default. Conduct deployment restore drills against isolated paths, configure DATABASE_PATH and STORAGE_PATH to the restored resources, verify readiness and smoke-test an authorized document download.
- Distinguish automated artifact validation from production recovery sign-off; keep Phase 8 open until an operator-run isolated restore and final security/release review pass.

## 16f. Approved document integrity

- For grievance-document downloads, trust neither the stored filename nor the filesystem path merely because the record says the document is approved.
- Validate the stored filename, reject symlink/reparse-point files and an approved folder redirected through a symlink, and keep resolution inside the approved storage directory.
- Verify the stored SHA-256 recorded at upload/scan time before serving document bytes. Missing, unreadable, redirected or modified content must fail closed with a non-disclosing error.
- Apply the integrity check to **every** approved download, not only the grievance-document one. Shared document repositories, legal-document repositories and any future versioned file reach storage through different services, so hardening the single `Open` path leaves the others serving tampered bytes. Keep one verification helper on the storage abstraction and require callers to pass the recorded hash; never let a caller opt out by omitting it.
- Add E2E checks for changed bytes and for a symlink to byte-identical content; keep existing authorization, visibility and audit checks in place.

## 16g. Database providers (SQL Server primary, SQLite supported)

- All data access goes through `Grievance.Persistence.Database.IDb`. Services, endpoints and jobs must not name `SqliteDb`, `SqlConnection` or `SqliteConnection`; take `IDb`, or `DbConnection`/`DbTransaction` inside transaction callbacks. A concrete type in a constructor is not caught by the compiler when it is resolved by DI, so a missed conversion only fails at startup — sweep for it deliberately.
- Application SQL is written in a portable subset and translated per engine in one place. Do not branch on provider inside a service.
- **Provider resolution is decided once, at startup, by `DatabaseProviderResolver`, and the rules are asymmetric on purpose.** A silent substitution of the datastore is far more damaging than a failed start, because it writes grievance records somewhere the operator is not looking and a second instance on SQL Server will not see them.
  - `DB_FORCE_SQLITE=true` or `--sqlite` always wins and suppresses the SQL Server probe entirely. Enforce it in **both** `AppOptions` and the resolver; neither alone is sufficient, and the deploy scripts depend on it.
  - An explicit `DB_PROVIDER=sqlserver` **never** falls back. If the server is unreachable, startup fails. Do not "helpfully" downgrade this.
  - An explicit `DB_PROVIDER=sqlite` never probes and never falls back.
  - When the provider was only *inferred* from the presence of a connection string, an unreachable server falls back to SQLite with a warning, and a `LogCritical` in production. This is the development convenience path.
- Report the resolved engine at startup, on `/health/ready` (`provider`, `providerReason`, `fellBackToSqlite`, `databaseLocation`), and through `IDb.ProviderName`. A fallback that is not observable is the failure mode above, reproduced.
- `DatabaseSelection.FellBackToSqlite` must be asserted in tests; a suite that only checks "it started" passes against an implementation that silently fell back.
- Classify database failures by **meaning**, not by provider type. Mapping a constraint violation by catching one provider's exception type means the same input returns a different HTTP status on the other engine, and a SQLite-only test suite cannot see it: `SqliteException` 1555/2067 must mean the same thing as `SqlException` 2627/2601. Keep the code sets in the persistence layer (`ProviderErrors`) and pin them with assertions on the code predicates, because provider exceptions cannot be constructed in a test and because create endpoints that pre-check uniqueness satisfy the 409 through an explicit conflict without ever exercising the driver mapping.
- When SQL Server is the target, the SQLite path must stay provably unchanged: the full flow suite runs unchanged against SQLite, and both layers of the force/precedence rules are tested by mutation.

## 17. Sequence
Recommended implementation order:
1. V2 API foundation
2. authentication/authorization
3. grievance compatibility/completion
4. case + hearing
5. notices/summons
6. legal documents
7. advocate/legal adviser
8. compliance/contempt
9. dashboard/MIS
10. notifications
11. administration refinement
12. security hardening
13. frontend integration cleanup
14. regression/UAT
15. release readiness

## 18. Documentation maintenance

After each module:
- update docs/plan-v2.md status/checklist;
- update docs/v2-features-and-patterns.md for reusable V2 patterns;
- update this file when a review exposes a reusable rule or a recurring defect class;
- update the tests for the module in the same change, per section 15;
- record significant API/business-rule decisions;
- record deviations from V1 and why.

## 19. Final instruction

When in doubt:
- inspect existing code;
- inspect all consumers;
- assess blast radius;
- ask for clarification on business decisions;
- recommend based on existing V1 patterns;
- do not silently invent behavior.
