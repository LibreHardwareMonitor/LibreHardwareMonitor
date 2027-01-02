// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

namespace LibreHardwareMonitor.Hardware.Motherboard.Lpc;

/// <summary>
/// Fan curve in Gigabyte EC memory, which the EC follows while the Gigabyte controller (EC 0x947) is enabled.
/// A fan is taken over by flattening its curve, so the EC holds one duty at any temperature, and handed back by
/// writing back the curve saved before. Curve layout from https://github.com/frankcrawford/it87.
/// </summary>
internal class GigabyteFanCurve
{
    /// <summary>
    /// Curve of the first IT879x fan.
    /// </summary>
    public const ushort IT879xAddress = 0x950;

    /// <summary>
    /// Distance between the curves of consecutive fans.
    /// </summary>
    public const ushort Stride = 0x30;

    // Register offsets from the start of a curve.
    private const ushort OffTemperatureRegister = 0x01; // °C, the fan is off up to this temperature.
    private const ushort StartTemperatureRegister = 0x02; // °C
    private const ushort FullSpeedTemperatureRegister = 0x03; // °C
    private const ushort DutyRegister = 0x04; // Duty at the start temperature.
    private const ushort SlopeRegister = 0x05; // 16-bit little-endian.
    private const ushort ExtraPointRegister = 0x07; // Start temperature of each extra point, ExtraPointSize bytes apart.
    private const int ExtraPointSize = 4;
    private const int ExtraPointCount = 9;
    private const byte ExtraPointDisabled = 0x64;
    private const byte FullSpeedTemperatureFlat = 0x7F; // Also tells a flattened curve from one of the BIOS.
    private const int Length = ExtraPointRegister + ExtraPointSize * ExtraPointCount;

    private readonly ushort _address;
    private readonly IGigabyteController _controller;
    private byte[] _initialCurve; // Not null while this instance holds the fan.
    private bool _isFlat;

    public GigabyteFanCurve(IGigabyteController controller, ushort address)
    {
        _controller = controller;
        _address = address;
    }

    /// <summary>
    /// Takes the fan over if needed, and makes the EC hold <paramref name="duty" />.
    /// </summary>
    public void SetDuty(byte duty)
    {
        if (!TryReadByte(FullSpeedTemperatureRegister, out byte fullSpeedTemperature))
            return;

        // The BIOS writes its own curves at every start, also when the PC comes back from hibernation. Take the fan over again then.
        if (_initialCurve == null || fullSpeedTemperature != FullSpeedTemperatureFlat)
        {
            byte[] curve = new byte[Length];
            if (!_controller.Read(_address, curve))
                return;

            // If a program was killed while it held the fan, this is the flat curve it left. The BIOS curve comes back with the next start
            // of the PC.
            _initialCurve = curve;
            _isFlat = false;
            _controller.Enable(true);
        }

        if (!_isFlat)
            _isFlat = Flatten();

        if (_isFlat)
            Write(DutyRegister, duty);
    }

    public bool TryGetDuty(out byte duty)
    {
        duty = 0;
        return _initialCurve != null && TryReadByte(DutyRegister, out duty);
    }

    /// <summary>
    /// Hands the fan back to the curve it had before. Leaves a fan alone that this instance hasn't taken over, or that the BIOS has
    /// already given a new curve.
    /// </summary>
    public void Restore()
    {
        if (_initialCurve == null || !TryReadByte(FullSpeedTemperatureRegister, out byte fullSpeedTemperature))
            return;

        if (fullSpeedTemperature == FullSpeedTemperatureFlat)
        {
            _isFlat = false;
            for (int i = 0; i < ExtraPointCount; i++)
            {
                int register = ExtraPointRegister + ExtraPointSize * i;
                if (!Write(register, _initialCurve[register]))
                    return;
            }

            // The full speed temperature comes last: until then, the curve counts as flattened and isn't saved in place of the initial one.
            if (!Write(SlopeRegister, _initialCurve[SlopeRegister]) ||
                !Write(SlopeRegister + 1, _initialCurve[SlopeRegister + 1]) ||
                !Write(DutyRegister, _initialCurve[DutyRegister]) ||
                !Write(StartTemperatureRegister, _initialCurve[StartTemperatureRegister]) ||
                !Write(OffTemperatureRegister, _initialCurve[OffTemperatureRegister]) ||
                !Write(FullSpeedTemperatureRegister, _initialCurve[FullSpeedTemperatureRegister]))
            {
                return;
            }
        }

        _initialCurve = null;
    }

    private bool Flatten()
    {
        // The full speed temperature comes first, see Restore.
        if (!Write(FullSpeedTemperatureRegister, FullSpeedTemperatureFlat))
            return false;

        for (int i = 0; i < ExtraPointCount; i++)
        {
            if (!Write(ExtraPointRegister + ExtraPointSize * i, ExtraPointDisabled))
                return false;
        }

        return Write(SlopeRegister, 0) && Write(SlopeRegister + 1, 0) && Write(StartTemperatureRegister, 0) && Write(OffTemperatureRegister, 0);
    }

    private bool TryReadByte(int register, out byte value)
    {
        byte[] buffer = new byte[1];
        bool result = _controller.Read((ushort)(_address + register), buffer);
        value = buffer[0];
        return result;
    }

    private bool Write(int register, byte value)
    {
        return _controller.Write((ushort)(_address + register), value);
    }
}
