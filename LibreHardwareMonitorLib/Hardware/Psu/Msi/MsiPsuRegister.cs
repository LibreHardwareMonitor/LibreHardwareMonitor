// SPDX-License-Identifier: MPL-2.0
// Adapted from: https://github.com/Blacktempel/BlackSharp.Hardware/tree/master/BlackSharp.Hardware.PSU

namespace LibreHardwareMonitor.Hardware.Psu.Msi;

/// <summary>
/// Identifies the telemetry registers.
/// </summary>
internal enum MsiPsuRegister : byte
{
    /// <summary>
    /// Reports the AC input voltage.
    /// </summary>
    InputVoltage = 0x20,

    /// <summary>
    /// Reports the raw fan mode code.
    /// </summary>
    FanMode = 0x41,

    /// <summary>
    /// Reports the fan duty percentages and zero-fan mode state.
    /// </summary>
    FanStatus = 0x42,

    /// <summary>
    /// Reports the Safeguard status block for each connector.
    /// </summary>
    Safeguard = 0xC1,

    /// <summary>
    /// Reports the current-session operating time in seconds.
    /// </summary>
    SessionRuntime = 0xD0,

    /// <summary>
    /// Reports the accumulated operating time in seconds.
    /// </summary>
    TotalRuntime = 0xD1,

    /// <summary>
    /// Reports the variant-specific main telemetry payload.
    /// </summary>
    Telemetry = 0xE0,

    /// <summary>
    /// Reports the rail, connector-pin, power, temperature and fan protection flags.
    /// </summary>
    Protection = 0xE1
}
