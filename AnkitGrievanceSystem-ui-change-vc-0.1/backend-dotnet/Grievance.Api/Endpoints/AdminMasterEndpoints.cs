using System.Text.Json;

namespace Grievance.Api.Endpoints;

public static class AdminMasterEndpoints
{
    public static void MapAdminMasterEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/v1/admin").WithTags("Admin Configuration");
        g.MapGet("/organizations", Organizations);
        g.MapPost("/organizations", CreateOrganization);
        g.MapPut("/organizations/{id}", UpdateOrganization);
        g.MapGet("/jurisdictions", Jurisdictions);
        g.MapPost("/jurisdictions", CreateJurisdiction);
        g.MapPut("/jurisdictions/{id}", UpdateJurisdiction);
        g.MapGet("/designations", Designations);
        g.MapPost("/designations", CreateDesignation);
        g.MapPut("/designations/{id}", UpdateDesignation);
        g.MapGet("/categories", Categories);
        g.MapPost("/categories", CreateCategory);
        g.MapPut("/categories/{id}", UpdateCategory);
        g.MapGet("/priorities", Priorities);
        g.MapPost("/priorities", CreatePriority);
        g.MapPut("/priorities/{id}", UpdatePriority);
        g.MapGet("/routing-rules", RoutingRules);
        g.MapPost("/routing-rules", CreateRoutingRule);
        g.MapPut("/routing-rules/{id}", UpdateRoutingRule);
        g.MapGet("/escalation-rules", EscalationRules);
        g.MapPost("/escalation-rules", CreateEscalationRule);
        g.MapPut("/escalation-rules/{id}", UpdateEscalationRule);
        g.MapGet("/notification-templates", Templates);
        g.MapPost("/notification-templates", CreateTemplate);
        g.MapPut("/notification-templates/{id}", UpdateTemplate);
        g.MapGet("/settings", Settings);
        g.MapPut("/settings/{key}", UpdateSetting);
    }

    private static Actor Need(HttpContext c, AuthService a, string p) => a.RequireInternal(c, p);
    private static string Upper(string value) => value.Trim().ToUpperInvariant();
    private static void Changed(int count, string message = "Record not found.") { if (count == 0) throw AppException.NotFound(message); }

    private static IResult Organizations(HttpContext c, AuthService a, IDb db)
    {
        var actor = Need(c, a, "SETTINGS_MANAGE");
        if (!actor.IsProtected)
            throw AppException.Forbidden("The organization directory is restricted to a protected system administrator.");
        return ApiResults.Ok(db.All("SELECT * FROM organizations ORDER BY name"));
    }
    private static async Task<IResult> CreateOrganization(HttpContext c, AuthService a, IDb db, AuditService audit, CancellationToken ct)
    { var actor = Need(c, a, "SETTINGS_MANAGE"); if (!actor.IsProtected) throw AppException.Forbidden(); var b = await JsonBody.ReadAsync(c.Request, ct); var id = Ids.New("ORG"); var name = b.RequiredString("name", 3); var code = Upper(b.RequiredString("code", 2, 30)); var state = b.OptionalString("stateCode", 10); var active = b.OptionalBool("isActive", true); db.Execute("INSERT INTO organizations (id,name,code,state_code,is_active) VALUES (?,?,?,?,?)", id, name, code, state, active ? 1 : 0); audit.Write(c, "ORGANIZATION_CREATE", "ORGANIZATION", id); return ApiResults.Created(new { id, name, code, stateCode = state, isActive = active }); }
    private static async Task<IResult> UpdateOrganization(string id, HttpContext c, AuthService a, IDb db, AuditService audit, CancellationToken ct)
    { var actor = Need(c, a, "SETTINGS_MANAGE"); if (!actor.IsProtected) throw AppException.Forbidden(); var b = await JsonBody.ReadAsync(c.Request, ct); var name = b.RequiredString("name", 3); var code = Upper(b.RequiredString("code", 2, 30)); var state = b.OptionalString("stateCode", 10); var active = b.RequiredBool("isActive"); Changed(db.Execute("UPDATE organizations SET name=?,code=?,state_code=?,is_active=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", name, code, state, active ? 1 : 0, id), "Organisation not found."); audit.Write(c, "ORGANIZATION_UPDATE", "ORGANIZATION", id); return ApiResults.Ok(new { id, name, code, stateCode = state, isActive = active }); }

    private static IResult Jurisdictions(HttpContext c, AuthService a, IDb db, AdminPolicy policy)
    { var actor = Need(c, a, "JURISDICTION_MANAGE"); var admin = policy.Load(actor.Sub); var rows = admin.IsProtected ? db.All("SELECT j.*,p.name AS parent_name FROM jurisdiction_units j LEFT JOIN jurisdiction_units p ON p.id=j.parent_id ORDER BY j.sort_order,j.name") : db.All("SELECT j.*,p.name AS parent_name FROM jurisdiction_units j LEFT JOIN jurisdiction_units p ON p.id=j.parent_id WHERE j.organization_id=? ORDER BY j.sort_order,j.name", admin.OrganizationId); return ApiResults.Ok(rows); }
    private static async Task<IResult> CreateJurisdiction(HttpContext c, AuthService a, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    { var actor = Need(c, a, "JURISDICTION_MANAGE"); var admin = policy.Load(actor.Sub); var b = await JsonBody.ReadAsync(c.Request, ct); var org = b.RequiredString("organizationId"); if (!admin.IsProtected && org != admin.OrganizationId) throw AppException.Forbidden(); var id = Ids.New("JUR"); var parent = b.OptionalString("parentId"); var code = Upper(b.RequiredString("code", 2)); var name = b.RequiredString("name", 2); var type = b.Enum("unitType", "STATE", "DISTRICT", "DIVISION", "BLOCK", "OFFICE", "OTHER"); var state = b.OptionalString("stateCode"); var district = b.OptionalString("districtCode"); var sort = b.OptionalInt("sortOrder", 0); var active = b.OptionalBool("isActive", true); if (parent is not null && db.One("SELECT id FROM jurisdiction_units WHERE id=? AND organization_id=?", parent, org) is null) throw AppException.Conflict("Parent jurisdiction must belong to the same organisation."); db.Execute("INSERT INTO jurisdiction_units (id,organization_id,parent_id,code,name,unit_type,state_code,district_code,sort_order,is_active) VALUES (?,?,?,?,?,?,?,?,?,?)", id, org, parent, code, name, type, state, district, sort, active ? 1 : 0); audit.Write(c, "JURISDICTION_CREATE", "JURISDICTION", id); return ApiResults.Created(new { id, organizationId = org, parentId = parent, code, name, unitType = type, stateCode = state, districtCode = district, sortOrder = sort, isActive = active }); }
    private static async Task<IResult> UpdateJurisdiction(string id, HttpContext c, AuthService a, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    {
        var actor = Need(c, a, "JURISDICTION_MANAGE");
        var admin = policy.Load(actor.Sub);
        var current = db.One("SELECT * FROM jurisdiction_units WHERE id=?", id) ?? throw AppException.NotFound();
        var organizationId = Convert.ToString(current["organization_id"], CultureInfo.InvariantCulture)!;
        if (!admin.IsProtected && organizationId != admin.OrganizationId)
            throw AppException.NotFound();

        var b = await JsonBody.ReadAsync(c.Request, ct);
        var parent = b.OptionalString("parentId");
        if (parent == id)
            throw AppException.Conflict("A jurisdiction cannot be its own parent.");

        if (parent is not null)
        {
            var parentRow = db.One("SELECT organization_id FROM jurisdiction_units WHERE id=?", parent)
                ?? throw AppException.NotFound("Parent jurisdiction not found.");
            if (Convert.ToString(parentRow["organization_id"], CultureInfo.InvariantCulture) != organizationId)
                throw AppException.Conflict("Parent jurisdiction must belong to the same organisation.");

            var createsCycle = db.One(
                """
                WITH RECURSIVE descendants(id) AS (
                    SELECT id FROM jurisdiction_units WHERE parent_id=?
                    UNION
                    SELECT child.id
                    FROM jurisdiction_units child
                    JOIN descendants parentNode ON child.parent_id=parentNode.id
                )
                SELECT id FROM descendants WHERE id=? LIMIT 1
                """, id, parent) is not null;
            if (createsCycle)
                throw AppException.Conflict("A jurisdiction cannot be moved beneath one of its descendants.");
        }

        var code = Upper(b.RequiredString("code", 2));
        var name = b.RequiredString("name", 2);
        var type = b.Enum("unitType", "STATE", "DISTRICT", "DIVISION", "BLOCK", "OFFICE", "OTHER");
        var state = b.OptionalString("stateCode");
        var district = b.OptionalString("districtCode");
        var sort = b.OptionalInt("sortOrder", 0);
        var active = b.RequiredBool("isActive");
        Changed(db.Execute("UPDATE jurisdiction_units SET parent_id=?,code=?,name=?,unit_type=?,state_code=?,district_code=?,sort_order=?,is_active=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", parent, code, name, type, state, district, sort, active ? 1 : 0, id));
        audit.Write(c, "JURISDICTION_UPDATE", "JURISDICTION", id);
        return ApiResults.Ok(new { id, parentId = parent, code, name, unitType = type, stateCode = state, districtCode = district, sortOrder = sort, isActive = active });
    }

    private static IResult Designations(HttpContext c, AuthService a, IDb db, AdminPolicy policy)
    { var actor = Need(c, a, "DESIGNATION_MANAGE"); var admin = policy.Load(actor.Sub); var rows = admin.IsProtected ? db.All("SELECT d.*,m.name AS manager_designation_name,m.rank_level AS manager_rank_level,1 AS can_edit FROM designations d LEFT JOIN designations m ON m.id=d.manager_designation_id ORDER BY d.rank_level DESC,d.name") : db.All("SELECT d.*,m.name AS manager_designation_name,m.rank_level AS manager_rank_level,CASE WHEN d.rank_level<? THEN 1 ELSE 0 END AS can_edit FROM designations d LEFT JOIN designations m ON m.id=d.manager_designation_id WHERE d.organization_id=? AND d.rank_level<=? ORDER BY d.rank_level DESC,d.name", admin.RankLevel, admin.OrganizationId, admin.RankLevel); return ApiResults.Ok(rows); }
    private static async Task<IResult> CreateDesignation(HttpContext c, AuthService a, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    { var actor = Need(c, a, "DESIGNATION_MANAGE"); var admin = policy.Load(actor.Sub); var b = await JsonBody.ReadAsync(c.Request, ct); var org = b.RequiredString("organizationId"); var rank = b.RequiredInt("rankLevel", 0); if (!admin.IsProtected && (org != admin.OrganizationId || rank >= admin.RankLevel)) throw AppException.Forbidden("You can create designations only below your own hierarchy and inside your organisation."); var manager = b.OptionalString("managerDesignationId"); ValidateManagerDesignation(db, org, rank, manager, admin); var id = Ids.New("DES"); var name = b.RequiredString("name", 2); var code = Upper(b.RequiredString("code", 2)); var scope = b.Enum("scopeType", "STATE", "DISTRICT", "LOCAL", "ANY"); var description = b.OptionalString("description"); var active = b.OptionalBool("isActive", true); db.Execute("INSERT INTO designations (id,organization_id,name,code,rank_level,manager_designation_id,scope_type,description,is_active) VALUES (?,?,?,?,?,?,?,?,?)", id, org, name, code, rank, manager, scope, description, active ? 1 : 0); audit.Write(c, "DESIGNATION_CREATE", "DESIGNATION", id); return ApiResults.Created(new { id, organizationId = org, name, code, rankLevel = rank, managerDesignationId = manager, scopeType = scope, description, isActive = active }); }
    private static async Task<IResult> UpdateDesignation(string id, HttpContext c, AuthService a, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    { var actor = Need(c, a, "DESIGNATION_MANAGE"); var admin = policy.Load(actor.Sub); var current = db.One("SELECT organization_id,rank_level FROM designations WHERE id=?", id) ?? throw AppException.NotFound(); var org = Convert.ToString(current["organization_id"], CultureInfo.InvariantCulture)!; if (!admin.IsProtected && org != admin.OrganizationId) throw AppException.NotFound(); var b = await JsonBody.ReadAsync(c.Request, ct); var rank = b.RequiredInt("rankLevel", 0); if (!admin.IsProtected && (Convert.ToInt32(current["rank_level"], CultureInfo.InvariantCulture) >= admin.RankLevel || rank >= admin.RankLevel)) throw AppException.Forbidden(); var manager = b.OptionalString("managerDesignationId"); if (manager == id) throw AppException.Conflict("A designation cannot report to itself."); ValidateManagerDesignation(db, org, rank, manager, admin); var name = b.RequiredString("name", 2); var code = Upper(b.RequiredString("code", 2)); var scope = b.Enum("scopeType", "STATE", "DISTRICT", "LOCAL", "ANY"); var description = b.OptionalString("description"); var active = b.RequiredBool("isActive"); Changed(db.Execute("UPDATE designations SET name=?,code=?,rank_level=?,manager_designation_id=?,scope_type=?,description=?,is_active=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", name, code, rank, manager, scope, description, active ? 1 : 0, id)); audit.Write(c, "DESIGNATION_UPDATE", "DESIGNATION", id); return ApiResults.Ok(new { id, name, code, rankLevel = rank, managerDesignationId = manager, scopeType = scope, description, isActive = active }); }
    private static void ValidateManagerDesignation(IDb db, string org, int rank, string? manager, AdminActor actor) { if (manager is null) return; var row = db.One("SELECT rank_level FROM designations WHERE id=? AND organization_id=?", manager, org) ?? throw AppException.NotFound("Reporting designation not found."); var managerRank = Convert.ToInt32(row["rank_level"], CultureInfo.InvariantCulture); if (managerRank <= rank) throw AppException.Conflict("The reporting designation must have a higher rank level."); if (!actor.IsProtected && managerRank > actor.RankLevel) throw AppException.Forbidden("The reporting designation is outside your visible hierarchy."); }

    private static IResult Categories(HttpContext c, AuthService a, IDb db, AdminPolicy policy) { var actor = Need(c, a, "CATEGORY_MANAGE"); var admin = policy.Load(actor.Sub); return ApiResults.Ok(admin.IsProtected ? db.All("SELECT c.*,p.name AS parent_name FROM categories c LEFT JOIN categories p ON p.id=c.parent_id ORDER BY c.level,c.name") : db.All("SELECT c.*,p.name AS parent_name FROM categories c LEFT JOIN categories p ON p.id=c.parent_id WHERE c.organization_id=? ORDER BY c.level,c.name", admin.OrganizationId)); }
    private static async Task<IResult> CreateCategory(HttpContext c, AuthService a, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    { var actor = Need(c, a, "CATEGORY_MANAGE"); var admin = policy.Load(actor.Sub); var b = await JsonBody.ReadAsync(c.Request, ct); var org = b.RequiredString("organizationId"); if (!admin.IsProtected && org != admin.OrganizationId) throw AppException.Forbidden(); var parent = b.OptionalString("parentId"); var level = 1; if (parent is not null) { var p = db.One("SELECT level,organization_id FROM categories WHERE id=?", parent) ?? throw AppException.NotFound("Parent category not found."); if (Convert.ToString(p["organization_id"], CultureInfo.InvariantCulture) != org) throw AppException.Conflict("Parent category belongs to another organisation."); level = Convert.ToInt32(p["level"], CultureInfo.InvariantCulture) + 1; } var id = Ids.New("CAT"); var code = Upper(b.RequiredString("code", 2)); var name = b.RequiredString("name", 2); var description = b.OptionalString("description"); var active = b.OptionalBool("isActive", true); db.Execute("INSERT INTO categories (id,organization_id,parent_id,code,name,level,description,is_active) VALUES (?,?,?,?,?,?,?,?)", id, org, parent, code, name, level, description, active ? 1 : 0); audit.Write(c, "CATEGORY_CREATE", "CATEGORY", id); return ApiResults.Created(new { id, organizationId = org, parentId = parent, code, name, level, description, isActive = active }); }
    private static async Task<IResult> UpdateCategory(string id, HttpContext c, AuthService a, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    { var actor = Need(c, a, "CATEGORY_MANAGE"); var admin = policy.Load(actor.Sub); var current = db.One("SELECT organization_id FROM categories WHERE id=?", id) ?? throw AppException.NotFound(); var org = Convert.ToString(current["organization_id"], CultureInfo.InvariantCulture)!; if (!admin.IsProtected && org != admin.OrganizationId) throw AppException.NotFound(); var b = await JsonBody.ReadAsync(c.Request, ct); var parent = b.OptionalString("parentId"); if (parent == id) throw AppException.Conflict("A category cannot be its own parent."); var level = 1; if (parent is not null) { var p = db.One("SELECT level,organization_id FROM categories WHERE id=?", parent) ?? throw AppException.NotFound("Parent category not found."); if (Convert.ToString(p["organization_id"], CultureInfo.InvariantCulture) != org) throw AppException.Conflict("Parent category belongs to another organisation."); level = Convert.ToInt32(p["level"], CultureInfo.InvariantCulture) + 1; } var code = Upper(b.RequiredString("code", 2)); var name = b.RequiredString("name", 2); var description = b.OptionalString("description"); var active = b.RequiredBool("isActive"); Changed(db.Execute("UPDATE categories SET parent_id=?,code=?,name=?,level=?,description=?,is_active=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", parent, code, name, level, description, active ? 1 : 0, id)); audit.Write(c, "CATEGORY_UPDATE", "CATEGORY", id); return ApiResults.Ok(new { id, parentId = parent, code, name, level, description, isActive = active }); }

    private static IResult Priorities(HttpContext c, AuthService a, IDb db, AdminPolicy policy) { var actor = Need(c, a, "PRIORITY_MANAGE"); var admin = policy.Load(actor.Sub); return ApiResults.Ok(admin.IsProtected ? db.All("SELECT * FROM priorities ORDER BY sort_order") : db.All("SELECT * FROM priorities WHERE organization_id=? ORDER BY sort_order", admin.OrganizationId)); }
    private static async Task<IResult> CreatePriority(HttpContext c, AuthService a, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    { var actor = Need(c, a, "PRIORITY_MANAGE"); var admin = policy.Load(actor.Sub); var b = await JsonBody.ReadAsync(c.Request, ct); var org = b.RequiredString("organizationId"); if (!admin.IsProtected && org != admin.OrganizationId) throw AppException.Forbidden(); var id = Ids.New("PRI"); var code = Upper(b.RequiredString("code", 2)); var name = b.RequiredString("name", 2); var sla = b.RequiredInt("slaHours", 1); var near = b.RequiredInt("warningHours", 0); if (near >= sla) throw AppException.Validation(new { warningHours = new[] { "Warning hours must be lower than SLA hours." } }); var sort = b.OptionalInt("sortOrder", 0); var active = b.OptionalBool("isActive", true); db.Execute("INSERT INTO priorities (id,organization_id,code,name,sla_hours,warning_hours,sort_order,is_active) VALUES (?,?,?,?,?,?,?,?)", id, org, code, name, sla, near, sort, active ? 1 : 0); audit.Write(c, "PRIORITY_CREATE", "PRIORITY", id); return ApiResults.Created(new { id, organizationId = org, code, name, slaHours = sla, warningHours = near, sortOrder = sort, isActive = active }); }
    private static async Task<IResult> UpdatePriority(string id, HttpContext c, AuthService a, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    { var actor = Need(c, a, "PRIORITY_MANAGE"); var admin = policy.Load(actor.Sub); var current = db.One("SELECT organization_id FROM priorities WHERE id=?", id) ?? throw AppException.NotFound(); if (!admin.IsProtected && Convert.ToString(current["organization_id"], CultureInfo.InvariantCulture) != admin.OrganizationId) throw AppException.NotFound(); var b = await JsonBody.ReadAsync(c.Request, ct); var code = Upper(b.RequiredString("code", 2)); var name = b.RequiredString("name", 2); var sla = b.RequiredInt("slaHours", 1); var near = b.RequiredInt("warningHours", 0); if (near >= sla) throw AppException.Validation(new { warningHours = new[] { "Warning hours must be lower than SLA hours." } }); var sort = b.RequiredInt("sortOrder"); var active = b.RequiredBool("isActive"); Changed(db.Execute("UPDATE priorities SET code=?,name=?,sla_hours=?,warning_hours=?,sort_order=?,is_active=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", code, name, sla, near, sort, active ? 1 : 0, id)); audit.Write(c, "PRIORITY_UPDATE", "PRIORITY", id); return ApiResults.Ok(new { id, code, name, slaHours = sla, warningHours = near, sortOrder = sort, isActive = active }); }

    private static IResult RoutingRules(HttpContext c, AuthService a, IDb db, AdminPolicy policy) { var actor = Need(c, a, "ROUTING_RULE_MANAGE"); var admin = policy.Load(actor.Sub); var sql = "SELECT rr.*,j.name AS jurisdiction_name,c.name AS category_name,p.name AS priority_name,d.name AS target_designation_name,r.name AS target_role_name,u.full_name AS target_user_name FROM routing_rules rr LEFT JOIN jurisdiction_units j ON j.id=rr.jurisdiction_id LEFT JOIN categories c ON c.id=rr.category_id LEFT JOIN priorities p ON p.id=rr.priority_id LEFT JOIN designations d ON d.id=rr.target_designation_id LEFT JOIN roles r ON r.id=rr.target_role_id LEFT JOIN users u ON u.id=rr.target_user_id"; return ApiResults.Ok(admin.IsProtected ? db.All(sql + " ORDER BY rr.weight DESC") : db.All(sql + " WHERE rr.organization_id=? AND (rr.target_role_id IS NULL OR rr.target_role_id NOT IN (SELECT id FROM roles WHERE is_protected=1)) AND (rr.target_user_id IS NULL OR rr.target_user_id NOT IN (SELECT ur.user_id FROM user_roles ur JOIN roles pr ON pr.id=ur.role_id WHERE pr.is_protected=1)) ORDER BY rr.weight DESC", admin.OrganizationId)); }
    private static async Task<IResult> CreateRoutingRule(HttpContext c, AuthService a, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    {
        var actor = Need(c, a, "ROUTING_RULE_MANAGE");
        var admin = policy.Load(actor.Sub);
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var org = b.RequiredString("organizationId");
        var data = ReadRouting(b);
        ValidateRuleTargets(db, policy, admin, org, data.role, data.user);
        ValidateRuleReferenceOrganizations(db, org, data.jurisdiction, data.category, data.priority, data.designation);
        ValidateRoutingUserTargetFilters(db, data.jurisdiction, data.designation, data.user);
        var id = Ids.New("ROUTE");
        db.Execute("INSERT INTO routing_rules (id,organization_id,jurisdiction_id,category_id,priority_id,target_designation_id,target_role_id,target_user_id,sla_override_hours,weight,is_active) VALUES (?,?,?,?,?,?,?,?,?,?,?)",
            id, org, data.jurisdiction, data.category, data.priority, data.designation, data.role, data.user, data.sla, data.weight, data.active ? 1 : 0);
        audit.Write(c, "ROUTING_RULE_CREATE", "ROUTING_RULE", id);
        return ApiResults.Created(new { id, organizationId = org });
    }
    private static async Task<IResult> UpdateRoutingRule(string id, HttpContext c, AuthService a, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    {
        var actor = Need(c, a, "ROUTING_RULE_MANAGE");
        var admin = policy.Load(actor.Sub);
        var current = db.One("SELECT organization_id FROM routing_rules WHERE id=?", id) ?? throw AppException.NotFound();
        var org = Convert.ToString(current["organization_id"], CultureInfo.InvariantCulture)!;
        if (!admin.IsProtected && org != admin.OrganizationId) throw AppException.NotFound();
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var data = ReadRouting(b);
        ValidateRuleTargets(db, policy, admin, org, data.role, data.user);
        ValidateRuleReferenceOrganizations(db, org, data.jurisdiction, data.category, data.priority, data.designation);
        ValidateRoutingUserTargetFilters(db, data.jurisdiction, data.designation, data.user);
        Changed(db.Execute("UPDATE routing_rules SET jurisdiction_id=?,category_id=?,priority_id=?,target_designation_id=?,target_role_id=?,target_user_id=?,sla_override_hours=?,weight=?,is_active=?,updated_at=CURRENT_TIMESTAMP WHERE id=?",
            data.jurisdiction, data.category, data.priority, data.designation, data.role, data.user, data.sla, data.weight, data.active ? 1 : 0, id));
        audit.Write(c, "ROUTING_RULE_UPDATE", "ROUTING_RULE", id);
        return ApiResults.Ok(new { id });
    }
    private static (string? jurisdiction, string? category, string? priority, string? designation, string? role, string? user, int? sla, int weight, bool active) ReadRouting(JsonBody b) { var slaElement = b.OptionalElement("slaOverrideHours"); int? sla = slaElement is not null && slaElement.Value.ValueKind == System.Text.Json.JsonValueKind.Number && slaElement.Value.TryGetInt32(out var n) ? n : null; return (b.OptionalString("jurisdictionId"), b.OptionalString("categoryId"), b.OptionalString("priorityId"), b.OptionalString("targetDesignationId"), b.OptionalString("targetRoleId"), b.OptionalString("targetUserId"), sla, b.OptionalInt("weight", 0), b.Root.TryGetProperty("isActive", out _) ? b.RequiredBool("isActive") : true); }

    private static IResult EscalationRules(HttpContext c, AuthService a, IDb db, AdminPolicy policy) { var actor = Need(c, a, "ESCALATION_RULE_MANAGE"); var admin = policy.Load(actor.Sub); var sql = "SELECT er.*,j.name AS jurisdiction_name,c.name AS category_name,p.name AS priority_name,d.name AS target_designation_name,r.name AS target_role_name,u.full_name AS target_user_name FROM escalation_rules er LEFT JOIN jurisdiction_units j ON j.id=er.jurisdiction_id LEFT JOIN categories c ON c.id=er.category_id LEFT JOIN priorities p ON p.id=er.priority_id LEFT JOIN designations d ON d.id=er.target_designation_id LEFT JOIN roles r ON r.id=er.target_role_id LEFT JOIN users u ON u.id=er.target_user_id"; return ApiResults.Ok(admin.IsProtected ? db.All(sql + " ORDER BY er.from_escalation_level,er.after_breach_minutes") : db.All(sql + " WHERE er.organization_id=? AND (er.target_role_id IS NULL OR er.target_role_id NOT IN (SELECT id FROM roles WHERE is_protected=1)) AND (er.target_user_id IS NULL OR er.target_user_id NOT IN (SELECT ur.user_id FROM user_roles ur JOIN roles pr ON pr.id=ur.role_id WHERE pr.is_protected=1)) ORDER BY er.from_escalation_level,er.after_breach_minutes", admin.OrganizationId)); }
    private static async Task<IResult> CreateEscalationRule(HttpContext c, AuthService a, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    {
        var actor = Need(c, a, "ESCALATION_RULE_MANAGE");
        var admin = policy.Load(actor.Sub);
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var org = b.RequiredString("organizationId");
        var data = ReadEscalation(b);
        ValidateRuleTargets(db, policy, admin, org, data.role, data.user);
        ValidateRuleReferenceOrganizations(db, org, data.jurisdiction, data.category, data.priority, data.designation);
        var id = Ids.New("ESCRULE");
        db.Execute("INSERT INTO escalation_rules (id,organization_id,jurisdiction_id,category_id,priority_id,from_escalation_level,to_escalation_level,after_breach_minutes,target_type,target_designation_id,target_role_id,target_user_id,repeat_allowed,max_escalation_level,public_message,is_active) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
            id, org, data.jurisdiction, data.category, data.priority, data.from, data.to, data.after, data.targetType, data.designation, data.role, data.user, data.repeat ? 1 : 0, data.max, data.message, data.active ? 1 : 0);
        audit.Write(c, "ESCALATION_RULE_CREATE", "ESCALATION_RULE", id);
        return ApiResults.Created(new { id, organizationId = org });
    }
    private static async Task<IResult> UpdateEscalationRule(string id, HttpContext c, AuthService a, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    {
        var actor = Need(c, a, "ESCALATION_RULE_MANAGE");
        var admin = policy.Load(actor.Sub);
        var current = db.One("SELECT organization_id FROM escalation_rules WHERE id=?", id) ?? throw AppException.NotFound();
        var org = Convert.ToString(current["organization_id"], CultureInfo.InvariantCulture)!;
        if (!admin.IsProtected && org != admin.OrganizationId) throw AppException.NotFound();
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var data = ReadEscalation(b);
        ValidateRuleTargets(db, policy, admin, org, data.role, data.user);
        ValidateRuleReferenceOrganizations(db, org, data.jurisdiction, data.category, data.priority, data.designation);
        Changed(db.Execute("UPDATE escalation_rules SET jurisdiction_id=?,category_id=?,priority_id=?,from_escalation_level=?,to_escalation_level=?,after_breach_minutes=?,target_type=?,target_designation_id=?,target_role_id=?,target_user_id=?,repeat_allowed=?,max_escalation_level=?,public_message=?,is_active=?,updated_at=CURRENT_TIMESTAMP WHERE id=?",
            data.jurisdiction, data.category, data.priority, data.from, data.to, data.after, data.targetType, data.designation, data.role, data.user, data.repeat ? 1 : 0, data.max, data.message, data.active ? 1 : 0, id));
        audit.Write(c, "ESCALATION_RULE_UPDATE", "ESCALATION_RULE", id);
        return ApiResults.Ok(new { id });
    }
    private static (string? jurisdiction, string? category, string? priority, int from, int to, int after, string targetType, string? designation, string? role, string? user, bool repeat, int max, string message, bool active) ReadEscalation(JsonBody b) => (b.OptionalString("jurisdictionId"), b.OptionalString("categoryId"), b.OptionalString("priorityId"), b.RequiredInt("fromEscalationLevel", 0), b.RequiredInt("toEscalationLevel", 1), b.RequiredInt("afterBreachMinutes", 0), b.Enum("targetType", "MANAGER", "DESIGNATION", "ROLE", "USER"), b.OptionalString("targetDesignationId"), b.OptionalString("targetRoleId"), b.OptionalString("targetUserId"), b.OptionalBool("repeatAllowed", false), b.RequiredInt("maxEscalationLevel", 1), b.RequiredString("publicMessage", 5), b.Root.TryGetProperty("isActive", out _) ? b.RequiredBool("isActive") : true);
    /// <summary>
    /// Database foreign keys guarantee referenced records exist, but do not guarantee that a rule
    /// and its referenced master records belong to the same tenant. Table names are fixed internal
    /// call-site constants, never request values.
    /// </summary>
    private static void ValidateRuleReferenceOrganizations(IDb db, string organizationId, string? jurisdictionId, string? categoryId, string? priorityId, string? designationId)
    {
        ValidateRuleReferenceOrganization(db, "jurisdiction_units", jurisdictionId, organizationId, "Jurisdiction");
        ValidateRuleReferenceOrganization(db, "categories", categoryId, organizationId, "Category");
        ValidateRuleReferenceOrganization(db, "priorities", priorityId, organizationId, "Priority");
        ValidateRuleReferenceOrganization(db, "designations", designationId, organizationId, "Target designation");
    }

    private static void ValidateRuleReferenceOrganization(IDb db, string tableName, string? referenceId, string organizationId, string referenceLabel)
    {
        if (referenceId is null) return;
        var row = db.One($"SELECT organization_id FROM {tableName} WHERE id=?", referenceId)
            ?? throw AppException.NotFound($"{referenceLabel} not found.");
        if (!string.Equals(Convert.ToString(row["organization_id"], CultureInfo.InvariantCulture), organizationId, StringComparison.Ordinal))
            throw AppException.Conflict($"{referenceLabel} must belong to the rule organisation.");
    }

    private static void ValidateRuleTargets(IDb db, AdminPolicy policy, AdminActor actor, string org, string? role, string? user) { if (!actor.IsProtected && org != actor.OrganizationId) throw AppException.Forbidden("Configuration can be changed only inside your organisation."); if (role is not null) { var r = db.One("SELECT organization_id FROM roles WHERE id=?", role) ?? throw AppException.NotFound("Target role not found."); if (Convert.ToString(r["organization_id"], CultureInfo.InvariantCulture) != org) throw AppException.Conflict("Rule targets must belong to the rule organisation."); policy.AssertCanManageRole(actor, role); } if (user is not null) { var u = db.One("SELECT organization_id FROM users WHERE id=?", user) ?? throw AppException.NotFound("Target user not found."); if (Convert.ToString(u["organization_id"], CultureInfo.InvariantCulture) != org) throw AppException.Conflict("Rule targets must belong to the rule organisation."); policy.AssertCanManageUser(actor, user); } }
    private static void ValidateRoutingUserTargetFilters(IDb db, string? jurisdiction, string? designation, string? user)
    {
        if (user is null) return;
        var target = db.One("SELECT jurisdiction_id,designation_id,is_active FROM users WHERE id=?", user);
        if (target is null || Convert.ToInt64(target["is_active"] ?? 0, CultureInfo.InvariantCulture) != 1)
            throw AppException.Conflict("Named target user must be an active user.");
        if (jurisdiction is not null && Convert.ToString(target["jurisdiction_id"], CultureInfo.InvariantCulture) != jurisdiction)
            throw AppException.Conflict("Named target user must belong to the selected jurisdiction.");
        if (designation is not null && Convert.ToString(target["designation_id"], CultureInfo.InvariantCulture) != designation)
            throw AppException.Conflict("Named target user must hold the selected target designation.");
    }

    private static IResult Templates(HttpContext c, AuthService a, IDb db, AdminPolicy policy) { var actor = Need(c, a, "NOTIFICATION_TEMPLATE_MANAGE"); var admin = policy.Load(actor.Sub); return ApiResults.Ok(admin.IsProtected ? db.All("SELECT * FROM notification_templates ORDER BY event_code,channel") : db.All("SELECT * FROM notification_templates WHERE organization_id=? ORDER BY event_code,channel", admin.OrganizationId)); }
    private static async Task<IResult> CreateTemplate(HttpContext c, AuthService a, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct) { var actor = Need(c, a, "NOTIFICATION_TEMPLATE_MANAGE"); var admin = policy.Load(actor.Sub); var b = await JsonBody.ReadAsync(c.Request, ct); var org = b.RequiredString("organizationId"); if (!admin.IsProtected && org != admin.OrganizationId) throw AppException.Forbidden(); var id = Ids.New("TPL"); var eventCode = Upper(b.RequiredString("eventCode", 2)); var channel = b.Enum("channel", "IN_APP", "EMAIL", "SMS"); var title = b.RequiredString("titleTemplate", 2); var body = b.RequiredString("bodyTemplate", 2); var active = b.OptionalBool("isActive", true); db.Execute("INSERT INTO notification_templates (id,organization_id,event_code,channel,title_template,body_template,is_active) VALUES (?,?,?,?,?,?,?)", id, org, eventCode, channel, title, body, active ? 1 : 0); audit.Write(c, "NOTIFICATION_TEMPLATE_CREATE", "NOTIFICATION_TEMPLATE", id); return ApiResults.Created(new { id, organizationId = org, eventCode, channel, titleTemplate = title, bodyTemplate = body, isActive = active }); }
    private static async Task<IResult> UpdateTemplate(string id, HttpContext c, AuthService a, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    {
        var actor = Need(c, a, "NOTIFICATION_TEMPLATE_MANAGE");
        var admin = policy.Load(actor.Sub);
        var template = db.One("SELECT organization_id FROM notification_templates WHERE id=?", id)
            ?? throw AppException.NotFound("Notification template not found.");
        if (!admin.IsProtected && Convert.ToString(template["organization_id"], CultureInfo.InvariantCulture) != admin.OrganizationId)
            throw AppException.NotFound("Notification template not found.");

        var b = await JsonBody.ReadAsync(c.Request, ct);
        var eventCode = Upper(b.RequiredString("eventCode", 2));
        var channel = b.Enum("channel", "IN_APP", "EMAIL", "SMS");
        var title = b.RequiredString("titleTemplate", 2);
        var body = b.RequiredString("bodyTemplate", 2);
        var active = b.RequiredBool("isActive");
        Changed(db.Execute("UPDATE notification_templates SET event_code=?,channel=?,title_template=?,body_template=?,is_active=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", eventCode, channel, title, body, active ? 1 : 0, id), "Notification template not found.");
        audit.Write(c, "NOTIFICATION_TEMPLATE_UPDATE", "NOTIFICATION_TEMPLATE", id);
        return ApiResults.Ok(new { id, eventCode, channel, titleTemplate = title, bodyTemplate = body, isActive = active });
    }
    private static IResult Settings(HttpContext c, AuthService a, IDb db)
    {
        var actor = Need(c, a, "SETTINGS_MANAGE");
        if (!actor.IsProtected)
            throw AppException.Forbidden("Global system settings are restricted to a protected system administrator.");
        return ApiResults.Ok(db.All("SELECT key,value_json AS valueJson,updated_at AS updatedAt FROM system_settings ORDER BY key"));
    }
    private static async Task<IResult> UpdateSetting(string key, HttpContext c, AuthService a, IDb db, AuditService audit, CancellationToken ct)
    {
        var actor = Need(c, a, "SETTINGS_MANAGE");
        if (!actor.IsProtected)
        {
            var message = key is "modules.legalManagement" or "modules.complianceManagement"
                ? "Only a protected system administrator can change optional module availability."
                : "Global system settings are restricted to a protected system administrator.";
            throw AppException.Forbidden(message);
        }

        var body = await JsonBody.ReadAsync(c.Request, ct);
        var value = body.OptionalElement("value") ?? throw AppException.Validation(new { value = new[] { "Required" } });
        var json = value.GetRawText();
        db.Execute("INSERT INTO system_settings (key,value_json,updated_by) VALUES (?,?,?) ON CONFLICT(key) DO UPDATE SET value_json=excluded.value_json,updated_by=excluded.updated_by,updated_at=CURRENT_TIMESTAMP", key, json, actor.Sub);
        audit.Write(c, "SETTING_UPDATE", "SETTING", key);
        return ApiResults.Ok(new { key, value });
    }
}
