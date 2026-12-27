// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Mvvm.Services;

/// <summary>
/// Opens the application's settings dialog.
/// </summary>
public interface ISettingsDialogService
{
    /// <summary>
    /// Opens the settings dialog.
    /// </summary>
    /// <returns>A task that completes when the dialog closes.</returns>
    Task ShowAsync();
}
