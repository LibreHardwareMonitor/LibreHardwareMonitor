// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System.Collections.Generic;
using System.Text;
using HidSharp;

namespace LibreHardwareMonitor.Hardware.Controller.Nzxt;

internal class NzxtGroup : IGroup
{
    private readonly List<IHardware> _hardware = new();
    private readonly StringBuilder _report = new();

    public NzxtGroup(ISettings settings)
    {
        _report.AppendLine("Nzxt Hardware");
        _report.AppendLine();

        foreach (HidDevice dev in DeviceList.Local.GetHidDevices(0x1e71))
        {
            string productName = dev.GetProductName();

            switch (dev.ProductID)
            {
                case 0x170E: // NZXT Kraken X (X42, X52, X62 or X72)
                    var krakenV2 = new KrakenV2(dev, settings);
                    _report.AppendLine($"Device name: {productName}");
                    _report.AppendLine($"Firmware version: {krakenV2.FirmwareVersion}");
                    _report.AppendLine($"{krakenV2.Status}");
                    _report.AppendLine();

                    if (krakenV2.IsValid)
                        _hardware.Add(krakenV2);

                    break;
                case 0x2007: // Kraken X3 original pid
                case 0x2014: // Kraken X3 new pid
                case 0x3008: // Kraken Z3
                case 0x300C: // Kraken 2023 elite
                case 0x300E: // Kraken 2023 standard
                case 0x3012: // Kraken elite v2
                case 0x3014: // Kraken Plus
                    // NZXT KrakenV3 Devices
                    var krakenV3 = new KrakenV3(dev, settings);
                    _report.AppendLine($"Device name: {productName}");
                    _report.AppendLine($"Firmware version: {krakenV3.FirmwareVersion}");
                    _report.AppendLine($"{krakenV3.Status}");
                    _report.AppendLine();

                    if (krakenV3.IsValid)
                        _hardware.Add(krakenV3);

                    break;
                case 0x2006: // Smart Device V2
                case 0x200D:
                case 0x200F:
                case 0x2009: // RGB & Fan Controller
                case 0x200E:
                case 0x2010:
                case 0x2011: // RGB & Fan Controller (six RGB channels)
                case 0x2019:
                case 0x201F:
                case 0x2020:
                    var controller = new SmartDeviceV2(dev, settings);
                    _report.AppendLine($"Device name: {productName}");
                    _report.AppendLine($"Fan controller initialized: {controller.IsValid}");
                    _report.AppendLine();

                    if (controller.IsValid)
                        _hardware.Add(controller);

                    break;
                case 0x1711:
                    var gridv3 = new GridV3(dev, settings);
                    _report.AppendLine($"Device name: {productName}");
                    _report.AppendLine($"Firmware version: {gridv3.FirmwareVersion}");
                    _report.AppendLine();

                    if (gridv3.IsValid)
                        _hardware.Add(gridv3);

                    break;
                default:
                    _report.AppendLine($"Unknown Hardware PID: {dev.ProductID} Name: {productName}");
                    _report.AppendLine();
                    break;
            }
        }

        if (_hardware.Count == 0)
        {
            _report.AppendLine("No Nzxt Hardware found.");
            _report.AppendLine();
        }
    }

    public IReadOnlyList<IHardware> Hardware => _hardware;

    public void Close()
    {
        foreach (IHardware iHardware in _hardware)
        {
            if (iHardware is Hardware hardware)
                hardware.Close();
        }
    }

    public string GetReport()
    {
        return _report.ToString();
    }
}
