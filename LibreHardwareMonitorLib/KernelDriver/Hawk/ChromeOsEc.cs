// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using System.Text;
using BlackSharp.Driver.API;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal sealed class ChromeOsEc : IChromeOsEc
{
    private const int TemperatureInfoCommand = 0x0070;
    private const int TemperatureInfoResponseLength = ChromeOsEcConstants.TemperatureSensorNameLength + 1;

    private readonly DeviceHost _deviceHost;
    private byte[] _sensorMemoryMap;

    public ChromeOsEc(DeviceHost deviceHost)
    {
        _deviceHost = deviceHost ?? throw new ArgumentNullException(nameof(deviceHost));
    }

    public bool TryEcCommand(int version, int command, int outsize, int insize, byte[] data, out byte[] response)
    {
        response = [];

        // HAWK exposes the sensor-name query, not arbitrary ChromeOS EC host commands.
        if (version != 0 || command != TemperatureInfoCommand || outsize != 1 ||
            insize != TemperatureInfoResponseLength || data == null || data.Length != outsize)
        {
            // The ChromeOS EC command is not available through HAWK
            return false;
        }

        byte index = data[0];
        if (index >= ChromeOsEcConstants.TemperatureSensorCount)
        {
            return false;
        }

        bool succeeded = PlatformOperatingSystem.IsLinux()
            ? DriverAPI.TryReadChromeOsEcTemperatureSensorName(index, out string name, out _)
            : TryReadTemperatureSensorName(index, out name);

        if (!succeeded)
        {
            return false;
        }

        // LHM consumes the first 32 bytes. HAWK does not expose the trailing sensor-type byte.
        response = new byte[TemperatureInfoResponseLength];
        Encoding.ASCII.GetBytes(name, 0, name.Length, response, 0);

        return true;
    }

    public bool TryReadMemmap(byte offset, byte bytes, out byte[] data)
    {
        data = [];

        if (offset + bytes > ChromeOsEcConstants.SensorMemoryMapLength)
        {
            // The requested ChromeOS EC memory-map range is not available through HAWK.
            return false;
        }

        if (bytes == 0)
        {
            return true;
        }

        if (_sensorMemoryMap == null)
        {
            bool succeeded = PlatformOperatingSystem.IsLinux()
                ? DriverAPI.TryReadChromeOsEcSensorMemoryMap(out _sensorMemoryMap, out _)
                : TryReadSensorMemoryMap(out _sensorMemoryMap);

            if (!succeeded || _sensorMemoryMap.Length != ChromeOsEcConstants.SensorMemoryMapLength)
            {
                _sensorMemoryMap = null;
                return false;
            }
        }

        data = new byte[bytes];
        Buffer.BlockCopy(_sensorMemoryMap, offset, data, 0, bytes);

        return true;
    }

    public void Close()
    {
        _sensorMemoryMap = null;
    }

    public void Dispose() => Close();

    private bool TryReadSensorMemoryMap(out byte[] data)
    {
        data = [];

        return _deviceHost.TryGet(out DriverDevice driver) && driver.TryReadChromeOsEcSensorMemoryMap(out data, out _);
    }

    private bool TryReadTemperatureSensorName(uint index, out string name)
    {
        name = string.Empty;

        return _deviceHost.TryGet(out DriverDevice driver) && driver.TryReadChromeOsEcTemperatureSensorName(index, out name, out _);
    }
}
