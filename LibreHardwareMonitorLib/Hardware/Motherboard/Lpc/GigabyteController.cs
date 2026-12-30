// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System.Threading;
using LibreHardwareMonitor.KernelDriver;

namespace LibreHardwareMonitor.Hardware.Motherboard.Lpc;

internal sealed class GigabyteController : IGigabyteController
{
    private readonly IGigabyteIteController _access;
    private readonly bool _restoreEnabled;
    private bool _acquired;
    private bool _disposed;
    private bool _enabled;

    private GigabyteController(IGigabyteIteController access, bool enabled)
    {
        _access = access;
        _enabled = enabled;
        _restoreEnabled = enabled;
        _acquired = true;
    }

    public static bool TryCreate(IGigabyteIteController access, out GigabyteController controller)
    {
        controller = null;

        if (access == null || !access.TryAcquire(out bool enabled))
        {
            access?.Close();
            return false;
        }

        controller = new GigabyteController(access, enabled);
        return true;
    }

    public bool Enable(bool enabled)
    {
        if (_disposed)
        {
            return false;
        }

        if (!_acquired)
        {
            if (!_access.TryAcquire(out _enabled))
            {
                return false;
            }

            _acquired = true;
        }

        if (_enabled == enabled)
        {
            return true;
        }

        if (!_access.TrySetEnabled(enabled))
        {
            return false;
        }

        Thread.Sleep(500);
        _enabled = enabled;

        return true;
    }

    /// <summary>
    /// The driver only gives access to the enable register.
    /// </summary>
    public bool Read(ushort offset, byte[] buffer)
    {
        return false;
    }

    /// <inheritdoc cref="Read" />
    public bool Write(ushort offset, byte value)
    {
        return false;
    }

    public void Restore()
    {
        if (!_acquired || !_access.TryRelease())
        {
            return;
        }

        _enabled = _restoreEnabled;
        _acquired = false;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Restore();
        _access.Close();
        _disposed = true;
    }
}
