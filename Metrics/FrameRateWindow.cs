namespace Kestrel.Metrics;

using System.Diagnostics;

/// <summary>
/// Sliding-window frame rate estimator modeled on Intel PresentMon's FPS algorithm,
/// which Steam-style counters approximate: frame timestamps are kept in a QPC-based
/// window (~1000 ms), and the reported rate is 1000 / average inter-frame time.
/// Not thread-safe; callers must synchronize access.
/// </summary>
public sealed class FrameRateWindow
{
    private const double WindowMilliseconds = 1000.0;

    private readonly long _windowTicks;
    private readonly Queue<long> _frameTimestamps = new();

    public FrameRateWindow()
    {
        _windowTicks = (long)(Stopwatch.Frequency * WindowMilliseconds / 1000.0);
    }

    /// <summary>
    /// Gets whether at least one frame has been recorded since the last reset.
    /// </summary>
    public bool HasFrames => _frameTimestamps.Count > 0;

    /// <summary>
    /// Record a frame presentation timestamp.
    /// </summary>
    /// <param name="timestamp">QPC timestamp of the present.</param>
    public void AddFrame(long timestamp)
    {
        _frameTimestamps.Enqueue(timestamp);
    }

    /// <summary>
    /// Compute the FPS for frames presented in the window ending at <paramref name="now"/>.
    /// Samples older than the ~1 s window are dropped, mirroring PresentMon's dynamic query window.
    /// The average inter-frame time is derived from the same pruned timestamp set so the reported
    /// rate reflects exactly the frames inside the window.
    /// </summary>
    /// <param name="now">Current QPC timestamp.</param>
    /// <returns>The average FPS over in-window frames, or null if no complete frame interval exists.</returns>
    public double? ComputeFps(long now)
    {
        long oldest = now - _windowTicks;
        while (_frameTimestamps.Count > 0 && _frameTimestamps.Peek() < oldest)
        {
            _frameTimestamps.Dequeue();
        }

        if (_frameTimestamps.Count < 2)
            return null;

        // Sum the inter-frame deltas of consecutive in-window timestamps.
        double totalSpanMs = 0;
        long previous = _frameTimestamps.Peek();
        foreach (long timestamp in _frameTimestamps)
        {
            if (timestamp > previous)
                totalSpanMs += (timestamp - previous) * 1000.0 / Stopwatch.Frequency;
            previous = timestamp;
        }

        int intervals = _frameTimestamps.Count - 1;
        double averageFrameTimeMs = totalSpanMs / intervals;

        return averageFrameTimeMs > 0 ? 1000.0 / averageFrameTimeMs : null;
    }

    /// <summary>
    /// Clear accumulated frame samples and timestamps.
    /// </summary>
    public void Reset()
    {
        _frameTimestamps.Clear();
    }
}