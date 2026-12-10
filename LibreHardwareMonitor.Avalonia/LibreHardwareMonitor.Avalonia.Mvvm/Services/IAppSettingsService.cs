// SPDX-License-Identifier: MPL-2.0

using LibreHardwareMonitor.Avalonia.Mvvm.Models;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Services;

/// <summary>
/// Applies a confirmed settings draft to the running application.
/// </summary>
public interface IAppSettingsService
{
    /// <summary>
    /// Submits the confirmed settings for application.
    /// </summary>
    /// <param name="updatedSettings">The settings selected by the user.</param>
    /// <returns>A task that completes when the settings have been applied.</returns>
    Task ApplyAsync(AppSettings updatedSettings);
}
