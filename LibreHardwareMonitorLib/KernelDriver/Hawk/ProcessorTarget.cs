// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System.Runtime.InteropServices;
using BlackSharp.Driver.Interop.Structures;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.Interop;
using Windows.Win32;

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal static class ProcessorTarget
{
    public static CPULogicalProcessorTarget Default { get; } = new(0, 0);

    public static bool TryForMsr(GroupAffinity affinity, out CPULogicalProcessorTarget target)
    {
        if (affinity != GroupAffinity.Undefined && affinity.Mask != 0)
        {
            target = FromAffinity(affinity);
            return true;
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            PInvoke.GetCurrentProcessorNumberEx(out var processor);
            target = new CPULogicalProcessorTarget(processor.Group, processor.Number);
            return true;
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            int processor = LibC.sched_getcpu();

            // The Linux HAWK backend addresses CPUs as Group * 64 + Number.
            if (processor >= 0 && processor / 64 <= ushort.MaxValue)
            {
                target = new CPULogicalProcessorTarget((ushort)(processor / 64), (ushort)(processor % 64));
                return true;
            }
        }

        target = default;
        return false;
    }

    public static CPULogicalProcessorTarget FromAffinity(GroupAffinity affinity)
    {
        if (affinity == GroupAffinity.Undefined || affinity.Mask == 0)
        {
            return Default;
        }

        ushort number = 0;
        ulong mask = affinity.Mask;

        while ((mask & 1) == 0 && number < 63)
        {
            number++;
            mask >>= 1;
        }

        return new CPULogicalProcessorTarget(affinity.Group, number);
    }
}
