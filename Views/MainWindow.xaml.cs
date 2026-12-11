namespace Kestrel.Views;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Kestrel.Core.Models;
using Kestrel.Services;
using Kestrel.ViewModels;
using Wpf.Ui.Controls;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : FluentWindow
{
    private readonly MainViewModel _viewModel;
    private readonly SettingsService _settingsService;

    public bool AllowForceClose { get; set; }

    public MainWindow(MainViewModel viewModel, SettingsService settingsService)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        DataContext = _viewModel;

        InitializeComponent();
    }

    private void OnNumericTextBoxKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && sender is System.Windows.Controls.TextBox textBox)
        {
            textBox.GetBindingExpression(System.Windows.Controls.TextBox.TextProperty)?.UpdateSource();
        }
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!AllowForceClose && _settingsService.Settings.CloseWindowAction == CloseWindowAction.MinimizeToTray)
        {
            Hide();
            e.Cancel = true;
            return;
        }

        base.OnClosing(e);

        if (!e.Cancel)
        {
            Application.Current?.Shutdown();
        }
    }
}
