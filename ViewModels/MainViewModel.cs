namespace Kestrel.ViewModels;

using System.Collections.ObjectModel;
using System.Windows.Forms;
using System.Windows;
using System;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kestrel.Core.Interfaces;
using Kestrel.Core.Models;
using Kestrel.Interop;
using Kestrel.Services;
using Kestrel.Views;

/// <summary>
/// Main application view model coordinating all services and settings.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly SettingsService _settingsService;
    private readonly StartupService _startupService;
    private readonly OverlayWindow _overlayWindow;

    private bool _isOverlayVisible = true;
    private bool _isPositionUnlocked = false;
    private bool _isOledBurnInProtectionEnabled = true;

    [ObservableProperty]
    private ObservableCollection<MonitorInfo> _monitors = new();

    [ObservableProperty]
    private MonitorInfo _selectedMonitor;

    [ObservableProperty]
    private TargetProcessInfo _selectedProcess;

    [ObservableProperty]
    private ObservableCollection<TargetProcessInfo> _availableProcesses = new();

    public ApplicationTheme SelectedTheme
    {
        get => _settingsService.Settings.Theme;
        set => _settingsService.UpdateProperty((s) => s.Theme, value);
    }

    public bool IsStartupEnabled
    {
        get => _startupService.IsEnabled;
        set
        {
            if (value)
                _startupService.Enable();
            else
                _startupService.Disable();
        }
    }

    public ApplicationTheme[] Themes => (ApplicationTheme[])Enum.GetValues(typeof(ApplicationTheme));
    public string[] AnchorPositions => Enum.GetNames(typeof(OverlayAnchor));
    public System.Windows.FontWeight[] FontWeights => new[] { System.Windows.FontWeights.Light, System.Windows.FontWeights.Regular, System.Windows.FontWeights.SemiBold, System.Windows.FontWeights.Bold };
    public string[] HotkeyModifiers => new[] { "Ctrl", "Shift", "Alt", "Win" };
    public int[] HotkeyKeys => new[] { 0x41, 0x42, 0x43, 0x44, 0x45, 0x46, 0x47, 0x48, 0x49, 0x4A, 0x4B, 0x4C, 0x4D, 0x4E, 0x4F, 0x50, 0x51, 0x52, 0x53, 0x54, 0x55, 0x56, 0x57, 0x58, 0x59, 0x5A }; // A-Z
    public string[] CloseWindowActions => new[] { "Minimize to Tray", "Exit" };

    public MainViewModel(SettingsService settingsService, OverlayWindow overlayWindow, StartupService startupService)
    {
        _settingsService = settingsService;
        _overlayWindow = overlayWindow;
        _startupService = startupService;

        var settings = settingsService.Settings;
        _isOverlayVisible = settings.IsOverlayVisible;
        _isPositionUnlocked = settings.IsPositionUnlocked;
        _isOledBurnInProtectionEnabled = settings.IsOledBurnInProtectionEnabled;

        SelectedMonitor = settings.Monitor ?? new MonitorInfo();

        LoadMonitors();
        LoadAvailableProcesses();
    }

    public bool IsOverlayVisible
    {
        get => _isOverlayVisible;
        set
        {
            if (SetProperty(ref _isOverlayVisible, value))
            {
                _settingsService.Settings.IsOverlayVisible = value;
                if (value)
                    _overlayWindow.Show();
                else
                    _overlayWindow.Hide();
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
                _settingsService.Settings.IsPositionUnlocked = value;
            }
        }
    }

    public bool IsOledBurnInProtectionEnabled
    {
        get => _isOledBurnInProtectionEnabled;
        set
        {
            if (SetProperty(ref _isOledBurnInProtectionEnabled, value))
            {
                _settingsService.Settings.IsOledBurnInProtectionEnabled = value;
            }
        }
    }

    private void OnSettingsPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AppSettings.Monitor))
        {
            SelectedMonitor = _settingsService.Settings.Monitor;
        }
    }

    private void LoadMonitors()
    {
        Monitors.Clear();
        foreach (Screen screen in Screen.AllScreens)
        {
            Monitors.Add(MonitorInfo.FromScreen(screen));
        }
    }

    private void LoadAvailableProcesses()
    {
        AvailableProcesses.Clear();
        foreach (var process in System.Diagnostics.Process.GetProcesses())
        {
            try
            {
                if (!string.IsNullOrEmpty(process.MainWindowTitle) && process.MainWindowHandle != IntPtr.Zero)
                {
                    AvailableProcesses.Add(TargetProcessInfo.FromProcess(process));
                }
            }
            catch
            {
                // Skip processes we can't access
            }
        }
    }

    [RelayCommand]
    private void RefreshProcesses()
    {
        LoadAvailableProcesses();
    }

    [RelayCommand]
    private void ResetToDefaults()
    {
        _settingsService.ResetToDefaults();
        var settings = _settingsService.Settings;
        IsOverlayVisible = settings.IsOverlayVisible;
        IsPositionUnlocked = settings.IsPositionUnlocked;
        IsOledBurnInProtectionEnabled = settings.IsOledBurnInProtectionEnabled;
    }
}
