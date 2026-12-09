
namespace Grievance.Application.Services;

public sealed record AdminActor(string UserId, string OrganizationId, string JurisdictionId, int RankLevel, bool IsProtected, IReadOnlySet<string> PermissionIds);

public sealed class AdminPolicy(IDb db, CaseService cases)
{
    public AdminActor Load(string userId)
    {
        var row = db.One(
            """
            SELECT u.id,u.organization_id,u.jurisdiction_id,d.rank_level,
              EXISTS (SELECT 1 FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE ur.user_id=u.id AND r.is_active=1 AND r.is_protected=1) AS is_protected
            FROM users u JOIN designations d ON d.id=u.designation_id WHERE u.id=? AND u.is_active=1
            """, userId) ?? throw AppException.Forbidden("Your account is inactive or no longer available.");
        var protectedUser = Convert.ToInt64(row["is_protected"] ?? 0, CultureInfo.InvariantCulture) == 1;
        var permissionIds = (protectedUser ? db.All("SELECT id FROM permissions") : db.All("SELECT DISTINCT p.id FROM permissions p JOIN role_permissions rp ON rp.permission_id=p.id JOIN roles r ON r.id=rp.role_id AND r.is_active=1 JOIN user_roles ur ON ur.role_id=r.id WHERE ur.user_id=?", userId))
            .Select(x => Convert.ToString(x["id"], CultureInfo.InvariantCulture)!).ToHashSet(StringComparer.Ordinal);
        return new AdminActor(userId, Convert.ToString(row["organization_id"], CultureInfo.InvariantCulture)!, Convert.ToString(row["jurisdiction_id"], CultureInfo.InvariantCulture)!, Convert.ToInt32(row["rank_level"], CultureInfo.InvariantCulture), protectedUser, permissionIds);
    }

    public bool IsWithin(string root, string target) => cases.JurisdictionContains(root, target);

    public Dictionary<string, object?> AssertCanManageUser(AdminActor actor, string userId)
    {
        var target = db.One(
            """
            SELECT u.*,d.rank_level,
              EXISTS (SELECT 1 FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE ur.user_id=u.id AND r.is_protected=1) AS is_protected
            FROM users u JOIN designations d ON d.id=u.designation_id WHERE u.id=?
            """, userId);
        if (target is null || !CanManageUser(actor, target)) throw AppException.NotFound();
        return target;
    }

    public bool CanManageUser(AdminActor actor, Dictionary<string, object?> target)
    {
        if (actor.IsProtected) return true;
        if (Convert.ToInt64(target["is_protected"] ?? 0, CultureInfo.InvariantCulture) == 1 || Convert.ToString(target["organization_id"], CultureInfo.InvariantCulture) != actor.OrganizationId || Convert.ToInt32(target["rank_level"], CultureInfo.InvariantCulture) >= actor.RankLevel || !IsWithin(actor.JurisdictionId, Convert.ToString(target["jurisdiction_id"], CultureInfo.InvariantCulture)!)) return false;
        var targetPermissions = db.All("SELECT DISTINCT rp.permission_id FROM user_roles ur JOIN roles r ON r.id=ur.role_id AND r.is_active=1 JOIN role_permissions rp ON rp.role_id=r.id WHERE ur.user_id=?", target["id"])
            .Select(x => Convert.ToString(x["permission_id"], CultureInfo.InvariantCulture)!);
        return targetPermissions.All(actor.PermissionIds.Contains);
    }

    public void AssertCanCreateUserAt(AdminActor actor, string organizationId, string jurisdictionId, string designationId)
    {
        var target = db.One("SELECT d.organization_id,d.rank_level,j.organization_id AS jurisdiction_organization_id FROM designations d JOIN jurisdiction_units j ON j.id=? WHERE d.id=? AND d.is_active=1 AND j.is_active=1", jurisdictionId, designationId)
                   ?? throw AppException.NotFound("Designation or jurisdiction not found.");
        if (Convert.ToString(target["organization_id"], CultureInfo.InvariantCulture) != organizationId || Convert.ToString(target["jurisdiction_organization_id"], CultureInfo.InvariantCulture) != organizationId) throw AppException.Conflict("The organisation, designation, and jurisdiction must match.");
        if (!actor.IsProtected && (organizationId != actor.OrganizationId || Convert.ToInt32(target["rank_level"], CultureInfo.InvariantCulture) >= actor.RankLevel || !IsWithin(actor.JurisdictionId, jurisdictionId)))
            throw AppException.Forbidden("You can create or move users only below your hierarchy and within your organisation and jurisdiction.");
    }

    public bool CanManageRole(AdminActor actor, Dictionary<string, object?> role)
    {
        if (actor.IsProtected) return true;
        if (Convert.ToInt64(role["is_protected"] ?? 0, CultureInfo.InvariantCulture) == 1 || Convert.ToString(role["organization_id"], CultureInfo.InvariantCulture) != actor.OrganizationId) return false;
        var permissionIds = db.All("SELECT permission_id FROM role_permissions WHERE role_id=?", role["id"]).Select(x => Convert.ToString(x["permission_id"], CultureInfo.InvariantCulture)!);
        if (permissionIds.Any(x => !actor.PermissionIds.Contains(x))) return false;
        var users = db.All("SELECT u.*,d.rank_level,EXISTS (SELECT 1 FROM user_roles x JOIN roles r ON r.id=x.role_id WHERE x.user_id=u.id AND r.is_protected=1) AS is_protected FROM users u JOIN designations d ON d.id=u.designation_id JOIN user_roles ur ON ur.user_id=u.id WHERE ur.role_id=?", role["id"]);
        return users.All(user => CanManageUser(actor, user));
    }

    public Dictionary<string, object?> AssertCanManageRole(AdminActor actor, string roleId)
    {
        var role = db.One("SELECT id,organization_id,code,is_protected,is_active,name,description FROM roles WHERE id=?", roleId);
        if (role is null || !CanManageRole(actor, role)) throw AppException.NotFound();
        return role;
    }

    public void AssertPermissionCeiling(AdminActor actor, IEnumerable<string> permissionIds)
    {
        if (actor.IsProtected) return;
        if (permissionIds.Any(id => !actor.PermissionIds.Contains(id))) throw AppException.Forbidden("A role cannot include permissions that you do not possess.");
    }

    public void AssertRolesAssignable(AdminActor actor, IEnumerable<string> roleIds)
    {
        foreach (var id in roleIds) AssertCanManageRole(actor, id);
    }

    public bool IsProtectedRole(string roleId) => db.One("SELECT 1 FROM roles WHERE id=? AND is_protected=1", roleId) is not null;
}
