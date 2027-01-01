// This Source Code Form is subject to the terms of the GNU Public License, v. 2.0.
// Copyright (C) 2024 demorfi<demorfi@gmail.com>
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BlackSharp.Core.Extensions;
using HidSharp;

namespace LibreHardwareMonitor.Hardware.Psu.Msi;

/// <summary>
/// Discovers the supported MSI PSU HID endpoints.
/// </summary>
public class MsiPsuGroup : IGroup
{
    /// <summary>
    /// Contains the successfully initialized MSI power supplies.
    /// </summary>
    private readonly List<IHardware> _hardware = new();

    /// <summary>
    /// Contains device identities and initialization failures from discovery.
    /// </summary>
    private readonly StringBuilder _report = new();

    /// <summary>
    /// Enumerates supported MSI power supplies and records their model information.
    /// </summary>
    /// <param name="settings">The sensor settings store.</param>
    public MsiPsuGroup(ISettings settings)
    {
        _report.AppendLine("MSI Ai series PSU Hardware");
        _report.AppendLine();

        // Create hardware for each supported MSI PSU endpoint.
        foreach (HidDevice device in DeviceList.Local.GetHidDevices(MsiPsuCatalogue.VendorID))
        {
            if (!MsiPsuCatalogue.IsSupported(device.ProductID))
            {
                continue;
            }

            try
            {
                MsiPsu hardware = new(device, settings, _hardware.Count);
                _hardware.Add(hardware);

                _report.Append(hardware.GetReport());
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or TimeoutException or NotSupportedException)
            {
                _report.AppendLine("MSI PSU initialization failed.");
                _report.AppendLine("USB PID: 0x" + device.ProductID.ToString("X4", CultureInfo.InvariantCulture));
                _report.AppendLine("Device path: " + device.DevicePath);

                _report.AppendLine(exception.FullExceptionString());
                _report.AppendLine();
            }
        }

        if (_hardware.Count == 0)
        {
            _report.AppendLine("No MSI PSU Hardware found.");
            _report.AppendLine();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<IHardware> Hardware => _hardware;

    /// <inheritdoc />
    public void Close()
    {
        // Close each initialized hardware instance in this group.
        foreach (IHardware item in _hardware)
        {
            if (item is Hardware hardware)
            {
                hardware.Close();
            }
        }
    }

    /// <inheritdoc />
    public string GetReport()
    {
        return _report.ToString();
    }
}
