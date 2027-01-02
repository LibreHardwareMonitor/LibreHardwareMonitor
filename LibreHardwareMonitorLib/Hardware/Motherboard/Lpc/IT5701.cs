// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// Partial Copyright (C) Michael Möller <mmoeller@openhardwaremonitor.org> and Contributors.
// All Rights Reserved.

using System;
using System.Globalization;
using System.Text;

namespace LibreHardwareMonitor.Hardware.Motherboard.Lpc;

/// <summary>
/// Fan controller run by the Gigabyte EC firmware, e.g. SYS_FAN7_PUMP and SYS_FAN8_PUMP on X670E and X870E AORUS MASTER boards.
/// It has no LPC interface of its own; its registers live in EC memory at <see cref="BaseAddress" />.
/// Register layout: https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/issues/2582
/// </summary>
internal class IT5701 : ISuperIO
{
    private const ushort BaseAddress = 0xC00;
    private const int FanCount = 2;

    // Register offsets from BaseAddress, one byte per fan or sensor unless noted.
    private const ushort VersionRegister = 0x00; // Major, then minor.
    private const ushort TemperatureRegister = 0x02; // °C; 0x00 or 0xFF when no sensor is connected.
    private const ushort PwmRegister = 0x08; // Applied duty; always reads 0 on some boards.
    private const ushort FanSpeedRegister = 0x0A; // RPM, 16-bit little-endian.
    private const ushort FanCurveRegister = 0x30; // A GigabyteFanCurve per fan.
    private const int RegisterCount = FanSpeedRegister + 2 * FanCount;

    private const ushort ControllerEnableAddress = 0x947; // See EcioPortGigabyteController.

    private readonly IGigabyteController _controller;
    private readonly GigabyteFanCurve[] _fanCurves = new GigabyteFanCurve[FanCount];

    private IT5701(IGigabyteController controller)
    {
        _controller = controller;
        Controls = new float?[FanCount];
        Fans = new float?[FanCount];
        Temperatures = new float?[FanCount];

        for (int i = 0; i < FanCount; i++)
            _fanCurves[i] = new GigabyteFanCurve(controller, (ushort)(BaseAddress + FanCurveRegister + GigabyteFanCurve.Stride * i));
    }

    public Chip Chip => Chip.IT5701;

    public float?[] Controls { get; }

    public float?[] Fans { get; }

    public float?[] Temperatures { get; }

    public float?[] Voltages { get; } = Array.Empty<float?>();

    /// <summary>
    /// Detects an IT5701 by its version register, through the <paramref name="controller" /> of the 2nd ITE chip.
    /// </summary>
    public static IT5701 TryCreate(IGigabyteController controller)
    {
        byte[] version = new byte[1];
        if (controller != null && controller.Read(BaseAddress + VersionRegister, version) && version[0] == 1)
            return new IT5701(controller);

        return null;
    }

    public byte? ReadGpio(int index)
    {
        return null;
    }

    public void WriteGpio(int index, byte value)
    { }

    public void SetControl(int index, byte? value)
    {
        if (index < 0 || index >= Controls.Length)
            throw new ArgumentOutOfRangeException(nameof(index));

        // At exit a fan is handed back only once, so wait longer then. Another program can hold the bus for over 500 ms, when it switches
        // the Gigabyte controller.
        if (!Mutexes.WaitIsaBus(value.HasValue ? 10 : 1000))
            return;

        try
        {
            if (value.HasValue)
                _fanCurves[index].SetDuty(value.Value);
            else
                _fanCurves[index].Restore();
        }
        finally
        {
            Mutexes.ReleaseIsaBus();
        }
    }

    public void Update()
    {
        if (!Mutexes.WaitIsaBus(10))
            return;

        try
        {
            byte[] registers = new byte[RegisterCount];
            byte[] enabled = new byte[1];

            // The EC only updates the registers while its fan control is on. Another program can have turned it off.
            bool valid = _controller.Read(ControllerEnableAddress, enabled) && (enabled[0] & 1) != 0 && Read(0, registers);

            for (int i = 0; i < Fans.Length; i++)
            {
                Fans[i] = valid ? registers[FanSpeedRegister + 2 * i] | (registers[FanSpeedRegister + 2 * i + 1] << 8) : null;

                // Where the applied duty reads 0 (e.g. X870E AORUS MASTER X3D ICE), report the duty in the curve of a fan
                // this instance holds. Otherwise 0 means the BIOS curve is in control.
                byte duty = registers[PwmRegister + i];
                bool hasDuty = duty != 0 || _fanCurves[i].TryGetDuty(out duty);

                Controls[i] = valid && hasDuty ? (float)Math.Round(duty * 100.0 / 255.0) : null;
            }

            for (int i = 0; i < Temperatures.Length; i++)
            {
                byte temperature = registers[TemperatureRegister + i];
                Temperatures[i] = valid && temperature is not (0x00 or 0xFF) ? temperature : null;
            }
        }
        finally
        {
            Mutexes.ReleaseIsaBus();
        }
    }

    public string GetReport()
    {
        StringBuilder r = new();

        r.AppendLine("LPC " + GetType().Name);
        r.AppendLine();
        r.Append("Access: ");
        r.AppendLine(_controller.GetType().Name);
        r.AppendLine();

        if (!Mutexes.WaitIsaBus(100))
            return r.ToString();

        // Up to the end of the last fan curve.
        byte[] registers = new byte[FanCurveRegister + GigabyteFanCurve.Stride * FanCount];
        bool valid = Read(0, registers);
        Mutexes.ReleaseIsaBus();

        r.AppendLine("      00 01 02 03 04 05 06 07 08 09 0A 0B 0C 0D 0E 0F");
        r.AppendLine();
        for (int i = 0; i < registers.Length; i += 0x10)
        {
            r.Append(' ');
            r.Append((BaseAddress + i).ToString("X3", CultureInfo.InvariantCulture));
            r.Append(' ');
            for (int j = 0; j < 0x10; j++)
            {
                r.Append(' ');
                r.Append(valid ? registers[i + j].ToString("X2", CultureInfo.InvariantCulture) : "??");
            }

            r.AppendLine();
        }

        r.AppendLine();
        return r.ToString();
    }

    public void Close()
    {
        // SuperIOHardware.Close has already handed any fans this instance took back to the BIOS curve.
        // The controller belongs to IT87XX, which disposes it.
    }

    private bool Read(ushort register, byte[] buffer)
    {
        return _controller.Read((ushort)(BaseAddress + register), buffer);
    }
}
