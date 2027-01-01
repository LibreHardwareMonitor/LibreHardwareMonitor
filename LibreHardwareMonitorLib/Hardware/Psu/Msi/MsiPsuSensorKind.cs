// SPDX-License-Identifier: MPL-2.0
// Adapted from: https://github.com/Blacktempel/BlackSharp.Hardware/tree/master/BlackSharp.Hardware.PSU

namespace LibreHardwareMonitor.Hardware.Psu.Msi;

/// <summary>
/// Identifies a decoded MSI power-supply measurement or status field.
/// </summary>
internal enum MsiPsuSensorKind
{
    /// <summary>
    /// Fan speed in revolutions per minute.
    /// </summary>
    FanSpeed,

    /// <summary>
    /// Power-supply temperature in degrees Celsius.
    /// </summary>
    Temperature,

    /// <summary>
    /// Output-rail voltage in volts.
    /// </summary>
    RailVoltage,

    /// <summary>
    /// Output-rail current in amperes.
    /// </summary>
    RailCurrent,

    /// <summary>
    /// Output-rail power calculated from voltage and current, in watts.
    /// </summary>
    RailPower,

    /// <summary>
    /// Reported efficiency in percent.
    /// </summary>
    Efficiency,

    /// <summary>
    /// Total reported output power in watts.
    /// </summary>
    OutputPower,

    /// <summary>
    /// Input power calculated from output power and efficiency, in watts.
    /// </summary>
    EstimatedInputPower,

    /// <summary>
    /// Total operating time in seconds.
    /// </summary>
    TotalRuntime,

    /// <summary>
    /// AC input voltage in volts.
    /// </summary>
    InputVoltage,

    /// <summary>
    /// Individual 12V-2x6 connector pin current in amperes.
    /// </summary>
    PinCurrent,

    /// <summary>
    /// Current-session operating time in seconds.
    /// </summary>
    SessionRuntime,

    /// <summary>
    /// Actual fan duty in percent.
    /// </summary>
    FanDuty,

    /// <summary>
    /// Calculated fan duty in percent.
    /// </summary>
    FanCalculatedDuty,

    /// <summary>
    /// Requested fan duty in percent.
    /// </summary>
    FanRequestedDuty,

    /// <summary>
    /// Raw fan mode code.
    /// </summary>
    FanMode,

    /// <summary>
    /// Zero-fan mode state, represented as zero or one.
    /// </summary>
    ZeroFanMode,

    /// <summary>
    /// Output-rail overcurrent state, represented as zero or one.
    /// </summary>
    RailOvercurrent,

    /// <summary>
    /// Raw Safeguard status code for a 12V-2x6 connector.
    /// </summary>
    ConnectorStatus,

    /// <summary>
    /// Connector-pin overcurrent state, represented as zero or one.
    /// </summary>
    PinOvercurrent,

    /// <summary>
    /// Output-power protection state, represented as zero or one.
    /// </summary>
    OverPower,

    /// <summary>
    /// Temperature protection state, represented as zero or one.
    /// </summary>
    OverTemperature,

    /// <summary>
    /// Fan failure state, represented as zero or one.
    /// </summary>
    FanFailure
}
