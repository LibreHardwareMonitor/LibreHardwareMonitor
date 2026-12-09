// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal sealed class Nvidia : INvidiaTemperatureAccess
{
    private const int ThermalChannelCountValue = 6;
    private const uint ThermalChannelValid = 1u << 30;
    private const uint ThermalChannelValueMask = 0xFFFF;

    private readonly DeviceHost _deviceHost;

    public Nvidia(DeviceHost deviceHost)
    {
        _deviceHost = deviceHost ?? throw new ArgumentNullException(nameof(deviceHost));
    }

    public int ThermalChannelCount => ThermalChannelCountValue;

    public int MemoryTemperatureSensorCount => NvidiaGpuMemoryTemperaturePacket.TemperatureCount;

    public bool IsAvailable => _deviceHost.TryGet(out _);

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

        if (bus > byte.MaxValue ||
            device > byte.MaxValue ||
            function > byte.MaxValue ||
            !_deviceHost.TryGet(out DriverDevice driver))
        {
            return NvidiaReadStatus.Unavailable;
        }

        if (!driver.TryReadNvidiaGpuThermalRegisters(0, (byte)bus, (byte)device, (byte)function,
            out NvidiaGpuThermalRegisterPacket packet, out DriverIoctlFailure? failure))
        {
            return GetReadFailureStatus(failure);
        }

        uint[] rawTemperatures =
        [
            packet.HotSpotRaw0,
            packet.HotSpotRaw1,
            packet.HotSpotRaw2,
            packet.HotSpotRaw3,
            packet.HotSpotRaw4,
            packet.HotSpotRaw5
        ];

        bool hasValidTemperature = false;

        for (int i = 0; i < ThermalChannelCount; ++i)
        {
            uint rawTemperature = rawTemperatures[i];

            if ((rawTemperature & ThermalChannelValid) == 0)
            {
                continue;
            }

            temperatures[i] = (rawTemperature & ThermalChannelValueMask) / 256.0f;
            hasValidTemperature = true;
        }

        return hasValidTemperature ? NvidiaReadStatus.Success : NvidiaReadStatus.Unavailable;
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

        if (bus > byte.MaxValue || device > byte.MaxValue || function > byte.MaxValue ||
            !_deviceHost.TryGet(out DriverDevice driver))
        {
            return NvidiaReadStatus.Unavailable;
        }

        if (!driver.TryReadNvidiaGpuMemoryTemperatures(0, (byte)bus, (byte)device, (byte)function,
            out NvidiaGpuMemoryTemperaturePacket packet, out DriverIoctlFailure? failure))
        {
            return GetReadFailureStatus(failure);
        }

        if (packet.SensorCount != MemoryTemperatureSensorCount || packet.Temperatures?.Length != MemoryTemperatureSensorCount)
            return NvidiaReadStatus.Unavailable;

        bool hasValidTemperature = false;

        for (int i = 0; i < MemoryTemperatureSensorCount; i++)
        {
            int value = packet.Temperatures[i];
            if (value == int.MinValue)
            {
                continue;
            }

            temperatures[i] = value;
            hasValidTemperature = true;
        }

        return hasValidTemperature ? NvidiaReadStatus.Success : NvidiaReadStatus.Unavailable;
    }

    private static NvidiaReadStatus GetReadFailureStatus(DriverIoctlFailure? failure)
    {
        if (failure?.IsAccessMutexTimeout == true)
            return NvidiaReadStatus.Busy;

        return NvidiaReadStatus.Unavailable;
    }

    public void Close()
    { }

    public void Dispose() => Close();
}
