namespace Kestrel.Services;

using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Diagnostics;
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
    private Task? _pollingTask;
    private readonly ConcurrentDictionary<string, double> _currentValues = new();
    private bool _isRunning = false;
    private Dispatcher? _dispatcher;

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
        if (_isRunning)
            return;

        _isRunning = true;
        _dispatcher = Dispatcher.CurrentDispatcher;

        // Create a timer that fires every 1000ms (1 second)
        _timer = new PeriodicTimer(TimeSpan.FromMilliseconds(1000));

        // Start polling on a background thread
        _pollingTask = Task.Run(() => PollMetricsAsync(_timer!));
    }

    /// <summary>
    /// Stop the telemetry polling loop.
    /// </summary>
    public void Stop()
    {
        if (!_isRunning)
            return;

        _isRunning = false;

        _timer?.Dispose();
        _timer = null;

        _pollingTask?.Wait();
        _pollingTask = null;
    }

    /// <summary>
    /// Poll all enabled metric providers and update current values.
    /// </summary>
    private async Task PollMetricsAsync(PeriodicTimer timer)
    {
        try
        {
            while (await timer.WaitForNextTickAsync())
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

                // Update values on the UI thread
                _dispatcher?.Invoke(() =>
                {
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
            // Expected when timer is disposed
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
