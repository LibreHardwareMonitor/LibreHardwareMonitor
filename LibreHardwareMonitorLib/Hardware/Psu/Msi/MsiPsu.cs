// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) 2024 demorfi<demorfi@gmail.com>
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System.Collections.Generic;
using System.Globalization;
using HidSharp;

namespace LibreHardwareMonitor.Hardware.Psu.Msi;

internal sealed class MsiPsu : Hardware
{
    private readonly HidDevice _device;
    private readonly bool _isAi1600Ts;
    private readonly List<PsuSensor> _sensors = [];

    public MsiPsu(HidDevice device, ISettings settings, int index)
        : base("MSI PSU", new Identifier("psu", "msi", index.ToString()), settings)
    {
        _device = device;
        _isAi1600Ts = device.ProductID == 0xAA6F;
        using HidStream stream = device.Open();
        UsbApi.FirmwareInfo fwInfo = UsbApi.FwInfo(stream);
        Name = $"{fwInfo.Vendor} {fwInfo.Product}";

        AddSensors(settings);
    }

    public override HardwareType HardwareType => HardwareType.Psu;

    public override void Update()
    {
        using HidStream stream = _device.Open();
        float[] info = _isAi1600Ts ? UsbApi.InfoListAi1600Ts(stream) : UsbApi.InfoList(stream);
        _sensors.ForEach(s => s.Update(info));
    }

    private void AddSensors(ISettings settings)
    {
        if (_isAi1600Ts)
        {
            AddAi1600TsSensors(settings);
            return;
        }

        int sensorIndex = 0;
        
        _sensors.Add(new PsuSensor("Case", sensorIndex++, SensorType.Fan, this, settings, UsbApi.IndexInfo.FAN_RPM));
        _sensors.Add(new PsuSensor("Case", sensorIndex++, SensorType.Temperature, this, settings, UsbApi.IndexInfo.TEMP));

        _sensors.Add(new PsuSensor("+12V", sensorIndex++, SensorType.Voltage, this, settings, UsbApi.IndexInfo.VOLTS_12));
        _sensors.Add(new PsuSensor("+12V", sensorIndex++, SensorType.Current, this, settings, UsbApi.IndexInfo.AMPS_12));

        _sensors.Add(new PsuSensor("+5V", sensorIndex++, SensorType.Voltage, this, settings, UsbApi.IndexInfo.VOLTS_5));
        _sensors.Add(new PsuSensor("+5V", sensorIndex++, SensorType.Current, this, settings, UsbApi.IndexInfo.AMPS_5));

        _sensors.Add(new PsuSensor("+3.3V", sensorIndex++, SensorType.Voltage, this, settings, UsbApi.IndexInfo.VOLTS_3V3));
        _sensors.Add(new PsuSensor("+3.3V", sensorIndex++, SensorType.Current, this, settings, UsbApi.IndexInfo.AMPS_3V3));

        _sensors.Add(new PsuSensor("PSU Efficiency", sensorIndex++, SensorType.Level, this, settings, UsbApi.IndexInfo.EFFICIENCY));
        _sensors.Add(new PsuSensor("PSU Out", sensorIndex++, SensorType.Power, this, settings, UsbApi.IndexInfo.PSU_OUT));
        _sensors.Add(new PsuSensor("Total Runtime", sensorIndex++, SensorType.TimeSpan, this, settings, UsbApi.IndexInfo.RUNTIME, true));
    }

    private void AddAi1600TsSensors(ISettings settings)
    {
        int sensorIndex = 0;
        _sensors.Add(new PsuSensor("Case", sensorIndex++, SensorType.Fan, this, settings, UsbApi.Ai1600TsIndexInfo.FAN_RPM));
        _sensors.Add(new PsuSensor("Case", sensorIndex++, SensorType.Temperature, this, settings, UsbApi.Ai1600TsIndexInfo.TEMP));

        _sensors.Add(new PsuSensor("+12V", sensorIndex++, SensorType.Voltage, this, settings, UsbApi.Ai1600TsIndexInfo.VOLTS_12));
        _sensors.Add(new PsuSensor("+12V", sensorIndex++, SensorType.Current, this, settings, UsbApi.Ai1600TsIndexInfo.CURRENT_12));
        _sensors.Add(new PsuSensor("+5V", sensorIndex++, SensorType.Voltage, this, settings, UsbApi.Ai1600TsIndexInfo.VOLTS_5));
        _sensors.Add(new PsuSensor("+5V", sensorIndex++, SensorType.Current, this, settings, UsbApi.Ai1600TsIndexInfo.CURRENT_5));
        _sensors.Add(new PsuSensor("+3.3V", sensorIndex++, SensorType.Voltage, this, settings, UsbApi.Ai1600TsIndexInfo.VOLTS_3V3));
        _sensors.Add(new PsuSensor("+3.3V", sensorIndex++, SensorType.Current, this, settings, UsbApi.Ai1600TsIndexInfo.CURRENT_3V3));

        _sensors.Add(new PsuSensor("PSU Efficiency", sensorIndex++, SensorType.Level, this, settings, UsbApi.Ai1600TsIndexInfo.EFFICIENCY));
        _sensors.Add(new PsuSensor("PSU Out", sensorIndex++, SensorType.Power, this, settings, UsbApi.Ai1600TsIndexInfo.PSU_OUT));

        for (int connector = 1; connector <= 2; connector++)
        {
            for (int pin = 1; pin <= 6; pin++)
            {
                int index = (int)UsbApi.Ai1600TsIndexInfo.CONNECTOR_1_PIN_1 + (connector - 1) * 6 + pin - 1;
                _sensors.Add(new PsuSensor($"+12V-2x6_{connector} Pin {pin}", sensorIndex++, SensorType.Current, this, settings, index));
            }
        }
    }

    private class PsuSensor : Sensor
    {
        private readonly int _index;

        public PsuSensor(string name, int index, SensorType type, MsiPsu hardware, ISettings settings, UsbApi.IndexInfo indexInfo, bool noHistory = false)
            : this(name, index, type, hardware, settings, (int)indexInfo, noHistory)
        { }

        public PsuSensor(string name, int index, SensorType type, MsiPsu hardware, ISettings settings, UsbApi.Ai1600TsIndexInfo indexInfo, bool noHistory = false)
            : this(name, index, type, hardware, settings, (int)indexInfo, noHistory)
        { }

        public PsuSensor(string name, int index, SensorType type, MsiPsu hardware, ISettings settings, int indexInfo, bool noHistory = false)
            : base(name, index, false, type, hardware, null, settings, noHistory)
        {
            _index = indexInfo;
            hardware.ActivateSensor(this);
        }

        public void Update(float[] info)
        {
            Value = info[_index];
        }
    }
}
