namespace Kestrel.Core.Models;

using System.Windows.Forms;

/// <summary>
/// DTO for monitor information used in overlay placement selection.
/// </summary>
public class MonitorInfo
{
    /// <summary>
    /// Device name (e.g., "\\.\DISPLAY1").
    /// </summary>
    public string DeviceName { get; set; } = string.Empty;

    /// <summary>
    /// Friendly display name (e.g., "Dell U2723QE").
    /// </summary>
    public string FriendlyName { get; set; } = string.Empty;

    /// <summary>
    /// Virtual screen X coordinate of the monitor's left edge (physical pixels).
    /// </summary>
    public int Left { get; set; } = 0;

    /// <summary>
    /// Virtual screen Y coordinate of the monitor's top edge (physical pixels).
    /// </summary>
    public int Top { get; set; } = 0;

    /// <summary>
    /// Screen resolution width in pixels.
    /// </summary>
    public int Width { get; set; } = 1920;

    /// <summary>
    /// Screen resolution height in pixels.
    /// </summary>
    public int Height { get; set; } = 1080;

    /// <summary>
    /// Primary monitor indicator.
    /// </summary>
    public bool IsPrimary { get; set; } = false;

    /// <summary>
    /// Create MonitorInfo from Windows.Forms.Screen object.
    /// </summary>
    public static MonitorInfo FromScreen(Screen screen)
    {
        return new MonitorInfo
        {
            DeviceName = screen.DeviceName,
            FriendlyName = screen.DeviceName.Replace("\\\\.\\DISPLAY", "Display ") + (screen.Primary ? " (Primary)" : string.Empty),
            Left = screen.Bounds.Left,
            Top = screen.Bounds.Top,
            Width = screen.Bounds.Width,
            Height = screen.Bounds.Height,
            IsPrimary = screen.Primary
        };
    }

    public override bool Equals(object? obj)
    {
        return obj is MonitorInfo other &&
               string.Equals(DeviceName, other.DeviceName, StringComparison.OrdinalIgnoreCase);
    }

    public override int GetHashCode()
    {
        return StringComparer.OrdinalIgnoreCase.GetHashCode(DeviceName ?? string.Empty);
    }
}

/// <summary>
/// DTO for target process information in manual selection mode.
/// </summary>
public class TargetProcessInfo
{
    /// <summary>
    /// Process ID.
    /// </summary>
    public int Pid { get; set; }

    /// <summary>
    /// Process name (e.g., "GAME-RETAIL").
    /// </summary>
    public string ProcessName { get; set; } = string.Empty;

    /// <summary>
    /// Main window title.
    /// </summary>
    public string WindowTitle { get; set; } = string.Empty;

    /// <summary>
    /// Create TargetProcessInfo from process information.
    /// </summary>
    public static TargetProcessInfo FromProcess(System.Diagnostics.Process process)
    {
        return new TargetProcessInfo
        {
            Pid = process.Id,
            ProcessName = process.ProcessName,
            WindowTitle = process.MainWindowTitle
        };
    }
}
