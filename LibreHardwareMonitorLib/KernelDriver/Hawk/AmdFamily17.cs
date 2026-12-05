// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Structures;
using LibreHardwareMonitor.Hardware;

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal sealed class AmdFamily17 : IAmdFamily17
{
    private readonly DeviceHost _deviceHost;

    public AmdFamily17(DeviceHost deviceHost)
    {
        _deviceHost = deviceHost;
    }

    public bool TryReadSmn(uint offset, out uint value)
    {
        value = 0;
        return _deviceHost.TryGet(out DriverDevice driver) && driver.TryReadAmdSMN(0, offset, out value, out _);
    }

    public bool ReadMsr(uint index, out uint eax, out uint edx) => ReadMsr(index, out eax, out edx, GroupAffinity.Undefined);

    public bool ReadMsr(uint index, out uint eax, out uint edx, GroupAffinity affinity)
    {
        bool result = ReadMsr(index, out ulong value, affinity);

        eax = (uint)(value & 0xFFFFFFFF);
        edx = (uint)(value >> 32);

        return result;
    }

    public bool ReadMsr(uint index, out ulong value) => ReadMsr(index, out value, GroupAffinity.Undefined);

    public bool ReadMsr(uint index, out ulong value, GroupAffinity affinity)
    {
        value = 0;

        return _deviceHost.TryGet(out DriverDevice driver) &&
               ProcessorTarget.TryForMsr(affinity, out CPULogicalProcessorTarget target) &&
               driver.TryReadMSR(target, index, out value, out _);
    }

    public void Close()
    { }

    public void Dispose() => Close();
}
