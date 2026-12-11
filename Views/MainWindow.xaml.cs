namespace Kestrel.Views;

using System.Windows;
using System.Windows.Controls;
using Kestrel.Core.Models;
using Kestrel.ViewModels;
using Kestrel.Services;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly SettingsService _settingsService;

    public MainWindow(MainViewModel viewModel, SettingsService settingsService)
    {
        _viewModel = viewModel;
        _settingsService = settingsService;
        DataContext = _viewModel;

        InitializeComponent();
        InitializeThemeWatcher();
    }

    private void InitializeThemeWatcher()
    {
        // WPF-UI theme management is handled through the FluentWindow BackdropType
    }

    private void OnGeneralExpanded(object sender, RoutedEventArgs e)
    {
        // Handle expand event
    }

    private void OnPositionExpanded(object sender, RoutedEventArgs e)
    {
        // Handle expand event
    }

    private void OnAppearanceExpanded(object sender, RoutedEventArgs e)
    {
        // Handle expand event
    }

    private void OnOledExpanded(object sender, RoutedEventArgs e)
    {
        // Handle expand event
    }

    private void OnResetToDefaults(object sender, RoutedEventArgs e)
    {
        _settingsService.ResetToDefaults();
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        var closeAction = _settingsService.Settings.CloseWindowAction;

        if (closeAction == CloseWindowAction.MinimizeToTray)
        {
            Hide();
            e.Cancel = true;
        }

        base.OnClosing(e);
    }
}
