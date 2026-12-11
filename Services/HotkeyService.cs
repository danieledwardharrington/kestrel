namespace Kestrel.Services;

using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Kestrel.Core.Models;
using Kestrel.Interop;

/// <summary>
/// Wraps Win32 RegisterHotKey/UnregisterHotKey via an HwndSource message hook.
/// Handles system-wide hotkey registration for toggling overlay visibility.
/// </summary>
public class HotkeyService : IDisposable
{
    private const int HotkeyId = 1;

    private readonly Window _ownerWindow;
    private readonly SettingsService _settingsService;
    private HwndSource? _hwndSource;
    private bool _isRegistered = false;

    /// <summary>
    /// Event triggered when the hotkey is pressed.
    /// </summary>
    public event Action? HotkeyPressed;

    /// <summary>
    /// Initialize the hotkey service.
    /// </summary>
    /// <param name="ownerWindow">The owner WPF window for the HwndSource.</param>
    /// <param name="settingsService">Settings service to read hotkey configuration.</param>
    public HotkeyService(Window ownerWindow, SettingsService settingsService)
    {
        _ownerWindow = ownerWindow ?? throw new ArgumentNullException(nameof(ownerWindow));
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
    }

    /// <summary>
    /// Register the hotkey with the system.
    /// </summary>
    public void Register()
    {
        if (_isRegistered)
            return;

        try
        {
            var settings = _settingsService.Settings;

            // Build modifiers mask
            uint modifiers = 0;
            if (settings.HotkeyModifiers.HasFlag(HotkeyModifier.Ctrl))
                modifiers |= Win32Native.MOD_CONTROL;
            if (settings.HotkeyModifiers.HasFlag(HotkeyModifier.Shift))
                modifiers |= Win32Native.MOD_SHIFT;
            if (settings.HotkeyModifiers.HasFlag(HotkeyModifier.Alt))
                modifiers |= Win32Native.MOD_ALT;
            if (settings.HotkeyModifiers.HasFlag(HotkeyModifier.Win))
                modifiers |= Win32Native.MOD_WIN;

            nint hwnd = new WindowInteropHelper(_ownerWindow).EnsureHandle();
            _hwndSource = HwndSource.FromHwnd(hwnd);
            if (_hwndSource == null)
            {
                Trace.WriteLine("Failed to obtain HwndSource for hotkey registration.");
                return;
            }

            _hwndSource.AddHook(HwndHook);

            if (!Win32Native.RegisterHotKey(hwnd, HotkeyId, modifiers, (uint)settings.HotkeyKey))
            {
                Trace.WriteLine($"Failed to register hotkey. Modifiers: {modifiers}, VK: {settings.HotkeyKey}");
                _hwndSource.RemoveHook(HwndHook);
                _hwndSource = null;
                return;
            }

            _isRegistered = true;
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Failed to register hotkey: {ex.Message}");
        }
    }

    /// <summary>
    /// Unregister the hotkey from the system.
    /// </summary>
    public void Unregister()
    {
        if (!_isRegistered)
            return;

        try
        {
            if (_hwndSource != null)
            {
                _hwndSource.RemoveHook(HwndHook);
                _hwndSource = null;
            }

            nint hwnd = new WindowInteropHelper(_ownerWindow).Handle;
            if (hwnd != IntPtr.Zero)
            {
                Win32Native.UnregisterHotKey(hwnd, HotkeyId);
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Failed to unregister hotkey: {ex.Message}");
        }

        _isRegistered = false;
    }

    /// <summary>
    /// Re-register the hotkey with updated settings.
    /// </summary>
    public void Reregister()
    {
        Unregister();
        Register();
    }

    /// <summary>
    /// Handle window messages including WM_HOTKEY.
    /// </summary>
    private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WM_HOTKEY = 0x0312;

        if (msg == WM_HOTKEY)
        {
            // Check if this is our hotkey
            if (wParam.ToInt32() == HotkeyId)
            {
                HotkeyPressed?.Invoke();
                handled = true;
            }
        }

        return IntPtr.Zero;
    }

    /// <summary>
    /// Dispose the service and unregister the hotkey.
    /// </summary>
    public void Dispose()
    {
        Unregister();
        GC.SuppressFinalize(this);
    }
}
