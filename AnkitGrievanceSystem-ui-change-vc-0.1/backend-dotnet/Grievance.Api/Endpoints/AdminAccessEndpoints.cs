
namespace Grievance.Api.Endpoints;

public static class AdminAccessEndpoints
{
    public static void MapAdminAccessEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/v1/admin").WithTags("Users and Access");
        g.MapGet("/users", Users);
        g.MapGet("/users/eligible-managers", EligibleManagers);
        g.MapGet("/users/eligible-assignees", EligibleAssignees);
        g.MapGet("/users/{id}", UserDetail);
        g.MapPost("/users", CreateUser);
        g.MapPut("/users/{id}", UpdateUser);
        g.MapPatch("/users/{id}/status", UpdateUserStatus);
        g.MapGet("/roles", Roles);
        g.MapPost("/roles", CreateRole);
        g.MapGet("/roles/{id}", RoleDetail);
        g.MapPut("/roles/{id}", UpdateRole);
        g.MapPut("/roles/{id}/permissions", UpdateRolePermissions);
        g.MapGet("/permissions", Permissions);
    }

    private static Actor Need(HttpContext c, AuthService a, string p) => a.RequireInternal(c, p);
    private static string Upper(string value) => value.Trim().ToUpperInvariant();

    private static IResult Users(HttpContext c, AuthService auth, IDb db, AdminPolicy policy)
    {
        var actor = Need(c, auth, "USER_VIEW"); var admin = policy.Load(actor.Sub); var (page, pageSize, offset) = RequestHelpers.Pagination(c.Request.Query);
        var where = new List<string>(); var values = new List<object?>();
        if (admin.IsProtected) where.Add("1=1"); else { where.Add("(u.id=? OR (u.organization_id=? AND d.rank_level<? AND NOT EXISTS (SELECT 1 FROM user_roles x JOIN roles pr ON pr.id=x.role_id WHERE x.user_id=u.id AND pr.is_protected=1) AND u.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants ds ON ds.id=j.parent_id) SELECT id FROM descendants)))"); values.Add(admin.UserId); values.Add(admin.OrganizationId); values.Add(admin.RankLevel); values.Add(admin.JurisdictionId); }
        var search = c.Request.Query.Value("search"); if (search is not null) { where.Add("(u.full_name LIKE ? OR u.username LIKE ? OR u.email LIKE ? OR u.phone LIKE ?)"); var s = $"%{search}%"; values.AddRange([s, s, s, s]); }
        foreach (var (item, column) in new[] { ("jurisdictionId", "u.jurisdiction_id"), ("designationId", "u.designation_id") }) if (c.Request.Query.Value(item) is string v) { where.Add($"{column}=?"); values.Add(v); }
        if (c.Request.Query.Value("isActive") is string active) { where.Add("u.is_active=?"); values.Add(active.Equals("true", StringComparison.OrdinalIgnoreCase) ? 1 : 0); }
        var clause = string.Join(" AND ", where); var total = db.Long($"SELECT COUNT(*) FROM users u JOIN designations d ON d.id=u.designation_id WHERE {clause}", values.ToArray());
        var queryValues = new List<object?>(values) { pageSize, offset }; var rows = db.All($"SELECT u.id,u.username,u.full_name AS fullName,u.email,u.phone,u.manager_id AS managerId,u.is_active AS isActive,u.last_login_at AS lastLoginAt,j.id AS jurisdictionId,j.name AS jurisdictionName,d.id AS designationId,d.name AS designationName,d.rank_level AS rankLevel,GROUP_CONCAT(r.code) AS roleCodes FROM users u JOIN jurisdiction_units j ON j.id=u.jurisdiction_id JOIN designations d ON d.id=u.designation_id LEFT JOIN user_roles ur ON ur.user_id=u.id LEFT JOIN roles r ON r.id=ur.role_id WHERE {clause} GROUP BY u.id ORDER BY d.rank_level DESC,u.full_name LIMIT ? OFFSET ?", queryValues.ToArray());
        foreach (var row in rows) { row["isSelf"] = Convert.ToString(row["id"], CultureInfo.InvariantCulture) == admin.UserId; row["canEdit"] = admin.IsProtected || Convert.ToString(row["id"], CultureInfo.InvariantCulture) != admin.UserId; }
        return ApiResults.Paginated(rows, total, page, pageSize);
    }

    private static IResult EligibleManagers(HttpContext c, AuthService auth, IDb db, AdminPolicy policy)
    {
        var actor = Need(c, auth, "USER_VIEW"); var admin = policy.Load(actor.Sub); var jurisdiction = c.Request.Query.Value("jurisdictionId") ?? throw AppException.Validation(new { jurisdictionId = new[] { "Required" } }); var designation = c.Request.Query.Value("designationId") ?? throw AppException.Validation(new { designationId = new[] { "Required" } }); var exclude = c.Request.Query.Value("excludeUserId");
        var resolution = LoadEligibleManagerOptions(db, policy, admin, jurisdiction, designation, exclude);
        return ApiResults.Ok(new
        {
            managers = resolution.Managers,
            fallbackUsed = resolution.FallbackUsed,
            notice = resolution.Notice,
            configuredManagerDesignationId = resolution.ConfiguredManagerDesignationId,
            configuredManagerDesignationName = resolution.ConfiguredManagerDesignationName
        });
    }

    private static IResult EligibleAssignees(HttpContext c, AuthService auth, IDb db, AdminPolicy policy)
    {
        var actor = Need(c, auth, "USER_VIEW"); var admin = policy.Load(actor.Sub); var jurisdiction = c.Request.Query.Value("jurisdictionId") ?? actor.JurisdictionId; var designation = c.Request.Query.Value("designationId"); var org = c.Request.Query.Value("organizationId") ?? actor.OrganizationId;
        if (!admin.IsProtected && org != admin.OrganizationId) throw AppException.Forbidden();
        var rows = db.All("WITH RECURSIVE scope(id,parent_id,depth) AS (SELECT id,parent_id,0 FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id,j.parent_id,s.depth+1 FROM jurisdiction_units j JOIN scope s ON j.id=s.parent_id) SELECT u.id,u.full_name AS fullName,u.username,j.name AS jurisdictionName,d.name AS designationName,d.rank_level AS rankLevel,COUNT(g.id) AS openWorkload FROM users u JOIN designations d ON d.id=u.designation_id JOIN jurisdiction_units j ON j.id=u.jurisdiction_id JOIN scope s ON s.id=u.jurisdiction_id LEFT JOIN grievances g ON g.current_assignee_id=u.id AND g.status NOT IN ('CLOSED','REJECTED') WHERE u.is_active=1 AND u.organization_id=? AND (? IS NULL OR u.designation_id=?) AND (?=1 OR NOT EXISTS (SELECT 1 FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE ur.user_id=u.id AND r.is_protected=1)) AND EXISTS (SELECT 1 FROM user_roles ur JOIN role_permissions rp ON rp.role_id=ur.role_id JOIN permissions p ON p.id=rp.permission_id WHERE ur.user_id=u.id AND p.code='CASE_VIEW_ASSIGNED') GROUP BY u.id ORDER BY openWorkload,s.depth,u.full_name", jurisdiction, org, designation, designation, admin.IsProtected ? 1 : 0);
        return ApiResults.Ok(rows);
    }

    private const string UserDetailSql =
        """
        SELECT u.id,u.organization_id,u.jurisdiction_id,u.designation_id,u.manager_id,
               u.username,u.full_name,u.email,u.phone,u.is_active,u.last_login_at,u.created_at,u.updated_at,
               j.name AS jurisdiction_name,d.name AS designation_name,m.full_name AS manager_name
        FROM users u
        JOIN jurisdiction_units j ON j.id=u.jurisdiction_id
        JOIN designations d ON d.id=u.designation_id
        LEFT JOIN users m ON m.id=u.manager_id
        WHERE u.id=?
        """;

    private static IResult UserDetail(string id, HttpContext c, AuthService auth, IDb db, AdminPolicy policy)
    {
        var actor = Need(c, auth, "USER_VIEW"); var admin = policy.Load(actor.Sub);
        if (id != admin.UserId) policy.AssertCanManageUser(admin, id);
        var row = db.One(UserDetailSql, id) ?? throw AppException.NotFound();
        // A non-protected administrator must not learn the identity of a reporting manager they cannot manage.
        if (!admin.IsProtected && row["manager_id"] is string managerId && managerId != admin.UserId)
        {
            var manager = db.One(
                """
                SELECT u.id,u.organization_id,u.jurisdiction_id,u.designation_id,d.rank_level,
                       EXISTS (SELECT 1 FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE ur.user_id=u.id AND r.is_protected=1) AS is_protected
                FROM users u JOIN designations d ON d.id=u.designation_id WHERE u.id=?
                """, managerId);
            if (manager is null || !policy.CanManageUser(admin, manager)) { row["manager_id"] = null; row["manager_name"] = null; }
        }
        row["roleIds"] = db.All("SELECT role_id FROM user_roles WHERE user_id=?", id).Select(x => Convert.ToString(x["role_id"], CultureInfo.InvariantCulture)!).ToArray();
        row["roles"] = db.All("SELECT r.id,r.name,r.code FROM roles r JOIN user_roles ur ON ur.role_id=r.id WHERE ur.user_id=? ORDER BY r.name", id);
        row["canEdit"] = admin.IsProtected || id != admin.UserId;
        return ApiResults.Ok(row);
    }

    private static async Task<IResult> CreateUser(HttpContext c, AuthService auth, IDb db, AdminPolicy policy, PasswordService passwords, AuditService audit, CancellationToken ct)
    {
        var actor = Need(c, auth, "USER_CREATE"); var admin = policy.Load(actor.Sub); var b = await JsonBody.ReadAsync(c.Request, ct); var org = b.RequiredString("organizationId"); var jurisdiction = b.RequiredString("jurisdictionId"); var designation = b.RequiredString("designationId"); var manager = b.OptionalString("managerId"); var username = b.RequiredString("username", 3, 60); var password = b.RequiredString("password", 10, 100); var fullName = b.RequiredString("fullName", 2, 150); var email = b.Email("email"); var phone = b.OptionalString("phone", 10); ValidateOptionalPhone(phone); var active = b.OptionalBool("isActive", true); var roleIds = b.OptionalStringArray("roleIds"); if (roleIds.Length == 0) throw AppException.Validation(new { roleIds = new[] { "Select at least one role." } }); policy.AssertCanCreateUserAt(admin, org, jurisdiction, designation); policy.AssertRolesAssignable(admin, roleIds); AssertRoleOrg(db, roleIds, org); AssertManager(db, policy, admin, jurisdiction, designation, manager, null); if (db.One("SELECT id FROM users WHERE lower(username)=lower(?)", username) is not null) throw AppException.Conflict("Username already exists."); var id = Ids.New("USR"); db.Transaction((cn, tx) => { db.Execute(cn, tx, "INSERT INTO users (id,organization_id,jurisdiction_id,designation_id,manager_id,username,password_hash,full_name,email,phone,is_active) VALUES (?,?,?,?,?,?,?,?,?,?,?)", id, org, jurisdiction, designation, manager, username, passwords.Hash(password), fullName, string.IsNullOrWhiteSpace(email) ? null : email, string.IsNullOrWhiteSpace(phone) ? null : phone, active ? 1 : 0); foreach (var role in roleIds) db.Execute(cn, tx, "INSERT INTO user_roles (user_id,role_id) VALUES (?,?)", id, role); }); audit.Write(c, "USER_CREATE", "USER", id); return ApiResults.Created(new { id, organizationId = org, jurisdictionId = jurisdiction, designationId = designation, managerId = manager, username, fullName, email, phone, isActive = active, roleIds });
    }

    private static async Task<IResult> UpdateUser(string id, HttpContext c, AuthService auth, IDb db, AdminPolicy policy, PasswordService passwords, AuditService audit, CancellationToken ct)
    {
        var actor = Need(c, auth, "USER_UPDATE"); var admin = policy.Load(actor.Sub); var target = policy.AssertCanManageUser(admin, id); var b = await JsonBody.ReadAsync(c.Request, ct); var jurisdiction = b.RequiredString("jurisdictionId"); var designation = b.RequiredString("designationId"); var manager = b.OptionalString("managerId"); var fullName = b.RequiredString("fullName", 2, 150); var email = b.Email("email"); var phone = b.OptionalString("phone", 10); ValidateOptionalPhone(phone); var active = b.RequiredBool("isActive"); var roleIds = b.OptionalStringArray("roleIds"); if (roleIds.Length == 0) throw AppException.Validation(new { roleIds = new[] { "Select at least one role." } }); var org = Convert.ToString(target["organization_id"], CultureInfo.InvariantCulture)!; policy.AssertCanCreateUserAt(admin, org, jurisdiction, designation); policy.AssertRolesAssignable(admin, roleIds); AssertRoleOrg(db, roleIds, org); AssertManager(db, policy, admin, jurisdiction, designation, manager, id); var newPassword = b.OptionalString("newPassword", 100); if (!string.IsNullOrWhiteSpace(newPassword) && newPassword.Length < 10) throw AppException.Validation(new { newPassword = new[] { "Must contain between 10 and 100 characters." } }); var hash = string.IsNullOrWhiteSpace(newPassword) ? null : passwords.Hash(newPassword); var protectedTarget = Convert.ToInt64(target["is_protected"] ?? 0, CultureInfo.InvariantCulture) == 1; var currentRoles = db.All("SELECT role_id FROM user_roles WHERE user_id=?", id).Select(x => Convert.ToString(x["role_id"], CultureInfo.InvariantCulture)!).Order().ToArray(); if (protectedTarget && !currentRoles.SequenceEqual(roleIds.Order())) throw AppException.Conflict("Role membership is immutable for protected users."); db.Transaction((cn, tx) => { db.Execute(cn, tx, "UPDATE users SET jurisdiction_id=?,designation_id=?,manager_id=?,full_name=?,email=?,phone=?,is_active=?,password_hash=COALESCE(?,password_hash),updated_at=CURRENT_TIMESTAMP WHERE id=?", jurisdiction, designation, manager, fullName, string.IsNullOrWhiteSpace(email) ? null : email, string.IsNullOrWhiteSpace(phone) ? null : phone, active ? 1 : 0, hash, id); if (!protectedTarget) { db.Execute(cn, tx, "DELETE FROM user_roles WHERE user_id=?", id); foreach (var role in roleIds) db.Execute(cn, tx, "INSERT INTO user_roles (user_id,role_id) VALUES (?,?)", id, role); } }); audit.Write(c, "USER_UPDATE", "USER", id); return ApiResults.Ok(new { id, jurisdictionId = jurisdiction, designationId = designation, managerId = manager, fullName, email, phone, isActive = active, roleIds });
    }

    private static async Task<IResult> UpdateUserStatus(string id, HttpContext c, AuthService auth, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    { var actor = Need(c, auth, "USER_DEACTIVATE"); var admin = policy.Load(actor.Sub); policy.AssertCanManageUser(admin, id); var b = await JsonBody.ReadAsync(c.Request, ct); var active = b.RequiredBool("isActive"); if (id == admin.UserId && !active) throw AppException.Conflict("You cannot deactivate your own account."); if (db.Execute("UPDATE users SET is_active=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", active ? 1 : 0, id) == 0) throw AppException.NotFound(); audit.Write(c, "USER_STATUS_UPDATE", "USER", id); return ApiResults.Ok(new { id, isActive = active }); }

    private static IResult Roles(HttpContext c, AuthService auth, IDb db, AdminPolicy policy)
    { var actor = Need(c, auth, "ROLE_VIEW"); var admin = policy.Load(actor.Sub); var rows = admin.IsProtected ? db.All("SELECT r.id,r.organization_id,r.name,r.code,r.description,r.is_system,r.is_active,r.created_at,r.updated_at,COUNT(DISTINCT ur.user_id) AS user_count,COUNT(DISTINCT rp.permission_id) AS permission_count FROM roles r LEFT JOIN user_roles ur ON ur.role_id=r.id LEFT JOIN role_permissions rp ON rp.role_id=r.id GROUP BY r.id ORDER BY r.name") : db.All("SELECT r.id,r.organization_id,r.name,r.code,r.description,r.is_system,r.is_active,r.created_at,r.updated_at,COUNT(DISTINCT ur.user_id) AS user_count,COUNT(DISTINCT rp.permission_id) AS permission_count FROM roles r LEFT JOIN user_roles ur ON ur.role_id=r.id LEFT JOIN role_permissions rp ON rp.role_id=r.id WHERE r.organization_id=? AND r.is_protected=0 GROUP BY r.id ORDER BY r.name", admin.OrganizationId); rows = rows.Where(r => policy.CanManageRole(admin, new Dictionary<string, object?>(r) { { "is_protected", 0 } })).ToList(); return ApiResults.Ok(rows); }

    private static async Task<IResult> CreateRole(HttpContext c, AuthService auth, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    { var actor = Need(c, auth, "ROLE_CREATE"); var admin = policy.Load(actor.Sub); var b = await JsonBody.ReadAsync(c.Request, ct); var org = b.RequiredString("organizationId"); if (!admin.IsProtected && org != admin.OrganizationId) throw AppException.Forbidden("Roles can be created only inside your organisation."); if (db.One("SELECT id FROM organizations WHERE id=? AND is_active=1", org) is null) throw AppException.NotFound("Organisation not found."); var permissionIds = b.OptionalStringArray("permissionIds").Distinct().ToArray(); policy.AssertPermissionCeiling(admin, permissionIds); var name = b.RequiredString("name", 2); var code = Upper(b.RequiredString("code", 2)); if (db.One("SELECT id FROM roles WHERE is_protected=1 AND (lower(name)=lower(?) OR lower(code)=lower(?))", name, code) is not null) throw AppException.Conflict("This role name or code is reserved."); if (db.One("SELECT id FROM roles WHERE organization_id=? AND code=?", org, code) is not null) throw AppException.Conflict("Role code already exists in this organisation."); var id = Ids.New("ROLE"); var description = b.OptionalString("description"); var active = b.OptionalBool("isActive", true); db.Transaction((cn, tx) => { db.Execute(cn, tx, "INSERT INTO roles (id,organization_id,name,code,description,is_active,is_protected) VALUES (?,?,?,?,?,?,0)", id, org, name, code, description, active ? 1 : 0); foreach (var p in permissionIds) db.Execute(cn, tx, "INSERT INTO role_permissions (role_id,permission_id) VALUES (?,?)", id, p); }); audit.Write(c, "ROLE_CREATE", "ROLE", id); return ApiResults.Created(new { id, organizationId = org, name, code, description, isActive = active, permissionIds }); }

    private static IResult RoleDetail(string id, HttpContext c, AuthService auth, IDb db, AdminPolicy policy)
    { var actor = Need(c, auth, "ROLE_VIEW"); var admin = policy.Load(actor.Sub); policy.AssertCanManageRole(admin, id); var role = db.One("SELECT id,organization_id,name,code,description,is_system,is_active,created_at,updated_at FROM roles WHERE id=?", id) ?? throw AppException.NotFound(); role["permissions"] = db.All("SELECT p.id,p.code,p.name,p.module,p.description FROM permissions p JOIN role_permissions rp ON rp.permission_id=p.id WHERE rp.role_id=? ORDER BY p.module,p.name", id); return ApiResults.Ok(role); }

    private static async Task<IResult> UpdateRole(string id, HttpContext c, AuthService auth, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    { var actor = Need(c, auth, "ROLE_UPDATE"); var admin = policy.Load(actor.Sub); var role = policy.AssertCanManageRole(admin, id); var b = await JsonBody.ReadAsync(c.Request, ct); var name = b.RequiredString("name", 2); var code = Upper(b.RequiredString("code", 2)); var description = b.OptionalString("description"); var active = b.RequiredBool("isActive"); if (Convert.ToInt64(role["is_protected"] ?? 0, CultureInfo.InvariantCulture) == 1 && (code != Convert.ToString(role["code"], CultureInfo.InvariantCulture) || !active)) throw AppException.Conflict("A protected role code and active status cannot be changed."); if (db.One("SELECT id FROM roles WHERE is_protected=1 AND id<>? AND (lower(name)=lower(?) OR lower(code)=lower(?))", id, name, code) is not null) throw AppException.Conflict("This role name or code is reserved."); if (db.One("SELECT id FROM roles WHERE organization_id=? AND code=? AND id<>?", role["organization_id"], code, id) is not null) throw AppException.Conflict("Role code already exists in this organisation."); if (db.Execute("UPDATE roles SET name=?,code=?,description=?,is_active=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", name, code, description, active ? 1 : 0, id) == 0) throw AppException.NotFound(); audit.Write(c, "ROLE_UPDATE", "ROLE", id); return ApiResults.Ok(new { id, name, code, description, isActive = active }); }

    private static async Task<IResult> UpdateRolePermissions(string id, HttpContext c, AuthService auth, IDb db, AdminPolicy policy, AuditService audit, CancellationToken ct)
    { var actor = Need(c, auth, "PERMISSION_ASSIGN"); var admin = policy.Load(actor.Sub); var role = policy.AssertCanManageRole(admin, id); var b = await JsonBody.ReadAsync(c.Request, ct); var ids = b.OptionalStringArray("permissionIds").Distinct().ToArray(); policy.AssertPermissionCeiling(admin, ids); if (Convert.ToInt64(role["is_protected"] ?? 0, CultureInfo.InvariantCulture) == 1 && ids.Length != db.Long("SELECT COUNT(*) FROM permissions")) throw AppException.Conflict("A protected role must retain every permission."); db.Transaction((cn, tx) => { db.Execute(cn, tx, "DELETE FROM role_permissions WHERE role_id=?", id); foreach (var p in ids) db.Execute(cn, tx, "INSERT INTO role_permissions (role_id,permission_id) VALUES (?,?)", id, p); }); audit.Write(c, "ROLE_PERMISSIONS_UPDATE", "ROLE", id); return ApiResults.Ok(new { roleId = id, permissionIds = ids }); }

    private static IResult Permissions(HttpContext c, AuthService auth, IDb db, AdminPolicy policy)
    { var actor = Need(c, auth, "ROLE_VIEW"); var admin = policy.Load(actor.Sub); if (admin.IsProtected) return ApiResults.Ok(db.All("SELECT id,code,name,module,description FROM permissions ORDER BY module,name")); var ids = admin.PermissionIds.ToArray(); if (ids.Length == 0) return ApiResults.Ok(Array.Empty<object>()); var placeholders = string.Join(',', ids.Select(_ => '?')); return ApiResults.Ok(db.All($"SELECT id,code,name,module,description FROM permissions WHERE id IN ({placeholders}) ORDER BY module,name", ids)); }

    private static void AssertRoleOrg(IDb db, IEnumerable<string> ids, string org) { foreach (var id in ids) { var row = db.One("SELECT organization_id,is_active FROM roles WHERE id=?", id) ?? throw AppException.NotFound("Role not found."); if (Convert.ToString(row["organization_id"], CultureInfo.InvariantCulture) != org || Convert.ToInt64(row["is_active"] ?? 0, CultureInfo.InvariantCulture) != 1) throw AppException.Conflict("Every assigned role must be active and belong to the user's organisation."); } }
    private static void ValidateOptionalPhone(string? phone) { if (!string.IsNullOrWhiteSpace(phone) && (phone.Length != 10 || phone.Any(character => !char.IsDigit(character)))) throw AppException.Validation(new { phone = new[] { "Enter a valid 10-digit phone number." } }); }
    private static void AssertManager(IDb db, AdminPolicy policy, AdminActor actor, string jurisdiction, string designation, string? manager, string? userId)
    {
        if (manager is null) return;
        if (manager == userId) throw AppException.Conflict("A user cannot report to themselves.");

        var resolution = LoadEligibleManagerOptions(db, policy, actor, jurisdiction, designation, userId);
        if (resolution.Managers.Any(row => Convert.ToString(row["id"], CultureInfo.InvariantCulture) == manager)) return;

        if (!resolution.FallbackUsed && resolution.ConfiguredManagerDesignationId is not null)
            throw AppException.Conflict($"Select an eligible officer with the configured reporting designation \"{resolution.ConfiguredManagerDesignationName}\".");

        throw AppException.Conflict("Select an eligible higher-ranked reporting manager from the selected jurisdiction hierarchy.");
    }

    private static EligibleManagerResolution LoadEligibleManagerOptions(IDb db, AdminPolicy policy, AdminActor actor, string jurisdiction, string designation, string? excludeUserId)
    {
        var current = db.One(
            """
            SELECT d.organization_id,d.rank_level,d.manager_designation_id,
                   manager_designation.name AS manager_designation_name
            FROM designations d
            LEFT JOIN designations manager_designation ON manager_designation.id=d.manager_designation_id
            WHERE d.id=? AND d.is_active=1
            """, designation) ?? throw AppException.NotFound("Designation not found.");
        var organizationId = Convert.ToString(current["organization_id"], CultureInfo.InvariantCulture)!;
        var currentRank = Convert.ToInt32(current["rank_level"], CultureInfo.InvariantCulture);
        var configuredDesignationId = current["manager_designation_id"] is null
            ? null
            : Convert.ToString(current["manager_designation_id"], CultureInfo.InvariantCulture);
        var configuredDesignationName = current["manager_designation_name"] is null
            ? null
            : Convert.ToString(current["manager_designation_name"], CultureInfo.InvariantCulture);

        policy.AssertCanCreateUserAt(actor, organizationId, jurisdiction, designation);

        var candidates = db.All(
            """
            WITH RECURSIVE scope(id,parent_id,depth) AS (
              SELECT id,parent_id,0 FROM jurisdiction_units WHERE id=?
              UNION ALL
              SELECT j.id,j.parent_id,s.depth+1
              FROM jurisdiction_units j
              JOIN scope s ON j.id=s.parent_id
            )
            SELECT u.id,u.full_name AS fullName,u.username,u.organization_id,u.jurisdiction_id,
                   u.designation_id AS designationId,j.name AS jurisdictionName,
                   d.name AS designationName,d.rank_level AS rankLevel,d.rank_level AS rank_level,
                   s.depth AS jurisdictionDepth,
                   EXISTS (
                     SELECT 1
                     FROM user_roles ur
                     JOIN roles r ON r.id=ur.role_id
                     WHERE ur.user_id=u.id AND r.is_protected=1
                   ) AS is_protected
            FROM users u
            JOIN designations d ON d.id=u.designation_id AND d.is_active=1
            JOIN jurisdiction_units j ON j.id=u.jurisdiction_id
            JOIN scope s ON s.id=u.jurisdiction_id
            WHERE u.is_active=1
              AND u.organization_id=?
              AND d.rank_level>?
              AND (? IS NULL OR u.id<>?)
            ORDER BY s.depth,d.rank_level,u.full_name
            """, jurisdiction, organizationId, currentRank, excludeUserId, excludeUserId);

        if (!actor.IsProtected)
            candidates = candidates
                .Where(row => Convert.ToString(row["id"], CultureInfo.InvariantCulture) == actor.UserId || policy.CanManageUser(actor, row))
                .ToList();
        foreach (var candidate in candidates)
        {
            candidate.Remove("organization_id");
            candidate.Remove("jurisdiction_id");
            candidate.Remove("is_protected");
            candidate.Remove("rank_level");
        }

        List<Dictionary<string, object?>> configuredCandidates = configuredDesignationId is null
            ? []
            : candidates.Where(row => Convert.ToString(row["designationId"], CultureInfo.InvariantCulture) == configuredDesignationId).ToList();

        if (configuredCandidates.Count > 0)
            return new EligibleManagerResolution(configuredCandidates, false, null, configuredDesignationId, configuredDesignationName);

        string? notice = null;
        if (configuredDesignationId is not null)
        {
            var label = configuredDesignationName ?? configuredDesignationId;
            notice = candidates.Count > 0
                ? $"No eligible officer with the configured reporting designation \"{label}\" is available for the selected jurisdiction. Showing other higher-ranked authorities as temporary fallback options."
                : $"No eligible officer with the configured reporting designation \"{label}\" is available for the selected jurisdiction, and no higher-ranked fallback authority is currently available.";
        }
        else if (candidates.Count > 0)
        {
            notice = "No reporting designation is configured for this designation. Showing available higher-ranked authorities as temporary fallback options.";
        }

        return new EligibleManagerResolution(candidates, configuredDesignationId is not null || candidates.Count > 0, notice, configuredDesignationId, configuredDesignationName);
    }

    private sealed record EligibleManagerResolution(
        List<Dictionary<string, object?>> Managers,
        bool FallbackUsed,
        string? Notice,
        string? ConfiguredManagerDesignationId,
        string? ConfiguredManagerDesignationName);
}
