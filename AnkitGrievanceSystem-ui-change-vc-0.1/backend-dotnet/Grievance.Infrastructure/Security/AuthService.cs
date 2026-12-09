
namespace Grievance.Infrastructure.Security;

public sealed class AuthService(IDb db, JwtService jwt)
{
    public Actor LoadInternalIdentity(string userId)
    {
        var user = db.One(
            """
            SELECT u.id,u.organization_id,u.jurisdiction_id,u.designation_id,u.full_name,u.username,
                EXISTS (SELECT 1 FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE ur.user_id=u.id AND r.is_active=1 AND r.is_protected=1) AS is_protected
            FROM users u WHERE u.id=? AND u.is_active=1
            """, userId) ?? throw AppException.Forbidden("Your account is inactive or no longer available.");
        var protectedUser = Convert.ToInt64(user["is_protected"] ?? 0, CultureInfo.InvariantCulture) == 1;
        var roles = db.All("SELECT r.code FROM roles r JOIN user_roles ur ON ur.role_id=r.id WHERE ur.user_id=? AND r.is_active=1", userId)
            .Select(row => Convert.ToString(row["code"], CultureInfo.InvariantCulture)!).ToArray();
        var permissions = protectedUser
            ? db.All("SELECT code FROM permissions ORDER BY code").Select(row => Convert.ToString(row["code"], CultureInfo.InvariantCulture)!).ToArray()
            : db.All(
                """
                SELECT DISTINCT p.code FROM permissions p
                JOIN role_permissions rp ON rp.permission_id=p.id
                JOIN user_roles ur ON ur.role_id=rp.role_id
                JOIN roles r ON r.id=ur.role_id
                WHERE ur.user_id=? AND r.is_active=1
                """, userId).Select(row => Convert.ToString(row["code"], CultureInfo.InvariantCulture)!).ToArray();
        return new Actor(
            Convert.ToString(user["id"], CultureInfo.InvariantCulture)!, "internal",
            Convert.ToString(user["organization_id"], CultureInfo.InvariantCulture), Convert.ToString(user["jurisdiction_id"], CultureInfo.InvariantCulture), Convert.ToString(user["designation_id"], CultureInfo.InvariantCulture),
            permissions, roles, protectedUser, Convert.ToString(user["full_name"], CultureInfo.InvariantCulture), Convert.ToString(user["username"], CultureInfo.InvariantCulture));
    }

    public Actor RequireActor(HttpContext context)
    {
        var token = Bearer(context.Request) ?? context.Request.Cookies["access_token"];
        if (string.IsNullOrWhiteSpace(token)) throw AppException.Unauthorized();
        Actor tokenActor;
        try { tokenActor = jwt.Validate(token); }
        catch { throw AppException.Unauthorized("Your session is invalid or has expired."); }
        if (tokenActor.IsInternal) return LoadInternalIdentity(tokenActor.Sub);
        return tokenActor with { Permissions = Array.Empty<string>(), RoleCodes = Array.Empty<string>() };
    }

    public Actor RequireInternal(HttpContext context, params string[] permissions)
    {
        var actor = RequireActor(context);
        if (!actor.IsInternal) throw AppException.Forbidden("Internal user access is required.");
        if (permissions.Length > 0 && permissions.Any(permission => !actor.Has(permission))) throw AppException.Forbidden();
        context.Items[typeof(Actor)] = actor;
        return actor;
    }

    public Actor RequireInternalAny(HttpContext context, params string[] permissions)
    {
        var actor = RequireActor(context);
        if (!actor.IsInternal) throw AppException.Forbidden("Internal user access is required.");
        if (permissions.Length > 0 && !permissions.Any(actor.Has)) throw AppException.Forbidden();
        context.Items[typeof(Actor)] = actor;
        return actor;
    }

    public Actor RequirePublic(HttpContext context)
    {
        var actor = RequireActor(context);
        if (!actor.IsPublic) throw AppException.Forbidden("Citizen access is required.");
        context.Items[typeof(Actor)] = actor;
        return actor;
    }

    private static string? Bearer(HttpRequest request)
    {
        var header = request.Headers.Authorization.ToString();
        return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header[7..].Trim() : null;
    }
}
