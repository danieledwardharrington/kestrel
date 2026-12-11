namespace Kestrel.Core.Models;

using System.Text.Json.Serialization;

/// <summary>
/// Application settings model with strongly-typed configuration.
/// Properties support live notifications and persist to %AppData%\Kestrel\settings.json.
/// </summary>
public class AppSettings
{
    /// <summary>
    /// Application theme (Dark, Light, System).
    /// </summary>
    public ApplicationTheme Theme { get; set; } = ApplicationTheme.Dark;

    /// <summary>
    /// Monitor selection for overlay placement.
    /// </summary>
    public MonitorInfo Monitor { get; set; } = new MonitorInfo();

    /// <summary>
    /// Overlay anchor position on the selected monitor.
    /// </summary>
    public OverlayAnchor Anchor { get; set; } = OverlayAnchor.TopLeft;

    /// <summary>
    /// Custom X offset (relative to anchor) in pixels.
    /// </summary>
    public int CustomOffsetX { get; set; } = 0;

    /// <summary>
    /// Custom Y offset (relative to anchor) in pixels.
    /// </summary>
    public int CustomOffsetY { get; set; } = 0;

    /// <summary>
    /// Target mode: Auto (foreground window) or Manual (selected process).
    /// </summary>
    public TargetMode TargetMode { get; set; } = TargetMode.Auto;

    /// <summary>
    /// Manual target process PID when TargetMode is Manual.
    /// </summary>
    public int? ManualTargetPid { get; set; }

    /// <summary>
    /// Overlay visibility state.
    /// </summary>
    public bool IsOverlayVisible { get; set; } = true;

    /// <summary>
    /// Whether overlay position is unlocked for dragging.
    /// </summary>
    public bool IsPositionUnlocked { get; set; } = false;

    /// <summary>
    /// Close window action: Minimize to tray or Exit.
    /// </summary>
    public CloseWindowAction CloseWindowAction { get; set; } = CloseWindowAction.MinimizeToTray;

    /// <summary>
    /// Whether the "FPS" unit label is shown next to the frame rate value.
    /// </summary>
    public bool ShowFpsLabel { get; set; } = true;

    /// <summary>
    /// Overlay padding in pixels (0-32, default 8).
    /// </summary>
    public int Padding { get; set; } = 8;

    /// <summary>
    /// Font size in points (12-48, default 18).
    /// </summary>
    public int FontSize { get; set; } = 18;

    /// <summary>
    /// Font weight for overlay text.
    /// </summary>
    public System.Windows.FontWeight FontWeight { get; set; } = System.Windows.FontWeight.FromOpenTypeWeight(600);

    /// <summary>
    /// Font color mode: Static or Dynamic (based on FPS).
    /// </summary>
    public FontColorMode FontColorMode { get; set; } = FontColorMode.Static;

    /// <summary>
    /// Static font color in hex format (#RRGGBB).
    /// </summary>
    public string FontColor { get; set; } = "#FFFFFF";

    /// <summary>
    /// Text opacity (10-100, default 100).
    /// </summary>
    public int TextOpacity { get; set; } = 100;

    /// <summary>
    /// Background color in hex format (#RRGGBB).
    /// </summary>
    public string BackgroundColor { get; set; } = "#000000";

    /// <summary>
    /// Background opacity (0-100, default 65).
    /// </summary>
    public int BackgroundOpacity { get; set; } = 65;

    /// <summary>
    /// Whether OLED burn-in protection (pixel shift) is enabled.
    /// </summary>
    public bool IsOledBurnInProtectionEnabled { get; set; } = true;

    /// <summary>
    /// Pixel shift distance in pixels (1-15, default 3).
    /// </summary>
    public int PixelShiftDistance { get; set; } = 3;

    /// <summary>
    /// Pixel shift interval in minutes (1-30, default 2).
    /// </summary>
    public int PixelShiftIntervalMinutes { get; set; } = 2;

    /// <summary>
    /// Hotkey modifier keys (Ctrl, Shift, Alt, Win).
    /// </summary>
    public HotkeyModifier HotkeyModifiers { get; set; } = HotkeyModifier.Ctrl | HotkeyModifier.Shift;

    /// <summary>
    /// Hotkey key code (default F key).
    /// </summary>
    public int HotkeyKey { get; set; } = 0x46; // VK_F

    /// <summary>
    /// Reset all settings to factory defaults.
    /// </summary>
    public void ResetToDefaults()
    {
        Theme = ApplicationTheme.Dark;
        Monitor = new MonitorInfo();
        Anchor = OverlayAnchor.TopLeft;
        CustomOffsetX = 0;
        CustomOffsetY = 0;
        TargetMode = TargetMode.Auto;
        ManualTargetPid = null;
        IsOverlayVisible = true;
        IsPositionUnlocked = false;
        CloseWindowAction = CloseWindowAction.MinimizeToTray;
        ShowFpsLabel = true;
        Padding = 8;
        FontSize = 18;
        FontWeight = System.Windows.FontWeight.FromOpenTypeWeight(600);
        FontColorMode = FontColorMode.Static;
        FontColor = "#FFFFFF";
        TextOpacity = 100;
        BackgroundColor = "#000000";
        BackgroundOpacity = 65;
        IsOledBurnInProtectionEnabled = true;
        PixelShiftDistance = 3;
        PixelShiftIntervalMinutes = 2;
        HotkeyModifiers = HotkeyModifier.Ctrl | HotkeyModifier.Shift;
        HotkeyKey = 0x46;
    }

    /// <summary>
    /// Factory method to create settings with default values.
    /// </summary>
    public static AppSettings CreateDefault() => new AppSettings();
}

/// <summary>
/// Application theme selection.
/// </summary>
public enum ApplicationTheme
{
    Dark,
    Light,
    System
}

/// <summary>
/// Overlay anchor positions on a monitor.
/// </summary>
public enum OverlayAnchor
{
    TopLeft,
    TopCenter,
    TopRight,
    BottomLeft,
    BottomCenter,
    BottomRight
}

/// <summary>
/// Target process selection mode.
/// </summary>
public enum TargetMode
{
    Auto,
    Manual
}

/// <summary>
/// Close window action on exit.
/// </summary>
public enum CloseWindowAction
{
    MinimizeToTray,
    Exit
}

/// <summary>
/// Font color mode for overlay.
/// </summary>
public enum FontColorMode
{
    Static,
    Dynamic
}

/// <summary>
/// Hotkey modifier keys.
/// </summary>
[Flags]
public enum HotkeyModifier
{
    None = 0,
    Ctrl = 1,
    Shift = 2,
    Alt = 4,
    Win = 8
}
