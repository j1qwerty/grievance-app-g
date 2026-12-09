-- GENERATED FILE - do not edit by hand.
-- Source: backend-dotnet/Grievance.Persistence/Database/schema.sql
-- Regenerate: python3 scripts/generate_sqlserver_schema.py
--
-- Needs a case-sensitive database collation to match SQLite's default text comparison:
--   ALTER DATABASE [grievance-v2] COLLATE SQL_Latin1_General_CP1_CS_AS

-- A filtered index is only permitted while QUOTED_IDENTIFIER is ON. ADO.NET turns this on for the
-- application, but sqlcmd leaves it OFF, so applying this file by hand would otherwise fail
-- with 'CREATE INDEX failed because the following SET options have incorrect settings'.
SET QUOTED_IDENTIFIER ON;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[organizations]'))
BEGIN
CREATE TABLE [dbo].[organizations] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [name] NVARCHAR(450) NOT NULL,
  [code] NVARCHAR(450) NOT NULL UNIQUE,
  [state_code] NVARCHAR(450),
  [is_active] BIGINT NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[jurisdiction_units]'))
BEGIN
CREATE TABLE [dbo].[jurisdiction_units] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [organization_id] NVARCHAR(64) NOT NULL,
  [parent_id] NVARCHAR(64),
  [code] NVARCHAR(450) NOT NULL,
  [name] NVARCHAR(450) NOT NULL,
  [unit_type] NVARCHAR(450) NOT NULL CHECK (unit_type IN ('STATE','DISTRICT','DIVISION','BLOCK','OFFICE','OTHER')),
  [state_code] NVARCHAR(450),
  [district_code] NVARCHAR(450),
  [sort_order] BIGINT NOT NULL DEFAULT 0,
  [is_active] BIGINT NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  UNIQUE (organization_id, code)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[designations]'))
BEGIN
CREATE TABLE [dbo].[designations] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [organization_id] NVARCHAR(64) NOT NULL,
  [name] NVARCHAR(450) NOT NULL,
  [code] NVARCHAR(450) NOT NULL,
  [rank_level] BIGINT NOT NULL CHECK (rank_level >= 0),
  [manager_designation_id] NVARCHAR(64),
  [scope_type] NVARCHAR(450) NOT NULL DEFAULT 'DISTRICT' CHECK (scope_type IN ('STATE','DISTRICT','LOCAL','ANY')),
  [description] NVARCHAR(450),
  [is_active] BIGINT NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  UNIQUE (organization_id, code)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[users]'))
BEGIN
CREATE TABLE [dbo].[users] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [organization_id] NVARCHAR(64) NOT NULL,
  [jurisdiction_id] NVARCHAR(64) NOT NULL,
  [designation_id] NVARCHAR(64) NOT NULL,
  [manager_id] NVARCHAR(64),
  [username] NVARCHAR(450) NOT NULL UNIQUE,
  [password_hash] NVARCHAR(450) NOT NULL,
  [full_name] NVARCHAR(450) NOT NULL,
  [email] NVARCHAR(450),
  [phone] NVARCHAR(450),
  [is_active] BIGINT NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  [failed_login_attempts] BIGINT NOT NULL DEFAULT 0,
  [locked_until] NVARCHAR(450),
  [last_login_at] NVARCHAR(450),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[roles]'))
BEGIN
CREATE TABLE [dbo].[roles] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [organization_id] NVARCHAR(64) NOT NULL,
  [name] NVARCHAR(450) NOT NULL,
  [code] NVARCHAR(450) NOT NULL,
  [description] NVARCHAR(450),
  [is_system] BIGINT NOT NULL DEFAULT 0 CHECK (is_system IN (0,1)),
  [is_protected] BIGINT NOT NULL DEFAULT 0 CHECK (is_protected IN (0,1)),
  [is_active] BIGINT NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  UNIQUE (organization_id, code)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[permissions]'))
BEGIN
CREATE TABLE [dbo].[permissions] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [code] NVARCHAR(450) NOT NULL UNIQUE,
  [name] NVARCHAR(450) NOT NULL,
  [module] NVARCHAR(450) NOT NULL,
  [description] NVARCHAR(450),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[user_roles]'))
BEGIN
CREATE TABLE [dbo].[user_roles] (
  [user_id] NVARCHAR(64) NOT NULL,
  [role_id] NVARCHAR(64) NOT NULL,
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  PRIMARY KEY (user_id, role_id)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[role_permissions]'))
BEGIN
CREATE TABLE [dbo].[role_permissions] (
  [role_id] NVARCHAR(64) NOT NULL,
  [permission_id] NVARCHAR(64) NOT NULL,
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  PRIMARY KEY (role_id, permission_id)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[public_users]'))
BEGIN
CREATE TABLE [dbo].[public_users] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [full_name] NVARCHAR(450) NOT NULL,
  [mobile] NVARCHAR(450) NOT NULL UNIQUE,
  [email] NVARCHAR(450),
  [address] NVARCHAR(450),
  [gender] NVARCHAR(450) CHECK (gender IS NULL OR gender IN ('MALE','FEMALE','OTHER','PREFER_NOT_TO_SAY')),
  [date_of_birth] NVARCHAR(450),
  [district_id] NVARCHAR(64),
  [email_verified_at] NVARCHAR(450),
  [is_active] BIGINT NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  [last_login_at] NVARCHAR(450),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[otp_challenges]'))
BEGIN
CREATE TABLE [dbo].[otp_challenges] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [mobile] NVARCHAR(450) NOT NULL,
  [email] NVARCHAR(450),
  [purpose] NVARCHAR(450) NOT NULL,
  [otp_hash] NVARCHAR(450) NOT NULL,
  [expires_at] NVARCHAR(450) NOT NULL,
  [attempts] BIGINT NOT NULL DEFAULT 0,
  [resend_count] BIGINT NOT NULL DEFAULT 0,
  [used_at] NVARCHAR(450),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[categories]'))
BEGIN
CREATE TABLE [dbo].[categories] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [organization_id] NVARCHAR(64) NOT NULL,
  [parent_id] NVARCHAR(64),
  [name] NVARCHAR(450) NOT NULL,
  [code] NVARCHAR(450) NOT NULL,
  [description] NVARCHAR(450),
  [level] BIGINT NOT NULL DEFAULT 1 CHECK (level >= 1),
  [public_label] NVARCHAR(450),
  [is_active] BIGINT NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  UNIQUE (organization_id, code)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[priorities]'))
BEGIN
CREATE TABLE [dbo].[priorities] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [organization_id] NVARCHAR(64) NOT NULL,
  [name] NVARCHAR(450) NOT NULL,
  [code] NVARCHAR(450) NOT NULL,
  [sla_hours] BIGINT NOT NULL CHECK (sla_hours > 0),
  [warning_hours] BIGINT NOT NULL DEFAULT 6 CHECK (warning_hours >= 0),
  [sort_order] BIGINT NOT NULL DEFAULT 0,
  [is_active] BIGINT NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  UNIQUE (organization_id, code)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[routing_rules]'))
BEGIN
CREATE TABLE [dbo].[routing_rules] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [organization_id] NVARCHAR(64) NOT NULL,
  [jurisdiction_id] NVARCHAR(64),
  [category_id] NVARCHAR(64),
  [priority_id] NVARCHAR(64),
  [target_designation_id] NVARCHAR(64),
  [target_role_id] NVARCHAR(64),
  [target_user_id] NVARCHAR(64),
  [sla_override_hours] BIGINT,
  [weight] BIGINT NOT NULL DEFAULT 100,
  [is_active] BIGINT NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  CHECK (target_designation_id IS NOT NULL OR target_role_id IS NOT NULL OR target_user_id IS NOT NULL)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[grievances]'))
BEGIN
CREATE TABLE [dbo].[grievances] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [reference_no] NVARCHAR(450) NOT NULL UNIQUE,
  [organization_id] NVARCHAR(64) NOT NULL,
  [public_user_id] NVARCHAR(64),
  [submitted_by_internal_user_id] NVARCHAR(64),
  [requester_name] NVARCHAR(450) NOT NULL,
  [requester_mobile] NVARCHAR(450) NOT NULL,
  [requester_email] NVARCHAR(450),
  [requester_address] NVARCHAR(450),
  [jurisdiction_id] NVARCHAR(64) NOT NULL,
  [category_id] NVARCHAR(64) NOT NULL,
  [priority_id] NVARCHAR(64) NOT NULL,
  [title] NVARCHAR(450) NOT NULL,
  [description] NVARCHAR(450) NOT NULL,
  [incident_date] NVARCHAR(450),
  [location] NVARCHAR(450),
  [status] NVARCHAR(393) NOT NULL CHECK (status IN ('OPEN','ASSIGNED','IN_PROGRESS','MORE_INFO_REQUIRED','TRANSFERRED','ESCALATED','RESOLVED','UNDER_REVIEW','CLOSED','REOPENED','REJECTED')),
  [current_assignee_id] NVARCHAR(64),
  [current_designation_id] NVARCHAR(64),
  [sla_due_at] NVARCHAR(425) NOT NULL,
  [sla_breached_at] NVARCHAR(450),
  [escalation_level] BIGINT NOT NULL DEFAULT 0,
  [resolved_at] NVARCHAR(450),
  [reviewed_at] NVARCHAR(450),
  [closed_at] NVARCHAR(450),
  [reopened_at] NVARCHAR(450),
  [resolution_summary] NVARCHAR(450),
  [closure_summary] NVARCHAR(450),
  [citizen_update_ack_at] NVARCHAR(450) DEFAULT SYSUTCDATETIME(),
  [version] BIGINT NOT NULL DEFAULT 1,
  [created_at] NVARCHAR(393) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[grievance_history]'))
BEGIN
CREATE TABLE [dbo].[grievance_history] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [grievance_id] NVARCHAR(64) NOT NULL,
  [event_type] NVARCHAR(450) NOT NULL,
  [previous_status] NVARCHAR(450),
  [new_status] NVARCHAR(450),
  [previous_assignee_id] NVARCHAR(450),
  [new_assignee_id] NVARCHAR(450),
  [previous_jurisdiction_id] NVARCHAR(450),
  [new_jurisdiction_id] NVARCHAR(450),
  [previous_category_id] NVARCHAR(450),
  [new_category_id] NVARCHAR(450),
  [internal_message] NVARCHAR(450),
  [public_message] NVARCHAR(450),
  [is_public_visible] BIGINT NOT NULL DEFAULT 0 CHECK (is_public_visible IN (0,1)),
  [actor_internal_user_id] NVARCHAR(64),
  [actor_public_user_id] NVARCHAR(64),
  [metadata_json] NVARCHAR(450),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[grievance_remarks]'))
BEGIN
CREATE TABLE [dbo].[grievance_remarks] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [grievance_id] NVARCHAR(64) NOT NULL,
  [remark_type] NVARCHAR(450) NOT NULL CHECK (remark_type IN ('INTERNAL','PUBLIC','INFORMATION_REQUEST','RESOLUTION','REVIEW','CLOSURE')),
  [message] NVARCHAR(450) NOT NULL,
  [created_by_internal_user_id] NVARCHAR(64),
  [created_by_public_user_id] NVARCHAR(64),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[grievance_transfers]'))
BEGIN
CREATE TABLE [dbo].[grievance_transfers] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [grievance_id] NVARCHAR(64) NOT NULL,
  [from_jurisdiction_id] NVARCHAR(64) NOT NULL,
  [to_jurisdiction_id] NVARCHAR(64) NOT NULL,
  [from_category_id] NVARCHAR(64) NOT NULL,
  [to_category_id] NVARCHAR(64) NOT NULL,
  [previous_assignee_id] NVARCHAR(64),
  [new_assignee_id] NVARCHAR(64),
  [target_designation_id] NVARCHAR(64),
  [reason] NVARCHAR(450) NOT NULL,
  [public_message] NVARCHAR(450) NOT NULL,
  [transferred_by] NVARCHAR(64) NOT NULL,
  [transferred_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[grievance_transfer_requests]'))
BEGIN
CREATE TABLE [dbo].[grievance_transfer_requests] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [grievance_id] NVARCHAR(64) NOT NULL,
  [requested_by] NVARCHAR(64) NOT NULL,
  [approver_id] NVARCHAR(64) NOT NULL,
  [requested_to_jurisdiction_id] NVARCHAR(64) NOT NULL,
  [requested_to_category_id] NVARCHAR(64) NOT NULL,
  [requested_target_designation_id] NVARCHAR(64),
  [request_reason] NVARCHAR(450) NOT NULL,
  [status] NVARCHAR(393) NOT NULL DEFAULT 'PENDING' CHECK (status IN ('PENDING','APPROVED','REJECTED')),
  [decided_by] NVARCHAR(64),
  [selected_assignee_id] NVARCHAR(64),
  [decision_reason] NVARCHAR(450),
  [public_message] NVARCHAR(450),
  [requested_at] NVARCHAR(393) NOT NULL DEFAULT SYSUTCDATETIME(),
  [decided_at] NVARCHAR(450)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[escalation_rules]'))
BEGIN
CREATE TABLE [dbo].[escalation_rules] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [organization_id] NVARCHAR(64) NOT NULL,
  [jurisdiction_id] NVARCHAR(64),
  [category_id] NVARCHAR(64),
  [priority_id] NVARCHAR(64),
  [from_escalation_level] BIGINT NOT NULL DEFAULT 0,
  [to_escalation_level] BIGINT NOT NULL,
  [after_breach_minutes] BIGINT NOT NULL DEFAULT 0,
  [target_type] NVARCHAR(450) NOT NULL CHECK (target_type IN ('MANAGER','DESIGNATION','ROLE','USER')),
  [target_designation_id] NVARCHAR(64),
  [target_role_id] NVARCHAR(64),
  [target_user_id] NVARCHAR(64),
  [repeat_allowed] BIGINT NOT NULL DEFAULT 0 CHECK (repeat_allowed IN (0,1)),
  [max_escalation_level] BIGINT NOT NULL DEFAULT 1,
  [public_message] NVARCHAR(450) NOT NULL DEFAULT 'Your grievance has been escalated to a higher authority for further action.',
  [is_active] BIGINT NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[grievance_escalations]'))
BEGIN
CREATE TABLE [dbo].[grievance_escalations] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [grievance_id] NVARCHAR(64) NOT NULL,
  [escalation_rule_id] NVARCHAR(64),
  [escalation_type] NVARCHAR(450) NOT NULL CHECK (escalation_type IN ('MANUAL','AUTOMATIC')),
  [previous_level] BIGINT NOT NULL,
  [new_level] BIGINT NOT NULL,
  [previous_assignee_id] NVARCHAR(64),
  [new_assignee_id] NVARCHAR(64),
  [reason] NVARCHAR(450) NOT NULL,
  [public_message] NVARCHAR(450) NOT NULL,
  [internal_message] NVARCHAR(450),
  [escalated_by_internal_user_id] NVARCHAR(64),
  [escalated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[documents]'))
BEGIN
CREATE TABLE [dbo].[documents] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [grievance_id] NVARCHAR(64) NOT NULL,
  [uploaded_by_internal_user_id] NVARCHAR(64),
  [uploaded_by_public_user_id] NVARCHAR(64),
  [original_name] NVARCHAR(450) NOT NULL,
  [stored_name] NVARCHAR(450) NOT NULL,
  [mime_type] NVARCHAR(450) NOT NULL,
  [size_bytes] BIGINT NOT NULL,
  [sha256] NVARCHAR(450) NOT NULL,
  [document_type] NVARCHAR(450) NOT NULL DEFAULT 'SUPPORTING',
  [visibility] NVARCHAR(450) NOT NULL DEFAULT 'PUBLIC' CHECK (visibility IN ('PUBLIC','INTERNAL','CONFIDENTIAL')),
  [scan_status] NVARCHAR(450) NOT NULL CHECK (scan_status IN ('PENDING','CLEAN','INFECTED','SCAN_FAILED')),
  [scan_engine] NVARCHAR(450),
  [scan_result] NVARCHAR(450),
  [scanned_at] NVARCHAR(450),
  [storage_status] NVARCHAR(450) NOT NULL CHECK (storage_status IN ('QUARANTINED','APPROVED','BLOCKED','DELETED')),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[notification_templates]'))
BEGIN
CREATE TABLE [dbo].[notification_templates] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [organization_id] NVARCHAR(64) NOT NULL,
  [event_code] NVARCHAR(450) NOT NULL,
  [channel] NVARCHAR(450) NOT NULL CHECK (channel IN ('IN_APP','EMAIL','SMS')),
  [title_template] NVARCHAR(450) NOT NULL,
  [body_template] NVARCHAR(450) NOT NULL,
  [is_active] BIGINT NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  UNIQUE (organization_id, event_code, channel)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[notifications]'))
BEGIN
CREATE TABLE [dbo].[notifications] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [recipient_internal_user_id] NVARCHAR(64),
  [recipient_public_user_id] NVARCHAR(64),
  [grievance_id] NVARCHAR(64),
  [event_code] NVARCHAR(450) NOT NULL,
  [title] NVARCHAR(450) NOT NULL,
  [message] NVARCHAR(450) NOT NULL,
  [channel] NVARCHAR(450) NOT NULL CHECK (channel IN ('IN_APP','EMAIL','SMS')),
  [delivery_status] NVARCHAR(450) NOT NULL DEFAULT 'PENDING' CHECK (delivery_status IN ('PENDING','SENT','FAILED','READ')),
  [read_at] NVARCHAR(393),
  [sent_at] NVARCHAR(450),
  [delivered_at] NVARCHAR(450),
  [external_ref] NVARCHAR(450),
  [failed_reason] NVARCHAR(450),
  [created_at] NVARCHAR(393) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[notification_outbox]'))
BEGIN
CREATE TABLE [dbo].[notification_outbox] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [notification_id] NVARCHAR(64) NOT NULL,
  [available_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [attempts] BIGINT NOT NULL DEFAULT 0,
  [locked_at] NVARCHAR(450),
  [processed_at] NVARCHAR(450),
  [last_error] NVARCHAR(450),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[refresh_tokens]'))
BEGIN
CREATE TABLE [dbo].[refresh_tokens] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [internal_user_id] NVARCHAR(64),
  [public_user_id] NVARCHAR(64),
  [token_hash] NVARCHAR(450) NOT NULL UNIQUE,
  [expires_at] NVARCHAR(450) NOT NULL,
  [revoked_at] NVARCHAR(450),
  [replaced_by_token_id] NVARCHAR(64),
  [created_by_ip] NVARCHAR(450),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[audit_logs]'))
BEGIN
CREATE TABLE [dbo].[audit_logs] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [internal_user_id] NVARCHAR(64),
  [public_user_id] NVARCHAR(64),
  [action] NVARCHAR(450) NOT NULL,
  [entity_type] NVARCHAR(450) NOT NULL,
  [entity_id] NVARCHAR(450),
  [old_value_json] NVARCHAR(450),
  [new_value_json] NVARCHAR(450),
  [ip_address] NVARCHAR(450),
  [user_agent] NVARCHAR(450),
  [outcome] NVARCHAR(450) NOT NULL CHECK (outcome IN ('SUCCESS','FAILURE')),
  [correlation_id] NVARCHAR(450),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[system_settings]'))
BEGIN
CREATE TABLE [dbo].[system_settings] (
  [key] NVARCHAR(64) PRIMARY KEY,
  [value_json] NVARCHAR(450) NOT NULL,
  [updated_by] NVARCHAR(64),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[legal_cases]'))
BEGIN
CREATE TABLE [dbo].[legal_cases] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [case_number] NVARCHAR(450) NOT NULL UNIQUE,
  [organization_id] NVARCHAR(64) NOT NULL,
  [grievance_id] NVARCHAR(64),
  [jurisdiction_id] NVARCHAR(64) NOT NULL,
  [title] NVARCHAR(450) NOT NULL,
  [case_type] NVARCHAR(450) NOT NULL,
  [court_name] NVARCHAR(450),
  [filing_date] NVARCHAR(450),
  [petitioner] NVARCHAR(450),
  [respondent] NVARCHAR(450),
  [contact_mobile] NVARCHAR(450),
  [description] NVARCHAR(450) NOT NULL,
  [status] NVARCHAR(393) NOT NULL DEFAULT 'OPEN' CHECK (status IN ('OPEN','ACTIVE','DISPOSED','CLOSED')),
  [current_assignee_id] NVARCHAR(64),
  [created_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [closed_at] NVARCHAR(450),
  [created_at] NVARCHAR(393) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[case_hearings]'))
BEGIN
CREATE TABLE [dbo].[case_hearings] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [legal_case_id] NVARCHAR(64) NOT NULL,
  [title] NVARCHAR(450) NOT NULL,
  [agenda] NVARCHAR(450),
  [scheduled_at] NVARCHAR(425) NOT NULL,
  [duration_minutes] BIGINT NOT NULL DEFAULT 60 CHECK (duration_minutes BETWEEN 15 AND 480),
  [mode] NVARCHAR(450) NOT NULL DEFAULT 'PHYSICAL' CHECK (mode IN ('PHYSICAL','ONLINE')),
  [venue] NVARCHAR(450),
  [meeting_provider] NVARCHAR(450) NOT NULL DEFAULT 'NONE' CHECK (meeting_provider IN ('NONE','WEBEX','MANUAL')),
  [meeting_id] NVARCHAR(450),
  [meeting_number] NVARCHAR(450),
  [meeting_link] NVARCHAR(450),
  [meeting_password] NVARCHAR(450),
  [status] NVARCHAR(425) NOT NULL DEFAULT 'SCHEDULED' CHECK (status IN ('SCHEDULED','ADJOURNED','COMPLETED','CANCELLED')),
  [adjourned_to] NVARCHAR(450),
  [proceedings_summary] NVARCHAR(450),
  [created_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [updated_by_internal_user_id] NVARCHAR(64),
  [completed_at] NVARCHAR(450),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[case_proceedings]'))
BEGIN
CREATE TABLE [dbo].[case_proceedings] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [legal_case_id] NVARCHAR(64) NOT NULL,
  [hearing_id] NVARCHAR(64),
  [note] NVARCHAR(450) NOT NULL,
  [created_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[case_orders]'))
BEGIN
CREATE TABLE [dbo].[case_orders] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [legal_case_id] NVARCHAR(64) NOT NULL,
  [hearing_id] NVARCHAR(64),
  [order_number] NVARCHAR(450),
  [order_type] NVARCHAR(450) NOT NULL,
  [order_date] NVARCHAR(450) NOT NULL,
  [title] NVARCHAR(450) NOT NULL,
  [summary] NVARCHAR(450) NOT NULL,
  [created_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[case_hearing_message_logs]'))
BEGIN
CREATE TABLE [dbo].[case_hearing_message_logs] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [hearing_id] NVARCHAR(64) NOT NULL,
  [channel] NVARCHAR(450) NOT NULL DEFAULT 'WHATSAPP' CHECK (channel IN ('WHATSAPP')),
  [method] NVARCHAR(450) NOT NULL CHECK (method IN ('MANUAL','SCRIPT')),
  [recipient_mobile] NVARCHAR(450) NOT NULL,
  [message] NVARCHAR(450) NOT NULL,
  [status] NVARCHAR(450) NOT NULL DEFAULT 'PREPARED' CHECK (status IN ('PREPARED','SENT','FAILED')),
  [created_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [sent_at] NVARCHAR(450),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[notice_templates]'))
BEGIN
CREATE TABLE [dbo].[notice_templates] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [organization_id] NVARCHAR(64) NOT NULL,
  [code] NVARCHAR(450) NOT NULL,
  [name] NVARCHAR(450) NOT NULL,
  [notice_type] NVARCHAR(450) NOT NULL CHECK (notice_type IN ('SUMMONS','HEARING','ADJOURNMENT','COMPLIANCE','REMINDER')),
  [subject_template] NVARCHAR(450) NOT NULL,
  [body_template] NVARCHAR(450) NOT NULL,
  [version] BIGINT NOT NULL DEFAULT 1 CHECK (version >= 1),
  [is_active] BIGINT NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  [created_by_internal_user_id] NVARCHAR(64),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  UNIQUE (organization_id, code)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[legal_notices]'))
BEGIN
CREATE TABLE [dbo].[legal_notices] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [notice_number] NVARCHAR(450) NOT NULL UNIQUE,
  [organization_id] NVARCHAR(64) NOT NULL,
  [jurisdiction_id] NVARCHAR(64) NOT NULL,
  [notice_type] NVARCHAR(425) NOT NULL CHECK (notice_type IN ('SUMMONS','HEARING','ADJOURNMENT','COMPLIANCE','REMINDER')),
  [template_id] NVARCHAR(64),
  [legal_case_id] NVARCHAR(64),
  [grievance_id] NVARCHAR(64),
  [hearing_id] NVARCHAR(64),
  [subject] NVARCHAR(450) NOT NULL,
  [body] NVARCHAR(450) NOT NULL,
  [status] NVARCHAR(393) NOT NULL DEFAULT 'DRAFT' CHECK (status IN ('DRAFT','GENERATED','ISSUED','CANCELLED')),
  [generated_at] NVARCHAR(450),
  [issued_at] NVARCHAR(450),
  [cancelled_at] NVARCHAR(450),
  [cancellation_reason] NVARCHAR(450),
  [created_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [created_at] NVARCHAR(393) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[notice_recipients]'))
BEGIN
CREATE TABLE [dbo].[notice_recipients] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [notice_id] NVARCHAR(64) NOT NULL,
  [recipient_type] NVARCHAR(450) NOT NULL,
  [name] NVARCHAR(450) NOT NULL,
  [mobile] NVARCHAR(450),
  [email] NVARCHAR(450),
  [address] NVARCHAR(450),
  [status] NVARCHAR(450) NOT NULL DEFAULT 'PREPARED' CHECK (status IN ('PREPARED','ISSUED','SENT','DELIVERED','FAILED')),
  [issued_at] NVARCHAR(450),
  [delivered_at] NVARCHAR(450),
  [failure_reason] NVARCHAR(450)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[notice_deliveries]'))
BEGIN
CREATE TABLE [dbo].[notice_deliveries] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [notice_recipient_id] NVARCHAR(64) NOT NULL,
  [channel] NVARCHAR(450) NOT NULL CHECK (channel IN ('MANUAL','SMS','EMAIL','IN_APP')),
  [method] NVARCHAR(450) NOT NULL CHECK (method IN ('MANUAL','SCRIPT')),
  [status] NVARCHAR(425) NOT NULL DEFAULT 'PREPARED' CHECK (status IN ('PREPARED','SENT','DELIVERED','FAILED')),
  [sent_at] NVARCHAR(450),
  [delivered_at] NVARCHAR(450),
  [failure_reason] NVARCHAR(450),
  [external_ref] NVARCHAR(450),
  [created_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [created_at] NVARCHAR(425) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[legal_documents]'))
BEGIN
CREATE TABLE [dbo].[legal_documents] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [document_number] NVARCHAR(450) NOT NULL UNIQUE,
  [organization_id] NVARCHAR(64) NOT NULL,
  [jurisdiction_id] NVARCHAR(64) NOT NULL,
  [title] NVARCHAR(450) NOT NULL,
  [description] NVARCHAR(450),
  [category] NVARCHAR(262) NOT NULL,
  [visibility] NVARCHAR(450) NOT NULL CHECK (visibility IN ('PUBLIC','INTERNAL','CONFIDENTIAL')),
  [status] NVARCHAR(262) NOT NULL DEFAULT 'ACTIVE' CHECK (status IN ('ACTIVE','ARCHIVED','DELETED')),
  [current_version] BIGINT NOT NULL DEFAULT 1 CHECK (current_version >= 1),
  [current_version_id] NVARCHAR(450) NOT NULL,
  [grievance_id] NVARCHAR(64),
  [legal_case_id] NVARCHAR(64),
  [hearing_id] NVARCHAR(64),
  [notice_id] NVARCHAR(64),
  [created_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(262) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[legal_document_versions]'))
BEGIN
CREATE TABLE [dbo].[legal_document_versions] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [document_id] NVARCHAR(64) NOT NULL,
  [version_number] BIGINT NOT NULL CHECK (version_number >= 1),
  [stored_name] NVARCHAR(450) NOT NULL,
  [original_name] NVARCHAR(450) NOT NULL,
  [mime_type] NVARCHAR(450) NOT NULL,
  [size_bytes] BIGINT NOT NULL CHECK (size_bytes >= 0),
  [sha256] NVARCHAR(450) NOT NULL,
  [scan_status] NVARCHAR(450) NOT NULL CHECK (scan_status IN ('PENDING','CLEAN','INFECTED','SCAN_FAILED')),
  [storage_status] NVARCHAR(450) NOT NULL CHECK (storage_status IN ('QUARANTINED','APPROVED','BLOCKED','DELETED')),
  [scan_engine] NVARCHAR(450),
  [scan_result] NVARCHAR(450),
  [uploaded_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  UNIQUE (document_id, version_number)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[legal_advisers]'))
BEGIN
CREATE TABLE [dbo].[legal_advisers] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [organization_id] NVARCHAR(64) NOT NULL,
  [jurisdiction_id] NVARCHAR(64) NOT NULL,
  [adviser_type] NVARCHAR(359) NOT NULL CHECK (adviser_type IN ('ADVOCATE','LEGAL_ADVISER')),
  [name] NVARCHAR(359) NOT NULL,
  [enrollment_number] NVARCHAR(450),
  [bar_council] NVARCHAR(450),
  [specialization] NVARCHAR(450),
  [mobile] NVARCHAR(450),
  [email] NVARCHAR(450),
  [address] NVARCHAR(450),
  [user_id] NVARCHAR(64),
  [is_active] BIGINT NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  [notes] NVARCHAR(450),
  [created_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  UNIQUE (organization_id, enrollment_number),
  UNIQUE (user_id)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[legal_case_adviser_assignments]'))
BEGIN
CREATE TABLE [dbo].[legal_case_adviser_assignments] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [legal_case_id] NVARCHAR(64) NOT NULL,
  [legal_adviser_id] NVARCHAR(64) NOT NULL,
  [status] NVARCHAR(393) NOT NULL DEFAULT 'ACTIVE' CHECK (status IN ('ACTIVE','COMPLETED','CLOSED','CANCELLED')),
  [assigned_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [assigned_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [ended_at] NVARCHAR(450),
  [current_progress_percentage] BIGINT NOT NULL DEFAULT 0 CHECK (current_progress_percentage BETWEEN 0 AND 100),
  [closure_note] NVARCHAR(450),
  [notes] NVARCHAR(450),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(393) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[legal_adviser_progress_updates]'))
BEGIN
CREATE TABLE [dbo].[legal_adviser_progress_updates] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [assignment_id] NVARCHAR(64) NOT NULL,
  [progress_percentage] BIGINT NOT NULL CHECK (progress_percentage BETWEEN 0 AND 100),
  [note] NVARCHAR(450) NOT NULL,
  [created_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[legal_opinions]'))
BEGIN
CREATE TABLE [dbo].[legal_opinions] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [legal_case_id] NVARCHAR(64) NOT NULL,
  [legal_adviser_id] NVARCHAR(64) NOT NULL,
  [subject] NVARCHAR(450) NOT NULL,
  [opinion_text] NVARCHAR(450) NOT NULL,
  [recommendation] NVARCHAR(450),
  [status] NVARCHAR(393) NOT NULL DEFAULT 'DRAFT' CHECK (status IN ('DRAFT','SUBMITTED','CLOSED')),
  [submitted_at] NVARCHAR(450),
  [closed_at] NVARCHAR(450),
  [created_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(393) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[legal_actions]'))
BEGIN
CREATE TABLE [dbo].[legal_actions] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [legal_case_id] NVARCHAR(64) NOT NULL,
  [legal_adviser_id] NVARCHAR(64) NOT NULL,
  [hearing_id] NVARCHAR(64),
  [action_type] NVARCHAR(450) NOT NULL,
  [title] NVARCHAR(450) NOT NULL,
  [description] NVARCHAR(450) NOT NULL,
  [due_date] NVARCHAR(393),
  [status] NVARCHAR(393) NOT NULL DEFAULT 'OPEN' CHECK (status IN ('OPEN','IN_PROGRESS','COMPLETED','CANCELLED')),
  [progress_percentage] BIGINT NOT NULL DEFAULT 0 CHECK (progress_percentage BETWEEN 0 AND 100),
  [completed_at] NVARCHAR(450),
  [created_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[compliance_obligations]'))
BEGIN
CREATE TABLE [dbo].[compliance_obligations] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [compliance_number] NVARCHAR(450) NOT NULL UNIQUE,
  [organization_id] NVARCHAR(64) NOT NULL,
  [jurisdiction_id] NVARCHAR(64) NOT NULL,
  [legal_case_id] NVARCHAR(64) NOT NULL,
  [source_type] NVARCHAR(450) NOT NULL CHECK (source_type IN ('COURT_ORDER','COMMISSION_ORDER','NOTICE','DIRECTION','OTHER')),
  [source_reference] NVARCHAR(450),
  [title] NVARCHAR(450) NOT NULL,
  [description] NVARCHAR(450) NOT NULL,
  [responsible_authority] NVARCHAR(450),
  [obligated_party_name] NVARCHAR(450) NOT NULL,
  [obligated_party_reference] NVARCHAR(450),
  [obligated_party_key] NVARCHAR(262) NOT NULL,
  [due_date] NVARCHAR(361) NOT NULL,
  [priority] NVARCHAR(450) NOT NULL DEFAULT 'NORMAL' CHECK (priority IN ('NORMAL','HIGH','CRITICAL')),
  [status] NVARCHAR(262) NOT NULL DEFAULT 'OPEN' CHECK (status IN ('OPEN','IN_PROGRESS','PARTIALLY_COMPLIED','COMPLIED','OVERDUE','ESCALATED','CLOSED','CANCELLED')),
  [escalation_level] BIGINT NOT NULL DEFAULT 0 CHECK (escalation_level >= 0),
  [repeat_defaulter_count] BIGINT NOT NULL DEFAULT 0 CHECK (repeat_defaulter_count >= 0),
  [is_repeat_defaulter] BIGINT NOT NULL DEFAULT 0 CHECK (is_repeat_defaulter IN (0,1)),
  [is_critical] BIGINT NOT NULL DEFAULT 0 CHECK (is_critical IN (0,1)),
  [contempt_candidate] BIGINT NOT NULL DEFAULT 0 CHECK (contempt_candidate IN (0,1)),
  [contempt_review_status] NVARCHAR(450) NOT NULL DEFAULT 'NOT_FLAGGED' CHECK (contempt_review_status IN ('NOT_FLAGGED','FLAGGED','UNDER_REVIEW','CONFIRMED','DISMISSED')),
  [contempt_reason] NVARCHAR(450),
  [closed_at] NVARCHAR(450),
  [closure_note] NVARCHAR(450),
  [created_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [created_at] NVARCHAR(262) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[compliance_action_taken_reports]'))
BEGIN
CREATE TABLE [dbo].[compliance_action_taken_reports] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [obligation_id] NVARCHAR(64) NOT NULL,
  [report_number] NVARCHAR(450) NOT NULL UNIQUE,
  [report_text] NVARCHAR(450) NOT NULL,
  [compliance_result] NVARCHAR(450) NOT NULL CHECK (compliance_result IN ('COMPLIED','PARTIAL','NOT_COMPLIED')),
  [status] NVARCHAR(393) NOT NULL DEFAULT 'SUBMITTED' CHECK (status IN ('SUBMITTED','ACCEPTED','REJECTED','NEEDS_MORE_INFO')),
  [supporting_document_id] NVARCHAR(64),
  [submitted_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [submitted_at] NVARCHAR(393) NOT NULL DEFAULT SYSUTCDATETIME(),
  [reviewed_by_internal_user_id] NVARCHAR(64),
  [reviewed_at] NVARCHAR(450),
  [reviewer_note] NVARCHAR(450),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[compliance_events]'))
BEGIN
CREATE TABLE [dbo].[compliance_events] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [obligation_id] NVARCHAR(64) NOT NULL,
  [event_type] NVARCHAR(450) NOT NULL,
  [message] NVARCHAR(450) NOT NULL,
  [actor_internal_user_id] NVARCHAR(64),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[compliance_reminders]'))
BEGIN
CREATE TABLE [dbo].[compliance_reminders] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [obligation_id] NVARCHAR(64) NOT NULL,
  [reminder_type] NVARCHAR(425) NOT NULL CHECK (reminder_type IN ('DUE_SOON','OVERDUE','ESCALATION')),
  [reminder_day] NVARCHAR(425) NOT NULL,
  [recipient_count] BIGINT NOT NULL DEFAULT 0 CHECK (recipient_count >= 0),
  [queued_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  UNIQUE (obligation_id, reminder_type, reminder_day)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[compliance_rules]'))
BEGIN
CREATE TABLE [dbo].[compliance_rules] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [organization_id] NVARCHAR(64) NOT NULL,
  [rule_key] NVARCHAR(450) NOT NULL,
  [int_value] BIGINT NOT NULL,
  [updated_by_internal_user_id] NVARCHAR(64),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  UNIQUE (organization_id, rule_key)
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[case_file_movements]'))
BEGIN
CREATE TABLE [dbo].[case_file_movements] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [file_reference] NVARCHAR(450) NOT NULL,
  [grievance_id] NVARCHAR(64),
  [legal_case_id] NVARCHAR(64),
  [organization_id] NVARCHAR(64) NOT NULL,
  [from_jurisdiction_id] NVARCHAR(64),
  [to_jurisdiction_id] NVARCHAR(64),
  [from_section] NVARCHAR(450),
  [to_section] NVARCHAR(450) NOT NULL,
  [from_user_id] NVARCHAR(64),
  [to_user_id] NVARCHAR(64),
  [current_holder_user_id] NVARCHAR(64),
  [status] NVARCHAR(361) NOT NULL DEFAULT 'DISPATCHED' CHECK (status IN ('DISPATCHED','IN_TRANSIT','RECEIVED','RETURNED','CLOSED')),
  [purpose] NVARCHAR(450) NOT NULL,
  [remarks] NVARCHAR(450),
  [dispatched_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [dispatched_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [received_by_internal_user_id] NVARCHAR(64),
  [received_at] NVARCHAR(450),
  [created_at] NVARCHAR(361) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[report_schedules]'))
BEGIN
CREATE TABLE [dbo].[report_schedules] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [organization_id] NVARCHAR(64) NOT NULL,
  [name] NVARCHAR(450) NOT NULL,
  [report_type] NVARCHAR(450) NOT NULL CHECK (report_type IN ('CASES','MIS')),
  [format] NVARCHAR(450) NOT NULL CHECK (format IN ('CSV','XLSX','PDF')),
  [frequency] NVARCHAR(450) NOT NULL CHECK (frequency IN ('DAILY','WEEKLY','MONTHLY')),
  [filters_json] NVARCHAR(450),
  [recipient_emails] NVARCHAR(450) NOT NULL,
  [is_active] BIGINT NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)),
  [last_run_at] NVARCHAR(450),
  [next_run_at] NVARCHAR(450) NOT NULL,
  [created_by_internal_user_id] NVARCHAR(64) NOT NULL,
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME(),
  [updated_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[case_activity]'))
BEGIN
CREATE TABLE [dbo].[case_activity] (
  [id] NVARCHAR(64) PRIMARY KEY,
  [legal_case_id] NVARCHAR(64) NOT NULL,
  [event_type] NVARCHAR(450) NOT NULL,
  [message] NVARCHAR(450) NOT NULL,
  [actor_internal_user_id] NVARCHAR(64),
  [created_at] NVARCHAR(450) NOT NULL DEFAULT SYSUTCDATETIME()
);
END;

-- Indexes before foreign keys so the key-width budget is fixed by the time constraints are validated.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_jurisdiction_parent' AND object_id = OBJECT_ID(N'[dbo].[jurisdiction_units]'))
CREATE NONCLUSTERED INDEX [ix_jurisdiction_parent] ON [dbo].[jurisdiction_units] ([parent_id], [is_active]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_users_scope' AND object_id = OBJECT_ID(N'[dbo].[users]'))
CREATE NONCLUSTERED INDEX [ix_users_scope] ON [dbo].[users] ([jurisdiction_id], [designation_id], [is_active]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_users_manager' AND object_id = OBJECT_ID(N'[dbo].[users]'))
CREATE NONCLUSTERED INDEX [ix_users_manager] ON [dbo].[users] ([manager_id], [is_active]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_categories_parent' AND object_id = OBJECT_ID(N'[dbo].[categories]'))
CREATE NONCLUSTERED INDEX [ix_categories_parent] ON [dbo].[categories] ([parent_id], [is_active]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_routing_match' AND object_id = OBJECT_ID(N'[dbo].[routing_rules]'))
CREATE NONCLUSTERED INDEX [ix_routing_match] ON [dbo].[routing_rules] ([organization_id], [jurisdiction_id], [category_id], [priority_id], [is_active], [weight]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_grievance_reference' AND object_id = OBJECT_ID(N'[dbo].[grievances]'))
CREATE NONCLUSTERED INDEX [ix_grievance_reference] ON [dbo].[grievances] ([reference_no]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_grievance_public_user' AND object_id = OBJECT_ID(N'[dbo].[grievances]'))
CREATE NONCLUSTERED INDEX [ix_grievance_public_user] ON [dbo].[grievances] ([public_user_id], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_grievance_scope_status' AND object_id = OBJECT_ID(N'[dbo].[grievances]'))
CREATE NONCLUSTERED INDEX [ix_grievance_scope_status] ON [dbo].[grievances] ([jurisdiction_id], [status], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_grievance_assignee' AND object_id = OBJECT_ID(N'[dbo].[grievances]'))
CREATE NONCLUSTERED INDEX [ix_grievance_assignee] ON [dbo].[grievances] ([current_assignee_id], [status], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_grievance_sla' AND object_id = OBJECT_ID(N'[dbo].[grievances]'))
CREATE NONCLUSTERED INDEX [ix_grievance_sla] ON [dbo].[grievances] ([status], [sla_due_at]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_history_case_date' AND object_id = OBJECT_ID(N'[dbo].[grievance_history]'))
CREATE NONCLUSTERED INDEX [ix_history_case_date] ON [dbo].[grievance_history] ([grievance_id], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_transfer_case_date' AND object_id = OBJECT_ID(N'[dbo].[grievance_transfers]'))
CREATE NONCLUSTERED INDEX [ix_transfer_case_date] ON [dbo].[grievance_transfers] ([grievance_id], [transferred_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_transfer_request_case_date' AND object_id = OBJECT_ID(N'[dbo].[grievance_transfer_requests]'))
CREATE NONCLUSTERED INDEX [ix_transfer_request_case_date] ON [dbo].[grievance_transfer_requests] ([grievance_id], [requested_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_transfer_request_approver' AND object_id = OBJECT_ID(N'[dbo].[grievance_transfer_requests]'))
CREATE NONCLUSTERED INDEX [ix_transfer_request_approver] ON [dbo].[grievance_transfer_requests] ([approver_id], [status], [requested_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ux_transfer_request_pending_case' AND object_id = OBJECT_ID(N'[dbo].[grievance_transfer_requests]'))
CREATE UNIQUE NONCLUSTERED INDEX [ux_transfer_request_pending_case] ON [dbo].[grievance_transfer_requests] ([grievance_id]) WHERE status='PENDING';

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_escalation_case_date' AND object_id = OBJECT_ID(N'[dbo].[grievance_escalations]'))
CREATE NONCLUSTERED INDEX [ix_escalation_case_date] ON [dbo].[grievance_escalations] ([grievance_id], [escalated_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_notifications_internal' AND object_id = OBJECT_ID(N'[dbo].[notifications]'))
CREATE NONCLUSTERED INDEX [ix_notifications_internal] ON [dbo].[notifications] ([recipient_internal_user_id], [read_at], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_notifications_public' AND object_id = OBJECT_ID(N'[dbo].[notifications]'))
CREATE NONCLUSTERED INDEX [ix_notifications_public] ON [dbo].[notifications] ([recipient_public_user_id], [read_at], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_audit_date' AND object_id = OBJECT_ID(N'[dbo].[audit_logs]'))
CREATE NONCLUSTERED INDEX [ix_audit_date] ON [dbo].[audit_logs] ([created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_case_activity_case_date' AND object_id = OBJECT_ID(N'[dbo].[case_activity]'))
CREATE NONCLUSTERED INDEX [ix_case_activity_case_date] ON [dbo].[case_activity] ([legal_case_id], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_cases_scope_status' AND object_id = OBJECT_ID(N'[dbo].[legal_cases]'))
CREATE NONCLUSTERED INDEX [ix_legal_cases_scope_status] ON [dbo].[legal_cases] ([jurisdiction_id], [status], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_cases_assignee_status' AND object_id = OBJECT_ID(N'[dbo].[legal_cases]'))
CREATE NONCLUSTERED INDEX [ix_legal_cases_assignee_status] ON [dbo].[legal_cases] ([current_assignee_id], [status], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_cases_grievance' AND object_id = OBJECT_ID(N'[dbo].[legal_cases]'))
CREATE NONCLUSTERED INDEX [ix_legal_cases_grievance] ON [dbo].[legal_cases] ([grievance_id]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_case_hearings_case_date' AND object_id = OBJECT_ID(N'[dbo].[case_hearings]'))
CREATE NONCLUSTERED INDEX [ix_case_hearings_case_date] ON [dbo].[case_hearings] ([legal_case_id], [scheduled_at]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_case_hearings_status_date' AND object_id = OBJECT_ID(N'[dbo].[case_hearings]'))
CREATE NONCLUSTERED INDEX [ix_case_hearings_status_date] ON [dbo].[case_hearings] ([status], [scheduled_at]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_case_proceedings_case_date' AND object_id = OBJECT_ID(N'[dbo].[case_proceedings]'))
CREATE NONCLUSTERED INDEX [ix_case_proceedings_case_date] ON [dbo].[case_proceedings] ([legal_case_id], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_case_orders_case_date' AND object_id = OBJECT_ID(N'[dbo].[case_orders]'))
CREATE NONCLUSTERED INDEX [ix_case_orders_case_date] ON [dbo].[case_orders] ([legal_case_id], [order_date] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_case_hearing_messages_hearing' AND object_id = OBJECT_ID(N'[dbo].[case_hearing_message_logs]'))
CREATE NONCLUSTERED INDEX [ix_case_hearing_messages_hearing] ON [dbo].[case_hearing_message_logs] ([hearing_id], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_notice_templates_org_type' AND object_id = OBJECT_ID(N'[dbo].[notice_templates]'))
CREATE NONCLUSTERED INDEX [ix_notice_templates_org_type] ON [dbo].[notice_templates] ([organization_id], [notice_type], [is_active]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_notices_scope_status' AND object_id = OBJECT_ID(N'[dbo].[legal_notices]'))
CREATE NONCLUSTERED INDEX [ix_legal_notices_scope_status] ON [dbo].[legal_notices] ([jurisdiction_id], [status], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_notices_type_date' AND object_id = OBJECT_ID(N'[dbo].[legal_notices]'))
CREATE NONCLUSTERED INDEX [ix_legal_notices_type_date] ON [dbo].[legal_notices] ([notice_type], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_notices_case' AND object_id = OBJECT_ID(N'[dbo].[legal_notices]'))
CREATE NONCLUSTERED INDEX [ix_legal_notices_case] ON [dbo].[legal_notices] ([legal_case_id], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_notices_grievance' AND object_id = OBJECT_ID(N'[dbo].[legal_notices]'))
CREATE NONCLUSTERED INDEX [ix_legal_notices_grievance] ON [dbo].[legal_notices] ([grievance_id], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_notices_hearing' AND object_id = OBJECT_ID(N'[dbo].[legal_notices]'))
CREATE NONCLUSTERED INDEX [ix_legal_notices_hearing] ON [dbo].[legal_notices] ([hearing_id], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_notice_recipients_notice' AND object_id = OBJECT_ID(N'[dbo].[notice_recipients]'))
CREATE NONCLUSTERED INDEX [ix_notice_recipients_notice] ON [dbo].[notice_recipients] ([notice_id], [status]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_notice_deliveries_recipient' AND object_id = OBJECT_ID(N'[dbo].[notice_deliveries]'))
CREATE NONCLUSTERED INDEX [ix_notice_deliveries_recipient] ON [dbo].[notice_deliveries] ([notice_recipient_id], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_notice_deliveries_status' AND object_id = OBJECT_ID(N'[dbo].[notice_deliveries]'))
CREATE NONCLUSTERED INDEX [ix_notice_deliveries_status] ON [dbo].[notice_deliveries] ([status], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_documents_scope_category' AND object_id = OBJECT_ID(N'[dbo].[legal_documents]'))
CREATE NONCLUSTERED INDEX [ix_legal_documents_scope_category] ON [dbo].[legal_documents] ([jurisdiction_id], [category], [status], [updated_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_documents_case' AND object_id = OBJECT_ID(N'[dbo].[legal_documents]'))
CREATE NONCLUSTERED INDEX [ix_legal_documents_case] ON [dbo].[legal_documents] ([legal_case_id], [updated_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_documents_grievance' AND object_id = OBJECT_ID(N'[dbo].[legal_documents]'))
CREATE NONCLUSTERED INDEX [ix_legal_documents_grievance] ON [dbo].[legal_documents] ([grievance_id], [updated_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_documents_hearing' AND object_id = OBJECT_ID(N'[dbo].[legal_documents]'))
CREATE NONCLUSTERED INDEX [ix_legal_documents_hearing] ON [dbo].[legal_documents] ([hearing_id], [updated_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_documents_notice' AND object_id = OBJECT_ID(N'[dbo].[legal_documents]'))
CREATE NONCLUSTERED INDEX [ix_legal_documents_notice] ON [dbo].[legal_documents] ([notice_id], [updated_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_documents_current_version' AND object_id = OBJECT_ID(N'[dbo].[legal_documents]'))
CREATE NONCLUSTERED INDEX [ix_legal_documents_current_version] ON [dbo].[legal_documents] ([current_version_id]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_document_versions_document' AND object_id = OBJECT_ID(N'[dbo].[legal_document_versions]'))
CREATE NONCLUSTERED INDEX [ix_legal_document_versions_document] ON [dbo].[legal_document_versions] ([document_id], [version_number] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_advisers_org_scope' AND object_id = OBJECT_ID(N'[dbo].[legal_advisers]'))
CREATE NONCLUSTERED INDEX [ix_legal_advisers_org_scope] ON [dbo].[legal_advisers] ([organization_id], [jurisdiction_id], [adviser_type], [is_active], [name]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_advisers_user' AND object_id = OBJECT_ID(N'[dbo].[legal_advisers]'))
CREATE NONCLUSTERED INDEX [ix_legal_advisers_user] ON [dbo].[legal_advisers] ([user_id], [is_active]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_case_adviser_case_status' AND object_id = OBJECT_ID(N'[dbo].[legal_case_adviser_assignments]'))
CREATE NONCLUSTERED INDEX [ix_legal_case_adviser_case_status] ON [dbo].[legal_case_adviser_assignments] ([legal_case_id], [status], [updated_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_case_adviser_adviser_status' AND object_id = OBJECT_ID(N'[dbo].[legal_case_adviser_assignments]'))
CREATE NONCLUSTERED INDEX [ix_legal_case_adviser_adviser_status] ON [dbo].[legal_case_adviser_assignments] ([legal_adviser_id], [status], [updated_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_adviser_progress_assignment' AND object_id = OBJECT_ID(N'[dbo].[legal_adviser_progress_updates]'))
CREATE NONCLUSTERED INDEX [ix_legal_adviser_progress_assignment] ON [dbo].[legal_adviser_progress_updates] ([assignment_id], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_opinions_case_status' AND object_id = OBJECT_ID(N'[dbo].[legal_opinions]'))
CREATE NONCLUSTERED INDEX [ix_legal_opinions_case_status] ON [dbo].[legal_opinions] ([legal_case_id], [status], [updated_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_opinions_adviser' AND object_id = OBJECT_ID(N'[dbo].[legal_opinions]'))
CREATE NONCLUSTERED INDEX [ix_legal_opinions_adviser] ON [dbo].[legal_opinions] ([legal_adviser_id], [status], [updated_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_actions_case_status' AND object_id = OBJECT_ID(N'[dbo].[legal_actions]'))
CREATE NONCLUSTERED INDEX [ix_legal_actions_case_status] ON [dbo].[legal_actions] ([legal_case_id], [status], [due_date]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_actions_adviser_status' AND object_id = OBJECT_ID(N'[dbo].[legal_actions]'))
CREATE NONCLUSTERED INDEX [ix_legal_actions_adviser_status] ON [dbo].[legal_actions] ([legal_adviser_id], [status], [due_date]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_legal_actions_hearing' AND object_id = OBJECT_ID(N'[dbo].[legal_actions]'))
CREATE NONCLUSTERED INDEX [ix_legal_actions_hearing] ON [dbo].[legal_actions] ([hearing_id]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_compliance_org_scope_due' AND object_id = OBJECT_ID(N'[dbo].[compliance_obligations]'))
CREATE NONCLUSTERED INDEX [ix_compliance_org_scope_due] ON [dbo].[compliance_obligations] ([organization_id], [jurisdiction_id], [status], [due_date]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_compliance_case_status' AND object_id = OBJECT_ID(N'[dbo].[compliance_obligations]'))
CREATE NONCLUSTERED INDEX [ix_compliance_case_status] ON [dbo].[compliance_obligations] ([legal_case_id], [status], [due_date]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_compliance_party_history' AND object_id = OBJECT_ID(N'[dbo].[compliance_obligations]'))
CREATE NONCLUSTERED INDEX [ix_compliance_party_history] ON [dbo].[compliance_obligations] ([organization_id], [obligated_party_key], [status], [created_at]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_compliance_atr_obligation_status' AND object_id = OBJECT_ID(N'[dbo].[compliance_action_taken_reports]'))
CREATE NONCLUSTERED INDEX [ix_compliance_atr_obligation_status] ON [dbo].[compliance_action_taken_reports] ([obligation_id], [status], [submitted_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_compliance_events_obligation_created' AND object_id = OBJECT_ID(N'[dbo].[compliance_events]'))
CREATE NONCLUSTERED INDEX [ix_compliance_events_obligation_created] ON [dbo].[compliance_events] ([obligation_id], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_compliance_reminder_due' AND object_id = OBJECT_ID(N'[dbo].[compliance_reminders]'))
CREATE NONCLUSTERED INDEX [ix_compliance_reminder_due] ON [dbo].[compliance_reminders] ([reminder_type], [reminder_day]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_compliance_rules_org' AND object_id = OBJECT_ID(N'[dbo].[compliance_rules]'))
CREATE NONCLUSTERED INDEX [ix_compliance_rules_org] ON [dbo].[compliance_rules] ([organization_id], [rule_key]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_file_movements_grievance' AND object_id = OBJECT_ID(N'[dbo].[case_file_movements]'))
CREATE NONCLUSTERED INDEX [ix_file_movements_grievance] ON [dbo].[case_file_movements] ([grievance_id], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_file_movements_case' AND object_id = OBJECT_ID(N'[dbo].[case_file_movements]'))
CREATE NONCLUSTERED INDEX [ix_file_movements_case] ON [dbo].[case_file_movements] ([legal_case_id], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_file_movements_holder' AND object_id = OBJECT_ID(N'[dbo].[case_file_movements]'))
CREATE NONCLUSTERED INDEX [ix_file_movements_holder] ON [dbo].[case_file_movements] ([organization_id], [current_holder_user_id], [status], [created_at] DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_report_schedules_org_next' AND object_id = OBJECT_ID(N'[dbo].[report_schedules]'))
CREATE NONCLUSTERED INDEX [ix_report_schedules_org_next] ON [dbo].[report_schedules] ([organization_id], [is_active], [next_run_at]);

-- Foreign keys last: every table exists, and mutual references between tables are legal here.
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_jurisdiction_units_organizations')
ALTER TABLE [dbo].[jurisdiction_units] ADD CONSTRAINT [FK_jurisdiction_units_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_jurisdiction_units_jurisdiction_units')
ALTER TABLE [dbo].[jurisdiction_units] ADD CONSTRAINT [FK_jurisdiction_units_jurisdiction_units] FOREIGN KEY (parent_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_designations_organizations')
ALTER TABLE [dbo].[designations] ADD CONSTRAINT [FK_designations_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_designations_designations')
ALTER TABLE [dbo].[designations] ADD CONSTRAINT [FK_designations_designations] FOREIGN KEY (manager_designation_id) REFERENCES [dbo].[designations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_users_organizations')
ALTER TABLE [dbo].[users] ADD CONSTRAINT [FK_users_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_users_jurisdiction_units')
ALTER TABLE [dbo].[users] ADD CONSTRAINT [FK_users_jurisdiction_units] FOREIGN KEY (jurisdiction_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_users_designations')
ALTER TABLE [dbo].[users] ADD CONSTRAINT [FK_users_designations] FOREIGN KEY (designation_id) REFERENCES [dbo].[designations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_users_users')
ALTER TABLE [dbo].[users] ADD CONSTRAINT [FK_users_users] FOREIGN KEY (manager_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_roles_organizations')
ALTER TABLE [dbo].[roles] ADD CONSTRAINT [FK_roles_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_user_roles_users')
ALTER TABLE [dbo].[user_roles] ADD CONSTRAINT [FK_user_roles_users] FOREIGN KEY (user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_user_roles_roles')
ALTER TABLE [dbo].[user_roles] ADD CONSTRAINT [FK_user_roles_roles] FOREIGN KEY (role_id) REFERENCES [dbo].[roles] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_role_permissions_roles')
ALTER TABLE [dbo].[role_permissions] ADD CONSTRAINT [FK_role_permissions_roles] FOREIGN KEY (role_id) REFERENCES [dbo].[roles] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_role_permissions_permissions')
ALTER TABLE [dbo].[role_permissions] ADD CONSTRAINT [FK_role_permissions_permissions] FOREIGN KEY (permission_id) REFERENCES [dbo].[permissions] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_public_users_jurisdiction_units')
ALTER TABLE [dbo].[public_users] ADD CONSTRAINT [FK_public_users_jurisdiction_units] FOREIGN KEY (district_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_categories_organizations')
ALTER TABLE [dbo].[categories] ADD CONSTRAINT [FK_categories_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_categories_categories')
ALTER TABLE [dbo].[categories] ADD CONSTRAINT [FK_categories_categories] FOREIGN KEY (parent_id) REFERENCES [dbo].[categories] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_priorities_organizations')
ALTER TABLE [dbo].[priorities] ADD CONSTRAINT [FK_priorities_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_routing_rules_organizations')
ALTER TABLE [dbo].[routing_rules] ADD CONSTRAINT [FK_routing_rules_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_routing_rules_jurisdiction_units')
ALTER TABLE [dbo].[routing_rules] ADD CONSTRAINT [FK_routing_rules_jurisdiction_units] FOREIGN KEY (jurisdiction_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_routing_rules_categories')
ALTER TABLE [dbo].[routing_rules] ADD CONSTRAINT [FK_routing_rules_categories] FOREIGN KEY (category_id) REFERENCES [dbo].[categories] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_routing_rules_priorities')
ALTER TABLE [dbo].[routing_rules] ADD CONSTRAINT [FK_routing_rules_priorities] FOREIGN KEY (priority_id) REFERENCES [dbo].[priorities] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_routing_rules_designations')
ALTER TABLE [dbo].[routing_rules] ADD CONSTRAINT [FK_routing_rules_designations] FOREIGN KEY (target_designation_id) REFERENCES [dbo].[designations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_routing_rules_roles')
ALTER TABLE [dbo].[routing_rules] ADD CONSTRAINT [FK_routing_rules_roles] FOREIGN KEY (target_role_id) REFERENCES [dbo].[roles] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_routing_rules_users')
ALTER TABLE [dbo].[routing_rules] ADD CONSTRAINT [FK_routing_rules_users] FOREIGN KEY (target_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievances_organizations')
ALTER TABLE [dbo].[grievances] ADD CONSTRAINT [FK_grievances_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievances_public_users')
ALTER TABLE [dbo].[grievances] ADD CONSTRAINT [FK_grievances_public_users] FOREIGN KEY (public_user_id) REFERENCES [dbo].[public_users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievances_users')
ALTER TABLE [dbo].[grievances] ADD CONSTRAINT [FK_grievances_users] FOREIGN KEY (submitted_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievances_jurisdiction_units')
ALTER TABLE [dbo].[grievances] ADD CONSTRAINT [FK_grievances_jurisdiction_units] FOREIGN KEY (jurisdiction_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievances_categories')
ALTER TABLE [dbo].[grievances] ADD CONSTRAINT [FK_grievances_categories] FOREIGN KEY (category_id) REFERENCES [dbo].[categories] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievances_priorities')
ALTER TABLE [dbo].[grievances] ADD CONSTRAINT [FK_grievances_priorities] FOREIGN KEY (priority_id) REFERENCES [dbo].[priorities] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievances_users')
ALTER TABLE [dbo].[grievances] ADD CONSTRAINT [FK_grievances_users] FOREIGN KEY (current_assignee_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievances_designations')
ALTER TABLE [dbo].[grievances] ADD CONSTRAINT [FK_grievances_designations] FOREIGN KEY (current_designation_id) REFERENCES [dbo].[designations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_history_grievances')
ALTER TABLE [dbo].[grievance_history] ADD CONSTRAINT [FK_grievance_history_grievances] FOREIGN KEY (grievance_id) REFERENCES [dbo].[grievances] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_history_users')
ALTER TABLE [dbo].[grievance_history] ADD CONSTRAINT [FK_grievance_history_users] FOREIGN KEY (actor_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_history_public_users')
ALTER TABLE [dbo].[grievance_history] ADD CONSTRAINT [FK_grievance_history_public_users] FOREIGN KEY (actor_public_user_id) REFERENCES [dbo].[public_users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_remarks_grievances')
ALTER TABLE [dbo].[grievance_remarks] ADD CONSTRAINT [FK_grievance_remarks_grievances] FOREIGN KEY (grievance_id) REFERENCES [dbo].[grievances] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_remarks_users')
ALTER TABLE [dbo].[grievance_remarks] ADD CONSTRAINT [FK_grievance_remarks_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_remarks_public_users')
ALTER TABLE [dbo].[grievance_remarks] ADD CONSTRAINT [FK_grievance_remarks_public_users] FOREIGN KEY (created_by_public_user_id) REFERENCES [dbo].[public_users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfers_grievances')
ALTER TABLE [dbo].[grievance_transfers] ADD CONSTRAINT [FK_grievance_transfers_grievances] FOREIGN KEY (grievance_id) REFERENCES [dbo].[grievances] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfers_jurisdiction_units')
ALTER TABLE [dbo].[grievance_transfers] ADD CONSTRAINT [FK_grievance_transfers_jurisdiction_units] FOREIGN KEY (from_jurisdiction_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfers_jurisdiction_units')
ALTER TABLE [dbo].[grievance_transfers] ADD CONSTRAINT [FK_grievance_transfers_jurisdiction_units] FOREIGN KEY (to_jurisdiction_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfers_categories')
ALTER TABLE [dbo].[grievance_transfers] ADD CONSTRAINT [FK_grievance_transfers_categories] FOREIGN KEY (from_category_id) REFERENCES [dbo].[categories] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfers_categories')
ALTER TABLE [dbo].[grievance_transfers] ADD CONSTRAINT [FK_grievance_transfers_categories] FOREIGN KEY (to_category_id) REFERENCES [dbo].[categories] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfers_users')
ALTER TABLE [dbo].[grievance_transfers] ADD CONSTRAINT [FK_grievance_transfers_users] FOREIGN KEY (previous_assignee_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfers_users')
ALTER TABLE [dbo].[grievance_transfers] ADD CONSTRAINT [FK_grievance_transfers_users] FOREIGN KEY (new_assignee_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfers_designations')
ALTER TABLE [dbo].[grievance_transfers] ADD CONSTRAINT [FK_grievance_transfers_designations] FOREIGN KEY (target_designation_id) REFERENCES [dbo].[designations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfers_users')
ALTER TABLE [dbo].[grievance_transfers] ADD CONSTRAINT [FK_grievance_transfers_users] FOREIGN KEY (transferred_by) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfer_requests_grievances')
ALTER TABLE [dbo].[grievance_transfer_requests] ADD CONSTRAINT [FK_grievance_transfer_requests_grievances] FOREIGN KEY (grievance_id) REFERENCES [dbo].[grievances] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfer_requests_users')
ALTER TABLE [dbo].[grievance_transfer_requests] ADD CONSTRAINT [FK_grievance_transfer_requests_users] FOREIGN KEY (requested_by) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfer_requests_users')
ALTER TABLE [dbo].[grievance_transfer_requests] ADD CONSTRAINT [FK_grievance_transfer_requests_users] FOREIGN KEY (approver_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfer_requests_jurisdiction_units')
ALTER TABLE [dbo].[grievance_transfer_requests] ADD CONSTRAINT [FK_grievance_transfer_requests_jurisdiction_units] FOREIGN KEY (requested_to_jurisdiction_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfer_requests_categories')
ALTER TABLE [dbo].[grievance_transfer_requests] ADD CONSTRAINT [FK_grievance_transfer_requests_categories] FOREIGN KEY (requested_to_category_id) REFERENCES [dbo].[categories] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfer_requests_designations')
ALTER TABLE [dbo].[grievance_transfer_requests] ADD CONSTRAINT [FK_grievance_transfer_requests_designations] FOREIGN KEY (requested_target_designation_id) REFERENCES [dbo].[designations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfer_requests_users')
ALTER TABLE [dbo].[grievance_transfer_requests] ADD CONSTRAINT [FK_grievance_transfer_requests_users] FOREIGN KEY (decided_by) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_transfer_requests_users')
ALTER TABLE [dbo].[grievance_transfer_requests] ADD CONSTRAINT [FK_grievance_transfer_requests_users] FOREIGN KEY (selected_assignee_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_escalation_rules_organizations')
ALTER TABLE [dbo].[escalation_rules] ADD CONSTRAINT [FK_escalation_rules_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_escalation_rules_jurisdiction_units')
ALTER TABLE [dbo].[escalation_rules] ADD CONSTRAINT [FK_escalation_rules_jurisdiction_units] FOREIGN KEY (jurisdiction_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_escalation_rules_categories')
ALTER TABLE [dbo].[escalation_rules] ADD CONSTRAINT [FK_escalation_rules_categories] FOREIGN KEY (category_id) REFERENCES [dbo].[categories] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_escalation_rules_priorities')
ALTER TABLE [dbo].[escalation_rules] ADD CONSTRAINT [FK_escalation_rules_priorities] FOREIGN KEY (priority_id) REFERENCES [dbo].[priorities] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_escalation_rules_designations')
ALTER TABLE [dbo].[escalation_rules] ADD CONSTRAINT [FK_escalation_rules_designations] FOREIGN KEY (target_designation_id) REFERENCES [dbo].[designations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_escalation_rules_roles')
ALTER TABLE [dbo].[escalation_rules] ADD CONSTRAINT [FK_escalation_rules_roles] FOREIGN KEY (target_role_id) REFERENCES [dbo].[roles] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_escalation_rules_users')
ALTER TABLE [dbo].[escalation_rules] ADD CONSTRAINT [FK_escalation_rules_users] FOREIGN KEY (target_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_escalations_grievances')
ALTER TABLE [dbo].[grievance_escalations] ADD CONSTRAINT [FK_grievance_escalations_grievances] FOREIGN KEY (grievance_id) REFERENCES [dbo].[grievances] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_escalations_escalation_rules')
ALTER TABLE [dbo].[grievance_escalations] ADD CONSTRAINT [FK_grievance_escalations_escalation_rules] FOREIGN KEY (escalation_rule_id) REFERENCES [dbo].[escalation_rules] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_escalations_users')
ALTER TABLE [dbo].[grievance_escalations] ADD CONSTRAINT [FK_grievance_escalations_users] FOREIGN KEY (previous_assignee_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_escalations_users')
ALTER TABLE [dbo].[grievance_escalations] ADD CONSTRAINT [FK_grievance_escalations_users] FOREIGN KEY (new_assignee_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_grievance_escalations_users')
ALTER TABLE [dbo].[grievance_escalations] ADD CONSTRAINT [FK_grievance_escalations_users] FOREIGN KEY (escalated_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_documents_grievances')
ALTER TABLE [dbo].[documents] ADD CONSTRAINT [FK_documents_grievances] FOREIGN KEY (grievance_id) REFERENCES [dbo].[grievances] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_documents_users')
ALTER TABLE [dbo].[documents] ADD CONSTRAINT [FK_documents_users] FOREIGN KEY (uploaded_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_documents_public_users')
ALTER TABLE [dbo].[documents] ADD CONSTRAINT [FK_documents_public_users] FOREIGN KEY (uploaded_by_public_user_id) REFERENCES [dbo].[public_users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_notification_templates_organizations')
ALTER TABLE [dbo].[notification_templates] ADD CONSTRAINT [FK_notification_templates_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_notifications_users')
ALTER TABLE [dbo].[notifications] ADD CONSTRAINT [FK_notifications_users] FOREIGN KEY (recipient_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_notifications_public_users')
ALTER TABLE [dbo].[notifications] ADD CONSTRAINT [FK_notifications_public_users] FOREIGN KEY (recipient_public_user_id) REFERENCES [dbo].[public_users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_notifications_grievances')
ALTER TABLE [dbo].[notifications] ADD CONSTRAINT [FK_notifications_grievances] FOREIGN KEY (grievance_id) REFERENCES [dbo].[grievances] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_notification_outbox_notifications')
ALTER TABLE [dbo].[notification_outbox] ADD CONSTRAINT [FK_notification_outbox_notifications] FOREIGN KEY (notification_id) REFERENCES [dbo].[notifications] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_refresh_tokens_users')
ALTER TABLE [dbo].[refresh_tokens] ADD CONSTRAINT [FK_refresh_tokens_users] FOREIGN KEY (internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_refresh_tokens_public_users')
ALTER TABLE [dbo].[refresh_tokens] ADD CONSTRAINT [FK_refresh_tokens_public_users] FOREIGN KEY (public_user_id) REFERENCES [dbo].[public_users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_refresh_tokens_refresh_tokens')
ALTER TABLE [dbo].[refresh_tokens] ADD CONSTRAINT [FK_refresh_tokens_refresh_tokens] FOREIGN KEY (replaced_by_token_id) REFERENCES [dbo].[refresh_tokens] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_audit_logs_users')
ALTER TABLE [dbo].[audit_logs] ADD CONSTRAINT [FK_audit_logs_users] FOREIGN KEY (internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_audit_logs_public_users')
ALTER TABLE [dbo].[audit_logs] ADD CONSTRAINT [FK_audit_logs_public_users] FOREIGN KEY (public_user_id) REFERENCES [dbo].[public_users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_system_settings_users')
ALTER TABLE [dbo].[system_settings] ADD CONSTRAINT [FK_system_settings_users] FOREIGN KEY (updated_by) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_activity_legal_cases')
ALTER TABLE [dbo].[case_activity] ADD CONSTRAINT [FK_case_activity_legal_cases] FOREIGN KEY (legal_case_id) REFERENCES [dbo].[legal_cases] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_activity_users')
ALTER TABLE [dbo].[case_activity] ADD CONSTRAINT [FK_case_activity_users] FOREIGN KEY (actor_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_cases_organizations')
ALTER TABLE [dbo].[legal_cases] ADD CONSTRAINT [FK_legal_cases_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_cases_grievances')
ALTER TABLE [dbo].[legal_cases] ADD CONSTRAINT [FK_legal_cases_grievances] FOREIGN KEY (grievance_id) REFERENCES [dbo].[grievances] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_cases_jurisdiction_units')
ALTER TABLE [dbo].[legal_cases] ADD CONSTRAINT [FK_legal_cases_jurisdiction_units] FOREIGN KEY (jurisdiction_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_cases_users')
ALTER TABLE [dbo].[legal_cases] ADD CONSTRAINT [FK_legal_cases_users] FOREIGN KEY (current_assignee_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_cases_users')
ALTER TABLE [dbo].[legal_cases] ADD CONSTRAINT [FK_legal_cases_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_hearings_legal_cases')
ALTER TABLE [dbo].[case_hearings] ADD CONSTRAINT [FK_case_hearings_legal_cases] FOREIGN KEY (legal_case_id) REFERENCES [dbo].[legal_cases] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_hearings_users')
ALTER TABLE [dbo].[case_hearings] ADD CONSTRAINT [FK_case_hearings_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_hearings_users')
ALTER TABLE [dbo].[case_hearings] ADD CONSTRAINT [FK_case_hearings_users] FOREIGN KEY (updated_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_proceedings_legal_cases')
ALTER TABLE [dbo].[case_proceedings] ADD CONSTRAINT [FK_case_proceedings_legal_cases] FOREIGN KEY (legal_case_id) REFERENCES [dbo].[legal_cases] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_proceedings_case_hearings')
ALTER TABLE [dbo].[case_proceedings] ADD CONSTRAINT [FK_case_proceedings_case_hearings] FOREIGN KEY (hearing_id) REFERENCES [dbo].[case_hearings] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_proceedings_users')
ALTER TABLE [dbo].[case_proceedings] ADD CONSTRAINT [FK_case_proceedings_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_orders_legal_cases')
ALTER TABLE [dbo].[case_orders] ADD CONSTRAINT [FK_case_orders_legal_cases] FOREIGN KEY (legal_case_id) REFERENCES [dbo].[legal_cases] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_orders_case_hearings')
ALTER TABLE [dbo].[case_orders] ADD CONSTRAINT [FK_case_orders_case_hearings] FOREIGN KEY (hearing_id) REFERENCES [dbo].[case_hearings] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_orders_users')
ALTER TABLE [dbo].[case_orders] ADD CONSTRAINT [FK_case_orders_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_hearing_message_logs_case_hearings')
ALTER TABLE [dbo].[case_hearing_message_logs] ADD CONSTRAINT [FK_case_hearing_message_logs_case_hearings] FOREIGN KEY (hearing_id) REFERENCES [dbo].[case_hearings] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_hearing_message_logs_users')
ALTER TABLE [dbo].[case_hearing_message_logs] ADD CONSTRAINT [FK_case_hearing_message_logs_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_notice_templates_organizations')
ALTER TABLE [dbo].[notice_templates] ADD CONSTRAINT [FK_notice_templates_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_notice_templates_users')
ALTER TABLE [dbo].[notice_templates] ADD CONSTRAINT [FK_notice_templates_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_notices_organizations')
ALTER TABLE [dbo].[legal_notices] ADD CONSTRAINT [FK_legal_notices_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_notices_jurisdiction_units')
ALTER TABLE [dbo].[legal_notices] ADD CONSTRAINT [FK_legal_notices_jurisdiction_units] FOREIGN KEY (jurisdiction_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_notices_notice_templates')
ALTER TABLE [dbo].[legal_notices] ADD CONSTRAINT [FK_legal_notices_notice_templates] FOREIGN KEY (template_id) REFERENCES [dbo].[notice_templates] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_notices_legal_cases')
ALTER TABLE [dbo].[legal_notices] ADD CONSTRAINT [FK_legal_notices_legal_cases] FOREIGN KEY (legal_case_id) REFERENCES [dbo].[legal_cases] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_notices_grievances')
ALTER TABLE [dbo].[legal_notices] ADD CONSTRAINT [FK_legal_notices_grievances] FOREIGN KEY (grievance_id) REFERENCES [dbo].[grievances] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_notices_case_hearings')
ALTER TABLE [dbo].[legal_notices] ADD CONSTRAINT [FK_legal_notices_case_hearings] FOREIGN KEY (hearing_id) REFERENCES [dbo].[case_hearings] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_notices_users')
ALTER TABLE [dbo].[legal_notices] ADD CONSTRAINT [FK_legal_notices_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_notice_recipients_legal_notices')
ALTER TABLE [dbo].[notice_recipients] ADD CONSTRAINT [FK_notice_recipients_legal_notices] FOREIGN KEY (notice_id) REFERENCES [dbo].[legal_notices] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_notice_deliveries_notice_recipients')
ALTER TABLE [dbo].[notice_deliveries] ADD CONSTRAINT [FK_notice_deliveries_notice_recipients] FOREIGN KEY (notice_recipient_id) REFERENCES [dbo].[notice_recipients] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_notice_deliveries_users')
ALTER TABLE [dbo].[notice_deliveries] ADD CONSTRAINT [FK_notice_deliveries_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_documents_organizations')
ALTER TABLE [dbo].[legal_documents] ADD CONSTRAINT [FK_legal_documents_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_documents_jurisdiction_units')
ALTER TABLE [dbo].[legal_documents] ADD CONSTRAINT [FK_legal_documents_jurisdiction_units] FOREIGN KEY (jurisdiction_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_documents_grievances')
ALTER TABLE [dbo].[legal_documents] ADD CONSTRAINT [FK_legal_documents_grievances] FOREIGN KEY (grievance_id) REFERENCES [dbo].[grievances] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_documents_legal_cases')
ALTER TABLE [dbo].[legal_documents] ADD CONSTRAINT [FK_legal_documents_legal_cases] FOREIGN KEY (legal_case_id) REFERENCES [dbo].[legal_cases] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_documents_case_hearings')
ALTER TABLE [dbo].[legal_documents] ADD CONSTRAINT [FK_legal_documents_case_hearings] FOREIGN KEY (hearing_id) REFERENCES [dbo].[case_hearings] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_documents_legal_notices')
ALTER TABLE [dbo].[legal_documents] ADD CONSTRAINT [FK_legal_documents_legal_notices] FOREIGN KEY (notice_id) REFERENCES [dbo].[legal_notices] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_documents_users')
ALTER TABLE [dbo].[legal_documents] ADD CONSTRAINT [FK_legal_documents_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_document_versions_legal_documents')
ALTER TABLE [dbo].[legal_document_versions] ADD CONSTRAINT [FK_legal_document_versions_legal_documents] FOREIGN KEY (document_id) REFERENCES [dbo].[legal_documents] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_document_versions_users')
ALTER TABLE [dbo].[legal_document_versions] ADD CONSTRAINT [FK_legal_document_versions_users] FOREIGN KEY (uploaded_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_advisers_organizations')
ALTER TABLE [dbo].[legal_advisers] ADD CONSTRAINT [FK_legal_advisers_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_advisers_jurisdiction_units')
ALTER TABLE [dbo].[legal_advisers] ADD CONSTRAINT [FK_legal_advisers_jurisdiction_units] FOREIGN KEY (jurisdiction_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_advisers_users')
ALTER TABLE [dbo].[legal_advisers] ADD CONSTRAINT [FK_legal_advisers_users] FOREIGN KEY (user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_advisers_users')
ALTER TABLE [dbo].[legal_advisers] ADD CONSTRAINT [FK_legal_advisers_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_case_adviser_assignments_legal_cases')
ALTER TABLE [dbo].[legal_case_adviser_assignments] ADD CONSTRAINT [FK_legal_case_adviser_assignments_legal_cases] FOREIGN KEY (legal_case_id) REFERENCES [dbo].[legal_cases] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_case_adviser_assignments_legal_advisers')
ALTER TABLE [dbo].[legal_case_adviser_assignments] ADD CONSTRAINT [FK_legal_case_adviser_assignments_legal_advisers] FOREIGN KEY (legal_adviser_id) REFERENCES [dbo].[legal_advisers] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_case_adviser_assignments_users')
ALTER TABLE [dbo].[legal_case_adviser_assignments] ADD CONSTRAINT [FK_legal_case_adviser_assignments_users] FOREIGN KEY (assigned_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_adviser_progress_updates_legal_case_adviser_assignments')
ALTER TABLE [dbo].[legal_adviser_progress_updates] ADD CONSTRAINT [FK_legal_adviser_progress_updates_legal_case_adviser_assignments] FOREIGN KEY (assignment_id) REFERENCES [dbo].[legal_case_adviser_assignments] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_adviser_progress_updates_users')
ALTER TABLE [dbo].[legal_adviser_progress_updates] ADD CONSTRAINT [FK_legal_adviser_progress_updates_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_opinions_legal_cases')
ALTER TABLE [dbo].[legal_opinions] ADD CONSTRAINT [FK_legal_opinions_legal_cases] FOREIGN KEY (legal_case_id) REFERENCES [dbo].[legal_cases] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_opinions_legal_advisers')
ALTER TABLE [dbo].[legal_opinions] ADD CONSTRAINT [FK_legal_opinions_legal_advisers] FOREIGN KEY (legal_adviser_id) REFERENCES [dbo].[legal_advisers] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_opinions_users')
ALTER TABLE [dbo].[legal_opinions] ADD CONSTRAINT [FK_legal_opinions_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_actions_legal_cases')
ALTER TABLE [dbo].[legal_actions] ADD CONSTRAINT [FK_legal_actions_legal_cases] FOREIGN KEY (legal_case_id) REFERENCES [dbo].[legal_cases] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_actions_legal_advisers')
ALTER TABLE [dbo].[legal_actions] ADD CONSTRAINT [FK_legal_actions_legal_advisers] FOREIGN KEY (legal_adviser_id) REFERENCES [dbo].[legal_advisers] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_actions_case_hearings')
ALTER TABLE [dbo].[legal_actions] ADD CONSTRAINT [FK_legal_actions_case_hearings] FOREIGN KEY (hearing_id) REFERENCES [dbo].[case_hearings] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_legal_actions_users')
ALTER TABLE [dbo].[legal_actions] ADD CONSTRAINT [FK_legal_actions_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_compliance_obligations_organizations')
ALTER TABLE [dbo].[compliance_obligations] ADD CONSTRAINT [FK_compliance_obligations_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_compliance_obligations_jurisdiction_units')
ALTER TABLE [dbo].[compliance_obligations] ADD CONSTRAINT [FK_compliance_obligations_jurisdiction_units] FOREIGN KEY (jurisdiction_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_compliance_obligations_legal_cases')
ALTER TABLE [dbo].[compliance_obligations] ADD CONSTRAINT [FK_compliance_obligations_legal_cases] FOREIGN KEY (legal_case_id) REFERENCES [dbo].[legal_cases] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_compliance_obligations_users')
ALTER TABLE [dbo].[compliance_obligations] ADD CONSTRAINT [FK_compliance_obligations_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_compliance_action_taken_reports_compliance_obligations')
ALTER TABLE [dbo].[compliance_action_taken_reports] ADD CONSTRAINT [FK_compliance_action_taken_reports_compliance_obligations] FOREIGN KEY (obligation_id) REFERENCES [dbo].[compliance_obligations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_compliance_action_taken_reports_legal_documents')
ALTER TABLE [dbo].[compliance_action_taken_reports] ADD CONSTRAINT [FK_compliance_action_taken_reports_legal_documents] FOREIGN KEY (supporting_document_id) REFERENCES [dbo].[legal_documents] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_compliance_action_taken_reports_users')
ALTER TABLE [dbo].[compliance_action_taken_reports] ADD CONSTRAINT [FK_compliance_action_taken_reports_users] FOREIGN KEY (submitted_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_compliance_action_taken_reports_users')
ALTER TABLE [dbo].[compliance_action_taken_reports] ADD CONSTRAINT [FK_compliance_action_taken_reports_users] FOREIGN KEY (reviewed_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_compliance_events_compliance_obligations')
ALTER TABLE [dbo].[compliance_events] ADD CONSTRAINT [FK_compliance_events_compliance_obligations] FOREIGN KEY (obligation_id) REFERENCES [dbo].[compliance_obligations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_compliance_events_users')
ALTER TABLE [dbo].[compliance_events] ADD CONSTRAINT [FK_compliance_events_users] FOREIGN KEY (actor_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_compliance_reminders_compliance_obligations')
ALTER TABLE [dbo].[compliance_reminders] ADD CONSTRAINT [FK_compliance_reminders_compliance_obligations] FOREIGN KEY (obligation_id) REFERENCES [dbo].[compliance_obligations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_compliance_rules_organizations')
ALTER TABLE [dbo].[compliance_rules] ADD CONSTRAINT [FK_compliance_rules_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_compliance_rules_users')
ALTER TABLE [dbo].[compliance_rules] ADD CONSTRAINT [FK_compliance_rules_users] FOREIGN KEY (updated_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_file_movements_grievances')
ALTER TABLE [dbo].[case_file_movements] ADD CONSTRAINT [FK_case_file_movements_grievances] FOREIGN KEY (grievance_id) REFERENCES [dbo].[grievances] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_file_movements_legal_cases')
ALTER TABLE [dbo].[case_file_movements] ADD CONSTRAINT [FK_case_file_movements_legal_cases] FOREIGN KEY (legal_case_id) REFERENCES [dbo].[legal_cases] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_file_movements_organizations')
ALTER TABLE [dbo].[case_file_movements] ADD CONSTRAINT [FK_case_file_movements_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_file_movements_jurisdiction_units')
ALTER TABLE [dbo].[case_file_movements] ADD CONSTRAINT [FK_case_file_movements_jurisdiction_units] FOREIGN KEY (from_jurisdiction_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_file_movements_jurisdiction_units')
ALTER TABLE [dbo].[case_file_movements] ADD CONSTRAINT [FK_case_file_movements_jurisdiction_units] FOREIGN KEY (to_jurisdiction_id) REFERENCES [dbo].[jurisdiction_units] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_file_movements_users')
ALTER TABLE [dbo].[case_file_movements] ADD CONSTRAINT [FK_case_file_movements_users] FOREIGN KEY (from_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_file_movements_users')
ALTER TABLE [dbo].[case_file_movements] ADD CONSTRAINT [FK_case_file_movements_users] FOREIGN KEY (to_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_file_movements_users')
ALTER TABLE [dbo].[case_file_movements] ADD CONSTRAINT [FK_case_file_movements_users] FOREIGN KEY (current_holder_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_file_movements_users')
ALTER TABLE [dbo].[case_file_movements] ADD CONSTRAINT [FK_case_file_movements_users] FOREIGN KEY (dispatched_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_case_file_movements_users')
ALTER TABLE [dbo].[case_file_movements] ADD CONSTRAINT [FK_case_file_movements_users] FOREIGN KEY (received_by_internal_user_id) REFERENCES [dbo].[users] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_report_schedules_organizations')
ALTER TABLE [dbo].[report_schedules] ADD CONSTRAINT [FK_report_schedules_organizations] FOREIGN KEY (organization_id) REFERENCES [dbo].[organizations] (id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_report_schedules_users')
ALTER TABLE [dbo].[report_schedules] ADD CONSTRAINT [FK_report_schedules_users] FOREIGN KEY (created_by_internal_user_id) REFERENCES [dbo].[users] (id);
