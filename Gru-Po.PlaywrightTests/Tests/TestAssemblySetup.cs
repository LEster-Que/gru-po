using System.Diagnostics;
using System.Text.Json;
using MySqlConnector;
using NUnit.Framework;
using GruPo.PlaywrightTests.Utils;

namespace GruPo.PlaywrightTests.Tests;

[SetUpFixture]
public class TestAssemblySetup
{
    private const string GruPoUserSecretsId = "92b6fc98-e002-41e9-bc34-cc4bdaf6d7c6";
    private Process? _serverProcess;

    [OneTimeSetUp]
    public async Task StartServerIfNeeded()
    {
        var gruPoProjectDir = FindGruPoProjectDir()
            ?? throw new InvalidOperationException("Could not locate Gru-Po/gru-po.csproj from test output directory.");

        await ResetDatabaseIfConfigured(gruPoProjectDir);

        if (await IsServerReachable())
            return;

        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"run --project \"{Path.Combine(gruPoProjectDir, "gru-po.csproj")}\" --urls {TestConfig.BaseUrl}",
            WorkingDirectory = gruPoProjectDir,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        _serverProcess = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start Gru-Po web application.");

        // Drain output asynchronously so the process never blocks on stdout/stderr buffers
        _serverProcess.BeginOutputReadLine();
        _serverProcess.BeginErrorReadLine();

        for (var i = 0; i < 60; i++)
        {
            if (_serverProcess.HasExited)
                throw new InvalidOperationException($"Gru-Po exited prematurely with code {_serverProcess.ExitCode}.");

            if (await IsServerReachable())
                return;

            await Task.Delay(500);
        }

        throw new TimeoutException($"Gru-Po did not start listening on {TestConfig.BaseUrl} within 30 seconds.");
    }

    [OneTimeTearDown]
    public void StopServer()
    {
        if (_serverProcess is { HasExited: false })
        {
            _serverProcess.Kill(entireProcessTree: true);
            _serverProcess.Dispose();
        }
    }

    private static async Task ResetDatabaseIfConfigured(string gruPoProjectDir)
    {
        var connString = ResolveConnectionString(gruPoProjectDir);
        if (string.IsNullOrWhiteSpace(connString))
            return;

        var repoRoot = Directory.GetParent(gruPoProjectDir)?.FullName;
        var schemaPath = repoRoot != null ? Path.Combine(repoRoot, "schema.sql") : null;
        if (schemaPath == null || !File.Exists(schemaPath))
            return;

        var builder = new MySqlConnectionStringBuilder(connString)
        {
            AllowUserVariables = true
        };
        var sql = await File.ReadAllTextAsync(schemaPath);

        await using var conn = new MySqlConnection(builder.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    private static string? ResolveConnectionString(string gruPoProjectDir)
    {
        var fromEnv = Environment.GetEnvironmentVariable("TEST_DB_CONNECTION");
        if (!string.IsNullOrWhiteSpace(fromEnv))
            return fromEnv;

        var secretsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Microsoft", "UserSecrets", GruPoUserSecretsId, "secrets.json");

        foreach (var path in new[]
        {
            secretsPath,
            Path.Combine(gruPoProjectDir, "appsettings.Development.json"),
            Path.Combine(gruPoProjectDir, "appsettings.json")
        })
        {
            if (!File.Exists(path)) continue;
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                if (doc.RootElement.TryGetProperty("ConnectionStrings:DefaultConnection", out var flat)
                    && flat.ValueKind == JsonValueKind.String)
                {
                    var val = flat.GetString();
                    if (!string.IsNullOrWhiteSpace(val) && !val.Contains("YOUR_MYSQL_PASSWORD"))
                        return val;
                }
                if (doc.RootElement.TryGetProperty("ConnectionStrings", out var cs)
                    && cs.TryGetProperty("DefaultConnection", out var nested)
                    && nested.ValueKind == JsonValueKind.String)
                {
                    var val = nested.GetString();
                    if (!string.IsNullOrWhiteSpace(val) && !val.Contains("YOUR_MYSQL_PASSWORD"))
                        return val;
                }
            }
            catch
            {
                // Ignore malformed config file and fall through
            }
        }

        return null;
    }

    private static async Task<bool> IsServerReachable()
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            using var response = await client.GetAsync(TestConfig.BaseUrl);
            return (int)response.StatusCode < 500;
        }
        catch
        {
            return false;
        }
    }

    private static string? FindGruPoProjectDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "Gru-Po");
            if (File.Exists(Path.Combine(candidate, "gru-po.csproj")))
                return candidate;
            dir = dir.Parent;
        }
        return null;
    }
}
