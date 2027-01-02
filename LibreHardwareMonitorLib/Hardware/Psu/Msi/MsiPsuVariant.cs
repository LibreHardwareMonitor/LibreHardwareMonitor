// SPDX-License-Identifier: MPL-2.0
// Adapted from: https://github.com/Blacktempel/BlackSharp.Hardware/tree/master/BlackSharp.Hardware.PSU

namespace LibreHardwareMonitor.Hardware.Psu.Msi;

/// <summary>
/// Identifies the sensor packet layout used by an MSI power supply.
/// </summary>
internal enum MsiPsuVariant
{
    /// <summary>
    /// Uses the 40-byte layout with five individual 12 V rails.
    /// </summary>
    Standard,

    /// <summary>
    /// Uses the 20-byte Ai1600T layout with three output rails.
    /// </summary>
    Ai1600T,

    /// <summary>
    /// Uses the 44-byte TS layout with twelve connector pin currents.
    /// </summary>
    TS
}
