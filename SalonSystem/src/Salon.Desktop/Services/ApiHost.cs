using System.Diagnostics;
using System.IO;

namespace Salon.Desktop.Services;

/// <summary>
/// On a single-PC installation the user only opens SalonSystem.exe: when the API is not running yet,
/// this starts Salon.Api.exe in the background and stops it again when the program closes.
/// </summary>
public class ApiHost(AppConfig config, ApiClient api)
{
    private Process? _started;

    public async Task<bool> EnsureRunningAsync()
    {
        if (await api.IsReachableAsync(TimeSpan.FromSeconds(3))) return true;
        if (!config.AutoStartApi || !IsLocal(config.ApiBaseUrl)) return false;

        string? exe = FindApiExe();
        if (exe is null) return false;
        try
        {
            // --urls makes the API listen exactly where this program is going to look for it.
            _started = Process.Start(new ProcessStartInfo(exe, ["--urls", config.ApiBaseUrl])
            {
                WorkingDirectory = Path.GetDirectoryName(exe)!,
                UseShellExecute = false,
                CreateNoWindow = true,
            });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException)
        {
            return false;
        }

        // The first start also has to connect to SQL Server, so give it some time.
        for (int i = 0; i < 40; i++)
        {
            if (_started is null || _started.HasExited) return false;
            if (await api.IsReachableAsync(TimeSpan.FromSeconds(2))) return true;
            await Task.Delay(500);
        }
        return false;
    }

    /// <summary>Stops the API, but only if this program was the one that started it.</summary>
    public void Stop()
    {
        try
        {
            if (_started is { HasExited: false }) _started.Kill(entireProcessTree: true);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // It already stopped by itself.
        }
    }

    private static bool IsLocal(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.IsLoopback || uri.Host.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase));

    private string? FindApiExe()
    {
        string here = AppContext.BaseDirectory;
        string[] candidates =
        [
            config.ApiExePath,
            Path.Combine(here, "Api", "Salon.Api.exe"),
            Path.Combine(here, "..", "Api", "Salon.Api.exe"),
            // Running from the source tree (Visual Studio / dotnet run).
            Path.Combine(here, "..", "..", "..", "..", "Salon.Api", "bin", "Debug", "net10.0", "Salon.Api.exe"),
            Path.Combine(here, "..", "..", "..", "..", "Salon.Api", "bin", "Release", "net10.0", "Salon.Api.exe"),
        ];
        return candidates.Where(c => !string.IsNullOrWhiteSpace(c)).Select(Path.GetFullPath).FirstOrDefault(File.Exists);
    }
}
