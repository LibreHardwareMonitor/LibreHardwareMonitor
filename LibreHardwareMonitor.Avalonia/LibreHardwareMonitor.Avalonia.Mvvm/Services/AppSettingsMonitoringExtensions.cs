// SPDX-License-Identifier: MPL-2.0

using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Services;

/// <summary>
/// Maps persisted application settings to the monitoring configuration.
/// </summary>
public static class AppSettingsMonitoringExtensions
{
    /// <summary>
    /// Copies the sensor polling and hardware preferences into monitoring options.
    /// </summary>
    /// <param name="settings">The application settings to read.</param>
    /// <returns>A new set of monitoring options with the copied settings.</returns>
    public static SensorMonitorOptions ToSensorMonitorOptions(this AppSettings settings)
    {
        return new SensorMonitorOptions
        {
            UpdateIntervalMilliseconds = settings.UpdateIntervalMilliseconds,
            HistorySeconds = settings.HistorySeconds,
            SmartUpdateCycleCount = settings.SmartUpdateCycleCount,

            HardwareDriver = settings.HardwareDriver,
            ShowHiddenSensors = settings.ShowHiddenSensors,

            EnableMotherboard = settings.EnableMotherboard,
            EnableCpu = settings.EnableCpu,
            EnableMemory = settings.EnableMemory,
            EnableGpu = settings.EnableGpu,
            EnablePowerMonitor = settings.EnablePowerMonitor,
            EnableController = settings.EnableController,
            EnableStorage = settings.EnableStorage,
            EnableNetwork = settings.EnableNetwork,
            EnablePsu = settings.EnablePsu,
            EnableBattery = settings.EnableBattery,

            ExcludeUsbDevices = settings.ExcludeUsbDevices,
            ForceDriveWakeup = settings.ForceDriveWakeup
        };
    }
}
