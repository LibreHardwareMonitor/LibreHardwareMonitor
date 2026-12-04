// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// Partial Copyright (C) Michael Möller <mmoeller@openhardwaremonitor.org> and Contributors.
// All Rights Reserved.

using System.Collections.Generic;
using System.Linq;
using BlackSharp.Hardware.Storage.Monitoring;
using LibreHardwareMonitor.KernelDriver;
using DeviceHost = LibreHardwareMonitor.KernelDriver.Hawk.DeviceHost;
using StorageBackend = BlackSharp.Hardware.Storage.Storage;
using StorageDisk = BlackSharp.Hardware.Storage.Devices.StorageDevice;

namespace LibreHardwareMonitor.Hardware.Storage;

internal class StorageGroup : IGroup, IHardwareChanged
{
    private readonly object _lock = new();
    private readonly ISettings _settings;
    private readonly DeviceHost _deviceHost;
    private volatile List<StorageDevice> _hardware;
    private bool _closed;

    public event HardwareEventHandler HardwareAdded;
    public event HardwareEventHandler HardwareRemoved;

    public StorageGroup(ISettings settings)
    {
        _settings = settings;
        _deviceHost = HardwareDriver.GetStorageDeviceHost();

        _hardware = GetDisks().Select(disk => new StorageDevice(disk, settings, _deviceHost)).ToList();

        StorageBackend.DevicesChanged += OnStoragesChanged;
    }

    public IReadOnlyList<IHardware> Hardware => _hardware;

    private void OnStoragesChanged(object sender, StorageDevicesChangedEventArgs e)
    {
        List<StorageDevice> added = [];
        List<StorageDevice> removed = [];

        lock (_lock)
        {
            if (_closed)
                return;

            List<StorageDevice> hardware = [.. _hardware];

            foreach (var disk in e.Removed)
            {
                var device = hardware.Find(candidate => candidate.Storage == disk);

                if (device != null)
                {
                    hardware.Remove(device);
                    removed.Add(device);
                }
            }

            if (e.Added.Count > 0)
            {
                // Probe separate disk snapshots with the driver borrowed by this group.
                foreach (var disk in GetDisks())
                {
                    if (e.Added.Contains(disk) && !hardware.Any(candidate => candidate.Storage == disk))
                    {
                        var device = new StorageDevice(disk, _settings, _deviceHost);
                        hardware.Add(device);
                        added.Add(device);
                    }
                }
            }

            _hardware = hardware;
        }

        foreach (StorageDevice device in removed)
            HardwareRemoved?.Invoke(device);

        foreach (StorageDevice device in added)
            HardwareAdded?.Invoke(device);
    }

    private List<StorageDisk> GetDisks()
    {
        if (_deviceHost == null || !_deviceHost.TryAcquire(out DeviceHost.Lease lease))
            return StorageBackend.GetDisks();

        using (lease)
            return StorageBackend.GetDisks(lease.Driver);
    }

    public void Close()
    {
        List<StorageDevice> hardware;

        lock (_lock)
        {
            if (_closed)
                return;

            _closed = true;
            hardware = _hardware;

            _hardware = [];
        }

        StorageBackend.DevicesChanged -= OnStoragesChanged;

        foreach (StorageDevice device in hardware)
            device.Close();
    }

    public string GetReport() => null;
}
