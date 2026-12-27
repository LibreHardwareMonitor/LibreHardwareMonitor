// SPDX-License-Identifier: MPL-2.0

using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LibreHardwareMonitor.KernelDriver;

namespace LibreHardwareMonitor.Avalonia.Monitoring.Services;

/// <summary>
/// Holds a pending monitor configuration change.
/// </summary>
/// <param name="Options">The replacement options. This is <see langword="null"/> for a driver-only change.</param>
/// <param name="DriverKind">The requested driver for a driver-only change. This is <see langword="null"/> for full replacement.</param>
/// <param name="AllowStopped">Whether a stopped polling task can complete the request with <see langword="false"/>.</param>
/// <param name="Completion">The completion source. The result indicates whether the request was applied.</param>
internal sealed record SensorMonitorOptionsRequest(SensorMonitorOptions Options,
    HardwareDriverKind? DriverKind,
    bool AllowStopped,
    TaskCompletionSource<bool> Completion);
