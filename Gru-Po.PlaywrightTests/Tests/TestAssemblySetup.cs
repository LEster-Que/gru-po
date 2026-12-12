using System.Diagnostics;
using NUnit.Framework;
using GruPo.PlaywrightTests.Utils;

namespace GruPo.PlaywrightTests.Tests;

[SetUpFixture]
public class TestAssemblySetup
{
    private Process? _serverProcess;

    [OneTimeSetUp]
    public async Task StartServerIfNeeded()
    {
        if (await IsServerReachable())
            return;

        var gruPoProjectDir = FindGruPoProjectDir();
        if (gruPoProjectDir == null)
            throw new InvalidOperationException("Could not locate Gru-Po/gru-po.csproj from test output directory.");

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
