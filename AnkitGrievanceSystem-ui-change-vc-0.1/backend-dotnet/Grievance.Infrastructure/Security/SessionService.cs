using System.Globalization;

namespace Grievance.Infrastructure.Security;

public sealed class SessionService(IDb db, AppOptions options, JwtService jwt, AuthService auth)
{
    public sealed record MobileSession(string AccessToken, string RefreshToken, int AccessTokenExpiresInSeconds, int RefreshTokenExpiresInSeconds);

    public void Issue(HttpContext context, Actor actor)
    {
        var accessToken = jwt.Issue(actor);
        var refreshToken = Crypto.RandomToken();
        var expiresAt = DateTimeOffset.UtcNow.AddDays(options.RefreshTokenDays).ToString("O", CultureInfo.InvariantCulture);
        db.Execute("INSERT INTO refresh_tokens (id,internal_user_id,public_user_id,token_hash,expires_at,created_by_ip) VALUES (?,?,?,?,?,?)",
            Ids.New("RT"), actor.IsInternal ? actor.Sub : null, actor.IsPublic ? actor.Sub : null, Crypto.Sha256(refreshToken), expiresAt, context.Connection.RemoteIpAddress?.ToString());
        SetCookies(context.Response, accessToken, refreshToken, Crypto.RandomToken(32));
    }

    public MobileSession IssueMobile(HttpContext context, Actor actor)
    {
        var accessToken = jwt.Issue(actor);
        var refreshToken = Crypto.RandomToken();
        var expiresAt = DateTimeOffset.UtcNow.AddDays(options.RefreshTokenDays).ToString("O", CultureInfo.InvariantCulture);
        db.Execute("INSERT INTO refresh_tokens (id,internal_user_id,public_user_id,token_hash,expires_at,created_by_ip) VALUES (?,?,?,?,?,?)",
            Ids.New("RT"), actor.IsInternal ? actor.Sub : null, actor.IsPublic ? actor.Sub : null, Crypto.Sha256(refreshToken), expiresAt, context.Connection.RemoteIpAddress?.ToString());
        return new MobileSession(accessToken, refreshToken, options.AccessTokenMinutes * 60, options.RefreshTokenDays * 86400);
    }

    public Actor Rotate(HttpContext context, string refreshToken)
    {
        var hash = Crypto.Sha256(refreshToken);
        return db.Transaction((connection, transaction) =>
        {
            var row = db.One(connection, transaction,
                "SELECT * FROM refresh_tokens WHERE token_hash=? AND revoked_at IS NULL AND julianday(expires_at)>julianday('now')", hash)
                ?? throw AppException.Unauthorized("Refresh token is invalid or expired.");
            Actor actor;
            if (row["internal_user_id"] is not null) actor = auth.LoadInternalIdentity(Convert.ToString(row["internal_user_id"], CultureInfo.InvariantCulture)!);
            else
            {
                var id = Convert.ToString(row["public_user_id"], CultureInfo.InvariantCulture)!;
                if (db.One(connection, transaction, "SELECT id FROM public_users WHERE id=? AND is_active=1", id) is null)
                    throw AppException.Unauthorized("Refresh token is invalid or expired.");
                actor = new Actor(id, "public", null, null, null, [], []);
            }
            var replacement = Crypto.RandomToken();
            var replacementId = Ids.New("RT");
            var expiresAt = DateTimeOffset.UtcNow.AddDays(options.RefreshTokenDays).ToString("O", CultureInfo.InvariantCulture);
            db.Execute(connection, transaction,
                "INSERT INTO refresh_tokens (id,internal_user_id,public_user_id,token_hash,expires_at,created_by_ip) VALUES (?,?,?,?,?,?)",
                replacementId, row["internal_user_id"], row["public_user_id"], Crypto.Sha256(replacement), expiresAt, context.Connection.RemoteIpAddress?.ToString());
            db.Execute(connection, transaction, "UPDATE refresh_tokens SET revoked_at=CURRENT_TIMESTAMP,replaced_by_token_id=? WHERE id=?", replacementId, row["id"]);
            SetCookies(context.Response, jwt.Issue(actor), replacement, Crypto.RandomToken(32));
            return actor;
        });
    }

    public (Actor Actor, MobileSession Session) RotateMobile(HttpContext context, string refreshToken)
    {
        var hash = Crypto.Sha256(refreshToken);
        return db.Transaction((connection, transaction) =>
        {
            var row = db.One(connection, transaction,
                "SELECT * FROM refresh_tokens WHERE token_hash=? AND revoked_at IS NULL AND julianday(expires_at)>julianday('now')", hash)
                ?? throw AppException.Unauthorized("Refresh token is invalid or expired.");
            Actor actor;
            if (row["internal_user_id"] is not null) actor = auth.LoadInternalIdentity(Convert.ToString(row["internal_user_id"], CultureInfo.InvariantCulture)!);
            else
            {
                var id = Convert.ToString(row["public_user_id"], CultureInfo.InvariantCulture)!;
                if (db.One(connection, transaction, "SELECT id FROM public_users WHERE id=? AND is_active=1", id) is null)
                    throw AppException.Unauthorized("Refresh token is invalid or expired.");
                actor = new Actor(id, "public", null, null, null, [], []);
            }
            var replacement = Crypto.RandomToken();
            var replacementId = Ids.New("RT");
            var expiresAt = DateTimeOffset.UtcNow.AddDays(options.RefreshTokenDays).ToString("O", CultureInfo.InvariantCulture);
            db.Execute(connection, transaction,
                "INSERT INTO refresh_tokens (id,internal_user_id,public_user_id,token_hash,expires_at,created_by_ip) VALUES (?,?,?,?,?,?)",
                replacementId, row["internal_user_id"], row["public_user_id"], Crypto.Sha256(replacement), expiresAt, context.Connection.RemoteIpAddress?.ToString());
            db.Execute(connection, transaction, "UPDATE refresh_tokens SET revoked_at=CURRENT_TIMESTAMP,replaced_by_token_id=? WHERE id=?", replacementId, row["id"]);
            var session = new MobileSession(jwt.Issue(actor), replacement, options.AccessTokenMinutes * 60, options.RefreshTokenDays * 86400);
            return (actor, session);
        });
    }

    public void Revoke(string? refreshToken)
    {
        if (!string.IsNullOrWhiteSpace(refreshToken))
            db.Execute("UPDATE refresh_tokens SET revoked_at=CURRENT_TIMESTAMP WHERE token_hash=? AND revoked_at IS NULL", Crypto.Sha256(refreshToken));
    }

    public void Clear(HttpResponse response)
    {
        response.Cookies.Delete("access_token", CookieOptions(true));
        response.Cookies.Delete("refresh_token", CookieOptions(true));
        response.Cookies.Delete("csrf_token", CookieOptions(false));
    }

    private void SetCookies(HttpResponse response, string access, string refresh, string csrf)
    {
        response.Cookies.Append("access_token", access, CookieOptions(true, TimeSpan.FromMinutes(options.AccessTokenMinutes)));
        response.Cookies.Append("refresh_token", refresh, CookieOptions(true, TimeSpan.FromDays(options.RefreshTokenDays)));
        response.Cookies.Append("csrf_token", csrf, CookieOptions(false, TimeSpan.FromDays(options.RefreshTokenDays)));
    }

    private CookieOptions CookieOptions(bool httpOnly, TimeSpan? age = null) => new()
    {
        HttpOnly = httpOnly,
        Secure = options.CookieSecure,
        SameSite = SameSiteMode.Lax,
        Path = "/",
        Domain = options.CookieDomain,
        MaxAge = age,
        IsEssential = true
    };
}
