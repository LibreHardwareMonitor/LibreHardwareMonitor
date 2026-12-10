// SPDX-License-Identifier: MPL-2.0

using LibreHardwareMonitor.KernelDriver;

namespace LibreHardwareMonitor.Avalonia.Monitoring.Models;

/// <summary>
/// Describes the configuration applied by the sensor polling task.
/// </summary>
public sealed record SensorMonitorOptions
{
    /// <summary>
    /// Gets the target interval between polls in milliseconds.
    /// </summary>
    public int UpdateIntervalMilliseconds { get; init; } = 1000;

    /// <summary>
    /// Gets the retention window for sensors that record readings in seconds.
    /// </summary>
    public int HistorySeconds { get; init; } = 60 * 60 * 24; // 24 hours

    /// <summary>
    /// Gets the number of storage update cycles between S.M.A.R.T. refreshes.
    /// </summary>
    public uint SmartUpdateCycleCount { get; init; } = 10;

    /// <summary>
    /// Gets the selected kernel driver.
    /// </summary>
    public HardwareDriverKind HardwareDriver { get; init; } = HardwareDriverKind.Hawk;

    /// <summary>
    /// Gets whether snapshots include sensors hidden by default.
    /// </summary>
    public bool ShowHiddenSensors { get; init; }

    /// <summary>
    /// Gets whether motherboard monitoring is enabled.
    /// </summary>
    public bool EnableMotherboard { get; init; } = true;

    /// <summary>
    /// Gets whether CPU monitoring is enabled.
    /// </summary>
    public bool EnableCpu { get; init; } = true;

    /// <summary>
    /// Gets whether memory monitoring is enabled.
    /// </summary>
    public bool EnableMemory { get; init; } = true;

    /// <summary>
    /// Gets whether GPU monitoring is enabled.
    /// </summary>
    public bool EnableGpu { get; init; } = true;

    /// <summary>
    /// Gets whether power monitor devices are enabled.
    /// </summary>
    public bool EnablePowerMonitor { get; init; } = true;

    /// <summary>
    /// Gets whether controller monitoring is enabled.
    /// </summary>
    public bool EnableController { get; init; } = true;

    /// <summary>
    /// Gets whether storage monitoring is enabled.
    /// </summary>
    public bool EnableStorage { get; init; } = true;

    /// <summary>
    /// Gets whether network monitoring is enabled.
    /// </summary>
    public bool EnableNetwork { get; init; } = true;

    /// <summary>
    /// Gets whether power supply monitoring is enabled.
    /// </summary>
    public bool EnablePsu { get; init; } = true;

    /// <summary>
    /// Gets whether battery monitoring is enabled.
    /// </summary>
    public bool EnableBattery { get; init; } = true;

    /// <summary>
    /// Gets whether the storage backend excludes USB devices.
    /// </summary>
    public bool ExcludeUsbDevices { get; init; }

    /// <summary>
    /// Gets whether storage updates attempt to wake sleeping drives.
    /// </summary>
    public bool ForceDriveWakeup { get; init; }
}
