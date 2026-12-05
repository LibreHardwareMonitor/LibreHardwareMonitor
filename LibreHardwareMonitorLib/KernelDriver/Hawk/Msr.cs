// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Structures;
using LibreHardwareMonitor.Hardware;

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal class Msr : IIntelMsr
{
    protected readonly DeviceHost DeviceHost;

    public Msr(DeviceHost deviceHost)
    {
        DeviceHost = deviceHost;
    }

    public bool ReadMsr(uint index, out ulong value) => ReadMsr(index, out value, GroupAffinity.Undefined);

    public bool ReadMsr(uint index, out uint eax, out uint edx) => ReadMsr(index, out eax, out edx, GroupAffinity.Undefined);

    public bool ReadMsr(uint index, out uint eax, out uint edx, GroupAffinity affinity)
    {
        bool result = ReadMsr(index, out ulong value, affinity);

        eax = (uint)(value & 0xFFFFFFFF);
        edx = (uint)(value >> 32);
        return result;
    }

    private bool ReadMsr(uint index, out ulong value, GroupAffinity affinity)
    {
        value = 0;
        return DeviceHost.TryGet(out DriverDevice driver) &&
               ProcessorTarget.TryForMsr(affinity, out CPULogicalProcessorTarget target) &&
               driver.TryReadMSR(target, index, out value, out _);
    }

    public void Close()
    { }

    public void Dispose() => Close();
}
