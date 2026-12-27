// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using BlackSharp.Driver.Devices;

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal sealed class GigabyteIteController : IGigabyteIteController
{
    private readonly DeviceHost _deviceHost;
    private bool _acquired;

    public GigabyteIteController(DeviceHost deviceHost)
    {
        _deviceHost = deviceHost;
    }

    public bool TryAcquire(out bool enabled)
    {
        enabled = false;

        if (!_deviceHost.TryGet(out DriverDevice driver) || !driver.TryAcquireGigabyteIteController(out enabled, out _))
        {
            return false;
        }

        _acquired = true;
        return true;
    }

    public bool TrySetEnabled(bool enabled)
    {
        return _acquired &&
               _deviceHost.TryGet(out DriverDevice driver) &&
               driver.TrySetGigabyteIteControllerEnabled(enabled, out _);
    }

    public bool TryRelease()
    {
        if (!_acquired)
        {
            return true;
        }

        if (!_deviceHost.TryGet(out DriverDevice driver) || !driver.TryReleaseGigabyteIteController(out _))
        {
            return false;
        }

        _acquired = false;
        return true;
    }

    public void Close()
    {
        TryRelease();
    }

    public void Dispose() => Close();
}
