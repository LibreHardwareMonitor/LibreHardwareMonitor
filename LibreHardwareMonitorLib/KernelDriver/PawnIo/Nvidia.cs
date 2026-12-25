// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using LibreHardwareMonitor.Hardware;

namespace LibreHardwareMonitor.KernelDriver.PawnIo;

internal sealed class Nvidia : INvidiaTemperatureAccess
{
    private const int ThermalChannelCountValue = 6;
    private const int MemoryTemperatureSensorCountValue = 48;
    private const uint ThermalChannelValid = 1u << 30;
    private const uint ThermalChannelValueMask = 0xFFFF;

    private readonly PawnIo _pawnIo = PawnIo.LoadModuleFromResource(typeof(Nvidia).Assembly, $"{nameof(LibreHardwareMonitor)}.Resources.PawnIo.Nvidia.bin");

    public int ThermalChannelCount => ThermalChannelCountValue;

    public int MemoryTemperatureSensorCount => MemoryTemperatureSensorCountValue;

    public bool IsAvailable => _pawnIo.IsLoaded;

    public bool TryReadThermalChannels(uint bus, uint device, uint function, float?[] temperatures) =>
        ReadThermalChannels(bus, device, function, temperatures) == NvidiaReadStatus.Success;

    public NvidiaReadStatus ReadThermalChannels(uint bus, uint device, uint function, float?[] temperatures)
    {
        if (temperatures == null)
        {
            throw new ArgumentNullException(nameof(temperatures));
        }

        if (temperatures.Length != ThermalChannelCount)
        {
            throw new ArgumentException($"Exactly {ThermalChannelCount} output values are required.", nameof(temperatures));
        }

        Array.Clear(temperatures, 0, temperatures.Length);

        if (!_pawnIo.IsLoaded)
        {
            return NvidiaReadStatus.Unavailable;
        }

        if (!Mutexes.WaitPciBus(10))
        {
            return NvidiaReadStatus.Busy;
        }

        try
        {
            var rawTemperatures = _pawnIo.Execute("ioctl_read_thermal_registers", [bus, device, function], ThermalChannelCount);
            bool hasValidTemperature = false;

            for (int i = 0; i < ThermalChannelCount; i++)
            {
                uint rawTemperature = (uint)rawTemperatures[i];

                if ((rawTemperature & ThermalChannelValid) == 0)
                {
                    continue;
                }

                temperatures[i] = (rawTemperature & ThermalChannelValueMask) / 256.0f;
                hasValidTemperature = true;
            }

            return hasValidTemperature ? NvidiaReadStatus.Success : NvidiaReadStatus.Unavailable;
        }
        catch
        {
            return NvidiaReadStatus.Unavailable;
        }
        finally
        {
            Mutexes.ReleasePciBus();
        }
    }

    public bool TryReadMemoryTemperatures(uint bus, uint device, uint function, float?[] temperatures) =>
        ReadMemoryTemperatures(bus, device, function, temperatures) == NvidiaReadStatus.Success;

    public NvidiaReadStatus ReadMemoryTemperatures(uint bus, uint device, uint function, float?[] temperatures)
    {
        if (temperatures == null)
        {
            throw new ArgumentNullException(nameof(temperatures));
        }

        if (temperatures.Length != MemoryTemperatureSensorCount)
        {
            throw new ArgumentException($"Exactly {MemoryTemperatureSensorCount} output values are required.", nameof(temperatures));
        }

        Array.Clear(temperatures, 0, temperatures.Length);

        if (!_pawnIo.IsLoaded)
        {
            return NvidiaReadStatus.Unavailable;
        }

        if (!Mutexes.WaitPciBus(10))
        {
            return NvidiaReadStatus.Busy;
        }

        try
        {
            var rawTemperatures = _pawnIo.Execute("ioctl_read_memory_temperatures", [bus, device, function], MemoryTemperatureSensorCount + 2);
            if (rawTemperatures.Length != MemoryTemperatureSensorCount + 2 || rawTemperatures[1] != MemoryTemperatureSensorCount)
            {
                return NvidiaReadStatus.Unavailable;
            }

            bool hasValidTemperature = false;

            for (int i = 0; i < MemoryTemperatureSensorCount; i++)
            {
                int rawTemperature = unchecked((int)rawTemperatures[i + 2]);
                if (rawTemperature == int.MinValue)
                {
                    continue;
                }

                temperatures[i] = rawTemperature;
                hasValidTemperature = true;
            }

            return hasValidTemperature ? NvidiaReadStatus.Success : NvidiaReadStatus.Unavailable;
        }
        catch
        {
            return NvidiaReadStatus.Unavailable;
        }
        finally
        {
            Mutexes.ReleasePciBus();
        }
    }

    public void Close() => _pawnIo.Close();

    public void Dispose() => Close();
}
