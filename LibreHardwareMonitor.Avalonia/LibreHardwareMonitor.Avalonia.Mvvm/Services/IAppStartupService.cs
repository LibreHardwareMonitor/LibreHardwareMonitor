// SPDX-License-Identifier: MPL-2.0

using LibreHardwareMonitor.Avalonia.Mvvm.Models;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Services;

/// <summary>
/// Manages the desktop application's sign-in registration for the current user.
/// </summary>
public interface IAppStartupService
{
    /// <summary>
    /// Gets whether the operating system supports desktop sign-in registration.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// Reads the application's sign-in registration.
    /// </summary>
    /// <returns>The enabled state and the priority configured in the registration, if known.</returns>
    StartupRegistration GetRegistration();

    /// <summary>
    /// Registers the current application executable for sign-in or removes the registration.
    /// </summary>
    /// <param name="enabled">Whether to register the application.</param>
    /// <param name="priority">The process priority to configure when registering the application.</param>
    /// <exception cref="ArgumentOutOfRangeException">The registration is being enabled with an undefined priority.</exception>
    /// <exception cref="PlatformNotSupportedException">The operating system does not support desktop sign-in registration.</exception>
    void SetEnabled(bool enabled, StartupPriority priority);

    /// <summary>
    /// Updates the priority of the current application's active sign-in registration.
    /// </summary>
    /// <param name="priority">The process priority to configure.</param>
    /// <exception cref="InvalidOperationException">The current application has no active sign-in registration.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The configured priority is undefined.</exception>
    /// <exception cref="PlatformNotSupportedException">The operating system does not support desktop sign-in registration.</exception>
    void UpdatePriority(StartupPriority priority);
}
