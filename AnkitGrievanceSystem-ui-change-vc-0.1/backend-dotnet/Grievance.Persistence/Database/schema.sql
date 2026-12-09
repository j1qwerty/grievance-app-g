PRAGMA foreign_keys = ON;
PRAGMA journal_mode = WAL;
PRAGMA synchronous = NORMAL;
PRAGMA busy_timeout = 5000;

CREATE TABLE IF NOT EXISTS organizations (
  id TEXT PRIMARY KEY,
  name TEXT NOT NULL,
  code TEXT NOT NULL UNIQUE,
  state_code TEXT,
  is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS jurisdiction_units (
  id TEXT PRIMARY KEY,
  organization_id TEXT NOT NULL,
  parent_id TEXT,
  code TEXT NOT NULL,
  name TEXT NOT NULL,
  unit_type TEXT NOT NULL CHECK (unit_type IN ('STATE','DISTRICT','DIVISION','BLOCK','OFFICE','OTHER')),
  state_code TEXT,
  district_code TEXT,
  sort_order INTEGER NOT NULL DEFAULT 0,
  is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE (organization_id, code),
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (parent_id) REFERENCES jurisdiction_units(id)
);

CREATE TABLE IF NOT EXISTS designations (
  id TEXT PRIMARY KEY,
  organization_id TEXT NOT NULL,
  name TEXT NOT NULL,
  code TEXT NOT NULL,
  rank_level INTEGER NOT NULL CHECK (rank_level >= 0),
  manager_designation_id TEXT,
  scope_type TEXT NOT NULL DEFAULT 'DISTRICT' CHECK (scope_type IN ('STATE','DISTRICT','LOCAL','ANY')),
  description TEXT,
  is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE (organization_id, code),
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (manager_designation_id) REFERENCES designations(id)
);

CREATE TABLE IF NOT EXISTS users (
  id TEXT PRIMARY KEY,
  organization_id TEXT NOT NULL,
  jurisdiction_id TEXT NOT NULL,
  designation_id TEXT NOT NULL,
  manager_id TEXT,
  username TEXT NOT NULL UNIQUE,
  password_hash TEXT NOT NULL,
  full_name TEXT NOT NULL,
  email TEXT,
  phone TEXT,
  is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  failed_login_attempts INTEGER NOT NULL DEFAULT 0,
  locked_until TEXT,
  last_login_at TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (jurisdiction_id) REFERENCES jurisdiction_units(id),
  FOREIGN KEY (designation_id) REFERENCES designations(id),
  FOREIGN KEY (manager_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS roles (
  id TEXT PRIMARY KEY,
  organization_id TEXT NOT NULL,
  name TEXT NOT NULL,
  code TEXT NOT NULL,
  description TEXT,
  is_system INTEGER NOT NULL DEFAULT 0 CHECK (is_system IN (0,1)),
  is_protected INTEGER NOT NULL DEFAULT 0 CHECK (is_protected IN (0,1)),
  is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE (organization_id, code),
  FOREIGN KEY (organization_id) REFERENCES organizations(id)
);

CREATE TABLE IF NOT EXISTS permissions (
  id TEXT PRIMARY KEY,
  code TEXT NOT NULL UNIQUE,
  name TEXT NOT NULL,
  module TEXT NOT NULL,
  description TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS user_roles (
  user_id TEXT NOT NULL,
  role_id TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (user_id, role_id),
  FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE,
  FOREIGN KEY (role_id) REFERENCES roles(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS role_permissions (
  role_id TEXT NOT NULL,
  permission_id TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (role_id, permission_id),
  FOREIGN KEY (role_id) REFERENCES roles(id) ON DELETE CASCADE,
  FOREIGN KEY (permission_id) REFERENCES permissions(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS public_users (
  id TEXT PRIMARY KEY,
  full_name TEXT NOT NULL,
  mobile TEXT NOT NULL UNIQUE,
  email TEXT,
  address TEXT,
  gender TEXT CHECK (gender IS NULL OR gender IN ('MALE','FEMALE','OTHER','PREFER_NOT_TO_SAY')),
  date_of_birth TEXT,
  district_id TEXT,
  email_verified_at TEXT,
  is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  last_login_at TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (district_id) REFERENCES jurisdiction_units(id)
);

CREATE TABLE IF NOT EXISTS otp_challenges (
  id TEXT PRIMARY KEY,
  mobile TEXT NOT NULL,
  email TEXT,
  purpose TEXT NOT NULL,
  otp_hash TEXT NOT NULL,
  expires_at TEXT NOT NULL,
  attempts INTEGER NOT NULL DEFAULT 0,
  resend_count INTEGER NOT NULL DEFAULT 0,
  used_at TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS categories (
  id TEXT PRIMARY KEY,
  organization_id TEXT NOT NULL,
  parent_id TEXT,
  name TEXT NOT NULL,
  code TEXT NOT NULL,
  description TEXT,
  level INTEGER NOT NULL DEFAULT 1 CHECK (level >= 1),
  public_label TEXT,
  is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE (organization_id, code),
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (parent_id) REFERENCES categories(id)
);

CREATE TABLE IF NOT EXISTS priorities (
  id TEXT PRIMARY KEY,
  organization_id TEXT NOT NULL,
  name TEXT NOT NULL,
  code TEXT NOT NULL,
  sla_hours INTEGER NOT NULL CHECK (sla_hours > 0),
  warning_hours INTEGER NOT NULL DEFAULT 6 CHECK (warning_hours >= 0),
  sort_order INTEGER NOT NULL DEFAULT 0,
  is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE (organization_id, code),
  FOREIGN KEY (organization_id) REFERENCES organizations(id)
);

CREATE TABLE IF NOT EXISTS routing_rules (
  id TEXT PRIMARY KEY,
  organization_id TEXT NOT NULL,
  jurisdiction_id TEXT,
  category_id TEXT,
  priority_id TEXT,
  target_designation_id TEXT,
  target_role_id TEXT,
  target_user_id TEXT,
  sla_override_hours INTEGER,
  weight INTEGER NOT NULL DEFAULT 100,
  is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (jurisdiction_id) REFERENCES jurisdiction_units(id),
  FOREIGN KEY (category_id) REFERENCES categories(id),
  FOREIGN KEY (priority_id) REFERENCES priorities(id),
  FOREIGN KEY (target_designation_id) REFERENCES designations(id),
  FOREIGN KEY (target_role_id) REFERENCES roles(id),
  FOREIGN KEY (target_user_id) REFERENCES users(id),
  CHECK (target_designation_id IS NOT NULL OR target_role_id IS NOT NULL OR target_user_id IS NOT NULL)
);

CREATE TABLE IF NOT EXISTS grievances (
  id TEXT PRIMARY KEY,
  reference_no TEXT NOT NULL UNIQUE,
  organization_id TEXT NOT NULL,
  public_user_id TEXT,
  submitted_by_internal_user_id TEXT,
  requester_name TEXT NOT NULL,
  requester_mobile TEXT NOT NULL,
  requester_email TEXT,
  requester_address TEXT,
  jurisdiction_id TEXT NOT NULL,
  category_id TEXT NOT NULL,
  priority_id TEXT NOT NULL,
  title TEXT NOT NULL,
  description TEXT NOT NULL,
  incident_date TEXT,
  location TEXT,
  status TEXT NOT NULL CHECK (status IN ('OPEN','ASSIGNED','IN_PROGRESS','MORE_INFO_REQUIRED','TRANSFERRED','ESCALATED','RESOLVED','UNDER_REVIEW','CLOSED','REOPENED','REJECTED')),
  current_assignee_id TEXT,
  current_designation_id TEXT,
  sla_due_at TEXT NOT NULL,
  sla_breached_at TEXT,
  escalation_level INTEGER NOT NULL DEFAULT 0,
  resolved_at TEXT,
  reviewed_at TEXT,
  closed_at TEXT,
  reopened_at TEXT,
  resolution_summary TEXT,
  closure_summary TEXT,
  citizen_update_ack_at TEXT DEFAULT CURRENT_TIMESTAMP,
  version INTEGER NOT NULL DEFAULT 1,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (public_user_id) REFERENCES public_users(id),
  FOREIGN KEY (submitted_by_internal_user_id) REFERENCES users(id),
  FOREIGN KEY (jurisdiction_id) REFERENCES jurisdiction_units(id),
  FOREIGN KEY (category_id) REFERENCES categories(id),
  FOREIGN KEY (priority_id) REFERENCES priorities(id),
  FOREIGN KEY (current_assignee_id) REFERENCES users(id),
  FOREIGN KEY (current_designation_id) REFERENCES designations(id)
);

CREATE TABLE IF NOT EXISTS grievance_history (
  id TEXT PRIMARY KEY,
  grievance_id TEXT NOT NULL,
  event_type TEXT NOT NULL,
  previous_status TEXT,
  new_status TEXT,
  previous_assignee_id TEXT,
  new_assignee_id TEXT,
  previous_jurisdiction_id TEXT,
  new_jurisdiction_id TEXT,
  previous_category_id TEXT,
  new_category_id TEXT,
  internal_message TEXT,
  public_message TEXT,
  is_public_visible INTEGER NOT NULL DEFAULT 0 CHECK (is_public_visible IN (0,1)),
  actor_internal_user_id TEXT,
  actor_public_user_id TEXT,
  metadata_json TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (grievance_id) REFERENCES grievances(id) ON DELETE CASCADE,
  FOREIGN KEY (actor_internal_user_id) REFERENCES users(id),
  FOREIGN KEY (actor_public_user_id) REFERENCES public_users(id)
);

CREATE TABLE IF NOT EXISTS grievance_remarks (
  id TEXT PRIMARY KEY,
  grievance_id TEXT NOT NULL,
  remark_type TEXT NOT NULL CHECK (remark_type IN ('INTERNAL','PUBLIC','INFORMATION_REQUEST','RESOLUTION','REVIEW','CLOSURE')),
  message TEXT NOT NULL,
  created_by_internal_user_id TEXT,
  created_by_public_user_id TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (grievance_id) REFERENCES grievances(id) ON DELETE CASCADE,
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id),
  FOREIGN KEY (created_by_public_user_id) REFERENCES public_users(id)
);

CREATE TABLE IF NOT EXISTS grievance_transfers (
  id TEXT PRIMARY KEY,
  grievance_id TEXT NOT NULL,
  from_jurisdiction_id TEXT NOT NULL,
  to_jurisdiction_id TEXT NOT NULL,
  from_category_id TEXT NOT NULL,
  to_category_id TEXT NOT NULL,
  previous_assignee_id TEXT,
  new_assignee_id TEXT,
  target_designation_id TEXT,
  reason TEXT NOT NULL,
  public_message TEXT NOT NULL,
  transferred_by TEXT NOT NULL,
  transferred_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (grievance_id) REFERENCES grievances(id),
  FOREIGN KEY (from_jurisdiction_id) REFERENCES jurisdiction_units(id),
  FOREIGN KEY (to_jurisdiction_id) REFERENCES jurisdiction_units(id),
  FOREIGN KEY (from_category_id) REFERENCES categories(id),
  FOREIGN KEY (to_category_id) REFERENCES categories(id),
  FOREIGN KEY (previous_assignee_id) REFERENCES users(id),
  FOREIGN KEY (new_assignee_id) REFERENCES users(id),
  FOREIGN KEY (target_designation_id) REFERENCES designations(id),
  FOREIGN KEY (transferred_by) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS grievance_transfer_requests (
  id TEXT PRIMARY KEY,
  grievance_id TEXT NOT NULL,
  requested_by TEXT NOT NULL,
  approver_id TEXT NOT NULL,
  requested_to_jurisdiction_id TEXT NOT NULL,
  requested_to_category_id TEXT NOT NULL,
  requested_target_designation_id TEXT,
  request_reason TEXT NOT NULL,
  status TEXT NOT NULL DEFAULT 'PENDING' CHECK (status IN ('PENDING','APPROVED','REJECTED')),
  decided_by TEXT,
  selected_assignee_id TEXT,
  decision_reason TEXT,
  public_message TEXT,
  requested_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  decided_at TEXT,
  FOREIGN KEY (grievance_id) REFERENCES grievances(id) ON DELETE CASCADE,
  FOREIGN KEY (requested_by) REFERENCES users(id),
  FOREIGN KEY (approver_id) REFERENCES users(id),
  FOREIGN KEY (requested_to_jurisdiction_id) REFERENCES jurisdiction_units(id),
  FOREIGN KEY (requested_to_category_id) REFERENCES categories(id),
  FOREIGN KEY (requested_target_designation_id) REFERENCES designations(id),
  FOREIGN KEY (decided_by) REFERENCES users(id),
  FOREIGN KEY (selected_assignee_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS escalation_rules (
  id TEXT PRIMARY KEY,
  organization_id TEXT NOT NULL,
  jurisdiction_id TEXT,
  category_id TEXT,
  priority_id TEXT,
  from_escalation_level INTEGER NOT NULL DEFAULT 0,
  to_escalation_level INTEGER NOT NULL,
  after_breach_minutes INTEGER NOT NULL DEFAULT 0,
  target_type TEXT NOT NULL CHECK (target_type IN ('MANAGER','DESIGNATION','ROLE','USER')),
  target_designation_id TEXT,
  target_role_id TEXT,
  target_user_id TEXT,
  repeat_allowed INTEGER NOT NULL DEFAULT 0 CHECK (repeat_allowed IN (0,1)),
  max_escalation_level INTEGER NOT NULL DEFAULT 1,
  public_message TEXT NOT NULL DEFAULT 'Your grievance has been escalated to a higher authority for further action.',
  is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (jurisdiction_id) REFERENCES jurisdiction_units(id),
  FOREIGN KEY (category_id) REFERENCES categories(id),
  FOREIGN KEY (priority_id) REFERENCES priorities(id),
  FOREIGN KEY (target_designation_id) REFERENCES designations(id),
  FOREIGN KEY (target_role_id) REFERENCES roles(id),
  FOREIGN KEY (target_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS grievance_escalations (
  id TEXT PRIMARY KEY,
  grievance_id TEXT NOT NULL,
  escalation_rule_id TEXT,
  escalation_type TEXT NOT NULL CHECK (escalation_type IN ('MANUAL','AUTOMATIC')),
  previous_level INTEGER NOT NULL,
  new_level INTEGER NOT NULL,
  previous_assignee_id TEXT,
  new_assignee_id TEXT,
  reason TEXT NOT NULL,
  public_message TEXT NOT NULL,
  internal_message TEXT,
  escalated_by_internal_user_id TEXT,
  escalated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (grievance_id) REFERENCES grievances(id),
  FOREIGN KEY (escalation_rule_id) REFERENCES escalation_rules(id),
  FOREIGN KEY (previous_assignee_id) REFERENCES users(id),
  FOREIGN KEY (new_assignee_id) REFERENCES users(id),
  FOREIGN KEY (escalated_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS documents (
  id TEXT PRIMARY KEY,
  grievance_id TEXT NOT NULL,
  uploaded_by_internal_user_id TEXT,
  uploaded_by_public_user_id TEXT,
  original_name TEXT NOT NULL,
  stored_name TEXT NOT NULL,
  mime_type TEXT NOT NULL,
  size_bytes INTEGER NOT NULL,
  sha256 TEXT NOT NULL,
  document_type TEXT NOT NULL DEFAULT 'SUPPORTING',
  visibility TEXT NOT NULL DEFAULT 'PUBLIC' CHECK (visibility IN ('PUBLIC','INTERNAL','CONFIDENTIAL')),
  scan_status TEXT NOT NULL CHECK (scan_status IN ('PENDING','CLEAN','INFECTED','SCAN_FAILED')),
  scan_engine TEXT,
  scan_result TEXT,
  scanned_at TEXT,
  storage_status TEXT NOT NULL CHECK (storage_status IN ('QUARANTINED','APPROVED','BLOCKED','DELETED')),
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (grievance_id) REFERENCES grievances(id) ON DELETE CASCADE,
  FOREIGN KEY (uploaded_by_internal_user_id) REFERENCES users(id),
  FOREIGN KEY (uploaded_by_public_user_id) REFERENCES public_users(id)
);

CREATE TABLE IF NOT EXISTS notification_templates (
  id TEXT PRIMARY KEY,
  organization_id TEXT NOT NULL,
  event_code TEXT NOT NULL,
  channel TEXT NOT NULL CHECK (channel IN ('IN_APP','EMAIL','SMS')),
  title_template TEXT NOT NULL,
  body_template TEXT NOT NULL,
  is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE (organization_id, event_code, channel),
  FOREIGN KEY (organization_id) REFERENCES organizations(id)
);

CREATE TABLE IF NOT EXISTS notifications (
  id TEXT PRIMARY KEY,
  recipient_internal_user_id TEXT,
  recipient_public_user_id TEXT,
  grievance_id TEXT,
  event_code TEXT NOT NULL,
  title TEXT NOT NULL,
  message TEXT NOT NULL,
  channel TEXT NOT NULL CHECK (channel IN ('IN_APP','EMAIL','SMS')),
  delivery_status TEXT NOT NULL DEFAULT 'PENDING' CHECK (delivery_status IN ('PENDING','SENT','FAILED','READ')),
  read_at TEXT,
  sent_at TEXT,
  delivered_at TEXT,
  external_ref TEXT,
  failed_reason TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (recipient_internal_user_id) REFERENCES users(id),
  FOREIGN KEY (recipient_public_user_id) REFERENCES public_users(id),
  FOREIGN KEY (grievance_id) REFERENCES grievances(id)
);

CREATE TABLE IF NOT EXISTS notification_outbox (
  id TEXT PRIMARY KEY,
  notification_id TEXT NOT NULL,
  available_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  attempts INTEGER NOT NULL DEFAULT 0,
  locked_at TEXT,
  processed_at TEXT,
  last_error TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (notification_id) REFERENCES notifications(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS refresh_tokens (
  id TEXT PRIMARY KEY,
  internal_user_id TEXT,
  public_user_id TEXT,
  token_hash TEXT NOT NULL UNIQUE,
  expires_at TEXT NOT NULL,
  revoked_at TEXT,
  replaced_by_token_id TEXT,
  created_by_ip TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (internal_user_id) REFERENCES users(id),
  FOREIGN KEY (public_user_id) REFERENCES public_users(id),
  FOREIGN KEY (replaced_by_token_id) REFERENCES refresh_tokens(id)
);

CREATE TABLE IF NOT EXISTS audit_logs (
  id TEXT PRIMARY KEY,
  internal_user_id TEXT,
  public_user_id TEXT,
  action TEXT NOT NULL,
  entity_type TEXT NOT NULL,
  entity_id TEXT,
  old_value_json TEXT,
  new_value_json TEXT,
  ip_address TEXT,
  user_agent TEXT,
  outcome TEXT NOT NULL CHECK (outcome IN ('SUCCESS','FAILURE')),
  correlation_id TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (internal_user_id) REFERENCES users(id),
  FOREIGN KEY (public_user_id) REFERENCES public_users(id)
);

CREATE TABLE IF NOT EXISTS system_settings (
  key TEXT PRIMARY KEY,
  value_json TEXT NOT NULL,
  updated_by TEXT,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (updated_by) REFERENCES users(id)
);

CREATE INDEX IF NOT EXISTS ix_jurisdiction_parent ON jurisdiction_units(parent_id, is_active);
CREATE INDEX IF NOT EXISTS ix_users_scope ON users(jurisdiction_id, designation_id, is_active);
CREATE INDEX IF NOT EXISTS ix_users_manager ON users(manager_id, is_active);
CREATE INDEX IF NOT EXISTS ix_categories_parent ON categories(parent_id, is_active);
CREATE INDEX IF NOT EXISTS ix_routing_match ON routing_rules(organization_id, jurisdiction_id, category_id, priority_id, is_active, weight);
CREATE INDEX IF NOT EXISTS ix_grievance_reference ON grievances(reference_no);
CREATE INDEX IF NOT EXISTS ix_grievance_public_user ON grievances(public_user_id, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_grievance_scope_status ON grievances(jurisdiction_id, status, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_grievance_assignee ON grievances(current_assignee_id, status, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_grievance_sla ON grievances(status, sla_due_at);
CREATE INDEX IF NOT EXISTS ix_history_case_date ON grievance_history(grievance_id, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_transfer_case_date ON grievance_transfers(grievance_id, transferred_at DESC);
CREATE INDEX IF NOT EXISTS ix_transfer_request_case_date ON grievance_transfer_requests(grievance_id, requested_at DESC);
CREATE INDEX IF NOT EXISTS ix_transfer_request_approver ON grievance_transfer_requests(approver_id, status, requested_at DESC);
CREATE UNIQUE INDEX IF NOT EXISTS ux_transfer_request_pending_case ON grievance_transfer_requests(grievance_id) WHERE status='PENDING';
CREATE INDEX IF NOT EXISTS ix_escalation_case_date ON grievance_escalations(grievance_id, escalated_at DESC);
CREATE INDEX IF NOT EXISTS ix_notifications_internal ON notifications(recipient_internal_user_id, read_at, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_notifications_public ON notifications(recipient_public_user_id, read_at, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_audit_date ON audit_logs(created_at DESC);

CREATE TABLE IF NOT EXISTS case_activity (
  id TEXT PRIMARY KEY,
  legal_case_id TEXT NOT NULL,
  event_type TEXT NOT NULL,
  message TEXT NOT NULL,
  actor_internal_user_id TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (legal_case_id) REFERENCES legal_cases(id) ON DELETE CASCADE,
  FOREIGN KEY (actor_internal_user_id) REFERENCES users(id)
);

CREATE INDEX IF NOT EXISTS ix_case_activity_case_date ON case_activity(legal_case_id,created_at DESC);

CREATE TABLE IF NOT EXISTS legal_cases (
  id TEXT PRIMARY KEY,
  case_number TEXT NOT NULL UNIQUE,
  organization_id TEXT NOT NULL,
  grievance_id TEXT,
  jurisdiction_id TEXT NOT NULL,
  title TEXT NOT NULL,
  case_type TEXT NOT NULL,
  court_name TEXT,
  filing_date TEXT,
  petitioner TEXT,
  respondent TEXT,
  contact_mobile TEXT,
  description TEXT NOT NULL,
  status TEXT NOT NULL DEFAULT 'OPEN' CHECK (status IN ('OPEN','ACTIVE','DISPOSED','CLOSED')),
  current_assignee_id TEXT,
  created_by_internal_user_id TEXT NOT NULL,
  closed_at TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (grievance_id) REFERENCES grievances(id),
  FOREIGN KEY (jurisdiction_id) REFERENCES jurisdiction_units(id),
  FOREIGN KEY (current_assignee_id) REFERENCES users(id),
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS case_hearings (
  id TEXT PRIMARY KEY,
  legal_case_id TEXT NOT NULL,
  title TEXT NOT NULL,
  agenda TEXT,
  scheduled_at TEXT NOT NULL,
  duration_minutes INTEGER NOT NULL DEFAULT 60 CHECK (duration_minutes BETWEEN 15 AND 480),
  mode TEXT NOT NULL DEFAULT 'PHYSICAL' CHECK (mode IN ('PHYSICAL','ONLINE')),
  venue TEXT,
  meeting_provider TEXT NOT NULL DEFAULT 'NONE' CHECK (meeting_provider IN ('NONE','WEBEX','MANUAL')),
  meeting_id TEXT,
  meeting_number TEXT,
  meeting_link TEXT,
  meeting_password TEXT,
  status TEXT NOT NULL DEFAULT 'SCHEDULED' CHECK (status IN ('SCHEDULED','ADJOURNED','COMPLETED','CANCELLED')),
  adjourned_to TEXT,
  proceedings_summary TEXT,
  created_by_internal_user_id TEXT NOT NULL,
  updated_by_internal_user_id TEXT,
  completed_at TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (legal_case_id) REFERENCES legal_cases(id) ON DELETE CASCADE,
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id),
  FOREIGN KEY (updated_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS case_proceedings (
  id TEXT PRIMARY KEY,
  legal_case_id TEXT NOT NULL,
  hearing_id TEXT,
  note TEXT NOT NULL,
  created_by_internal_user_id TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (legal_case_id) REFERENCES legal_cases(id) ON DELETE CASCADE,
  FOREIGN KEY (hearing_id) REFERENCES case_hearings(id) ON DELETE SET NULL,
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS case_orders (
  id TEXT PRIMARY KEY,
  legal_case_id TEXT NOT NULL,
  hearing_id TEXT,
  order_number TEXT,
  order_type TEXT NOT NULL,
  order_date TEXT NOT NULL,
  title TEXT NOT NULL,
  summary TEXT NOT NULL,
  created_by_internal_user_id TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (legal_case_id) REFERENCES legal_cases(id) ON DELETE CASCADE,
  FOREIGN KEY (hearing_id) REFERENCES case_hearings(id) ON DELETE SET NULL,
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS case_hearing_message_logs (
  id TEXT PRIMARY KEY,
  hearing_id TEXT NOT NULL,
  channel TEXT NOT NULL DEFAULT 'WHATSAPP' CHECK (channel IN ('WHATSAPP')),
  method TEXT NOT NULL CHECK (method IN ('MANUAL','SCRIPT')),
  recipient_mobile TEXT NOT NULL,
  message TEXT NOT NULL,
  status TEXT NOT NULL DEFAULT 'PREPARED' CHECK (status IN ('PREPARED','SENT','FAILED')),
  created_by_internal_user_id TEXT NOT NULL,
  sent_at TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (hearing_id) REFERENCES case_hearings(id) ON DELETE CASCADE,
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id)
);

CREATE INDEX IF NOT EXISTS ix_legal_cases_scope_status ON legal_cases(jurisdiction_id,status,created_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_cases_assignee_status ON legal_cases(current_assignee_id,status,created_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_cases_grievance ON legal_cases(grievance_id);
CREATE INDEX IF NOT EXISTS ix_case_hearings_case_date ON case_hearings(legal_case_id,scheduled_at);
CREATE INDEX IF NOT EXISTS ix_case_hearings_status_date ON case_hearings(status,scheduled_at);
CREATE INDEX IF NOT EXISTS ix_case_proceedings_case_date ON case_proceedings(legal_case_id,created_at DESC);
CREATE INDEX IF NOT EXISTS ix_case_orders_case_date ON case_orders(legal_case_id,order_date DESC);
CREATE INDEX IF NOT EXISTS ix_case_hearing_messages_hearing ON case_hearing_message_logs(hearing_id,created_at DESC);

-- Phase 4: Summons, Notices and Legal Document Repository

CREATE TABLE IF NOT EXISTS notice_templates (
  id TEXT PRIMARY KEY,
  organization_id TEXT NOT NULL,
  code TEXT NOT NULL,
  name TEXT NOT NULL,
  notice_type TEXT NOT NULL CHECK (notice_type IN ('SUMMONS','HEARING','ADJOURNMENT','COMPLIANCE','REMINDER')),
  subject_template TEXT NOT NULL,
  body_template TEXT NOT NULL,
  version INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
  is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  created_by_internal_user_id TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE (organization_id, code),
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS legal_notices (
  id TEXT PRIMARY KEY,
  notice_number TEXT NOT NULL UNIQUE,
  organization_id TEXT NOT NULL,
  jurisdiction_id TEXT NOT NULL,
  notice_type TEXT NOT NULL CHECK (notice_type IN ('SUMMONS','HEARING','ADJOURNMENT','COMPLIANCE','REMINDER')),
  template_id TEXT,
  legal_case_id TEXT,
  grievance_id TEXT,
  hearing_id TEXT,
  subject TEXT NOT NULL,
  body TEXT NOT NULL,
  status TEXT NOT NULL DEFAULT 'DRAFT' CHECK (status IN ('DRAFT','GENERATED','ISSUED','CANCELLED')),
  generated_at TEXT,
  issued_at TEXT,
  cancelled_at TEXT,
  cancellation_reason TEXT,
  created_by_internal_user_id TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (jurisdiction_id) REFERENCES jurisdiction_units(id),
  FOREIGN KEY (template_id) REFERENCES notice_templates(id),
  FOREIGN KEY (legal_case_id) REFERENCES legal_cases(id),
  FOREIGN KEY (grievance_id) REFERENCES grievances(id),
  FOREIGN KEY (hearing_id) REFERENCES case_hearings(id),
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS notice_recipients (
  id TEXT PRIMARY KEY,
  notice_id TEXT NOT NULL,
  recipient_type TEXT NOT NULL,
  name TEXT NOT NULL,
  mobile TEXT,
  email TEXT,
  address TEXT,
  status TEXT NOT NULL DEFAULT 'PREPARED' CHECK (status IN ('PREPARED','ISSUED','SENT','DELIVERED','FAILED')),
  issued_at TEXT,
  delivered_at TEXT,
  failure_reason TEXT,
  FOREIGN KEY (notice_id) REFERENCES legal_notices(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS notice_deliveries (
  id TEXT PRIMARY KEY,
  notice_recipient_id TEXT NOT NULL,
  channel TEXT NOT NULL CHECK (channel IN ('MANUAL','SMS','EMAIL','IN_APP')),
  method TEXT NOT NULL CHECK (method IN ('MANUAL','SCRIPT')),
  status TEXT NOT NULL DEFAULT 'PREPARED' CHECK (status IN ('PREPARED','SENT','DELIVERED','FAILED')),
  sent_at TEXT,
  delivered_at TEXT,
  failure_reason TEXT,
  external_ref TEXT,
  created_by_internal_user_id TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (notice_recipient_id) REFERENCES notice_recipients(id) ON DELETE CASCADE,
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS legal_documents (
  id TEXT PRIMARY KEY,
  document_number TEXT NOT NULL UNIQUE,
  organization_id TEXT NOT NULL,
  jurisdiction_id TEXT NOT NULL,
  title TEXT NOT NULL,
  description TEXT,
  category TEXT NOT NULL,
  visibility TEXT NOT NULL CHECK (visibility IN ('PUBLIC','INTERNAL','CONFIDENTIAL')),
  status TEXT NOT NULL DEFAULT 'ACTIVE' CHECK (status IN ('ACTIVE','ARCHIVED','DELETED')),
  current_version INTEGER NOT NULL DEFAULT 1 CHECK (current_version >= 1),
  current_version_id TEXT NOT NULL,
  grievance_id TEXT,
  legal_case_id TEXT,
  hearing_id TEXT,
  notice_id TEXT,
  created_by_internal_user_id TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (jurisdiction_id) REFERENCES jurisdiction_units(id),
  FOREIGN KEY (grievance_id) REFERENCES grievances(id),
  FOREIGN KEY (legal_case_id) REFERENCES legal_cases(id),
  FOREIGN KEY (hearing_id) REFERENCES case_hearings(id),
  FOREIGN KEY (notice_id) REFERENCES legal_notices(id),
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS legal_document_versions (
  id TEXT PRIMARY KEY,
  document_id TEXT NOT NULL,
  version_number INTEGER NOT NULL CHECK (version_number >= 1),
  stored_name TEXT NOT NULL,
  original_name TEXT NOT NULL,
  mime_type TEXT NOT NULL,
  size_bytes INTEGER NOT NULL CHECK (size_bytes >= 0),
  sha256 TEXT NOT NULL,
  scan_status TEXT NOT NULL CHECK (scan_status IN ('PENDING','CLEAN','INFECTED','SCAN_FAILED')),
  storage_status TEXT NOT NULL CHECK (storage_status IN ('QUARANTINED','APPROVED','BLOCKED','DELETED')),
  scan_engine TEXT,
  scan_result TEXT,
  uploaded_by_internal_user_id TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE (document_id, version_number),
  FOREIGN KEY (document_id) REFERENCES legal_documents(id) ON DELETE CASCADE,
  FOREIGN KEY (uploaded_by_internal_user_id) REFERENCES users(id)
);

CREATE INDEX IF NOT EXISTS ix_notice_templates_org_type ON notice_templates(organization_id, notice_type, is_active);
CREATE INDEX IF NOT EXISTS ix_legal_notices_scope_status ON legal_notices(jurisdiction_id, status, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_notices_type_date ON legal_notices(notice_type, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_notices_case ON legal_notices(legal_case_id, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_notices_grievance ON legal_notices(grievance_id, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_notices_hearing ON legal_notices(hearing_id, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_notice_recipients_notice ON notice_recipients(notice_id, status);
CREATE INDEX IF NOT EXISTS ix_notice_deliveries_recipient ON notice_deliveries(notice_recipient_id, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_notice_deliveries_status ON notice_deliveries(status, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_documents_scope_category ON legal_documents(jurisdiction_id, category, status, updated_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_documents_case ON legal_documents(legal_case_id, updated_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_documents_grievance ON legal_documents(grievance_id, updated_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_documents_hearing ON legal_documents(hearing_id, updated_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_documents_notice ON legal_documents(notice_id, updated_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_documents_current_version ON legal_documents(current_version_id);
CREATE INDEX IF NOT EXISTS ix_legal_document_versions_document ON legal_document_versions(document_id, version_number DESC);

-- Phase 5: Advocate / Legal Adviser Management

CREATE TABLE IF NOT EXISTS legal_advisers (
  id TEXT PRIMARY KEY,
  organization_id TEXT NOT NULL,
  jurisdiction_id TEXT NOT NULL,
  adviser_type TEXT NOT NULL CHECK (adviser_type IN ('ADVOCATE','LEGAL_ADVISER')),
  name TEXT NOT NULL,
  enrollment_number TEXT,
  bar_council TEXT,
  specialization TEXT,
  mobile TEXT,
  email TEXT,
  address TEXT,
  user_id TEXT,
  is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  notes TEXT,
  created_by_internal_user_id TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE (organization_id, enrollment_number),
  UNIQUE (user_id),
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (jurisdiction_id) REFERENCES jurisdiction_units(id),
  FOREIGN KEY (user_id) REFERENCES users(id),
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS legal_case_adviser_assignments (
  id TEXT PRIMARY KEY,
  legal_case_id TEXT NOT NULL,
  legal_adviser_id TEXT NOT NULL,
  status TEXT NOT NULL DEFAULT 'ACTIVE' CHECK (status IN ('ACTIVE','COMPLETED','CLOSED','CANCELLED')),
  assigned_by_internal_user_id TEXT NOT NULL,
  assigned_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  ended_at TEXT,
  current_progress_percentage INTEGER NOT NULL DEFAULT 0 CHECK (current_progress_percentage BETWEEN 0 AND 100),
  closure_note TEXT,
  notes TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (legal_case_id) REFERENCES legal_cases(id) ON DELETE CASCADE,
  FOREIGN KEY (legal_adviser_id) REFERENCES legal_advisers(id) ON DELETE CASCADE,
  FOREIGN KEY (assigned_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS legal_adviser_progress_updates (
  id TEXT PRIMARY KEY,
  assignment_id TEXT NOT NULL,
  progress_percentage INTEGER NOT NULL CHECK (progress_percentage BETWEEN 0 AND 100),
  note TEXT NOT NULL,
  created_by_internal_user_id TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (assignment_id) REFERENCES legal_case_adviser_assignments(id) ON DELETE CASCADE,
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS legal_opinions (
  id TEXT PRIMARY KEY,
  legal_case_id TEXT NOT NULL,
  legal_adviser_id TEXT NOT NULL,
  subject TEXT NOT NULL,
  opinion_text TEXT NOT NULL,
  recommendation TEXT,
  status TEXT NOT NULL DEFAULT 'DRAFT' CHECK (status IN ('DRAFT','SUBMITTED','CLOSED')),
  submitted_at TEXT,
  closed_at TEXT,
  created_by_internal_user_id TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (legal_case_id) REFERENCES legal_cases(id) ON DELETE CASCADE,
  FOREIGN KEY (legal_adviser_id) REFERENCES legal_advisers(id) ON DELETE CASCADE,
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS legal_actions (
  id TEXT PRIMARY KEY,
  legal_case_id TEXT NOT NULL,
  legal_adviser_id TEXT NOT NULL,
  hearing_id TEXT,
  action_type TEXT NOT NULL,
  title TEXT NOT NULL,
  description TEXT NOT NULL,
  due_date TEXT,
  status TEXT NOT NULL DEFAULT 'OPEN' CHECK (status IN ('OPEN','IN_PROGRESS','COMPLETED','CANCELLED')),
  progress_percentage INTEGER NOT NULL DEFAULT 0 CHECK (progress_percentage BETWEEN 0 AND 100),
  completed_at TEXT,
  created_by_internal_user_id TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (legal_case_id) REFERENCES legal_cases(id) ON DELETE CASCADE,
  FOREIGN KEY (legal_adviser_id) REFERENCES legal_advisers(id) ON DELETE CASCADE,
  FOREIGN KEY (hearing_id) REFERENCES case_hearings(id) ON DELETE SET NULL,
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id)
);

CREATE INDEX IF NOT EXISTS ix_legal_advisers_org_scope ON legal_advisers(organization_id, jurisdiction_id, adviser_type, is_active, name);
CREATE INDEX IF NOT EXISTS ix_legal_advisers_user ON legal_advisers(user_id, is_active);
CREATE INDEX IF NOT EXISTS ix_legal_case_adviser_case_status ON legal_case_adviser_assignments(legal_case_id, status, updated_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_case_adviser_adviser_status ON legal_case_adviser_assignments(legal_adviser_id, status, updated_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_adviser_progress_assignment ON legal_adviser_progress_updates(assignment_id, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_opinions_case_status ON legal_opinions(legal_case_id, status, updated_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_opinions_adviser ON legal_opinions(legal_adviser_id, status, updated_at DESC);
CREATE INDEX IF NOT EXISTS ix_legal_actions_case_status ON legal_actions(legal_case_id, status, due_date);
CREATE INDEX IF NOT EXISTS ix_legal_actions_adviser_status ON legal_actions(legal_adviser_id, status, due_date);
CREATE INDEX IF NOT EXISTS ix_legal_actions_hearing ON legal_actions(hearing_id);



CREATE TABLE IF NOT EXISTS compliance_obligations (
  id TEXT PRIMARY KEY,
  compliance_number TEXT NOT NULL UNIQUE,
  organization_id TEXT NOT NULL,
  jurisdiction_id TEXT NOT NULL,
  legal_case_id TEXT NOT NULL,
  source_type TEXT NOT NULL CHECK (source_type IN ('COURT_ORDER','COMMISSION_ORDER','NOTICE','DIRECTION','OTHER')),
  source_reference TEXT,
  title TEXT NOT NULL,
  description TEXT NOT NULL,
  responsible_authority TEXT,
  obligated_party_name TEXT NOT NULL,
  obligated_party_reference TEXT,
  obligated_party_key TEXT NOT NULL,
  due_date TEXT NOT NULL,
  priority TEXT NOT NULL DEFAULT 'NORMAL' CHECK (priority IN ('NORMAL','HIGH','CRITICAL')),
  status TEXT NOT NULL DEFAULT 'OPEN' CHECK (status IN ('OPEN','IN_PROGRESS','PARTIALLY_COMPLIED','COMPLIED','OVERDUE','ESCALATED','CLOSED','CANCELLED')),
  escalation_level INTEGER NOT NULL DEFAULT 0 CHECK (escalation_level >= 0),
  repeat_defaulter_count INTEGER NOT NULL DEFAULT 0 CHECK (repeat_defaulter_count >= 0),
  is_repeat_defaulter INTEGER NOT NULL DEFAULT 0 CHECK (is_repeat_defaulter IN (0,1)),
  is_critical INTEGER NOT NULL DEFAULT 0 CHECK (is_critical IN (0,1)),
  contempt_candidate INTEGER NOT NULL DEFAULT 0 CHECK (contempt_candidate IN (0,1)),
  contempt_review_status TEXT NOT NULL DEFAULT 'NOT_FLAGGED' CHECK (contempt_review_status IN ('NOT_FLAGGED','FLAGGED','UNDER_REVIEW','CONFIRMED','DISMISSED')),
  contempt_reason TEXT,
  closed_at TEXT,
  closure_note TEXT,
  created_by_internal_user_id TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (jurisdiction_id) REFERENCES jurisdiction_units(id),
  FOREIGN KEY (legal_case_id) REFERENCES legal_cases(id) ON DELETE CASCADE,
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS compliance_action_taken_reports (
  id TEXT PRIMARY KEY,
  obligation_id TEXT NOT NULL,
  report_number TEXT NOT NULL UNIQUE,
  report_text TEXT NOT NULL,
  compliance_result TEXT NOT NULL CHECK (compliance_result IN ('COMPLIED','PARTIAL','NOT_COMPLIED')),
  status TEXT NOT NULL DEFAULT 'SUBMITTED' CHECK (status IN ('SUBMITTED','ACCEPTED','REJECTED','NEEDS_MORE_INFO')),
  supporting_document_id TEXT,
  submitted_by_internal_user_id TEXT NOT NULL,
  submitted_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  reviewed_by_internal_user_id TEXT,
  reviewed_at TEXT,
  reviewer_note TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (obligation_id) REFERENCES compliance_obligations(id) ON DELETE CASCADE,
  FOREIGN KEY (supporting_document_id) REFERENCES legal_documents(id) ON DELETE SET NULL,
  FOREIGN KEY (submitted_by_internal_user_id) REFERENCES users(id),
  FOREIGN KEY (reviewed_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS compliance_events (
  id TEXT PRIMARY KEY,
  obligation_id TEXT NOT NULL,
  event_type TEXT NOT NULL,
  message TEXT NOT NULL,
  actor_internal_user_id TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (obligation_id) REFERENCES compliance_obligations(id) ON DELETE CASCADE,
  FOREIGN KEY (actor_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS compliance_reminders (
  id TEXT PRIMARY KEY,
  obligation_id TEXT NOT NULL,
  reminder_type TEXT NOT NULL CHECK (reminder_type IN ('DUE_SOON','OVERDUE','ESCALATION')),
  reminder_day TEXT NOT NULL,
  recipient_count INTEGER NOT NULL DEFAULT 0 CHECK (recipient_count >= 0),
  queued_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE (obligation_id, reminder_type, reminder_day),
  FOREIGN KEY (obligation_id) REFERENCES compliance_obligations(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS compliance_rules (
  id TEXT PRIMARY KEY,
  organization_id TEXT NOT NULL,
  rule_key TEXT NOT NULL,
  int_value INTEGER NOT NULL,
  updated_by_internal_user_id TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE (organization_id, rule_key),
  FOREIGN KEY (organization_id) REFERENCES organizations(id) ON DELETE CASCADE,
  FOREIGN KEY (updated_by_internal_user_id) REFERENCES users(id)
);

CREATE INDEX IF NOT EXISTS ix_compliance_org_scope_due ON compliance_obligations(organization_id, jurisdiction_id, status, due_date);
CREATE INDEX IF NOT EXISTS ix_compliance_case_status ON compliance_obligations(legal_case_id, status, due_date);
CREATE INDEX IF NOT EXISTS ix_compliance_party_history ON compliance_obligations(organization_id, obligated_party_key, status, created_at);
CREATE INDEX IF NOT EXISTS ix_compliance_atr_obligation_status ON compliance_action_taken_reports(obligation_id, status, submitted_at DESC);
CREATE INDEX IF NOT EXISTS ix_compliance_events_obligation_created ON compliance_events(obligation_id, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_compliance_reminder_due ON compliance_reminders(reminder_type, reminder_day);
CREATE INDEX IF NOT EXISTS ix_compliance_rules_org ON compliance_rules(organization_id, rule_key);

-- Phase 7: Physical File Movement Tracking & Scheduled Report Distribution

CREATE TABLE IF NOT EXISTS case_file_movements (
  id TEXT PRIMARY KEY,
  file_reference TEXT NOT NULL,
  grievance_id TEXT,
  legal_case_id TEXT,
  organization_id TEXT NOT NULL,
  from_jurisdiction_id TEXT,
  to_jurisdiction_id TEXT,
  from_section TEXT,
  to_section TEXT NOT NULL,
  from_user_id TEXT,
  to_user_id TEXT,
  current_holder_user_id TEXT,
  status TEXT NOT NULL DEFAULT 'DISPATCHED' CHECK (status IN ('DISPATCHED','IN_TRANSIT','RECEIVED','RETURNED','CLOSED')),
  purpose TEXT NOT NULL,
  remarks TEXT,
  dispatched_by_internal_user_id TEXT NOT NULL,
  dispatched_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  received_by_internal_user_id TEXT,
  received_at TEXT,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (grievance_id) REFERENCES grievances(id) ON DELETE CASCADE,
  FOREIGN KEY (legal_case_id) REFERENCES legal_cases(id) ON DELETE CASCADE,
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (from_jurisdiction_id) REFERENCES jurisdiction_units(id),
  FOREIGN KEY (to_jurisdiction_id) REFERENCES jurisdiction_units(id),
  FOREIGN KEY (from_user_id) REFERENCES users(id),
  FOREIGN KEY (to_user_id) REFERENCES users(id),
  FOREIGN KEY (current_holder_user_id) REFERENCES users(id),
  FOREIGN KEY (dispatched_by_internal_user_id) REFERENCES users(id),
  FOREIGN KEY (received_by_internal_user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS report_schedules (
  id TEXT PRIMARY KEY,
  organization_id TEXT NOT NULL,
  name TEXT NOT NULL,
  report_type TEXT NOT NULL CHECK (report_type IN ('CASES','MIS')),
  format TEXT NOT NULL CHECK (format IN ('CSV','XLSX','PDF')),
  frequency TEXT NOT NULL CHECK (frequency IN ('DAILY','WEEKLY','MONTHLY')),
  filters_json TEXT,
  recipient_emails TEXT NOT NULL,
  is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  last_run_at TEXT,
  next_run_at TEXT NOT NULL,
  created_by_internal_user_id TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (organization_id) REFERENCES organizations(id),
  FOREIGN KEY (created_by_internal_user_id) REFERENCES users(id)
);

CREATE INDEX IF NOT EXISTS ix_file_movements_grievance ON case_file_movements(grievance_id, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_file_movements_case ON case_file_movements(legal_case_id, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_file_movements_holder ON case_file_movements(organization_id, current_holder_user_id, status, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_report_schedules_org_next ON report_schedules(organization_id, is_active, next_run_at);
