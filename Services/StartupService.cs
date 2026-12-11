namespace Kestrel.Services;

using System.Diagnostics;

/// <summary>
/// Manages launch-at-startup for an elevated application via Windows Scheduled Task.
/// Standard registry Run keys are blocked for elevated binaries, so we use schtasks.exe.
/// </summary>
public class StartupService
{
    private const string TaskName = "Kestrel";
    private readonly string _exePath;

    /// <summary>
    /// Gets or sets whether the application starts with Windows.
    /// </summary>
    public bool IsEnabled { get; private set; }

    /// <summary>
    /// Initialize the startup service.
    /// </summary>
    /// <param name="exePath">Full path to the application executable.</param>
    public StartupService(string exePath)
    {
        _exePath = exePath ?? throw new ArgumentNullException(nameof(exePath));
        CheckStatus();
    }

    /// <summary>
    /// Check if the startup task is currently enabled.
    /// </summary>
    public void CheckStatus()
    {
        try
        {
            var (exitCode, result) = RunSchtasks("/Query", "/TN", TaskName, "/FO", "LIST", "/V");
            IsEnabled = exitCode == 0 && !string.IsNullOrEmpty(result) && result.Contains(TaskName, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            IsEnabled = false;
        }
    }

    /// <summary>
    /// Enable launch-at-startup by creating a scheduled task.
    /// </summary>
    public void Enable()
    {
        if (string.IsNullOrWhiteSpace(_exePath))
            return;

        try
        {
            var (exitCode, _) = RunSchtasks("/Create", "/TN", TaskName, "/TR", $"\"{_exePath}\"", "/SC", "ONLOGON", "/RL", "HIGHEST", "/F");
            if (exitCode == 0)
            {
                IsEnabled = true;
            }
            else
            {
                CheckStatus();
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Failed to enable startup: {ex.Message}");
        }
    }

    /// <summary>
    /// Disable launch-at-startup by deleting the scheduled task.
    /// </summary>
    public void Disable()
    {
        try
        {
            var (exitCode, _) = RunSchtasks("/Delete", "/TN", TaskName, "/F");
            if (exitCode == 0)
            {
                IsEnabled = false;
            }
            else
            {
                CheckStatus();
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Failed to disable startup: {ex.Message}");
        }
    }

    /// <summary>
    /// Run schtasks.exe directly with structured arguments and return its exit code and output.
    /// </summary>
    private static (int ExitCode, string Output) RunSchtasks(params string[] arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "schtasks.exe",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var arg in arguments)
        {
            psi.ArgumentList.Add(arg);
        }

        using var process = Process.Start(psi);
        if (process == null)
            return (-1, string.Empty);

        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output);
    }
}
