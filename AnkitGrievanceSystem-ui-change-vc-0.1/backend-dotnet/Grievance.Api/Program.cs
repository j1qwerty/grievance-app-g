using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Scalar.AspNetCore;

DotEnv.Load();
// `--sqlite` pins this process to the local file even when a SQL Server connection string is present
// in the same environment. It is read before AppOptions so the environment and the command line
// agree on one answer, and so a mistyped DB_PROVIDER cannot defeat it.
if (args.Any(argument => argument.Equals("--sqlite", StringComparison.OrdinalIgnoreCase)))
    Environment.SetEnvironmentVariable("DB_FORCE_SQLITE", "true");
var appOptions = AppOptions.FromEnvironment();
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls($"http://{appOptions.Host}:{appOptions.Port}");
builder.WebHost.ConfigureKestrel(server => server.Limits.MaxRequestBodySize = (long)(appOptions.MaxUploadMb * 1024 * 1024) + 1024 * 1024);

builder.Services.AddSingleton(appOptions);
// One IDb implementation is chosen at startup; everything above this layer depends only on IDb, so
// switching engines is configuration rather than a code change. Resolution happens here, eagerly,
// so an unreachable database is reported before the server starts listening.
var (database, databaseSelection) = DatabaseProviderResolver.Resolve(appOptions);
builder.Services.AddSingleton(database);
builder.Services.AddSingleton(databaseSelection);
builder.Services.AddSingleton<PasswordService>();
builder.Services.AddSingleton<IPasswordService>(services => services.GetRequiredService<PasswordService>());
builder.Services.AddSingleton<JwtService>();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddSingleton<SessionService>();
builder.Services.AddSingleton<DatabaseInitializer>();
builder.Services.AddSingleton<DatabaseSeeder>();
builder.Services.AddSingleton<DatabaseCaseSeeder>();
builder.Services.AddSingleton<AuditService>();
builder.Services.AddSingleton<NotificationService>();
builder.Services.AddSingleton<INotificationService>(services => services.GetRequiredService<NotificationService>());
builder.Services.AddSingleton<CaseService>();
builder.Services.AddSingleton<LegalCaseService>();
builder.Services.AddSingleton<IWebexMeetingService, WebexMeetingService>();
builder.Services.AddSingleton<FileService>();
builder.Services.AddSingleton<IManagedFileStorage>(services => services.GetRequiredService<FileService>());
builder.Services.AddSingleton<LegalDocumentService>();
builder.Services.AddSingleton<NoticeManagementService>();
builder.Services.AddSingleton<LegalManagementService>();
builder.Services.AddSingleton<ComplianceManagementService>();
builder.Services.AddSingleton<FileMovementService>();
builder.Services.AddSingleton<ReportScheduleService>();
builder.Services.AddSingleton<EscalationService>();
builder.Services.AddSingleton<AdminPolicy>();
builder.Services.AddHostedService<SchedulerService>();
builder.Services.AddHttpClient();
builder.Services.AddMemoryCache();
if (appOptions.CacheEnabled && !string.IsNullOrWhiteSpace(appOptions.RedisConnection))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = appOptions.RedisConnection;
        options.InstanceName = appOptions.RedisInstanceName;
    });
}
else
{
    builder.Services.AddDistributedMemoryCache();
}
builder.Services.AddSingleton<ICacheService, HybridCacheService>();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, context, cancellationToken) =>
{
    document.Info.Title = "Grievance Redressal API";
    document.Info.Description = "Category-driven grievance workflow API with dynamic access control, SLA, transfer, escalation, legal cases, hearings, notices, document repository, file movement, and MIS reporting.";
    document.Info.Version = "1.0.0";
    document.Components ??= new Microsoft.OpenApi.OpenApiComponents();
    document.Components.SecuritySchemes ??= new Dictionary<string, Microsoft.OpenApi.IOpenApiSecurityScheme>();
    document.Components.SecuritySchemes["BearerAuth"] = new Microsoft.OpenApi.OpenApiSecurityScheme
    {
        Type = Microsoft.OpenApi.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "JWT access token (or use cookie authentication via /api/v1/auth/login)"
    };
    document.Components.SecuritySchemes["CsrfToken"] = new Microsoft.OpenApi.OpenApiSecurityScheme
    {
        Type = Microsoft.OpenApi.SecuritySchemeType.ApiKey,
        In = Microsoft.OpenApi.ParameterLocation.Header,
        Name = "X-CSRF-Token",
        Description = "CSRF token matching the csrf_token cookie for cookie-authenticated mutations"
    };
    return Task.CompletedTask;
}));
builder.Services.AddCors(cors => cors.AddPolicy("ApplicationCors", policy =>
{
    policy.SetIsOriginAllowed(origin =>
    {
        if (appOptions.CorsOrigins.Contains("*", StringComparer.Ordinal)) return true;
        return appOptions.CorsOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase);
    }).AllowCredentials().AllowAnyMethod().WithHeaders("Content-Type", "Accept", "Authorization", "X-CSRF-Token", "X-Correlation-ID", "X-Client-Platform");
}));
builder.Services.AddRateLimiter(limiter =>
{
    limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = appOptions.IsProduction ? 200 : 1000,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});
if (appOptions.TrustProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options => Grievance.Api.ProxyTrustConfiguration.Apply(options, appOptions));
}

var app = builder.Build();
app.Logger.LogInformation(
    "Database provider: {Provider} (reason: {Reason}{Detail}).",
    databaseSelection.Provider,
    databaseSelection.Reason,
    databaseSelection.Detail is null ? string.Empty : $"; {databaseSelection.Detail}");
if (appOptions.IsProduction)
{
    if (!appOptions.CookieSecure)
        app.Logger.LogWarning("Security configuration warning: COOKIE_SECURE=false. This is required only for the current plain-HTTP demo endpoint; set COOKIE_SECURE=true after TLS is enabled.");
    if (appOptions.DevReturnOtp)
        app.Logger.LogWarning("Security configuration warning: DEV_RETURN_OTP=true exposes OTP values in API responses. Disable it for a hardened production deployment.");
    if (databaseSelection.FellBackToSqlite)
        app.Logger.LogCritical("This production instance is running on SQLite because SQL Server was unreachable. Grievance records written now will not exist in SQL Server, and a second instance pointed at SQL Server would not see them.");
}
var initializer = app.Services.GetRequiredService<DatabaseInitializer>();
var seeder = app.Services.GetRequiredService<DatabaseSeeder>();
var caseSeeder = app.Services.GetRequiredService<DatabaseCaseSeeder>();
var db = app.Services.GetRequiredService<IDb>();

var command = args.FirstOrDefault(x => x.StartsWith("db:", StringComparison.OrdinalIgnoreCase));
if (command is not null)
{
    object result;
    switch (command.ToLowerInvariant())
    {
        case "db:init":
        case "db:migrate":
            initializer.Initialize(); result = new { database = db.DatabasePath, initialized = true }; break;
        case "db:seed":
            seeder.Seed(); result = new { database = db.DatabasePath, seeded = true }; break;
        case "db:case_seed":
            result = caseSeeder.Seed(); break;
        case "db:reset":
            foreach (var path in new[] { db.DatabasePath, db.DatabasePath + "-wal", db.DatabasePath + "-shm" }) if (File.Exists(path)) File.Delete(path);
            if (Directory.Exists(appOptions.AbsoluteStoragePath)) Directory.Delete(appOptions.AbsoluteStoragePath, true);
            seeder.Seed(); result = new { database = db.DatabasePath, reset = true, seeded = true }; break;
        default: throw new InvalidOperationException($"Unknown database command: {command}");
    }
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    return;
}

initializer.Initialize();
if (appOptions.IsDevelopment) seeder.Seed();

app.Use(async (context, next) =>
{
    var supplied = context.Request.Headers["X-Correlation-ID"].FirstOrDefault();
    if (!string.IsNullOrWhiteSpace(supplied) && supplied.Length <= 128) context.TraceIdentifier = supplied;
    context.Response.Headers["X-Correlation-ID"] = context.TraceIdentifier;
    await next();
});
app.UseMiddleware<ExceptionMiddleware>();
if (appOptions.TrustProxy) app.UseForwardedHeaders();
app.Use(async (context, next) =>
{
    context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
    context.Response.Headers.TryAdd("X-Frame-Options", "DENY");
    context.Response.Headers.TryAdd("Referrer-Policy", "no-referrer");
    context.Response.Headers.TryAdd("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
    var csp = !appOptions.IsProduction && context.Request.Path.StartsWithSegments("/reference")
        ? "default-src 'self'; script-src 'self' 'unsafe-inline' 'unsafe-eval'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self' data:; object-src 'none'; frame-ancestors 'none'; base-uri 'self'"
        : "default-src 'self'; object-src 'none'; frame-ancestors 'none'; base-uri 'self'";
    context.Response.Headers.TryAdd("Content-Security-Policy", csp);
    await next();
});
app.UseCors("ApplicationCors");
app.UseRateLimiter();
app.UseMiddleware<CsrfMiddleware>();
app.UseMiddleware<CacheInvalidationMiddleware>();

if (!appOptions.IsProduction)
{
    app.MapOpenApi("/openapi.json");
    app.MapScalarApiReference("/reference", scalar =>
    {
        scalar.WithTitle("Grievance Redressal API");
        scalar.WithOpenApiRoutePattern("/openapi.json");
    });
}
app.MapGet("/health/live", () => Results.Ok(new { status = "ok", timestamp = DateTimeOffset.UtcNow })).WithTags("Health");
app.MapGet("/health/ready", (DatabaseInitializer databaseInitializer, IDb readyDb, DatabaseSelection selection) =>
{
    databaseInitializer.Initialize();
    // The engine in use is reported explicitly: when SQL Server is configured but unreachable the
    // instance runs on SQLite, and an operator must be able to see that without reading the logs.
    return Results.Ok(new { status = "ready", database = "connected", provider = selection.Provider, providerReason = selection.Reason, fellBackToSqlite = selection.FellBackToSqlite, databaseLocation = readyDb.DatabasePath, cache = appOptions.CacheEnabled ? "redis-with-memory-fallback" : "memory", timestamp = DateTimeOffset.UtcNow });
}).WithTags("Health");

app.MapAuthEndpoints();
app.MapPublicEndpoints();
app.MapLookupDashboardEndpoints();
app.MapAdminMasterEndpoints();
app.MapAdminAccessEndpoints();
app.MapCaseEndpoints();
app.MapCaseManagementEndpoints();
app.MapNoticeManagementEndpoints();
app.MapLegalManagementEndpoints();
app.MapComplianceManagementEndpoints();
app.MapFileMovementEndpoints();
app.MapReportsAuditEndpoints();
app.MapMISReportingEndpoints();
app.MapPost("/api/v1/admin/jobs/automatic-escalation/run", (HttpContext context, AuthService auth, EscalationService escalation, AuditService audit) =>
{
    var actor = auth.RequireInternal(context, "ESCALATION_RULE_MANAGE");
    var result = escalation.RunAutomaticEscalation();
    audit.Write(context, "AUTOMATIC_ESCALATION_JOB_RUN", "JOB", null, newValue: new { actor = actor.Sub });
    return ApiResults.Ok(result, "Automatic escalation job completed.");
}).WithTags("Jobs");

var frontendCandidates = new[]
{
    Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath,"web","dist")),
    Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath,"..","web","dist")),
    Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath,"..","..","web","dist"))
};
var frontendDist = frontendCandidates.FirstOrDefault(Directory.Exists);
if (frontendDist is not null)
{
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(frontendDist) });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(frontendDist) });
    app.MapFallback(async context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/health"))
        {
            context.Response.StatusCode = 404;
            await context.Response.WriteAsJsonAsync(new { success = false, message = "Not found", code = "NOT_FOUND", errors = Array.Empty<object>() });
            return;
        }
        context.Response.ContentType = "text/html";
        await context.Response.SendFileAsync(Path.Combine(frontendDist, "index.html"));
    });
}
else
{
    app.MapFallback(() => Results.Json(new { success = false, message = "Not found", code = "NOT_FOUND", errors = Array.Empty<object>() }, statusCode: 404));
}

await app.RunAsync();

public partial class Program { }
