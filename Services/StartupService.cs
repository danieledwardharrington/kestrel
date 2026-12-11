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
            var result = RunCommand("schtasks", $"/Query /TN \"{TaskName}\" /FO LIST /V");
            IsEnabled = !string.IsNullOrEmpty(result) && result.Contains("Kestrel", StringComparison.OrdinalIgnoreCase);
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
        try
        {
            // Escape the path for command line
            string escapedPath = _exePath.Replace("\"", "\\\"");
            string command = $"/Create /TN \"{TaskName}\" /TR \"\\\"{escapedPath}\\\"\" /SC ONLOGON /RL HIGHEST /F";
            RunCommand("schtasks", command);
            IsEnabled = true;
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
            RunCommand("schtasks", $"/Delete /TN \"{TaskName}\" /F");
            IsEnabled = false;
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Failed to disable startup: {ex.Message}");
        }
    }

    /// <summary>
    /// Run a command via cmd.exe and return the output.
    /// </summary>
    private string RunCommand(string fileName, string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c {fileName} {arguments}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi);
        process?.WaitForExit();
        return process?.StandardOutput.ReadToEnd() ?? string.Empty;
    }
}
