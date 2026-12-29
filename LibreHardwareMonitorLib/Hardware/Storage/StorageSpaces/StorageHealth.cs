// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

namespace LibreHardwareMonitor.Hardware.Storage.StorageSpaces;

/// <summary>
/// Health of a storage pool, space or disk. Cast the value of a <see cref="SensorType.Health"/>
/// sensor to this to interpret it. The sensor has no value when the health is unknown.
/// </summary>
public enum StorageHealth
{
    Healthy = 0,
    Warning = 1,
    Critical = 2
}
