namespace Kestrel.Metrics;

using System.Diagnostics;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;
using Kestrel.Core.Interfaces;
using Kestrel.Interop;

/// <summary>
/// FPS metric provider using ETW to capture frame presentation events from DXGI/DxgKrnl.
/// Supports both automatic (foreground window) and manual (selected process) modes.
/// </summary>
public class FpsMetricProvider : IMetricProvider, IDisposable
{
    private const string SessionName = "Kestrel-ETW-Session";
    private static readonly Guid DxgiProviderGuid = new("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");
    private static readonly Guid DxgKrnlProviderGuid = new("802EC45A-1E99-4B83-9920-87C98277BA9D");

    // Microsoft-Windows-DXGI event IDs
    private const int DxgiPresentStartId = 42;
    private const int DxgiPresentMpoStartId = 55;

    // Microsoft-Windows-DxgKrnl event IDs (fallback for non-DXGI APIs like OpenGL/D3D9)
    private const int DxgKrnlBlitInfoId = 166;
    private const int DxgKrnlPresentInfoId = 184;

    private readonly object _lock = new();
    private readonly object _countsLock = new();
    private readonly Dictionary<int, long> _dxgiCounts = new();
    private readonly Dictionary<int, long> _dxgKrnlCounts = new();

    private TraceEventSession? _session;
    private Thread? _processingThread;
    private int? _targetPid;
    private bool _isEnabled;
    private bool _isStarted;
    private DateTime _lastUpdate = DateTime.MinValue;
    private double _fps;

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
    /// Start the ETW session and register for DXGI/DxgKrnl events.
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

                var session = new TraceEventSession(SessionName, null)
                {
                    StopOnDispose = true
                };

                session.EnableProvider(
                    DxgiProviderGuid,
                    TraceEventLevel.Informational,
                    0xFFFFFFFFFFFFFFFF
                );

                // Enable Base keyword (0x1) on DxgKrnl to keep kernel event volume low.
                session.EnableProvider(
                    DxgKrnlProviderGuid,
                    TraceEventLevel.Informational,
                    0x1
                );

                session.Source.Dynamic.All += OnDynamicEvent;

                _session = session;
                _isStarted = true;
                _lastUpdate = DateTime.UtcNow;

                _processingThread = new Thread(() => ProcessEvents(session))
                {
                    IsBackground = true,
                    Name = "Kestrel-ETW-Consumer"
                };
                _processingThread.Start();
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
        TraceEventSession? sessionToStop;
        Thread? threadToJoin;

        lock (_lock)
        {
            if (!_isStarted && _session == null)
                return;

            _isStarted = false;
            sessionToStop = _session;
            _session = null;
            threadToJoin = _processingThread;
            _processingThread = null;
        }

        try
        {
            sessionToStop?.Source?.StopProcessing();
            sessionToStop?.Stop(noThrow: true);
            sessionToStop?.Dispose();
            threadToJoin?.Join(TimeSpan.FromSeconds(1));
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Failed to stop FPS metric provider: {ex.Message}");
        }

        lock (_countsLock)
        {
            _dxgiCounts.Clear();
            _dxgKrnlCounts.Clear();
            _fps = 0;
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
    /// Compute and return the latest FPS value for the active target process.
    /// </summary>
    public double GetCurrentValue()
    {
        return UpdateFps();
    }

    private void ProcessEvents(TraceEventSession session)
    {
        try
        {
            session.Source.Process();
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"ETW event processing stopped: {ex.Message}");
        }
    }

    private void OnDynamicEvent(TraceEvent data)
    {
        if (!_isStarted || data.ProcessID <= 0)
            return;

        int eventId = (int)data.ID;

        if (data.ProviderGuid == DxgiProviderGuid)
        {
            if (eventId == DxgiPresentStartId || eventId == DxgiPresentMpoStartId)
            {
                lock (_countsLock)
                {
                    _dxgiCounts.TryGetValue(data.ProcessID, out long count);
                    _dxgiCounts[data.ProcessID] = count + 1;
                }
            }
        }
        else if (data.ProviderGuid == DxgKrnlProviderGuid)
        {
            if (eventId == DxgKrnlPresentInfoId || eventId == DxgKrnlBlitInfoId)
            {
                lock (_countsLock)
                {
                    _dxgKrnlCounts.TryGetValue(data.ProcessID, out long count);
                    _dxgKrnlCounts[data.ProcessID] = count + 1;
                }
            }
        }
    }

    private static void CleanupExistingSession()
    {
        try
        {
            using var existing = TraceEventSession.GetActiveSession(SessionName);
            existing?.Stop(noThrow: true);
        }
        catch
        {
            // Ignore cleanup errors
        }
    }

    private int ResolveTargetPid()
    {
        int? manualPid;
        lock (_lock)
        {
            manualPid = _targetPid;
        }

        if (manualPid.HasValue)
            return manualPid.Value;

        nint foregroundHwnd = Win32Native.GetForegroundWindow();
        if (foregroundHwnd != IntPtr.Zero &&
            Win32Native.GetWindowThreadProcessId(foregroundHwnd, out int pid) &&
            pid > 0)
        {
            return pid;
        }

        return 0;
    }

    /// <summary>
    /// Update FPS by counting Present events over the elapsed time.
    /// </summary>
    /// <returns>The current FPS value.</returns>
    public double UpdateFps()
    {
        int targetPid = ResolveTargetPid();
        var now = DateTime.UtcNow;

        lock (_countsLock)
        {
            if (_lastUpdate == DateTime.MinValue)
            {
                _lastUpdate = now;
                return _fps;
            }

            var elapsed = now - _lastUpdate;
            if (elapsed.TotalSeconds < 0.1)
                return _fps;

            long frames = 0;
            if (targetPid > 0)
            {
                if (_dxgiCounts.TryGetValue(targetPid, out long dxgiFrames) && dxgiFrames > 0)
                {
                    frames = dxgiFrames;
                }
                else if (_dxgKrnlCounts.TryGetValue(targetPid, out long dxgFrames))
                {
                    frames = dxgFrames;
                }
            }

            _dxgiCounts.Clear();
            _dxgKrnlCounts.Clear();

            _fps = frames / elapsed.TotalSeconds;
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
}
