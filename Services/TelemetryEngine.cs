namespace Kestrel.Services;

using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Kestrel.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// High-precision telemetry engine that polls enabled metric providers every 1000ms.
/// Marshals lightweight value updates to the UI thread with minimal allocations.
/// </summary>
public class TelemetryEngine : INotifyPropertyChanged, IDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly object _lock = new();

    private PeriodicTimer? _timer;
    private CancellationTokenSource? _cts;
    private Task? _pollingTask;
    private readonly ConcurrentDictionary<string, double> _currentValues = new();
    private bool _isRunning;
    private Dispatcher? _dispatcher;

    public TelemetryEngine(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
    }

    /// <summary>
    /// Event triggered when a metric value changes.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets the current value of a metric by provider ID.
    /// </summary>
    /// <param name="providerId">The provider ID.</param>
    /// <param name="value">The current value, or 0 if not found.</param>
    /// <returns>True if the value was found; otherwise false.</returns>
    public bool TryGetCurrentValue(string providerId, out double value)
    {
        return _currentValues.TryGetValue(providerId, out value);
    }

    /// <summary>
    /// Gets the current value of a metric by provider ID.
    /// </summary>
    /// <param name="providerId">The provider ID.</param>
    /// <returns>The current value, or 0 if not found.</returns>
    public double GetCurrentValue(string providerId)
    {
        return _currentValues.TryGetValue(providerId, out double value) ? value : 0;
    }

    /// <summary>
    /// Start the telemetry polling loop.
    /// </summary>
    public void Start()
    {
        lock (_lock)
        {
            if (_isRunning)
                return;

            _isRunning = true;
            _dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
            _cts = new CancellationTokenSource();
            _timer = new PeriodicTimer(TimeSpan.FromMilliseconds(1000));
            _pollingTask = Task.Run(() => PollMetricsAsync(_timer, _cts.Token));
        }
    }

    /// <summary>
    /// Stop the telemetry polling loop.
    /// </summary>
    public void Stop()
    {
        Task? taskToWait;
        PeriodicTimer? timerToDispose;
        CancellationTokenSource? ctsToCancel;

        lock (_lock)
        {
            if (!_isRunning)
                return;

            _isRunning = false;
            ctsToCancel = _cts;
            _cts = null;
            timerToDispose = _timer;
            _timer = null;
            taskToWait = _pollingTask;
            _pollingTask = null;
        }

        try
        {
            ctsToCancel?.Cancel();
            timerToDispose?.Dispose();
            taskToWait?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Error stopping telemetry engine: {ex.Message}");
        }
        finally
        {
            ctsToCancel?.Dispose();
        }
    }

    /// <summary>
    /// Poll all enabled metric providers and update current values.
    /// </summary>
    private async Task PollMetricsAsync(PeriodicTimer timer, CancellationToken cancellationToken)
    {
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                var valuesToUpdate = new Dictionary<string, double>();

                using var scope = _scopeFactory.CreateScope();
                var metricProviders = scope.ServiceProvider.GetServices<IMetricProvider>();

                foreach (var provider in metricProviders)
                {
                    if (provider.IsEnabled)
                    {
                        try
                        {
                            double value = provider.GetCurrentValue();
                            valuesToUpdate[provider.Id] = value;
                        }
                        catch (Exception ex)
                        {
                            Trace.WriteLine($"Error getting value from {provider.Id}: {ex.Message}");
                        }
                    }
                }

                if (cancellationToken.IsCancellationRequested)
                    break;

                // Use BeginInvoke to prevent shutdown deadlocks with the UI thread.
                _dispatcher?.BeginInvoke(() =>
                {
                    if (cancellationToken.IsCancellationRequested)
                        return;

                    foreach (var kvp in valuesToUpdate)
                    {
                        _currentValues[kvp.Key] = kvp.Value;
                        OnPropertyChanged(kvp.Key);
                    }
                });
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when timer is cancelled or disposed
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Telemetry engine error: {ex.Message}");
        }
    }

    /// <summary>
    /// Notify listeners of property changes.
    /// </summary>
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// Dispose the engine and stop polling.
    /// </summary>
    public void Dispose()
    {
        Stop();
        _currentValues.Clear();
        GC.SuppressFinalize(this);
    }
}
