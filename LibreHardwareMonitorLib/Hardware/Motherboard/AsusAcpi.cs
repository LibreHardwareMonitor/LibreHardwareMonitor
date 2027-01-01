// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;

namespace LibreHardwareMonitor.Hardware.Motherboard;

internal sealed class AsusAcpi : Hardware
{
    // On the UX582ZW, THRM._TMP calls RTMP, which reads the EC's ECPU field.
    // THRM is not necessarily a CPU temperature on other boards.
    private const string Query = "SELECT HighPrecisionTemperature FROM Win32_PerfFormattedData_Counters_ThermalZoneInformation " +
                                 @"WHERE Name = '\\_TZ.THRM'";

    private readonly Sensor _cpuTemperature;
    private readonly Stopwatch _lastRead = Stopwatch.StartNew();

    private AsusAcpi(Motherboard motherboard, ISettings settings, float temperature)
        : base("ASUS ACPI", new Identifier(motherboard.Identifier, "acpi"), settings)
    {
        Parent = motherboard;
        _cpuTemperature = new Sensor("CPU (ACPI)", 0, SensorType.Temperature, this, settings)
        {
            Value = temperature
        };

        ActivateSensor(_cpuTemperature);
    }

    public override HardwareType HardwareType => HardwareType.EmbeddedController;

    public override IHardware Parent { get; }

    public static AsusAcpi Create(Motherboard motherboard, ISettings settings)
    {
        BaseBoardInformation board = motherboard.SMBios.Board;

        if (Environment.OSVersion.Platform != PlatformID.Win32NT || board == null ||
            !string.Equals(board.ManufacturerName, "ASUSTeK COMPUTER INC.", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(board.ProductName, "UX582ZW", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return ReadTemperature() is float temperature
            ? new AsusAcpi(motherboard, settings, temperature)
            : null;
    }

    public override void Update()
    {
        // Avoid polling the formatted WMI counter more than once a second.
        if (_lastRead.ElapsedMilliseconds < 1000)
        {
            return;
        }

        _lastRead.Restart();
        _cpuTemperature.Value = ReadTemperature();
    }

    private static float? ReadTemperature()
    {
        try
        {
            using ManagementObjectSearcher searcher = new(@"root\CIMV2", Query);
            searcher.Options.Timeout = TimeSpan.FromSeconds(1);

            using ManagementObjectCollection zones = searcher.Get();
            foreach (ManagementObject zone in zones)
            {
                using (zone)
                {
                    if (zone["HighPrecisionTemperature"] is uint value)
                    {
                        return ToCelsius(value);
                    }
                }
            }
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException)
        {
            // The thermal zone or its WMI provider may be unavailable.
        }

        return null;
    }

    private static float? ToCelsius(uint value)
    {
        // The firmware's KELV method encodes 0 °C as 2732 tenths of a kelvin.
        const uint zeroCelsius = 2732;

        return value is > zeroCelsius and <= zeroCelsius + 1500
            ? (value - zeroCelsius) / 10f
            : null;
    }
}
