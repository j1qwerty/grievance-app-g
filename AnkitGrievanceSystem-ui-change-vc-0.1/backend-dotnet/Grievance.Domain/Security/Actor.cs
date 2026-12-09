namespace Grievance.Domain.Security;

public sealed record Actor(
    string Sub,
    string ActorType,
    string? OrganizationId,
    string? JurisdictionId,
    string? DesignationId,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<string> RoleCodes,
    bool IsProtected = false,
    string? FullName = null,
    string? Username = null)
{
    public bool IsInternal => ActorType == "internal";
    public bool IsPublic => ActorType == "public";
    public bool Has(string permission) => Permissions.Contains(permission, StringComparer.Ordinal);
}
