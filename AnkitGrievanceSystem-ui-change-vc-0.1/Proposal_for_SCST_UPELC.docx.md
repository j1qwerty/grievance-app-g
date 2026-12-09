GRIEVANCE AND
CASE
RESOLUTION
PLATFORM
Uttar Pradesh Scheduled Castes and
Scheduled Tribes Commission
PREPARED FOR
Uttar Pradesh Scheduled Castes and Scheduled Tribes
Commission
Contents
1. The Challenge in Brief 3
2. Who Will Use It 4

3. Product Vision and Release Roadmap 4
4. Our Agile Delivery Approach 5
5. Sprint Plan 6
6. Grievance Intake and Tracking 7
7. Routing, Roles and Escalation 8
8. The Mobile Experience 9
9. Hearings and Case Diary 9
10. Notices and Summons 10
11. Records Repository and File Movement 10
12. Notifications and Alerts 11
13. Administration and Configuration 11
14. Dashboards and Reports 12
15. Quality, Acceptance and Change Control 13
16. Technology Platform and Architecture 13
17. Security, Hosting and Compliance 14
18. Handover, Warranty and Support 14
19. Working Agreement with the Commission 15
20. Commercial Terms 15
21. Financial Schedule 17
(cid:0)
1. The Challenge in Brief
Every year the Uttar Pradesh Scheduled Castes and Scheduled
Tribes Commission receives grievances from citizens who are
looking for a fair and timely hearing. Today, those grievances
travel through paper forms, physical files, registers and
spreadsheets. When a citizen asks "what is happening with my
complaint?", the honest answer often depends on finding the
right file and the right person.
This proposal describes a secure digital platform that gives
that question a quick and reliable answer. It connects
grievance registration, scrutiny, assignment, escalation,
official communication, hearings, court case management,
records and management reporting in one shared lifecycle. It
includes a web portal, official Android and iOS apps, file
tracking, cloud hosting, a CERT-In security audit, DPTA
compliance and technical support after go-live.
We propose to build it in an Agile way: in short sprints, with
working software shown to the Commission every two weeks,
so that the system is shaped by the people who will use it.
TODAY WITH THE PLATFORM
Complaints arrive in person, by post or email and are Online filing with a unique reference number and linked
copied into registers. evidence.
Structured fields, validation and configurable assignment
Staff examine and route each complaint by hand.
rules.

Notices and summons are drafted and dispatched Approved templates, recorded issue history and SMS or
| physically. |     | email alerts. |
| ----------- | --- | ------------- |
A case-linked calendar with hearing status and next-date
Hearing dates and proceedings live in separate records.
tracking.
Files move physically and are traced by asking around. File tracking showing holder, status and movement.
Reports are compiled from registers and spreadsheets. Searchable records, dashboards and scheduled reports.

2. Who Will Use It
The platform is built around the people who use it. Each
group below becomes a persona in the product backlog, and
every feature in this proposal exists to serve at least one of
them.
Figure 1. A citizen's journey and the channels that support each step.
| PERSONA | WHAT THEY NEED |     |
| ------- | -------------- | --- |
Citizen File a grievance without visiting an office, upload evidence, and see permitted
progress at any time.
Registrar Scrutinize, classify and assign incoming grievances quickly and consistently.
| District Officer      | Act on matters in their jurisdiction and see pending work and deadlines. |     |
| --------------------- | ------------------------------------------------------------------------ | --- |
| Investigation Officer | Record findings and attach reports to the right grievance.               |     |
| Legal Officer         | Manage cases, hearings, notices and orders in one place.                 |     |
Commission Member and
Review matters, approve decisions and watch overall progress.
Chairperson
| Secretary | Oversee workload, escalations and service-level compliance. |     |
| --------- | ----------------------------------------------------------- | --- |
Maintain users, roles, jurisdictions, routing rules and templates without a software
Administrator
release.
3. Product Vision and Release Roadmap
Our vision is a single trusted place where any grievance, from
first filing to final order, can be found, understood and acted
upon. We will reach it in three releases, each adding
something the Commission can use.
| RELEASE | SPRINTS | WHAT THE COMMISSION CAN DO |
| ------- | ------- | -------------------------- |
Citizens file and track grievances; officers route, act on
| Release 1: Grievance Core | Sprints 1 to 3 |     |
| ------------------------- | -------------- | --- |
and escalate them; administrators configure rules.
Legal staff run cases and hearings, issue notices and
Release 2: Cases and
|               | Sprints 4 and 5 | summons, and the platform sends SMS, email and in- |
| ------------- | --------------- | -------------------------------------------------- |
| Communication |                 | app alerts.                                        |
Release 3: Mobile, Records and Sprints 6 and 7, then Mobile apps go live, documents and files are tracked,
| Insight | hardening | and managers get dashboards and reports. |
| ------- | --------- | ---------------------------------------- |

Priorities within each release are set by the Commission's
Product Owner and can be re-ordered between sprints as
learning accumulates.

4. Our Agile Delivery Approach
We use Scrum, with fixed two-week sprints. At the end of
each sprint the team delivers a tested increment of the
platform and demonstrates it to Commission reviewers.
Feedback goes straight into the next sprint's plan.
Figure 2. The sprint cycle and the overall delivery timeline.
4.1 Roles
ROLE WHO RESPONSIBILITY
Owns the backlog, sets priorities, accepts or rejects
Product Owner Nominated Commission official
sprint results.
Runs the process, removes blockers, protects the team's
Scrum Master Project team
focus.
Designs, builds and tests each increment to the agreed
Development team Project team
definition of done.
Officers, legal staff, district
Stakeholders Attend reviews, try the software and give feedback.
representatives
4.2 Backlog and prioritization
All features are captured as user stories in a single product
■
backlog, grouped into the nine functional modules
described in Sections 6 to 14 of this proposal.
Stories are ranked as Must, Should or Could with the
■
Product Owner before each sprint planning session.
Work in the approved SRS forms the baseline; new items
■
are added to the backlog and weighed against it.
4.3 Definition of done
Story built to the acceptance criteria and reviewed by a
■
second developer.
Tested for function, role permissions and data validation.
■
Security checks applied, including access control and audit
■
records.
Demonstrated in the sprint review and accepted by the
■
Product Owner.

5. Sprint Plan
The plan below keeps the overall timeline at 96 working days.
The durations assume timely decisions, nominated reviewers,
sample records and deployment readiness.
| PHASE | DURATION                         | FOCUS                                           |
| ----- | -------------------------------- | ----------------------------------------------- |
|       | 7 working days from the later of | Confirm the approach; review current processes, |
confirmed work order or payment
| Sprint 0: Discovery |     | locations and data volumes; agree the initial |
| ------------------- | --- | --------------------------------------------- |
release, subject to stakeholder
backlog and deliver the SRS.
access.
Technology and architecture design, confirmed
7 working days after written SRS
Design runway approval. integrations in scope and interface concepts for
approval.
| Sprint 1 | 10 working days | Citizen registration, verification and grievance |
| -------- | --------------- | ------------------------------------------------ |
filing.
Status tracking, privacy safeguards, assignment
| Sprint 2 | 10 working days |     |
| -------- | --------------- | --- |
and status workflow.
Escalation, service-level control, administration
| Sprint 3 | 10 working days |     |
| -------- | --------------- | --- |
console. Release 1.
Case registration, hearing scheduling and
| Sprint 4 | 10 working days |     |
| -------- | --------------- | --- |
proceedings.
Notices, summons, and the notification gateway.
| Sprint 5 | 10 working days |     |
| -------- | --------------- | --- |
Release 2.
| Sprint 6 | 10 working days | Android and iOS apps; document repository. |
| -------- | --------------- | ------------------------------------------ |
| Sprint 7 | 10 working days | File tracking, dashboards and MIS reports. |
User acceptance testing, defect correction and
| Hardening and UAT | 5 working days |     |
| ----------------- | -------------- | --- |
release preparation.
7 working days from approval of the
Deploy approved modules, orient administrators
| Release and handover | relevant modules, subject to |     |
| -------------------- | ---------------------------- | --- |
and establish the support route. Release 3.
deployment readiness.

Build and test work (Sprints 1 to 7 plus hardening) adds up to
75 working days after written interface approval.
6. Grievance Intake and Tracking
The Citizen Portal is where a grievance begins. This lets
citizens register, file, attach evidence and follow progress,
while keeping protected information safe.
| AS A... I WANT TO... |     | SO THAT... |
| -------------------- | --- | ---------- |
register and verify my mobile number and
| Citizen email                                        |     | I can come back to my grievances securely |
| ---------------------------------------------------- | --- | ----------------------------------------- |
| Citizen describe my complaint and upload photographs |     | the Commission has the evidence it needs  |
or documents
| Citizen review my form and receive a reference number |     | I know it was received           |
| ----------------------------------------------------- | --- | -------------------------------- |
| Citizen check status with my reference and mobile     |     | I do not need to visit an office |
verification

6.1 Acceptance highlights
Capture name, gender, date of birth, mobile number, email,
■
postal address and district.
Apply mobile OTP and email verification according to the
■
rules approved in the SRS.
Capture category, incident date, location and description;
■
upload evidence within agreed file limits.
Validate required fields; generate a unique grievance
■
number; link files to the record; show an
acknowledgment.

Send confirmation by SMS or email where the gateway is
■
configured.
Show each citizen a list and detail view of their grievances.
■
6.2 What the citizen can see
Current status, the date of the latest action, the assigned office
where disclosure is permitted, upcoming hearing information,
document references and approved final orders. Applicants
can acknowledge updates and respond to requests for more
information. Only information approved for citizen access is
displayed, and invalid or unauthorized requests never reveal
protected case details.
7. Routing, Roles and Escalation
Behind every grievance is a chain of officers. This module
gives each grievance an owner, a route and a clock, and makes
sure nothing waits unseen.
Figure 3. From verification to closure, with escalation when a deadline is at risk.
AS A... I WANT TO... SO THAT...
assign a grievance by category, district and
Registrar it reaches the right office first time
priority
add remarks, ask the citizen for more
Officer the matter moves forward with a clear record
information or request a transfer
see grievances that are about to breach their
Secretary I can intervene early
deadline
Member approve or reject transfers and closures decisions follow proper authority
7.1 Acceptance highlights
Assign to authorised officers or offices and retain
■
forwarding and reassignment history.
Defined status workflow with officer remarks and requests
■
for information from the applicant.
Transfer requests with approval or rejection, and direct
■
transfer to another authorised office or officer.
Role-based access control over screens, records and
■
actions.

Automatic and manual escalation using configured levels,
■
waiting periods, recipients and reminders.
Service-level monitoring with alerts and review of
■
breaches.
Resolution, review, closure and reopening, with separate
■
scrutiny, allocation, approval and closure duties where
required.
Pending actions and ownership tracked with activity
■
records.
Jurisdiction boundaries, status transitions, escalation timings,
separation of duties and confidentiality rules will be
confirmed with the Commission during Sprint 0.
8. The Mobile Experience
Two companion apps, one for Android and one for iOS, bring
the platform to citizens and officers wherever they are.
8.1 Citizen app
Register a grievance, upload documents and photos, see the
reference and acknowledgment, follow permitted status,
receive hearing updates and notifications. Identity verification
follows the approved security rules.
8.2 Officer app
A secure workspace for assigned cases, pending tasks, hearing
schedules, approved case summaries and deadline alerts.
Updates are limited by role and jurisdiction, and sensitive
approvals may stay on the web portal.
8.3 Before release
App-store publication, developer accounts, device
compatibility, push notification set-up and store fees will be
confirmed before release. Final app functions follow the
approved requirements.
9. Hearings and Case Diary
Hearings are where grievances often become decisions. This
module keeps cases, dates and proceedings together so staff
can prepare, hold and follow up on each hearing without
searching.
AS A... I WANT TO... SO THAT...
register a case against a grievance with court,
Legal Officer everything about the matter is in one place
case number and parties
Legal Officer set, reschedule or adjourn a hearing dates, times and venues are always current
Registrar see a cause list of upcoming hearings I can plan the week
Member read proceedings, notes and orders I can prepare and follow up

9.1 Acceptance highlights
Register a case with forum name, case number, filing date,
■
category, petitioner and respondent, linked to a grievance
where applicable.
Track status through the lifecycle with a case diary and
■
timeline.
Set date, time and venue; reschedule, adjourn or complete
■
hearings with each change recorded in the timeline.
Prepare cause lists and send hearing reminders to relevant
■
parties and staff.
Store proceedings, notes, minutes, orders or rulings, and
■
maintain the next hearing date with post-hearing tasks.
Provide case queues and detail pages, with access by role,
■
jurisdiction and assignment so staff see only permitted
matters.
10. Notices and Summons
Official communication should be quick to prepare and easy
to trace. This module produces notices from approved
templates and keeps a record of everything issued.
AS A... I WANT TO... SO THAT...
generate a summons, hearing, adjournment, wording is consistent and fields are filled
Legal Officer
compliance or reminder notice from a template automatically
see when a notice was issued, to whom, and
Registrar I can follow up on time
whether it was delivered
Auditor or Member review the issue history of a matter I can confirm what was communicated
10.1 Acceptance highlights
Reusable templates with approved dynamic fields
■
populated from the linked record.
Record issue date, notice type, recipient and reminder
■
history, linked to the grievance, case or hearing.
Use configured SMS and email gateways where credentials
■
and recipient data are available, and record delivery status
when the provider supplies it.
Control access by role and keep audit records of issue and
■
changes.
Provider-side delivery depends on connectivity, valid
credentials, approved sender IDs or templates, recipient
information and available service credits.
11. Records Repository and File Movement

Behind every case sits a pile of papers. This module gives
them one home, protects them, and shows where each
physical file is at any moment.
Figure 4. The life of a document and the movement of a file.
11.1 Document repository
Central records organized by category: complaint forms,
■
evidence, notices, summons, proceedings, orders,
investigation reports and affidavits.
Associate documents with a grievance, case, hearing or
■
notice.
Secure upload and authorised download, with visibility by
■
role.
Search and filter by case details, category and metadata.
■
11.2 Integrity and versions
Maintain metadata and version history where approved.
■
Record a hash for each stored file so its integrity can be
■
checked.
Scan uploads and quarantine suspicious files.
■
Authorize every download and keep audit records of
■
access.
11.3 File tracking
Track the movement, current holder and status of grievance
■
and case files between sections and officers.
Link tracking records to the related grievance or case and
■
keep them in the audit history.
12. Notifications and Alerts
People act faster when they are told. This module delivers in-
app, SMS and email messages from rules agreed with the
Commission. A durable outbox retries messages so none are
lost if a provider is briefly unavailable.
CHANNEL EXAMPLES OF WHEN IT IS USED

SMS Registration and OTP; grievance receipt or status change; assignment or transfer; hearing notice;
pending-action and hearing reminders.
Registration and acknowledgment; hearing schedules; approved notices; password reset and
Email
account-security messages.
In-app Assignment and transfer alerts, status changes, hearing reminders and pending actions.
Templates and triggers are agreed in the SRS and
■
maintained through the administration console.
Provider-side delivery depends on connectivity, valid
■
credentials, approved sender IDs or templates, recipient
data and available credits.
Failed messages are retried and their delivery state is
■
recorded where the provider makes it available.
13. Administration and Configuration
The Commission should be able to change its own rules. This
section gives administrators a console to maintain what drives
grievance handling, without waiting for a software release.
Manage users, roles and permissions, including module-
■
specific permissions and protected roles.
Maintain jurisdictions, designations and the assignment
■
hierarchy used for routing and transfers.
Configure grievance categories, priorities and routing rules.
■
Define escalation levels, waiting periods and recipients.
■
Maintain notification templates and system settings.
■
Review audit logs of administrative changes.
■
14. Dashboards and Reports
Managers need to see the whole picture quickly. This module
turns case data into live indicators and a library of reports.
Figure 5. Indicators, distributions and trends on one screen.
14.1 What the dashboard shows
Total grievances received, pending and closed.
■
Complaints under investigation and cases with hearings
■

scheduled.
Court cases in progress, service-level breaches and
■
escalations.
Charts for category and status, comparisons by district,
■
department and officer, and trends over time.
14.2 Reports and search
Daily, monthly and annual complaint registers and
■
summaries.
District-wise and category-wise analysis and officer
■
performance reports.
Hearing schedules, court case reports, disposal summaries
■
and pending-complaint lists.
Filters for date range, district, category, department, officer,
■
hearing date and case status, plus fields agreed in the SRS.
On-demand and scheduled reports, approved email
■
distribution and PDF or Excel export.
Search by grievance number, applicant, mobile number,
■
district and assigned officer.
15. Quality, Acceptance and Change Control
Quality is built in every sprint and confirmed before release.
Each increment is demonstrated in a sprint review and
■
accepted by the Product Owner against its acceptance
criteria.
Agreed user acceptance testing (UAT) scenarios cover the
■
major workflows and roles in the SRS and are run during
hardening.
Requests that change scope are added to the backlog and
■
assessed before work begins, with any effect on rates or
dates agreed in writing.
Production handover follows approval of the relevant
■
modules and confirmation of deployment prerequisites.
Operational orientation and telephone and email
■
troubleshooting routes are provided to nominated users.
16. Technology Platform and Architecture
The platform is a browser-based application built on .NET
with a SQL Server database, using an MVC structure. A three-
tier design separates screens, application services and data,
and controlled interfaces connect to SMS and email providers
and, if agreed, digital signature services or other government

platforms.
LAYER CONTENTS
Citizen portal, Commission portal, responsive browser interface and Android and iOS
Presentation
apps.
Grievance processing, configurable workflows, notifications, hearing scheduling, case
Application services
and notice management, and reports.
Data and records SQL Server database, document and file storage and a backup repository.
Authentication, authorisation, permission checks, encrypted communication, audit
Security and integration
records and controlled APIs.
MVC PART ROLE
Model Represents application data and domain structures separately from screen layout.
View Presents information and accepts user input using the approved interface.
Receives requests, interprets input, applies required processing and selects a view or data
Controller
response.
English interface at launch; other languages will be
■
confirmed in the SRS.
Responsive layouts for desktop, tablet and smartphone,
■
with API interfaces for the mobile apps.
Supported browsers, devices and accessibility expectations
■
to be confirmed in Sprint 0.
17. Security, Hosting and Compliance
17.1 Application and data security
Authenticate users and check authorisation for records,
■
screens and actions.
Limit direct database access and route routine data
■
operations through approved application services.
Protect data in transit through TLS/SSL and apply
■
encryption to sensitive information as agreed in the SRS.
Apply session security, request validation, rate limiting,
■
secure headers and file scanning.
Handle applicant personal data in line with privacy
■
requirements, show it only to authorised roles and record
access in audit logs.
17.2 Cloud hosting
Host on MeitY-empanelled cloud infrastructure with the
■
capacity stated in the cost schedule.
Plan backup schedules, retention, restore responsibilities
■
and monitoring with the selected provider.
17.3 CERT-In audit and DPTA compliance
Security audits through a CERT-In empanelled agency are
■
included as stated in the commercial schedule; scope and
timing will be confirmed.
DPTA compliance and other applicable government
■

security conditions will be confirmed with the
Commission before implementation controls are finalised.
17.4 How code is maintained
New technical, data security, data privacy and data
■
encryption instructions govern code maintenance.
Secure coding, code review and release approval apply to
■
every change.
Source code, deployment and production data are restricted
■
to authorised personnel, with credentials and keys held
securely.
Security, privacy and encryption requirements are applied
■
to each change and recorded in the handover
documentation.
Hosting capacity, audit scope, data retention, incident
handling and any external compliance assessment will be
documented in the approved requirements and deployment
plan.
18. Handover, Warranty and Support
A one-year warranty is proposed for each delivered module
from successful acceptance or commissioning, as recorded in
the work order or acceptance document. The approved SRS
and agreed UAT results form the acceptance baseline.
18.1 Warranty
Fix reproducible bugs wherever an accepted feature departs
■
from the approved SRS and its acceptance criteria.
Handle small tweaks to features already released, as long as
■
no new user story or workflow is introduced and the
agreed scope stays the same.
Offer routine how-to support and troubleshooting by phone
■
and email.
Coach designated administrators in basic system
■
management.
18.2 Handover package
Administrator credentials shared securely, using whichever
■
method both parties agree.
Digital copy of the user manual and the list of modules
■
released.
Walk-through for nominated officials and a defined route
■
for support requests.