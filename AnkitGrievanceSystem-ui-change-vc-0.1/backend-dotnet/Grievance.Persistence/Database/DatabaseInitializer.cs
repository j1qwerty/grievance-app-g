
namespace Grievance.Persistence.Database;

public sealed class DatabaseInitializer(IDb db)
{
    private readonly object _initializationLock = new();
    private volatile bool _initialized;

    public void Initialize()
    {
        if (_initialized) return;
        lock (_initializationLock)
        {
            if (_initialized) return;
            InitializeCore();
            _initialized = true;
        }
    }

    private void InitializeCore()
    {
        // The two engines have separate DDL files: the SQLite schema is hand written and the SQL
        // Server schema is generated from it. Loading the wrong one either fails on syntax or, worse,
        // creates SQLite tables through a translator that cannot express them.
        var schemaFile = db.ProviderName == "sqlserver" ? "schema.sqlserver.sql" : "schema.sql";
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Database", schemaFile),
            Path.Combine(Directory.GetCurrentDirectory(), "Grievance.Persistence", "Database", schemaFile),
            Path.Combine(Directory.GetCurrentDirectory(), "Database", schemaFile)
        };
        var schemaPath = candidates.Select(Path.GetFullPath).FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException($"Database {schemaFile} could not be located.", candidates[0]);
        db.ExecuteScript(File.ReadAllText(schemaPath));
        // Optional module flags are persisted defaults. INSERT OR IGNORE preserves an explicit admin choice.
        db.Execute("INSERT OR IGNORE INTO system_settings (key,value_json) VALUES (?,?)", OptionalModuleSettings.LegalManagement, "{\"enabled\":false}");
        db.Execute("INSERT OR IGNORE INTO system_settings (key,value_json) VALUES (?,?)", OptionalModuleSettings.ComplianceManagement, "{\"enabled\":false}");
        db.ExecutePortableScript(
            """
            INSERT OR IGNORE INTO permissions (id,code,name,module,description)
            VALUES ('PERM_CASE_TRANSFER_REQUEST','CASE_TRANSFER_REQUEST','Request grievance transfer','CASE','Request approval from an eligible higher authority to transfer an assigned grievance');
            INSERT OR IGNORE INTO permissions (id,code,name,module,description)
            VALUES ('PERM_CASE_TRANSFER_DECIDE','CASE_TRANSFER_DECIDE','Decide grievance transfer requests','CASE','Approve or reject assigned transfer requests and select the receiving officer');
            UPDATE permissions
            SET description='Request approval from an eligible higher authority to transfer an assigned grievance'
            WHERE code='CASE_TRANSFER_REQUEST';
            UPDATE permissions
            SET description='Approve or reject assigned transfer requests and select the receiving officer'
            WHERE code='CASE_TRANSFER_DECIDE';
            INSERT OR IGNORE INTO role_permissions (role_id,permission_id)
            SELECT r.id,p.id FROM roles r CROSS JOIN permissions p
            WHERE r.code IN ('SUPER_ADMIN','STATE_SUPERVISOR','GRIEVANCE_OFFICER') AND p.code='CASE_TRANSFER_REQUEST';
            INSERT OR IGNORE INTO role_permissions (role_id,permission_id)
            SELECT r.id,p.id FROM roles r CROSS JOIN permissions p
            WHERE r.code IN ('SUPER_ADMIN','STATE_SUPERVISOR','DISTRICT_MANAGER') AND p.code='CASE_TRANSFER_DECIDE';
            """);
        AddColumnIfMissing("designations", "manager_designation_id", "ALTER TABLE designations ADD COLUMN manager_designation_id TEXT REFERENCES designations(id)");
        AddColumnIfMissing("grievances", "citizen_update_ack_at", "ALTER TABLE grievances ADD COLUMN citizen_update_ack_at TEXT");
        AddColumnIfMissing("grievances", "incident_date", "ALTER TABLE grievances ADD COLUMN incident_date TEXT");
        AddColumnIfMissing("grievances", "location", "ALTER TABLE grievances ADD COLUMN location TEXT");
        AddColumnIfMissing("public_users", "gender", "ALTER TABLE public_users ADD COLUMN gender TEXT");
        AddColumnIfMissing("public_users", "date_of_birth", "ALTER TABLE public_users ADD COLUMN date_of_birth TEXT");
        AddColumnIfMissing("public_users", "district_id", "ALTER TABLE public_users ADD COLUMN district_id TEXT");
        AddColumnIfMissing("public_users", "email_verified_at", "ALTER TABLE public_users ADD COLUMN email_verified_at TEXT");
        AddColumnIfMissing("otp_challenges", "email", "ALTER TABLE otp_challenges ADD COLUMN email TEXT");
        AddColumnIfMissing("notifications", "delivered_at", "ALTER TABLE notifications ADD COLUMN delivered_at TEXT");
        AddColumnIfMissing("notifications", "external_ref", "ALTER TABLE notifications ADD COLUMN external_ref TEXT");
        AddColumnIfMissing("roles", "is_protected", "ALTER TABLE roles ADD COLUMN is_protected INTEGER NOT NULL DEFAULT 0 CHECK (is_protected IN (0,1))");
            var caseManagementPermissions = new[]
            {
                ("CASEMGMT_VIEW_ASSIGNED","View assigned legal cases","CASE_MANAGEMENT"),("CASEMGMT_VIEW_JURISDICTION","View legal cases in own jurisdiction","CASE_MANAGEMENT"),("CASEMGMT_VIEW_STATE","View all legal cases in the state","CASE_MANAGEMENT"),("CASEMGMT_CREATE","Create legal cases","CASE_MANAGEMENT"),("CASEMGMT_UPDATE","Update legal cases","CASE_MANAGEMENT"),("HEARING_VIEW","View case hearings","HEARING"),("HEARING_CREATE","Schedule case hearings","HEARING"),("HEARING_UPDATE","Update and adjourn case hearings","HEARING"),("HEARING_COMPLETE","Complete case hearings","HEARING"),("HEARING_MEETING_MANAGE","Manage online hearing meeting links","HEARING"),("HEARING_INVITE","Prepare hearing invitations","HEARING"),("PROCEEDING_ADD","Add hearing proceedings","HEARING"),("ORDER_MANAGE","Manage case orders","CASE_MANAGEMENT")
            };
            foreach (var permission in caseManagementPermissions)
                db.Execute("INSERT OR IGNORE INTO permissions (id,code,name,module,description) VALUES (?,?,?,?,?)", $"PERM_{permission.Item1}", permission.Item1, permission.Item2, permission.Item3, permission.Item2);
            foreach (var role in new[] { "SUPER_ADMIN", "STATE_SUPERVISOR", "DISTRICT_MANAGER" })
                foreach (var permission in caseManagementPermissions)
                {
                    // DISTRICT_MANAGER sits below the state in the designation hierarchy, so it must not
                    // hold CASEMGMT_VIEW_STATE. Holding it made LegalCaseService.AssertAccess short-circuit
                    // on the state-wide branch and let any district manager read cases and hearings from
                    // every district in the state.
                    if (role == "DISTRICT_MANAGER" && permission.Item1 == "CASEMGMT_VIEW_STATE") continue;
                    db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code=? AND p.code=?", role, permission.Item1);
                }
            foreach (var permission in new[] { "CASEMGMT_VIEW_ASSIGNED", "CASEMGMT_CREATE", "CASEMGMT_UPDATE", "HEARING_VIEW", "HEARING_CREATE", "HEARING_UPDATE", "HEARING_COMPLETE", "HEARING_MEETING_MANAGE", "HEARING_INVITE", "PROCEEDING_ADD", "ORDER_MANAGE" })
                db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code='GRIEVANCE_OFFICER' AND p.code=?", permission);
            foreach (var permission in new[] { "CASEMGMT_VIEW_ASSIGNED", "CASEMGMT_VIEW_JURISDICTION", "HEARING_VIEW" })
                db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code='REVIEWER' AND p.code=?", permission);
            foreach (var permission in new[] { "CASEMGMT_VIEW_JURISDICTION", "HEARING_VIEW" })
                db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code='VIEWER' AND p.code=?", permission);

        var phase4Permissions = new[]
        {
            ("NOTICE_VIEW_ASSIGNED","View assigned notices","NOTICE"),
            ("NOTICE_VIEW_JURISDICTION","View notices in own jurisdiction","NOTICE"),
            ("NOTICE_VIEW_STATE","View all notices in the state","NOTICE"),
            ("NOTICE_CREATE","Create notices","NOTICE"),
            ("NOTICE_UPDATE","Update notices","NOTICE"),
            ("NOTICE_GENERATE","Generate notice content","NOTICE"),
            ("NOTICE_ISSUE","Issue notices","NOTICE"),
            ("NOTICE_CANCEL","Cancel notices","NOTICE"),
            ("NOTICE_DELIVERY_MANAGE","Manage notice delivery status","NOTICE"),
            ("NOTICE_TEMPLATE_MANAGE","Manage notice templates","NOTICE"),
            ("DOC_REPO_VIEW_ASSIGNED","View assigned document repository records","DOCUMENT_REPOSITORY"),
            ("DOC_REPO_VIEW_JURISDICTION","View document repository records in own jurisdiction","DOCUMENT_REPOSITORY"),
            ("DOC_REPO_VIEW_STATE","View all document repository records in the state","DOCUMENT_REPOSITORY"),
            ("DOC_REPO_UPLOAD","Upload repository documents","DOCUMENT_REPOSITORY"),
            ("DOC_REPO_DOWNLOAD","Download repository documents","DOCUMENT_REPOSITORY"),
            ("DOC_REPO_VERSION","Add document versions","DOCUMENT_REPOSITORY")
        };
        foreach (var permission in phase4Permissions)
            db.Execute("INSERT OR IGNORE INTO permissions (id,code,name,module,description) VALUES (?,?,?,?,?)",
                $"PERM_{permission.Item1}", permission.Item1, permission.Item2, permission.Item3, permission.Item2);

        var phase4RolePermissions = new Dictionary<string, string[]>
        {
            ["SUPER_ADMIN"] = phase4Permissions.Select(x => x.Item1).ToArray(),
            ["STATE_SUPERVISOR"] = phase4Permissions.Select(x => x.Item1).ToArray(),
            ["DISTRICT_MANAGER"] = phase4Permissions.Select(x => x.Item1).Where(code => code is not ("NOTICE_VIEW_STATE" or "DOC_REPO_VIEW_STATE")).ToArray(),
            ["GRIEVANCE_OFFICER"] = [
                "NOTICE_VIEW_ASSIGNED","NOTICE_CREATE","NOTICE_UPDATE","NOTICE_GENERATE","NOTICE_ISSUE","NOTICE_CANCEL","NOTICE_DELIVERY_MANAGE",
                "DOC_REPO_VIEW_ASSIGNED","DOC_REPO_UPLOAD","DOC_REPO_DOWNLOAD","DOC_REPO_VERSION"
            ],
            ["REVIEWER"] = [
                "NOTICE_VIEW_ASSIGNED","NOTICE_VIEW_JURISDICTION",
                "DOC_REPO_VIEW_ASSIGNED","DOC_REPO_VIEW_JURISDICTION","DOC_REPO_DOWNLOAD"
            ],
            ["HELPDESK"] = ["DOC_REPO_VIEW_ASSIGNED","DOC_REPO_DOWNLOAD"],
            ["VIEWER"] = ["NOTICE_VIEW_JURISDICTION","DOC_REPO_VIEW_JURISDICTION","DOC_REPO_DOWNLOAD"]
        };
        foreach (var role in phase4RolePermissions)
            foreach (var code in role.Value)
                db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code=? AND p.code=?", role.Key, code);

        var phase5Permissions = new[]
        {
            ("LEGAL_VIEW_ASSIGNED","View assigned legal-adviser work","LEGAL"),
            ("LEGAL_VIEW_JURISDICTION","View legal work in own jurisdiction","LEGAL"),
            ("LEGAL_VIEW_STATE","View all legal-adviser work in the state","LEGAL"),
            ("LEGAL_MASTER_VIEW","View advocate and legal adviser master records","LEGAL"),
            ("LEGAL_MASTER_MANAGE","Manage advocate and legal adviser master records","LEGAL"),
            ("LEGAL_ASSIGN","Assign advocates and legal advisers to legal cases","LEGAL"),
            ("LEGAL_DOCUMENT_VIEW","View legal documents for assigned legal cases","LEGAL"),
            ("LEGAL_OPINION_SUBMIT","Create and submit legal opinions","LEGAL"),
            ("LEGAL_ACTION_MANAGE","Manage legal actions","LEGAL"),
            ("LEGAL_PROGRESS_UPDATE","Record legal assignment progress updates","LEGAL"),
            ("LEGAL_CLOSURE_MANAGE","Complete and close legal assignments","LEGAL")
        };
        foreach (var permission in phase5Permissions)
            db.Execute("INSERT OR IGNORE INTO permissions (id,code,name,module,description) VALUES (?,?,?,?,?)",
                $"PERM_{permission.Item1}", permission.Item1, permission.Item2, permission.Item3, permission.Item2);

        foreach (var role in new[] { "SUPER_ADMIN", "STATE_SUPERVISOR" })
            foreach (var permission in phase5Permissions)
                db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code=? AND p.code=?", role, permission.Item1);
        foreach (var permission in phase5Permissions.Where(x => x.Item1 is not "LEGAL_VIEW_STATE"))
            db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code='DISTRICT_MANAGER' AND p.code=?", permission.Item1);

        foreach (var permission in new[] { "LEGAL_VIEW_ASSIGNED", "LEGAL_DOCUMENT_VIEW", "LEGAL_OPINION_SUBMIT", "LEGAL_ACTION_MANAGE", "LEGAL_PROGRESS_UPDATE", "LEGAL_CLOSURE_MANAGE" })
            db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code IN ('ADVOCATE','LEGAL_ADVISER') AND p.code=?", permission);
        db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code IN ('ADVOCATE','LEGAL_ADVISER') AND p.code='HEARING_VIEW'");

        var phase6Permissions = new[]
        {
            ("COMPLIANCE_VIEW_ASSIGNED","View compliance obligations on assigned legal cases","COMPLIANCE"),
            ("COMPLIANCE_VIEW_JURISDICTION","View compliance obligations in own jurisdiction","COMPLIANCE"),
            ("COMPLIANCE_VIEW_STATE","View all compliance obligations in the state","COMPLIANCE"),
            ("COMPLIANCE_CREATE","Create compliance obligations","COMPLIANCE"),
            ("COMPLIANCE_MANAGE","Update and close compliance obligations","COMPLIANCE"),
            ("COMPLIANCE_ATR_SUBMIT","Submit action taken reports","COMPLIANCE"),
            ("COMPLIANCE_ATR_REVIEW","Review action taken reports","COMPLIANCE"),
            ("COMPLIANCE_ESCALATE","Escalate overdue or non-compliant obligations","COMPLIANCE"),
            ("COMPLIANCE_CONTEMPT_REVIEW","Review potential contempt candidates","COMPLIANCE"),
            ("COMPLIANCE_AUTOMATION_MANAGE","Run and manage compliance processing","COMPLIANCE"),
            ("COMPLIANCE_RULE_MANAGE","Manage compliance rules","COMPLIANCE")
        };
        foreach (var permission in phase6Permissions)
            db.Execute("INSERT OR IGNORE INTO permissions (id,code,name,module,description) VALUES (?,?,?,?,?)",
                $"PERM_{permission.Item1}", permission.Item1, permission.Item2, permission.Item3, permission.Item2);

        foreach (var role in new[] { "SUPER_ADMIN", "STATE_SUPERVISOR" })
            foreach (var permission in phase6Permissions)
                db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code=? AND p.code=?", role, permission.Item1);
        foreach (var permission in phase6Permissions.Where(x => x.Item1 is not ("COMPLIANCE_VIEW_STATE" or "COMPLIANCE_AUTOMATION_MANAGE" or "COMPLIANCE_RULE_MANAGE")))
            db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code='DISTRICT_MANAGER' AND p.code=?", permission.Item1);

        foreach (var permission in new[] { "COMPLIANCE_VIEW_ASSIGNED", "COMPLIANCE_ATR_SUBMIT" })
            db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code IN ('ADVOCATE','LEGAL_ADVISER') AND p.code=?", permission);

        var phase7Permissions = new[]
        {
            ("FILE_MOVEMENT_VIEW","View physical file movement records","DOCUMENT_REPOSITORY"),
            ("FILE_MOVEMENT_MANAGE","Dispatch and receive physical case/grievance files","DOCUMENT_REPOSITORY"),
            ("REPORT_SCHEDULE_MANAGE","Manage scheduled reports and email distribution","REPORT")
        };
        foreach (var permission in phase7Permissions)
            db.Execute("INSERT OR IGNORE INTO permissions (id,code,name,module,description) VALUES (?,?,?,?,?)",
                $"PERM_{permission.Item1}", permission.Item1, permission.Item2, permission.Item3, permission.Item2);
        foreach (var role in new[] { "SUPER_ADMIN", "STATE_SUPERVISOR" })
            foreach (var permission in phase7Permissions)
                db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code=? AND p.code=?", role, permission.Item1);
        foreach (var code in new[] { "FILE_MOVEMENT_VIEW", "FILE_MOVEMENT_MANAGE", "REPORT_SCHEDULE_MANAGE" })
            db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code='DISTRICT_MANAGER' AND p.code=?", code);
        foreach (var code in new[] { "FILE_MOVEMENT_VIEW", "FILE_MOVEMENT_MANAGE" })
            db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code IN ('GRIEVANCE_OFFICER','REVIEWER') AND p.code=?", code);
        db.Execute("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.code IN ('HELPDESK','VIEWER') AND p.code='FILE_MOVEMENT_VIEW'");

        db.ExecutePortableScript(
            """
            UPDATE roles SET is_protected=1,is_active=1 WHERE code='SUPER_ADMIN';
            INSERT OR IGNORE INTO role_permissions (role_id,permission_id)
            SELECT r.id,p.id FROM roles r CROSS JOIN permissions p WHERE r.is_protected=1;
            UPDATE grievances
            SET citizen_update_ack_at=COALESCE(updated_at,created_at,CURRENT_TIMESTAMP)
            WHERE citizen_update_ack_at IS NULL
              AND NOT EXISTS (
                SELECT 1 FROM grievance_history h
                WHERE h.grievance_id=grievances.id
                  AND h.actor_public_user_id IS NOT NULL
                  AND h.event_type IN ('CASE_UPDATED','CASE_DOCUMENT_UPLOADED','CASE_REOPENED')
              );
            """);

        // Migration: revoke the state-wide read scopes that earlier builds granted to DISTRICT_MANAGER.
        //
        // Everything above this point only ever INSERTs role permissions, so on a database that was
        // already seeded the over-grant survived forever, and on a fresh one the initializer ran before
        // the roles existed so its grant was a no-op. Deleting the rows is idempotent, so this both
        // repairs existing deployments and keeps them correct on every later startup.
        db.Execute(
            """
            DELETE FROM role_permissions
            WHERE role_id IN (SELECT id FROM roles WHERE code='DISTRICT_MANAGER')
              AND permission_id IN (
                SELECT id FROM permissions
                WHERE code IN ('CASEMGMT_VIEW_STATE','NOTICE_VIEW_STATE','DOC_REPO_VIEW_STATE','COMPLIANCE_VIEW_STATE')
              )
            """);
    }

    private void AddColumnIfMissing(string table, string column, string statement)
    {
        // A fresh database already carries these columns from the schema file, so this only fires on
        // an older one. It still has to work on both engines: PRAGMA and ALTER TABLE ADD COLUMN are
        // SQLite spellings and neither is valid T-SQL.
        var existing = db.ColumnNames(table);
        if (existing.Any(name => string.Equals(name, column, StringComparison.OrdinalIgnoreCase))) return;
        db.ExecuteScript(db.ProviderName == "sqlserver" ? SqlServerDialect.TranslateDdl(statement) : statement);
    }
}
