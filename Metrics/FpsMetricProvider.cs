namespace Kestrel.Metrics;

using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Diagnostics.Tracing.Session;
using Microsoft.Diagnostics.Tracing;
using Kestrel.Core.Interfaces;

/// <summary>
/// FPS metric provider using ETW to capture frame presentation events from DXGI/DxgKrnl.
/// Supports both automatic (foreground window) and manual (selected process) modes.
/// </summary>
public class FpsMetricProvider : IMetricProvider, IDisposable
{
    private const string SessionName = "Kestrel-ETW-Session";
    private const string DxgiProviderName = "{CA11C036-0102-4A2D-A6AD-F03CFED5D3C9}";
    private const string DxgKrnlProviderName = "{802EC45A-1E99-4B83-9920-87C98277BA9D}";

    private readonly object _lock = new();

    private TraceEventSession? _session;
    private readonly ConcurrentDictionary<int, long> _presentCounts = new();
    private int? _targetPid = null;
    private bool _isEnabled = false;
    private bool _isStarted = false;
    private DateTime _lastUpdate = DateTime.MinValue;
    private double _fps = 0;

    /// <summary>
    /// Gets the unique ID for this metric provider.
    /// </summary>
    public string Id => "FpsMetricProvider";

    /// <summary>
    /// Gets the display name for this metric.
    /// </summary>
    public string DisplayName => "FPS";

    /// <summary>
    /// Gets the unit of measurement.
    /// </summary>
    public string Unit => "FPS";

    /// <summary>
    /// Gets or sets whether this provider is enabled.
    /// </summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            lock (_lock)
            {
                if (_isEnabled != value)
                {
                    _isEnabled = value;
                    if (_isEnabled)
                    {
                        Start();
                    }
                    else
                    {
                        Stop();
                    }
                }
            }
        }
    }

    /// <summary>
    /// Start the ETW session and register for DXGIX/DxgKrnl events.
    /// </summary>
    public void Start()
    {
        lock (_lock)
        {
            if (_isStarted)
                return;

            try
            {
                CleanupExistingSession();

                // Create a kernel session without specifying environment name
                _session = new TraceEventSession(SessionName, null);

                // Enable providers on the session's kernel source
                _session.EnableProvider(
                    DxgiProviderName,
                    TraceEventLevel.Informational,
                    0xFFFFFFFFFFFFFFFF
                );

                _session.EnableProvider(
                    DxgKrnlProviderName,
                    TraceEventLevel.Informational,
                    0xFFFFFFFFFFFFFFFF
                );

                _isStarted = true;
                _lastUpdate = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"Failed to start FPS metric provider: {ex.Message}");
                Stop();
            }
        }
    }

    /// <summary>
    /// Stop the ETW session and cleanup resources.
    /// </summary>
    public void Stop()
    {
        lock (_lock)
        {
            if (!_isStarted)
                return;

            try
            {
                _isStarted = false;
                _session?.Stop();
                _session?.Dispose();
                _session = null;
                _presentCounts.Clear();
                _fps = 0;
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"Failed to stop FPS metric provider: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Set the target process ID for FPS tracking.
    /// </summary>
    /// <param name="pid">Process ID, or null for auto-detection (foreground window).</param>
    public void SetTargetProcess(int? pid)
    {
        lock (_lock)
        {
            _targetPid = pid;
        }
    }

    /// <summary>
    /// Get the current FPS value.
    /// </summary>
    /// <returns>The current FPS value.</returns>
    public double GetCurrentValue()
    {
        lock (_lock)
        {
            return _fps;
        }
    }

    /// <summary>
    /// Cleanup any existing ETW session with the same name.
    /// </summary>
    private void CleanupExistingSession()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c tracert stop {SessionName}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            process?.WaitForExit();
        }
        catch
        {
            // Ignore cleanup errors
        }
    }

    /// <summary>
    /// Update FPS by counting Present events over the elapsed time.
    /// </summary>
    /// <returns>The current FPS value.</returns>
    public double UpdateFps()
    {
        lock (_lock)
        {
            var now = DateTime.UtcNow;
            var elapsed = now - _lastUpdate;

            if (elapsed.TotalSeconds < 0.1)
                return _fps;

            long totalPresents = 0;
            foreach (var kvp in _presentCounts)
            {
                totalPresents += kvp.Value;
            }

            _presentCounts.Clear();

            _fps = totalPresents / elapsed.TotalSeconds;
            _lastUpdate = now;

            return _fps;
        }
    }

    /// <summary>
    /// Dispose the provider and stop the ETW session.
    /// </summary>
    public void Dispose()
    {
        Stop();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Finalizer to ensure cleanup.
    /// </summary>
    ~FpsMetricProvider()
    {
        Dispose();
    }
}
