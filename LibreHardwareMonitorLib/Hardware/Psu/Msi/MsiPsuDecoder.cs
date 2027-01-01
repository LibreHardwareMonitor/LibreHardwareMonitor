// SPDX-License-Identifier: MPL-2.0
// Adapted from: https://github.com/Blacktempel/BlackSharp.Hardware/tree/master/BlackSharp.Hardware.PSU

using System;
using System.Collections.Generic;

namespace LibreHardwareMonitor.Hardware.Psu.Msi;

/// <summary>
/// Decodes MSI PSU telemetry.
/// </summary>
internal static class MsiPsuDecoder
{
    /// <summary>
    /// Number of bytes in the original MSI telemetry payload.
    /// </summary>
    private const int StandardPayloadLength = 40;

    /// <summary>
    /// Number of bytes in the Ai1600T telemetry payload.
    /// </summary>
    private const int Ai1600TPayloadLength = 20;

    /// <summary>
    /// Number of bytes in the TS telemetry payload.
    /// </summary>
    private const int TSPayloadLength = 44;

    /// <summary>
    /// Number of bytes in one encoded voltage or current.
    /// </summary>
    private const int WordLength = 2;

    /// <summary>
    /// Number of bytes in one voltage-current pair.
    /// </summary>
    private const int RailPairLength = 4;

    /// <summary>
    /// Number of individual 12 V rails in the original packet layout.
    /// </summary>
    private const int Individual12VRailCount = 5;

    /// <summary>
    /// Number of common output rails: 12 V, 5 V and 3.3 V.
    /// </summary>
    private const int CommonRailCount = 3;

    /// <summary>
    /// Number of current channels across the two 12V-2x6 connectors.
    /// </summary>
    private const int ConnectorPinCount = 12;

    /// <summary>
    /// Index of the combined 12 V output rail.
    /// </summary>
    internal const int Total12VRailIndex = 5;

    /// <summary>
    /// Index of the 5 V output rail.
    /// </summary>
    internal const int Rail5VIndex = 6;

    /// <summary>
    /// Index of the 3.3 V output rail.
    /// </summary>
    internal const int Rail3V3Index = 7;

    /// <summary>
    /// Offset of output power in the original packet layout.
    /// </summary>
    private const int StandardPowerOffset = 32;

    /// <summary>
    /// Offset of output power in the Ai1600T packet layout.
    /// </summary>
    private const int Ai1600TPowerOffset = 12;

    /// <summary>
    /// Offset of output power in the TS packet layout.
    /// </summary>
    private const int TSPowerOffset = 30;

    /// <summary>
    /// Offset of the first connector pin current in the TS payload.
    /// </summary>
    private const int TSPinCurrentOffset = 6;

    /// <summary>
    /// Offset of the first common rail voltage in the TS payload.
    /// </summary>
    private const int TSRailVoltageOffset = 38;

    /// <summary>
    /// Number of bytes in a runtime counter.
    /// </summary>
    private const int RuntimePayloadLength = 4;

    /// <summary>
    /// Number of bytes in the TS fan duty and zero-fan response.
    /// </summary>
    private const int FanStatusPayloadLength = 4;

    /// <summary>
    /// Number of bytes in one connector's Safeguard block.
    /// </summary>
    private const int SafeguardConnectorBlockLength = 21;

    /// <summary>
    /// Number of bytes in the two-connector Safeguard response.
    /// </summary>
    private const int SafeguardPayloadLength = 42;

    /// <summary>
    /// Number of bytes in the protection flag response.
    /// </summary>
    private const int ProtectionPayloadLength = 18;

    /// <summary>
    /// Offset of the first connector-pin overcurrent flag.
    /// </summary>
    private const int PinProtectionOffset = 3;

    /// <summary>
    /// Offset of the output-power protection flag.
    /// </summary>
    private const int OverPowerProtectionOffset = 15;

    /// <summary>
    /// Offset of the temperature protection flag.
    /// </summary>
    private const int OverTemperatureProtectionOffset = 16;

    /// <summary>
    /// Offset of the fan-failure flag.
    /// </summary>
    private const int FanFailureProtectionOffset = 17;

    /// <summary>
    /// Largest valid duty percentage or efficiency percentage.
    /// </summary>
    private const int MaximumPercent = 100;

    /// <summary>
    /// Decodes a complete main telemetry payload into measurement keys.
    /// </summary>
    /// <param name="variant">The packet layout to decode.</param>
    /// <param name="payload">The bytes following the echoed command pair, or null.</param>
    /// <param name="readings">The destination for decoded measurements. Existing unrelated keys are retained.</param>
    /// <returns>Whether the payload contains every field required by the selected layout.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="readings"/> is null.</exception>
    internal static bool TryDecodeTelemetry(MsiPsuVariant variant, byte[] payload, IDictionary<MsiPsuSensorKey, float> readings)
    {
        if (readings == null)
        {
            throw new ArgumentNullException(nameof(readings));
        }

        int requiredLength = variant switch
        {
            MsiPsuVariant.Standard => StandardPayloadLength,
            MsiPsuVariant.Ai1600T => Ai1600TPayloadLength,
            MsiPsuVariant.TS => TSPayloadLength,
            _ => 0
        };

        if (requiredLength == 0 || payload == null || payload.Length < requiredLength)
        {
            return false;
        }

        switch (variant)
        {
            case MsiPsuVariant.Standard:
                DecodeStandard(payload, readings);
                break;
            case MsiPsuVariant.Ai1600T:
                DecodeAi1600T(payload, readings);
                break;
            case MsiPsuVariant.TS:
                DecodeTS(payload, readings);
                break;
        }

        return true;
    }

    /// <summary>
    /// Decodes an input-voltage, runtime, fan-status or protection register response.
    /// </summary>
    /// <param name="register">The telemetry register.</param>
    /// <param name="payload">The bytes following the echoed command pair, or null.</param>
    /// <param name="readings">The destination for decoded measurements. Existing unrelated keys are retained.</param>
    /// <returns>Whether at least one valid measurement was decoded.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="readings"/> is null.</exception>
    internal static bool TryDecodeRegister(MsiPsuRegister register, byte[] payload, IDictionary<MsiPsuSensorKey, float> readings)
    {
        if (readings == null)
        {
            throw new ArgumentNullException(nameof(readings));
        }

        int requiredLength = register switch
        {
            MsiPsuRegister.InputVoltage => WordLength,
            MsiPsuRegister.TotalRuntime => RuntimePayloadLength,
            MsiPsuRegister.SessionRuntime => RuntimePayloadLength,
            MsiPsuRegister.FanStatus => FanStatusPayloadLength,
            MsiPsuRegister.FanMode => 1,
            MsiPsuRegister.Safeguard => SafeguardPayloadLength,
            MsiPsuRegister.Protection => ProtectionPayloadLength,
            _ => 0
        };

        if (requiredLength == 0 || payload == null || payload.Length < requiredLength)
        {
            return false;
        }

        switch (register)
        {
            case MsiPsuRegister.InputVoltage:
                Set(readings, MsiPsuSensorKind.InputVoltage, ReadLinear11(payload, 0));
                break;
            case MsiPsuRegister.TotalRuntime:
                Set(readings, MsiPsuSensorKind.TotalRuntime, ReadUInt32(payload));
                break;
            case MsiPsuRegister.SessionRuntime:
                Set(readings, MsiPsuSensorKind.SessionRuntime, ReadUInt32(payload));
                break;
            case MsiPsuRegister.FanStatus:
                return DecodeFanStatus(payload, readings);
            case MsiPsuRegister.FanMode:
                Set(readings, MsiPsuSensorKind.FanMode, payload[0]);
                break;
            case MsiPsuRegister.Safeguard:
                Set(readings, MsiPsuSensorKind.ConnectorStatus, payload[0], 0);
                Set(readings, MsiPsuSensorKind.ConnectorStatus, payload[SafeguardConnectorBlockLength], 1);
                break;
            case MsiPsuRegister.Protection:
                DecodeProtection(payload, readings);
                break;
        }

        return true;
    }

    /// <summary>
    /// Converts the MSI encoding's signed exponent and unsigned mantissa into a numeric value.
    /// </summary>
    /// <param name="value">The encoded 16-bit value.</param>
    /// <returns>The decoded value.</returns>
    internal static float DecodeLinear11(ushort value)
    {
        int exponent = value >> 11;
        int mantissa = value & 0x07FF;

        if ((exponent & 0x10) != 0)
        {
            exponent -= 0x20;
        }

        return mantissa * (float)Math.Pow(2, exponent);
    }

    /// <summary>
    /// Decodes the original packet's eight voltage-current pairs and common measurements.
    /// </summary>
    /// <param name="payload">The validated telemetry payload.</param>
    /// <param name="readings">The destination for decoded measurements.</param>
    private static void DecodeStandard(byte[] payload, IDictionary<MsiPsuSensorKey, float> readings)
    {
        // Decode the five individual 12 V rails and the three combined output rails.
        for (int rail = 0; rail < Individual12VRailCount + CommonRailCount; ++rail)
        {
            int offset = rail * RailPairLength;
            SetRail(readings, rail, ReadLinear11(payload, offset), ReadLinear11(payload, offset + WordLength));
        }

        DecodeCommonTelemetry(payload, StandardPowerOffset, readings);
    }

    /// <summary>
    /// Decodes the Ai1600T packet's three voltage-current pairs and common measurements.
    /// </summary>
    /// <param name="payload">The validated telemetry payload.</param>
    /// <param name="readings">The destination for decoded measurements.</param>
    private static void DecodeAi1600T(byte[] payload, IDictionary<MsiPsuSensorKey, float> readings)
    {
        // Decode the voltage-current pair for each common output rail.
        for (int rail = 0; rail < CommonRailCount; ++rail)
        {
            int offset = rail * RailPairLength;
            SetRail(readings, Total12VRailIndex + rail, ReadLinear11(payload, offset), ReadLinear11(payload, offset + WordLength));
        }

        DecodeCommonTelemetry(payload, Ai1600TPowerOffset, readings);
    }

    /// <summary>
    /// Decodes TS rail measurements, connector pin currents and common measurements.
    /// </summary>
    /// <param name="payload">The validated telemetry payload.</param>
    /// <param name="readings">The destination for decoded measurements.</param>
    private static void DecodeTS(byte[] payload, IDictionary<MsiPsuSensorKey, float> readings)
    {
        // Combine each rail's leading current word with its voltage at the end of the payload.
        for (int rail = 0; rail < CommonRailCount; ++rail)
        {
            SetRail(readings, Total12VRailIndex + rail,
                ReadLinear11(payload, TSRailVoltageOffset + rail * WordLength),
                ReadLinear11(payload, rail * WordLength));
        }

        // Decode all six current measurements for each of the two connectors.
        for (int pin = 0; pin < ConnectorPinCount; ++pin)
        {
            Set(readings, MsiPsuSensorKind.PinCurrent, ReadLinear11(payload, TSPinCurrentOffset + pin * WordLength), pin);
        }

        DecodeCommonTelemetry(payload, TSPowerOffset, readings);
    }

    /// <summary>
    /// Decodes four consecutive words containing power, efficiency, temperature and fan speed.
    /// </summary>
    /// <param name="payload">The validated telemetry payload.</param>
    /// <param name="powerOffset">The byte offset of the output-power word.</param>
    /// <param name="readings">The destination for decoded measurements.</param>
    private static void DecodeCommonTelemetry(byte[] payload, int powerOffset, IDictionary<MsiPsuSensorKey, float> readings)
    {
        float outputPower = ReadLinear11(payload, powerOffset);
        float efficiency = ReadLinear11(payload, powerOffset + WordLength);

        Set(readings, MsiPsuSensorKind.OutputPower, outputPower);
        Set(readings, MsiPsuSensorKind.Efficiency, efficiency);
        Set(readings, MsiPsuSensorKind.Temperature, ReadLinear11(payload, powerOffset + WordLength * 2));
        Set(readings, MsiPsuSensorKind.FanSpeed, ReadLinear11(payload, powerOffset + WordLength * 3));

        if (outputPower > 0 && efficiency > 0 && efficiency <= MaximumPercent)
        {
            Set(readings, MsiPsuSensorKind.EstimatedInputPower, outputPower / (efficiency / MaximumPercent));
        }
    }

    /// <summary>
    /// Decodes three duty percentages and the zero-fan mode state.
    /// </summary>
    /// <param name="payload">The validated fan-status payload.</param>
    /// <param name="readings">The destination for decoded measurements.</param>
    /// <returns>Whether at least one duty or mode field was valid.</returns>
    private static bool DecodeFanStatus(byte[] payload, IDictionary<MsiPsuSensorKey, float> readings)
    {
        bool decoded = SetPercentage(readings, MsiPsuSensorKind.FanDuty, payload[0]);
        decoded |= SetPercentage(readings, MsiPsuSensorKind.FanCalculatedDuty, payload[1]);
        decoded |= SetPercentage(readings, MsiPsuSensorKind.FanRequestedDuty, payload[2]);

        if (payload[3] <= 1)
        {
            Set(readings, MsiPsuSensorKind.ZeroFanMode, payload[3]);
            decoded = true;
        }

        return decoded;
    }

    /// <summary>
    /// Decodes rail, connector-pin, power, temperature and fan protection flags.
    /// </summary>
    /// <param name="payload">The validated protection payload.</param>
    /// <param name="readings">The destination for decoded measurements.</param>
    private static void DecodeProtection(byte[] payload, IDictionary<MsiPsuSensorKey, float> readings)
    {
        // Normalize the overcurrent flag for each of the three output rails.
        for (int rail = 0; rail < CommonRailCount; ++rail)
        {
            Set(readings, MsiPsuSensorKind.RailOvercurrent, payload[rail] != 0 ? 1 : 0, rail);
        }

        // Normalize the overcurrent flag for every connector power pin.
        for (int pin = 0; pin < ConnectorPinCount; ++pin)
        {
            Set(readings, MsiPsuSensorKind.PinOvercurrent, payload[PinProtectionOffset + pin] != 0 ? 1 : 0, pin);
        }

        Set(readings, MsiPsuSensorKind.OverPower, payload[OverPowerProtectionOffset] != 0 ? 1 : 0);
        Set(readings, MsiPsuSensorKind.OverTemperature, payload[OverTemperatureProtectionOffset] != 0 ? 1 : 0);
        Set(readings, MsiPsuSensorKind.FanFailure, payload[FanFailureProtectionOffset] != 0 ? 1 : 0);
    }

    /// <summary>
    /// Stores a duty reading when it is a valid percentage.
    /// </summary>
    /// <param name="readings">The destination for decoded measurements.</param>
    /// <param name="kind">The duty measurement kind.</param>
    /// <param name="value">The reported duty percentage.</param>
    /// <returns>Whether the percentage was stored.</returns>
    private static bool SetPercentage(IDictionary<MsiPsuSensorKey, float> readings, MsiPsuSensorKind kind, byte value)
    {
        if (value > MaximumPercent)
        {
            return false;
        }

        Set(readings, kind, value);

        return true;
    }

    /// <summary>
    /// Stores a rail's voltage, current and calculated power.
    /// </summary>
    /// <param name="readings">The destination for decoded measurements.</param>
    /// <param name="rail">The normalized output-rail index.</param>
    /// <param name="voltage">The voltage in volts.</param>
    /// <param name="current">The current in amperes.</param>
    private static void SetRail(IDictionary<MsiPsuSensorKey, float> readings, int rail, float voltage, float current)
    {
        Set(readings, MsiPsuSensorKind.RailVoltage, voltage, rail);
        Set(readings, MsiPsuSensorKind.RailCurrent, current, rail);
        Set(readings, MsiPsuSensorKind.RailPower, voltage * current, rail);
    }

    /// <summary>
    /// Stores a measurement under its kind and channel index.
    /// </summary>
    /// <param name="readings">The destination for decoded measurements.</param>
    /// <param name="kind">The measurement kind.</param>
    /// <param name="value">The decoded measurement.</param>
    /// <param name="index">The zero-based channel index.</param>
    private static void Set(IDictionary<MsiPsuSensorKey, float> readings, MsiPsuSensorKind kind, float value, int index = 0)
    {
        readings[new MsiPsuSensorKey(kind, index)] = value;
    }

    /// <summary>
    /// Reads a little-endian MSI LINEAR11 value.
    /// </summary>
    /// <param name="payload">The validated payload.</param>
    /// <param name="offset">The word's byte offset.</param>
    /// <returns>The decoded measurement.</returns>
    private static float ReadLinear11(byte[] payload, int offset)
    {
        return DecodeLinear11((ushort)(payload[offset] | payload[offset + 1] << 8));
    }

    /// <summary>
    /// Reads an unsigned little-endian runtime counter in seconds.
    /// </summary>
    /// <param name="payload">The validated four-byte counter payload.</param>
    /// <returns>The runtime in seconds.</returns>
    private static uint ReadUInt32(byte[] payload)
    {
        return payload[0]
             | (uint)payload[1] << 8
             | (uint)payload[2] << 16
             | (uint)payload[3] << 24;
    }
}
