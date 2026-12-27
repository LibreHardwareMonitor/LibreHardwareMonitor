// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Enums;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.Hardware.Cpu;

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal sealed class AmdFamily10 : Msr, IAmdFamily10
{
    public AmdFamily10(DeviceHost deviceHost) : base(deviceHost)
    { }

    /// <inheritdoc />
    public bool TryMeasureReferenceClockHz(int family, GroupAffinity affinity, uint? clockTimingControl, out double referenceClockHz)
    {
        referenceClockHz = 0;

        if (affinity == GroupAffinity.Undefined || affinity.Mask == 0 || !DeviceHost.TryGet(out DriverDevice driver))
        {
            return false;
        }

        if (!driver.TryMeasureCPUClock(ProcessorTarget.FromAffinity(affinity),
                                       CPUClockMeasurementKind.AmdLegacyBusCalibration,
                                       AmdLegacyClockDecoder.CalibrationDurationMicroseconds,
                                       out var measurement,
                                       out _))
        {
            return false;
        }

        ulong counterDelta = unchecked(measurement.CounterEnd - measurement.CounterStart);

        if (AmdLegacyClockDecoder.DecodeReferenceClockHz(
                family,
                counterDelta,
                measurement.ElapsedNanoseconds,
                unchecked((uint)measurement.ReferenceStart),
                unchecked((uint)measurement.ReferenceEnd),
                clockTimingControl) is not double measuredClockHz)
        {
            return false;
        }

        referenceClockHz = measuredClockHz;

        return true;
    }

    public bool HaveCstateResidencyInfo()
    {
        return TryReadCstateResidency(out _);
    }

    public bool TryReadCstateResidency(out byte[] values)
    {
        values = [];

        if (!DeviceHost.TryGet(out DriverDevice driver))
        {
            return false;
        }

        if (!driver.TryReadAmdLegacyCstateResidency(out uint value, out _))
        {
            return false;
        }

        values = [(byte)value, (byte)(value >> 8)];
        return true;
    }

    public bool TryReadMiscCtl(int cpu, uint offset, out uint value)
    {
        value = 0;

        if (cpu < 0 || cpu > 7 || !DeviceHost.TryGet(out DriverDevice driver))
        {
            return false;
        }

        return driver.TryReadAmdPciConfig(0, (byte)(0x18 + cpu), 3, (ushort)offset, sizeof(uint), out value, out _);
    }

    public bool TryReadSmu(uint offset, out uint value)
    {
        value = 0;

        if (!DeviceHost.TryGet(out DriverDevice driver))
        {
            return false;
        }

        return driver.TryReadAmdSMN(0, offset, out value, out _);
    }
}
