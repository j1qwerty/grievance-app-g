using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;

namespace Grievance.Infrastructure.Security;

public sealed class JwtService(AppOptions options)
{
    private readonly JwtSecurityTokenHandler _handler = new();
    private readonly SymmetricSecurityKey _key = new(Encoding.UTF8.GetBytes(options.JwtAccessSecret));

    public string Issue(Actor actor)
    {
        var now = DateTimeOffset.UtcNow;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, actor.Sub),
            new("actorType", actor.ActorType)
        };
        if (actor.OrganizationId is not null) claims.Add(new Claim("organizationId", actor.OrganizationId));
        if (actor.JurisdictionId is not null) claims.Add(new Claim("jurisdictionId", actor.JurisdictionId));
        if (actor.DesignationId is not null) claims.Add(new Claim("designationId", actor.DesignationId));
        claims.Add(new Claim("permissions", JsonSerializer.Serialize(actor.Permissions), JsonClaimValueTypes.JsonArray));
        claims.Add(new Claim("roleCodes", JsonSerializer.Serialize(actor.RoleCodes), JsonClaimValueTypes.JsonArray));
        claims.Add(new Claim("roles", JsonSerializer.Serialize(actor.RoleCodes), JsonClaimValueTypes.JsonArray));
        if (actor.FullName is not null) claims.Add(new Claim("fullName", actor.FullName));
        if (actor.Username is not null) claims.Add(new Claim("username", actor.Username));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = now.AddMinutes(options.AccessTokenMinutes).UtcDateTime,
            SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256)
        };
        return _handler.WriteToken(_handler.CreateToken(descriptor));
    }

    private static string[] ReadArray(ClaimsPrincipal principal, string claimType)
    {
        var values = principal.FindAll(claimType).Select(claim => claim.Value).ToArray();
        if (values.Length == 1 && values[0].StartsWith('['))
        {
            try { return JsonSerializer.Deserialize<string[]>(values[0]) ?? []; }
            catch (JsonException) { return []; }
        }
        return values;
    }

    public Actor Validate(string token)
    {
        try
        {
            var principal = _handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = _key,
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                NameClaimType = JwtRegisteredClaimNames.Sub
            }, out _);
            var sub = principal.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? principal.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? throw AppException.Unauthorized();
            var actorType = principal.FindFirstValue("actorType") ?? throw AppException.Unauthorized();
            return new Actor(
                sub,
                actorType,
                principal.FindFirstValue("organizationId"),
                principal.FindFirstValue("jurisdictionId"),
                principal.FindFirstValue("designationId"),
                ReadArray(principal, "permissions"),
                ReadArray(principal, "roleCodes"),
                false,
                principal.FindFirstValue("fullName"),
                principal.FindFirstValue("username"));
        }
        catch (AppException) { throw; }
        catch { throw AppException.Unauthorized(); }
    }
}
