// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System.Diagnostics;
using System.Text;
using LibreHardwareMonitor.KernelDriver;

namespace LibreHardwareMonitor.Hardware.Motherboard.Lpc.EC;

public class ChromeOSEmbeddedControllerIO : IEmbeddedControllerIO
{
    private const short EC_CMD_TEMP_SENSOR_GET_INFO = 0x0070;

    internal const byte SensorMemoryMapLength = 0x20;

    private readonly IChromeOsEc _chromeOsEc;
    private bool _disposed;

    public ChromeOSEmbeddedControllerIO()
    {
        _chromeOsEc = HardwareDriver.Instance.CreateChromeOsEc();

        if (!Mutexes.WaitEc(10))
        {
            throw new BusMutexLockingFailedException();
        }
    }

    public void Read(ushort[] registers, byte[] data)
    {
        Trace.Assert(registers.Length <= data.Length,
                     "data buffer length has to be greater or equal to the registers array length");

        if (registers.Length == 0)
        {
            return;
        }

        byte[] sensorMemoryMap = ReadMemmap(0, SensorMemoryMapLength);
        if (sensorMemoryMap.Length != SensorMemoryMapLength)
        {
            throw new EmbeddedController.IOException("could not read the ChromeOS EC sensor memory map");
        }

        // Copy requested sensor bytes from the snapshot.
        for (int i = 0; i < registers.Length; i++)
        {
            byte register = (byte)registers[i];
            if (register < SensorMemoryMapLength)
            {
                data[i] = sensorMemoryMap[register];
                continue;
            }

            byte[] value = ReadMemmap(register, 1);
            data[i] = value.Length == 1 ? value[0] : (byte)0xFF;
        }
    }

    public byte[] ReadMemmap(byte offset, byte bytes)
    {
        return _chromeOsEc.TryReadMemmap(offset, bytes, out byte[] data)
            ? data
            : [];
    }

    public string TempSensorGetName(byte index)
    {
        try
        {
            if (!_chromeOsEc.TryEcCommand(0, EC_CMD_TEMP_SENSOR_GET_INFO, 1, 33, [index], out byte[] resp))
            {
                return "Temperature " + index;
            }

            //byte sensorType = resp[33];
            return Encoding.ASCII.GetString(resp, 0, 32).TrimEnd('\0');
        }
        catch (System.Exception)
        {
            return "Temperature " + index;
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            Mutexes.ReleaseEc();
            _chromeOsEc.Close();
        }
    }

    public class BusMutexLockingFailedException : EmbeddedController.IOException
    {
        public BusMutexLockingFailedException()
            : base("could not lock ISA bus mutex")
        { }
    }
}
