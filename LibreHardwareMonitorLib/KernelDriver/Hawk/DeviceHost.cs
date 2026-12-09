// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using System.Threading;
using BlackSharp.Driver.Devices;

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal sealed class DeviceHost : IDisposable
{
    private readonly object _syncRoot = new();
    private int _activeLeases;
    private DriverDevice _driver;
    private bool _disposed;
    private bool _openAttempted;

    public bool TryGet(out DriverDevice driver)
    {
        lock (_syncRoot)
            return TryGetDevice(out driver);
    }

    internal bool TryAcquire(out Lease lease)
    {
        lock (_syncRoot)
        {
            if (!TryGetDevice(out DriverDevice driver))
            {
                lease = null;
                return false;
            }

            lease = new Lease(this, driver);
            ++_activeLeases;

            return true;
        }
    }

    private bool TryGetDevice(out DriverDevice driver)
    {
        if (_disposed)
        {
            driver = null;
            return false;
        }

        if (!_openAttempted)
        {
            _openAttempted = true;

            try
            {
                DriverDevice.TryOpen(out _driver, out _);

                if (_driver?.Backend.IsAvailable == false)
                {
                    _driver.Dispose();
                    _driver = null;
                }
            }
            catch
            {
                _driver = null;
            }
        }

        driver = _driver;
        return driver != null;
    }

    internal void ResetFailedOpen()
    {
        lock (_syncRoot)
        {
            if (!_disposed && _driver == null)
                _openAttempted = false;
        }
    }

    public void Dispose()
    {
        DriverDevice driver;

        lock (_syncRoot)
        {
            if (_disposed)
                return;

            // Reject new acquisitions.
            _disposed = true;

            while (_activeLeases > 0)
                Monitor.Wait(_syncRoot);

            driver = _driver;
            _driver = null;
        }

        driver?.Dispose();
    }

    private void Release()
    {
        lock (_syncRoot)
        {
            if (--_activeLeases == 0 && _disposed)
                Monitor.PulseAll(_syncRoot);
        }
    }

    internal sealed class Lease : IDisposable
    {
        private DeviceHost _host;

        internal Lease(DeviceHost host, DriverDevice driver)
        {
            _host = host;
            Driver = driver;
        }

        public DriverDevice Driver { get; }

        public void Dispose() => Interlocked.Exchange(ref _host, null)?.Release();
    }
}
