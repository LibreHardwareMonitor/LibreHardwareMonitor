// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// The settings categories.
/// </summary>
public enum SettingsCategory
{
    /// <summary>
    /// Contains application startup and window behavior settings.
    /// </summary>
    General,

    /// <summary>
    /// Contains the appearance and sensor list settings.
    /// </summary>
    Display,

    /// <summary>
    /// Contains polling and sensor history settings.
    /// </summary>
    Monitoring,

    /// <summary>
    /// Contains hardware monitoring and driver settings.
    /// </summary>
    Hardware,
}
