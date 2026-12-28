// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;
using System.Threading.Channels;
using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.Hardware.Storage;
using LibreHardwareMonitor.KernelDriver;

namespace LibreHardwareMonitor.Avalonia.Monitoring.Services;

/// <summary>
/// Reads enabled hardware and publishes sensor tree snapshots.
/// </summary>
public sealed class SensorMonitor : IAsyncDisposable
{
    /// <summary>
    /// Holds the cancellation source for the polling task.
    /// </summary>
    private readonly CancellationTokenSource _cancellation = new();

    /// <summary>
    /// Synchronizes polling startup and shutdown with callers queuing changes.
    /// </summary>
    private readonly object _lifecycleLock = new();

    /// <summary>
    /// Holds the computer session used to query hardware.
    /// </summary>
    private readonly Computer _computer = new();

    /// <summary>
    /// Holds pending configuration changes for the polling task.
    /// </summary>
    private readonly Channel<SensorMonitorOptionsRequest> _optionsRequests =
        Channel.CreateUnbounded<SensorMonitorOptionsRequest>(new UnboundedChannelOptions
    {
        SingleReader = true
    });

    /// <summary>
    /// Holds the polling task once monitoring starts.
    /// </summary>
    private Task _worker;

    /// <summary>
    /// Holds the shared task for polling shutdown and cancellation source disposal.
    /// </summary>
    private Task _shutdown;

    /// <summary>
    /// Holds the initial or most recently applied configuration.
    /// </summary>
    private SensorMonitorOptions _options;

    /// <summary>
    /// Initializes the monitor with validated options.
    /// </summary>
    /// <param name="options">The initial configuration. Pass <see langword="null"/> to use defaults.</param>
    /// <exception cref="ArgumentOutOfRangeException">An interval or cycle count is nonpositive. This also applies to an unknown driver.</exception>
    /// <exception cref="PlatformNotSupportedException">The selected driver is PawnIO on a platform other than Windows.</exception>
    public SensorMonitor(SensorMonitorOptions options = null)
    {
        _options = options ?? new SensorMonitorOptions();
        ValidateOptions(_options);
    }

    /// <summary>
    /// Occurs when a fresh hardware tree is available.
    /// </summary>
    public event Action<SensorTreeSnapshot> SnapshotAvailable;

    /// <summary>
    /// Occurs with the error message when the polling task encounters an error.
    /// </summary>
    public event Action<string> ErrorOccurred;

    /// <summary>
    /// Starts hardware polling on a background task. Repeated calls and calls after disposal have no effect.
    /// </summary>
    public void Start()
    {
        lock (_lifecycleLock)
        {
            // Start the polling task at most once.
            if (_worker != null || _shutdown != null)
            {
                return;
            }

            CancellationToken cancellationToken = _cancellation.Token;
            _worker = Task.Run(() => RunAsync(cancellationToken));
        }
    }

    /// <summary>
    /// Queues a hardware driver change for the polling task.
    /// </summary>
    /// <param name="driverKind">The driver to use for subsequent hardware polling.</param>
    /// <returns>A task that completes when the switch is applied. The task faults if the switch fails.</returns>
    /// <exception cref="ObjectDisposedException">The monitor is disposed. The exception is reported by the returned task.</exception>
    /// <exception cref="InvalidOperationException">The monitor is not running or the switch fails. The exception is reported by the returned task.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The driver is unknown. The exception is reported by the returned task.</exception>
    /// <exception cref="PlatformNotSupportedException">The selected driver is PawnIO on a platform other than Windows. The exception is reported by the returned task.</exception>
    public Task SwitchHardwareDriverAsync(HardwareDriverKind driverKind)
    {
        return QueueOptionsChange(null, driverKind, false);
    }

    /// <summary>
    /// Queues a replacement configuration for the polling task.
    /// </summary>
    /// <param name="options">The replacement configuration.</param>
    /// <returns>A task that completes when the configuration is applied. The task faults if a requested change fails.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ObjectDisposedException">The monitor is disposed. The exception is reported by the returned task.</exception>
    /// <exception cref="InvalidOperationException">The monitor is not running or an operation fails. The exception is reported by the returned task.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An interval or cycle count is nonpositive. This also applies to an unknown driver. The exception is reported by the returned task.</exception>
    /// <exception cref="PlatformNotSupportedException">The selected driver is PawnIO on a platform other than Windows. The exception is reported by the returned task.</exception>
    public Task ApplyOptionsAsync(SensorMonitorOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return QueueOptionsChange(options, null, false);
    }

    /// <summary>
    /// Validates the replacement configuration and queues it for the polling task.
    /// </summary>
    /// <param name="options">The replacement configuration.</param>
    /// <returns>A task that returns <see langword="true"/> when the configuration is applied. It returns <see langword="false"/> if polling stopped before the request was processed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An interval or cycle count is nonpositive. This also applies to an unknown driver.</exception>
    /// <exception cref="PlatformNotSupportedException">The selected driver is PawnIO on a platform other than Windows.</exception>
    /// <exception cref="ObjectDisposedException">Disposal has started. The exception is reported by the returned task.</exception>
    /// <exception cref="OperationCanceledException">Disposal cancels the queued request. The exception is reported by the returned task.</exception>
    /// <exception cref="InvalidOperationException">Polling has not started or a requested operation failed. The exception is reported by the returned task.</exception>
    public Task<bool> TryApplyOptionsAsync(SensorMonitorOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ValidateOptions(options);

        return QueueOptionsChange(options, null, true);
    }

    /// <summary>
    /// Writes a configuration request to the polling channel.
    /// </summary>
    /// <param name="options">The replacement options for a full configuration change.</param>
    /// <param name="driverKind">The requested driver for a driver-only change.</param>
    /// <param name="allowStopped">Whether a stopped polling task can complete the request with <see langword="false"/>.</param>
    /// <returns>A task that reports the outcome of the request.</returns>
    private Task<bool> QueueOptionsChange(SensorMonitorOptions options, HardwareDriverKind? driverKind, bool allowStopped)
    {
        lock (_lifecycleLock)
        {
            if (_shutdown != null)
            {
                return Task.FromException<bool>(new ObjectDisposedException(nameof(SensorMonitor)));
            }

            if (_worker == null)
            {
                return Task.FromException<bool>(new InvalidOperationException("Hardware monitoring is not running."));
            }

            TaskCompletionSource<bool> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

            if (!_optionsRequests.Writer.TryWrite(new SensorMonitorOptionsRequest(options, driverKind, allowStopped, completion)))
            {
                return allowStopped
                    ? Task.FromResult(false)
                    : Task.FromException<bool>(new InvalidOperationException("Hardware monitoring is not running."));
            }

            return completion.Task;
        }
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        lock (_lifecycleLock)
        {
            if (_shutdown == null)
            {
                Task cancellation = _cancellation.CancelAsync();
                _optionsRequests.Writer.TryComplete();

                _shutdown = CompleteShutdownAsync(cancellation, _worker ?? Task.CompletedTask);
            }

            return new ValueTask(_shutdown);
        }
    }

    /// <summary>
    /// Awaits the cancellation callbacks and polling task.
    /// </summary>
    /// <param name="cancellation">The task that completes when the cancellation callbacks finish.</param>
    /// <param name="worker">The polling task, or a completed task if polling never started.</param>
    /// <returns>A task that completes after cancellation source disposal.</returns>
    private async Task CompleteShutdownAsync(Task cancellation, Task worker)
    {
        try
        {
            await Task.WhenAll(cancellation, worker).ConfigureAwait(false);
        }
        finally
        {
            _cancellation.Dispose();
        }
    }

    /// <summary>
    /// Opens the computer session and polls its hardware.
    /// </summary>
    /// <param name="cancellationToken">The token controlling the polling loop.</param>
    /// <returns>A task that completes when the polling loop exits and session cleanup finishes.</returns>
    private async Task RunAsync(CancellationToken cancellationToken)
    {
        Exception pollingError = null;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Configure the driver and hardware groups before opening the computer session.
            HardwareDriver.Kind = _options.HardwareDriver;
            SetHardwareOptions(_options);

            _computer.Open();

            // Process configuration requests, poll hardware and publish one snapshot per cycle.
            while (!cancellationToken.IsCancellationRequested)
            {
                // Apply queued options requests and complete each caller's task.
                while (_optionsRequests.Reader.TryRead(out SensorMonitorOptionsRequest request))
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        request.Completion.SetCanceled(cancellationToken);
                        break;
                    }

                    try
                    {
                        // Keep the other active options for a driver-only request.
                        SensorMonitorOptions options = request.DriverKind is { } driverKind
                            ? _options with { HardwareDriver = driverKind }
                            : request.Options;

                        ApplyOptions(options);
                        request.Completion.SetResult(true);
                    }
                    catch (Exception exception)
                    {
                        request.Completion.SetException(exception);

                        // End polling if the computer session is no longer open.
                        if (!_computer.IsOpen)
                            throw;
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();

                long pollStarted = Stopwatch.GetTimestamp();

                // Update each top-level device and its descendants.
                foreach (IHardware hardware in _computer.Hardware)
                {
                    UpdateHardware(hardware);
                }

                SnapshotAvailable?.Invoke(CreateSnapshot());

                // Subtract the time spent polling from the interval. Cancel the remaining wait when either task finishes.
                using CancellationTokenSource waitCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

                TimeSpan wait = TimeSpan.FromMilliseconds(_options.UpdateIntervalMilliseconds) - Stopwatch.GetElapsedTime(pollStarted);

                await Task.WhenAny(Task.Delay(wait > TimeSpan.Zero ? wait : TimeSpan.Zero, waitCancellation.Token),
                    _optionsRequests.Reader.WaitToReadAsync(waitCancellation.Token).AsTask());

                waitCancellation.Cancel();
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            pollingError = exception;
            ErrorOccurred?.Invoke(exception.Message);
        }
        finally
        {
            _optionsRequests.Writer.TryComplete();

            // Report the polling outcome to each request that was still queued.
            while (_optionsRequests.Reader.TryRead(out SensorMonitorOptionsRequest request))
            {
                if (pollingError == null || (request.AllowStopped && cancellationToken.IsCancellationRequested))
                {
                    request.Completion.SetCanceled(cancellationToken);
                }
                else if (request.AllowStopped)
                {
                    request.Completion.SetResult(false);
                }
                else
                {
                    request.Completion.SetException(pollingError);
                }
            }

            _computer.Close();
        }
    }

    /// <summary>
    /// Checks the polling intervals, cycle count, and driver selection.
    /// </summary>
    /// <param name="options">The options to validate.</param>
    /// <exception cref="ArgumentOutOfRangeException">An interval or cycle count is nonpositive.</exception>
    /// <exception cref="PlatformNotSupportedException">The selected driver is PawnIO on a platform other than Windows.</exception>
    private static void ValidateOptions(SensorMonitorOptions options)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.UpdateIntervalMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.HistorySeconds);
        ArgumentOutOfRangeException.ThrowIfZero(options.SmartUpdateCycleCount);

        if (options.HardwareDriver is not (HardwareDriverKind.Hawk or HardwareDriverKind.PawnIo))
            throw new ArgumentOutOfRangeException(nameof(options), "Unknown hardware driver.");

        if (options.HardwareDriver == HardwareDriverKind.PawnIo && !Software.OperatingSystem.IsWindows8OrGreater)
            throw new PlatformNotSupportedException("PawnIO requires Windows.");
    }

    /// <summary>
    /// Applies changed options to the hardware session. Attempts to restore the previous options on failure.
    /// </summary>
    /// <param name="options">The configuration to apply.</param>
    /// <exception cref="AggregateException">Applying hardware options fails and restoration also fails.</exception>
    private void ApplyOptions(SensorMonitorOptions options)
    {
        ValidateOptions(options);

        if (_options == options)
            return;

        // The library attempts to restore the previous driver if a switch fails.
        _computer.SwitchHardwareDriver(options.HardwareDriver);

        try
        {
            SetHardwareOptions(options);
        }
        catch (Exception applyError)
        {
            // Restore hardware flags and the previous driver after a hardware option fails.
            try
            {
                SetHardwareOptions(_options);
                _computer.SwitchHardwareDriver(_options.HardwareDriver);
            }
            catch (Exception restoreError)
            {
                try
                {
                    // Close the computer session if the previous options could not be restored.
                    _computer.Close();
                }
                catch (Exception closeError)
                {
                    throw new AggregateException("Hardware settings could not be applied or restored.", applyError, restoreError, closeError);
                }

                throw new AggregateException("Hardware settings could not be applied or restored.", applyError, restoreError);
            }

            throw;
        }

        _options = options;
    }

    /// <summary>
    /// Sets the storage backend options and enabled computer hardware groups.
    /// </summary>
    /// <param name="options">The hardware and storage configuration.</param>
    private void SetHardwareOptions(SensorMonitorOptions options)
    {
        // Apply the USB filter and S.M.A.R.T. interval to the storage backend.
        StorageDevice.ExcludeUsbDevices = options.ExcludeUsbDevices;
        StorageDevice.SmartUpdateCycleCount = options.SmartUpdateCycleCount;

        // Set the monitoring flag on each hardware group.
        _computer.IsMotherboardEnabled = options.EnableMotherboard;
        _computer.IsCpuEnabled = options.EnableCpu;
        _computer.IsMemoryEnabled = options.EnableMemory;
        _computer.IsGpuEnabled = options.EnableGpu;
        _computer.IsPowerMonitorEnabled = options.EnablePowerMonitor;
        _computer.IsControllerEnabled = options.EnableController;
        _computer.IsStorageEnabled = options.EnableStorage;
        _computer.IsNetworkEnabled = options.EnableNetwork;
        _computer.IsPsuEnabled = options.EnablePsu;
        _computer.IsBatteryEnabled = options.EnableBattery;
    }

    /// <summary>
    /// Refreshes a hardware device and all its child devices.
    /// </summary>
    /// <param name="hardware">The hardware device to refresh.</param>
    private void UpdateHardware(IHardware hardware)
    {
        // Pass the wake-up preference to storage devices.
        if (hardware is StorageDevice storage)
        {
            storage.ForceWakeup = _options.ForceDriveWakeup;
        }

        hardware.Update();

        // Update each child device recursively.
        foreach (IHardware subHardware in hardware.SubHardware)
        {
            UpdateHardware(subHardware);
        }
    }

    /// <summary>
    /// Captures the current hardware readings beneath a single computer node.
    /// </summary>
    /// <returns>The current sensor tree snapshot.</returns>
    private SensorTreeSnapshot CreateSnapshot()
    {
        List<SensorTreeNodeSnapshot> hardware = new();

        // Capture a snapshot tree for each top-level hardware device.
        foreach (IHardware item in _computer.Hardware)
        {
            hardware.Add(CreateHardwareNode(item));
        }

        SensorTreeNodeSnapshot computer = new("computer",
            Environment.MachineName,
            SensorTreeNodeKind.Computer,
            null,
            null,
            null,
            null,
            null,
            hardware);

        return new SensorTreeSnapshot(DateTime.Now, new[] { computer });
    }

    /// <summary>
    /// Creates a tree node for a hardware device, its sensors and child devices.
    /// </summary>
    /// <param name="hardware">The hardware device to capture.</param>
    /// <returns>The captured hardware tree node.</returns>
    private SensorTreeNodeSnapshot CreateHardwareNode(IHardware hardware)
    {
        List<SensorTreeNodeSnapshot> children = new();

        ISensor[] sensors = hardware.Sensors;
        TimeSpan historyWindow = TimeSpan.FromSeconds(_options.HistorySeconds);

        // Apply the history window to each sensor that records readings.
        foreach (ISensor sensor in sensors)
        {
            if (sensor.ValuesTimeWindow != TimeSpan.Zero && sensor.ValuesTimeWindow != historyWindow)
            {
                sensor.ValuesTimeWindow = historyWindow;
            }
        }

        // Build a category node for each measurement type among the included sensors.
        foreach (IGrouping<SensorType, ISensor> group in sensors
                     .Where(sensor => _options.ShowHiddenSensors || !sensor.IsDefaultHidden)
                     .OrderBy(sensor => sensor.SensorType)
                     .ThenBy(sensor => sensor.Index)
                     .GroupBy(sensor => sensor.SensorType))
        {
            List<SensorTreeNodeSnapshot> sensorNodes = new();

            // Capture the current, minimum, and maximum readings for each sensor in the category.
            foreach (ISensor sensor in group)
            {
                sensorNodes.Add(new SensorTreeNodeSnapshot(sensor.Identifier.ToString(),
                    sensor.Name,
                    SensorTreeNodeKind.Sensor,
                    null,
                    sensor.SensorType,
                    sensor.Value,
                    sensor.Min,
                    sensor.Max,
                    Array.Empty<SensorTreeNodeSnapshot>()));
            }

            children.Add(new SensorTreeNodeSnapshot(hardware.Identifier + "/" + group.Key,
                SensorCategoryName.GetName(group.Key),
                SensorTreeNodeKind.Category,
                null,
                group.Key,
                null,
                null,
                null,
                sensorNodes));
        }

        // Capture the snapshot tree of each child device.
        foreach (IHardware subHardware in hardware.SubHardware)
        {
            children.Add(CreateHardwareNode(subHardware));
        }

        return new SensorTreeNodeSnapshot(hardware.Identifier.ToString(),
            hardware.Name,
            SensorTreeNodeKind.Hardware,
            hardware.HardwareType,
            null,
            null,
            null,
            null,
            children);
    }
}
