namespace Kestrel;

using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Kestrel.Core.Interfaces;
using Kestrel.Core.Models;
using Kestrel.Interop;
using Kestrel.Metrics;
using Kestrel.Services;
using Kestrel.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Kestrel.Views;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private readonly IServiceProvider _serviceProvider;
    private readonly SettingsService _settingsService;
    private readonly TelemetryEngine _telemetryEngine;
    private readonly MainWindow _mainWindow;
    private readonly OverlayWindow _overlayWindow;
    private HotkeyService? _hotkeyService;

    public App()
    {
        var services = new ServiceCollection();

        // Register services
        services.AddSingleton<SettingsService>();
        services.AddSingleton<TelemetryEngine>();
        services.AddSingleton<StartupService>(sp =>
            new StartupService(System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName ?? string.Empty));
        services.AddSingleton<MainWindow>();
        services.AddSingleton<OverlayWindow>();

        // Register telemetry engine with dependency injection
        services.AddScoped<IMetricProvider, FpsMetricProvider>();

        // Register view models
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<OverlayViewModel>();

        // Register telemetry engine last to inject all services
        services.AddSingleton<TelemetryEngine>(sp =>
        {
            var engine = new TelemetryEngine();
            engine.Start();
            return engine;
        });

        _serviceProvider = services.BuildServiceProvider();

        _settingsService = _serviceProvider.GetRequiredService<SettingsService>();
        _telemetryEngine = _serviceProvider.GetRequiredService<TelemetryEngine>();
        _mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        _overlayWindow = _serviceProvider.GetRequiredService<OverlayWindow>();

        ShutdownMode = ShutdownMode.OnMainWindowClose;
        Dispatcher.UnhandledException += OnDispatcherUnhandledException;
        Exit += OnExit;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Register hotkey
        _hotkeyService = new HotkeyService(_mainWindow, _settingsService);
        _hotkeyService.HotkeyPressed += OnHotkeyPressed;
        _hotkeyService.Register();

        // Apply theme
        var theme = _settingsService.Settings.Theme;
        switch (theme)
        {
            case ApplicationTheme.Light:
                // Light theme handling
                break;
            case ApplicationTheme.System:
                // System theme handling
                break;
            default:
                // Dark theme (default)
                break;
        }

        // Show main window
        _mainWindow.Show();
    }

    private void OnHotkeyPressed()
    {
        // Toggle overlay visibility
        _overlayWindow.Visibility = _overlayWindow.Visibility == Visibility.Visible
            ? Visibility.Hidden
            : Visibility.Visible;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Trace.WriteLine($"Unhandled exception: {e.Exception.Message}");
        e.Handled = true;
    }

    private void OnExit(object? sender, ExitEventArgs e)
    {
        // Cleanup on exit
        _hotkeyService?.Dispose();
        _telemetryEngine.Stop();
        _telemetryEngine.Dispose();
        Trace.WriteLine("Application exiting");
    }
}
