// SPDX-License-Identifier: MPL-2.0
// Adapted from: https://github.com/Blacktempel/BlackSharp.Hardware/tree/master/BlackSharp.Hardware.PSU

// Copyright (C) 2024 demorfi<demorfi@gmail.com>
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HidSharp;

namespace LibreHardwareMonitor.Hardware.Psu.Msi;

/// <summary>
/// Publishes MSI PSU sensors.
/// </summary>
internal sealed class MsiPsu : Hardware
{
    /// <summary>
    /// Contains the number of separate 12 V rails in the standard layout.
    /// </summary>
    private const int Individual12VRailCount = 5;

    /// <summary>
    /// Contains the number of power pins on each 12V-2x6 connector.
    /// </summary>
    private const int PinsPerConnector = 6;

    /// <summary>
    /// Contains the number of monitored 12V-2x6 connectors.
    /// </summary>
    private const int ConnectorCount = 2;

    /// <summary>
    /// Lists the common rail labels in normalized decoder order.
    /// </summary>
    private static readonly string[] _commonRailNames = { "+12V", "+5V", "+3.3V" };

    /// <summary>
    /// Serializes sensor updates and closure for this PSU.
    /// </summary>
    private readonly object _sync = new();

    /// <summary>
    /// Contains the PSU's report protocol.
    /// </summary>
    private readonly MsiPsuProtocol _protocol;

    /// <summary>
    /// Contains the selected telemetry packet layout.
    /// </summary>
    private readonly MsiPsuVariant _variant;

    /// <summary>
    /// Contains the device's USB product identifier.
    /// </summary>
    private readonly int _productID;

    /// <summary>
    /// Contains the reported or catalogue model name.
    /// </summary>
    private readonly string _model;

    /// <summary>
    /// Maps decoded measurement keys to persistent sensor instances.
    /// </summary>
    private readonly Dictionary<MsiPsuSensorKey, Sensor> _sensors = new();

    /// <summary>
    /// Contains the successfully decoded values from the latest request batch.
    /// </summary>
    private readonly Dictionary<MsiPsuSensorKey, float> _readings = new();

    /// <summary>
    /// Records whether the hardware has been closed.
    /// </summary>
    private bool _closed;

    /// <summary>
    /// Reads the model and registers sensors for a supported MSI PSU.
    /// </summary>
    /// <param name="device">The PSU's HID endpoint.</param>
    /// <param name="settings">The sensor settings store.</param>
    /// <param name="index">The PSU's index in the MSI group.</param>
    public MsiPsu(HidDevice device, ISettings settings, int index)
        : this(new HidSharpMsiPsuTransport(device), device.ProductID, settings, index)
    {
    }

    /// <summary>
    /// Reads the model through the supplied transport and registers the selected layout's sensors.
    /// </summary>
    /// <param name="transport">The PSU report transport.</param>
    /// <param name="productID">The USB product identifier.</param>
    /// <param name="settings">The sensor settings store.</param>
    /// <param name="index">The PSU's index in the MSI group.</param>
    /// <exception cref="InvalidDataException">The product's telemetry layout could not be identified.</exception>
    internal MsiPsu(IMsiPsuTransport transport, int productID, ISettings settings, int index)
        : base("MSI PSU", new Identifier("psu", "msi", index.ToString(CultureInfo.InvariantCulture)), settings)
    {
        _protocol = new MsiPsuProtocol(transport);
        _productID = productID;
        _protocol.TryReadModel(out string model);

        MsiPsuVariant? variant = MsiPsuCatalogue.ResolveVariant(productID, model);

        if (!variant.HasValue)
        {
            throw new InvalidDataException("The MSI PSU telemetry layout could not be identified.");
        }

        _variant = variant.Value;
        _model = string.IsNullOrWhiteSpace(model) ? MsiPsuCatalogue.GetModelName(productID) : model;

        Name = _model.StartsWith("MSI ", StringComparison.OrdinalIgnoreCase) ? _model : "MSI " + _model;

        AddSensors(settings);
    }

    /// <inheritdoc />
    public override HardwareType HardwareType => HardwareType.Psu;

    /// <inheritdoc />
    public override void Update()
    {
        lock (_sync)
        {
            if (_closed)
            {
                return;
            }

            _protocol.Update(_variant, _readings);

            // Apply this batch's readings to each registered sensor.
            foreach (var entry in _sensors)
            {
                entry.Value.Value = _readings.TryGetValue(entry.Key, out float value) ? value : null;
            }
        }
    }

    /// <inheritdoc />
    public override void Close()
    {
        lock (_sync)
        {
            if (_closed)
            {
                return;
            }

            _closed = true;
            base.Close();
        }
    }

    /// <inheritdoc />
    public override string GetReport()
    {
        StringBuilder report = new();
        report.AppendLine("MSI PSU");
        report.AppendLine();
        report.AppendLine("Model: " + _model);
        report.AppendLine("USB VID: 0x" + MsiPsuCatalogue.VendorID.ToString("X4", CultureInfo.InvariantCulture));
        report.AppendLine("USB PID: 0x" + _productID.ToString("X4", CultureInfo.InvariantCulture));
        report.AppendLine("Telemetry layout: " + _variant);
        report.AppendLine();

        return report.ToString();
    }

    /// <summary>
    /// Registers the common measurements and the selected layout's additional channels.
    /// </summary>
    /// <param name="settings">The sensor settings store.</param>
    private void AddSensors(ISettings settings)
    {
        int index = 0;

        // These eleven indices identify the measurements already exposed by the MSI group.
        AddSensor("Case", SensorType.Fan, MsiPsuSensorKind.FanSpeed, ref index, settings);
        AddSensor("Case", SensorType.Temperature, MsiPsuSensorKind.Temperature, ref index, settings);

        AddSensor("+12V", SensorType.Voltage, MsiPsuSensorKind.RailVoltage, ref index, settings, MsiPsuDecoder.Total12VRailIndex);
        AddSensor("+12V", SensorType.Current, MsiPsuSensorKind.RailCurrent, ref index, settings, MsiPsuDecoder.Total12VRailIndex);

        AddSensor("+5V", SensorType.Voltage, MsiPsuSensorKind.RailVoltage, ref index, settings, MsiPsuDecoder.Rail5VIndex);
        AddSensor("+5V", SensorType.Current, MsiPsuSensorKind.RailCurrent, ref index, settings, MsiPsuDecoder.Rail5VIndex);

        AddSensor("+3.3V", SensorType.Voltage, MsiPsuSensorKind.RailVoltage, ref index, settings, MsiPsuDecoder.Rail3V3Index);
        AddSensor("+3.3V", SensorType.Current, MsiPsuSensorKind.RailCurrent, ref index, settings, MsiPsuDecoder.Rail3V3Index);

        AddSensor("PSU Efficiency", SensorType.Level, MsiPsuSensorKind.Efficiency, ref index, settings);
        AddSensor("PSU Out", SensorType.Power, MsiPsuSensorKind.OutputPower, ref index, settings);

        AddSensor("Total Runtime", SensorType.TimeSpan, MsiPsuSensorKind.TotalRuntime, ref index, settings, disableHistory: true);
        AddSensor("Input Voltage", SensorType.Voltage, MsiPsuSensorKind.InputVoltage, ref index, settings);
        AddSensor("Estimated Input Power", SensorType.Power, MsiPsuSensorKind.EstimatedInputPower, ref index, settings);

        // Register calculated power for each of the three common output rails.
        for (int rail = 0; rail < _commonRailNames.Length; ++rail)
        {
            AddSensor(_commonRailNames[rail], SensorType.Power, MsiPsuSensorKind.RailPower,
                ref index, settings, MsiPsuDecoder.Total12VRailIndex + rail);
        }

        if (_variant == MsiPsuVariant.Standard)
        {
            // Register voltage, current and calculated power for each separate 12 V rail.
            for (int rail = 0; rail < Individual12VRailCount; ++rail)
            {
                string name = "+12V" + (rail + 1).ToString(CultureInfo.InvariantCulture);

                AddSensor(name, SensorType.Voltage, MsiPsuSensorKind.RailVoltage, ref index, settings, rail);
                AddSensor(name, SensorType.Current, MsiPsuSensorKind.RailCurrent, ref index, settings, rail);
                AddSensor(name, SensorType.Power, MsiPsuSensorKind.RailPower, ref index, settings, rail);
            }
        }
        else if (_variant == MsiPsuVariant.TS)
        {
            AddTSSensors(settings, ref index);
        }
    }

    /// <summary>
    /// Registers TS pin currents, runtime, fan telemetry and protection states.
    /// </summary>
    /// <param name="settings">The sensor settings store.</param>
    /// <param name="index">The next sensor index.</param>
    private void AddTSSensors(ISettings settings, ref int index)
    {
        AddSensor("Session Runtime", SensorType.TimeSpan, MsiPsuSensorKind.SessionRuntime, ref index, settings, disableHistory: true);

        AddSensor("Fan Actual Duty", SensorType.Level, MsiPsuSensorKind.FanDuty, ref index, settings);
        AddSensor("Fan Calculated Duty", SensorType.Level, MsiPsuSensorKind.FanCalculatedDuty, ref index, settings);
        AddSensor("Fan Requested Duty", SensorType.Level, MsiPsuSensorKind.FanRequestedDuty, ref index, settings);
        AddSensor("Fan Mode Code", SensorType.Factor, MsiPsuSensorKind.FanMode, ref index, settings);
        AddSensor("Zero Fan Mode", SensorType.Factor, MsiPsuSensorKind.ZeroFanMode, ref index, settings);

        // Register the overcurrent state of each common output rail.
        for (int rail = 0; rail < _commonRailNames.Length; ++rail)
        {
            AddSensor(_commonRailNames[rail] + " Overcurrent", SensorType.Factor,
                MsiPsuSensorKind.RailOvercurrent, ref index, settings, rail);
        }

        // Register the status and individual pin measurements for both connectors.
        for (int connector = 0; connector < ConnectorCount; ++connector)
        {
            string connectorName = "+12V-2x6_" + (connector + 1).ToString(CultureInfo.InvariantCulture);

            AddSensor(connectorName + " Safeguard Status Code", SensorType.Factor,
                MsiPsuSensorKind.ConnectorStatus, ref index, settings, connector);

            // Register current and overcurrent state for each power pin on this connector.
            for (int pin = 0; pin < PinsPerConnector; ++pin)
            {
                string pinName = connectorName + " Pin " + (pin + 1).ToString(CultureInfo.InvariantCulture);
                int channel = connector * PinsPerConnector + pin;

                AddSensor(pinName, SensorType.Current, MsiPsuSensorKind.PinCurrent, ref index, settings, channel);
                AddSensor(pinName + " Overcurrent", SensorType.Factor, MsiPsuSensorKind.PinOvercurrent, ref index, settings, channel);
            }
        }

        AddSensor("Power Limit Exceeded", SensorType.Factor, MsiPsuSensorKind.OverPower, ref index, settings);
        AddSensor("Temperature Limit Exceeded", SensorType.Factor, MsiPsuSensorKind.OverTemperature, ref index, settings);
        AddSensor("Fan Failure", SensorType.Factor, MsiPsuSensorKind.FanFailure, ref index, settings);
    }

    /// <summary>
    /// Creates an active sensor associated with a decoded measurement key.
    /// </summary>
    /// <param name="name">The default sensor name.</param>
    /// <param name="type">The sensor type and its display unit.</param>
    /// <param name="kind">The decoded measurement kind.</param>
    /// <param name="index">The next persistent sensor index.</param>
    /// <param name="settings">The sensor settings store.</param>
    /// <param name="channel">The zero-based measurement channel.</param>
    /// <param name="disableHistory">Whether to disable min/max tracking and history.</param>
    private void AddSensor(string name, SensorType type, MsiPsuSensorKind kind, ref int index,
        ISettings settings, int channel = 0, bool disableHistory = false)
    {
        Sensor sensor = new(name, index++, false, type, this, null, settings, disableHistory);

        _sensors.Add(new MsiPsuSensorKey(kind, channel), sensor);
        ActivateSensor(sensor);
    }
}
