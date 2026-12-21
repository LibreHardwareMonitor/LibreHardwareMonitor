// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// Describes the status of the application's sign-in registration.
/// </summary>
/// <param name="IsEnabled">Whether the registration is enabled.</param>
/// <param name="Priority">The configured priority. Null indicates a disabled registration or an unknown priority.</param>
public readonly record struct StartupRegistration(bool IsEnabled, StartupPriority? Priority);
