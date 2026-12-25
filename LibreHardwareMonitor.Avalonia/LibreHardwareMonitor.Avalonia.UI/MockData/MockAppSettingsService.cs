// SPDX-License-Identifier: MPL-2.0

using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Services;

namespace LibreHardwareMonitor.Avalonia.UI.MockData;

/// <summary>
/// Provides a settings service for the XAML designer.
/// </summary>
internal sealed class MockAppSettingsService : IAppSettingsService
{
    /// <summary>
    /// Completes a design settings submission immediately.
    /// </summary>
    /// <param name="updatedSettings">The submitted design settings.</param>
    /// <returns>A completed task.</returns>
    public Task ApplyAsync(AppSettings updatedSettings) => Task.CompletedTask;
}
