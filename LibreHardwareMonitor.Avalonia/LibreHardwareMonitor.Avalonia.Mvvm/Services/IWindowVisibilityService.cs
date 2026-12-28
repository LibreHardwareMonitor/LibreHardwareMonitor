// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Mvvm.Services;

/// <summary>
/// Controls the visibility of the main window.
/// </summary>
public interface IWindowVisibilityService
{
    /// <summary>
    /// Toggles the visibility of the main window.
    /// </summary>
    void ToggleWindowVisibility();
}
