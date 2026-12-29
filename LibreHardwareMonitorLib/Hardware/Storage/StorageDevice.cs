// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// Partial Copyright (C) Michael Möller <mmoeller@openhardwaremonitor.org> and Contributors.
// All Rights Reserved.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using BlackSharp.Core.Converters;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Smart;
using LibreHardwareMonitor.Hardware.Storage.StorageSpaces;
using LibreHardwareMonitor.KernelDriver.Hawk;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Storage.FileSystem;
using Windows.Win32.System.Ioctl;
using StorageBackend = BlackSharp.Hardware.Storage.Storage;
using StorageDisk = BlackSharp.Hardware.Storage.Devices.StorageDevice;

namespace LibreHardwareMonitor.Hardware.Storage;

public sealed class StorageDevice : Hardware, ISmart
{
    private readonly PerformanceValue _perfRead = new();
    private readonly PerformanceValue _perfTotal = new();
    private readonly PerformanceValue _perfWrite = new();
    private readonly StorageDisk _storage;
    private readonly DeviceHost _deviceHost;

    private bool _initialized;

    private long _lastReadCount;
    private long _lastTime;
    private long _lastWriteCount;

    private uint _smartUpdateCycle;

    private readonly List<StorageDeviceSensor> _sensors = new();
    private readonly List<SmartAttribute> _attributes = new();

    private Sensor _sensorDiskReadActivity;
    private Sensor _sensorDiskReadRate;
    private Sensor _sensorDiskTotalActivity;
    private Sensor _sensorDiskWriteActivity;
    private Sensor _sensorDiskWriteRate;
    private Sensor _usageSensor;
    private Sensor _freeSpaceSensor;

    private volatile bool _isMissing;
    private IHardware _parent;
    private StorageSpacesDiskSensors _storageSpacesSensors;

    public StorageDevice(StorageDisk storage, ISettings settings)
        : this(storage, settings, null)
    { }

    internal StorageDevice(StorageDisk storage, ISettings settings, DeviceHost deviceHost)
        : base(StorageSpacesDiskSensors.GetName(storage) ?? storage.ProductName, GetIdentifier(storage), settings)
    {
        _storage = storage;
        _deviceHost = deviceHost;

        CreateAttributes();

        CreateSensors();
    }

    public override HardwareType HardwareType => HardwareType.Storage;

    public override IHardware Parent => _parent;

    public StorageDisk Storage => _storage;

    /// <summary>
    /// Gets whether this pool member's disk has gone, while it is still shown under its pool.
    /// </summary>
    internal bool IsMissing => _isMissing;

    /// <summary>
    /// Gets the Storage Spaces object this disk shows, or <see langword="null" /> when it is neither a space nor a pool member.
    /// </summary>
    internal string StorageSpacesObjectId => _storageSpacesSensors?.ObjectId;

    public IReadOnlyList<SmartAttribute> Attributes => _attributes;

    /// <summary>
    /// Forces disk to wake up, if disk is asleep.
    /// </summary>
    /// <remarks>See <see cref="StorageBackend.TryWakeUp"/> for more information.</remarks>
    public bool ForceWakeup { get; set; }

    /// <summary>
    /// Gets or sets the number of regular update cycles between S.M.A.R.T. data refreshes.
    /// </summary>
    public static uint SmartUpdateCycleCount { get; set; } = 10;

    /// <inheritdoc cref="StorageBackend.ExcludeUsbDevices"/>
    public static bool ExcludeUsbDevices
    {
        get => StorageBackend.ExcludeUsbDevices;
        set => StorageBackend.ExcludeUsbDevices = value;
    }

    public override void Update()
    {
        // Updated first, as the rest of the update ends early when the disk itself is unchanged. A
        // space's disk found while the pools could not be read keeps trying to read them.
        if (_storageSpacesSensors != null)
            _storageSpacesSensors.Update();
        else if (_storage.BusType == StorageBusType.Spaces)
            StorageSpacesData.Update();

        if (_isMissing)
        {
            // Only Storage Spaces still knows about a disk that has gone. Cleared on every update, so
            // an update that was already running cannot leave a stale value behind.
            ClearDiskSensors();
            return;
        }

        bool refreshSmartData = ++_smartUpdateCycle >= Math.Max(SmartUpdateCycleCount, 1);
        if (refreshSmartData)
        {
            _smartUpdateCycle = 0;
        }

        bool isDevicePoweredOn = _storage.IsDevicePowerOn.GetValueOrDefault(true);

        // Try waking up storage device if it is asleep and ForceWakeup is enabled
        if (ForceWakeup && !isDevicePoweredOn)
        {
            StorageBackend.TryWakeUp(_storage);
            isDevicePoweredOn = _storage.IsDevicePowerOn.GetValueOrDefault(true);
        }

        bool hasChanges = false;

        //No updates for sleeping devices if we should not wake it up
        if (isDevicePoweredOn)
        {
            hasChanges = RefreshStorage(refreshSmartData);
        }

        if (!hasChanges)
        {
            if (!_initialized)
            {
                _initialized = true;
            }
            else
            {
                // If storage device has no changes, still update performance sensors to avoid stale throughput data
                UpdatePerformanceSensors();
                return;
            }
        }

        ToggleSpaceSensors();
        UpdatePerformanceSensors();
        UpdateSpaceSensors();

        // Update attributes
        foreach (var attribute in _storage.SmartAttributes)
        {
            // Try to find attribute
            var found = _attributes.Find(sa => sa.Id == attribute.ID);

            // Found attribute, update it
            if (found != null)
            {
                found.Attribute = attribute;
            }
        }

        // Update general sensors
        _sensors.ForEach(s => s.Update(_storage));
    }

    private bool RefreshStorage(bool refreshSmartData)
    {
        if (_deviceHost == null || !_deviceHost.TryAcquire(out DeviceHost.Lease lease))
            return StorageBackend.Refresh(_storage, refreshSmartData);

        using (lease)
            return StorageBackend.Refresh(_storage, refreshSmartData, lease.Driver);
    }

    public override string GetReport()
    {
        var r = new StringBuilder();
        r.AppendLine("Storage");
        r.AppendLine();
        r.AppendLine($"Drive Name: {_storage.ProductName}");

        if (_storage.HealthStatus.HasValue)
        {
            r.AppendLine($"Health Status: {_storage.HealthStatus}");
        }

        if (_storage.HealthStatusReason != null)
        {
            r.AppendLine($"Health Status Reason:");
            r.AppendLine(_storage.HealthStatusReason);
        }

        r.AppendLine($"Revision: {_storage.ProductRevision}");
        r.AppendLine($"Bus type: {_storage.BusType}");

        r.AppendLine($"Controller information:");
        r.AppendLine($"  Service: {_storage.Controller.Service}"); // Important
        r.AppendLine($"  Vendor: 0x{_storage.Controller.VendorID:X4} ('{_storage.Controller.VendorName}')");
        r.AppendLine($"  Device: 0x{_storage.Controller.DeviceID:X4} ('{_storage.Controller.DeviceName}')");
        r.AppendLine($"  Family: {_storage.Controller.Family}");

        r.AppendLine($"Smart Attributes (Profile: '{_storage.SmartAttributeProfile}'):");
        r.AppendLine("  ID, Description, Value, Threshold");

        foreach (var attribute in _attributes)
        {
            r.AppendLine($"  {attribute.Id,3}, {attribute.Name,60}, {attribute.Value,18}, {attribute.Threshold,3}");
        }

        r.AppendLine();

        if (!_storage.IsDynamicDisk)
        {
            r.AppendLine("Partitions:");

            foreach (var partition in _storage.Partitions)
            {
                r.AppendLine($"  Partition #{partition.PartitionNumber}");

                if (partition.DriveLetter != null)
                {
                    r.AppendLine($"  Drive Letter: {partition.DriveLetter}");
                }

                if (partition.AvailableFreeSpaceBytes != null)
                {
                    r.AppendLine($"  Available Free Space: {partition.AvailableFreeSpaceBytes}");
                }

                r.AppendLine($"  Contains other OS: {partition.IsOtherOperatingSystemPartition}");
            }

            r.AppendLine();

            if (_storage.TotalPartitionFreeSpaceBytes != null)
            {
                r.AppendLine($"Total Free Size: {_storage.TotalPartitionFreeSpaceBytes}");
            }
        }

        r.AppendLine($"Total Size: {_storage.DiskSizeBytes}");
        _storageSpacesSensors?.AppendReport(r);
        _storage.ProbeTrace.ForEach(line => r.AppendLine($"Probe Trace: {line}"));

        return r.ToString();
    }

    public override void Traverse(IVisitor visitor)
    {
        foreach (ISensor sensor in Sensors)
            sensor.Accept(visitor);
    }

    /// <summary>
    /// Sets the Storage Spaces pool this disk is shown under, or <see langword="null" /> to show it at the top level.
    /// </summary>
    internal void SetParent(IHardware parent)
    {
        _parent = parent;
    }

    /// <summary>
    /// Marks a pool member whose disk has gone, so that it can stay under its pool until it comes back.
    /// </summary>
    internal void SetMissing()
    {
        _isMissing = true;
    }

    private void ClearDiskSensors()
    {
        foreach (ISensor sensor in _active)
        {
            if (sensor is Sensor diskSensor && _storageSpacesSensors?.Sensors.Contains(diskSensor) != true)
            {
                diskSensor.Value = null;
            }
        }
    }

    private static string GetID(StorageDisk disk)
    {
        switch (disk.TransportKind)
        {
            case StorageTransportKind.Ata:
                return "ata";
            case StorageTransportKind.Scsi:
                return "scsi";
            case StorageTransportKind.Nvme:
                return "nvme";
            case StorageTransportKind.Usb:
                return "usb";
            case StorageTransportKind.Sd:
                return "sd";
            case StorageTransportKind.Mmc:
                return "mmc";
            case StorageTransportKind.Raid:
                return "raid";
            case StorageTransportKind.Sas:
                return "sas";
            case StorageTransportKind.Ahci:
                return "ahci";
            case StorageTransportKind.Virtual:
                return "virtual";
            case StorageTransportKind.Unknown:
            default:
                return "disk";
        }
    }

    private static Identifier GetIdentifier(StorageDisk storage)
    {
        string id;

        if (storage.StorageDeviceNumber.HasValue)
        {
            id = storage.StorageDeviceNumber.Value.ToString();
        }
        else if (storage.Scsi.PathID.HasValue && storage.Scsi.TargetID.HasValue)
        {
            id = $"{storage.Scsi.PathID}::{storage.Scsi.TargetID}";
        }
        else if (!string.IsNullOrEmpty(storage.DevicePath))
        {
            id = storage.DevicePath;
        }
        else
        {
            id = "id_error";
        }

        return new Identifier(GetID(storage), id);
    }

    private void CreateAttributes()
    {
        _attributes.Clear();

        var attributes = _storage.SmartAttributes.Select(a => new SmartAttribute(a, null, 0, null));

        _attributes.AddRange(attributes.Where(a => a != null));
    }

    private void CreateSensors()
    {
        if (_storage.Temperature.HasValue)
        {
            AddSensor("Temperature", 0, false, SensorType.Temperature, s => s.Temperature.GetValueOrDefault());
        }

        // NVMe specific temperature sensors, if available
        TryAddTemperatureSensor(_storage, 1, false, 1, SmartTextKeys.GetAttributeNameKey(SmartTextKeys.TemperatureSensor1));
        TryAddTemperatureSensor(_storage, 2, false, 2, SmartTextKeys.GetAttributeNameKey(SmartTextKeys.TemperatureSensor2));
        TryAddTemperatureSensor(_storage, 3, false, 3, SmartTextKeys.GetAttributeNameKey(SmartTextKeys.TemperatureSensor3));
        TryAddTemperatureSensor(_storage, 4, false, 4, SmartTextKeys.GetAttributeNameKey(SmartTextKeys.TemperatureSensor4));
        TryAddTemperatureSensor(_storage, 5, false, 5, SmartTextKeys.GetAttributeNameKey(SmartTextKeys.TemperatureSensor5));
        TryAddTemperatureSensor(_storage, 6, false, 6, SmartTextKeys.GetAttributeNameKey(SmartTextKeys.TemperatureSensor6));
        TryAddTemperatureSensor(_storage, 7, false, 7, SmartTextKeys.GetAttributeNameKey(SmartTextKeys.TemperatureSensor7));
        TryAddTemperatureSensor(_storage, 8, false, 8, SmartTextKeys.GetAttributeNameKey(SmartTextKeys.TemperatureSensor8));

        if (_storage.TemperatureWarning.HasValue)
        {
            AddSensor("Warning Temperature", 10, false, SensorType.Temperature, s => s.TemperatureWarning.GetValueOrDefault());
        }

        if (_storage.TemperatureCritical.HasValue)
        {
            AddSensor("Critical Temperature", 11, false, SensorType.Temperature, s => s.TemperatureCritical.GetValueOrDefault());
        }

        if (_storage.Health.HasValue)
        {
            AddSensor("Life", 20, false, SensorType.Level, s => s.Health.GetValueOrDefault());
        }

        if (_storage.HostReads.HasValue)
        {
            AddSensor("Data Read", 21, false, SensorType.Data, s => s.HostReads.GetValueOrDefault());
        }

        if (_storage.HostWrites.HasValue)
        {
            AddSensor("Data Written", 22, false, SensorType.Data, s => s.HostWrites.GetValueOrDefault());
        }

        if (_storage.PowerOnCount.HasValue)
        {
            AddSensor("Power On Count", 23, false, SensorType.Factor, s => s.PowerOnCount.GetValueOrDefault());
        }

        if (_storage.PowerOnHours.HasValue)
        {
            AddSensor("Power On Hours", 24, false, SensorType.Factor, s => s.PowerOnHours.GetValueOrDefault());
        }

        if (_storage.SmartAttributeProfile == SmartAttributeProfile.NVMe)
        {
            AddSensor("Available Spare", 25, false, SensorType.Level, s => (s.SmartAttributes.FirstOrDefault(sae => sae.ID == 0xE2)?.CurrentValue).GetValueOrDefault());
            AddSensor("Available Spare Threshold", 26, false, SensorType.Level, s => (s.SmartAttributes.FirstOrDefault(sae => sae.ID == 0xE3)?.CurrentValue).GetValueOrDefault());
            AddSensor("Percentage Used", 27, false, SensorType.Level, s => (s.SmartAttributes.FirstOrDefault(sae => sae.ID == 0xE4)?.CurrentValue).GetValueOrDefault());
        }

        _usageSensor = new Sensor("Used Space", 30, SensorType.Load, this, _settings);
        _freeSpaceSensor = new Sensor("Free Space", 31, SensorType.Data, this, _settings);
        ToggleSpaceSensors();

        var totalSpaceSensor = new Sensor("Total Space", 32, SensorType.Data, this, _settings)
        {
            Value = _storage.DiskSizeBytes.GetValueOrDefault()
        };
        ActivateSensor(totalSpaceSensor);

        // A storage space's disk also shows the state of the space, and a pool member its state in the pool.
        _storageSpacesSensors = StorageSpacesDiskSensors.Create(this, _storage, _settings);
        if (_storageSpacesSensors != null)
        {
            foreach (Sensor sensor in _storageSpacesSensors.Sensors)
            {
                ActivateSensor(sensor);
            }
        }

        if (!Software.OperatingSystem.IsUnix)
        {
            _sensorDiskReadActivity = new Sensor("Read Activity", 51, SensorType.Load, this, _settings);
            ActivateSensor(_sensorDiskReadActivity);

            _sensorDiskWriteActivity = new Sensor("Write Activity", 52, SensorType.Load, this, _settings);
            ActivateSensor(_sensorDiskWriteActivity);

            _sensorDiskTotalActivity = new Sensor("Total Activity", 53, SensorType.Load, this, _settings);
            ActivateSensor(_sensorDiskTotalActivity);

            _sensorDiskReadRate = new Sensor("Read Rate", 54, SensorType.Throughput, this, _settings);
            ActivateSensor(_sensorDiskReadRate);

            _sensorDiskWriteRate = new Sensor("Write Rate", 55, SensorType.Throughput, this, _settings);
            ActivateSensor(_sensorDiskWriteRate);
        }

        AddSmartAttributeSensors();
    }

    private void TryAddTemperatureSensor(StorageDisk storage, int index, bool defaultHidden, int thermalSensorIndex, string smartTextKey)
    {
        var attr = storage.SmartAttributes.FirstOrDefault(a => a.TextKey == smartTextKey);

        if (attr != null && attr.RawValue > 0)
        {
            AddSensor($"Temperature #{thermalSensorIndex}", index, defaultHidden, SensorType.Temperature, s =>
            {
                var a = s.SmartAttributes.FirstOrDefault(a => a.TextKey == smartTextKey);
                if (a != null)
                {
                    return TemperatureConverter.KelvinToCelsius(a.RawValue);
                }

                return 0;
            });
        }
    }

    private void AddSensor(string name, int index, bool defaultHidden, SensorType sensorType, GetStorageDeviceSensorValue getValue)
    {
        var sensor = new StorageDeviceSensor(name, index, defaultHidden, sensorType, this, _settings, getValue);

        ActivateSensor(sensor);
        _sensors.Add(sensor);
    }

    private unsafe void UpdatePerformanceSensors()
    {
        if (Software.OperatingSystem.IsUnix)
            return;

        DISK_PERFORMANCE diskPerformance = new();

        using var handle = PInvoke.CreateFile(_storage.DevicePath,
                                              (uint)FileAccess.ReadWrite,
                                              FILE_SHARE_MODE.FILE_SHARE_READ | FILE_SHARE_MODE.FILE_SHARE_WRITE,
                                              null,
                                              FILE_CREATION_DISPOSITION.OPEN_EXISTING,
                                              FILE_FLAGS_AND_ATTRIBUTES.FILE_ATTRIBUTE_NORMAL,
                                              null);

        uint bytesReturned;
        if (!PInvoke.DeviceIoControl((HANDLE)handle.DangerousGetHandle(), PInvoke.IOCTL_DISK_PERFORMANCE, null, 0, &diskPerformance, (uint)sizeof(DISK_PERFORMANCE), &bytesReturned, null))
        {
            return;
        }

        _perfRead.Update(diskPerformance.ReadTime, diskPerformance.QueryTime);
        _perfWrite.Update(diskPerformance.WriteTime, diskPerformance.QueryTime);
        _perfTotal.Update(diskPerformance.IdleTime, diskPerformance.QueryTime);

        long readCount = diskPerformance.BytesRead;
        long readDiff = readCount - _lastReadCount;
        _lastReadCount = readCount;

        long writeCount = diskPerformance.BytesWritten;
        long writeDiff = writeCount - _lastWriteCount;
        _lastWriteCount = writeCount;

        long currentTime = Stopwatch.GetTimestamp();
        if (_lastTime != 0)
        {
            // The disk counters are totals, so the first sample only sets the baseline.
            _sensorDiskReadActivity.Value = (float)_perfRead.Result;
            _sensorDiskWriteActivity.Value = (float)_perfWrite.Result;
            _sensorDiskTotalActivity.Value = (float)(100 - _perfTotal.Result);

            double timeDeltaSeconds = (double)(currentTime - _lastTime) / Stopwatch.Frequency;

            if (timeDeltaSeconds > 0)
            {
                double writeSpeed = writeDiff / timeDeltaSeconds;
                _sensorDiskWriteRate.Value = (float)writeSpeed;

                double readSpeed = readDiff / timeDeltaSeconds;
                _sensorDiskReadRate.Value = (float)readSpeed;
            }
        }

        _lastTime = currentTime;
    }

    private void ToggleSpaceSensors()
    {
        if (!_storage.IsDynamicDisk && !_storage.Partitions.Any(p => p.IsOtherOperatingSystemPartition))
        {
            ActivateSensor(_usageSensor);
            ActivateSensor(_freeSpaceSensor);
        }
        else
        {
            DeactivateSensor(_usageSensor);
            DeactivateSensor(_freeSpaceSensor);
        }
    }

    private void UpdateSpaceSensors()
    {
        if (_storage.DiskSizeBytes > 0)
        {
            // Set sensor value
            _usageSensor.Value = 100.0f - (100.0f * _storage.TotalPartitionFreeSpaceBytes / _storage.DiskSizeBytes);
            _freeSpaceSensor.Value = _storage.TotalPartitionFreeSpaceBytes.GetValueOrDefault();
        }
        else
        {
            _usageSensor.Value = null;
            _freeSpaceSensor.Value = null;
        }
    }

    private void AddSmartAttributeSensors()
    {
        // Unique attributes by sensor- type and channel
        var attributes = Attributes.Where(sa => sa.SensorType.HasValue)
                                   .GroupBy(sa => new { sa.SensorType.Value, sa.SensorChannel })
                                   .Select(sa => sa.First());

        foreach (var attr in attributes)
        {
            AddSensor(attr.SensorName,
                      attr.SensorChannel,
                      attr.IsHiddenByDefault,
                      attr.SensorType.Value,
                      s => attr.Value);
        }
    }

    /// <summary>
    /// Helper to calculate the disk performance with base timestamps
    /// https://docs.microsoft.com/en-us/windows/win32/cimwin32prov/win32-perfrawdata
    /// </summary>
    private class PerformanceValue
    {
        public double Result { get; private set; }

        private long Time { get; set; }

        private long Value { get; set; }

        public void Update(long val, long valBase)
        {
            long diffValue = val - Value;
            long diffTime = valBase - Time;

            Value = val;
            Time = valBase;
            Result = 100.0 / diffTime * diffValue;

            // sometimes it is possible that diff_value > diff_timebase
            // limit result to 100%, this is because timing issues during read from pcie controller an latency between IO operation
            if (Result > 100)
                Result = 100;
        }
    }
}
