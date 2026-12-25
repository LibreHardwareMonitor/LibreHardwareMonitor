// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using BlackSharp.Driver.Devices;

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal sealed class AmdFamily0F : Msr, IAmdFamily0F
{
    public AmdFamily0F(DeviceHost deviceHost) : base(deviceHost)
    { }

    public bool TryGetThermtrip(int cpuIndex, uint coreIndex, out uint value)
    {
        value = 0;

        if (cpuIndex < 0 || !DeviceHost.TryGet(out DriverDevice driver))
        {
            return false;
        }

        return driver.TryReadAmdLegacyThermtrip((uint)cpuIndex, coreIndex, out value, out _);
    }
}
