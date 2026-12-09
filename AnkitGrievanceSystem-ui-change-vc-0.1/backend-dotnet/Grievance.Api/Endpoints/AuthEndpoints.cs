
namespace Grievance.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/v1/auth").WithTags("Authentication");
        auth.MapPost("/login", Login);
        auth.MapPost("/refresh", Refresh);
        auth.MapPost("/logout", Logout);
        auth.MapGet("/me", Me);
        auth.MapPost("/forgot-password", ForgotPassword);
        auth.MapPost("/reset-password", ResetPassword);
        var publicAuth = app.MapGroup("/api/v1/public/auth").WithTags("Public Authentication");
        publicAuth.MapPost("/request-otp", RequestOtp);
        publicAuth.MapPost("/verify-otp", VerifyOtp);
        publicAuth.MapPost("/request-email-verification", RequestEmailVerification);
        publicAuth.MapPost("/verify-email", VerifyEmail);
    }

    private static async Task<IResult> Login(HttpContext context, IDb db, PasswordService passwords, AuthService auth, SessionService sessions, AuditService audit, CancellationToken cancellationToken)
    {
        var body = await JsonBody.ReadAsync(context.Request, cancellationToken);
        var username = body.RequiredString("username", 2); var password = body.RequiredString("password", 8);
        var user = db.One("SELECT * FROM users WHERE lower(username)=lower(?)", username);
        if (user is null || Convert.ToInt64(user["is_active"] ?? 0, CultureInfo.InvariantCulture) == 0) throw AppException.Unauthorized("Invalid username or password.");
        if (DateTimeOffset.TryParse(Convert.ToString(user["locked_until"], CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var locked) && locked > DateTimeOffset.UtcNow)
            throw AppException.Unauthorized("Account temporarily locked. Try again later.");
        if (!passwords.Verify(Convert.ToString(user["password_hash"], CultureInfo.InvariantCulture)!, password))
        {
            var failures = Convert.ToInt32(user["failed_login_attempts"] ?? 0, CultureInfo.InvariantCulture) + 1;
            db.Execute("UPDATE users SET failed_login_attempts=?,locked_until=CASE WHEN ?>=5 THEN datetime('now','+15 minutes') ELSE NULL END WHERE id=?", failures, failures, user["id"]);
            context.Items[typeof(Actor)] = new Actor(Convert.ToString(user["id"], CultureInfo.InvariantCulture)!, "internal", null, null, null, [], []);
            audit.Write(context, "AUTH_LOGIN_FAILED", "USER", Convert.ToString(user["id"], CultureInfo.InvariantCulture), "FAILURE");
            throw AppException.Unauthorized("Invalid username or password.");
        }
        db.Execute("UPDATE users SET failed_login_attempts=0,locked_until=NULL,last_login_at=CURRENT_TIMESTAMP WHERE id=?", user["id"]);
        var actor = auth.LoadInternalIdentity(Convert.ToString(user["id"], CultureInfo.InvariantCulture)!); context.Items[typeof(Actor)] = actor;
        var mobileSession = IsMobileClient(context) ? sessions.IssueMobile(context, actor) : null;
        if (mobileSession is null) sessions.Issue(context, actor);
        audit.Write(context, "AUTH_LOGIN", "USER", actor.Sub);
        var loginUser = new { id = actor.Sub, fullName = actor.FullName, username = actor.Username, organizationId = actor.OrganizationId, jurisdictionId = actor.JurisdictionId, designationId = actor.DesignationId, roles = actor.RoleCodes, permissions = actor.Permissions, isProtected = actor.IsProtected };
        if (mobileSession is null) return ApiResults.Ok(new { user = loginUser }, "Login successful.");
        return ApiResults.Ok(new { user = loginUser, session = new { accessToken = mobileSession.AccessToken, refreshToken = mobileSession.RefreshToken, accessTokenExpiresInSeconds = mobileSession.AccessTokenExpiresInSeconds, refreshTokenExpiresInSeconds = mobileSession.RefreshTokenExpiresInSeconds } }, "Login successful.");
    }

    private static async Task<IResult> Refresh(HttpContext context, SessionService sessions, CancellationToken cancellationToken)
    {
        if (IsMobileClient(context))
        {
            var body = await JsonBody.ReadAsync(context.Request, cancellationToken);
            var refreshToken = body.RequiredString("refreshToken", 20, 1000);
            var rotated = sessions.RotateMobile(context, refreshToken);
            return ApiResults.Ok(new { actorType = rotated.Actor.ActorType, session = new { accessToken = rotated.Session.AccessToken, refreshToken = rotated.Session.RefreshToken, accessTokenExpiresInSeconds = rotated.Session.AccessTokenExpiresInSeconds, refreshTokenExpiresInSeconds = rotated.Session.RefreshTokenExpiresInSeconds } });
        }
        var token = context.Request.Cookies["refresh_token"];
        if (string.IsNullOrWhiteSpace(token)) throw AppException.Unauthorized("Refresh token is missing.");
        try { var actor = sessions.Rotate(context, token); return ApiResults.Ok(new { actorType = actor.ActorType }); }
        catch { sessions.Clear(context.Response); throw AppException.Unauthorized("Refresh token is invalid or expired."); }
    }

    private static async Task<IResult> Logout(HttpContext context, SessionService sessions, CancellationToken cancellationToken)
    {
        if (IsMobileClient(context))
        {
            var body = await JsonBody.ReadAsync(context.Request, cancellationToken);
            sessions.Revoke(body.OptionalString("refreshToken"));
        }
        else sessions.Revoke(context.Request.Cookies["refresh_token"]);
        sessions.Clear(context.Response);
        return ApiResults.Ok(null, "Logged out successfully.");
    }

    private static bool IsMobileClient(HttpContext context) =>
        string.Equals(context.Request.Headers["X-Client-Platform"].FirstOrDefault(), "mobile", StringComparison.OrdinalIgnoreCase);

    private static IResult Me(HttpContext context, AuthService auth, IDb db, CaseService cases)
    {
        var actor = auth.RequireActor(context); context.Items[typeof(Actor)] = actor;
        if (actor.IsPublic)
        {
            var row = db.One("SELECT p.id,p.full_name AS fullName,p.mobile,p.email,p.address,p.gender,p.date_of_birth AS dateOfBirth,p.district_id AS districtId,j.name AS districtName,p.email_verified_at AS emailVerifiedAt FROM public_users p LEFT JOIN jurisdiction_units j ON j.id=p.district_id WHERE p.id=?", actor.Sub);
            return ApiResults.Ok(new { actorType = "public", user = row, roles = Array.Empty<string>(), permissions = Array.Empty<string>(), isProtected = false });
        }
        var user = db.One("SELECT u.id,u.full_name AS fullName,u.username,u.email,u.phone,u.jurisdiction_id AS jurisdictionId,j.name AS jurisdictionName,u.designation_id AS designationId,d.name AS designationName,u.manager_id AS managerId FROM users u JOIN jurisdiction_units j ON j.id=u.jurisdiction_id JOIN designations d ON d.id=u.designation_id WHERE u.id=?", actor.Sub)!;
        if (!actor.IsProtected && user["managerId"] is string manager && cases.IsProtectedUser(manager)) user["managerId"] = null;
        // Global master data (the organization directory, system settings, optional module flags) is
        // served only to a protected system administrator. The client uses this to avoid offering
        // navigation entries that the API will refuse, so it must be part of the session contract.
        return ApiResults.Ok(new { actorType = "internal", user, roles = actor.RoleCodes, permissions = actor.Permissions, isProtected = actor.IsProtected });
    }

    private static async Task<IResult> RequestOtp(HttpContext context, IDb db, AppOptions options, INotificationService notifications, CancellationToken cancellationToken)
    {
        var body = await JsonBody.ReadAsync(context.Request, cancellationToken); var mobile = body.Mobile("mobile");
        var purpose = body.OptionalString("purpose") ?? "LOGIN"; if (purpose is not ("LOGIN" or "TRACK")) throw AppException.Validation(new { purpose = new[] { "Invalid enum value." } });
        if (db.Long("SELECT COUNT(*) FROM otp_challenges WHERE mobile=? AND purpose IN ('LOGIN','TRACK') AND created_at>datetime('now','-10 minutes')", mobile) >= 5)
            throw AppException.Conflict("Too many OTP requests. Try again after 10 minutes.");
        var otp = Crypto.NumericOtp(); db.Execute("INSERT INTO otp_challenges (id,mobile,purpose,otp_hash,expires_at) VALUES (?,?,?,?,datetime('now','+5 minutes'))", Ids.New("OTP"), mobile, purpose, Crypto.Sha256(otp));
        await TryDispatchDirectAsync(notifications, "SMS", mobile, "PUBLIC_OTP", "Grievance Portal OTP", $"Your grievance portal verification OTP is {otp}. Valid for 5 minutes.", cancellationToken);
        // Demo switch: return the OTP in-band whenever DevReturnOtp is on,
        // regardless of environment. Production VPS deployments set it for demo.
        object data = options.DevReturnOtp ? new { expiresInSeconds = 300, debugOtp = otp } : new { expiresInSeconds = 300 };
        return ApiResults.Ok(data, "OTP generated successfully.");
    }

    private static async Task<IResult> VerifyOtp(HttpContext context, IDb db, SessionService sessions, AuditService audit, CancellationToken cancellationToken)
    {
        var body = await JsonBody.ReadAsync(context.Request, cancellationToken); var mobile = body.Mobile("mobile"); var otp = body.RequiredString("otp", 6, 6);
        var fullName = body.OptionalString("fullName", 150); var email = body.Email("email");
        var address = body.OptionalString("address", 500);
        var gender = ValidateOptionalGender(body);
        var dateOfBirth = body.OptionalDate("dateOfBirth", allowFuture: false);
        var districtId = ValidateOptionalDistrict(db, body.OptionalString("districtId", 64));

        var challenge = db.One("SELECT * FROM otp_challenges WHERE mobile=? AND purpose IN ('LOGIN','TRACK') AND used_at IS NULL AND attempts<5 AND julianday(expires_at)>julianday('now') ORDER BY created_at DESC LIMIT 1", mobile);
        if (challenge is null || Convert.ToString(challenge["otp_hash"], CultureInfo.InvariantCulture) != Crypto.Sha256(otp))
        {
            if (challenge is not null) db.Execute("UPDATE otp_challenges SET attempts=attempts+1 WHERE id=?", challenge["id"]);
            throw AppException.Unauthorized("OTP is invalid or expired.");
        }
        var user = db.One("SELECT * FROM public_users WHERE mobile=?", mobile);
        if (user is null)
        {
            if (string.IsNullOrWhiteSpace(fullName)) throw AppException.Validation(new { fullName = new[] { "Full name is required for first-time registration." } });
            var id = Ids.New("PUB");
            db.Execute("INSERT INTO public_users (id,full_name,mobile,email,address,gender,date_of_birth,district_id) VALUES (?,?,?,?,?,?,?,?)",
                id, fullName.Trim(), mobile, string.IsNullOrWhiteSpace(email) ? null : email.Trim(), address?.Trim(), gender, dateOfBirth, districtId);
            user = db.One("SELECT * FROM public_users WHERE id=?", id)!;
        }
        else if (gender is not null || dateOfBirth is not null || districtId is not null || !string.IsNullOrWhiteSpace(address))
        {
            db.Execute("UPDATE public_users SET address=COALESCE(?,address),gender=COALESCE(?,gender),date_of_birth=COALESCE(?,date_of_birth),district_id=COALESCE(?,district_id),updated_at=CURRENT_TIMESTAMP WHERE id=?",
                address?.Trim(), gender, dateOfBirth, districtId, user["id"]);
            user = db.One("SELECT * FROM public_users WHERE id=?", user["id"])!;
        }
        db.Transaction((connection, transaction) => { db.Execute(connection, transaction, "UPDATE otp_challenges SET used_at=CURRENT_TIMESTAMP WHERE id=?", challenge["id"]); db.Execute(connection, transaction, "UPDATE public_users SET last_login_at=CURRENT_TIMESTAMP WHERE id=?", user["id"]); });
        var actor = new Actor(Convert.ToString(user["id"], CultureInfo.InvariantCulture)!, "public", null, null, null, [], []); context.Items[typeof(Actor)] = actor;
        var mobileSession = IsMobileClient(context) ? sessions.IssueMobile(context, actor) : null;
        if (mobileSession is null) sessions.Issue(context, actor);
        audit.Write(context, "PUBLIC_OTP_LOGIN", "PUBLIC_USER", actor.Sub);
        var publicUser = new { id = user["id"], fullName = user["full_name"], mobile = user["mobile"], email = user["email"], address = user["address"], gender = user["gender"], dateOfBirth = user["date_of_birth"], districtId = user["district_id"], emailVerifiedAt = user["email_verified_at"] };
        if (mobileSession is null) return ApiResults.Ok(new { user = publicUser }, "OTP verified successfully.");
        return ApiResults.Ok(new { user = publicUser, session = new { accessToken = mobileSession.AccessToken, refreshToken = mobileSession.RefreshToken, accessTokenExpiresInSeconds = mobileSession.AccessTokenExpiresInSeconds, refreshTokenExpiresInSeconds = mobileSession.RefreshTokenExpiresInSeconds } }, "OTP verified successfully.");
    }

    private static async Task<IResult> RequestEmailVerification(HttpContext context, AuthService auth, IDb db, AppOptions options, INotificationService notifications, CancellationToken cancellationToken)
    {
        var actor = auth.RequirePublic(context);
        var body = await JsonBody.ReadAsync(context.Request, cancellationToken);
        var user = db.One("SELECT id,email,mobile FROM public_users WHERE id=?", actor.Sub) ?? throw AppException.NotFound("Citizen profile not found.");
        var email = body.Email("email");
        if (string.IsNullOrWhiteSpace(email)) email = Convert.ToString(user["email"], CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(email))
            throw AppException.Validation(new { email = new[] { "An email address is required for email verification." } });
        email = email.Trim().ToLowerInvariant();
        if (db.Long("SELECT COUNT(*) FROM otp_challenges WHERE lower(email)=? AND purpose='EMAIL_VERIFY' AND created_at>datetime('now','-10 minutes')", email) >= 5)
            throw AppException.Conflict("Too many email verification requests. Try again after 10 minutes.");

        var otp = Crypto.NumericOtp();
        db.Execute("INSERT INTO otp_challenges (id,mobile,email,purpose,otp_hash,expires_at) VALUES (?,?,?,?,?,datetime('now','+10 minutes'))",
            Ids.New("OTP"), Convert.ToString(user["mobile"], CultureInfo.InvariantCulture) ?? string.Empty, email, "EMAIL_VERIFY", Crypto.Sha256(otp));
        await TryDispatchDirectAsync(notifications, "EMAIL", email, "PUBLIC_EMAIL_VERIFY", "Verify your email address", $"Your Grievance Portal email verification code is {otp}. It is valid for 10 minutes.", cancellationToken);
        object data = options.DevReturnOtp ? new { expiresInSeconds = 600, debugOtp = otp } : new { expiresInSeconds = 600 };
        return ApiResults.Ok(data, "Email verification code generated.");
    }

    private static async Task<IResult> VerifyEmail(HttpContext context, AuthService auth, IDb db, AuditService audit, CancellationToken cancellationToken)
    {
        var actor = auth.RequirePublic(context);
        var body = await JsonBody.ReadAsync(context.Request, cancellationToken);
        var email = body.Email("email", optional: false)!.Trim().ToLowerInvariant();
        var otp = body.RequiredString("otp", 6, 6);
        var challenge = db.One("SELECT * FROM otp_challenges WHERE lower(email)=? AND purpose='EMAIL_VERIFY' AND used_at IS NULL AND attempts<5 AND julianday(expires_at)>julianday('now') ORDER BY created_at DESC LIMIT 1", email);
        if (challenge is null || Convert.ToString(challenge["otp_hash"], CultureInfo.InvariantCulture) != Crypto.Sha256(otp))
        {
            if (challenge is not null) db.Execute("UPDATE otp_challenges SET attempts=attempts+1 WHERE id=?", challenge["id"]);
            throw AppException.Unauthorized("Verification code is invalid or expired.");
        }
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction, "UPDATE otp_challenges SET used_at=CURRENT_TIMESTAMP WHERE id=?", challenge["id"]);
            db.Execute(connection, transaction, "UPDATE public_users SET email=?,email_verified_at=CURRENT_TIMESTAMP,updated_at=CURRENT_TIMESTAMP WHERE id=?", email, actor.Sub);
        });
        audit.Write(context, "PUBLIC_EMAIL_VERIFIED", "PUBLIC_USER", actor.Sub, newValue: new { email });
        return ApiResults.Ok(new { email, verified = true }, "Email verified successfully.");
    }

    private static async Task<IResult> ForgotPassword(HttpContext context, IDb db, AppOptions options, INotificationService notifications, AuditService audit, CancellationToken cancellationToken)
    {
        var body = await JsonBody.ReadAsync(context.Request, cancellationToken);
        var identifier = (body.OptionalString("usernameOrEmail", 320) ?? body.OptionalString("username", 150) ?? body.OptionalString("email", 320))?.Trim();
        if (string.IsNullOrWhiteSpace(identifier))
            throw AppException.Validation(new { usernameOrEmail = new[] { "Username or email is required." } });

        var user = db.One("SELECT id,username,email,phone,full_name FROM users WHERE is_active=1 AND (lower(username)=lower(?) OR lower(email)=lower(?)) LIMIT 1", identifier, identifier);
        if (user is null)
            return ApiResults.Ok(new { expiresInSeconds = 900 }, "If the account exists, a password reset code has been sent.");

        var userId = Convert.ToString(user["id"], CultureInfo.InvariantCulture)!;
        var email = Convert.ToString(user["email"], CultureInfo.InvariantCulture);
        if (db.Long("SELECT COUNT(*) FROM otp_challenges WHERE mobile=? AND purpose='PASSWORD_RESET' AND created_at>datetime('now','-10 minutes')", userId) >= 5)
            throw AppException.Conflict("Too many password reset requests. Try again after 10 minutes.");

        var otp = Crypto.NumericOtp();
        db.Execute("INSERT INTO otp_challenges (id,mobile,email,purpose,otp_hash,expires_at) VALUES (?,?,?,?,?,datetime('now','+15 minutes'))",
            Ids.New("OTP"), userId, email, "PASSWORD_RESET", Crypto.Sha256(otp));
        if (!string.IsNullOrWhiteSpace(email))
            await TryDispatchDirectAsync(notifications, "EMAIL", email, "AUTH_PASSWORD_RESET", "Password Reset Code", $"Hello {user["full_name"]}, your password reset code is {otp}. It expires in 15 minutes.", cancellationToken);
        context.Items[typeof(Actor)] = new Actor(userId, "internal", null, null, null, [], []);
        audit.Write(context, "AUTH_FORGOT_PASSWORD", "USER", userId);
        object data = options.DevReturnOtp ? new { expiresInSeconds = 900, debugOtp = otp } : new { expiresInSeconds = 900 };
        return ApiResults.Ok(data, "If the account exists, a password reset code has been sent.");
    }

    private static async Task<IResult> ResetPassword(HttpContext context, IDb db, PasswordService passwords, AuditService audit, CancellationToken cancellationToken)
    {
        var body = await JsonBody.ReadAsync(context.Request, cancellationToken);
        var identifier = (body.OptionalString("usernameOrEmail", 320) ?? body.OptionalString("username", 150) ?? body.OptionalString("email", 320))?.Trim();
        if (string.IsNullOrWhiteSpace(identifier))
            throw AppException.Validation(new { usernameOrEmail = new[] { "Username or email is required." } });
        var otp = body.RequiredString("otp", 6, 6);
        var newPassword = body.RequiredString("newPassword", 10, 100);

        var user = db.One("SELECT id FROM users WHERE is_active=1 AND (lower(username)=lower(?) OR lower(email)=lower(?)) LIMIT 1", identifier, identifier)
            ?? throw AppException.Unauthorized("Reset code is invalid or expired.");
        var userId = Convert.ToString(user["id"], CultureInfo.InvariantCulture)!;
        var challenge = db.One("SELECT * FROM otp_challenges WHERE mobile=? AND purpose='PASSWORD_RESET' AND used_at IS NULL AND attempts<5 AND julianday(expires_at)>julianday('now') ORDER BY created_at DESC LIMIT 1", userId);
        if (challenge is null || Convert.ToString(challenge["otp_hash"], CultureInfo.InvariantCulture) != Crypto.Sha256(otp))
        {
            if (challenge is not null) db.Execute("UPDATE otp_challenges SET attempts=attempts+1 WHERE id=?", challenge["id"]);
            throw AppException.Unauthorized("Reset code is invalid or expired.");
        }

        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction, "UPDATE otp_challenges SET used_at=CURRENT_TIMESTAMP WHERE id=?", challenge["id"]);
            db.Execute(connection, transaction, "UPDATE users SET password_hash=?,failed_login_attempts=0,locked_until=NULL,updated_at=CURRENT_TIMESTAMP WHERE id=?", passwords.Hash(newPassword), userId);
            db.Execute(connection, transaction, "UPDATE refresh_tokens SET revoked_at=CURRENT_TIMESTAMP WHERE internal_user_id=? AND revoked_at IS NULL", userId);
        });
        context.Items[typeof(Actor)] = new Actor(userId, "internal", null, null, null, [], []);
        audit.Write(context, "AUTH_PASSWORD_RESET", "USER", userId);
        return ApiResults.Ok(null, "Password has been reset successfully.");
    }

    internal static string? ValidateOptionalGender(JsonBody body)
    {
        var gender = body.OptionalString("gender", 30);
        if (string.IsNullOrWhiteSpace(gender)) return null;
        var normalized = gender.Trim().ToUpperInvariant();
        if (normalized is not ("MALE" or "FEMALE" or "OTHER" or "PREFER_NOT_TO_SAY"))
            throw AppException.Validation(new { gender = new[] { "Expected MALE, FEMALE, OTHER, or PREFER_NOT_TO_SAY." } });
        return normalized;
    }

    internal static string? ValidateOptionalDistrict(IDb db, string? districtId)
    {
        if (string.IsNullOrWhiteSpace(districtId)) return null;
        var row = db.One("SELECT id FROM jurisdiction_units WHERE id=? AND unit_type='DISTRICT' AND is_active=1", districtId.Trim());
        if (row is null)
            throw AppException.Validation(new { districtId = new[] { "Select an active district." } });
        return districtId.Trim();
    }

    private static async Task TryDispatchDirectAsync(INotificationService notifications, string channel, string destination, string eventCode, string title, string message, CancellationToken cancellationToken)
    {
        try { await notifications.DispatchDirectAsync(channel, destination, eventCode, title, message, null, cancellationToken); }
        catch { /* Direct webhook delivery is best-effort when provider gateway is temporarily unreachable. */ }
    }
}
