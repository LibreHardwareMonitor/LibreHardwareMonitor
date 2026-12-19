// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// The process priority choices for automatic startup.
/// </summary>
public enum StartupPriority
{
    /// <summary>
    /// A lower process scheduling priority.
    /// </summary>
    Low,

    /// <summary>
    /// The standard process scheduling priority.
    /// </summary>
    Normal,

    /// <summary>
    /// A higher process scheduling priority.
    /// </summary>
    High
}
