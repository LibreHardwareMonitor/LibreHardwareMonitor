// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using System.Diagnostics;
using System.Threading.Tasks;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Services.Linux;
using BlackSharp.Hardware.Memory.Access;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal sealed class HardwareDriver : IHardwareDriver
{
    private readonly DeviceHost _device = new();

    public HardwareDriver()
    {
        if (!PlatformOperatingSystem.IsLinux())
        {
            return;
        }

        try
        {
            // Complete setup before any hardware access, outside the caller's synchronization context.
            var result = Task.Run(() => LinuxDkmsDriverInstaller.EnsureInstalledAsync()).GetAwaiter().GetResult();

            if (!result.IsSuccess)
            {
                Trace.TraceWarning($"Linux DKMS setup unavailable ({result.State}): {result.Error}");
            }
        }
        catch (Exception exception)
        {
            Trace.TraceWarning($"Linux DKMS setup failed: {exception.Message}");
        }
    }

    public string Name => "HAWK";

    public bool TryOpen() => _device.TryGet(out _);

    public IIntelMsr CreateIntelMsr() => new Msr(_device);

    public IAmdFamily0F CreateAmdFamily0F() => new AmdFamily0F(_device);

    public IAmdFamily10 CreateAmdFamily10() => new AmdFamily10(_device);

    public IAmdFamily17 CreateAmdFamily17() => new AmdFamily17(_device);

    public ILpcPort CreateLpcPort() => new HawkLpcPort(_device);

    public ILpcAcpiEc CreateLpcAcpiEc() => new LpcAcpiEc(_device);

    public IChromeOsEc CreateChromeOsEc() => new ChromeOsEc(_device);

    public IIsaBridgeEc CreateIsaBridgeEc() => null;

    public IGigabyteIteController CreateGigabyteIteController() => new GigabyteIteController(_device);

    public IRyzenSmu CreateRyzenSmu() => new RyzenSmu(_device);

    public INvidiaTemperatureAccess CreateNvidia() => new Nvidia(_device);

    public IMemoryHardwareAccess CreateMemory()
    {
        return _device.TryGet(out DriverDevice driver)
            ? new DriverMemoryHardwareAccess(driver)
            : null;
    }

    internal DeviceHost StorageDeviceHost => _device;

    internal void ResetFailedOpen() => _device.ResetFailedOpen();

    public void Dispose() => _device.Dispose();
}
