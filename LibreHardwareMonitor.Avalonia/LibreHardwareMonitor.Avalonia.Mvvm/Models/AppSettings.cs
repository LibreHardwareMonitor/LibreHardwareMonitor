// SPDX-License-Identifier: MPL-2.0

using LibreHardwareMonitor.Avalonia.Localization.Services;
using LibreHardwareMonitor.KernelDriver;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// Holds the application preferences and saved sensor tree expansion states.
/// </summary>
public sealed record AppSettings
{
    /// <summary>
    /// Gets the application culture name. The initial value is the supported system culture or English.
    /// </summary>
    public string Language { get; init; } = AppCulture.GetSystemDefaultName();

    /// <summary>
    /// Gets the application's theme preference.
    /// </summary>
    public AppTheme Theme { get; init; }

    /// <summary>
    /// Gets the configured font family name. An empty value represents an unset family.
    /// </summary>
    public string FontFamily { get; init; } = string.Empty;

    /// <summary>
    /// Gets the configured font size in device-independent units.
    /// </summary>
    public double FontSize { get; init; } = 12;

    /// <summary>
    /// Gets the preferred temperature unit.
    /// </summary>
    public TemperatureUnit TemperatureUnit { get; init; } = TemperatureUnit.Celsius;

    /// <summary>
    /// Gets whether the sensor list includes hidden sensors.
    /// </summary>
    public bool ShowHiddenSensors { get; init; }

    /// <summary>
    /// Gets whether the sensor list shows the current value column.
    /// </summary>
    public bool ShowValueColumn { get; init; } = true;

    /// <summary>
    /// Gets whether the sensor list shows the minimum value column.
    /// </summary>
    public bool ShowMinColumn { get; init; } = true;

    /// <summary>
    /// Gets whether the sensor list shows the maximum value column.
    /// </summary>
    public bool ShowMaxColumn { get; init; } = true;

    /// <summary>
    /// Gets the time between sensor polling cycles in milliseconds.
    /// </summary>
    public int UpdateIntervalMilliseconds { get; init; } = 1000;

    /// <summary>
    /// Gets the retention period for sensor readings in seconds.
    /// </summary>
    public int HistorySeconds { get; init; } = 60 * 60 * 24; // 24 hours

    /// <summary>
    /// Gets the number of polling cycles between storage S.M.A.R.T. updates.
    /// </summary>
    public uint SmartUpdateCycleCount { get; init; } = 10;

    /// <summary>
    /// Gets the configured hardware driver.
    /// </summary>
    public HardwareDriverKind HardwareDriver { get; init; } = HardwareDriverKind.Hawk;

    /// <summary>
    /// Gets whether motherboard monitoring is enabled.
    /// </summary>
    public bool EnableMotherboard { get; init; } = true;

    /// <summary>
    /// Gets whether processor monitoring is enabled.
    /// </summary>
    public bool EnableCpu { get; init; } = true;

    /// <summary>
    /// Gets whether memory monitoring is enabled.
    /// </summary>
    public bool EnableMemory { get; init; } = true;

    /// <summary>
    /// Gets whether graphics adapter monitoring is enabled.
    /// </summary>
    public bool EnableGpu { get; init; } = true;

    /// <summary>
    /// Gets whether power meter monitoring is enabled.
    /// </summary>
    public bool EnablePowerMonitor { get; init; } = true;

    /// <summary>
    /// Gets whether fan controller monitoring is enabled.
    /// </summary>
    public bool EnableController { get; init; } = true;

    /// <summary>
    /// Gets whether storage device monitoring is enabled.
    /// </summary>
    public bool EnableStorage { get; init; } = true;

    /// <summary>
    /// Gets whether network adapter monitoring is enabled.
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
    /// Gets whether USB devices are excluded from storage monitoring.
    /// </summary>
    public bool ExcludeUsbDevices { get; init; }

    /// <summary>
    /// Gets whether storage monitoring may wake sleeping drives.
    /// </summary>
    public bool ForceDriveWakeup { get; init; }

    /// <summary>
    /// Gets the preference for starting with the main window minimized.
    /// </summary>
    public bool StartMinimized { get; init; }

    /// <summary>
    /// Gets the preference for minimizing the main window on a user-initiated close request.
    /// </summary>
    public bool MinimizeOnClose { get; init; }

    /// <summary>
    /// Gets the preference for launching the application at sign-in.
    /// </summary>
    public bool StartAtLogin { get; init; }

    /// <summary>
    /// Gets the process priority requested for an automatic start at sign-in.
    /// </summary>
    public StartupPriority StartupPriority { get; init; } = StartupPriority.Normal;

    /// <summary>
    /// Gets the stored expansion states by sensor tree node ID.
    /// </summary>
    public Dictionary<string, bool> ExpandedNodes { get; init; } = new(StringComparer.Ordinal);
}
