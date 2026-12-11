namespace Kestrel.ViewModels;

using System.Windows;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Kestrel.Core.Models;
using Kestrel.Services;

/// <summary>
/// View model for the overlay window.
/// Manages overlay state, positioning, and appearance settings.
/// </summary>
public partial class OverlayViewModel : ObservableObject
{
    private readonly SettingsService _settingsService;

    private OverlayAnchor _anchor;
    private int _customOffsetX;
    private int _customOffsetY;
    private int _padding;
    private int _fontSize;
    private FontWeight _fontWeight;
    private FontColorMode _fontColorMode;
    private string _fontColor = "#FFFFFF";
    private int _textOpacity = 100;
    private string _backgroundColor = "#000000";
    private int _backgroundOpacity = 65;
    private bool _isPositionUnlocked = false;
    private double _pixelShiftOffsetX = 0;
    private double _pixelShiftOffsetY = 0;
    private double _pixelShiftOffset = 0;

    public OverlayViewModel(SettingsService settingsService)
    {
        _settingsService = settingsService;

        var settings = settingsService.Settings;
        _anchor = settings.Anchor;
        _customOffsetX = settings.CustomOffsetX;
        _customOffsetY = settings.CustomOffsetY;
        _padding = settings.Padding;
        _fontSize = settings.FontSize;
        _fontWeight = settings.FontWeight;
        _fontColorMode = settings.FontColorMode;
        _fontColor = settings.FontColor;
        _textOpacity = settings.TextOpacity;
        _backgroundColor = settings.BackgroundColor;
        _backgroundOpacity = settings.BackgroundOpacity;
        _isPositionUnlocked = settings.IsPositionUnlocked;
    }

    public OverlayAnchor Anchor
    {
        get => _anchor;
        set
        {
            if (SetProperty(ref _anchor, value))
            {
                UpdateSettings(s => s.Anchor = value);
            }
        }
    }

    public int CustomOffsetX
    {
        get => _customOffsetX;
        set
        {
            if (SetProperty(ref _customOffsetX, value))
            {
                UpdateSettings(s => s.CustomOffsetX = value);
            }
        }
    }

    public int CustomOffsetY
    {
        get => _customOffsetY;
        set
        {
            if (SetProperty(ref _customOffsetY, value))
            {
                UpdateSettings(s => s.CustomOffsetY = value);
            }
        }
    }

    public int Padding
    {
        get => _padding;
        set
        {
            if (SetProperty(ref _padding, Math.Max(0, Math.Min(32, value))))
            {
                UpdateSettings(s => s.Padding = value);
            }
        }
    }

    public int FontSize
    {
        get => _fontSize;
        set
        {
            if (SetProperty(ref _fontSize, Math.Max(12, Math.Min(48, value))))
            {
                UpdateSettings(s => s.FontSize = value);
            }
        }
    }

    public FontWeight FontWeight
    {
        get => _fontWeight;
        set
        {
            if (SetProperty(ref _fontWeight, value))
            {
                UpdateSettings(s => s.FontWeight = value);
            }
        }
    }

    public FontColorMode FontColorMode
    {
        get => _fontColorMode;
        set
        {
            if (SetProperty(ref _fontColorMode, value))
            {
                UpdateSettings(s => s.FontColorMode = value);
            }
        }
    }

    public string FontColor
    {
        get => _fontColor;
        set
        {
            if (SetProperty(ref _fontColor, value))
            {
                UpdateSettings(s => s.FontColor = value);
            }
        }
    }

    public int TextOpacity
    {
        get => _textOpacity;
        set
        {
            if (SetProperty(ref _textOpacity, Math.Max(10, Math.Min(100, value))))
            {
                UpdateSettings(s => s.TextOpacity = value);
            }
        }
    }

    public string BackgroundColor
    {
        get => _backgroundColor;
        set
        {
            if (SetProperty(ref _backgroundColor, value))
            {
                UpdateSettings(s => s.BackgroundColor = value);
            }
        }
    }

    public int BackgroundOpacity
    {
        get => _backgroundOpacity;
        set
        {
            if (SetProperty(ref _backgroundOpacity, Math.Max(0, Math.Min(100, value))))
            {
                UpdateSettings(s => s.BackgroundOpacity = value);
            }
        }
    }

    public bool IsPositionUnlocked
    {
        get => _isPositionUnlocked;
        set
        {
            if (SetProperty(ref _isPositionUnlocked, value))
            {
                UpdateSettings(s => s.IsPositionUnlocked = value);
            }
        }
    }

    public double PixelShiftOffsetX
    {
        get => _pixelShiftOffsetX;
        set => SetProperty(ref _pixelShiftOffsetX, value);
    }

    public double PixelShiftOffsetY
    {
        get => _pixelShiftOffsetY;
        set => SetProperty(ref _pixelShiftOffsetY, value);
    }

    public string FpsText => _telemetryEngine.GetCurrentValue("FpsMetricProvider").ToString("0");

    public string UnitText => "FPS";

    public SolidColorBrush BackgroundColorBrush
    {
        get
        {
            if (ColorConverter.ConvertFromString(BackgroundColor) is Color color)
            {
                byte alpha = (byte)((BackgroundOpacity * 255) / 100);
                return new SolidColorBrush(Color.FromRgb(color.R, color.G, color.B));
            }
            return Brushes.Black;
        }
    }

    public SolidColorBrush FontColorBrush
    {
        get
        {
            var color = GetDynamicFontColor();
            return new SolidColorBrush(color);
        }
    }

    public double TextOpacityValue => (double)TextOpacity / 100.0;

    private TelemetryEngine _telemetryEngine;

    public OverlayViewModel(SettingsService settingsService, TelemetryEngine telemetryEngine)
    {
        _settingsService = settingsService;
        _telemetryEngine = telemetryEngine;

        var settings = settingsService.Settings;
        _anchor = settings.Anchor;
        _customOffsetX = settings.CustomOffsetX;
        _customOffsetY = settings.CustomOffsetY;
        _padding = settings.Padding;
        _fontSize = settings.FontSize;
        _fontWeight = settings.FontWeight;
        _fontColorMode = settings.FontColorMode;
        _fontColor = settings.FontColor;
        _textOpacity = settings.TextOpacity;
        _backgroundColor = settings.BackgroundColor;
        _backgroundOpacity = settings.BackgroundOpacity;
        _isPositionUnlocked = settings.IsPositionUnlocked;
    }

    private Color GetDynamicFontColor()
    {
        if (FontColorMode != FontColorMode.Dynamic)
        {
            if (ColorConverter.ConvertFromString(FontColor) is Color color)
            {
                byte alpha = (byte)((TextOpacity * 255) / 100);
                return Color.FromRgb(color.R, color.G, color.B);
            }
            return Colors.White;
        }

        // Dynamic color based on FPS
        var fps = _telemetryEngine.GetCurrentValue("FpsMetricProvider");
        if (fps < 30)
            return Color.FromRgb(255, 69, 58); // Red (#FF453A)
        else if (fps < 60)
            return Color.FromRgb(255, 214, 10); // Yellow (#FFD60A)
        else
            return Color.FromRgb(50, 215, 75); // Green (#32D74B)
    }

    private void UpdateSettings(Action<AppSettings> action)
    {
        _settingsService.UpdateProperties(action);
    }

    public void ApplyPixelShift(double distance, double intervalMinutes)
    {
        var timer = new System.Timers.Timer(intervalMinutes * 60 * 1000);
        timer.Elapsed += OnPixelShiftTimerElapsed;
        timer.AutoReset = true;
        timer.Start();
    }

    private int _pixelShiftPhase = 0;

    private void OnPixelShiftTimerElapsed(object? sender, System.Timers.ElapsedEventArgs e)
    {
        var distance = _settingsService.Settings.PixelShiftDistance;

        var phases = new[] {
            (0d, 0d), (distance, 0d), (distance, distance), (0d, distance),
            (-distance, distance), (-distance, 0d), (-distance, -distance), (0d, -distance)
        };

        _pixelShiftPhase = (_pixelShiftPhase + 1) % phases.Length;
        var phase = phases[_pixelShiftPhase];

        Application.Current?.Dispatcher.Invoke(() =>
        {
            PixelShiftOffsetX = phase.Item1;
            PixelShiftOffsetY = phase.Item2;
        });
    }
}
