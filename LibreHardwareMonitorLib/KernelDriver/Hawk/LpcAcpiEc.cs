// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Enums;

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal sealed class LpcAcpiEc : ILpcAcpiEc
{
    private readonly DeviceHost _deviceHost;

    public LpcAcpiEc(DeviceHost deviceHost)
    {
        _deviceHost = deviceHost;
    }

    public byte ReadPort(byte port)
    {
        if (!_deviceHost.TryGet(out DriverDevice driver))
        {
            return 0xFF;
        }

        return driver.TryReadHardwareAccessValue(DriverHardwareAccessSpace.IoPort,
                                                 port,
                                                 0,
                                                 sizeof(byte),
                                                 out ulong value,
                                                 out _)
            ? (byte)value
            : (byte)0xFF;
    }

    public void WritePort(byte port, byte value)
    {
        if (!_deviceHost.TryGet(out DriverDevice driver))
        {
            return;
        }

        driver.TryWriteHardwareAccessValue(DriverHardwareAccessSpace.IoPort,
                                           port,
                                           0,
                                           sizeof(byte),
                                           value,
                                           out _);
    }

    public void Close()
    { }

    public void Dispose() => Close();
}
