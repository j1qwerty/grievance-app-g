using Grievance.Domain.Configuration;
using Grievance.Persistence.Database;
using System.Diagnostics;
using System.Net;

namespace Grievance.ApiTests;

public sealed class TestHost : IAsyncDisposable
{
    private readonly Process? _process;
    private readonly List<string> _output = [];

    private TestHost(Uri baseUri, Process? process)
    {
        BaseUri = baseUri;
        _process = process;
    }

    public Uri BaseUri { get; }

    /// <summary>Full path of the SQLite database the harness created, or null when an external API was supplied.</summary>
    public static string? DatabasePath { get; private set; }
    /// <summary>Full path of the isolated upload-storage directory the harness created.</summary>
    public static string? StoragePath { get; private set; }

    /// <summary>
    /// Provider the harness was asked to exercise, from <c>--provider</c> or <c>DB_PROVIDER</c>.
    /// This is the value the child API is started with, and the value the readiness payload is
    /// asserted against, so a silent fallback to SQLite cannot pass unnoticed.
    /// </summary>
    public static string Provider { get; private set; } = "sqlite";

    /// <summary>
    /// A connection to the same database the API under test uses, for the few assertions that must
    /// read state the API deliberately does not project. Resolved through the production
    /// <see cref="DatabaseProviderResolver"/> so the harness applies the same rules as startup, and
    /// so an explicit SQL Server request that cannot connect fails here rather than quietly reading
    /// a stale SQLite file.
    /// </summary>
    public static IDb Database { get; private set; } = null!;

    public static async Task<TestHost> StartAsync(string[] args, CancellationToken cancellationToken = default)
    {
        var suppliedUrl = ReadArgument(args, "--base-url") ?? Environment.GetEnvironmentVariable("TEST_BASE_URL");
        var startApi = !string.Equals(ReadArgument(args, "--start-api") ?? Environment.GetEnvironmentVariable("TEST_START_API"), "false", StringComparison.OrdinalIgnoreCase);
        var baseUri = new Uri(suppliedUrl ?? "http://127.0.0.1:4199", UriKind.Absolute);

        Provider = (ReadArgument(args, "--provider") ?? Environment.GetEnvironmentVariable("DB_PROVIDER") ?? "sqlite").ToLowerInvariant();
        if (Provider is not ("sqlite" or "sqlserver"))
            throw new InvalidOperationException($"--provider must be sqlite or sqlserver, not '{Provider}'.");

        if (!startApi)
        {
            var external = new TestHost(baseUri, null);
            ResolveHarnessDatabase();
            await external.WaitUntilReadyAsync(cancellationToken);
            return external;
        }

        var root = FindSolutionRoot();
        var artifacts = Path.Combine(root, ".test-artifacts");
        var storage = Path.Combine(artifacts, "storage");
        StoragePath = storage;
        Directory.CreateDirectory(artifacts);

        // Only SQLite gets a private database file to delete. SQL Server holds its state in a server
        // the harness deliberately does not own, so wiping a file here would be a no-op at best and
        // would suggest a reset that never happened.
        string? database = null;
        if (Provider == "sqlite")
        {
            database = Path.Combine(artifacts, "grievance.e2e.sqlite");
            // Published for assertions that need to read the E2E database directly, so they never
            // re-derive this path. Deriving it independently is not portable: the solution root
            // resolves differently depending on the working directory the runner is launched from.
            DatabasePath = database;
            foreach (var path in new[] { database, database + "-wal", database + "-shm" })
                if (File.Exists(path)) File.Delete(path);
        }
        else if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")))
            throw new InvalidOperationException("--provider sqlserver requires DB_CONNECTION_STRING; the harness will not invent one.");

        if (Directory.Exists(storage)) Directory.Delete(storage, true);

        var executable = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet";
        var project = Path.Combine(root, "Grievance.Api", "Grievance.Api.csproj");
        // Release by default, and never implicitly. `dotnet run` defaults to Debug, which silently
        // starts a different binary from the one the caller built and inspected; two stale-binary
        // incidents came from exactly this. TEST_API_CONFIGURATION overrides it when a caller really
        // wants another configuration.
        var configuration = Environment.GetEnvironmentVariable("TEST_API_CONFIGURATION") ?? "Release";
        var startInfo = new ProcessStartInfo(executable, $"run -c {configuration} --project \"{project}\" --no-launch-profile")
        {
            WorkingDirectory = root,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.Environment["NODE_ENV"] = "development";
        startInfo.Environment["HOST"] = baseUri.Host;
        startInfo.Environment["PORT"] = baseUri.Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (database is not null) startInfo.Environment["DATABASE_PATH"] = database;
        startInfo.Environment["STORAGE_PATH"] = storage;
        startInfo.Environment["JWT_ACCESS_SECRET"] = "e2e-access-secret-must-be-at-least-thirty-two-characters";
        startInfo.Environment["JWT_REFRESH_SECRET"] = "e2e-refresh-secret-must-be-at-least-thirty-two-characters";
        startInfo.Environment["COOKIE_SECURE"] = "false";
        startInfo.Environment["DEV_RETURN_OTP"] = "true";
        startInfo.Environment["DEV_FILE_SCANNER"] = "allow";
        startInfo.Environment["CACHE_ENABLED"] = Environment.GetEnvironmentVariable("CACHE_ENABLED") ?? "false";
        startInfo.Environment["REDIS_CONNECTION"] = Environment.GetEnvironmentVariable("REDIS_CONNECTION") ?? "127.0.0.1:6379,abortConnect=false,connectTimeout=1000,syncTimeout=1000";
        startInfo.Environment["REDIS_INSTANCE_NAME"] = "grievance:e2e:";
        startInfo.Environment["AUTO_ESCALATION_CRON"] = "0 0 1 1 *";
        // Set explicitly rather than inherited, so a stale value from the caller cannot steer the
        // child at a different engine than the one this run is asserting on.
        startInfo.Environment["DB_PROVIDER"] = Provider;
        startInfo.Environment["DB_FORCE_SQLITE"] = null;
        if (Provider == "sqlserver")
        {
            startInfo.Environment["DB_CONNECTION_STRING"] = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING");
            startInfo.Environment["DB_TRACE_SQL"] = Environment.GetEnvironmentVariable("DB_TRACE_SQL") ?? "false";
        }
        else
        {
            startInfo.Environment["DB_CONNECTION_STRING"] = null;
        }

        ResolveHarnessDatabase();

        var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        if (!process.Start()) throw new InvalidOperationException("Could not start the ASP.NET Core API process.");

        var host = new TestHost(baseUri, process);
        process.OutputDataReceived += (_, eventArgs) => host.Capture(eventArgs.Data);
        process.ErrorDataReceived += (_, eventArgs) => host.Capture(eventArgs.Data);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            await host.WaitUntilReadyAsync(cancellationToken);
            return host;
        }
        catch
        {
            await host.DisposeAsync();
            throw;
        }
    }

    private async Task WaitUntilReadyAsync(CancellationToken cancellationToken)
    {
        using var client = new HttpClient { BaseAddress = BaseUri, Timeout = TimeSpan.FromSeconds(3) };
        var deadline = DateTimeOffset.UtcNow.AddSeconds(ReadyTimeoutSeconds);
        Exception? lastError = null;
        while (DateTimeOffset.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_process is { HasExited: true })
                throw new InvalidOperationException($"API exited before becoming ready with code {_process.ExitCode}.\n{string.Join(Environment.NewLine, _output.TakeLast(100))}");
            try
            {
                using var response = await client.GetAsync("/health/ready", cancellationToken);
                if (response.StatusCode == HttpStatusCode.OK) return;
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                lastError = exception;
            }
            await Task.Delay(500, cancellationToken);
        }
        throw new TimeoutException($"API did not become ready at {BaseUri} within {ReadyTimeoutSeconds}s. Last error: {lastError?.Message}\n{string.Join(Environment.NewLine, _output.TakeLast(100))}");
    }

    /// <summary>
    /// How long to wait for the API to seed and become ready.
    /// <para>
    /// Seeding is a few hundred individually-executed statements. Against a local SQLite file that
    /// finishes in seconds, but against SQL Server every statement is a round trip, and over an SSH
    /// tunnel each one costs a network latency. A single fixed 90 second budget was tuned for the
    /// local case and made SQL Server look like a hang. Override with
    /// TEST_READY_TIMEOUT_SECONDS when a link is slower still.
    /// </para>
    /// </summary>
    private static int ReadyTimeoutSeconds =>
        int.TryParse(Environment.GetEnvironmentVariable("TEST_READY_TIMEOUT_SECONDS"), out var seconds) && seconds > 0
            ? seconds
            : Provider == "sqlserver" ? 900 : 90;

    private void Capture(string? line)
    {
        if (string.IsNullOrWhiteSpace(line)) return;
        lock (_output)
        {
            _output.Add(line);
            if (_output.Count > 1000) _output.RemoveRange(0, 200);
        }
        if (string.Equals(Environment.GetEnvironmentVariable("TEST_SHOW_API_LOGS"), "true", StringComparison.OrdinalIgnoreCase))
            Console.WriteLine("[api] " + line);
    }

    public async ValueTask DisposeAsync()
    {
        if (_process is null) return;
        try
        {
            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
                await _process.WaitForExitAsync();
            }
        }
        finally
        {
            _process.Dispose();
        }
    }

    /// <summary>
    /// Opens the harness's own connection to the engine under test, using the production resolver so
    /// the harness inherits the asymmetric rules rather than reimplementing them. An explicit
    /// SQL Server run must either connect or throw: a harness that quietly fell back to SQLite would
    /// assert against a different database than the one the API is writing to, and every database
    /// assertion would pass for the wrong reason.
    /// </summary>
    private static void ResolveHarnessDatabase()
    {
        var options = AppOptions.FromEnvironment();
        if (string.Equals(Provider, "sqlite", StringComparison.OrdinalIgnoreCase))
            options = new AppOptions { DatabasePath = DatabasePath ?? options.DatabasePath };

        (Database, var selection) = DatabaseProviderResolver.Resolve(options,
            message => Console.WriteLine("[db] " + message));

        if (!string.Equals(Database.ProviderName, Provider, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"The harness resolved provider '{Database.ProviderName}' but was asked for '{Provider}'. " +
                "Refusing to assert against a database the API is not using.");
        if (selection.FellBackToSqlite)
            throw new InvalidOperationException("The harness fell back to SQLite; the SQL Server run would prove nothing.");

        RequireEmptyDatabase();
    }

    /// <summary>
    /// Refuses to start against a database that already holds grievance rows.
    /// <para>
    /// A SQLite run gets this for free: the harness deletes its database file before each run. A
    /// SQL Server database is shared, long-lived state that the harness must not delete on its own, so
    /// without this check a second run replays the first run's writes. The symptom is not an obvious
    /// error but a misleading one, because the flow asserts on seeded demo rows and finds them already
    /// mutated: a "closed" demo grievance left REOPENED by a previous run fails a reopen assertion and
    /// looks like a dialect bug when it is only leftover state.
    /// </para>
    /// </summary>
    private static void RequireEmptyDatabase()
    {
        if (!string.Equals(Provider, "sqlserver", StringComparison.OrdinalIgnoreCase)) return;
        // Checked before the API child starts, so a freshly seeded database still reads as empty.
        long existing;
        try
        {
            existing = Database.Long("SELECT COUNT(*) FROM grievances");
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                "Could not confirm the SQL Server database is empty. Apply schema.sqlserver.sql with a " +
                $"db_owner principal before running the flow suite: {exception.Message}", exception);
        }

        if (existing != 0)
            throw new InvalidOperationException(
                $"The SQL Server database already holds {existing} grievance(s). This suite expects to start from an " +
                "empty database, and a used one produces failures that look like translation defects but are " +
                "leftover state. Drop and recreate the database, apply schema.sqlserver.sql as the migrator, " +
                "and run again.");
    }

    private static string? ReadArgument(string[] args, string name)
    {
        for (var index = 0; index < args.Length; index++)
        {
            if (args[index].Equals(name, StringComparison.OrdinalIgnoreCase) && index + 1 < args.Length) return args[index + 1];
            if (args[index].StartsWith(name + "=", StringComparison.OrdinalIgnoreCase)) return args[index][(name.Length + 1)..];
        }
        return null;
    }

    private static string FindSolutionRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "Grievance.sln"))) return current.FullName;
            current = current.Parent;
        }
        current = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "Grievance.sln"))) return current.FullName;
            current = current.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate Grievance.sln from the test runner directory.");
    }
}
