using System.Globalization;

namespace Grievance.Persistence.Database;

public sealed class DatabaseSeeder(IDb db, DatabaseInitializer initializer, IPasswordService passwords)
{
    private static readonly (string Code, string Name)[] Districts =
    [
        ("AGRA","Agra"),("ALIGARH","Aligarh"),("AMBEDKAR_NAGAR","Ambedkar Nagar"),("AMETHI","Amethi"),("AMROHA","Amroha"),
        ("AURAIYA","Auraiya"),("AYODHYA","Ayodhya"),("AZAMGARH","Azamgarh"),("BAGHPAT","Baghpat"),("BAHRAICH","Bahraich"),
        ("BALLIA","Ballia"),("BALRAMPUR","Balrampur"),("BANDA","Banda"),("BARABANKI","Barabanki"),("BAREILLY","Bareilly"),
        ("BASTI","Basti"),("BHADOHI","Bhadohi"),("BIJNOR","Bijnor"),("BUDAUN","Budaun"),("BULANDSHAHR","Bulandshahr"),
        ("CHANDAULI","Chandauli"),("CHITRAKOOT","Chitrakoot"),("DEORIA","Deoria"),("ETAH","Etah"),("ETAWAH","Etawah"),
        ("FARRUKHABAD","Farrukhabad"),("FATEHPUR","Fatehpur"),("FIROZABAD","Firozabad"),("GAUTAM_BUDDHA_NAGAR","Gautam Buddha Nagar"),
        ("GHAZIABAD","Ghaziabad"),("GHAZIPUR","Ghazipur"),("GONDA","Gonda"),("GORAKHPUR","Gorakhpur"),("HAMIRPUR","Hamirpur"),
        ("HAPUR","Hapur"),("HARDOI","Hardoi"),("HATHRAS","Hathras"),("JALAUN","Jalaun"),("JAUNPUR","Jaunpur"),("JHANSI","Jhansi"),
        ("KANNAUJ","Kannauj"),("KANPUR_DEHAT","Kanpur Dehat"),("KANPUR_NAGAR","Kanpur Nagar"),("KASGANJ","Kasganj"),("KAUSHAMBI","Kaushambi"),
        ("KUSHINAGAR","Kushinagar"),("LAKHIMPUR_KHERI","Lakhimpur Kheri"),("LALITPUR","Lalitpur"),("LUCKNOW","Lucknow"),
        ("MAHARAJGANJ","Maharajganj"),("MAHOBA","Mahoba"),("MAINPURI","Mainpuri"),("MATHURA","Mathura"),("MAU","Mau"),
        ("MEERUT","Meerut"),("MIRZAPUR","Mirzapur"),("MORADABAD","Moradabad"),("MUZAFFARNAGAR","Muzaffarnagar"),("PILIBHIT","Pilibhit"),
        ("PRATAPGARH","Pratapgarh"),("PRAYAGRAJ","Prayagraj"),("RAE_BARELI","Rae Bareli"),("RAMPUR","Rampur"),("SAHARANPUR","Saharanpur"),
        ("SAMBHAL","Sambhal"),("SANT_KABIR_NAGAR","Sant Kabir Nagar"),("SHAHJAHANPUR","Shahjahanpur"),("SHAMLI","Shamli"),
        ("SHRAVASTI","Shravasti"),("SIDDHARTHNAGAR","Siddharthnagar"),("SITAPUR","Sitapur"),("SONBHADRA","Sonbhadra"),
        ("SULTANPUR","Sultanpur"),("UNNAO","Unnao"),("VARANASI","Varanasi")
    ];

    private static readonly (string Code, string Name, string Module)[] Permissions =
    [
        ("CASE_CREATE_HELPDESK","Create grievance on behalf of citizen","CASE"),("CASE_VIEW_ASSIGNED","View assigned grievances","CASE"),
        ("CASE_VIEW_JURISDICTION","View grievances in own jurisdiction","CASE"),("CASE_VIEW_STATE","View all grievances in the state","CASE"),
        ("CASE_ASSIGN","Assign grievances","CASE"),("CASE_REASSIGN","Reassign grievances","CASE"),("CASE_TRANSFER","Transfer grievance category or jurisdiction","CASE"),
        ("CASE_TRANSFER_REQUEST","Request grievance transfer","CASE"),("CASE_TRANSFER_DECIDE","Approve or reject grievance transfer requests","CASE"),
        ("CASE_ESCALATE_MANUAL","Manually escalate grievances","ESCALATION"),("CASE_UPDATE_STATUS","Update grievance status","CASE"),
        ("CASE_ADD_INTERNAL_REMARK","Add internal remarks","CASE"),("CASE_ADD_PUBLIC_REMARK","Add public remarks","CASE"),
        ("CASE_UPLOAD_DOCUMENT","Upload grievance documents","DOCUMENT"),("CASE_DOWNLOAD_DOCUMENT","Download grievance documents","DOCUMENT"),
        ("CASE_RESOLVE","Resolve grievances","CASE"),("CASE_REVIEW","Review resolutions","CASE"),("CASE_CLOSE","Close grievances","CASE"),
        ("CASE_REOPEN","Reopen grievances","CASE"),("USER_VIEW","View users","USER"),("USER_CREATE","Create users","USER"),
        ("USER_UPDATE","Update users","USER"),("USER_DEACTIVATE","Deactivate users","USER"),("ROLE_VIEW","View roles","ACCESS"),
        ("ROLE_CREATE","Create roles","ACCESS"),("ROLE_UPDATE","Update roles","ACCESS"),("ROLE_ASSIGN","Assign roles","ACCESS"),
        ("PERMISSION_ASSIGN","Assign permissions","ACCESS"),("JURISDICTION_MANAGE","Manage jurisdiction units","CONFIG"),
        ("DESIGNATION_MANAGE","Manage designations","CONFIG"),("CATEGORY_MANAGE","Manage service categories","CONFIG"),
        ("PRIORITY_MANAGE","Manage priorities and SLA","CONFIG"),("ROUTING_RULE_MANAGE","Manage category routing rules","CONFIG"),
        ("ESCALATION_RULE_MANAGE","Manage automatic escalation rules","CONFIG"),("NOTIFICATION_TEMPLATE_MANAGE","Manage notification templates","CONFIG"),
        ("DASHBOARD_VIEW_STATE","View admin dashboard","DASHBOARD"),("DASHBOARD_VIEW_JURISDICTION","See all cases for your role specific jurisdiction","DASHBOARD"),
        ("REPORT_VIEW","View reports","REPORT"),("REPORT_EXPORT","Export reports","REPORT"),("AUDIT_LOG_VIEW","View audit logs","AUDIT"),
        ("SETTINGS_MANAGE","Manage system settings","CONFIG")
    ];

    public void Seed()
    {
        initializer.Initialize();
        var adminHash = passwords.Hash("Admin@12345");
        var officerHash = passwords.Hash("Officer@12345");
        db.Transaction((connection, transaction) =>
        {
            void Exec(string sql, params object?[] values) => db.Execute(connection, transaction, sql, values);
            Exec("INSERT OR IGNORE INTO organizations (id,name,code,state_code) VALUES (?,?,?,?)", "ORG_UP", "Uttar Pradesh Grievance Redressal Authority", "UPGRA", "UP");
            Exec("INSERT OR IGNORE INTO jurisdiction_units (id,organization_id,parent_id,code,name,unit_type,state_code,sort_order) VALUES (?,?,?,?,?,?,?,?)",
                "JUR_UP", "ORG_UP", null, "UP", "Uttar Pradesh", "STATE", "UP", 0);
            for (var index = 0; index < Districts.Length; index++)
            {
                var district = Districts[index];
                Exec("INSERT OR IGNORE INTO jurisdiction_units (id,organization_id,parent_id,code,name,unit_type,state_code,district_code,sort_order) VALUES (?,?,?,?,?,?,?,?,?)",
                    $"JUR_{district.Code}", "ORG_UP", "JUR_UP", district.Code, district.Name, "DISTRICT", "UP", district.Code, index + 1);
            }

            var designations = new (string Id, string Name, string Code, int Rank, string? Manager, string Scope)[]
            {
                ("DES_STATE_ADMIN","State Administrator","STATE_ADMIN",100,null,"STATE"),("DES_STATE_NODAL","State Nodal Officer","STATE_NODAL",90,"DES_STATE_ADMIN","STATE"),
                ("DES_DISTRICT_MANAGER","District Grievance Manager","DISTRICT_MANAGER",70,"DES_STATE_NODAL","DISTRICT"),("DES_REVIEWER","Reviewing Officer","REVIEWER",60,"DES_DISTRICT_MANAGER","DISTRICT"),
                ("DES_OFFICER","Grievance Officer","GRIEVANCE_OFFICER",40,"DES_REVIEWER","DISTRICT"),("DES_HELPDESK","Helpdesk Operator","HELPDESK",20,"DES_OFFICER","DISTRICT"),
                ("DES_LEGAL_ADVISER","Legal Adviser","LEGAL_ADVISER",50,"DES_DISTRICT_MANAGER","DISTRICT"),("DES_VIEWER","View-only Officer","VIEWER",10,"DES_HELPDESK","ANY")
            };
            foreach (var d in designations)
                Exec("INSERT OR IGNORE INTO designations (id,organization_id,name,code,rank_level,manager_designation_id,scope_type,is_active) VALUES (?,'ORG_UP',?,?,?,?,?,1)", d.Id, d.Name, d.Code, d.Rank, d.Manager, d.Scope);
            foreach (var permission in Permissions)
                Exec("INSERT OR IGNORE INTO permissions (id,code,name,module,description) VALUES (?,?,?,?,?)", $"PERM_{permission.Code}", permission.Code, permission.Name, permission.Module, permission.Name);

            var roleNames = new Dictionary<string, string>
            {
                ["SUPER_ADMIN"] = "Super Administrator",
                ["STATE_SUPERVISOR"] = "State Supervisor",
                ["DISTRICT_MANAGER"] = "District Manager",
                ["GRIEVANCE_OFFICER"] = "Grievance Officer",
                ["REVIEWER"] = "Reviewer",
                ["HELPDESK"] = "Helpdesk Operator",
                ["ADVOCATE"] = "Advocate",
                ["LEGAL_ADVISER"] = "Legal Adviser",
                ["VIEWER"] = "Viewer"
            };
            foreach (var role in roleNames)
                Exec("INSERT OR IGNORE INTO roles (id,organization_id,name,code,description,is_system,is_protected) VALUES (?,?,?,?,?,1,?)",
                    $"ROLE_{role.Key}", "ORG_UP", role.Value, role.Key, $"{role.Value} seed role", role.Key == "SUPER_ADMIN" ? 1 : 0);

            var all = Permissions.Select(x => x.Code).ToArray();
            var rolePermissions = new Dictionary<string, string[]>
            {
                ["SUPER_ADMIN"] = all,
                ["STATE_SUPERVISOR"] = all.Where(x => x is not ("SETTINGS_MANAGE" or "PERMISSION_ASSIGN")).ToArray(),
                ["DISTRICT_MANAGER"] = ["CASE_VIEW_ASSIGNED", "CASE_VIEW_JURISDICTION", "CASE_ASSIGN", "CASE_REASSIGN", "CASE_TRANSFER", "CASE_TRANSFER_DECIDE", "CASE_ESCALATE_MANUAL", "CASE_UPDATE_STATUS", "CASE_ADD_INTERNAL_REMARK", "CASE_ADD_PUBLIC_REMARK", "CASE_UPLOAD_DOCUMENT", "CASE_DOWNLOAD_DOCUMENT", "CASE_RESOLVE", "CASE_REVIEW", "CASE_CLOSE", "USER_VIEW", "DASHBOARD_VIEW_JURISDICTION", "REPORT_VIEW", "REPORT_EXPORT"],
                ["GRIEVANCE_OFFICER"] = ["CASE_VIEW_ASSIGNED", "CASE_TRANSFER_REQUEST", "CASE_UPDATE_STATUS", "CASE_ADD_INTERNAL_REMARK", "CASE_ADD_PUBLIC_REMARK", "CASE_UPLOAD_DOCUMENT", "CASE_DOWNLOAD_DOCUMENT", "CASE_RESOLVE"],
                ["REVIEWER"] = ["CASE_VIEW_ASSIGNED", "CASE_VIEW_JURISDICTION", "CASE_ADD_INTERNAL_REMARK", "CASE_ADD_PUBLIC_REMARK", "CASE_DOWNLOAD_DOCUMENT", "CASE_REVIEW", "CASE_CLOSE"],
                ["HELPDESK"] = ["CASE_CREATE_HELPDESK", "CASE_VIEW_JURISDICTION"],
                ["VIEWER"] = ["CASE_VIEW_JURISDICTION", "DASHBOARD_VIEW_JURISDICTION", "REPORT_VIEW"]
            };
            foreach (var role in rolePermissions)
                foreach (var code in role.Value)
                    Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", $"ROLE_{role.Key}", $"PERM_{code}");
            var caseManagementPermissions = new[]
            {
                ("CASEMGMT_VIEW_ASSIGNED","View assigned legal cases","CASE_MANAGEMENT"),
                ("CASEMGMT_VIEW_JURISDICTION","View legal cases in own jurisdiction","CASE_MANAGEMENT"),
                ("CASEMGMT_VIEW_STATE","View all legal cases in the state","CASE_MANAGEMENT"),
                ("CASEMGMT_CREATE","Create legal cases","CASE_MANAGEMENT"),
                ("CASEMGMT_UPDATE","Update legal cases","CASE_MANAGEMENT"),
                ("HEARING_VIEW","View case hearings","HEARING"),
                ("HEARING_CREATE","Schedule case hearings","HEARING"),
                ("HEARING_UPDATE","Update and adjourn case hearings","HEARING"),
                ("HEARING_COMPLETE","Complete case hearings","HEARING"),
                ("HEARING_MEETING_MANAGE","Manage online hearing meeting links","HEARING"),
                ("HEARING_INVITE","Prepare hearing invitations","HEARING"),
                ("PROCEEDING_ADD","Add hearing proceedings","HEARING"),
                ("ORDER_MANAGE","Manage case orders","CASE_MANAGEMENT")
            };
            foreach (var permission in caseManagementPermissions)
                Exec($"INSERT OR IGNORE INTO permissions (id,code,name,module,description) VALUES ('PERM_{permission.Item1}','{permission.Item1}','{permission.Item2}','{permission.Item3}','{permission.Item2}')");
            foreach (var role in new[] { "SUPER_ADMIN", "STATE_SUPERVISOR", "DISTRICT_MANAGER" })
                foreach (var permission in caseManagementPermissions)
                {
                    // DISTRICT_MANAGER is a sub-state role and must not hold CASEMGMT_VIEW_STATE, which
                    // would short-circuit AssertAccess and expose state-wide cases and hearings.
                    if (role == "DISTRICT_MANAGER" && permission.Item1 == "CASEMGMT_VIEW_STATE") continue;
                    Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", $"ROLE_{role}", $"PERM_{permission.Item1}");
                }
            foreach (var permission in new[] { "CASEMGMT_VIEW_ASSIGNED", "CASEMGMT_CREATE", "CASEMGMT_UPDATE", "HEARING_VIEW", "HEARING_CREATE", "HEARING_UPDATE", "HEARING_COMPLETE", "HEARING_MEETING_MANAGE", "HEARING_INVITE", "PROCEEDING_ADD", "ORDER_MANAGE" })
                Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", "ROLE_GRIEVANCE_OFFICER", $"PERM_{permission}");
            foreach (var permission in new[] { "CASEMGMT_VIEW_ASSIGNED", "CASEMGMT_VIEW_JURISDICTION", "HEARING_VIEW" })
                Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", "ROLE_REVIEWER", $"PERM_{permission}");
            foreach (var permission in new[] { "CASEMGMT_VIEW_JURISDICTION", "HEARING_VIEW" })
                Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", "ROLE_VIEWER", $"PERM_{permission}");


            var phase4Permissions = new[]
            {
                ("NOTICE_VIEW_ASSIGNED","View assigned notices","NOTICE"),("NOTICE_VIEW_JURISDICTION","View notices in own jurisdiction","NOTICE"),("NOTICE_VIEW_STATE","View all notices in the state","NOTICE"),
                ("NOTICE_CREATE","Create notices","NOTICE"),("NOTICE_UPDATE","Update notices","NOTICE"),("NOTICE_GENERATE","Generate notice content","NOTICE"),("NOTICE_ISSUE","Issue notices","NOTICE"),
                ("NOTICE_CANCEL","Cancel notices","NOTICE"),("NOTICE_DELIVERY_MANAGE","Manage notice delivery status","NOTICE"),("NOTICE_TEMPLATE_MANAGE","Manage notice templates","NOTICE"),
                ("DOC_REPO_VIEW_ASSIGNED","View assigned document repository records","DOCUMENT_REPOSITORY"),("DOC_REPO_VIEW_JURISDICTION","View document repository records in own jurisdiction","DOCUMENT_REPOSITORY"),("DOC_REPO_VIEW_STATE","View all document repository records in the state","DOCUMENT_REPOSITORY"),
                ("DOC_REPO_UPLOAD","Upload repository documents","DOCUMENT_REPOSITORY"),("DOC_REPO_DOWNLOAD","Download repository documents","DOCUMENT_REPOSITORY"),("DOC_REPO_VERSION","Add document versions","DOCUMENT_REPOSITORY")
            };
            foreach (var permission in phase4Permissions)
                Exec("INSERT OR IGNORE INTO permissions (id,code,name,module,description) VALUES (?,?,?,?,?)", $"PERM_{permission.Item1}", permission.Item1, permission.Item2, permission.Item3, permission.Item2);

            var phase4RolePermissions = new Dictionary<string, string[]>
            {
                ["SUPER_ADMIN"] = phase4Permissions.Select(x => x.Item1).ToArray(),
                ["STATE_SUPERVISOR"] = phase4Permissions.Select(x => x.Item1).ToArray(),
                // DISTRICT_MANAGER sits below the state in the designation hierarchy, so it must not
                // hold the state-wide read scopes. Granting NOTICE_VIEW_STATE / DOC_REPO_VIEW_STATE
                // here made AppendAccessScope's jurisdiction filtering unreachable for every district
                // manager, letting any district manager read notices and repository records from every
                // district in the state. This mirrors the grievance grants above, where DISTRICT_MANAGER
                // only receives the *_JURISDICTION variants.
                ["DISTRICT_MANAGER"] = phase4Permissions.Select(x => x.Item1).Where(code => code is not ("NOTICE_VIEW_STATE" or "DOC_REPO_VIEW_STATE")).ToArray(),
                ["GRIEVANCE_OFFICER"] = ["NOTICE_VIEW_ASSIGNED","NOTICE_CREATE","NOTICE_UPDATE","NOTICE_GENERATE","NOTICE_ISSUE","NOTICE_CANCEL","NOTICE_DELIVERY_MANAGE","DOC_REPO_VIEW_ASSIGNED","DOC_REPO_UPLOAD","DOC_REPO_DOWNLOAD","DOC_REPO_VERSION"],
                ["REVIEWER"] = ["NOTICE_VIEW_ASSIGNED","NOTICE_VIEW_JURISDICTION","DOC_REPO_VIEW_ASSIGNED","DOC_REPO_VIEW_JURISDICTION","DOC_REPO_DOWNLOAD"],
                ["HELPDESK"] = ["DOC_REPO_VIEW_ASSIGNED","DOC_REPO_DOWNLOAD"],
                ["VIEWER"] = ["NOTICE_VIEW_JURISDICTION","DOC_REPO_VIEW_JURISDICTION","DOC_REPO_DOWNLOAD"]
            };
            foreach (var role in phase4RolePermissions)
                foreach (var code in role.Value)
                    Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", $"ROLE_{role.Key}", $"PERM_{code}");
            var phase5Permissions = new[]
            {
                "LEGAL_VIEW_ASSIGNED","LEGAL_VIEW_JURISDICTION","LEGAL_VIEW_STATE","LEGAL_MASTER_VIEW","LEGAL_MASTER_MANAGE",
                "LEGAL_ASSIGN","LEGAL_DOCUMENT_VIEW","LEGAL_OPINION_SUBMIT","LEGAL_ACTION_MANAGE","LEGAL_PROGRESS_UPDATE","LEGAL_CLOSURE_MANAGE",
                "HEARING_VIEW"
            };
            foreach (var role in new[] { "SUPER_ADMIN", "STATE_SUPERVISOR" })
                foreach (var code in phase5Permissions)
                    Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", $"ROLE_{role}", $"PERM_{code}");
            foreach (var code in phase5Permissions.Where(x => x is not "LEGAL_VIEW_STATE"))
                Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", "ROLE_DISTRICT_MANAGER", $"PERM_{code}");
            foreach (var code in new[] { "LEGAL_VIEW_ASSIGNED","LEGAL_DOCUMENT_VIEW","LEGAL_OPINION_SUBMIT","LEGAL_ACTION_MANAGE","LEGAL_PROGRESS_UPDATE","LEGAL_CLOSURE_MANAGE","HEARING_VIEW" })
                foreach (var role in new[] { "ADVOCATE", "LEGAL_ADVISER" })
                    Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", $"ROLE_{role}", $"PERM_{code}");



            var phase6PermissionCodes = new[]
            {
                "COMPLIANCE_VIEW_ASSIGNED","COMPLIANCE_VIEW_JURISDICTION","COMPLIANCE_VIEW_STATE",
                "COMPLIANCE_CREATE","COMPLIANCE_MANAGE","COMPLIANCE_ATR_SUBMIT","COMPLIANCE_ATR_REVIEW",
                "COMPLIANCE_ESCALATE","COMPLIANCE_CONTEMPT_REVIEW","COMPLIANCE_AUTOMATION_MANAGE","COMPLIANCE_RULE_MANAGE"
            };
            foreach (var role in new[] { "SUPER_ADMIN", "STATE_SUPERVISOR" })
                foreach (var code in phase6PermissionCodes)
                    Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", $"ROLE_{role}", $"PERM_{code}");
            foreach (var code in phase6PermissionCodes.Where(x => x is not ("COMPLIANCE_VIEW_STATE" or "COMPLIANCE_AUTOMATION_MANAGE" or "COMPLIANCE_RULE_MANAGE")))
                Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", "ROLE_DISTRICT_MANAGER", $"PERM_{code}");
            foreach (var code in new[] { "COMPLIANCE_VIEW_ASSIGNED", "COMPLIANCE_ATR_SUBMIT" })
                foreach (var role in new[] { "ADVOCATE", "LEGAL_ADVISER" })
                    Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", $"ROLE_{role}", $"PERM_{code}");
            foreach (var role in new[] { "SUPER_ADMIN", "STATE_SUPERVISOR", "DISTRICT_MANAGER" })
                foreach (var code in new[] { "FILE_MOVEMENT_VIEW", "FILE_MOVEMENT_MANAGE", "REPORT_SCHEDULE_MANAGE" })
                    Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", $"ROLE_{role}", $"PERM_{code}");
            foreach (var role in new[] { "GRIEVANCE_OFFICER", "REVIEWER" })
                foreach (var code in new[] { "FILE_MOVEMENT_VIEW", "FILE_MOVEMENT_MANAGE" })
                    Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", $"ROLE_{role}", $"PERM_{code}");
            foreach (var role in new[] { "HELPDESK", "VIEWER" })
                Exec("INSERT OR IGNORE INTO role_permissions (role_id,permission_id) VALUES (?,?)", $"ROLE_{role}", "PERM_FILE_MOVEMENT_VIEW");

            var noticeTemplates = new[]
            {
                ("TPL_NOTICE_SUMMONS","SUMMONS_DEFAULT","Standard Summons","SUMMONS",
                 "Summons for Case {{case.number}}",
                 "To {{recipient.name}},\n\nYou are hereby directed to appear in connection with Case {{case.number}} before the Commission.\n\nHearing: {{hearing.title}}\nDate and time: {{hearing.dateTime}}\nVenue: {{hearing.venue}}\n\nPlease take notice of the above proceedings."),
                ("TPL_NOTICE_HEARING","HEARING_DEFAULT","Hearing Notice","HEARING",
                 "Notice of Hearing — {{case.number}}",
                 "To {{recipient.name}},\n\nThis is to notify you of the hearing in Case {{case.number}}.\n\nHearing: {{hearing.title}}\nDate and time: {{hearing.dateTime}}\nVenue: {{hearing.venue}}\nAgenda: {{hearing.agenda}}"),
                ("TPL_NOTICE_ADJOURN","ADJOURNMENT_DEFAULT","Adjournment Notice","ADJOURNMENT",
                 "Adjournment of Case {{case.number}}",
                 "To {{recipient.name}},\n\nThe proceedings in Case {{case.number}} stand adjourned.\n\nNext hearing: {{hearing.dateTime}}\nVenue: {{hearing.venue}}"),
                ("TPL_NOTICE_COMPLIANCE","COMPLIANCE_DEFAULT","Compliance Notice","COMPLIANCE",
                 "Compliance Notice — {{case.number}}",
                 "To {{recipient.name}},\n\nYou are requested to comply with the directions applicable to Case {{case.number}} and place the required compliance record before the competent authority."),
                ("TPL_NOTICE_REMINDER","REMINDER_DEFAULT","Hearing Reminder","REMINDER",
                 "Reminder — Case {{case.number}} hearing",
                 "Reminder to {{recipient.name}} regarding the upcoming hearing for Case {{case.number}} on {{hearing.dateTime}} at {{hearing.venue}}.")
            };
            foreach (var template in noticeTemplates)
                Exec("INSERT OR IGNORE INTO notice_templates (id,organization_id,code,name,notice_type,subject_template,body_template,version,is_active,created_by_internal_user_id) VALUES (?,'ORG_UP',?,?,?,?,?,1,1,NULL)",
                    template.Item1, template.Item2, template.Item3, template.Item4, template.Item5, template.Item6);

            var users = new (string Id, string Jur, string Des, string? Mgr, string Username, string Hash, string Name, string Email, string Phone, string Role)[]
            {
                ("USR_ADMIN","JUR_UP","DES_STATE_ADMIN",null,"admin",adminHash,"System Administrator","admin@example.gov.in","9000000001","ROLE_SUPER_ADMIN"),
                ("USR_STATE_NODAL","JUR_UP","DES_STATE_NODAL","USR_ADMIN","state.nodal",officerHash,"State Nodal Officer","nodal@example.gov.in","9000000002","ROLE_STATE_SUPERVISOR"),
                ("USR_LKO_MANAGER","JUR_LUCKNOW","DES_DISTRICT_MANAGER","USR_STATE_NODAL","lucknow.manager",officerHash,"Lucknow District Manager","lko.manager@example.gov.in","9000000010","ROLE_DISTRICT_MANAGER"),
                ("USR_LKO_REVIEWER","JUR_LUCKNOW","DES_REVIEWER","USR_LKO_MANAGER","lucknow.reviewer",officerHash,"Lucknow Reviewing Officer","lko.reviewer@example.gov.in","9000000011","ROLE_REVIEWER"),
                ("USR_LKO_OFFICER","JUR_LUCKNOW","DES_OFFICER","USR_LKO_REVIEWER","lucknow.officer",officerHash,"Lucknow Grievance Officer","lko.officer@example.gov.in","9000000012","ROLE_GRIEVANCE_OFFICER"),
                ("USR_LKO_LEGAL","JUR_LUCKNOW","DES_LEGAL_ADVISER","USR_LKO_MANAGER","lucknow.legal",officerHash,"Lucknow Legal Adviser","lko.legal@example.gov.in","9000000015","ROLE_LEGAL_ADVISER"),
                ("USR_HELPDESK","JUR_LUCKNOW","DES_HELPDESK","USR_LKO_OFFICER","helpdesk",officerHash,"Lucknow Helpdesk Operator","helpdesk@example.gov.in","9000000013","ROLE_HELPDESK"),
                ("USR_LKO_VIEWER","JUR_LUCKNOW","DES_VIEWER","USR_HELPDESK","lucknow.viewer",officerHash,"Lucknow View-only Officer","lko.viewer@example.gov.in","9000000014","ROLE_VIEWER"),
                ("USR_KNP_MANAGER","JUR_KANPUR_NAGAR","DES_DISTRICT_MANAGER","USR_STATE_NODAL","kanpur.manager",officerHash,"Kanpur Nagar District Manager","knp.manager@example.gov.in","9000000020","ROLE_DISTRICT_MANAGER"),
                ("USR_KNP_REVIEWER","JUR_KANPUR_NAGAR","DES_REVIEWER","USR_KNP_MANAGER","kanpur.reviewer",officerHash,"Kanpur Nagar Reviewing Officer","knp.reviewer@example.gov.in","9000000021","ROLE_REVIEWER"),
                ("USR_KNP_OFFICER","JUR_KANPUR_NAGAR","DES_OFFICER","USR_KNP_REVIEWER","kanpur.officer",officerHash,"Kanpur Nagar Grievance Officer","knp.officer@example.gov.in","9000000022","ROLE_GRIEVANCE_OFFICER"),
                ("USR_KNP_HELPDESK","JUR_KANPUR_NAGAR","DES_HELPDESK","USR_KNP_OFFICER","kanpur.helpdesk",officerHash,"Kanpur Nagar Helpdesk Operator","knp.helpdesk@example.gov.in","9000000023","ROLE_HELPDESK"),
                ("USR_KNP_VIEWER","JUR_KANPUR_NAGAR","DES_VIEWER","USR_KNP_HELPDESK","kanpur.viewer",officerHash,"Kanpur Nagar View-only Officer","knp.viewer@example.gov.in","9000000024","ROLE_VIEWER")
            };
            foreach (var u in users)
            {
                Exec("INSERT OR IGNORE INTO users (id,organization_id,jurisdiction_id,designation_id,manager_id,username,password_hash,full_name,email,phone) VALUES (?,'ORG_UP',?,?,?,?,?,?,?,?)",
                    u.Id, u.Jur, u.Des, u.Mgr, u.Username, u.Hash, u.Name, u.Email, u.Phone);
                Exec("INSERT OR IGNORE INTO user_roles (user_id,role_id) VALUES (?,?)", u.Id, u.Role);
                Exec("UPDATE users SET manager_id=? WHERE id=?", u.Mgr, u.Id);
            }

            var categories = new (string Id, string? Parent, string Name, string Code, int Level)[]
            {
                ("CAT_CIVIC",null,"Civic Infrastructure","CIVIC",1),("CAT_ROADS","CAT_CIVIC","Roads and Footpaths","ROADS",2),("CAT_POTHOLE","CAT_ROADS","Potholes and Road Damage","POTHOLE",3),
                ("CAT_STREETLIGHT","CAT_CIVIC","Street Lighting","STREETLIGHT",2),("CAT_DRAINAGE","CAT_CIVIC","Drainage and Waterlogging","DRAINAGE",2),("CAT_WATER",null,"Water Supply","WATER",1),
                ("CAT_WATER_SHORTAGE","CAT_WATER","Water Shortage","WATER_SHORTAGE",2),("CAT_WATER_QUALITY","CAT_WATER","Water Quality","WATER_QUALITY",2),("CAT_REVENUE",null,"Revenue and Land Records","REVENUE",1),
                ("CAT_MUTATION","CAT_REVENUE","Mutation Delay","MUTATION",2),("CAT_RECORD_CORRECTION","CAT_REVENUE","Land Record Correction","LAND_RECORD_CORRECTION",2),("CAT_HEALTH",null,"Health Services","HEALTH",1),
                ("CAT_HOSPITAL","CAT_HEALTH","Hospital Services","HOSPITAL",2),("CAT_MEDICINE","CAT_HOSPITAL","Medicine Not Available","MEDICINE",3),("CAT_EDUCATION",null,"Education","EDUCATION",1),
                ("CAT_SCHOLARSHIP","CAT_EDUCATION","Scholarship and Student Benefit","SCHOLARSHIP",2),("CAT_WELFARE",null,"Social Welfare","WELFARE",1),("CAT_PENSION","CAT_WELFARE","Pension Delay","PENSION",2),
                ("CAT_POWER",null,"Electricity Services","POWER",1),("CAT_POWER_OUTAGE","CAT_POWER","Power Outage","POWER_OUTAGE",2),("CAT_SAFETY",null,"Police and Public Safety","SAFETY",1),
                ("CAT_PUBLIC_SAFETY","CAT_SAFETY","Public Safety Concern","PUBLIC_SAFETY",2)
            };
            foreach (var c in categories)
                Exec("INSERT OR IGNORE INTO categories (id,organization_id,parent_id,name,code,description,level,public_label) VALUES (?,'ORG_UP',?,?,?,?,?,?)", c.Id, c.Parent, c.Name, c.Code, c.Name, c.Level, c.Name);
            foreach (var p in new[] { ("PRI_URGENT", "Urgent", "URGENT", 24, 4, 1), ("PRI_HIGH", "High", "HIGH", 48, 8, 2), ("PRI_MEDIUM", "Medium", "MEDIUM", 72, 12, 3), ("PRI_LOW", "Low", "LOW", 120, 24, 4) })
                Exec("INSERT OR IGNORE INTO priorities (id,organization_id,name,code,sla_hours,warning_hours,sort_order) VALUES (?,'ORG_UP',?,?,?,?,?)", p.Item1, p.Item2, p.Item3, p.Item4, p.Item5, p.Item6);
            Exec("INSERT OR IGNORE INTO routing_rules (id,organization_id,target_designation_id,weight,is_active) VALUES ('ROUTE_DEFAULT','ORG_UP','DES_OFFICER',10,1)");
            Exec("INSERT OR IGNORE INTO routing_rules (id,organization_id,priority_id,target_designation_id,weight,is_active) VALUES ('ROUTE_URGENT','ORG_UP','PRI_URGENT','DES_DISTRICT_MANAGER',100,1)");
            Exec("INSERT OR IGNORE INTO escalation_rules (id,organization_id,from_escalation_level,to_escalation_level,after_breach_minutes,target_type,repeat_allowed,max_escalation_level,is_active) VALUES ('ESC_MANAGER_1','ORG_UP',0,1,0,'MANAGER',0,3,1)");
            Exec("INSERT OR IGNORE INTO escalation_rules (id,organization_id,from_escalation_level,to_escalation_level,after_breach_minutes,target_type,target_designation_id,repeat_allowed,max_escalation_level,is_active) VALUES ('ESC_STATE_2','ORG_UP',1,2,360,'DESIGNATION','DES_STATE_NODAL',0,3,1)");
            Exec("INSERT OR IGNORE INTO public_users (id,full_name,mobile,email,address) VALUES ('PUB_DEMO','Demo Citizen','9876543210','citizen@example.com','Lucknow, Uttar Pradesh')");
            var due = DateTimeOffset.UtcNow.AddHours(48).ToString("O", CultureInfo.InvariantCulture);
            Exec("INSERT OR IGNORE INTO grievances (id,reference_no,organization_id,public_user_id,requester_name,requester_mobile,requester_email,requester_address,jurisdiction_id,category_id,priority_id,title,description,status,current_assignee_id,current_designation_id,sla_due_at) VALUES ('GRV_DEMO_1','UPGR-2026-000001','ORG_UP','PUB_DEMO','Demo Citizen','9876543210','citizen@example.com','Lucknow','JUR_LUCKNOW','CAT_POTHOLE','PRI_HIGH','Large pothole near school','A large pothole is causing traffic risk near the school entrance.','ASSIGNED','USR_LKO_OFFICER','DES_OFFICER',?)", due);
            Exec("INSERT OR IGNORE INTO grievance_history (id,grievance_id,event_type,new_status,new_assignee_id,new_jurisdiction_id,new_category_id,internal_message,public_message,is_public_visible,actor_public_user_id) VALUES ('HIST_DEMO_1','GRV_DEMO_1','CASE_CREATED','OPEN',NULL,'JUR_LUCKNOW','CAT_POTHOLE','Grievance submitted by citizen.','Complaint submitted successfully.',1,'PUB_DEMO')");
            Exec("INSERT OR IGNORE INTO grievance_history (id,grievance_id,event_type,previous_status,new_status,new_assignee_id,internal_message,public_message,is_public_visible,actor_internal_user_id) VALUES ('HIST_DEMO_2','GRV_DEMO_1','CASE_ASSIGNED','OPEN','ASSIGNED','USR_LKO_OFFICER','Automatically routed to Lucknow Grievance Officer.','Complaint assigned to the concerned office.',1,'USR_ADMIN')");
            var closedDue = DateTimeOffset.UtcNow.AddDays(-2).ToString("O", CultureInfo.InvariantCulture);
            Exec("INSERT OR IGNORE INTO grievances (id,reference_no,organization_id,public_user_id,requester_name,requester_mobile,requester_email,requester_address,jurisdiction_id,category_id,priority_id,title,description,status,current_assignee_id,current_designation_id,sla_due_at,resolution_summary,closure_summary,resolved_at,reviewed_at,closed_at) VALUES ('GRV_DEMO_CLOSED','UPGR-2026-000002','ORG_UP','PUB_DEMO','Demo Citizen','9876543210','citizen@example.com','Lucknow','JUR_LUCKNOW','CAT_STREETLIGHT','PRI_MEDIUM','Resolved street-light complaint','A demonstration grievance retained in closed status so the citizen reopen API can be exercised.','CLOSED','USR_LKO_OFFICER','DES_OFFICER',?,'The street light was repaired and verified.','Closed after successful verification.',datetime('now','-2 days'),datetime('now','-2 days'),datetime('now','-1 day'))", closedDue);
            Exec("INSERT OR IGNORE INTO grievance_history (id,grievance_id,event_type,new_status,new_assignee_id,new_jurisdiction_id,new_category_id,internal_message,public_message,is_public_visible,actor_public_user_id) VALUES ('HIST_DEMO_CLOSED_1','GRV_DEMO_CLOSED','CASE_CREATED','OPEN','USR_LKO_OFFICER','JUR_LUCKNOW','CAT_STREETLIGHT','Demonstration grievance submitted.','Complaint submitted successfully.',1,'PUB_DEMO')");
            Exec("INSERT OR IGNORE INTO grievance_history (id,grievance_id,event_type,previous_status,new_status,new_assignee_id,internal_message,public_message,is_public_visible,actor_internal_user_id) VALUES ('HIST_DEMO_CLOSED_2','GRV_DEMO_CLOSED','CASE_RESOLVED','IN_PROGRESS','RESOLVED','USR_LKO_OFFICER','Demonstration resolution recorded.','The complaint was resolved.',1,'USR_LKO_OFFICER')");
            Exec("INSERT OR IGNORE INTO grievance_history (id,grievance_id,event_type,previous_status,new_status,new_assignee_id,internal_message,public_message,is_public_visible,actor_internal_user_id) VALUES ('HIST_DEMO_CLOSED_3','GRV_DEMO_CLOSED','CASE_CLOSED','RESOLVED','CLOSED','USR_LKO_OFFICER','Demonstration grievance closed.','The complaint was closed after verification.',1,'USR_LKO_REVIEWER')");
            Exec("INSERT OR IGNORE INTO notification_templates (id,organization_id,event_code,channel,title_template,body_template) VALUES ('TPL_SUBMIT_INAPP','ORG_UP','CASE_SUBMITTED','IN_APP','Grievance submitted','Your grievance {{referenceNo}} has been submitted.')");
            Exec("INSERT OR IGNORE INTO notification_templates (id,organization_id,event_code,channel,title_template,body_template) VALUES ('TPL_ASSIGN_INAPP','ORG_UP','CASE_ASSIGNED','IN_APP','New grievance assigned','Grievance {{referenceNo}} has been assigned to you.')");
            Exec("INSERT OR IGNORE INTO notification_templates (id,organization_id,event_code,channel,title_template,body_template) VALUES ('TPL_ESC_INAPP','ORG_UP','CASE_ESCALATED','IN_APP','Grievance escalated','Grievance {{referenceNo}} has been escalated for attention.')");
            Exec("INSERT OR IGNORE INTO legal_cases (id,case_number,organization_id,grievance_id,jurisdiction_id,title,case_type,court_name,filing_date,petitioner,respondent,contact_mobile,description,status,current_assignee_id,created_by_internal_user_id) VALUES ('CASE_DEMO_1','UPCASE-2026-000001','ORG_UP','GRV_DEMO_1','JUR_LUCKNOW','Demonstration Commission Case','Commission Complaint','UP Scheduled Castes & Scheduled Tribes Commission','2026-10-01','Demo Citizen','Concerned Authority','9876543210','Demonstration legal case linked to the sample grievance for V2 case and hearing testing.','ACTIVE','USR_LKO_OFFICER','USR_ADMIN')");
            Exec("INSERT OR IGNORE INTO legal_advisers (id,organization_id,jurisdiction_id,adviser_type,name,enrollment_number,bar_council,specialization,mobile,email,address,user_id,is_active,notes,created_by_internal_user_id) VALUES ('LAW_DEMO_1','ORG_UP','JUR_LUCKNOW','LEGAL_ADVISER','Lucknow Legal Adviser','UP-LEGAL-0001','Uttar Pradesh State Bar Council','Commission and public law','9000000015','lko.legal@example.gov.in','Lucknow, Uttar Pradesh','USR_LKO_LEGAL',1,'Seeded V2 Phase 5 legal adviser.','USR_ADMIN')");
            Exec("INSERT OR IGNORE INTO legal_case_adviser_assignments (id,legal_case_id,legal_adviser_id,status,assigned_by_internal_user_id,assigned_at,current_progress_percentage,notes) VALUES ('LCA_DEMO_1','CASE_DEMO_1','LAW_DEMO_1','ACTIVE','USR_ADMIN',CURRENT_TIMESTAMP,20,'Seeded adviser assignment for the demonstration case.')");
            Exec("INSERT OR IGNORE INTO case_activity (id,legal_case_id,event_type,message,actor_internal_user_id) VALUES ('CACT_DEMO_1','CASE_DEMO_1','CASE_CREATED','Demonstration case created.','USR_ADMIN')");
            var demoHearing = DateTimeOffset.UtcNow.AddDays(3).ToString("O", CultureInfo.InvariantCulture);
            Exec("INSERT OR IGNORE INTO case_hearings (id,legal_case_id,title,agenda,scheduled_at,duration_minutes,mode,venue,meeting_provider,status,created_by_internal_user_id,updated_by_internal_user_id) VALUES ('HRG_DEMO_1','CASE_DEMO_1','Initial hearing','Initial hearing for demonstration case.',?,'60','PHYSICAL','Commission Hearing Room','NONE','SCHEDULED','USR_LKO_OFFICER','USR_LKO_OFFICER')", demoHearing);
            Exec("INSERT OR IGNORE INTO case_activity (id,legal_case_id,event_type,message,actor_internal_user_id) VALUES ('CACT_DEMO_2','CASE_DEMO_1','HEARING_SCHEDULED','Demonstration hearing scheduled.','USR_LKO_OFFICER')");
            Exec("INSERT OR IGNORE INTO system_settings (key,value_json) VALUES ('public.reopenDays','{\"days\":7}')");
            Exec("INSERT OR IGNORE INTO system_settings (key,value_json) VALUES ('uploads.allowedExtensions','{\"extensions\":[\"pdf\",\"jpg\",\"jpeg\",\"png\",\"gif\",\"svg\",\"bmp\",\"webp\",\"tiff\",\"tif\",\"doc\",\"docx\",\"ppt\",\"pptx\",\"xls\",\"xlsx\",\"csv\",\"txt\",\"rtf\",\"mp3\",\"wav\",\"ogg\",\"wma\",\"aac\",\"m4a\",\"flac\",\"mp4\",\"webm\",\"avi\",\"mov\",\"wmv\",\"mkv\",\"mpeg\",\"3gp\"]}')");
        });
        initializer.Initialize();
    }
}
