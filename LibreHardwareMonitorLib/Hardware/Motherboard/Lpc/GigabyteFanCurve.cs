// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;

namespace LibreHardwareMonitor.Hardware.Motherboard.Lpc;

/// <summary>
/// Fan curve in Gigabyte EC memory, which the EC follows while the Gigabyte controller (EC 0x947) is enabled.
/// A fan is taken over by flattening its curve, so the EC holds one duty at any temperature, and handed back by
/// writing back the curve saved before. Curve layout from https://github.com/frankcrawford/it87.
/// </summary>
internal static class GigabyteFanCurve
{
    /// <summary>
    /// Curve of the first IT879x fan.
    /// </summary>
    public const ushort IT879xAddress = 0x950;

    /// <summary>
    /// Distance between the curves of consecutive fans.
    /// </summary>
    public const ushort Stride = 0x30;

    /// <summary>
    /// Bytes to save before <see cref="Flatten" />, for <see cref="Restore" />.
    /// </summary>
    public const int Length = ExtraPointRegister + ExtraPointSize * ExtraPointCount;

    // Register offsets from the start of a curve.
    public const ushort DutyRegister = 0x04; // Duty at the start temperature.
    private const ushort StartTemperatureRegister = 0x02; // °C
    private const ushort FullSpeedTemperatureRegister = 0x03; // °C
    private const ushort SlopeRegister = 0x05; // 16-bit little-endian.
    private const ushort ExtraPointRegister = 0x07; // Start temperature of each extra point, ExtraPointSize bytes apart.
    private const int ExtraPointSize = 4;
    private const int ExtraPointCount = 9;
    private const byte ExtraPointDisabled = 0x64;

    /// <summary>
    /// Makes the curve at <paramref name="address" /> hold its duty (see <see cref="SetDuty" />) at any temperature.
    /// </summary>
    public static void Flatten(ushort address, Action<ushort, byte> write)
    {
        for (int i = 0; i < ExtraPointCount; i++)
            write((ushort)(address + ExtraPointRegister + ExtraPointSize * i), ExtraPointDisabled);

        write((ushort)(address + StartTemperatureRegister), 0x00);
        write((ushort)(address + FullSpeedTemperatureRegister), 0x7F);
        write((ushort)(address + SlopeRegister), 0x00);
        write((ushort)(address + SlopeRegister + 1), 0x00);
    }

    public static void SetDuty(ushort address, byte duty, Action<ushort, byte> write)
    {
        write((ushort)(address + DutyRegister), duty);
    }

    /// <summary>
    /// Writes back the registers <see cref="Flatten" /> and <see cref="SetDuty" /> change, from <paramref name="curve" /> as
    /// saved before.
    /// </summary>
    public static void Restore(ushort address, byte[] curve, Action<ushort, byte> write)
    {
        for (int i = 0; i < ExtraPointCount; i++)
        {
            int register = ExtraPointRegister + ExtraPointSize * i;
            write((ushort)(address + register), curve[register]);
        }

        for (int register = SlopeRegister + 1; register >= StartTemperatureRegister; register--)
            write((ushort)(address + register), curve[register]);
    }
}
