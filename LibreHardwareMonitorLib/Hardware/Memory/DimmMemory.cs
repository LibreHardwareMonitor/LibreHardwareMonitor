// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// Partial Copyright (C) Michael Möller <mmoeller@openhardwaremonitor.org> and Contributors.
// All Rights Reserved.

using System;
using System.Collections.Generic;
using System.Globalization;
using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Memory.Hardware;
using BlackSharp.Hardware.Memory.Models;
using BlackSharpMemoryType = BlackSharp.Hardware.Memory.Enums.MemoryType;
using BlackSharpSensor = BlackSharp.Hardware.Abstractions.Interfaces.ISensor;
using BlackSharpSensorType = BlackSharp.Hardware.Abstractions.Enums.SensorType;

namespace LibreHardwareMonitor.Hardware.Memory;

internal sealed class DimmMemory : Hardware
{
    private const int FirstPmicSensorIndex = 200;
    private const int ReservedSensorIndicesPerPmic = 16;

    private readonly Dictionary<string, Sensor> _dynamicSensors = new();
    private readonly MemoryHardware _source;
    private readonly Dictionary<string, Sensor> _staticSensors = new();
    private int _nextDynamicSensorIndex = 100;
    private int _nextAdditionalTemperatureSensorIndex = 6;

    public DimmMemory(MemoryHardware source, ISettings settings) : base(source.Name,
                                                                        new Identifier("memory", "dimm", source.Snapshot.Location.SlotIndex.ToString()),
                                                                        settings)
    {
        _source = source;

        SynchronizeDynamicSensors();

        AddStaticSensors();
    }

    public override HardwareType HardwareType => HardwareType.Memory;

    public override IDictionary<string, string> Properties => new SortedDictionary<string, string>
    {
        ["Manufacturer"] = _source.Manufacturer ?? string.Empty,
        ["Model"] = _source.Model ?? string.Empty,
        ["Serial Number"] = _source.SerialNumber ?? string.Empty,
        ["Memory Type"] = _source.Snapshot.MemoryType.ToString(),
        ["SMBus Controller"] = _source.Snapshot.Location.SMBusControllerIndex.ToString(),
        ["SPD Address"] = $"0x{_source.Snapshot.Location.SPDAddress:X2}"
    };

    public override string GetReport() => _source.GetReport();

    public override void Update()
    {
        _source.Refresh();

        SynchronizeDynamicSensors();
    }

    private void SynchronizeDynamicSensors()
    {
        var seen = new HashSet<string>();

        foreach (var sourceSensor in _source.Sensors)
        {
            if (!TryMapSensorType(sourceSensor.SensorType, out SensorType sensorType))
            {
                continue;
            }

            if (!_dynamicSensors.TryGetValue(sourceSensor.ID, out Sensor sensor))
            {
                int index = GetSensorIndex(sourceSensor);
                if (index < 0)
                {
                    continue;
                }

                string name = sourceSensor.Name;
                string id = sourceSensor.ID;

                bool isPmicVoltageOutSensorID = (id.EndsWith("/31/08", StringComparison.Ordinal) || id.EndsWith("/31/09", StringComparison.Ordinal));

                if (sensorType == SensorType.Voltage && id.IndexOf("/PMIC/", StringComparison.Ordinal) >= 0 && isPmicVoltageOutSensorID)
                {
                    name = name.Replace("VOUT", "VOut");
                }

                sensor = new Sensor(name, index, sensorType, this, _settings);

                _dynamicSensors.Add(sourceSensor.ID, sensor);
            }

            seen.Add(sourceSensor.ID);
            sensor.Value = (float?)sourceSensor.Value;
            ActivateSensor(sensor);
        }

        foreach (KeyValuePair<string, Sensor> item in _dynamicSensors)
        {
            if (!seen.Contains(item.Key))
            {
                item.Value.Value = null;
                DeactivateSensor(item.Value);
            }
        }
    }

    private void AddStaticSensors()
    {
        foreach (var sourceInformation in _source.Information)
        {
            if (sourceInformation.InformationKind is not (HardwareInformationKind.Integer or HardwareInformationKind.Number))
            {
                continue;
            }

            string key = sourceInformation.ID.Substring(sourceInformation.ID.LastIndexOf('/') + 1);
            bool isCapacity = key == nameof(MemoryStaticData.CapacityGB);

            int index = isCapacity ? 50 : GetTimingSensorIndex(key);
            if (index < 0)
            {
                continue;
            }

            if (!_staticSensors.TryGetValue(sourceInformation.ID, out Sensor sensor))
            {
                SensorType sensorType = isCapacity ? SensorType.Data : SensorType.Timing;
                sensor = new Sensor(sourceInformation.Name, index, sensorType, this, _settings);

                _staticSensors.Add(sourceInformation.ID, sensor);
                ActivateSensor(sensor);
            }

            if (isCapacity)
            {
                sensor.Value = _source.Snapshot.StaticData.CapacityGB is double capacity
                    ? (float)DataUnitConverter.ToByte((decimal)capacity, DataUnit.GibiByte)
                    : null;
            }
            else if (float.TryParse(sourceInformation.RawValue, NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
            {
                sensor.Value = value;
            }
        }
    }

    private static int GetTimingSensorIndex(string key)
    {
        return key switch
        {
            nameof(HardwareTextKey.MinimumCycleTime) => 20,
            nameof(HardwareTextKey.MaximumCycleTime) => 21,
            nameof(HardwareTextKey.MinimumCASLatencyTime) => 22,
            nameof(HardwareTextKey.MinimumRASToCASDelayTime) => 23,
            nameof(HardwareTextKey.MinimumRowPrechargeDelayTime) => 24,
            nameof(HardwareTextKey.MinimumActiveToPrechargeDelayTime) => 25,
            nameof(HardwareTextKey.MinimumActiveToActiveRefreshDelayTime) => 26,
            nameof(HardwareTextKey.MinimumRefreshRecoveryDelayTime1) => 27,
            nameof(HardwareTextKey.MinimumRefreshRecoveryDelayTime2) => 28,
            nameof(HardwareTextKey.MinimumRefreshRecoveryDelayTime4) => 29,
            nameof(HardwareTextKey.MinimumFourActivateWindowTime) => 30,
            nameof(HardwareTextKey.MinimumActivateToActivateDelayDifferentBankGroup) => 31,
            nameof(HardwareTextKey.MinimumActivateToActivateDelaySameBankGroup) => 32,
            nameof(HardwareTextKey.MinimumCASToCASDelaySameBankGroup) => 33,
            nameof(HardwareTextKey.MinimumWriteRecoveryTime) => 34,
            nameof(HardwareTextKey.MinimumWriteToReadTimeDifferentBankGroup) => 35,
            nameof(HardwareTextKey.MinimumWriteToReadTimeSameBankGroup) => 36,
            nameof(HardwareTextKey.SameBankRefreshRecoveryTime) => 37,
            nameof(HardwareTextKey.NormalRefreshRecoveryTime3DSDifferentLogicalRank) => 38,
            nameof(HardwareTextKey.FineGranularityRefreshRecoveryTime3DSDifferentLogicalRank) => 39,
            nameof(HardwareTextKey.SameBankRefreshRecoveryTime3DSDifferentLogicalRank) => 40,
            nameof(HardwareTextKey.MediumTimeBase) => 41,
            nameof(HardwareTextKey.FineTimeBase) => 42,
            nameof(HardwareTextKey.MinimumActivateToActivateDelayTime) => 43,
            nameof(HardwareTextKey.MinimumRefreshRecoveryDelayTime) => 44,
            nameof(HardwareTextKey.MinimumWriteToReadTime) => 45,
            nameof(HardwareTextKey.MinimumReadToPrechargeTime) => 46,
            _ => -1
        };
    }

    private int GetSensorIndex(BlackSharpSensor sensor)
    {
        const string pmicPrefix = "/PMIC/";
        int pmicPrefixIndex = sensor.ID.LastIndexOf(pmicPrefix, StringComparison.Ordinal);

        if (pmicPrefixIndex >= 0)
        {
            return GetPmicSensorIndex(sensor.ID.Substring(pmicPrefixIndex + pmicPrefix.Length));
        }

        if (sensor.SensorType == BlackSharpSensorType.Temperature && sensor.ID.EndsWith("/Temperature", StringComparison.OrdinalIgnoreCase))
            return 0;

        if (sensor.SensorType != BlackSharpSensorType.Temperature)
            return _nextDynamicSensorIndex++;

        const string temperaturePrefix = "/Temperature/";
        int prefixIndex = sensor.ID.LastIndexOf(temperaturePrefix, StringComparison.Ordinal);

        if (prefixIndex < 0)
            return _nextAdditionalTemperatureSensorIndex++;

        return sensor.ID.Substring(prefixIndex + temperaturePrefix.Length) switch
        {
            "Resolution" => 1,
            "LowLimit" => 2,
            "HighLimit" => 3,
            "CriticalLimit" when _source.Snapshot.MemoryType != BlackSharpMemoryType.DDR5 => 4,
            "CriticalLowLimit" when _source.Snapshot.MemoryType == BlackSharpMemoryType.DDR5 => 4,
            "CriticalHighLimit" => 5,
            _ => _nextAdditionalTemperatureSensorIndex++
        };
    }

    private int GetPmicSensorIndex(string idSuffix)
    {
        var segments = idSuffix.Split('/');
        if (segments.Length != 3 || !ushort.TryParse(segments[0], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ushort address))
        {
            return -1;
        }

        int channelIndex = (segments[1], segments[2]) switch
        {
            ("31", "00") => 0, // VDD (SWA)
            ("31", "02") => 1, // VDDQ (SWB)
            ("31", "03") => 2, // VPP (SWC)
            ("31", "05") => 3, // VIN
            ("31", "08") => 4, // 1.8V VOUT
            ("31", "09") => 5, // 1.0V VOUT
            ("0C", "None") => 6, // Total power
            _ => -1
        };

        if (channelIndex < 0)
        {
            return -1;
        }

        foreach (var pmic in _source.Snapshot.Location.PMICLocations)
        {
            if (pmic.Address == address)
            {
                return FirstPmicSensorIndex + pmic.Index * ReservedSensorIndicesPerPmic + channelIndex;
            }
        }

        return -1;
    }

    private static bool TryMapSensorType(BlackSharpSensorType source, out SensorType target)
    {
        switch (source)
        {
            case BlackSharpSensorType.Voltage:
                target = SensorType.Voltage;
                return true;
            case BlackSharpSensorType.Current:
                target = SensorType.Current;
                return true;
            case BlackSharpSensorType.Power:
                target = SensorType.Power;
                return true;
            case BlackSharpSensorType.Temperature:
                target = SensorType.Temperature;
                return true;
            case BlackSharpSensorType.Clock:
                target = SensorType.Clock;
                return true;
            case BlackSharpSensorType.Load:
                target = SensorType.Load;
                return true;
            case BlackSharpSensorType.Data:
            case BlackSharpSensorType.Capacity:
                target = SensorType.Data;
                return true;
            case BlackSharpSensorType.Throughput:
                target = SensorType.Throughput;
                return true;
            case BlackSharpSensorType.Time:
                target = SensorType.TimeSpan;
                return true;
            case BlackSharpSensorType.Energy:
                target = SensorType.Energy;
                return true;
            default:
                target = default;
                return false;
        }
    }
}
