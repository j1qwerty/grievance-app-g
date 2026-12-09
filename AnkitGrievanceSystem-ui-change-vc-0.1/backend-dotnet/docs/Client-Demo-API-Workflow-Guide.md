# Grievance Redressal & Commission Case System — Client Demo & Postman Workflow Testing Guide

**Prepared for:** Client Stakeholder Demonstration & Acceptance Testing  
**API Platform:** ASP.NET Core (.NET) + SQLite / SQL Server  
**Postman Collection:** `docs/postman/Grievance-Redressal-Workflow-Demo.postman_collection.json` (79 chained requests across 8 folders)  
**Postman Environment:** `docs/postman/Grievance-Local-Demo.postman_environment.json`  
**Sample Upload Attachment:** `docs/postman/sample-evidence.pdf`

---

## 1. Executive Summary & Demo Scope

This demonstration package validates the complete end-to-end lifecycle of a public grievance from Citizen Portal intake through officer investigation, supervisory separation of duties, Commission hearings and formal orders, template-driven notices, physical file custody tracking, document repository versioning, MIS analytics, automated scheduled reports, and audit logging.

### Key Capabilities Covered
- **Citizen Portal Intake & Tracking:** OTP registration/login (`DEV_RETURN_OTP` demo support), citizen demographics (`gender`, `dateOfBirth`, `districtId`, `address`), email OTP verification, grievance submission with `incidentDate` & `location`, SHA-256 scanned PDF upload, update acknowledgment, and mobile-verified public tracking.
- **Role-Based Workflow & Separation of Duties:** District Grievance Officer (`IN_PROGRESS`, remarks, transfer request, resolution submission) -> District Manager (transfer decision) -> Reviewing Officer (approval & formal closure).
- **SLA Monitoring & Auto-Escalation:** Real-time `sla-warning` (near-breach) and `sla-breached` queues plus on-demand escalation engine execution.
- **Commission Hearings & Cause List:** Linked legal case registration, online hearing scheduling, filtered Cause List query, proceeding minutes, formal orders, WhatsApp invite preparation, and 24-hour reminder dispatch.
- **Notices, Physical File Movement & Records Repository:** Dynamic template notice generation, issuing & reminders, delivery receipt logging, physical file `DISPATCHED -> RECEIVED -> RETURNED` custody trail, and versioned PDF repository uploads.
- **Analytics, Scheduled Reports & Compliance Audit:** Summary & MIS reporting, recurring report schedules (`DAILY`/`WEEKLY`/`MONTHLY`), immediate execution, and immutable audit trail inspection.

---

## 2. Pre-Demo Setup & Postman Import Instructions

1. **Start the Backend API:** Ensure the .NET API is running locally on `http://localhost:4000` with `DEV_RETURN_OTP=true` (configured in `backend-dotnet/.env`) so OTP steps auto-populate `{{citizenOtp}}` and `{{emailOtp}}` cleanly during live demo runs.
2. **Import into Postman Desktop:**
   - Open Postman -> **Import** -> select `docs/postman/Grievance-Redressal-Workflow-Demo.postman_collection.json` and `docs/postman/Grievance-Local-Demo.postman_environment.json`.
   - Select **`Grievance System — Local Demo (localhost:4000)`** in the top-right Environment dropdown.
3. **Configure Sample PDF Attachment for Upload Steps (Postman Desktop):**
   - In Postman Desktop, file paths in `form-data` either resolve from Postman's configured **Working Directory** or require re-selecting the file once.
   - Set Postman **Settings -> General -> Working directory** to `f:\SpraTech\AnkitGrievanceSystem\backend-dotnet\docs\postman` so `sample-evidence.pdf` loads automatically on all 4 upload requests (Steps `01.08`, `02.10`, `05.11`, `05.12`).
4. **Automated Cookie & CSRF Handling (Zero Manual Setup):**
   - The API issues `HttpOnly` JWT cookies (`access_token`, `refresh_token`) alongside `csrf_token` and validates `X-CSRF-Token` on every state-changing request (`POST`, `PUT`, `PATCH`, `DELETE`).
   - Collection-level **Test** and **Pre-request** scripts automatically extract `csrf_token`, store `{{csrfToken}}`, attach `X-CSRF-Token`, compute `{{todayDate}}`, `{{pastIncidentDate}}`, `{{futureHearingAt}}`, and `{{uniqueTag}}`, and chain IDs (`{{grievanceId}}`, `{{legalCaseId}}`, `{{hearingId}}`, `{{noticeId}}`, `{{movementId}}`, etc.).
5. **Running the Live Demo:**
   - **Full Automated Replay:** Click the collection -> **Run** -> **Run Grievance Redressal & Commission Case System**. All 8 folders execute sequentially and assert HTTP `200`/`201` + `success: true` + domain state.
   - **Interactive Presenter Walkthrough:** Run folders `00` through `07` step-by-step while narrating each stakeholder perspective to the client.
   - *Rate-Limit Note:* Citizen mobile OTP requests are rate-limited to **5 requests per 10 minutes** per mobile number (`9876543210`). Because one full collection run uses 2 citizen OTP logins, up to 2 full back-to-back runs succeed within 10 minutes without changing `citizenMobile`.

---

## 3. Demo Credentials & Seeded Reference Identifiers

| Stakeholder Role | Username / Mobile | Password / Auth | Scope & Purpose in Demo |
| :--- | :--- | :--- | :--- |
| Citizen Applicant | `9876543210` (`PUB_DEMO`) | Mobile OTP (`debugOtp`) | Profile update, email verification, grievance submission, evidence upload, tracking, reopen |
| Grievance Officer | `lucknow.officer` | `Officer@12345` | Lucknow District; inspects assigned/warning queues, updates status, requests transfer, resolves |
| District Manager | `lucknow.manager` | `Officer@12345` | Lucknow District; reviews jurisdiction cases, approves pending transfer requests |
| Reviewing Officer | `lucknow.reviewer` | `Officer@12345` | Lucknow District; approves submitted resolution (`RESOLVED`) and performs formal closure (`CLOSED`) |
| Helpdesk Operator | `helpdesk` | `Officer@12345` | Walk-in citizen counter registration (`POST /api/v1/cases/helpdesk`) |
| System Administrator | `admin` | `Admin@12345` | Legal cases, hearings, cause list, notices, file movements, repository, MIS & schedules, audit |

**Key Seeded Identifiers in Environment:** `districtId = JUR_LUCKNOW`, `categoryId = CAT_POTHOLE` (transfer target `CAT_STREETLIGHT`), `priorityId = PRI_HIGH`, `noticeTemplateId = TPL_NOTICE_HEARING`.

---

## 4. Client Presentation Walkthrough & Request Checklist

### 00. System Health & Public Lookups

Presenter Talking Point: Start by proving platform health, live database connectivity, optional module flags, and dynamic public master data (75 districts, category hierarchy, SLA priorities).

| # | Step Name | Method | Endpoint | Purpose & Assertions |
| :---: | :--- | :---: | :--- | :--- |
| 1 | 01. Health Live | `GET` | `/health/live` | Confirms API host process is running. |
| 2 | 02. Health Ready (DB Check) | `GET` | `/health/ready` | Verifies database connectivity and active provider. |
| 3 | 03. Public Lookups (Districts, Categories, Priorities) | `GET` | `/api/v1/lookups/public` | Loads active districts, service category hierarchy, and priority SLAs. |

### 01. Workflow 1 — Citizen Intake, Profile & Tracking

Presenter Talking Point: Walk through the Citizen Portal journey. The citizen authenticates via mobile OTP, completes demographic profile and email verification, submits a road-safety grievance with incident date/location and PDF evidence, and creates a second grievance to demonstrate cross-category transfer cleanly. Notice the API immediately auto-routes the grievance to the Lucknow Grievance Officer and masks protected details safely.

| # | Step Name | Method | Endpoint | Purpose & Assertions |
| :---: | :--- | :---: | :--- | :--- |
| 1 | 01. Citizen Request Mobile OTP | `POST` | `/api/v1/public/auth/request-otp` | Generates 6-digit SMS OTP. In demo mode (DEV_RETURN_OTP=true), captures debugOtp into {{citizenOtp}}. |
| 2 | 02. Citizen Verify OTP & Sign In | `POST` | `/api/v1/public/auth/verify-otp` | Verifies OTP, issues HttpOnly access/refresh cookies + csrf_token cookie. |
| 3 | 03. Check Citizen Session (/auth/me) | `GET` | `/api/v1/auth/me` | Confirms active citizen actor session and profile fields. |
| 4 | 04. Update Citizen Profile | `PUT` | `/api/v1/public/profile` | Updates citizen demographics, district, and postal address. |
| 5 | 05. Request Email Verification OTP | `POST` | `/api/v1/public/auth/request-email-verification` | Generates email verification OTP and stores {{emailOtp}} in demo mode. |
| 6 | 06. Verify Citizen Email | `POST` | `/api/v1/public/auth/verify-email` | Marks citizen email as verified and persists emailVerifiedAt. |
| 7 | 07. Submit Primary Grievance (Auto-Routed) | `POST` | `/api/v1/public/grievances` | Submits grievance, runs routing engine (assigns Lucknow Grievance Officer), generates unique UPGR reference number. |
| 8 | 08. Upload Citizen Evidence PDF | `POST` | `/api/v1/public/grievances/{{grievanceId}}/documents` | Uploads supporting PDF, computes SHA-256 hash, scans & approves attachment. |
| 9 | 09. Submit Secondary Grievance (For Transfer Workflow) | `POST` | `/api/v1/public/grievances` | Creates a fresh secondary grievance used to demonstrate Officer transfer request -> District Manager approval idempotently. |
| 10 | 10. Citizen View Grievance Detail & Assigned Office | `GET` | `/api/v1/public/grievances/{{grievanceId}}` | Verifies citizen-safe payload exposing assignedOffice, upcomingHearings, finalOrders, and attachments. |
| 11 | 11. Citizen View Public Timeline | `GET` | `/api/v1/public/grievances/{{grievanceId}}/timeline` | Validated via Postman status & JSON envelope checks. |
| 12 | 12. Citizen Acknowledge Update | `POST` | `/api/v1/public/grievances/{{grievanceId}}/acknowledge` | Validated via Postman status & JSON envelope checks. |
| 13 | 13. Public Track by Reference & Mobile | `GET` | `/api/v1/public/track/{{grievanceRef}}?mobile={{citizenMobile}}` | Validated via Postman status & JSON envelope checks. |
| 14 | 14. Citizen In-App Notifications | `GET` | `/api/v1/notifications/?page=1&pageSize=20` | Validated via Postman status & JSON envelope checks. |
| 15 | 15. Citizen Logout | `POST` | `/api/v1/auth/logout` | Validated via Postman status & JSON envelope checks. |

### 02. Workflow 2 — Officer Processing, Evidence & Resolution

Presenter Talking Point: Switch hats to the Lucknow Grievance Officer (`lucknow.officer`). Show the officer dashboard, assigned queue, and both `sla-warning` (near-breach) and `sla-breached` queues. Move the citizen grievance to `IN_PROGRESS`, record internal & public remarks, upload a public inspection PDF, submit a transfer request for the secondary case, and submit the primary resolution for supervisory review (`UNDER_REVIEW`).

| # | Step Name | Method | Endpoint | Purpose & Assertions |
| :---: | :--- | :---: | :--- | :--- |
| 1 | 01. Officer Login (lucknow.officer) | `POST` | `/api/v1/auth/login` | Validated via Postman status & JSON envelope checks. |
| 2 | 02. Officer Internal Dashboard KPIs | `GET` | `/api/v1/dashboard/internal` | Validated via Postman status & JSON envelope checks. |
| 3 | 03. View Assigned Queue | `GET` | `/api/v1/cases/assigned?pageSize=20` | Validated via Postman status & JSON envelope checks. |
| 4 | 04. View SLA Warning Queue (Near Breach) | `GET` | `/api/v1/cases/sla-warning?pageSize=20` | Validated via Postman status & JSON envelope checks. |
| 5 | 05. View SLA Breached Queue | `GET` | `/api/v1/cases/sla-breached?pageSize=20` | Validated via Postman status & JSON envelope checks. |
| 6 | 06. Open Internal Grievance Detail | `GET` | `/api/v1/cases/{{grievanceId}}` | Validated via Postman status & JSON envelope checks. |
| 7 | 07. Update Status to IN_PROGRESS | `PATCH` | `/api/v1/cases/{{grievanceId}}/status` | Validated via Postman status & JSON envelope checks. |
| 8 | 08. Add Internal Officer Remark | `POST` | `/api/v1/cases/{{grievanceId}}/remarks` | Validated via Postman status & JSON envelope checks. |
| 9 | 09. Add Public Applicant Remark | `POST` | `/api/v1/cases/{{grievanceId}}/remarks` | Validated via Postman status & JSON envelope checks. |
| 10 | 10. Upload Public Inspection Report PDF | `POST` | `/api/v1/cases/{{grievanceId}}/documents` | Validated via Postman status & JSON envelope checks. |
| 11 | 11. Request Transfer on Secondary Grievance | `POST` | `/api/v1/cases/{{transferGrievanceId}}/transfer-requests` | Creates a pending transfer request awaiting District Manager approval. |
| 12 | 12. Submit Primary Grievance for Review (Resolve) | `POST` | `/api/v1/cases/{{grievanceId}}/resolve` | Validated via Postman status & JSON envelope checks. |
| 13 | 13. Officer Logout | `POST` | `/api/v1/auth/logout` | Validated via Postman status & JSON envelope checks. |

### 03. Workflow 3 — Manager Transfer Decision & Reviewer Closure

Presenter Talking Point: Demonstrate Separation of Duties. First, District Manager (`lucknow.manager`) reviews eligible assignees and approves the pending transfer (`TRANSFERRED`). Next, Reviewing Officer (`lucknow.reviewer`) verifies the submitted resolution (`RESOLVED`) and formally closes the grievance (`CLOSED`).

| # | Step Name | Method | Endpoint | Purpose & Assertions |
| :---: | :--- | :---: | :--- | :--- |
| 1 | 01. Manager Login (lucknow.manager) | `POST` | `/api/v1/auth/login` | Validated via Postman status & JSON envelope checks. |
| 2 | 02. View District Jurisdiction Queue | `GET` | `/api/v1/cases/jurisdiction?pageSize=20` | Validated via Postman status & JSON envelope checks. |
| 3 | 03. Fetch Eligible Transfer Assignees | `GET` | `/api/v1/cases/{{transferGrievanceId}}/transfer-requests/{{transferRequestId}}/eligible-assignees` | Validated via Postman status & JSON envelope checks. |
| 4 | 04. Approve Transfer Request | `POST` | `/api/v1/cases/{{transferGrievanceId}}/transfer-requests/{{transferRequestId}}/decision` | Validated via Postman status & JSON envelope checks. |
| 5 | 05. Manager Logout | `POST` | `/api/v1/auth/logout` | Validated via Postman status & JSON envelope checks. |
| 6 | 06. Reviewer Login (lucknow.reviewer) | `POST` | `/api/v1/auth/login` | Validated via Postman status & JSON envelope checks. |
| 7 | 07. Reviewer Approve Resolution (RESOLVED) | `POST` | `/api/v1/cases/{{grievanceId}}/review` | Validated via Postman status & JSON envelope checks. |
| 8 | 08. Reviewer Close Grievance (CLOSED) | `POST` | `/api/v1/cases/{{grievanceId}}/close` | Validated via Postman status & JSON envelope checks. |
| 9 | 09. Reviewer Logout | `POST` | `/api/v1/auth/logout` | Validated via Postman status & JSON envelope checks. |

### 04. Workflow 4 — Hearings, Cause List, Proceedings & Orders

Presenter Talking Point: Escalate into formal Commission proceedings linked directly to the citizen's grievance (`{{grievanceId}}`). Create a Commission case, activate it, schedule an online hearing with meeting link, query the filtered Cause List, record hearing proceedings and a signed Hearing Order, generate the WhatsApp invitation link, and trigger 24-hour hearing reminders.

| # | Step Name | Method | Endpoint | Purpose & Assertions |
| :---: | :--- | :---: | :--- | :--- |
| 1 | 01. Admin Login (admin) | `POST` | `/api/v1/auth/login` | Validated via Postman status & JSON envelope checks. |
| 2 | 01b. Active Optional Modules Check | `GET` | `/api/v1/system/modules` | Returns feature flags for optional Legal Management and Compliance Management modules. |
| 3 | 02. Register Commission Case Linked to Grievance | `POST` | `/api/v1/case-management/cases` | Validated via Postman status & JSON envelope checks. |
| 4 | 03. Activate Legal Case Status (OPEN -> ACTIVE) | `PATCH` | `/api/v1/case-management/cases/{{legalCaseId}}` | Validated via Postman status & JSON envelope checks. |
| 5 | 04. Schedule Hearing (Online + Manual Link) | `POST` | `/api/v1/case-management/cases/{{legalCaseId}}/hearings` | Validated via Postman status & JSON envelope checks. |
| 6 | 05. Query Cause List (/case-management/hearings) | `GET` | `/api/v1/case-management/hearings?page=1&pageSize=25&status=SCHEDULED` | Validated via Postman status & JSON envelope checks. |
| 7 | 06. Record Hearing Proceeding Minutes | `POST` | `/api/v1/case-management/cases/{{legalCaseId}}/hearings/{{hearingId}}/proceedings` | Validated via Postman status & JSON envelope checks. |
| 8 | 07. Record Commission Order | `POST` | `/api/v1/case-management/cases/{{legalCaseId}}/orders` | Validated via Postman status & JSON envelope checks. |
| 9 | 08. Generate WhatsApp Hearing Invite | `GET` | `/api/v1/case-management/cases/{{legalCaseId}}/hearings/{{hearingId}}/whatsapp` | Validated via Postman status & JSON envelope checks. |
| 10 | 09. Trigger 24-Hour Hearing Reminders Job | `POST` | `/api/v1/admin/jobs/hearing-reminders/run` | Validated via Postman status & JSON envelope checks. |

### 05. Workflow 5 — Notices, File Movement & Document Repository

Presenter Talking Point: Show official communication and physical/digital record integrity. Draft a notice from `TPL_NOTICE_HEARING`, generate dynamic merged content, issue across channels, send a reminder, and log delivery. Then dispatch the physical case folder (`DISPATCHED` -> `RECEIVED` -> `RETURNED`), and upload a SHA-256 verified repository document with version 2.

| # | Step Name | Method | Endpoint | Purpose & Assertions |
| :---: | :--- | :---: | :--- | :--- |
| 1 | 01. List Active Notice Templates | `GET` | `/api/v1/notice-management/templates` | Validated via Postman status & JSON envelope checks. |
| 2 | 02. Create Hearing Notice Draft | `POST` | `/api/v1/notice-management/notices` | Validated via Postman status & JSON envelope checks. |
| 3 | 03. Generate Notice Content from Template | `POST` | `/api/v1/notice-management/notices/{{noticeId}}/generate?templateId={{noticeTemplateId}}` | Validated via Postman status & JSON envelope checks. |
| 4 | 04. Issue Notice & Dispatch Gateways | `POST` | `/api/v1/notice-management/notices/{{noticeId}}/issue` | Validated via Postman status & JSON envelope checks. |
| 5 | 05. Send Follow-up Notice Reminder | `POST` | `/api/v1/notice-management/notices/{{noticeId}}/reminders` | Validated via Postman status & JSON envelope checks. |
| 6 | 06. Log Notice Recipient Delivery Confirmation | `POST` | `/api/v1/notice-management/notices/{{noticeId}}/recipients/{{recipientId}}/deliveries` | Validated via Postman status & JSON envelope checks. |
| 7 | 07. Dispatch Physical File (Intake -> Commission Section) | `POST` | `/api/v1/file-movements/dispatch` | Validated via Postman status & JSON envelope checks. |
| 8 | 08. View Physical File Movement Trail | `GET` | `/api/v1/file-movements/{{movementId}}` | Validated via Postman status & JSON envelope checks. |
| 9 | 09. Receive Physical File at Hearing Desk | `POST` | `/api/v1/file-movements/{{movementId}}/receive` | Validated via Postman status & JSON envelope checks. |
| 10 | 10. Return Physical File to Record Room | `POST` | `/api/v1/file-movements/{{movementId}}/return` | Validated via Postman status & JSON envelope checks. |
| 11 | 11. Upload Document to Legal Repository (v1) | `POST` | `/api/v1/document-repository/documents` | Validated via Postman status & JSON envelope checks. |
| 12 | 12. Add Version 2 to Repository Document | `POST` | `/api/v1/document-repository/documents/{{repoDocId}}/versions` | Validated via Postman status & JSON envelope checks. |

### 06. Workflow 6 — MIS Analytics, Scheduled Reports, Escalation & Audit

Presenter Talking Point: Switch to Executive Oversight. Display real-time case summary & monthly MIS analytics, create a weekly PDF scheduled report and execute it immediately, trigger the automatic SLA escalation job, and inspect immutable audit logs.

| # | Step Name | Method | Endpoint | Purpose & Assertions |
| :---: | :--- | :---: | :--- | :--- |
| 1 | 01. Reports Case Summary | `GET` | `/api/v1/reports/summary` | Validated via Postman status & JSON envelope checks. |
| 2 | 02. Reports Filtered Grievance List | `GET` | `/api/v1/reports/cases?page=1&pageSize=25` | Validated via Postman status & JSON envelope checks. |
| 3 | 03. MIS Analytics (Monthly Cross-Module View) | `GET` | `/api/v1/reports/mis?period=month` | Validated via Postman status & JSON envelope checks. |
| 4 | 04. Create Recurring Scheduled Report | `POST` | `/api/v1/reports/schedules` | Validated via Postman status & JSON envelope checks. |
| 5 | 05. List Scheduled Reports | `GET` | `/api/v1/reports/schedules` | Validated via Postman status & JSON envelope checks. |
| 6 | 06. Run Scheduled Report Now | `POST` | `/api/v1/reports/schedules/{{scheduleId}}/run` | Validated via Postman status & JSON envelope checks. |
| 7 | 07. Run Automatic SLA Escalation Engine | `POST` | `/api/v1/admin/jobs/automatic-escalation/run` | Validated via Postman status & JSON envelope checks. |
| 8 | 08. View Immutable Audit Logs | `GET` | `/api/v1/admin/audit-logs?page=1&pageSize=20` | Validated via Postman status & JSON envelope checks. |
| 9 | 09. Admin Logout | `POST` | `/api/v1/auth/logout` | Validated via Postman status & JSON envelope checks. |

### 07. Workflow 7 — Helpdesk Intake & Citizen Reopen Verification

Presenter Talking Point: Close the loop. First, Helpdesk Operator (`helpdesk`) registers a walk-in applicant's complaint. Then the Citizen logs back in, inspects the closed grievance—now displaying the linked Commission Hearing and approved Final Order—and exercises the configured reopen window (`REOPENED`).

| # | Step Name | Method | Endpoint | Purpose & Assertions |
| :---: | :--- | :---: | :--- | :--- |
| 1 | 01. Helpdesk Login (helpdesk) | `POST` | `/api/v1/auth/login` | Validated via Postman status & JSON envelope checks. |
| 2 | 02. Helpdesk Register Walk-in Citizen Grievance | `POST` | `/api/v1/cases/helpdesk` | Validated via Postman status & JSON envelope checks. |
| 3 | 03. Helpdesk Logout | `POST` | `/api/v1/auth/logout` | Validated via Postman status & JSON envelope checks. |
| 4 | 04. Citizen Request OTP to Inspect Closure & Hearings | `POST` | `/api/v1/public/auth/request-otp` | Validated via Postman status & JSON envelope checks. |
| 5 | 05. Citizen Verify OTP | `POST` | `/api/v1/public/auth/verify-otp` | Validated via Postman status & JSON envelope checks. |
| 6 | 06. Citizen Views Closed Case + Linked Hearing & Order | `GET` | `/api/v1/public/grievances/{{grievanceId}}` | Validated via Postman status & JSON envelope checks. |
| 7 | 07. Citizen Reopens Closed Grievance (Within Window) | `POST` | `/api/v1/public/grievances/{{grievanceId}}/reopen` | Validated via Postman status & JSON envelope checks. |
| 8 | 08. Final Citizen Logout | `POST` | `/api/v1/auth/logout` | Validated via Postman status & JSON envelope checks. |

---

## 5. Security, Governance & Validation Highlights for Client Q&A

- **HttpOnly Cookie Auth + Double-Submit CSRF:** Access/refresh tokens stay invisible to browser JS; every mutation requires matching `csrf_token` cookie and `X-CSRF-Token` header.
- **Jurisdiction & Role Isolation:** District managers and officers only view and act on records inside their permitted jurisdiction hierarchy.
- **Document Integrity (SHA-256):** Uploaded PDFs/images are verified and hashed at upload time; any file tampering fails closed on download.
- **Public Safe Disclosure:** Citizens only see public remarks, approved public documents, masked `assignedOffice` details, upcoming hearings, and approved orders.
- **Input Validation:** Future `dateOfBirth` or `incidentDate`, invalid gender enums, invalid status transitions, and unlinked file dispatches fail fast with structured HTTP `400`/`409` responses.
- **Immutable Audit Trail:** Every login, status transition, transfer decision, hearing, notice issue, file movement, and report job is recorded in `audit_logs`.
---

## 6. Automated Pre-Demo Verification Status

- **Replay Verification:** Executed all **79 requests** sequentially across 2 consecutive runs (**158/158 checks passed** with zero state conflicts or cleanup required) against an isolated SQLite test server.
- **Verified Controls:** Cookie + `X-CSRF-Token` validation, citizen OTP auto-capture, multipart PDF evidence uploads, SHA-256 repository versioning, manager transfer approval, reviewer closure, Commission hearing/order disclosure to citizen, physical file `DISPATCHED -> RECEIVED -> RETURNED` trail, and scheduled MIS report execution.