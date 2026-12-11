namespace Kestrel.Views;

using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Kestrel.Interop;
using Kestrel.ViewModels;

/// <summary>
/// Interaction logic for OverlayWindow.xaml
/// </summary>
public partial class OverlayWindow : Window
{
    private readonly OverlayViewModel _viewModel;
    private bool _isDragging = false;
    private Point _dragStartPoint;
    private Point _windowStartPos;

    public OverlayWindow(OverlayViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;

        InitializeComponent();
        InitializeWindowStyles();
        InitializeDragHandling();
        InitializeHotkeyHandling();
    }

    private void InitializeWindowStyles()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        
        // Apply initial window styles
        ApplyWindowStyles(hwnd);

        // Hook into window messages
        HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
    }

    private void ApplyWindowStyles(nint hwnd)
    {
        var extendedStyle = Win32Native.GetWindowLong(hwnd, Win32Native.GWL_EXSTYLE);

        if (_viewModel.IsPositionUnlocked)
        {
            // Unlock mode: remove WS_EX_TRANSPARENT, keep WS_EX_TOPMOST
            extendedStyle &= ~Win32Native.WS_EX_TRANSPARENT;
            extendedStyle |= Win32Native.WS_EX_TOPMOST;
            UnlockBorder.Visibility = Visibility.Visible;
            Focus();
        }
        else
        {
            // Locked mode: add WS_EX_TRANSPARENT for click-through
            extendedStyle |= Win32Native.WS_EX_TRANSPARENT;
            extendedStyle |= Win32Native.WS_EX_TOOLWINDOW;
            extendedStyle |= Win32Native.WS_EX_TOPMOST;
            UnlockBorder.Visibility = Visibility.Hidden;
        }

        Win32Native.SetWindowLong(hwnd, Win32Native.GWL_EXSTYLE, extendedStyle);
    }

    private void InitializeDragHandling()
    {
        MouseLeftButtonDown += OnMouseLeftButtonDown;
        MouseLeftButtonUp += OnMouseLeftButtonUp;
        MouseMove += OnMouseMove;
    }

    private void InitializeHotkeyHandling()
    {
        // Escape key to exit drag mode
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_viewModel.IsPositionUnlocked)
        {
            _isDragging = true;
            _dragStartPoint = e.GetPosition(this);
            _windowStartPos = new Point(Left, Top);
            CaptureMouse();
        }
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_isDragging)
        {
            _isDragging = false;
            ReleaseMouseCapture();
        }
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_isDragging)
        {
            Point currentPos = e.GetPosition(this);
            Left = _windowStartPos.X + (currentPos.X - _dragStartPoint.X);
            Top = _windowStartPos.Y + (currentPos.Y - _dragStartPoint.Y);
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _viewModel.IsPositionUnlocked)
        {
            ExitDragMode();
        }
    }

    private void ExitDragMode()
    {
        _viewModel.IsPositionUnlocked = false;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WM_ACTIVATE = 0x0006;
        const int WM_ACTIVATEAPP = 0x001C;

        if (msg == WM_ACTIVATE || msg == WM_ACTIVATEAPP)
        {
            if (!_viewModel.IsPositionUnlocked)
            {
                // Re-apply transparent styles when window is activated
                ApplyWindowStyles(hwnd);
            }
        }

        return IntPtr.Zero;
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(hwnd)?.RemoveHook(WndProc);
    }
}
