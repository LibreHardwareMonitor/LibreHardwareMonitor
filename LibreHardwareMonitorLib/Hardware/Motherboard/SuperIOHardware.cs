// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// Partial Copyright (C) Michael Möller <mmoeller@openhardwaremonitor.org> and Contributors.
// All Rights Reserved.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using LibreHardwareMonitor.Hardware.Motherboard.Lpc;

namespace LibreHardwareMonitor.Hardware.Motherboard;

internal sealed class SuperIOHardware : Hardware
{
    private readonly List<Sensor> _controls = [];
    private readonly List<Sensor> _fans = [];
    private readonly Motherboard _motherboard;

    private readonly UpdateDelegate _postUpdate;
    private readonly ReadValueDelegate _readControl;
    private readonly ReadValueDelegate _readFan;
    private readonly ReadValueDelegate _readTemperature;
    private readonly ReadValueDelegate _readVoltage;

    private readonly ISuperIO _superIO;
    private readonly List<Sensor> _temperatures = [];
    private readonly List<Sensor> _voltages = [];

    public SuperIOHardware(Motherboard motherboard, ISuperIO superIO, Manufacturer manufacturer, Model model, ISettings settings, int index)
        : base(ChipName.GetName(superIO.Chip), new Identifier("lpc", superIO.Chip.ToString().ToLowerInvariant(), index.ToString()), settings)
    {
        _motherboard = motherboard;
        _superIO = superIO;

        GetBoardSpecificConfiguration(superIO,
                                      manufacturer,
                                      model,
                                      index,
                                      out IList<Voltage> v,
                                      out IList<Temperature> t,
                                      out IList<Fan> f,
                                      out IList<Control> c,
                                      out _readVoltage,
                                      out _readTemperature,
                                      out _readFan,
                                      out _readControl,
                                      out _postUpdate,
                                      out _);

        CreateVoltageSensors(superIO, settings, v);
        CreateTemperatureSensors(superIO, settings, t);
        CreateFanSensors(superIO, settings, f);
        CreateControlSensors(superIO, settings, c);
    }

    public override HardwareType HardwareType
    {
        get { return HardwareType.SuperIO; }
    }

    public override IHardware Parent
    {
        get { return _motherboard; }
    }

    private void CreateControlSensors(ISuperIO superIO, ISettings settings, IList<Control> c)
    {
        foreach (Control ctrl in c)
        {
            int index = ctrl.Index;
            if (index < superIO.Controls.Length)
            {
                Sensor sensor = new(ctrl.Name, index, SensorType.Control, this, settings);
                LibreHardwareMonitor.Hardware.Control control = new(sensor, settings, 0, 100);
                control.ControlModeChanged += cc =>
                {
                    switch (cc.ControlMode)
                    {
                        case ControlMode.Undefined:
                            return;
                        case ControlMode.Default:
                            superIO.SetControl(index, null);
                            break;
                        case ControlMode.Software:
                            superIO.SetControl(index, GetSoftwareValueAsByte(cc));
                            break;
                        default:
                            return;
                    }
                };

                control.SoftwareControlValueChanged += cc =>
                {
                    if (cc.ControlMode == ControlMode.Software)
                        superIO.SetControl(index, GetSoftwareValueAsByte(cc));
                };

                switch (control.ControlMode)
                {
                    case ControlMode.Undefined:
                        break;
                    case ControlMode.Default:
                        superIO.SetControl(index, null);
                        break;
                    case ControlMode.Software:
                        superIO.SetControl(index, GetSoftwareValueAsByte(control));
                        break;
                }

                sensor.Control = control;
                _controls.Add(sensor);
                ActivateSensor(sensor);
            }
        }
    }

    private static byte GetSoftwareValueAsByte(LibreHardwareMonitor.Hardware.Control control)
    {
        const float percentToByteRatio = 2.55f;
        float value = control.SoftwareValue * percentToByteRatio;
        return (byte)value;
    }

    private void CreateFanSensors(ISuperIO superIO, ISettings settings, IList<Fan> f)
    {
        foreach (Fan fan in f)
        {
            if (fan.Index < superIO.Fans.Length)
            {
                Sensor sensor = new(fan.Name, fan.Index, SensorType.Fan, this, settings);
                _fans.Add(sensor);
            }
        }
    }

    private void CreateTemperatureSensors(ISuperIO superIO, ISettings settings, IList<Temperature> t)
    {
        foreach (Temperature temperature in t)
        {
            if (temperature.Index < superIO.Temperatures.Length)
            {
                Sensor sensor = new(temperature.Name,
                                    temperature.Index,
                                    SensorType.Temperature,
                                    this,
                                    [new ParameterDescription("Offset [°C]", "Temperature offset.", 0)],
                                    settings);

                _temperatures.Add(sensor);
            }
        }
    }

    private void CreateVoltageSensors(ISuperIO superIO, ISettings settings, IList<Voltage> v)
    {
        const string formula = "Voltage = value + (value - Vf) * Ri / Rf.";
        foreach (Voltage voltage in v)
        {
            if (voltage.Index < superIO.Voltages.Length)
            {
                Sensor sensor = new(voltage.Name,
                                    voltage.Index,
                                    voltage.Hidden,
                                    SensorType.Voltage,
                                    this,
                                    [
                                        new ParameterDescription("Ri [kΩ]", "Input resistance.\n" + formula, voltage.Ri),
                                        new ParameterDescription("Rf [kΩ]", "Reference resistance.\n" + formula, voltage.Rf),
                                        new ParameterDescription("Vf [V]", "Reference voltage.\n" + formula, voltage.Vf)
                                    ],
                                    settings);

                _voltages.Add(sensor);
            }
        }
    }

    private static void GetBoardSpecificConfiguration
    (
        ISuperIO superIO,
        Manufacturer manufacturer,
        Model model,
        int superIOIndex,
        out IList<Voltage> v,
        out IList<Temperature> t,
        out IList<Fan> f,
        out IList<Control> c,
        out ReadValueDelegate readVoltage,
        out ReadValueDelegate readTemperature,
        out ReadValueDelegate readFan,
        out ReadValueDelegate readControl,
        out UpdateDelegate postUpdate,
        out Mutex mutex)
    {
        readVoltage = index => superIO.Voltages[index];
        readTemperature = index => superIO.Temperatures[index];
        readFan = index => superIO.Fans[index];
        readControl = index => superIO.Controls[index];

        postUpdate = () => { };
        mutex = null;

        v = new List<Voltage>();
        t = new List<Temperature>();
        f = new List<Fan>();
        c = new List<Control>();

        switch (superIO.Chip)
        {
            case Chip.IT8705F:
            case Chip.IT8712F:
            case Chip.IT8716F:
            case Chip.IT8718F:
            case Chip.IT8720F:
            case Chip.IT8726F:
                GetIteConfigurationsA(superIO, manufacturer, model, v, t, f, c, ref readFan, ref postUpdate, ref mutex);
                break;

            case Chip.IT8613E:
            case Chip.IT8620E:
            case Chip.IT8625E:
            case Chip.IT8628E:
            case Chip.IT8631E:
            case Chip.IT8638E:
            case Chip.IT8655E:
            case Chip.IT8665E:
            case Chip.IT8686E:
            case Chip.IT8688E:
            case Chip.IT8689E:
            case Chip.IT8721F:
            case Chip.IT8728F:
            case Chip.IT8771E:
            case Chip.IT8772E:
            case Chip.IT8696E:
                GetIteConfigurationsB(superIO, manufacturer, model, v, t, f, c);
                break;

            case Chip.IT87952E:
            case Chip.IT8792E:
            case Chip.IT8790E:
                GetIteConfigurationsC(superIO, manufacturer, model, v, t, f, c);
                break;

            case Chip.F71858:
                v.Add(new Voltage("VCC3V", 0, 150, 150));
                v.Add(new Voltage("VSB3V", 1, 150, 150));
                v.Add(new Voltage("Battery", 2, 150, 150));

                for (int i = 0; i < superIO.Temperatures.Length; i++)
                    t.Add(new Temperature("Temperature #" + (i + 1), i));

                for (int i = 0; i < superIO.Fans.Length; i++)
                    f.Add(new Fan("Fan #" + (i + 1), i));

                break;

            case Chip.F71808E:
            case Chip.F71862:
            case Chip.F71869:
            case Chip.F71869A:
            case Chip.F71882:
            case Chip.F71889AD:
            case Chip.F71889ED:
            case Chip.F71889F:
                GetFintekConfiguration(superIO, manufacturer, model, v, t, f, c);
                break;

            case Chip.W83627EHF:
                GetWinbondConfigurationEhf(manufacturer, model, v, t, f, c);
                break;

            case Chip.W83627DHG:
            case Chip.W83627DHGP:
            case Chip.W83667HG:
            case Chip.W83667HGB:
                GetWinbondConfigurationHg(manufacturer, model, v, t, f, c);
                break;

            case Chip.W83627HF:
                v.Add(new Voltage("Vcore", 0));
                v.Add(new Voltage("Voltage #2", 1, true));
                v.Add(new Voltage("Voltage #3", 2, true));
                v.Add(new Voltage("AVCC", 3, 34, 51));
                v.Add(new Voltage("Voltage #5", 4, true));
                v.Add(new Voltage("+5VSB", 5, 34, 51));
                v.Add(new Voltage("CMOS Battery", 6));
                t.Add(new Temperature("CPU", 0));
                t.Add(new Temperature("Auxiliary", 1));
                t.Add(new Temperature("System", 2));
                f.Add(new Fan("System Fan", 0));
                f.Add(new Fan("CPU Fan", 1));
                f.Add(new Fan("Auxiliary Fan", 2));
                c.Add(new Control("Fan 1", 0));
                c.Add(new Control("Fan 2", 1));
                break;

            case Chip.W83627THF:
            case Chip.W83687THF:
                v.Add(new Voltage("Vcore", 0));
                v.Add(new Voltage("Voltage #2", 1, true));
                v.Add(new Voltage("Voltage #3", 2, true));
                v.Add(new Voltage("AVCC", 3, 34, 51));
                v.Add(new Voltage("Voltage #5", 4, true));
                v.Add(new Voltage("+5VSB", 5, 34, 51));
                v.Add(new Voltage("CMOS Battery", 6));
                t.Add(new Temperature("CPU", 0));
                t.Add(new Temperature("Auxiliary", 1));
                t.Add(new Temperature("System", 2));
                f.Add(new Fan("System Fan", 0));
                f.Add(new Fan("CPU Fan", 1));
                f.Add(new Fan("Auxiliary Fan", 2));
                c.Add(new Control("System Fan", 0));
                c.Add(new Control("CPU Fan", 1));
                c.Add(new Control("Auxiliary Fan", 2));
                break;

            case Chip.NCT5585D:
                switch (manufacturer)
                {
                    case Manufacturer.ASRock when model == Model.X870E_NOVA_WIFI:
                        // Voltages
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DRAM", 1));
                        v.Add(new Voltage("+3.3V (AVCC)", 2, 34, 34));
                        v.Add(new Voltage("+3.3V (3VCC)", 3, 34, 34));
                        v.Add(new Voltage("VDD Misc", 4));
                        v.Add(new Voltage("3VSB", 7, 34, 34));
                        v.Add(new Voltage("VBat", 8, 34, 34));
                        v.Add(new Voltage("Voltage #2", 12));
                        v.Add(new Voltage("Voltage #3", 13));
                        v.Add(new Voltage("Voltage #7", 14));
                        v.Add(new Voltage("Voltage #9", 15));

                        // Temperatures
                        t.Add(new Temperature("MOS", 1));
                        t.Add(new Temperature("CPU (PECI)", 2));
                        t.Add(new Temperature("Auxiliary 3", 3)); // AUXTIN3

                        // Fans
                        f.Add(new Fan("MOS Fan", 1));

                        // Controls
                        c.Add(new Control("MOS Fan", 1));
                        break;
                }
                break;

            case Chip.NCT6771F:
            case Chip.NCT6776F:
                GetNuvotonConfigurationF(superIO, manufacturer, model, v, t, f, c);
                break;

            case Chip.NCT610XD:
                switch (manufacturer)
                {
                    case Manufacturer.Supermicro when model == Model.X11SWN_E:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+12V", 1, 94, 10.25f));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("3VCC", 3, 34, 34));
                        v.Add(new Voltage("+5V", 4, 14, 8.2f));
                        v.Add(new Voltage("VDIMM", 5));
                        v.Add(new Voltage("3VSB", 6, 34, 34));
                        v.Add(new Voltage("VBat", 7, 34, 34));
                        t.Add(new Temperature("System", 1));
                        t.Add(new Temperature("Peripheral", 2));
                        t.Add(new Temperature("CPU Core", 4));

                        f.Add(new Fan("Fan #1", 1));

                        c.Add(new Control("Fan #1", 1));

                        break;

                    default:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #0", 1, true));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #1", 4, true));
                        v.Add(new Voltage("Voltage #2", 5, true));
                        v.Add(new Voltage("Reserved", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("Auxiliary", 1));
                        t.Add(new Temperature("System0", 2));
                        t.Add(new Temperature("System1", 3));
                        t.Add(new Temperature("System2", 4));
                        t.Add(new Temperature("System3", 5));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;

            case Chip.NCT6779D:
            case Chip.NCT6791D:
            case Chip.NCT6792D:
            case Chip.NCT6792DA:
            case Chip.NCT6793D:
            case Chip.NCT6795D:
            case Chip.NCT6796D:
            case Chip.NCT6796DR:
            case Chip.NCT6796DS:
            case Chip.NCT6797D:
            case Chip.NCT6798D:
            case Chip.NCT6799D:
            case Chip.NCT6701D:
            case Chip.NCT6683D:
                GetNuvotonConfigurationD(superIO, manufacturer, model, superIOIndex, v, t, f, c);
                break;

            case Chip.NCT6686D:
            case Chip.NCT6687D:
                switch (manufacturer)
                {
                    case Manufacturer.ASRock when model == Model.Z790_Taichi:
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 1));
                        t.Add(new Temperature("MOS", 2));

                        f.Add(new Fan("CPU Fan #1", 0));
                        f.Add(new Fan("Chassis Fan #4", 1));
                        f.Add(new Fan("CPU Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #1", 4));
                        f.Add(new Fan("MOS Fan #1", 5));

                        c.Add(new Control("CPU Fan #1", 0));
                        c.Add(new Control("Chassis Fan #4", 1));
                        c.Add(new Control("CPU Fan #2", 2));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #1", 4));
                        c.Add(new Control("MOS Fan #1", 5));
                        break;
                    case Manufacturer.ASRock when model == Model.X870E_TAICHI:
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("VRM MOS", 2));

                        f.Add(new Fan("Water Pump", 0)); // W_PUMP
                        f.Add(new Fan("Chassis Fan #3", 1)); // CHA_FAN3
                        f.Add(new Fan("Chassis Fan #4", 2)); // CHA_FAN4
                        f.Add(new Fan("MOS Fan", 3)); // MOS_FAN1

                        c.Add(new Control("Water Pump", 0)); // W_PUMP
                        c.Add(new Control("Chassis Fan #3", 1)); // CHA_FAN3
                        c.Add(new Control("Chassis Fan #4", 2)); // CHA_FAN4
                        c.Add(new Control("MOS Fan", 3)); // MOS_FAN1
                        break;
                    case Manufacturer.ASRock when model == Model.B850I_LIGHTNING_WIFI:
                        v.Add(new Voltage("+12V", 0));
                        v.Add(new Voltage("+5V", 1));
                        v.Add(new Voltage("VCore", 2));
                        v.Add(new Voltage("Super I/O", 3));
                        v.Add(new Voltage("DRAM", 4));
                        v.Add(new Voltage("+3.3V", 8));
                        v.Add(new Voltage("VTT", 9));
                        v.Add(new Voltage("+3.3V Standby", 11));
                        v.Add(new Voltage("Battery", 13));

                        t.Add(new Temperature("Motherboard", 1));
                        t.Add(new Temperature("T_Sensor", 2));
                        t.Add(new Temperature("CPU", 3));

                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("Pump Fan", 1));
                        f.Add(new Fan("Chassis Fan", 3));

                        c.Add(new Control("CPU Fan", 0)); // CPU_FAN
                        c.Add(new Control("AIO Pump", 1)); // AIO_PUMP
                        c.Add(new Control("Chassis Fan", 3)); // CHA_FAN1

                        break;
                    case Manufacturer.MSI when model == Model.B550A_PRO:
                        v.Add(new Voltage("+12V", 0));
                        v.Add(new Voltage("+5V", 1));
                        v.Add(new Voltage("CPU Northbridge/SoC", 2));
                        v.Add(new Voltage("DIMM", 3, 1, 1));
                        v.Add(new Voltage("Vcore", 4, -1, 2));
                        v.Add(new Voltage("Chipset", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("+3.3V", 8));
                        v.Add(new Voltage("+1.8V", 9));
                        v.Add(new Voltage("CPU VDDP", 10));
                        v.Add(new Voltage("+3V Standby", 11));
                        v.Add(new Voltage("AVSB", 12));

                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("System", 1));
                        t.Add(new Temperature("VRM MOS", 2));
                        t.Add(new Temperature("Chipset", 3));
                        t.Add(new Temperature("CPU Socket", 4));
                        t.Add(new Temperature("PCIe x1", 5));

                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("Pump Fan", 1));
                        f.Add(new Fan("System Fan #1", 2));
                        f.Add(new Fan("System Fan #2", 3));
                        f.Add(new Fan("System Fan #3", 4));
                        f.Add(new Fan("System Fan #4", 5));
                        f.Add(new Fan("System Fan #5", 6));
                        f.Add(new Fan("System Fan #6", 7));

                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("Pump Fan", 1));
                        c.Add(new Control("System Fan #1", 2));
                        c.Add(new Control("System Fan #2", 3));
                        c.Add(new Control("System Fan #3", 4));
                        c.Add(new Control("System Fan #4", 5));
                        c.Add(new Control("System Fan #5", 6));
                        c.Add(new Control("System Fan #6", 7));

                        break;

                    case Manufacturer.MSI when model == Model.B650M_Gaming_Plus_Wifi: // NCT6687D
                        v.Add(new Voltage("+12V", 0));
                        v.Add(new Voltage("+5V", 1));
                        v.Add(new Voltage("CPU Northbridge/SoC", 2));
                        v.Add(new Voltage("CPU VDDIO", 3, 1, 1));
                        v.Add(new Voltage("Vcore", 4, -1, 2));
                        v.Add(new Voltage("+3.3V", 8));
                        v.Add(new Voltage("+3V Standby", 11));
                        v.Add(new Voltage("AVSB", 12));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("CMOS Battery", 13));

                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("System", 1));
                        t.Add(new Temperature("VRM MOS", 2));
                        t.Add(new Temperature("Chipset", 3));
                        t.Add(new Temperature("CPU Socket", 4));

                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("CPU Pump Fan", 1));
                        f.Add(new Fan("System Fan #1", 2));
                        f.Add(new Fan("System Fan #2", 3));
                        f.Add(new Fan("System Fan #3", 4));

                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("CPU Pump Fan", 1));
                        c.Add(new Control("System Fan #1", 2));
                        c.Add(new Control("System Fan #2", 3));
                        c.Add(new Control("System Fan #3", 4));

                        break;

                    case Manufacturer.MSI when model == Model.Z790_GODLIKE_MAX: // NCT6687D
                        v.Add(new Voltage("+12V", 0));
                        v.Add(new Voltage("+5V", 1));
                        v.Add(new Voltage("Vcore", 2));
                        v.Add(new Voltage("Voltage #1", 3));
                        v.Add(new Voltage("DIMM", 4));
                        v.Add(new Voltage("CPU I/O", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("Voltage #2", 7));
                        v.Add(new Voltage("AVCC3", 8));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("VRef", 10));
                        v.Add(new Voltage("VSB", 11));
                        v.Add(new Voltage("AVSB", 12));
                        v.Add(new Voltage("CMOS Battery", 13));

                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("System", 1));
                        t.Add(new Temperature("VRM MOS", 2));
                        t.Add(new Temperature("PCH", 3));
                        t.Add(new Temperature("CPU Socket", 4));
                        t.Add(new Temperature("Thermistor Sensor 1", 5));
                        t.Add(new Temperature("Thermistor Sensor 2", 6));
                        t.Add(new Temperature("PCIe #1", 7));
                        t.Add(new Temperature("PCIe #2", 8));
                        t.Add(new Temperature("M2 #1", 9));
                        t.Add(new Temperature("M2 #4", 10));

                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("Pump Fan #1", 1));
                        f.Add(new Fan("Pump Fan #2", 8));
                        f.Add(new Fan("System Fan #1", 2));
                        f.Add(new Fan("System Fan #2", 3));
                        f.Add(new Fan("System Fan #3", 4));
                        f.Add(new Fan("System Fan #4", 5));
                        f.Add(new Fan("System Fan #5", 6));
                        f.Add(new Fan("System Fan #6", 7));
                        f.Add(new Fan("System Fan #7", 16));
                        f.Add(new Fan("EZ-Connect Fan", 9));

                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("Pump Fan #1", 1));
                        c.Add(new Control("System Fan #1", 2));
                        c.Add(new Control("System Fan #2", 3));
                        c.Add(new Control("System Fan #3", 4));
                        c.Add(new Control("System Fan #4", 5));
                        c.Add(new Control("System Fan #5", 6));
                        c.Add(new Control("System Fan #6", 7));

                        break;

                    default:
                        v.Add(new Voltage("+12V", 0));
                        v.Add(new Voltage("+5V", 1));
                        v.Add(new Voltage("Vcore", 2));
                        v.Add(new Voltage("Voltage #1", 3));
                        v.Add(new Voltage("DIMM", 4));
                        v.Add(new Voltage("CPU I/O", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("Voltage #2", 7));
                        v.Add(new Voltage("AVCC3", 8));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("VRef", 10));
                        v.Add(new Voltage("VSB", 11));
                        v.Add(new Voltage("AVSB", 12));
                        v.Add(new Voltage("CMOS Battery", 13));

                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("System", 1));
                        t.Add(new Temperature("VRM MOS", 2));
                        t.Add(new Temperature("PCH", 3));
                        t.Add(new Temperature("CPU Socket", 4));
                        t.Add(new Temperature("PCIe x1", 5));
                        t.Add(new Temperature("M2 #1", 6));

                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("Pump Fan", 1));
                        f.Add(new Fan("System Fan #1", 2));
                        f.Add(new Fan("System Fan #2", 3));
                        f.Add(new Fan("System Fan #3", 4));
                        f.Add(new Fan("System Fan #4", 5));
                        f.Add(new Fan("System Fan #5", 6));
                        f.Add(new Fan("System Fan #6", 7));

                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("Pump Fan", 1));
                        c.Add(new Control("System Fan #1", 2));
                        c.Add(new Control("System Fan #2", 3));
                        c.Add(new Control("System Fan #3", 4));
                        c.Add(new Control("System Fan #4", 5));
                        c.Add(new Control("System Fan #5", 6));
                        c.Add(new Control("System Fan #6", 7));

                        break;
                }

                break;

            case Chip.NCT6687DR:

                // Universal Sensor and Control defaults
                t.Add(new Temperature("CPU Core", 0));
                t.Add(new Temperature("System", 1));
                t.Add(new Temperature("VRM MOS", 2));
                t.Add(new Temperature("Chipset", 3));

                f.Add(new Fan("CPU Fan", 0));
                f.Add(new Fan("Pump Fan #1", 1));
                f.Add(new Fan("Chipset Fan", 2));
                f.Add(new Fan("System Fan #1", 10));
                f.Add(new Fan("System Fan #2", 11));
                f.Add(new Fan("System Fan #3", 12));
                f.Add(new Fan("System Fan #4", 13));
                f.Add(new Fan("System Fan #5", 14));
                f.Add(new Fan("System Fan #6", 15));
                f.Add(new Fan("EZ-Connect Fan", 3));

                c.Add(new Control("CPU Fan", 0));
                c.Add(new Control("Pump Fan", 1));
                c.Add(new Control("Chipset Fan", 2));
                c.Add(new Control("System Fan #1", 10));
                c.Add(new Control("System Fan #2", 11));
                c.Add(new Control("System Fan #3", 12));
                c.Add(new Control("System Fan #4", 13));
                c.Add(new Control("System Fan #5", 14));
                c.Add(new Control("System Fan #6", 15));
                c.Add(new Control("EZ-Connect Fan", 3));

                switch (model)
                {
                    case Model.B650_TOMAHAWK_WIFI:
                    case Model.X870E_TOMAHAWK_WIFI:
                    case Model.X870E_TOMAHAWK_MAX_WIFI_PZ:
                    case Model.X870E_EDGE_TI_WIFI:
                        v.Add(new Voltage("+12V", 0));
                        v.Add(new Voltage("+5V", 1));
                        v.Add(new Voltage("CPU Northbridge/SoC", 2));
                        v.Add(new Voltage("CPU VDDIO", 3, 1, 1));
                        v.Add(new Voltage("Vcore", 4, -1, 2));
                        v.Add(new Voltage("Chipset", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        //v.Add(new Voltage("Unknown_4", 7)); //"Voltage #2"
                        v.Add(new Voltage("+3.3V", 8));
                        v.Add(new Voltage("VREF", 9));
                        v.Add(new Voltage("+1.8V", 10));
                        v.Add(new Voltage("+3V Standby", 11));
                        v.Add(new Voltage("AVSB", 12));
                        v.Add(new Voltage("CMOS Battery", 13));

                        t.Add(new Temperature("CPU Socket", 4));

                        break;

                    case Model.X870E_ACE_MAX:
                    case Model.X870E_UNIFY_X_MAX:
                        v.Add(new Voltage("+12V", 0));
                        v.Add(new Voltage("+5V", 1));
                        v.Add(new Voltage("CPU Northbridge/SoC", 2));
                        v.Add(new Voltage("DIMM", 3, 1, 1));
                        v.Add(new Voltage("Vcore", 4, -1, 2));
                        v.Add(new Voltage("Chipset", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        //v.Add(new Voltage("Unknown_4", 7)); //"Voltage #2"
                        v.Add(new Voltage("+3.3V", 8));
                        v.Add(new Voltage("VREF", 9));
                        v.Add(new Voltage("+1.8V", 10));
                        v.Add(new Voltage("+3V Standby", 11));
                        v.Add(new Voltage("AVSB", 12));
                        v.Add(new Voltage("CMOS Battery", 13));

                        t.Add(new Temperature("Chipset #2", 5));
                        t.Add(new Temperature("Thermistor Sensor #1", 6));
                        t.Add(new Temperature("Thermistor Sensor #2", 4));

                        break;

                    case Model.X870E_CARBON_WIFI:
                    case Model.X870E_GODLIKE:
                        f.Add(new Fan("System Fan #7", 9));
                        c.Add(new Control("System Fan #7", 9));

                        v.Add(new Voltage("+12V", 0));
                        v.Add(new Voltage("+5V", 1));
                        v.Add(new Voltage("CPU Northbridge/SoC", 2));
                        v.Add(new Voltage("DIMM", 3, 1, 1));
                        v.Add(new Voltage("Vcore", 4, -1, 2));
                        v.Add(new Voltage("Chipset", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        //v.Add(new Voltage("Unknown_4", 7)); //"Voltage #2"
                        v.Add(new Voltage("+3.3V", 8));
                        v.Add(new Voltage("VREF", 9));
                        v.Add(new Voltage("+1.8V", 10));
                        v.Add(new Voltage("+3V Standby", 11));
                        v.Add(new Voltage("AVSB", 12));
                        v.Add(new Voltage("CMOS Battery", 13));

                        t.Add(new Temperature("Chipset B", 5));
                        t.Add(new Temperature("Thermistor Sensor #1", 6));
                        t.Add(new Temperature("Thermistor Sensor #2", 4));

                        break;

                    case Model.Z890_CARBON_WIFI:
                    case Model.Z890_TOMAHAWK_WIFI:
                    case Model.Z890_ACE:
                    case Model.Z890_UNIFY_X:
                        v.Add(new Voltage("+12V", 0));
                        v.Add(new Voltage("+5V", 1));
                        v.Add(new Voltage("Vcore", 2));
                        v.Add(new Voltage("Voltage #5", 3));
                        v.Add(new Voltage("VDIMM", 4));
                        v.Add(new Voltage("Chipset", 5));
                        //v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("Voltage #7", 7));
                        v.Add(new Voltage("+3.3V", 8));
                        v.Add(new Voltage("VTT", 9));
                        v.Add(new Voltage("+1.8V", 10));
                        v.Add(new Voltage("+3V Standby", 11));
                        v.Add(new Voltage("AVSB", 12));
                        v.Add(new Voltage("CMOS Battery", 13));

                        t.Add(new Temperature("CPU Socket", 4));
                        t.Add(new Temperature("PCIe x1", 5));
                        t.Add(new Temperature("M2 #1", 6));

                        break;

                    case Model.Z890_EDGE_TI_WIFI:
                    case Model.Z890I_EDGE_TI_WIFI:
                    case Model.Z890P_PRO_WIFI:
                    case Model.Z890A_PRO_WIFI:
                    case Model.Z890S_PRO_WIFI:
                    case Model.Z890_GAMING_PLUS_WIFI:
                    case Model.Z890S_PRO_WIFI_PROJECT_ZERO:
                        v.Add(new Voltage("+12V", 0));
                        v.Add(new Voltage("+5V", 1));
                        v.Add(new Voltage("Vcore", 2));
                        v.Add(new Voltage("Voltage #5", 3));
                        v.Add(new Voltage("VDIMM", 4));
                        v.Add(new Voltage("Chipset", 5));
                        //v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("Unknown_3", 7));
                        v.Add(new Voltage("+3.3V", 8));
                        v.Add(new Voltage("VTT", 9));
                        v.Add(new Voltage("+1.8V", 10));
                        v.Add(new Voltage("+3V Standby", 11));
                        v.Add(new Voltage("AVSB", 12));
                        v.Add(new Voltage("CMOS Battery", 13));

                        break;

                    default:
                        v.Add(new Voltage("+12V", 0));
                        v.Add(new Voltage("+5V", 1));
                        v.Add(new Voltage("CPU Northbridge/SoC", 2));
                        v.Add(new Voltage("DIMM", 3, 1, 1));
                        v.Add(new Voltage("Vcore", 4, -1, 2));
                        v.Add(new Voltage("Chipset", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        //v.Add(new Voltage("Unknown_4", 7)); //"Voltage #2"
                        v.Add(new Voltage("+3.3V", 8));
                        v.Add(new Voltage("VREF", 9));
                        v.Add(new Voltage("+1.8V", 10));
                        v.Add(new Voltage("+3V Standby", 11));
                        v.Add(new Voltage("AVSB", 12));
                        v.Add(new Voltage("CMOS Battery", 13));

                        break;
                }

                break;

            case Chip.IPMI:
                Ipmi ipmi = (Ipmi)superIO;

                foreach (Temperature temperature in ipmi.GetTemperatures())
                    t.Add(temperature);

                foreach (Fan fan in ipmi.GetFans())
                    f.Add(fan);

                foreach (Voltage voltage in ipmi.GetVoltages())
                    v.Add(voltage);

                foreach (Control control in ipmi.GetControls())
                    c.Add(control);

                break;

            default:
                GetDefaultConfiguration(superIO, v, t, f, c);
                break;
        }
    }

    private static void GetDefaultConfiguration(ISuperIO superIO, ICollection<Voltage> v, ICollection<Temperature> t, ICollection<Fan> f, ICollection<Control> c)
    {
        for (int i = 0; i < superIO.Voltages.Length; i++)
            v.Add(new Voltage("Voltage #" + (i + 1), i, true));

        for (int i = 0; i < superIO.Temperatures.Length; i++)
            t.Add(new Temperature("Temperature #" + (i + 1), i));

        for (int i = 0; i < superIO.Fans.Length; i++)
            f.Add(new Fan("Fan #" + (i + 1), i));

        for (int i = 0; i < superIO.Controls.Length; i++)
            c.Add(new Control("Fan #" + (i + 1), i));
    }

    private static void GetIteConfigurationsA
    (
        ISuperIO superIO,
        Manufacturer manufacturer,
        Model model,
        IList<Voltage> v,
        IList<Temperature> t,
        IList<Fan> f,
        ICollection<Control> c,
        ref ReadValueDelegate readFan,
        ref UpdateDelegate postUpdate,
        ref Mutex mutex)
    {
        switch (manufacturer)
        {
            case Manufacturer.ASUS:
                switch (model)
                {
                    case Model.CROSSHAIR_III_FORMULA: // IT8720F
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("CPU", 0));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        break;

                    case Model.M2N_SLI_Deluxe:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 4, 30, 10));
                        v.Add(new Voltage("+5VSB", 7, 6.8f, 10));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 1));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("Chassis Fan #1", 1));
                        f.Add(new Fan("Power Fan", 2));

                        break;

                    case Model.M4A79XTD_EVO: // IT8720F
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 1));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("Chassis Fan #1", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));

                        break;

                    default:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("Voltage #3", 2, true));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("Voltage #8", 7, true));
                        v.Add(new Voltage("CMOS Battery", 8));

                        for (int i = 0; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;
            case Manufacturer.ASRock:
                switch (model)
                {
                    case Model.P55_Deluxe: // IT8720F
                        GetASRockConfiguration(superIO,
                                               v,
                                               t,
                                               f,
                                               ref readFan,
                                               ref postUpdate,
                                               out mutex);

                        break;

                    default:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("Voltage #3", 2, true));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("Voltage #8", 7, true));
                        v.Add(new Voltage("CMOS Battery", 8));

                        for (int i = 0; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        break;
                }

                break;
            case Manufacturer.DFI:
                switch (model)
                {
                    case Model.LP_BI_P45_T2RS_Elite: // IT8718F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("CPU Termination", 1));
                        v.Add(new Voltage("+3.3V", 2));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 4, 30, 10));
                        v.Add(new Voltage("Northbridge Core", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+5VSB", 7, 6.8f, 10));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("System", 1));
                        t.Add(new Temperature("Chipset", 2));
                        f.Add(new Fan("Fan #1", 0));
                        f.Add(new Fan("Fan #2", 1));
                        f.Add(new Fan("Fan #3", 2));

                        break;

                    case Model.LP_DK_P55_T3EH9: // IT8720F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("CPU Termination", 1));
                        v.Add(new Voltage("+3.3V", 2));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 4, 30, 10));
                        v.Add(new Voltage("Phase Locked Loop", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+5VSB", 7, 6.8f, 10));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("Chipset", 0));
                        t.Add(new Temperature("CPU PWM", 1));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("Fan #1", 0));
                        f.Add(new Fan("Fan #2", 1));
                        f.Add(new Fan("Fan #3", 2));

                        break;

                    default:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("CPU Termination", 1, true));
                        v.Add(new Voltage("+3.3V", 2, true));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10, 0, true));
                        v.Add(new Voltage("+12V", 4, 30, 10, 0, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("DIMM", 6, true));
                        v.Add(new Voltage("+5VSB", 7, 6.8f, 10, 0, true));
                        v.Add(new Voltage("CMOS Battery", 8));

                        for (int i = 0; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;
            case Manufacturer.Gigabyte:
                switch (model)
                {
                    case Model._965P_S3: // IT8718F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+3.3V", 2));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 7, 24.3f, 8.2f));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 1));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));

                        break;

                    case Model.EP45_DS3R: // IT8718F
                    case Model.EP45_UD3R:
                    case Model.X38_DS5:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+3.3V", 2));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 7, 24.3f, 8.2f));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 1));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #2", 1));
                        f.Add(new Fan("Power Fan", 2));
                        f.Add(new Fan("System Fan #1", 3));

                        break;

                    case Model.EX58_UD5: // IT8720F
                    case Model.EX58_EXTREME: // IT8720F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Northbridge", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #2", 1));
                        f.Add(new Fan("Power Fan", 2));
                        f.Add(new Fan("System Fan #1", 3));

                        // usually CPU_FAN and SYS_FAN2 can be controlled
                        // on some mainboards PWR_FAN (2) controlls CPU_FAN (0)
                        // default detection to assign available controls manually
                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.P35_DS3: // IT8718F
                    case Model.P35_DS3L: // IT8718F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+3.3V", 2));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 7, 24.3f, 8.2f));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 1));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("Power Fan", 3));

                        break;

                    case Model.P55_UD4: // IT8720F
                    case Model.P55A_UD3: // IT8720F
                    case Model.P55M_UD4: // IT8720F
                    case Model.H55_USB3: // IT8720F
                    case Model.EX58_UD3R: // IT8720F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+3.3V", 2));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 5, 24.3f, 8.2f));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #2", 1));
                        f.Add(new Fan("Power Fan", 2));
                        f.Add(new Fan("System Fan #1", 3));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #2", 1));

                        break;

                    case Model.H55N_USB3: // IT8720F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+3.3V", 2));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 5, 24.3f, 8.2f));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));

                        break;

                    case Model.G41M_COMBO: // IT8718F
                    case Model.G41MT_S2: // IT8718F
                    case Model.G41MT_S2P: // IT8718F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+3.3V", 2));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 7, 24.3f, 8.2f));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));

                        break;

                    case Model._970A_UD3: // IT8720F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+3.3V", 2));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 4, 24.3f, 8.2f));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 1));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("Power Fan", 4));
                        c.Add(new Control("PWM #1", 0));
                        c.Add(new Control("PWM #2", 1));
                        c.Add(new Control("PWM #3", 2));

                        break;

                    case Model.MA770T_UD3: // IT8720F
                    case Model.MA770T_UD3P: // IT8720F
                    case Model.MA790X_UD3P: // IT8720F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+3.3V", 2));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 4, 24.3f, 8.2f));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 1));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("Power Fan", 3));

                        break;

                    case Model.MA78LM_S2H: // IT8718F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+3.3V", 2));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 4, 24.3f, 8.2f));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("VRM", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("Power Fan", 3));

                        break;

                    case Model.MA790X_DS4: // IT8718F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+3.3V", 2));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 4, 24.3f, 8.2f));
                        v.Add(new Voltage("VBat", 8));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 1));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("Power Fan", 4));
                        //Depending on the active mode of the processor fan (DC or PWM fan), only the corresponding one should be used.
                        //The incorrect one will always read and act as "100%" when it's in his "default" states, but it can be set and reset to "default".
                        //It's possible to control both at the same time, but this will have wierd or no effect.
                        c.Add(new Control("CPU Fan DC Control", 0));
                        c.Add(new Control("CPU Fan PWM Control", 2));

                        c.Add(new Control("System Fan #1 Control", 1));//DC mode only

                        break;

                    case Model.MA785GM_US2H: // IT8718F
                    case Model.MA785GMT_UD2H: // IT8718F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+3.3V", 2));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 4, 24.3f, 8.2f));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 1));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));
                        f.Add(new Fan("Northbridge Fan", 2));

                        break;

                    case Model.X58A_UD3R: // IT8720F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+3.3V", 2));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10));
                        v.Add(new Voltage("+12V", 5, 24.3f, 8.2f));
                        v.Add(new Voltage("CMOS Battery", 8));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Northbridge", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #2", 1));
                        f.Add(new Fan("Power Fan", 2));
                        f.Add(new Fan("System Fan #1", 3));

                        break;

                    default:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1, true));
                        v.Add(new Voltage("+3.3V", 2, true));
                        v.Add(new Voltage("+5V", 3, 6.8f, 10, 0, true));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("Voltage #8", 7, true));
                        v.Add(new Voltage("CMOS Battery", 8));

                        for (int i = 0; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;

            default:
                v.Add(new Voltage("Vcore", 0));
                v.Add(new Voltage("Voltage #2", 1, true));
                v.Add(new Voltage("Voltage #3", 2, true));
                v.Add(new Voltage("Voltage #4", 3, true));
                v.Add(new Voltage("Voltage #5", 4, true));
                v.Add(new Voltage("Voltage #6", 5, true));
                v.Add(new Voltage("Voltage #7", 6, true));
                v.Add(new Voltage("Voltage #8", 7, true));
                v.Add(new Voltage("CMOS Battery", 8));

                for (int i = 0; i < superIO.Temperatures.Length; i++)
                    t.Add(new Temperature("Temperature #" + (i + 1), i));

                for (int i = 0; i < superIO.Fans.Length; i++)
                    f.Add(new Fan("Fan #" + (i + 1), i));

                for (int i = 0; i < superIO.Controls.Length; i++)
                    c.Add(new Control("Fan #" + (i + 1), i));

                break;
        }
    }

    private static void GetASRockConfiguration
    (
        ISuperIO superIO,
        IList<Voltage> v,
        IList<Temperature> t,
        IList<Fan> f,
        ref ReadValueDelegate readFan,
        ref UpdateDelegate postUpdate,
        out Mutex mutex)
    {
        v.Add(new Voltage("Vcore", 0));
        v.Add(new Voltage("+3.3V", 2));
        v.Add(new Voltage("+12V", 4, 30, 10));
        v.Add(new Voltage("+5V", 5, 6.8f, 10));
        v.Add(new Voltage("CMOS Battery", 8));
        t.Add(new Temperature("CPU", 0));
        t.Add(new Temperature("Motherboard", 1));
        f.Add(new Fan("CPU Fan", 0));
        f.Add(new Fan("Chassis Fan #1", 1));

        // this mutex is also used by the official ASRock tool
        mutex = new Mutex(false, "ASRockOCMark");

        bool exclusiveAccess = false;
        try
        {
            exclusiveAccess = mutex.WaitOne(10, false);
        }
        catch (AbandonedMutexException)
        { }
        catch (InvalidOperationException)
        { }

        // only read additional fans if we get exclusive access
        if (exclusiveAccess)
        {
            f.Add(new Fan("Chassis Fan #2", 2));
            f.Add(new Fan("Chassis Fan #3", 3));
            f.Add(new Fan("Power Fan", 4));

            readFan = index =>
            {
                if (index < 2)
                {
                    return superIO.Fans[index];
                }

                // get GPIO 80-87
                byte? gpio = superIO.ReadGpio(7);
                if (!gpio.HasValue)
                    return null;

                // read the last 3 fans based on GPIO 83-85
                int[] masks = [0x05, 0x03, 0x06];
                return ((gpio.Value >> 3) & 0x07) == masks[index - 2] ? superIO.Fans[2] : null;
            };

            int fanIndex = 0;

            postUpdate = () =>
            {
                // get GPIO 80-87
                byte? gpio = superIO.ReadGpio(7);
                if (!gpio.HasValue)
                    return;

                // prepare the GPIO 83-85 for the next update
                int[] masks = [0x05, 0x03, 0x06];
                superIO.WriteGpio(7, (byte)((gpio.Value & 0xC7) | (masks[fanIndex] << 3)));
                fanIndex = (fanIndex + 1) % 3;
            };
        }
    }

    private static void GetIteConfigurationsB(ISuperIO superIO, Manufacturer manufacturer, Model model, IList<Voltage> v, IList<Temperature> t, IList<Fan> f, IList<Control> c)
    {
        switch (manufacturer)
        {
            case Manufacturer.ASUS:
                switch (model)
                {
                    case Model.ROG_CROSSHAIR_VI_HERO: // IT8665E
                        // Matched against the ASUS WMI sensors and BIOS
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("DIMM", 1, 1, 1));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("CPU SoC", 4, 1, 1));
                        v.Add(new Voltage("VDDP", 5, 1, 1));
                        v.Add(new Voltage("1.8V PLL", 6, 1, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 1));
                        t.Add(new Temperature("VRM", 2));

                        // Those all move in sync with Temperature #3 (VRM) and I can't tell them apart
                        for (int i = 3; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        f.Add(new Fan("CPU Fan", 0));

                        for (int i = 1; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        c.Add(new Control("CPU Fan", 0));

                        for (int i = 1; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.PRIME_X370_PRO: // IT8665E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Southbridge 2.5V", 1));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Voltage #4", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3.3V", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 1));
                        t.Add(new Temperature("VRM", 2));

                        for (int i = 3; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        // Don't know how to get the Pump Fans readings (bios? DC controller? driver?)
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("Chassis Fan #1", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("AIO Pump", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("Water Pump", 5));

                        for (int i = 6; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.TUF_X470_PLUS_GAMING: // IT8665E
                    case Model.ROG_STRIX_B450_F_GAMING: // IT8665E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Southbridge 2.5V", 1));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Voltage #4", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3.3V", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 1));
                        t.Add(new Temperature("PCH", 2));

                        for (int i = 3; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        f.Add(new Fan("CPU Fan", 0));

                        for (int i = 1; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.ROG_ZENITH_EXTREME: // IT8665E
                        v.Add(new Voltage("Vcore", 0, 10, 10));
                        v.Add(new Voltage("DIMM A/B", 1, 10, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Southbridge 1.05V", 4, 10, 10));
                        v.Add(new Voltage("DIMM C/D", 5, 10, 10));
                        v.Add(new Voltage("Phase Locked Loop", 6, 10, 10));
                        v.Add(new Voltage("+3.3V", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 1));
                        t.Add(new Temperature("CPU Socket", 2));
                        t.Add(new Temperature("Temperature #4", 3));
                        t.Add(new Temperature("Temperature #5", 4));
                        t.Add(new Temperature("VRM", 5));

                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("Chassis Fan #1", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("High Amp Fan", 3));
                        f.Add(new Fan("Fan 5", 4));
                        f.Add(new Fan("Fan 6", 5));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.ROG_STRIX_X470_I: // IT8665E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Southbridge 2.5V", 1));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("+3.3V", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 1));
                        t.Add(new Temperature("Thermistor Sensor", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM", 4));
                        t.Add(new Temperature("Temperature #6", 5));

                        f.Add(new Fan("CPU Fan", 0));

                        //Does not work when in AIO pump mode (shows 0). I don't know how to fix it.
                        f.Add(new Fan("Chassis Fan #1", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + i, i));

                        break;

                    case Model.TUF_GAMING_B450_PLUS_II: // IT8665E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Vccp2", 1));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("3VSB", 7, 10, 10));
                        v.Add(new Voltage("VBat", 8, 10, 10));
                        //v.Add(new Voltage("AVCC3", 15, 10, 10));

                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 1));
                        t.Add(new Temperature("Temperature #3", 2));
                        t.Add(new Temperature("Temperature #4", 3));
                        t.Add(new Temperature("Temperature #5", 4));
                        t.Add(new Temperature("Temperature #6", 5));

                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("Chassis Fan #1", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        //f.Add(new Fan("Chassis Fan #4", 4)); //Useless. Not connected to anything.
                        f.Add(new Fan("AIO Pump", 5));

                        c.Add(new Control("CPU Fan Control", 0));
                        c.Add(new Control("Chassis Fan #1 Control", 1));
                        c.Add(new Control("Chassis Fan #2 Control", 2));
                        c.Add(new Control("Chassis Fan #3 Control", 3));
                        //c.Add(new Control("Chassis Fan #4 Control", 4)); //Useless. Not connected to anything.
                        c.Add(new Control("AIO Pump Control", 5));

                        break;


                    default:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("Voltage #3", 2, true));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("Voltage #8", 7, true));
                        v.Add(new Voltage("CMOS Battery", 8));

                        for (int i = 0; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;
            case Manufacturer.ECS:
                switch (model)
                {
                    case Model.A890GXM_A: // IT8721F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("Northbridge", 2));
                        v.Add(new Voltage("AVCC", 3, 10, 10));
                        // v.Add(new Voltage("DIMM", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("System", 1));
                        t.Add(new Temperature("Northbridge", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));
                        f.Add(new Fan("Power Fan", 2));

                        break;

                    default:
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("Voltage #3", 2, true));
                        v.Add(new Voltage("AVCC", 3, 10, 10, 0, true));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10, 0, true));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));

                        for (int i = 0; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;
            case Manufacturer.Gigabyte:
                switch (model)
                {
                    case Model.H61M_DS2_REV_1_2: // IT8728F
                    case Model.H61M_USB3_B3_REV_2_0: // IT8728F
                        v.Add(new Voltage("CPU Termination", 0));
                        v.Add(new Voltage("+12V", 2, 30.9f, 10));
                        v.Add(new Voltage("Vcore", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));

                        break;

                    case Model.H67A_UD3H_B3: // IT8728F
                    case Model.H67A_USB3_B3: // IT8728F
                        v.Add(new Voltage("CPU Termination", 0));
                        v.Add(new Voltage("+5V", 1, 15, 10));
                        v.Add(new Voltage("+12V", 2, 30.9f, 10));
                        v.Add(new Voltage("Vcore", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("Power Fan", 2));
                        f.Add(new Fan("System Fan #2", 3));

                        break;

                    case Model.B75M_D3H: // IT8728F
                        v.Add(new Voltage("CPU Termination", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+5V", 3, 15, 10));
                        v.Add(new Voltage("+12V", 2, 10, 2));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("Vcore", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));
                        c.Add(new Control("CPU Fan", 2));
                        c.Add(new Control("System Fan", 1));

                        break;

                    case Model._970A_DS3P: // IT8620E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("+3.3V", 4, 6.5f, 10));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU Package", 1));
                        t.Add(new Temperature("CPU Cores", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("Power Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.H81M_HD3: //IT8620E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.5f, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("System", 0));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan", 1));

                        break;

                    case Model.H97_D3H: //IT8620E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.5f, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));

                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("System", 0));

                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("CPU Optional Fan", 1));
                        f.Add(new Fan("System Fan #1", 4));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));

                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("CPU Optional Fan", 1));
                        c.Add(new Control("System Fan #1", 4));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));

                        break;

                    case Model.Z170N_WIFI: // ITE IT8628E
                        v.Add(new Voltage("Vcore", 0, 0, 1));
                        v.Add(new Voltage("+3.3V", 1, 6.5F, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5F, 1));
                        v.Add(new Voltage("iGPU VAXG", 4, 0, 1));
                        v.Add(new Voltage("CPU System Agent", 5, 0, 1));
                        v.Add(new Voltage("DIMM A/B", 6, 0, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        v.Add(new Voltage("AVCC3", 9, 54, 10));

                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM", 4));
                        t.Add(new Temperature("System #2", 5));

                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));

                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan", 1));

                        break;

                    case Model.AX370_Gaming_K7: // IT8686E
                    case Model.AX370_Gaming_5:
                    case Model.AB350_Gaming_3: // IT8686E
                        // Note: v3.3, v12, v5, and AVCC3 might be slightly off.
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 0.65f, 1));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("VSoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        v.Add(new Voltage("AVCC3", 9, 7.53f, 1));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan(model == Model.AB350_Gaming_3 ? "System Fan #3 / Pump" : "System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control(model == Model.AB350_Gaming_3 ? "System Fan #3 / Pump" : "System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X399_AORUS_Gaming_7: // ITE IT8686E
                        v.Add(new Voltage("Vcore", 0, 0, 1));
                        v.Add(new Voltage("+3.3V", 1, 6.5F, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5F, 1));
                        v.Add(new Voltage("DIMM C/D", 4, 0, 1));
                        v.Add(new Voltage("Vcore SoC", 5, 0, 1));
                        v.Add(new Voltage("DIMM A/B", 6, 0, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        v.Add(new Voltage("AVCC3", 9, 54, 10));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM", 4));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.B450_GAMING_X:
                    case Model.B450_AORUS_ELITE:
                    case Model.B450M_AORUS_ELITE:
                        v.Add(new Voltage("Vcore", 0, 0, 1));
                        v.Add(new Voltage("+3.3V", 1, 6.5F, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5F, 1));
                        v.Add(new Voltage("Vcore SoC", 4, 0, 1));
                        v.Add(new Voltage("VDDP", 5, 0, 1));
                        v.Add(new Voltage("DIMM", 6, 0, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));

                        break;

                    case Model.B450M_GAMING: // ITE IT8686E
                        v.Add(new Voltage("Vcore", 0, 0, 1));
                        v.Add(new Voltage("+3.3V", 1, 6.5F, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5F, 1));
                        v.Add(new Voltage("Vcore SoC", 4, 0, 1));
                        v.Add(new Voltage("VDDP", 5, 0, 1));
                        v.Add(new Voltage("DIMM", 6, 0, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.B450M_DS3H: // ITE IT8686E
                    case Model.B450M_S2H:
                    case Model.B450M_H:
                    case Model.B450M_K:
                        v.Add(new Voltage("Vcore", 0, 0, 1));
                        v.Add(new Voltage("+3.3V", 1, 6.5F, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5F, 1));
                        v.Add(new Voltage("Vcore SoC", 4, 0, 1));
                        v.Add(new Voltage("VDDP", 5, 0, 1));
                        v.Add(new Voltage("DIMM", 6, 0, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan", 1));

                        break;

                    case Model.X470_AORUS_GAMING_7_WIFI: // ITE IT8686E
                        v.Add(new Voltage("Vcore", 0, 0, 1));
                        v.Add(new Voltage("+3.3V", 1, 6.5F, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5F, 1));
                        v.Add(new Voltage("Vcore SoC", 4, 0, 1));
                        v.Add(new Voltage("VDDP", 5, 0, 1));
                        v.Add(new Voltage("DIMM A/B", 6, 0, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        v.Add(new Voltage("AVCC3", 9, 54, 10));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM", 4));
                        t.Add(new Temperature("External #1", 5));
                        t.Add(new Temperature("Sensor #2", 6));

                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B560M_AORUS_ELITE: // IT8689E
                    case Model.B560M_AORUS_PRO:
                    case Model.B560M_AORUS_PRO_AX:
                    case Model.B560I_AORUS_PRO_AX:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 29.4f, 45.3f));
                        v.Add(new Voltage("+12V", 2, 10f, 2f));
                        v.Add(new Voltage("+5V", 3, 15f, 10f));
                        v.Add(new Voltage("iGPU VAGX", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 10f, 10f));
                        v.Add(new Voltage("CMOS Battery", 8, 10f, 10f));
                        v.Add(new Voltage("AVCC3", 9, 59.9f, 9.8f));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B650_EAGLE_AX: // IT8689E
                    case Model.B650_AORUS_ELITE: // IT8689E
                    case Model.B650_AORUS_ELITE_AX: // IT8689E
                    case Model.B650_AORUS_ELITE_V2: // IT8689E
                    case Model.B650_AORUS_ELITE_AX_V2: // IT8689E
                    case Model.B650_AORUS_ELITE_AX_ICE: // IT8689E
                    case Model.B650_GAMING_X_AX: // IT8689E
                    case Model.B650E_AORUS_ELITE_AX_ICE: // IT8689E
                    case Model.B650M_AORUS_PRO: // IT8689E
                    case Model.B650M_AORUS_PRO_AX:
                    case Model.B650M_AORUS_ELITE:
                    case Model.B650M_AORUS_ELITE_AX:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 29.4f, 45.3f));
                        v.Add(new Voltage("+12V", 2, 10f, 2f));
                        v.Add(new Voltage("+5V", 3, 15f, 10f));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("Dual DDR5 5V", 6, 1.5f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10f, 10f));
                        v.Add(new Voltage("CMOS Battery", 8, 10f, 10f));
                        v.Add(new Voltage("AVCC3", 9, 10f, 10f));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));

                        if (model is not (Model.B650_EAGLE_AX or Model.B650_GAMING_X_AX))
                        {
                            f.Add(new Fan("System Fan #4 / Pump", 5));
                        }

                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        if (model is not (Model.B650_EAGLE_AX or Model.B650_GAMING_X_AX))
                        {
                            c.Add(new Control("System Fan #4 / Pump", 5));
                        }

                        break;

                    case Model.B650I_AX: // IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 29.4f, 45.3f));
                        v.Add(new Voltage("+12V", 2, 10f, 2f));
                        v.Add(new Voltage("+5V", 3, 15f, 10f));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));

                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));

                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));

                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.A320M_S2H_CF: // IT8686E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 29.4f, 45.3f));
                        v.Add(new Voltage("+12V", 2, 10f, 2f));
                        v.Add(new Voltage("+5V", 3, 15f, 10f));
                        v.Add(new Voltage("CPU Vcore SoC", 4));
                        v.Add(new Voltage("CPU VDDP", 5));
                        v.Add(new Voltage("DRAM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, 1, 1));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan", 1));

                        break;

                    case Model.B360M_H: // IT8686E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 29.4f, 45.3f));
                        v.Add(new Voltage("+12V", 2, 10f, 2f));
                        v.Add(new Voltage("+5V", 3, 15f, 10f));
                        v.Add(new Voltage("VCCSA", 5));
                        v.Add(new Voltage("DIMM A/B", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan", 1));

                        break;

                    case Model.B360_AORUS_GAMING_3_WIFI_CF: // IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 29.4f, 45.3f));
                        v.Add(new Voltage("+12V", 2, 10f, 2f));
                        v.Add(new Voltage("+5V", 3, 15f, 10f));
                        v.Add(new Voltage("CPU VCCGT", 4, 0, 1));
                        v.Add(new Voltage("CPU System Agent", 5, 0, 1));
                        v.Add(new Voltage("DIMM A/B", 6, 0, 1));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3 / Pump", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3 / Pump", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X570_AORUS_MASTER: // IT8688E
                    case Model.X570_AORUS_ULTRA:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 29.4f, 45.3f));
                        v.Add(new Voltage("+12V", 2, 10f, 2f));
                        v.Add(new Voltage("+5V", 3, 15f, 10f));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM A/B", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1f, 10f));
                        v.Add(new Voltage("CMOS Battery", 8, 1f, 10f));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Sensor #1", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("PCH Fan", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("PCH Fan", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X570_AORUS_PRO: // IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 29.4f, 45.3f));
                        v.Add(new Voltage("+12V", 2, 10f, 2f));
                        v.Add(new Voltage("+5V", 3, 15f, 10f));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM A/B", 6));
                        v.Add(new Voltage("+3V Standby", 7, 10f, 10f));
                        v.Add(new Voltage("CMOS Battery", 8, 10f, 10f));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("External #1", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("PCH Fan", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("PCH Fan", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X570_GAMING_X: // IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 29.4f, 45.3f));
                        v.Add(new Voltage("+12V", 2, 10f, 2f));
                        v.Add(new Voltage("+5V", 3, 15f, 10f));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM A/B", 6));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("System #2", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("PCH Fan", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("PCH Fan", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.Z390_M_GAMING: // IT8688E
                    case Model.Z390_UD:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("CPU VCCGT", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("VDDQ", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));

                        break;

                    case Model.Z390_AORUS_PRO:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("CPU VCCGT", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DDR", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1f, 1f));
                        v.Add(new Voltage("CMOS Battery", 8, 1f, 1f));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("Sensor #1/System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.Z790_UD: // ITE IT8689E
                    case Model.Z790_UD_AC: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("Dual DDR5 5V", 6, 1.5f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3 / Pump", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3 / Pump", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        break;

                    case Model.Z790_GAMING_X: // ITE IT8689E
                    case Model.Z790_GAMING_X_AX: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("Dual DDR5 5V", 6, 1.5f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("System Fan #4 / Pump", 5));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        c.Add(new Control("System Fan #4 / Pump", 5));
                        break;

                    case Model.Z790_AORUS_PRO_X: // ITE IT8689E
                    case Model.Z690_AORUS_PRO:
                    case Model.Z690_AORUS_ULTRA: // ITE IT8689E
                    case Model.Z690_AORUS_MASTER: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("Dual DDR5 5V", 6, 1.5f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 1f, 1f));
                        v.Add(new Voltage("CMOS Battery", 8, 1f, 1f));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3 / Pump", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3 / Pump", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        break;

                    case Model.X870_AORUS_ELITE_WIFI7: // ITE IT8696E
                    case Model.X870_AORUS_ELITE_WIFI7_ICE: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49F, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5F, 1));
                        v.Add(new Voltage("CPU NB/SoC", 4, 0, 1));
                        v.Add(new Voltage("CPU Misc", 5, 0, 1));
                        v.Add(new Voltage("CPU VDDIO", 6));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));

                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("EC", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        break;

                    case Model.Z690_GAMING_X_DDR4:
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("System Fan #4 / Pump", 5));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        c.Add(new Control("System Fan #4 / Pump", 5));
                        break;

                    case Model.Z68A_D3H_B3: // IT8728F
                        v.Add(new Voltage("CPU Termination", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 30.9f, 10));
                        v.Add(new Voltage("+5V", 3, 7.15f, 10));
                        v.Add(new Voltage("Vcore", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("Power Fan", 2));
                        f.Add(new Fan("System Fan #2", 3));

                        break;

                    case Model.P67A_UD3_B3: // IT8728F
                    case Model.P67A_UD3R_B3: // IT8728F
                    case Model.P67A_UD4_B3: // IT8728F
                    case Model.Z68AP_D3: // IT8728F
                    case Model.Z68X_UD3H_B3: // IT8728F
                    case Model.Z68XP_UD3R: // IT8728F
                        v.Add(new Voltage("CPU Termination", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 30.9f, 10));
                        v.Add(new Voltage("+5V", 3, 7.15f, 10));
                        v.Add(new Voltage("Vcore", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #2", 1));
                        f.Add(new Fan("Power Fan", 2));
                        f.Add(new Fan("System Fan #1", 3));

                        break;

                    case Model.Z68X_UD7_B3: // IT8728F
                        v.Add(new Voltage("CPU Termination", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 30.9f, 10));
                        v.Add(new Voltage("+5V", 3, 7.15f, 10));
                        v.Add(new Voltage("Vcore", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("System #3", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("Power Fan", 1));
                        f.Add(new Fan("System Fan #1", 2));
                        f.Add(new Fan("System Fan #2", 3));
                        f.Add(new Fan("System Fan #3", 4));

                        break;

                    case Model.X79_UD3: // IT8728F
                        v.Add(new Voltage("CPU Termination", 0));
                        v.Add(new Voltage("DIMM A/B", 1));
                        v.Add(new Voltage("+12V", 2, 10, 2));
                        v.Add(new Voltage("+5V", 3, 15, 10));
                        v.Add(new Voltage("Voltage #4", 4));
                        v.Add(new Voltage("VCore", 5));
                        v.Add(new Voltage("DIMM C/D", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Northbridge", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("System Fan #4", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.B550_AORUS_MASTER:
                    case Model.B550_AORUS_PRO:
                    case Model.B550_AORUS_PRO_AC:
                    case Model.B550_AORUS_PRO_AX:
                    case Model.B550_VISION_D:
                        v.Add(new Voltage("Vcore", 0, 0, 1));
                        v.Add(new Voltage("+3.3V", 1, 6.5F, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5F, 1));
                        v.Add(new Voltage("Vcore SoC", 4, 0, 1));
                        v.Add(new Voltage("VDDP", 5, 0, 1));
                        v.Add(new Voltage("DIMM", 6, 0, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("External #1", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("Chipset", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B550_AORUS_ELITE:
                    case Model.B550_AORUS_ELITE_AX:
                    case Model.B550_GAMING_X:
                    case Model.B550_UD_AC:
                    case Model.B550M_AORUS_PRO:
                    case Model.B550M_AORUS_PRO_AX:
                        v.Add(new Voltage("Vcore", 0, 0, 1));
                        v.Add(new Voltage("+3.3V", 1, 6.5F, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5F, 1));
                        v.Add(new Voltage("Vcore SoC", 4, 0, 1));
                        v.Add(new Voltage("VDDP", 5, 0, 1));
                        v.Add(new Voltage("DIMM", 6, 0, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("System #2", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("Chipset", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B550I_AORUS_PRO_AX:
                    case Model.B550M_AORUS_ELITE:
                    case Model.B550M_GAMING:
                    case Model.B550M_DS3H:
                    case Model.B550M_DS3H_AC:
                    case Model.B550M_S2H:
                    case Model.B550M_H:
                        v.Add(new Voltage("Vcore", 0, 0, 1));
                        v.Add(new Voltage("+3.3V", 1, 6.5F, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5F, 1));
                        v.Add(new Voltage("Vcore SoC", 4, 0, 1));
                        v.Add(new Voltage("VDDP", 5, 0, 1));
                        v.Add(new Voltage("DIMM", 6, 0, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("VSoC MOS", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("Chipset", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.B660_DS3H_DDR4:
                    case Model.B660_DS3H_AC_DDR4:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.5F, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5F, 1));
                        v.Add(new Voltage("iGPU", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3 / Pump", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3 / Pump", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B660M_DS3H_AX_DDR4:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("DIMM A/B", 6));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));

                        break;

                    case Model.X670E_AORUS_XTREME: // IT8689E
                    case Model.X870E_AORUS_PRO: // ITE IT8696E
                    case Model.X870E_AORUS_PRO_ICE: // ITE IT8696E
                    case Model.X870E_AORUS_XTREME_AI_TOP: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0, 0, 1));
                        v.Add(new Voltage("+3.3V", 1, 6.49F, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5F, 1));
                        v.Add(new Voltage("Vcore SoC", 4, 0, 1));
                        v.Add(new Voltage("Vcore Misc", 5, 0, 1));
                        v.Add(new Voltage("CPU VDDIO Memory", 6, 0, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X670_AORUS_ELITE_AX:
                        v.Add(new Voltage("Vcore", 0, 0, 1));
                        v.Add(new Voltage("+3.3V", 1, 6.49F, 10));
                        v.Add(new Voltage("+12V", 2, 5, 1));
                        v.Add(new Voltage("+5V", 3, 1.5F, 1));
                        v.Add(new Voltage("Vcore SoC", 4, 0, 1));
                        v.Add(new Voltage("Vcore Misc", 5, 0, 1));
                        v.Add(new Voltage("CPU VDDIO Memory", 6, 0, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10, 0));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));

                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));

                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));

                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B150_HD3_DDR3:
                    case Model.B150_HD3:
                    case Model.B150_HD3P:
                    case Model.B150N_PHOENIX:
                    case Model.B150N_PHOENIX_WIFI:
                    case Model.B150N_GSM:
                    case Model.H110_D3:
                    case Model.H110_D3A:
                    case Model.H110M_DS2V_DDR3:
                    case Model.H110M_DS2V:
                    case Model.H170_DESIGNARE:
                    case Model.H170_HD3_DDR3:
                    case Model.H170_HD3:
                    case Model.P110_D3:
                    case Model.X150_PLUS_WS:
                    case Model.Z170_HD3_DDR3:
                    case Model.Z170_HD3: // ITE IT8628E
                    case Model.Z170_HD3P:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.B150M_D2V_DDR3:
                    case Model.B150M_D2V:
                    case Model.B150M_D2VX_SI:
                    case Model.B150M_D3V_DDR3:
                    case Model.B150M_D3V:
                    case Model.B150M_DS3H_DDR3:
                    case Model.B150M_DS3H:
                    case Model.B150M_DS3P:
                    case Model.B150M_GAMING:
                    case Model.H110M_D3H_R2:
                    case Model.H110M_D3H:
                    case Model.H110M_GAMING3:
                    case Model.H110M_HD2:
                    case Model.H110M_HD3_DDR3:
                    case Model.H110M_S2_DDR3:
                    case Model.H170N_WIFI:
                    case Model.Q170M_MK:
                    case Model.X150M_PLUS_WS:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));

                        break;

                    case Model.B150M_D3H_DDR3:
                    case Model.B150M_D3H:
                    case Model.B150M_GAMING_3:
                    case Model.H170M_D3H:
                    case Model.H170M_D3H_GSM:
                    case Model.H170M_HD3_DDR3:
                    case Model.X150M_PRO_ECC:
                    case Model.Z170M_D3H_DDR3:
                    case Model.Z170M_D3H:
                    case Model.Z170M_HERO:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 4));

                        break;

                    case Model.B150M_HD3_DDR3:
                    case Model.B150M_HD3:
                    case Model.GA_H110M_DS2:
                    case Model.GA_H110M_H:
                    case Model.H110M_A:
                    case Model.H110M_DS2_DDR3:
                    case Model.H110M_DS2:
                    case Model.H110M_H_DDR3:
                    case Model.H110M_H:
                    case Model.H110M_M2:
                    case Model.H110M_S2:
                    case Model.H110M_S2H_DDR3: // ITE IT8628E
                    case Model.H110M_S2H:
                    case Model.H110M_S2HP:
                    case Model.H110M_S2PH:
                    case Model.H110M_S2PH_DDR3:
                    case Model.H110M_S2PT:
                    case Model.H110M_S2PV_DDR3:
                    case Model.H110M_S2PV:
                    case Model.H110M_S2V_DDR3:
                    case Model.H110M_S2V:
                    case Model.H110M_WW:
                    case Model.H110MSTX_HD3:
                    case Model.H110N:
                    case Model.H110TN_E:
                    case Model.H110TN_M:
                    case Model.H170M_DS3H:
                    case Model.Z170N_GAMING_5:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan", 1));

                        break;

                    case Model.G1_SNIPER_B7:
                    case Model.G1_SNIPER_M7:
                    case Model.X150_PRO_ECC:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #1", 3));
                        f.Add(new Fan("System Fan #3", 4));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #1", 3));
                        c.Add(new Control("System Fan #3", 4));

                        break;

                    case Model.G1_SNIPER_Z170:
                    case Model.H170_D3H:
                    case Model.H170_D3HP:
                    case Model.Z170_D3H:
                    case Model.Z170_GAMING_K3:
                    case Model.Z170MX_GAMING_5:
                    case Model.Z170X_UD3:
                    case Model.Z170XP_SLI:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("CPU Optional Fan", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #1", 3));
                        f.Add(new Fan("System Fan #3", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("CPU Optional Fan", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #1", 3));
                        c.Add(new Control("System Fan #3", 4));

                        break;

                    case Model.H170_GAMING_3:
                    case Model.X170_EXTREME_ECC:
                    case Model.Z170X_GAMING_3:
                    case Model.Z170X_GAMING_5:
                    case Model.Z170X_GAMING_6:
                    case Model.Z170X_GAMING_7:
                    case Model.Z170X_UD5_TH:
                    case Model.Z170X_UD5:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("CPU Optional Fan", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #1", 3));
                        f.Add(new Fan("System Fan #3", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("CPU Optional Fan", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #1", 3));
                        c.Add(new Control("System Fan #3", 4));

                        break;

                    case Model.Z170X_DESIGNARE:
                    case Model.Z170X_UD3_ULTRA:
                    case Model.Z170X_ULTRA_GAMING:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("CPU Optional Fan", 1));
                        f.Add(new Fan("System Fan #2 / Pump", 2));
                        f.Add(new Fan("System Fan #1", 3));
                        f.Add(new Fan("System Fan #3", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("CPU Optional Fan", 1));
                        c.Add(new Control("System Fan #2 / Pump", 2));
                        c.Add(new Control("System Fan #1", 3));
                        c.Add(new Control("System Fan #3", 4));

                        break;

                    case Model.Z170X_GAMING_GT:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #2", 0));
                        t.Add(new Temperature("PCH", 1));
                        f.Add(new Fan("System Fan #2", 0));
                        f.Add(new Fan("System Fan #3", 1));
                        c.Add(new Control("System Fan #2", 0));
                        c.Add(new Control("System Fan #3", 1));

                        break;

                    case Model.Z170X_GAMINGG1:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #2", 0));
                        t.Add(new Temperature("PCH", 1));
                        f.Add(new Fan("System Fan #2", 0));
                        f.Add(new Fan("System Fan #3", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        f.Add(new Fan("System Fan #5", 3));
                        c.Add(new Control("System Fan #2", 0));
                        c.Add(new Control("System Fan #3", 1));
                        c.Add(new Control("System Fan #4", 2));
                        c.Add(new Control("System Fan #5", 3));

                        break;

                    case Model.Z170X_SOC_FORCE:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #2", 0));
                        t.Add(new Temperature("PCH", 1));
                        f.Add(new Fan("System Fan #2", 0));
                        f.Add(new Fan("System Fan #3", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #2", 0));
                        c.Add(new Control("System Fan #3", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.B250_D3A: // ITE IT8686E
                    case Model.B250_FINTECH: // ITE IT8686E
                    case Model.B250_HD3P: // ITE IT8686E
                    case Model.B250M_D3H: // ITE IT8686E
                    case Model.B250M_GAMING5: // ITE IT8686E
                    case Model.B250M_GAMING_3: // ITE IT8686E
                    case Model.B360_M_AORUS_PRO: // ITE IT8686E
                    case Model.B360HD3: // ITE IT8686E
                    case Model.B360HD3P: // ITE IT8686E
                    case Model.B360M_D3H_GSM: // ITE IT8686E
                    case Model.B360M_D3H: // ITE IT8686E
                    case Model.B360M_D3P_WG: // ITE IT8686E
                    case Model.B365_HD3: // ITE IT8686E
                    case Model.B365_M_AORUS_ELITE: // ITE IT8686E
                    case Model.B365M_D3H: // ITE IT8686E
                    case Model.H270_HD3: // ITE IT8686E
                    case Model.H270_HD3P: // ITE IT8686E
                    case Model.H270M_D3H: // ITE IT8686E
                    case Model.H270M_DS3H: // ITE IT8686E
                    case Model.H270M_GAMING3: // ITE IT8686E
                    case Model.H310_D3: // ITE IT8686E
                    case Model.H310_D3_2_0: // ITE IT8686E
                    case Model.H370_HD3: // ITE IT8686E
                    case Model.H370M_D3H_GSM: // ITE IT8686E
                    case Model.H370M_D3H: // ITE IT8686E
                    case Model.H370M_DS3H: // ITE IT8686E
                    case Model.P310_D3: // ITE IT8686E
                    case Model.Z270_HD3: // ITE IT8686E
                    case Model.Z270_HD3P: // ITE IT8686E
                    case Model.Z270M_D3H: // ITE IT8686E
                    case Model.Z270M_D3P: // ITE IT8686E
                    case Model.Z270P_D3: // ITE IT8686E
                    case Model.Z270X_UD3: // ITE IT8686E
                    case Model.Z370_HD3: // ITE IT8686E
                    case Model.Z370_HD3_OP: // ITE IT8686E
                    case Model.Z370_HD3P: // ITE IT8686E
                    case Model.Z370M_AORUS_GAMING: // ITE IT8686E
                    case Model.Z370M_D3H: // ITE IT8686E
                    case Model.Z390_D: // ITE IT8688E
                    case Model.Z390_GAMING_X: // ITE IT8688E
                    case Model.Z390_M: // ITE IT8688E
                    case Model.Z390_UD_V2: // ITE IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));

                        break;

                    case Model.B250M_D2V: // ITE IT8686E
                    case Model.B250M_D3V: // ITE IT8686E
                    case Model.B250M_DASH: // ITE IT8686E
                    case Model.B250M_DS3H: // ITE IT8686E
                    case Model.B250M_HD3: // ITE IT8686E
                    case Model.B360M_D2V: // ITE IT8686E
                    case Model.B360M_D3V: // ITE IT8686E
                    case Model.B360M_GAMING_HD: // ITE IT8686E
                    case Model.B360M_HD3: // ITE IT8686E
                    case Model.B365M_D2V: // ITE IT8686E
                    case Model.B365M_D3V: // ITE IT8686E
                    case Model.B365M_GAMING_HD: // ITE IT8686E
                    case Model.B365M_H: // ITE IT8686E
                    case Model.B365M_HD3: // ITE IT8686E
                    case Model.B365M_POWER: // ITE IT8686E
                    case Model.GA_H310TN: // ITE IT8686E
                    case Model.GA_H310TN_R2: // ITE IT8686E
                    case Model.GA_IMB310N: // ITE IT8686E
                    case Model.GA_IMB310TN: // ITE IT8686E
                    case Model.GA_IMB310TN_M: // ITE IT8686E
                    case Model.GA_IMB370TN: // ITE IT8686E
                    case Model.H270N_WIFI: // ITE IT8686E
                    case Model.H310M_A_2_0: // ITE IT8686E
                    case Model.H310M_A: // ITE IT8686E
                    case Model.H310M_D2VX_SI_2_0: // ITE IT8686E
                    case Model.H310M_D3H: // ITE IT8686E
                    case Model.H310M_D3H_2_0: // ITE IT8686E
                    case Model.H310M_DS2: // ITE IT8686E
                    case Model.H310M_DS2_2_0: // ITE IT8686E
                    case Model.H310M_DS2V: // ITE IT8686E
                    case Model.H310M_DS2V_2_0: // ITE IT8686E
                    case Model.H310M_DS2V_DDR3: // ITE IT8686E
                    case Model.H310M_H: // ITE IT8686E
                    case Model.H310M_H_2_0: // ITE IT8686E
                    case Model.H310M_HD2: // ITE IT8686E
                    case Model.H310M_HD2_2_0: // ITE IT8686E
                    case Model.H310M_HD3_2_0: // ITE IT8686E
                    case Model.H310M_M_2_2_0: // ITE IT8686E
                    case Model.H310M_S2: // ITE IT8686E
                    case Model.H310M_S2_2_0: // ITE IT8686E
                    case Model.H310M_S2H: // ITE IT8686E
                    case Model.H310M_S2H_2_0: // ITE IT8686E
                    case Model.H310M_S2H_GSM: // ITE IT8686E
                    case Model.H310M_S2P: // ITE IT8686E
                    case Model.H310M_S2V: // ITE IT8686E
                    case Model.H310MSTX_HD3: // ITE IT8686E
                    case Model.H310N: // ITE IT8686E
                    case Model.H310N_2_0: // ITE IT8686E
                    case Model.Q270M_D3H: // ITE IT8686E
                    case Model.Q370M_D3H_GSM_PLUS: // ITE IT8686E
                    case Model.Z270N_WIFI: // ITE IT8686E
                    case Model.Z370M_DS3H: // ITE IT8686E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));

                        break;

                    case Model.B250N_PHOENIX_WIFI: // ITE IT8686E
                    case Model.B360M_DS3H: // ITE IT8686E
                    case Model.B360N_AORUS_GAMING_WIFI: // ITE IT8686E
                    case Model.B360N_GSM: // ITE IT8686E
                    case Model.B360N_WIFI: // ITE IT8686E
                    case Model.H370N_WIFI: // ITE IT8686E
                    case Model.Z270N_GAMING_5: // ITE IT8686E
                    case Model.Z390_I_AORUS_PRO_WIFI: // ITE IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.B360_AORUS_GAMING_3: // ITE IT8686E
                    case Model.GAMING_B8: // ITE IT8686E
                    case Model.H270_GAMING_3: // ITE IT8686E
                    case Model.H370_AORUS_GAMING_3_WIFI: // ITE IT8686E
                    case Model.H370_AORUS_GAMING_3: // ITE IT8686E
                    case Model.Z270_GAMING_3: // ITE IT8686E
                    case Model.Z270_GAMING_K3: // ITE IT8686E
                    case Model.Z270_PHOENIX_GAMING: // ITE IT8686E
                    case Model.Z270MX_GAMING5: // ITE IT8686E
                    case Model.Z270X_DESIGNARE: // ITE IT8686E
                    case Model.Z270X_GAMING_5: // ITE IT8686E
                    case Model.Z270X_GAMING_K5: // ITE IT8686E
                    case Model.Z270X_GAMING_K7: // ITE IT8686E
                    case Model.Z270X_GAMING_SOC: // ITE IT8686E
                    case Model.Z270X_ULTRA_GAMING: // ITE IT8686E
                    case Model.Z270XP_SLI: // ITE IT8686E
                    case Model.Z370_AORUS_GAMING_3: // ITE IT8686E
                    case Model.Z370_AORUS_GAMING_K3: // ITE IT8686E
                    case Model.Z370_AORUS_GAMING_WIFI: // ITE IT8686E
                    case Model.Z370_AORUS_ULTRA_GAMING_2_0: // ITE IT8686E
                    case Model.Z370_AORUS_ULTRA_GAMING_2_0_OP: // ITE IT8686E
                    case Model.Z370_AORUS_ULTRA_GAMING_WIFI: // ITE IT8686E
                    case Model.Z370_AORUS_ULTRAGAMING_WIFI_OP: // ITE IT8686E
                    case Model.Z370_AORUS_ULTRA_GAMING: // ITE IT8686E
                    case Model.Z370_UD3H: // ITE IT8686E
                    case Model.Z370XP_SLI: // ITE IT8686E
                    case Model.Z390_AORUS_ELITE: // ITE IT8688E
                    case Model.Z390_DESIGNARE: // ITE IT8688E
                    case Model.Z390_GAMING_SLI: // ITE IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3 / Pump", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3 / Pump", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B365M_DS3H: // ITE IT8686E
                    case Model.B365M_DS3H_WIFI: // ITE IT8686E
                    case Model.Z370N_WIFI: // ITE IT8686E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.C246_WU4: // ITE IT8688E
                    case Model.Z270X_UD5: // ITE IT8686E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("CPU Optional Fan", 2));

                        break;

                    case Model.C246M_WU4: // ITE IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.Z270X_GAMING_7: // ITE IT8686E
                    case Model.Z270X_GAMING_8: // ITE IT8686E
                    case Model.Z370_AORUS_GAMING_5: // ITE IT8686E
                    case Model.Z390_AORUS_MASTER: // ITE IT8688E
                    case Model.Z390_AORUS_PRO_WIFI: // ITE IT8688E
                    case Model.Z390_AORUS_ULTRA: // ITE IT8688E
                    case Model.Z390_AORUS_XTREME_WATERFORCE5G: // ITE IT8688E
                    case Model.Z390_AORUS_XTREME_WATERFORCE: // ITE IT8688E
                    case Model.Z390_AORUS_XTREME: // ITE IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.Z270X_GAMING_9: // ITE IT8686E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16 #1", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.Z370_AORUS_GAMING_7: // ITE IT8686E
                    case Model.Z370_AORUS_GAMING_7_OP: // ITE IT8686E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B460_AORUS_PRO_AC: // ITE IT8688E
                    case Model.B560_AORUS_PRO_AX: // ITE IT8689E
                    case Model.B560_HD3: // ITE IT8689E
                    case Model.H470_AORUS_PRO_AX: // ITE IT8688E
                    case Model.Z490_AORUS_ELITE: // ITE IT8688E
                    case Model.Z490_AORUS_ELITE_AC: // ITE IT8688E
                    case Model.Z490_VISION_G: // ITE IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B460_HD3: // ITE IT8688E
                    case Model.B460M_AORUS_ELITE: // ITE IT8688E
                    case Model.B460M_AORUS_PRO: // ITE IT8688E
                    case Model.B460M_D3H: // ITE IT8688E
                    case Model.B560_DS3H_AC_Y1: // ITE IT8689E
                    case Model.B560M_D3H: // ITE IT8689E
                    case Model.B560M_DS3H: // ITE IT8689E
                    case Model.B560M_DS3H_AC: // ITE IT8689E
                    case Model.B560M_DS3H_PLUS: // ITE IT8689E
                    case Model.B560M_DS3H_V2: // ITE IT8689E
                    case Model.H470_HD3: // ITE IT8688E
                    case Model.H470M_DS3H: // ITE IT8688E
                    case Model.Z490M: // ITE IT8688E
                    case Model.Z490M_GAMING_X: // ITE IT8688E
                    case Model.Z590_D: // ITE IT8689E
                    case Model.Z590M: // ITE IT8689E
                    case Model.Z590M_GAMING_X: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));

                        break;

                    case Model.B460M_D2V: // ITE IT8688E
                    case Model.B460M_DS3H_V2: // ITE IT8688E
                    case Model.B460M_GAMING_HD: // ITE IT8688E
                    case Model.B460M_H: // ITE IT8688E
                    case Model.B460M_POWER: // ITE IT8688E
                    case Model.B560M_DS3H_V3: // ITE IT8688E
                    case Model.H410M_DS2V: // ITE IT8688E
                    case Model.H410M_DS2V_V2: // ITE IT8688E
                    case Model.H410M_H: // ITE IT8688E / IT8689E
                    case Model.H410M_H_V2: // ITE IT8688E / IT8689E
                    case Model.H410M_HD3P: // ITE IT8688E
                    case Model.H410M_K: // ITE IT8689E
                    case Model.H410M_K_2_0: // ITE IT8689E
                    case Model.H410M_S2: // ITE IT8688E
                    case Model.H410M_S2_V2: // ITE IT8688E / IT8689E
                    case Model.H410M_S2H: // ITE IT8688E
                    case Model.H410M_S2H_V2: // ITE IT8688E / IT8689E
                    case Model.H470M_H: // ITE IT8689E
                    case Model.H470M_K: // ITE IT8689E
                    case Model.H510M_H_V2: // ITE IT8689E
                    case Model.H510M_K_V2: // ITE IT8689E
                    case Model.H510M_S2_V2: // ITE IT8689E
                    case Model.H510M_S2H_V3: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));

                        break;

                    case Model.B460M_DS3H: // ITE IT8688E
                    case Model.B460M_DS3H_AC: // ITE IT8688E
                    case Model.B460M_DS3H_AC_V2_Y1: // ITE IT8688E
                    case Model.H470I_AORUS_PRO_AX: // ITE IT8688E
                    case Model.H510M_A: // ITE IT8689E
                    case Model.H510M_S2H: // ITE IT8689E
                    case Model.H510M_S2H_V2: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.B560M_D2V: // ITE IT8689E
                    case Model.B560M_D2VX_SI: // ITE IT8689E
                    case Model.B560M_GAMING_HD: // ITE IT8689E
                    case Model.B560M_H: // ITE IT8689E
                    case Model.B560M_H_V2: // ITE IT8689E
                    case Model.B560M_POWER: // ITE IT8689E
                    case Model.H410M_DS2V_V3: // ITE IT8688E / IT8689E
                    case Model.H410M_H_V3: // ITE IT8688E / IT8689E
                    case Model.H410M_S2_V3: // ITE IT8688E / IT8689E
                    case Model.H410M_S2H_V3: // ITE IT8688E / IT8689E
                    case Model.H510M_DS2: // ITE IT8689E
                    case Model.H510M_DS2V: // ITE IT8689E
                    case Model.H510M_H: // ITE IT8689E
                    case Model.H510M_HD3P: // ITE IT8689E
                    case Model.H510M_K: // ITE IT8689E
                    case Model.H510M_S2: // ITE IT8689E
                    case Model.H510M_S2P: // ITE IT8689E
                    case Model.Q570M_D3H: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));

                        break;

                    case Model.GA_B560M_D3P: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.W480_VISION_D: // ITE IT8688E
                    case Model.Z490_AORUS_MASTER: // ITE IT8688E
                    case Model.Z490_AORUS_MASTER_WF: // ITE IT8688E
                    case Model.Z490_AORUS_PRO_AX: // ITE IT8688E
                    case Model.Z490_AORUS_ULTRA: // ITE IT8688E
                    case Model.Z490_AORUS_ULTRA_GU: // ITE IT8688E
                    case Model.Z490_AORUS_XTREME: // ITE IT8688E
                    case Model.Z490_AORUS_XTREME_WF: // ITE IT8688E
                    case Model.Z490_VISION_D: // ITE IT8688E
                    case Model.Z590_AORUS_PRO_AX: // ITE IT8689E
                    case Model.Z590_AORUS_TACHYON: // ITE IT8689E
                    case Model.Z590_AORUS_XTREME: // ITE IT8689E
                    case Model.Z590_VISION_D: // ITE IT8689E
                    case Model.Z590_VISION_G: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.W480_VISION_W: // ITE IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("CPU Optional Fan", 2));

                        break;

                    case Model.W480M_VISION_W: // ITE IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.Z490_GAMING_X: // ITE IT8688E
                    case Model.Z490_GAMING_X_AX: // ITE IT8688E
                    case Model.Z490_UD: // ITE IT8688E
                    case Model.Z490_UD_AC: // ITE IT8688E
                    case Model.Z490_UD_AC_Y1: // ITE IT8688E
                    case Model.Z590_GAMING_X: // ITE IT8689E
                    case Model.Z590_UD: // ITE IT8689E
                    case Model.Z590_UD_AC: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("System Fan #4", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("System Fan #4", 4));

                        break;

                    case Model.Z490I_AORUS_ULTRA: // ITE IT8688E
                    case Model.Z590I_AORUS_ULTRA: // ITE IT8689E
                    case Model.Z590I_VISION_D: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));

                        break;

                    case Model.Z590_AORUS_ELITE: // ITE IT8689E
                    case Model.Z590_AORUS_ELITE_AX: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("System Fan #4 / Pump", 5));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        c.Add(new Control("System Fan #4 / Pump", 5));

                        break;

                    case Model.Z590_AORUS_MASTER: // ITE IT8689E
                    case Model.Z590_AORUS_ULTRA: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.C621_AORUS_XTREME:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("DIMM D/E/F", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM A/B/C", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16 #1", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.TRX40_AORUS_MASTER: // ITE IT8688E
                    case Model.TRX40_AORUS_PRO_WIFI: // ITE IT8688E
                    case Model.TRX40_DESIGNARE: // ITE IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("DIMM C/D", 4));
                        v.Add(new Voltage("Vcore SoC", 5));
                        v.Add(new Voltage("DIMM A/B", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16 #1", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("PCH Fan", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("PCH Fan", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.TRX40_AORUS_XTREME: // ITE IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("DIMM C/D", 4));
                        v.Add(new Voltage("Vcore SoC", 5));
                        v.Add(new Voltage("DIMM A/B", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16 #1", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("MOS Fan", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("PCH Fan", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("MOS Fan", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("PCH Fan", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X299_AORUS_GAMING_3_PRO: // ITE IT8686E
                    case Model.X299_AORUS_GAMING_3: // ITE IT8686E
                    case Model.X299_AORUS_GAMING_7: // ITE IT8686E
                    case Model.X299_AORUS_GAMING_7_PRO: // ITE IT8686E
                    case Model.X299_AORUS_GAMING_9: // ITE IT8686E
                    case Model.X299_AORUS_MASTER: // ITE IT8686E
                    case Model.X299_AORUS_ULTRA_GAMING_PRO: // ITE IT8686E
                    case Model.X299_AORUS_ULTRA_GAMING: // ITE IT8686E
                    case Model.X299_DESIGNARE_EX: // ITE IT8686E
                    case Model.X299_UD4_PRO: // ITE IT8686E
                    case Model.X299_UD4: // ITE IT8686E
                        v.Add(new Voltage("CPU VRIN", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("DIMM C/D", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM A/B", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16 #1", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X299_AORUS_GAMING: // ITE IT8686E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("DIMM C/D", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM A/B", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X299X_AORUS_MASTER:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("DIMM C/D", 4));
                        v.Add(new Voltage("CPU System Agent", 5));
                        v.Add(new Voltage("DIMM A/B", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16 #1", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B660_AORUS_ELITE_AX_DDR4: // ITE IT8689E
                    case Model.B660_GAMING_X_AX_DDR4: // ITE IT8689E
                    case Model.B660_GAMING_X_DDR4: // ITE IT8689E
                    case Model.B660M_AORUS_PRO_AX_DDR4: // ITE IT8689E
                    case Model.B660M_AORUS_PRO_DDR4: // ITE IT8689E
                    case Model.B760_AORUS_ELITE_AX_DDR4: // ITE IT8689E
                    case Model.B760_AORUS_ELITE_DDR4: // ITE IT8689E
                    case Model.B760_GAMING_X_AX_DDR4: // ITE IT8689E
                    case Model.B760_GAMING_X_DDR4: // ITE IT8689E
                    case Model.B760_GAMING_X_DDR4_GEN5: // ITE IT8689E
                    case Model.B760M_AORUS_PRO_AX_DDR4: // ITE IT8689E
                    case Model.B760M_AORUS_PRO_DDR4: // ITE IT8689E
                    case Model.Z690_AORUS_ELITE_AX_DDR4: // ITE IT8689E
                    case Model.Z690_AORUS_ELITE_AX_DDR4_V2: // ITE IT8689E
                    case Model.Z690_AORUS_ELITE_DDR4: // ITE IT8689E
                    case Model.Z690_AORUS_ELITE_DDR4_V2: // ITE IT8689E
                    case Model.Z690_GAMING_X_DDR4_V2: // ITE IT8689E
                    case Model.Z690M_AORUS_ELITE_AX_DDR4: // ITE IT8689E
                    case Model.Z690M_AORUS_ELITE_DDR4: // ITE IT8689E
                    case Model.Z790_AORUS_ELITE_AX_DDR4: // ITE IT8689E
                    case Model.Z790_AORUS_ELITE_DDR4: // ITE IT8689E
                    case Model.Z790_S_DDR4: // ITE IT8689E
                    case Model.Z790_S_WIFI_DDR4: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("System Fan #4 / Pump", 5));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        c.Add(new Control("System Fan #4 / Pump", 5));

                        break;

                    case Model.B660_AORUS_MASTER: // ITE IT8689E
                    case Model.Z690_AERO_D: // ITE IT8689E
                    case Model.Z690_AERO_G: // ITE IT8689E
                    case Model.Z690_AORUS_TACHYON: // ITE IT8689E
                    case Model.Z690_AORUS_XTREME: // ITE IT8689E
                    case Model.Z690_AORUS_XTREME_WB: // ITE IT8689E
                    case Model.Z790_A_PRO_X_WIFI7: // ITE IT8689E
                    case Model.Z790_AERO_G: // ITE IT8689E
                    case Model.Z790_AORUS_MASTER: // ITE IT8689E
                    case Model.Z790_AORUS_MASTER_X: // ITE IT8689E
                    case Model.Z790_AORUS_TACHYON: // ITE IT8689E
                    case Model.Z790_AORUS_TACHYON_X: // ITE IT8689E
                    case Model.Z790_AORUS_XTREME: // ITE IT8689E
                    case Model.Z790_AORUS_XTREME_X: // ITE IT8689E
                    case Model.Z790_AORUS_XTREME_X_ICE: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B660_AORUS_MASTER_DDR4: // ITE IT8689E
                    case Model.B760_AORUS_MASTER_DDR4: // ITE IT8689E
                    case Model.Z690_AERO_G_DDR4: // ITE IT8689E
                    case Model.Z690_AORUS_PRO_DDR4: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B660_DS3H_AX_DDR4: // ITE IT8689E
                    case Model.Z690_UD_AX_DDR4: // ITE IT8689E
                    case Model.Z690_UD_AX_DDR4_V2: // ITE IT8689E
                    case Model.Z690_UD_DDR4: // ITE IT8689E
                    case Model.Z690_UD_DDR4_V2: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2A", 2));
                        f.Add(new Fan("System Fan #3 / Pump", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2A", 2));
                        c.Add(new Control("System Fan #3 / Pump", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B660_GAMING_X: // ITE IT8689E
                    case Model.B660M_AORUS_PRO: // ITE IT8689E
                    case Model.B660M_AORUS_PRO_AX: // ITE IT8689E
                    case Model.B760_AORUS_ELITE: // ITE IT8689E
                    case Model.B760_AORUS_ELITE_AX: // ITE IT8689E
                    case Model.B760_GAMING_X: // ITE IT8689E
                    case Model.B760_GAMING_X_AX: // ITE IT8689E
                    case Model.B760_GAMING_X_GEN5: // ITE IT8689E
                    case Model.B760_GAMING_X_WIFI6E_GEN5: // ITE IT8689E
                    case Model.B760M_AORUS_PRO: // ITE IT8689E
                    case Model.B760M_AORUS_PRO_AX: // ITE IT8689E
                    case Model.Z690_AORUS_ELITE: // ITE IT8689E
                    case Model.Z690_AORUS_ELITE_AX: // ITE IT8689E
                    case Model.Z690_AORUS_ELITE_STEALTH: // ITE IT8689E
                    case Model.Z690_GAMING_X: // ITE IT8689E
                    case Model.Z790_AORUS_ELITE: // ITE IT8689E
                    case Model.Z790_AORUS_ELITE_AX: // ITE IT8689E
                    case Model.Z790_AORUS_ELITE_AX_ICE: // ITE IT8689E
                    case Model.Z790_AORUS_ELITE_AX_W: // ITE IT8689E
                    case Model.Z790_AORUS_ELITE_X: // ITE IT8689E
                    case Model.Z790_AORUS_ELITE_X_AX: // ITE IT8689E
                    case Model.Z790_AORUS_ELITE_X_WIFI7: // ITE IT8689E
                    case Model.Z790_AORUS_ELITE_X_YM: // ITE IT8689E
                    case Model.Z790_GAMING_PLUS_AX: // ITE IT8689E
                    case Model.Z790M_AORUS_ELITE: // ITE IT8689E
                    case Model.Z790M_AORUS_ELITE_AX: // ITE IT8689E
                    case Model.Z790M_AORUS_ELITE_AX_ICE: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("System Fan #4 / Pump", 5));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        c.Add(new Control("System Fan #4 / Pump", 5));

                        break;

                    case Model.B660I_AORUS_PRO_DDR4: // ITE IT8689E
                    case Model.B760I_AORUS_PRO_DDR4: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B660M_AORUS_ELITE_AX_DDR4: // ITE IT8689E
                    case Model.B660M_AORUS_ELITE_DDR4: // ITE IT8689E
                    case Model.B660M_D3H_DDR4: // ITE IT8689E
                    case Model.B660M_DS3H_DDR4: // ITE IT8689E
                    case Model.B660M_GAMING_AC_DDR4: // ITE IT8689E
                    case Model.B660M_GAMING_DDR4: // ITE IT8689E
                    case Model.B660M_GAMING_X_AX_DDR4: // ITE IT8689E
                    case Model.B660M_GAMING_X_DDR4: // ITE IT8689E
                    case Model.B760M_AORUS_ARI_WIFI6E_DDR4: // ITE IT8689E
                    case Model.B760M_AORUS_ELITE_AX_DDR4: // ITE IT8689E
                    case Model.B760M_AORUS_ELITE_DDR4: // ITE IT8689E
                    case Model.B760M_AORUS_ELITE_DDR4_GEN5: // ITE IT8689E
                    case Model.B760M_AORUS_ELITE_WIFI6E_D4_GEN5: // ITE IT8689E
                    case Model.B760M_D3H_DDR4: // ITE IT8689E
                    case Model.B760M_D3HP_DDR4: // ITE IT8689E
                    case Model.B760M_DS3H_AX_DDR4: // ITE IT8689E
                    case Model.B760M_DS3H_DDR4: // ITE IT8689E
                    case Model.B760M_DS3H_DDR4_GEN5: // ITE IT8689E
                    case Model.B760M_DS3H_WIFI6E_DDR4_GEN5: // ITE IT8689E
                    case Model.B760M_GAMING_AC_DDR4: // ITE IT8689E
                    case Model.B760M_GAMING_AC_DDR4_GEN5: // ITE IT8689E
                    case Model.B760M_GAMING_DDR4: // ITE IT8689E
                    case Model.B760M_GAMING_PLUS_WIFI_DDR4: // ITE IT8689E
                    case Model.B760M_GAMING_WIFI6E_DDR4_GEN5: // ITE IT8689E
                    case Model.B760M_GAMING_X_AX_DDR4: // ITE IT8689E
                    case Model.B760M_GAMING_X_DDR4: // ITE IT8689E
                    case Model.B760M_GAMING_X_DDR4_GEN5: // ITE IT8689E
                    case Model.B760M_GAMING_X_WIFI6E_DDR4_GEN5: // ITE IT8689E
                    case Model.Q670M_D3H_DDR4: // ITE IT8689E
                    case Model.Z690M_DS3H_DDR4: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));

                        break;

                    case Model.B660M_D2H_DDR4: // ITE IT8689E
                    case Model.B660M_D2HX_SI_DDR4: // ITE IT8689E
                    case Model.B660M_K_DDR4: // ITE IT8689E
                    case Model.B660M_POWER_DDR4: // ITE IT8689E
                    case Model.B760M_D2H_DDR4: // ITE IT8689E
                    case Model.B760M_D2HX_SI_DDR4: // ITE IT8689E
                    case Model.B760M_D2HX_SI_DDR4_5G: // ITE IT8689E
                    case Model.B760M_D_DDR4: // ITE IT8689E
                    case Model.B760M_H_DDR4: // ITE IT8689E
                    case Model.B760M_K_DDR4: // ITE IT8689E
                    case Model.B760M_K_V2_DDR4: // ITE IT8689E
                    case Model.B760M_POWER_DDR4: // ITE IT8689E
                    case Model.H610I_DDR4: // ITE IT8689E
                    case Model.H610M_D2VX_SI_DDR4: // ITE IT8689E
                    case Model.H610M_D2VX_SI_V2_DDR4: // ITE IT8689E
                    case Model.H610M_D3H_DDR4: // ITE IT8689E
                    case Model.H610M_D3H_WIFI_DDR4: // ITE IT8689E
                    case Model.H610M_D3W_DDR4: // ITE IT8689E
                    case Model.H610M_GAMING_WIFI_DDR4: // ITE IT8689E
                    case Model.H610M_H_DDR4: // ITE IT8689E
                    case Model.H610M_H_V2_DDR4: // ITE IT8689E
                    case Model.H610M_H_V3_DDR4: // ITE IT8689E
                    case Model.H610M_S2_DDR4: // ITE IT8689E
                    case Model.H610M_S2_V2_DDR4: // ITE IT8689E
                    case Model.H610M_S2_V3_DDR4: // ITE IT8689E
                    case Model.H610M_S2H_DDR4: // ITE IT8689E
                    case Model.H610M_S2H_V2_DDR4: // ITE IT8689E
                    case Model.H610M_S2H_V3_DDR4: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.B660M_GAMING_AC: // ITE IT8689E
                    case Model.B660M_GAMING_X: // ITE IT8689E
                    case Model.B660M_GAMING_X_AX: // ITE IT8689E
                    case Model.B760M_AORUS_ELITE: // ITE IT8689E
                    case Model.B760M_AORUS_ELITE_AX: // ITE IT8689E
                    case Model.B760M_AORUS_ELITE_AX_P: // ITE IT8689E
                    case Model.B760M_AORUS_ELITE_GEN5: // ITE IT8689E
                    case Model.B760M_AORUS_ELITE_WIFI6E_GEN5: // ITE IT8689E
                    case Model.B760M_AORUS_ELITE_WIFI6E_P_GEN5: // ITE IT8689E
                    case Model.B760M_AORUS_ELITE_X_AX: // ITE IT8689E
                    case Model.B760M_C: // ITE IT8689E
                    case Model.B760M_C_DDR4: // ITE IT8689E
                    case Model.B760M_C_V2: // ITE IT8689E
                    case Model.B760M_C_V3: // ITE IT8689E
                    case Model.B760M_D3H: // ITE IT8689E
                    case Model.B760M_D3HP: // ITE IT8689E
                    case Model.B760M_D3HP_WIFI6: // ITE IT8689E
                    case Model.B760M_D3HX_SI: // ITE IT8689E
                    case Model.B760M_D3HX_SI_GEN5: // ITE IT8689E
                    case Model.B760M_D3HX_SI_V2: // ITE IT8689E
                    case Model.B760M_DS3H: // ITE IT8689E
                    case Model.B760M_DS3H_AX: // ITE IT8689E
                    case Model.B760M_DS3H_GEN5: // ITE IT8689E
                    case Model.B760M_DS3H_WIFI6E_GEN5: // ITE IT8689E
                    case Model.B760M_G_AX: // ITE IT8689E
                    case Model.B760M_GAMING: // ITE IT8689E
                    case Model.B760M_GAMING_AC: // ITE IT8689E
                    case Model.B760M_GAMING_WIFI: // ITE IT8689E
                    case Model.B760M_GAMING_WIFI6_PLUS_GEN5: // ITE IT8689E
                    case Model.B760M_GAMING_WIFI6E_GEN5: // ITE IT8689E
                    case Model.B760M_GAMING_WIFI_PLUS: // ITE IT8689E
                    case Model.B760M_GAMING_X: // ITE IT8689E
                    case Model.B760M_GAMING_X_AX: // ITE IT8689E
                    case Model.B760M_GAMING_X_GEN5: // ITE IT8689E
                    case Model.B760M_GAMING_X_WIFI6E_GEN5: // ITE IT8689E
                    case Model.B760M_YT_PIONEER_WIFI: // ITE IT8689E
                    case Model.B760M_YT_PIONEER_WIFI_PLUS: // ITE IT8689E
                    case Model.Q670M_D3H: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));

                        break;

                    case Model.B660M_HD3: // ITE IT8689E
                    case Model.B660M_HD3P: // ITE IT8689E
                    case Model.B760M_D: // ITE IT8689E
                    case Model.B760M_D2H: // ITE IT8689E
                    case Model.B760M_D2HX_LITE_SI: // ITE IT8689E
                    case Model.B760M_D2HX_LITE_SI_GEN5: // ITE IT8689E
                    case Model.B760M_D2HX_SI: // ITE IT8689E
                    case Model.B760M_E: // ITE IT8689E
                    case Model.B760M_H: // ITE IT8689E
                    case Model.B760M_H_V2: // ITE IT8689E
                    case Model.B760M_POWER: // ITE IT8689E
                    case Model.H610M_D3W: // ITE IT8689E
                    case Model.H610M_D3W_WIFI6: // ITE IT8689E
                    case Model.H610M_H: // ITE IT8689E
                    case Model.H610M_H_GEN5: // ITE IT8689E
                    case Model.H610M_H_V2: // ITE IT8689E
                    case Model.H610M_HD3P: // ITE IT8689E
                    case Model.H610M_S2: // ITE IT8689E
                    case Model.H610M_S2_V2: // ITE IT8689E
                    case Model.H610M_S2H: // ITE IT8689E
                    case Model.H610M_S2H_V2: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.B760_DS3H: // ITE IT8689E
                    case Model.B760_DS3H_AC: // ITE IT8689E
                    case Model.B760_DS3H_AX: // ITE IT8689E
                    case Model.B760_DS3H_AX_V2: // ITE IT8689E
                    case Model.B760_DS3H_GEN5: // ITE IT8689E
                    case Model.B760_DS3H_WIFI6E_GEN5: // ITE IT8689E
                    case Model.Z790_D: // ITE IT8689E
                    case Model.Z790_D_AC: // ITE IT8689E
                    case Model.Z790_D_AX: // ITE IT8689E
                    case Model.Z790_D_WIFI: // ITE IT8689E
                    case Model.Z790_EAGLE: // ITE IT8689E
                    case Model.Z790_EAGLE_AX: // ITE IT8689E
                    case Model.Z790_UD_AX: // ITE IT8689E
                    case Model.Z790_UD_WIFI7: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2A/B", 2));
                        f.Add(new Fan("System Fan #3 / Pump", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2A/B", 2));
                        c.Add(new Control("System Fan #3 / Pump", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B760_DS3H_AC_DDR4: // ITE IT8689E
                    case Model.B760_DS3H_AX_DDR4: // ITE IT8689E
                    case Model.B760_DS3H_DDR4: // ITE IT8689E
                    case Model.Z790_D_DDR4: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2A/B", 2));
                        f.Add(new Fan("System Fan #3 / Pump", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2A/B", 2));
                        c.Add(new Control("System Fan #3 / Pump", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B760I_AORUS_PRO: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.H610I: // ITE IT8689E
                    case Model.H610M_K: // ITE IT8689E
                    case Model.H610M_K_GEN5: // ITE IT8689E
                    case Model.H610M_K_V2: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));

                        break;

                    case Model.H610M_K_DDR4: // ITE IT8689E
                    case Model.H610M_K_DDR4_GEN5: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));

                        break;

                    case Model.Z690_UD: // ITE IT8689E
                    case Model.Z690_UD_AC_Y1: // ITE IT8689E
                    case Model.Z690_UD_AX: // ITE IT8689E
                    case Model.Z690_UD_AX_V2: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2A", 2));
                        f.Add(new Fan("System Fan #3 / Pump", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2A", 2));
                        c.Add(new Control("System Fan #3 / Pump", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.Z690I_A_ULTRA_LITE: // ITE IT8689E
                    case Model.Z690I_A_ULTRA_PLUS: // ITE IT8689E
                    case Model.Z690I_AORUS_ULTRA: // ITE IT8689E
                    case Model.Z790I_AORUS_ULTRA: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.Z690I_A_ULTRA_LITE_D4: // ITE IT8689E
                    case Model.Z690I_A_ULTRA_PLUS_D4: // ITE IT8689E
                    case Model.Z690I_AORUS_ULTRA_DDR4: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU Input Auxiliary", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B860_AORUS_ELITE_WIFI7_ICE: // ITE IT8696E
                    case Model.B860_GAMING_X_WIFI6E: // ITE IT8696E
                    case Model.B860M_AORUS_ELITE: // ITE IT8696E
                    case Model.B860M_AORUS_ELITE_WIFI6E: // ITE IT8696E
                    case Model.B860M_AORUS_ELITE_WIFI6E_ICE: // ITE IT8696E
                    case Model.B860M_AORUS_PRO_WIFI7: // ITE IT8696E
                    case Model.Z890_AERO_G: // ITE IT8696E
                    case Model.Z890_AORUS_ELITE_WIFI7: // ITE IT8696E
                    case Model.Z890_AORUS_ELITE_WIFI7_ICE: // ITE IT8696E
                    case Model.Z890_D_PLUS: // ITE IT8696E
                    case Model.Z890_EAGLE: // ITE IT8696E
                    case Model.Z890_EAGLE_WIFI7: // ITE IT8696E
                    case Model.Z890_GAMING_X_WIFI7: // ITE IT8696E
                    case Model.Z890M_AORUS_ELITE_WIFI7: // ITE IT8696E
                    case Model.Z890M_AORUS_ELITE_WIFI7_ICE: // ITE IT8696E
                    case Model.Z890M_FORCE_DUO_X_WIFI7: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU VNNAON", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("System Fan #4 / Pump", 5));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        c.Add(new Control("System Fan #4 / Pump", 5));

                        break;

                    case Model.B860_DS3H: // ITE IT8696E
                    case Model.B860_DS3H_WIFI6E: // ITE IT8696E
                    case Model.B860_EAGLE_WIFI6E: // ITE IT8696E
                    case Model.Z890_UD: // ITE IT8696E
                    case Model.Z890_UD_WIFI6E: // ITE IT8696E
                    case Model.Z890_UD_WIFI7: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU VNNAON", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3A/B / Pump", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3A/B / Pump", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B860I_AORUS_PRO_ICE: // ITE IT8696E
                    case Model.Z890I_AORUS_ULTRA: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU VNNAON", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan", 1));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B860M_C: // ITE IT8696E
                    case Model.B860M_D3HP: // ITE IT8696E
                    case Model.B860M_D3W: // ITE IT8696E
                    case Model.B860M_DS3H: // ITE IT8696E
                    case Model.B860M_DS3H_WIFI6E: // ITE IT8696E
                    case Model.B860M_EAGLE: // ITE IT8696E
                    case Model.B860M_EAGLE_PLUS_WIFI6E: // ITE IT8696E
                    case Model.B860M_EAGLE_V2: // ITE IT8696E
                    case Model.B860M_EAGLE_WIFI6: // ITE IT8696E
                    case Model.B860M_EAGLE_WIFI6_V2: // ITE IT8696E
                    case Model.B860M_GAMING_WIFI6: // ITE IT8696E
                    case Model.B860M_GAMING_X: // ITE IT8696E
                    case Model.B860M_GAMING_X_WIFI6E: // ITE IT8696E
                    case Model.Z890M_GAMING_X: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU VNNAON", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2 / Pump", 2));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2 / Pump", 2));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B860M_D: // ITE IT8696E
                    case Model.B860M_E: // ITE IT8696E
                    case Model.B860M_E_GEN5: // ITE IT8696E
                    case Model.B860M_H: // ITE IT8696E
                    case Model.B860M_K: // ITE IT8696E
                    case Model.B860M_K_GEN5: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU VNNAON", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1 / Pump", 1));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1 / Pump", 1));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B860M_D2H: // ITE IT8696E
                    case Model.B860M_D2HX_SI: // ITE IT8696E
                    case Model.B860M_D2HX_SI_5G: // ITE IT8696E
                    case Model.B860M_POWER: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU VNNAON", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.H810M_D2HX_SI_GEN5: // ITE IT8696E
                    case Model.H810M_GAMING_WIFI6: // ITE IT8696E
                    case Model.H810M_GAMING_WIFI6_GEN5: // ITE IT8696E
                    case Model.H810M_H: // ITE IT8696E
                    case Model.H810M_H_GEN5: // ITE IT8696E
                    case Model.H810M_S2H: // ITE IT8696E
                    case Model.H810M_S2H_GEN5: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU VNNAON", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.H810M_K: // ITE IT8696E
                    case Model.H810M_K_GEN5: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU VNNAON", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan", 1));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan", 1));

                        break;

                    case Model.W880_AI_TOP: // ITE IT8696E
                    case Model.Z890_AERO_D: // ITE IT8696E
                    case Model.Z890_AI_TOP: // ITE IT8696E
                    case Model.Z890_AORUS_ELITE_X_ICE: // ITE IT8696E
                    case Model.Z890_AORUS_MASTER: // ITE IT8696E
                    case Model.Z890_AORUS_MASTER_AI_TOP: // ITE IT8696E
                    case Model.Z890_AORUS_PRO_ICE: // ITE IT8696E
                    case Model.Z890_AORUS_TACHYON_DUO_X_ICE: // ITE IT8696E
                    case Model.Z890_AORUS_TACHYON_ICE: // ITE IT8696E
                    case Model.Z890_AORUS_XTREME_AI_TOP: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU VNNAON", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.Z890_AORUS_ELITE_DUO_X: // ITE IT8696E
                    case Model.Z890_AORUS_ELITE_WIFI7_PLUS: // ITE IT8696E
                    case Model.Z890_EAGLE_PLUS: // ITE IT8696E
                    case Model.Z890_EAGLE_WIFI7_PLUS: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("iGPU VAXG", 4));
                        v.Add(new Voltage("CPU VNNAON", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("VRM MOS", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("PCH", 4));
                        t.Add(new Temperature("System #2", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("System Fan #4 / Pump", 5));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        c.Add(new Control("System Fan #4 / Pump", 5));

                        break;

                    case Model.A320_DS3: // ITE IT8686E
                    case Model.AB350M_D3H: // ITE IT8686E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));

                        break;

                    case Model.A320M_HD3: // ITE IT8686E
                    case Model.A320M_HD2: // ITE IT8686E
                    case Model.A320MA_M_2: // ITE IT8686E
                    case Model.AB350M_DASH: // ITE IT8686E
                    case Model.AB350M_GAMING_3: // ITE IT8686E
                    case Model.AX370M_GAMING_3: // ITE IT8686E
                    case Model.B450_AORUS_M: // ITE IT8689E
                    case Model.B450M_D3HP: // ITE IT8689E
                    case Model.B450M_D3HP_WIFI6E: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.A320M_D2P: // ITE IT8686E
                    case Model.A320M_H: // ITE IT8686E
                    case Model.A320M_S2H_V2: // ITE IT8686E
                    case Model.AB350M_D3V: // ITE IT8686E
                    case Model.AB350M_DS2: // ITE IT8686E
                    case Model.AB350M_DS3H_V2: // ITE IT8686E
                    case Model.AB350M_DS3H: // ITE IT8686E
                    case Model.AB350M_HD3: // ITE IT8686E
                    case Model.AB350N_GAMING_WIFI: // ITE IT8686E
                    case Model.AX370M_DS3H: // ITE IT8686E
                    case Model.B450_I_AORUS_PRO_WIFI: // ITE IT8686E
                    case Model.B450M_DS3H_V3: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));

                        break;

                    case Model.A520_AORUS_ELITE: // ITE IT8688E
                    case Model.B550_AORUS_ELITE_WIFI7: // ITE IT8689E
                    case Model.B550_EAGLE: // ITE IT8689E
                    case Model.B550_EAGLE_WIFI6: // ITE IT8689E
                    case Model.B550_UD_WIFI6E: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("System #2", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.A520I_AC: // ITE IT8688E
                    case Model.A520M_AORUS_ELITE: // ITE IT8688E
                    case Model.A520M_DS3H: // ITE IT8688E
                    case Model.A520M_DS3H_AC: // ITE IT8688E
                    case Model.A520M_H: // ITE IT8688E
                    case Model.A520M_H_ARGB: // ITE IT8689E
                    case Model.A520M_S2H: // ITE IT8688E
                    case Model.A520M_S2HP: // ITE IT8689E
                    case Model.B550M_AORUS_ELITE_AX: // ITE IT8689E
                    case Model.B550M_H_ARGB: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("VSoC MOS", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.A520M_DS3H_V2: // ITE IT8689E
                    case Model.A520M_DS3H_WIFI6E: // ITE IT8689E
                    case Model.A520M_K: // ITE IT8689E
                    case Model.A520M_K_V2: // ITE IT8689E
                    case Model.B550M_K: // ITE IT8689E
                    case Model.B550M_K_WIFI6E: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("VSoC MOS", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));

                        break;

                    case Model.AB350_GAMING: // ITE IT8686E
                    case Model.AX370_GAMING: // ITE IT8686E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3 / Pump", 3));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3 / Pump", 3));

                        break;

                    case Model.AX370_GAMING_3: // ITE IT8686E
                    case Model.AX370_GAMING_K3: // ITE IT8686E
                    case Model.AX370_GAMING_K5: // ITE IT8686E
                    case Model.B450_AORUS_PRO_WIFI: // ITE IT8686E
                    case Model.B450_AORUS_PRO: // ITE IT8686E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3 / Pump", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3 / Pump", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B450M_H_ARGB: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.B550_X_EAGLE: // ITE IT8689E
                    case Model.B550_X_EAGLE_WIFI6E: // ITE IT8689E
                    case Model.B550_X_GAMING: // ITE IT8689E
                    case Model.B550_X_GAMING_WIFI7: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("System #2", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("System Fan #4 / Pump", 5));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        c.Add(new Control("System Fan #4 / Pump", 5));

                        break;

                    case Model.B550M_DS3H_AC_R2: // ITE IT8689E
                    case Model.B550M_DS3H_R2: // ITE IT8689E
                    case Model.B550M_GAMING_X: // ITE IT8689E
                    case Model.B550M_GAMING_X_WIFI6: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("VSoC MOS", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B550M_X_AORUS_ELITE: // ITE IT8689E
                    case Model.B550M_X_AORUS_ELITE_WIFI7: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("VSoC MOS", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2 / Pump", 2));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2 / Pump", 2));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X470_AORUS_GAMING_5_WIFI: // ITE IT8686E
                    case Model.X470_AORUS_ULTRA_GAMING: // ITE IT8686E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X470_AORUS_GAMING_7_WIFI_50: // ITE IT8686E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X570_AORUS_ELITE: // ITE IT8688E
                    case Model.X570_AORUS_ELITE_WIFI: // ITE IT8688E
                    case Model.X570_UD: // ITE IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("System #2", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("PCH Fan", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("PCH Fan", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X570_AORUS_PRO_WIFI: // ITE IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("External #1", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("PCH Fan", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("PCH Fan", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X570_AORUS_XTREME: // ITE IT8688E
                    case Model.X570S_AERO_G: // ITE IT8689E
                    case Model.X570S_AORUS_MASTER: // ITE IT8689E
                    case Model.X570S_AORUS_PRO_AX: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("External #1", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X570_I_AORUS_PRO_WIFI: // ITE IT8688E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("PCH Fan", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("PCH Fan", 2));

                        break;

                    case Model.X570S_AORUS_ELITE: // ITE IT8689E
                    case Model.X570S_AORUS_ELITE_AX: // ITE IT8689E
                    case Model.X570S_GAMING_X: // ITE IT8689E
                    case Model.X570S_UD: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("System #2", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("System Fan #4 / Pump", 5));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        c.Add(new Control("System Fan #4 / Pump", 5));

                        break;

                    case Model.X570S_I_AORUS_PRO_AX: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("PCH", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.A620AM_C: // ITE IT8696E
                    case Model.B840M_C: // ITE IT8696E
                    case Model.EAGLE_5: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2 / Pump", 2));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2 / Pump", 2));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.A620M_C_Y1: // ITE IT8689E
                    case Model.A620M_DS3H: // ITE IT8689E
                    case Model.A620M_GAMING_X_AX: // ITE IT8689E
                    case Model.A620M_H: // ITE IT8689E
                    case Model.A620M_S2H: // ITE IT8689E
                    case Model.B650M_C_V2_Y1: // ITE IT8689E
                    case Model.B650M_C_V3_Y1: // ITE IT8689E
                    case Model.B650M_D2H: // ITE IT8689E
                    case Model.B650M_D2HP: // ITE IT8689E
                    case Model.B650M_D3HP: // ITE IT8689E
                    case Model.B650M_D3HP_AX: // ITE IT8689E
                    case Model.B650M_GAMING_PLUS_WIFI: // ITE IT8689E
                    case Model.B650M_GAMING_WIFI: // ITE IT8689E
                    case Model.B650M_GAMING_WIFI6E: // ITE IT8689E
                    case Model.B650M_K: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.A620M_GAMING_X: // ITE IT8689E / IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("Temperature #4", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("Temperature #6", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.B650_AERO_G: // ITE IT8689E
                    case Model.B650_AORUS_PRO_AX: // ITE IT8689E
                    case Model.B650E_AORUS_MASTER: // ITE IT8689E
                    case Model.B650E_AORUS_PRO_X_USB4: // ITE IT8689E
                    case Model.B650E_AORUS_TACHYON: // ITE IT8689E
                    case Model.X670E_AORUS_MASTER: // ITE IT8689E
                    case Model.X670E_AORUS_PRO_X: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B650_EAGLE: // ITE IT8689E
                    case Model.B650_GAMING_X: // ITE IT8689E
                    case Model.B650_GAMING_X_AX_V2: // ITE IT8689E
                    case Model.B650_GAMING_X_V2: // ITE IT8689E
                    case Model.B650_UD_AC_Y1: // ITE IT8689E
                    case Model.B650_UD_AX_Y1: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B650E_AORUS_ELITE_X_AX_ICE: // ITE IT8689E
                    case Model.B650E_AORUS_STEALTH_ICE: // ITE IT8689E
                    case Model.B650M_AORUS_ELITE_AX_ICE: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("System Fan #4 / Pump", 5));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        c.Add(new Control("System Fan #4 / Pump", 5));

                        break;

                    case Model.B650E_EAGLE: // ITE IT8696E
                    case Model.B650E_EAGLE_WIFI6E: // ITE IT8696E
                    case Model.B840_EAGLE_WIFI6E: // ITE IT8696E
                    case Model.B840_GAMING_X_WIFI6E: // ITE IT8696E
                    case Model.B840M_AORUS_ELITE_WIFI6E: // ITE IT8696E
                    case Model.B850_AORUS_ELITE_WIFI7: // ITE IT8696E
                    case Model.B850_AORUS_ELITE_WIFI7_ICE: // ITE IT8696E
                    case Model.B850_EAGLE_ICE: // ITE IT8696E
                    case Model.B850_EAGLE_WIFI6E: // ITE IT8696E
                    case Model.B850_EAGLE_WIFI7: // ITE IT8696E
                    case Model.B850_EAGLE_WIFI7_ICE: // ITE IT8696E
                    case Model.B850_GAMING_WIFI6: // ITE IT8696E
                    case Model.B850_GAMING_WIFI6E: // ITE IT8696E
                    case Model.B850_GAMING_WIFI7: // ITE IT8696E
                    case Model.B850_GAMING_X_WIFI6E: // ITE IT8696E
                    case Model.B850M_AORUS_ELITE: // ITE IT8696E
                    case Model.B850M_AORUS_ELITE_WIFI6E: // ITE IT8696E
                    case Model.B850M_AORUS_ELITE_WIFI6E_ICE: // ITE IT8696E
                    case Model.B850M_AORUS_ELITE_WIFI7_ICE_P: // ITE IT8696E
                    case Model.B850M_AORUS_PRO_WIFI7: // ITE IT8696E
                    case Model.B850M_D5HX_SI_5G: // ITE IT8696E
                    case Model.X870_EAGLE_WIFI7: // ITE IT8696E
                    case Model.X870_GAMING_WIFI6: // ITE IT8696E
                    case Model.X870_GAMING_WIFI7: // ITE IT8696E
                    case Model.X870_GAMING_X_WIFI7: // ITE IT8696E
                    case Model.X870E_AORUS_ELITE_WIFI7: // ITE IT8696E
                    case Model.X870E_AORUS_ELITE_WIFI7_ICE: // ITE IT8696E
                    case Model.X870E_EAGLE_WIFI7: // ITE IT8696E
                    case Model.X870M_AORUS_ELITE_WIFI7: // ITE IT8696E
                    case Model.X870M_AORUS_ELITE_WIFI7_ICE: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("System Fan #4 / Pump", 5));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        c.Add(new Control("System Fan #4 / Pump", 5));

                        break;

                    case Model.B650EM_C: // ITE IT8696E
                    case Model.B650EM_D2HX_SI: // ITE IT8696E
                    case Model.B650EM_DS3H_WIFI6E: // ITE IT8696E
                    case Model.B650EM_FORCE_WIFI6E: // ITE IT8696E
                    case Model.B840M_DS3H: // ITE IT8696E
                    case Model.B840M_DS3H_WIFI6: // ITE IT8696E
                    case Model.B840M_EAGLE_WIFI6: // ITE IT8696E
                    case Model.B840M_FORCE_WIFI6E: // ITE IT8696E
                    case Model.B840M_GAMING_X_WIFI6E: // ITE IT8696E
                    case Model.B850M_AORUS_STEALTH: // ITE IT8696E
                    case Model.B850M_AORUS_STEALTH_ICE: // ITE IT8696E
                    case Model.B850M_C: // ITE IT8696E
                    case Model.B850M_D2HX_SI: // ITE IT8696E
                    case Model.B850M_D2HX_SI_5G: // ITE IT8696E
                    case Model.B850M_D3HP: // ITE IT8696E
                    case Model.B850M_D3HX_SI: // ITE IT8696E
                    case Model.B850M_DS3H: // ITE IT8696E
                    case Model.B850M_DS3H_ICE: // ITE IT8696E
                    case Model.B850M_EAGLE_WIFI6E: // ITE IT8696E
                    case Model.B850M_EAGLE_WIFI6E_ICE: // ITE IT8696E
                    case Model.B850M_EAGLE_WIFI7: // ITE IT8696E
                    case Model.B850M_FORCE: // ITE IT8696E
                    case Model.B850M_FORCE_V2: // ITE IT8696E
                    case Model.B850M_FORCE_WIFI6E: // ITE IT8696E
                    case Model.B850M_FORCE_WIFI6E_V2: // ITE IT8696E
                    case Model.B850M_GAMING_X_WIFI6E: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2 / Pump", 2));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2 / Pump", 2));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B650I_AORUS_ULTRA: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B650M_C_Y1: // ITE IT8689E
                    case Model.B650M_DS3H: // ITE IT8689E
                    case Model.B650M_GAMING_X_AX: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("VSoC MOS", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));

                        break;

                    case Model.B650M_D3HX_SI: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1 / Pump", 1));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1 / Pump", 1));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B650M_H: // ITE IT8689E
                    case Model.B650M_S2H: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("Temperature #6", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.B840M_D2H: // ITE IT8696E
                    case Model.B840M_D2HX_SI: // ITE IT8696E
                    case Model.B840M_D2HX_SI_5G: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B840M_D3HP: // ITE IT8696E
                    case Model.B840M_D3HP_WIFI6E: // ITE IT8696E
                    case Model.GIGABYTE_B840M_GAMING_PLUS_WIFI6E: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.B840M_H: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.B850_AI_TOP: // ITE IT8696E
                    case Model.X870_AORUS_INFINITY: // ITE IT8696E
                    case Model.X870_AORUS_TACHYON_ICE: // ITE IT8696E
                    case Model.X870E_AORUS_MASTER: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B850_AORUS_ARI: // ITE IT8696E
                    case Model.B850_AORUS_ELITE_P_ICE: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("VRM MOS", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("PCH", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("System Fan #4 / Pump", 5));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));
                        c.Add(new Control("System Fan #4 / Pump", 5));

                        break;

                    case Model.B850_AORUS_ELITE_X3D: // ITE IT8696E
                    case Model.B850_AORUS_STEALTH: // ITE IT8696E
                    case Model.B850_AORUS_STEALTH_ICE: // ITE IT8696E
                    case Model.X870_AORUS_ELITE_X3D: // ITE IT8696E
                    case Model.X870_AORUS_ELITE_X3D_ICE: // ITE IT8696E
                    case Model.X870_AORUS_STEALTH: // ITE IT8696E
                    case Model.X870_AORUS_STEALTH_ICE: // ITE IT8696E
                    case Model.X870E_AERO_X3D_DARK_WOOD: // ITE IT8696E
                    case Model.X870E_AERO_X3D_WOOD: // ITE IT8696E
                    case Model.X870E_AORUS_ELITE_X3D: // ITE IT8696E
                    case Model.X870E_AORUS_ELITE_X3D_ICE: // ITE IT8696E
                    case Model.X870E_AORUS_MASTER_X3D: // ITE IT8696E
                    case Model.X870E_AORUS_MASTER_X3D_ICE: // ITE IT8696E
                    case Model.X870E_AORUS_PRO_X3D: // ITE IT8696E
                    case Model.X870E_AORUS_PRO_X3D_ICE: // ITE IT8696E
                    case Model.X870E_AORUS_XTREME_X3D_AI_TOP: // ITE IT8696E
                    case Model.X870E_EAGLE_X3D_WIFI7: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("VRM MOS", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("PCH", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.B850I_AORUS_PRO: // ITE IT8696E
                    case Model.X870I_AORUS_PRO_ICE: // ITE IT8696E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("PCH Fan", 2));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("PCH Fan", 2));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.X670_GAMING_X_AX: // ITE IT8689E
                    case Model.X670_GAMING_X_AX_V2: // ITE IT8689E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore Misc", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.TRX50_AERO_D: // ITE IT8689E
                        v.Add(new Voltage("Vcore #1", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore #2", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16 #1", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.TRX50_AI_TOP: // ITE IT8689E
                        v.Add(new Voltage("Vcore #1", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("Vcore SoC", 4));
                        v.Add(new Voltage("Vcore #2", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("Chipset", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16 #1", 3));
                        t.Add(new Temperature("VRM MOS", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("PCH Fan", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("PCH Fan", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    case Model.W790_AI_TOP: // ITE IT8696E
                        v.Add(new Voltage("VCCIN", 0));
                        v.Add(new Voltage("+3.3V", 1, 6.49f, 10));
                        v.Add(new Voltage("+12V", 2, 5f, 1));
                        v.Add(new Voltage("+5V", 3, 1.5f, 1));
                        v.Add(new Voltage("VCCVNN", 4));
                        v.Add(new Voltage("PCH +0.82V", 5));
                        v.Add(new Voltage("PCH +1.8V", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("AVCC3", 9, true));
                        t.Add(new Temperature("System #1", 0));
                        t.Add(new Temperature("PCH", 1));
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("PCIe x16", 3));
                        t.Add(new Temperature("VRM MOS #1", 4));
                        t.Add(new Temperature("External #1", 5));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("System Fan #1", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("System Fan #1", 1));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 3));
                        c.Add(new Control("CPU Optional Fan", 4));

                        break;

                    default:
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("Voltage #3", 2, true));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10, 0, true));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));

                        for (int i = 0; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;
            case Manufacturer.Biostar:
                switch (model)
                {
                    case Model.B660GTN: //IT8613E
                        // This board has some problems with their app controlling fans that I was able to replicate here so I guess is a BIOS problem with the pins.
                        // Biostar is aware so expect changes in the control pins with new bios.
                        // In the meantime, it's possible to control CPUFAN and CPUOPT1m but not SYSFAN1.
                        // The parameters are extracted from the Biostar app config file.
                        v.Add(new Voltage("Vcore", 0, 0, 1));
                        v.Add(new Voltage("DIMM", 1, 0, 1));
                        v.Add(new Voltage("+12V", 2, 5, 1)); // Reads higher than it should.
                        v.Add(new Voltage("+5V", 3, 147, 100)); // Reads higher than it should.
                        // Commented because I don't know if it makes sense.
                        //v.Add(new Voltage("VCC ST", 4)); // Reads 4.2V.
                        //v.Add(new Voltage("CPU Input Auxiliary", 5)); // Reads 2.2V.
                        //v.Add(new Voltage("CPU GT", 6)); // Reads 2.6V.
                        //v.Add(new Voltage("+3V Standby", 7, 10, 10)); // Reads 5.8V ?
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10)); // Reads higher than it should at 3.4V.
                        t.Add(new Temperature("System 1", 0));
                        t.Add(new Temperature("System 2", 1)); // Not sure what sensor is this.
                        t.Add(new Temperature("CPU", 2));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional fan", 2));
                        f.Add(new Fan("System Fan", 4));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("CPU Optional Fan", 2));
                        c.Add(new Control("System Fan", 4));

                        break;

                    case Model.X670E_Valkyrie: //IT8625E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("+12V", 2, 10, 2));
                        // Voltage of unknown use
                        v.Add(new Voltage("Voltage #4", 3, true));
                        // The biostar utility shows CPU MISC Voltage.
                        v.Add(new Voltage("Voltage #5", 4));
                        v.Add(new Voltage("VDDP", 5));
                        v.Add(new Voltage("VSoC", 6));

                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("VRM", 1));
                        t.Add(new Temperature("System", 2));

                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("CPU Optional Fan", 1));
                        for (int i = 2; i < superIO.Fans.Length; i++)
                            f.Add(new Fan($"System Fan #{i - 1}", i));

                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("CPU Optional Fan", 1));
                        for (int i = 2; i < superIO.Controls.Length; i++)
                            c.Add(new Control($"System Fan #{i - 1}", i));

                        break;

                    default:
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("Voltage #3", 2, true));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10, 0, true));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));

                        for (int i = 0; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;
            case Manufacturer.Shuttle:
                switch (model)
                {
                    case Model.FH67: // IT8772E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM", 1));
                        v.Add(new Voltage("PCH VCCIO", 2));
                        v.Add(new Voltage("CPU VCCIO", 3));
                        v.Add(new Voltage("Graphics", 4));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("System", 0));
                        t.Add(new Temperature("CPU", 1));
                        f.Add(new Fan("Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));

                        break;

                    default:
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("Voltage #3", 2, true));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10, 0, true));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));

                        for (int i = 0; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;

            default:
                v.Add(new Voltage("Voltage #1", 0, true));
                v.Add(new Voltage("Voltage #2", 1, true));
                v.Add(new Voltage("Voltage #3", 2, true));
                v.Add(new Voltage("Voltage #4", 3, true));
                v.Add(new Voltage("Voltage #5", 4, true));
                v.Add(new Voltage("Voltage #6", 5, true));
                v.Add(new Voltage("Voltage #7", 6, true));
                v.Add(new Voltage("+3V Standby", 7, 10, 10, 0, true));
                v.Add(new Voltage("CMOS Battery", 8, 10, 10));

                for (int i = 0; i < superIO.Temperatures.Length; i++)
                    t.Add(new Temperature("Temperature #" + (i + 1), i));

                for (int i = 0; i < superIO.Fans.Length; i++)
                    f.Add(new Fan("Fan #" + (i + 1), i));

                for (int i = 0; i < superIO.Controls.Length; i++)
                    c.Add(new Control("Fan #" + (i + 1), i));

                break;
        }
    }

    private static void GetIteConfigurationsC(ISuperIO superIO, Manufacturer manufacturer, Model model, IList<Voltage> v, IList<Temperature> t, IList<Fan> f, IList<Control> c)
    {
        switch (manufacturer)
        {
            case Manufacturer.Gigabyte:
                switch (model)
                {
                    case Model.AX370_Gaming_K7: // IT8792E
                    case Model.AX370_Gaming_5: // IT8792E
                        v.Add(new Voltage("Voltage #0", 0));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("Chipset Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VDD 1.8V", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10f));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1f, 1f));
                        v.Add(new Voltage("CMOS Battery", 8, 1f, 1f));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.X570_AORUS_MASTER: // IT879XE
                    case Model.X570_AORUS_PRO:
                    case Model.X570_AORUS_ULTRA:
                        v.Add(new Voltage("Voltage #0", 0));
                        v.Add(new Voltage("DDRVTT AB", 1));
                        v.Add(new Voltage("Chipset Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VDD 1.8V", 4));
                        v.Add(new Voltage("PM CLDO 1.2V", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1f, 1f));
                        v.Add(new Voltage("CMOS Battery", 8, 1f, 1f));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.B550_AORUS_MASTER: // ITE IT8792E
                    case Model.B550_AORUS_PRO:
                    case Model.B550_AORUS_PRO_AC:
                    case Model.B550_AORUS_PRO_AX:
                    case Model.B550_VISION_D:
                        v.Add(new Voltage("Voltage #0", 0));
                        v.Add(new Voltage("DDRVTT AB", 1));
                        v.Add(new Voltage("Chipset Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VDD 1.8V", 4));
                        v.Add(new Voltage("PM 2.5V", 5, 6.5F, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1f, 1f));
                        v.Add(new Voltage("CMOS Battery", 8, 1f, 1f));
                        t.Add(new Temperature("PCIe x4", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.X470_AORUS_GAMING_7_WIFI: // ITE IT8792
                        v.Add(new Voltage("Voltage #0", 0, 0, 1));
                        v.Add(new Voltage("DDR VTT", 1, 0, 1));
                        v.Add(new Voltage("Chipset Core", 2, 0, 1));
                        v.Add(new Voltage("Voltage #3", 3, 0, 1));
                        v.Add(new Voltage("CPU VDD 1.8V", 4, 0, 1));
                        v.Add(new Voltage("Chipset Core +2.5V", 5, 6.49F, 10));
                        v.Add(new Voltage("Voltage #6", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));

                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z390_AORUS_PRO: // IT879XE
                        v.Add(new Voltage("VCore", 0));
                        v.Add(new Voltage("DDRVTT AB", 1));
                        v.Add(new Voltage("Chipset Core", 2));
                        v.Add(new Voltage("Voltage #3", 3, true));
                        v.Add(new Voltage("VCCIO", 4));
                        v.Add(new Voltage("DDR VPP", 5, 6.5F, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1f, 1f));
                        v.Add(new Voltage("CMOS Battery", 8, 1f, 1f));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #6 / Pump", 0));
                        f.Add(new Fan("System Fan #5 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #6 / Pump", 0));
                        c.Add(new Control("System Fan #5 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z790_AORUS_PRO_X: // ITE IT87952E
                    case Model.Z690_AORUS_PRO:
                    case Model.Z690_AORUS_MASTER: // ITE IT87952E
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("DIMM I/O", 1));
                        v.Add(new Voltage("Chipset +0.82V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU System Agent", 4));
                        v.Add(new Voltage("Chipset +1.8V", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("PCIe x4", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));
                        break;

                    case Model.X870E_AORUS_PRO:
                    case Model.X870E_AORUS_PRO_ICE: // ITE IT87952E
                    case Model.X870E_AORUS_XTREME_AI_TOP: // ITE IT87952E
                        v.Add(new Voltage("Voltage #0", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("PM VCC 1.8V", 2));
                        v.Add(new Voltage("Voltage #3", 3));
                        v.Add(new Voltage("CPU VDD 1.8V", 4));
                        v.Add(new Voltage("PM VDD 1V", 5));
                        v.Add(new Voltage("Voltage #6", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x4", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));
                        break;

                    case Model.X870_AORUS_ELITE_WIFI7: // ITE IT87952E
                    case Model.X870_AORUS_ELITE_WIFI7_ICE: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("PM VCC 1.8V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VDD 1.8V", 4));
                        v.Add(new Voltage("PM VDD 1V", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("PCIe x4", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));
                        break;

                    case Model.Z170X_DESIGNARE:
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));

                        break;

                    case Model.Z170X_GAMING_GT:
                    case Model.Z170X_GAMINGG1:
                    case Model.Z170X_SOC_FORCE:
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("System #2", 1));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("CPU Optional Fan", 1));
                        f.Add(new Fan("System Fan #1", 2));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("CPU Optional Fan", 1));
                        c.Add(new Control("System Fan #1", 2));

                        break;

                    case Model.C246_WU4: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #3 / Pump", 0));
                        f.Add(new Fan("System Fan #4 / Pump", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("System Fan #3 / Pump", 0));
                        c.Add(new Control("System Fan #4 / Pump", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.Z270X_GAMING_5: // ITE IT8792E
                    case Model.Z270X_GAMING_K7: // ITE IT8792E
                    case Model.Z270X_GAMING_SOC: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));

                        break;

                    case Model.Z270X_GAMING_7: // ITE IT8792E
                    case Model.Z270X_GAMING_8: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z270X_GAMING_9: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x16 #2", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z270X_UD5: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #4 / Pump", 0));
                        f.Add(new Fan("System Fan #2", 1));
                        f.Add(new Fan("System Fan #3", 2));
                        c.Add(new Control("System Fan #4 / Pump", 0));
                        c.Add(new Control("System Fan #2", 1));
                        c.Add(new Control("System Fan #3", 2));

                        break;

                    case Model.Z370_AORUS_GAMING_5: // ITE IT8792E
                    case Model.Z370_AORUS_GAMING_7: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("HPWR Fan / Pump", 0));
                        f.Add(new Fan("System Fan #5 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("HPWR Fan / Pump", 0));
                        c.Add(new Control("System Fan #5 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z370_AORUS_GAMING_7_OP: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5", 0));
                        f.Add(new Fan("System Fan #6", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5", 0));
                        c.Add(new Control("System Fan #6", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z390_AORUS_MASTER: // ITE IT8792E
                    case Model.Z390_AORUS_PRO_WIFI: // ITE IT8792E
                    case Model.Z390_AORUS_ULTRA: // ITE IT8792E
                    case Model.Z390_AORUS_XTREME: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #6 / Pump", 0));
                        f.Add(new Fan("System Fan #5 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #6 / Pump", 0));
                        c.Add(new Control("System Fan #5 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z390_AORUS_XTREME_WATERFORCE5G: // ITE IT8792E
                    case Model.Z390_AORUS_XTREME_WATERFORCE: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #6 / Pump", 0));
                        f.Add(new Fan("System Fan #5 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #6 / Pump", 0));
                        c.Add(new Control("System Fan #5 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.W480_VISION_D: // ITE IT8792E
                    case Model.Z490_AORUS_MASTER: // ITE IT8792E
                    case Model.Z490_AORUS_MASTER_WF: // ITE IT8792E
                    case Model.Z490_AORUS_PRO_AX: // ITE IT8792E
                    case Model.Z490_AORUS_ULTRA: // ITE IT8792E
                    case Model.Z490_AORUS_ULTRA_GU: // ITE IT8792E
                    case Model.Z490_AORUS_XTREME: // ITE IT8792E
                    case Model.Z490_VISION_D: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #6 / Pump", 0));
                        f.Add(new Fan("System Fan #5 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #6 / Pump", 0));
                        c.Add(new Control("System Fan #5 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.W480_VISION_W: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #3 / Pump", 0));
                        f.Add(new Fan("System Fan #4 / Pump", 1));
                        f.Add(new Fan("System Fan #2", 2));
                        c.Add(new Control("System Fan #3 / Pump", 0));
                        c.Add(new Control("System Fan #4 / Pump", 1));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.Z490_AORUS_XTREME_WF: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #6 / Pump", 0));
                        f.Add(new Fan("System Fan #5 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #6 / Pump", 0));
                        c.Add(new Control("System Fan #5 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z590_AORUS_MASTER: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("PCH +1.8V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5", 0));
                        f.Add(new Fan("System Fan #6", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5", 0));
                        c.Add(new Control("System Fan #6", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z590_AORUS_PRO_AX: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH +1.8V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x4", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z590_AORUS_TACHYON: // ITE IT87952E
                    case Model.Z590_AORUS_XTREME: // ITE IT87952E
                    case Model.Z590_VISION_D: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH +1.8V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z590_AORUS_ULTRA: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH +1.8V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5", 0));
                        f.Add(new Fan("System Fan #6", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5", 0));
                        c.Add(new Control("System Fan #6", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z590_VISION_G: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("PCH +1.8V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x4", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.C621_AORUS_XTREME:
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP A/B/C", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x16 #2", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #6 / Pump", 0));
                        f.Add(new Fan("System Fan #5 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #6 / Pump", 0));
                        c.Add(new Control("System Fan #5 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.TRX40_AORUS_MASTER: // ITE IT8792E
                    case Model.TRX40_AORUS_PRO_WIFI: // ITE IT8792E
                    case Model.TRX40_DESIGNARE: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VPP A/B", 1, 6.49f, 10));
                        v.Add(new Voltage("Chipset Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VDD 1.8V", 4));
                        v.Add(new Voltage("DDR VPP C/D", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x16 #2", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5A / Pump", 0));
                        f.Add(new Fan("System Fan #6A / Pump", 1));
                        f.Add(new Fan("MOS Fan", 2));
                        c.Add(new Control("System Fan #5A / Pump", 0));
                        c.Add(new Control("System Fan #6A / Pump", 1));
                        c.Add(new Control("MOS Fan", 2));

                        break;

                    case Model.TRX40_AORUS_XTREME: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VPP A/B", 1, 6.49f, 10));
                        v.Add(new Voltage("Chipset Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VDD 1.8V", 4));
                        v.Add(new Voltage("DDR VPP C/D", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x16 #2", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5A / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5A / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.X299_AORUS_GAMING_3_PRO: // ITE IT8792E
                    case Model.X299_AORUS_GAMING_3: // ITE IT8792E
                    case Model.X299_AORUS_GAMING_7: // ITE IT8792E
                    case Model.X299_AORUS_GAMING_9: // ITE IT8792E
                    case Model.X299_AORUS_ULTRA_GAMING_PRO: // ITE IT8792E
                    case Model.X299_AORUS_ULTRA_GAMING: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Vcore", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("CPU Mesh", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x16 #2", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("HPWR Fan / Pump", 0));
                        f.Add(new Fan("System Fan #5 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("HPWR Fan / Pump", 0));
                        c.Add(new Control("System Fan #5 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.X299_AORUS_GAMING_7_PRO: // ITE IT8792E
                    case Model.X299_AORUS_MASTER: // ITE IT8792E
                    case Model.X299_DESIGNARE_EX: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Vcore", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("CPU Mesh", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x16 #2", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #6 / Pump", 0));
                        f.Add(new Fan("System Fan #5 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #6 / Pump", 0));
                        c.Add(new Control("System Fan #5 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.X299_AORUS_GAMING: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VPP A/B", 1, 6.49f, 10));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("DDR VPP C/D", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("HPWR Fan / Pump", 0));
                        c.Add(new Control("HPWR Fan / Pump", 0));

                        break;

                    case Model.X299_UD4_PRO: // ITE IT8792E
                    case Model.X299_UD4: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Vcore", 1));
                        v.Add(new Voltage("PCH Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("CPU Mesh", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x16 #2", 0));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("HPWR Fan / Pump", 0));
                        f.Add(new Fan("System Fan #5 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("HPWR Fan / Pump", 0));
                        c.Add(new Control("System Fan #5 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.X299X_AORUS_MASTER:
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("Voltage #3", 2, true));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("CPU Mesh", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x16 #2", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #6 / Pump", 0));
                        f.Add(new Fan("System Fan #5 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #6 / Pump", 0));
                        c.Add(new Control("System Fan #5 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.B660_AORUS_MASTER: // ITE IT87952E
                    case Model.B760_AORUS_MASTER_DDR4: // ITE IT87952E
                    case Model.Z690_AERO_G: // ITE IT87952E
                    case Model.Z790_A_PRO_X_WIFI7: // ITE IT87952E
                    case Model.Z790_AERO_G: // ITE IT87952E
                    case Model.Z790_AORUS_MASTER: // ITE IT87952E
                    case Model.Z790_AORUS_MASTER_X: // ITE IT87952E
                    case Model.Z790_AORUS_XTREME: // ITE IT87952E
                    case Model.Z790_AORUS_XTREME_X: // ITE IT87952E
                    case Model.Z790_AORUS_XTREME_X_ICE: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("CPU VDD2", 1));
                        v.Add(new Voltage("PCH +0.82V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU System Agent", 4));
                        v.Add(new Voltage("PCH +1.8V", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x4", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.B660_AORUS_MASTER_DDR4: // ITE IT87952E
                    case Model.Z690_AERO_G_DDR4: // ITE IT87952E
                    case Model.Z690_AORUS_PRO_DDR4: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("PCH +0.82V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU System Agent", 4));
                        v.Add(new Voltage("PCH +1.8V", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x4", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z690_AERO_D: // ITE IT87952E
                    case Model.Z690_AORUS_TACHYON: // ITE IT87952E
                    case Model.Z690_AORUS_XTREME: // ITE IT87952E
                    case Model.Z690_AORUS_XTREME_WB: // ITE IT87952E
                    case Model.Z790_AORUS_TACHYON: // ITE IT87952E
                    case Model.Z790_AORUS_TACHYON_X: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("CPU VDD2", 1));
                        v.Add(new Voltage("PCH +0.82V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU System Agent", 4));
                        v.Add(new Voltage("PCH +1.8V", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.W880_AI_TOP: // ITE IT87952E
                    case Model.Z890_AERO_D: // ITE IT87952E
                    case Model.Z890_AI_TOP: // ITE IT87952E
                    case Model.Z890_AORUS_ELITE_X_ICE: // ITE IT87952E
                    case Model.Z890_AORUS_MASTER: // ITE IT87952E
                    case Model.Z890_AORUS_PRO_ICE: // ITE IT87952E
                    case Model.Z890_AORUS_XTREME_AI_TOP: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("CPU VDD2", 1));
                        v.Add(new Voltage("PCH +0.82V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("PCH +1.8V", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x4", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z890_AORUS_MASTER_AI_TOP: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("CPU VDD2", 1));
                        v.Add(new Voltage("PCH +0.82V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VCCIO", 4));
                        v.Add(new Voltage("PCH +1.8V", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.Z890_AORUS_TACHYON_DUO_X_ICE: // ITE IT87952E
                    case Model.Z890_AORUS_TACHYON_ICE: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("CPU VDD2", 1));
                        v.Add(new Voltage("PCH +0.82V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("PCH +1.8V", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.X470_AORUS_GAMING_5_WIFI: // ITE IT8792E
                    case Model.X470_AORUS_ULTRA_GAMING: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("Chipset Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VDD 1.8V", 4));
                        v.Add(new Voltage("DDR VPP A/B", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.X470_AORUS_GAMING_7_WIFI_50: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("Chipset Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VDD 1.8V", 4));
                        v.Add(new Voltage("Chipset Core +2.5V", 5, 6.49f, 10));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.X570_AORUS_PRO_WIFI: // ITE IT8792E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("DDR VTT A/B", 1));
                        v.Add(new Voltage("Chipset Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VDD 1.8V", 4));
                        v.Add(new Voltage("PM CLDO 1.2V", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.X570_AORUS_XTREME: // ITE IT8792E
                    case Model.X570S_AERO_G: // ITE IT87952E
                    case Model.X570S_AORUS_MASTER: // ITE IT87952E
                    case Model.X570S_AORUS_PRO_AX: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("Chipset Core", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VDD 1.8V", 4));
                        v.Add(new Voltage("PM CLDO 1.2V", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.B650_AERO_G: // ITE IT8792E
                    case Model.B650_AORUS_PRO_AX: // ITE IT8792E
                    case Model.B650E_AORUS_MASTER: // ITE IT8792E
                    case Model.B650E_AORUS_PRO_X_USB4: // ITE IT8792E
                    case Model.B650E_AORUS_TACHYON: // ITE IT8792E
                    case Model.B850_AORUS_STEALTH: // ITE IT87952E
                    case Model.B850_AORUS_STEALTH_ICE: // ITE IT87952E
                    case Model.X670E_AORUS_MASTER: // ITE IT8792E
                    case Model.X670E_AORUS_PRO_X: // ITE IT8792E
                    case Model.X870_AORUS_STEALTH: // ITE IT87952E
                    case Model.X870_AORUS_STEALTH_ICE: // ITE IT87952E
                    case Model.X870E_AORUS_MASTER: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("PM VCC 1.8V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VDD 1.8V", 4));
                        v.Add(new Voltage("PM VDD 1V", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x4", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.B850_AI_TOP: // ITE IT87952E
                    case Model.X870_AORUS_INFINITY: // ITE IT87952E
                    case Model.X870_AORUS_TACHYON_ICE: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("PM VCC 1.8V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VDD 1.8V", 4));
                        v.Add(new Voltage("PM VDD 1V", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.B850_AORUS_ELITE_X3D: // ITE IT87952E
                    case Model.X870_AORUS_ELITE_X3D: // ITE IT87952E
                    case Model.X870_AORUS_ELITE_X3D_ICE: // ITE IT87952E
                    case Model.X870E_AORUS_ELITE_X3D: // ITE IT87952E
                    case Model.X870E_AORUS_ELITE_X3D_ICE: // ITE IT87952E
                    case Model.X870E_AORUS_MASTER_X3D: // ITE IT87952E
                    case Model.X870E_AORUS_MASTER_X3D_ICE: // ITE IT87952E
                    case Model.X870E_AORUS_PRO_X3D: // ITE IT87952E
                    case Model.X870E_AORUS_PRO_X3D_ICE: // ITE IT87952E
                    case Model.X870E_EAGLE_X3D_WIFI7: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("PM VCC 1.8V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x4", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.X870E_AERO_X3D_DARK_WOOD: // ITE IT87952E
                    case Model.X870E_AERO_X3D_WOOD: // ITE IT87952E
                    case Model.X870E_AORUS_XTREME_X3D_AI_TOP: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("PM VCC 1.8V", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x8", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.TRX50_AERO_D: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("CPU VDD11 S3", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VDD 1.8V S5", 4));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x16 #2", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    case Model.TRX50_AI_TOP: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("CPU VDD11 S3", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("CPU VDD 1.8V S5", 4));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("PCIe x16 #2", 0));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("System #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("MOS Fan #1", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("MOS Fan #1", 2));

                        break;

                    case Model.W790_AI_TOP: // ITE IT87952E
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("VCCDHV", 1));
                        v.Add(new Voltage("VCCINFAON", 2));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("VCCFAEHV", 4));
                        v.Add(new Voltage("VCCFAFIVRA", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        t.Add(new Temperature("External #2", 1));
                        t.Add(new Temperature("VRM MOS #2", 2));
                        f.Add(new Fan("System Fan #5 / Pump", 0));
                        f.Add(new Fan("System Fan #6 / Pump", 1));
                        f.Add(new Fan("System Fan #4", 2));
                        c.Add(new Control("System Fan #5 / Pump", 0));
                        c.Add(new Control("System Fan #6 / Pump", 1));
                        c.Add(new Control("System Fan #4", 2));

                        break;

                    default:
                        v.Add(new Voltage("Voltage #1", 0, true));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("Voltage #3", 2, true));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10, 0, true));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));

                        for (int i = 0; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;

            default:
                v.Add(new Voltage("Voltage #1", 0, true));
                v.Add(new Voltage("Voltage #2", 1, true));
                v.Add(new Voltage("Voltage #3", 2, true));
                v.Add(new Voltage("Voltage #4", 3, true));
                v.Add(new Voltage("Voltage #5", 4, true));
                v.Add(new Voltage("Voltage #6", 5, true));
                v.Add(new Voltage("Voltage #7", 6, true));
                v.Add(new Voltage("+3V Standby", 7, 10, 10, 0, true));
                v.Add(new Voltage("CMOS Battery", 8, 10, 10));

                for (int i = 0; i < superIO.Temperatures.Length; i++)
                    t.Add(new Temperature("Temperature #" + (i + 1), i));

                for (int i = 0; i < superIO.Fans.Length; i++)
                    f.Add(new Fan("Fan #" + (i + 1), i));

                for (int i = 0; i < superIO.Controls.Length; i++)
                    c.Add(new Control("Fan #" + (i + 1), i));

                break;
        }
    }

    private static void GetFintekConfiguration(ISuperIO superIO, Manufacturer manufacturer, Model model, IList<Voltage> v, IList<Temperature> t, IList<Fan> f, IList<Control> c)
    {
        switch (manufacturer)
        {
            case Manufacturer.EVGA:
                switch (model)
                {
                    case Model.X58_SLI_Classified: // F71882
                        v.Add(new Voltage("VCC3V", 0, 150, 150));
                        v.Add(new Voltage("Vcore", 1, 47, 100));
                        v.Add(new Voltage("DIMM", 2, 47, 100));
                        v.Add(new Voltage("CPU Termination", 3, 24, 100));
                        v.Add(new Voltage("IOH Vcore", 4, 24, 100));
                        v.Add(new Voltage("+5V", 5, 51, 12));
                        v.Add(new Voltage("+12V", 6, 56, 6.8f));
                        v.Add(new Voltage("+3V Standby", 7, 150, 150));
                        v.Add(new Voltage("CMOS Battery", 8, 150, 150));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("VREG", 1));
                        t.Add(new Temperature("System", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("Power Fan", 1));
                        f.Add(new Fan("Chassis Fan", 2));

                        break;

                    case Model.X58_3X_SLI: // F71882
                        v.Add(new Voltage("VCC3V", 0, 150, 150));
                        v.Add(new Voltage("Vcore", 1, 47, 100));
                        v.Add(new Voltage("DIMM", 2, 47, 100));
                        v.Add(new Voltage("CPU Termination", 3, 24, 100));
                        v.Add(new Voltage("IOH Vcore", 4, 24, 100));
                        v.Add(new Voltage("+5V", 5, 51, 12));
                        v.Add(new Voltage("+12V", 6, 56, 6.8f));
                        v.Add(new Voltage("+3V Standby", 7, 150, 150));
                        v.Add(new Voltage("CMOS Battery", 8, 150, 150));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("VREG", 1));
                        t.Add(new Temperature("System", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("Power Fan", 1));
                        f.Add(new Fan("Chassis Fan", 2));
                        f.Add(new Fan("Chipset Fan", 3));
                        c.Add(new Control("CPU Fan", 0));
                        c.Add(new Control("Power Fan", 1));
                        c.Add(new Control("Chassis Fan", 2));
                        c.Add(new Control("Chipset Fan", 3));

                        break;

                    default:
                        v.Add(new Voltage("VCC3V", 0, 150, 150));
                        v.Add(new Voltage("Vcore", 1));
                        v.Add(new Voltage("Voltage #3", 2, true));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("VSB3V", 7, 150, 150));
                        v.Add(new Voltage("CMOS Battery", 8, 150, 150));

                        for (int i = 0; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        break;
                }

                break;
            case Manufacturer.MSI:
                switch (model)
                {
                    case Model.Z77_MS7751: // F71889AD
                    case Model.Z68_MS7672: // F71889AD
                        v.Add(new Voltage("VCC3V", 0, 150, 150));
                        v.Add(new Voltage("Vcore", 1));
                        v.Add(new Voltage("iGPU", 2));
                        v.Add(new Voltage("+5V", 3, 20, 4.7f));
                        v.Add(new Voltage("+12V", 4, 68, 6.8f));
                        v.Add(new Voltage("DIMM", 5, 150, 150));
                        v.Add(new Voltage("CPU I/O", 6));
                        v.Add(new Voltage("+3.3V", 7, 150, 150));
                        v.Add(new Voltage("CMOS Battery", 8, 150, 150));

                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Probe", 1));
                        t.Add(new Temperature("System", 2));

                        f.Add(new Fan("CPU Fan", 0));
                        for (int i = 1; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("System Fan #" + i, i));

                        c.Add(new Control("CPU Fan", 0));
                        for (int i = 1; i < superIO.Controls.Length; i++)
                            c.Add(new Control("System Fan #" + i, i));

                        break;
                    default:
                        v.Add(new Voltage("VCC3V", 0, 150, 150));
                        v.Add(new Voltage("Vcore", 1));
                        v.Add(new Voltage("Voltage #3", 2, true));
                        v.Add(new Voltage("Voltage #4", 3, true));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));

                        if (superIO.Chip != Chip.F71808E)
                            v.Add(new Voltage("Voltage #7", 6, true));

                        v.Add(new Voltage("VSB3V", 7, 150, 150));
                        v.Add(new Voltage("CMOS Battery", 8, 150, 150));

                        for (int i = 0; i < superIO.Temperatures.Length; i++)
                            t.Add(new Temperature("Temperature #" + (i + 1), i));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan Control #" + (i + 1), i));

                        break;
                }

                break;

            default:
                v.Add(new Voltage("VCC3V", 0, 150, 150));
                v.Add(new Voltage("Vcore", 1));
                v.Add(new Voltage("Voltage #3", 2, true));
                v.Add(new Voltage("Voltage #4", 3, true));
                v.Add(new Voltage("Voltage #5", 4, true));
                v.Add(new Voltage("Voltage #6", 5, true));
                if (superIO.Chip != Chip.F71808E)
                    v.Add(new Voltage("Voltage #7", 6, true));

                v.Add(new Voltage("VSB3V", 7, 150, 150));
                v.Add(new Voltage("CMOS Battery", 8, 150, 150));

                for (int i = 0; i < superIO.Temperatures.Length; i++)
                    t.Add(new Temperature("Temperature #" + (i + 1), i));

                for (int i = 0; i < superIO.Fans.Length; i++)
                    f.Add(new Fan("Fan #" + (i + 1), i));

                for (int i = 0; i < superIO.Controls.Length; i++)
                    c.Add(new Control("Fan #" + (i + 1), i));

                break;
        }
    }

    private static void GetNuvotonConfigurationF(ISuperIO superIO, Manufacturer manufacturer, Model model, IList<Voltage> v, IList<Temperature> t, IList<Fan> f, IList<Control> c)
    {
        switch (manufacturer)
        {
            case Manufacturer.ASUS:
                switch (model)
                {
                    case Model.P8P67: // NCT6776F
                    case Model.P8P67_EVO: // NCT6776F
                    case Model.P8P67_PRO: // NCT6776F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+12V", 1, 11, 1));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+5V", 4, 12, 3));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Auxiliary", 2));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Power Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #2", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #1", 2));

                        break;

                    case Model.P8P67_M_PRO: // NCT6776F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+12V", 1, 11, 1));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+5V", 4, 12, 3));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Power Fan", 3));
                        f.Add(new Fan("Auxiliary Fan", 4));

                        break;

                    case Model.P8Z68_V_PRO: // NCT6776F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+12V", 1, 11, 1));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+5V", 4, 12, 3));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Auxiliary", 2));
                        t.Add(new Temperature("Motherboard", 3));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.P9X79: // NCT6776F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+12V", 1, 11, 1));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+5V", 4, 12, 3));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 3));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    default:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("Temperature #1", 1));
                        t.Add(new Temperature("Temperature #2", 2));
                        t.Add(new Temperature("Temperature #3", 3));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;
            case Manufacturer.ASRock:
                switch (model)
                {
                    case Model.H61M_DGS: // NCT6776F
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+12V", 1, 28, 5));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("#Voltage #5", 4, 0, 1, 0, true));
                        v.Add(new Voltage("+5V", 5, 2, 1));
                        v.Add(new Voltage("#Voltage #7", 6, 0, 1, 0, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        t.Add(new Temperature("CPU", 1));
                        //t.Add(new Temperature("Auxiliary", 2)); // not in bios, duplicate motherboard temp
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Power Fan", 2));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        //c.Add(new Control("Power Fan", 2)); // not in bios, always 100%

                        break;
                    case Model.B85M_DGS:
                        {
                            v.Add(new Voltage("Vcore", 0, 1, 1));
                            v.Add(new Voltage("+12V", 1, 56, 10));
                            v.Add(new Voltage("AVCC", 2, 34, 34));
                            v.Add(new Voltage("+3.3V", 3, 34, 34));
                            v.Add(new Voltage("Voltage #1", 4, true));
                            v.Add(new Voltage("+5V", 5, 12, 3));
                            v.Add(new Voltage("Voltage #3", 6, true));
                            v.Add(new Voltage("+3V Standby", 7, 34, 34));
                            t.Add(new Temperature("CPU", 0));
                            t.Add(new Temperature("Auxiliary", 2));
                            t.Add(new Temperature("Motherboard", 3));
                            f.Add(new Fan("Chassis Fan #1", 0));
                            f.Add(new Fan("CPU Fan", 1));
                            f.Add(new Fan("Power Fan", 2));
                            f.Add(new Fan("Chassis Fan #2", 3));
                            c.Add(new Control("Chassis Fan #2", 0));
                            c.Add(new Control("CPU Fan", 1));
                            c.Add(new Control("Chassis Fan #1", 2));
                        }

                        break;
                    case Model.Z77Pro4M: //NCT6776F
                        v.Add(new Voltage("Vcore", 0, 0, 1));
                        v.Add(new Voltage("+12V", 1, 56, 10));
                        v.Add(new Voltage("AVCC", 2, 10, 10));
                        v.Add(new Voltage("+3.3V", 3, 10, 10));
                        //v.Add(new Voltage("#Unused #4", 4, 0, 1, 0, true));
                        v.Add(new Voltage("+5V", 5, 20, 10));
                        //v.Add(new Voltage("#Unused #6", 6, 0, 1, 0, true));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Auxiliary", 2));
                        t.Add(new Temperature("Motherboard", 3));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    default:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("Temperature #1", 1));
                        t.Add(new Temperature("Temperature #2", 2));
                        t.Add(new Temperature("Temperature #3", 3));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;

            default:
                v.Add(new Voltage("Vcore", 0));
                v.Add(new Voltage("Voltage #2", 1, true));
                v.Add(new Voltage("AVCC", 2, 34, 34));
                v.Add(new Voltage("+3.3V", 3, 34, 34));
                v.Add(new Voltage("Voltage #5", 4, true));
                v.Add(new Voltage("Voltage #6", 5, true));
                v.Add(new Voltage("Voltage #7", 6, true));
                v.Add(new Voltage("+3V Standby", 7, 34, 34));
                v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                t.Add(new Temperature("CPU Core", 0));
                t.Add(new Temperature("Temperature #1", 1));
                t.Add(new Temperature("Temperature #2", 2));
                t.Add(new Temperature("Temperature #3", 3));

                for (int i = 0; i < superIO.Fans.Length; i++)
                    f.Add(new Fan("Fan #" + (i + 1), i));

                for (int i = 0; i < superIO.Controls.Length; i++)
                    c.Add(new Control("Fan #" + (i + 1), i));

                break;
        }
    }

    private static void GetNuvotonConfigurationD(ISuperIO superIO, Manufacturer manufacturer, Model model, int index, IList<Voltage> v, IList<Temperature> t, IList<Fan> f, IList<Control> c)
    {
        switch (manufacturer)
        {
            case Manufacturer.ASRock:
                switch (model)
                {
                    case Model.A320M_HDV: //NCT6779D
                        v.Add(new Voltage("Vcore", 0, 10, 10));
                        v.Add(new Voltage("Chipset 1.05V", 1, 0, 1));
                        v.Add(new Voltage("AVCC", 2, 10, 10));
                        v.Add(new Voltage("+3.3V", 3, 10, 10));
                        v.Add(new Voltage("+12V", 4, 56, 10));
                        v.Add(new Voltage("VcoreRef", 5, 0, 1));
                        v.Add(new Voltage("DIMM", 6, 0, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        //v.Add(new Voltage("#Unused #9", 9, 0, 1, 0, true));
                        //v.Add(new Voltage("#Unused #10", 10, 0, 1, 0, true));
                        //v.Add(new Voltage("#Unused #11", 11, 34, 34, 0, true));
                        v.Add(new Voltage("+5V", 12, 20, 10));
                        //v.Add(new Voltage("#Unused #13", 13, 10, 10, 0, true));
                        //v.Add(new Voltage("#Unused #14", 14, 0, 1, 0, true));

                        //t.Add(new Temperature("#Unused #0", 0));
                        //t.Add(new Temperature("#Unused #1", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        //t.Add(new Temperature("#Unused #3", 3));
                        //t.Add(new Temperature("#Unused #4", 4));
                        t.Add(new Temperature("Auxiliary", 5));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.AB350_Pro4: //NCT6779D
                    case Model.AB350M_Pro4:
                    case Model.AB350M:
                    case Model.Fatal1ty_AB350_Gaming_K4:
                    case Model.AB350M_HDV:
                    case Model.B450_Steel_Legend:
                    case Model.B450M_Steel_Legend:
                    case Model.B450_Pro4:
                    case Model.B450M_Pro4:
                        v.Add(new Voltage("Vcore", 0, 10, 10));
                        //v.Add(new Voltage("#Unused", 1, 0, 1, 0, true));
                        v.Add(new Voltage("AVCC", 2, 10, 10));
                        v.Add(new Voltage("+3.3V", 3, 10, 10));
                        v.Add(new Voltage("+12V", 4, 28, 5));
                        v.Add(new Voltage("Vcore Refin", 5, 0, 1));
                        //v.Add(new Voltage("#Unused #6", 6, 0, 1, 0, true));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        //v.Add(new Voltage("#Unused #9", 9, 0, 1, 0, true));
                        //v.Add(new Voltage("#Unused #10", 10, 0, 1, 0, true));
                        v.Add(new Voltage("Chipset 1.05V", 11, 0, 1));
                        v.Add(new Voltage("+5V", 12, 20, 10));
                        //v.Add(new Voltage("#Unused #13", 13, 0, 1, 0, true));
                        v.Add(new Voltage("+1.8V", 14, 0, 1));
                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Auxiliary", 3));
                        t.Add(new Temperature("VRM", 4));
                        t.Add(new Temperature("Auxiliary Index #2", 5));
                        //t.Add(new Temperature("Temperature #6", 6));

                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("CPU Fan", 1));
                        f.Add(new Fan("CPU Pump", 2));
                        c.Add(new Control("CPU Pump", 2));

                        f.Add(new Fan("Chassis #1", 0));
                        c.Add(new Control("Chassis #1", 0));
                        f.Add(new Fan("Chassis #2", 3));
                        c.Add(new Control("Chassis #2", 3));
                        f.Add(new Fan("Chassis #3", 4));
                        c.Add(new Control("Chassis #3", 4));

                        break;

                    case Model.B450M_Pro4_R2_0:
                        v.Add(new Voltage("Vcore", 0, 10, 10));
                        //v.Add(new Voltage("#Unused #1", 1, 0, 1, 0, true));
                        v.Add(new Voltage("AVCC", 2, 10, 10));
                        v.Add(new Voltage("+3.3V", 3, 10, 10));
                        v.Add(new Voltage("+12V", 4, 28, 5));
                        v.Add(new Voltage("Vcore Refin", 5, 0, 1));
                        //v.Add(new Voltage("#Unused #6", 6, 0, 1, 0, true));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        //v.Add(new Voltage("#Unused #9", 9, 0, 1, 0, true));
                        //v.Add(new Voltage("#Unused #10", 10, 0, 1, 0, true));
                        v.Add(new Voltage("Chipset 1.05V", 11, 0, 1));
                        v.Add(new Voltage("+5V", 12, 20, 10));
                        //v.Add(new Voltage("#Unused #13", 13, 0, 1, 0, true));
                        v.Add(new Voltage("+1.8V", 14, 0, 1));
                        //t.Add(new Temperature("Temperature #1", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        //t.Add(new Temperature("Temperature #3", 3));
                        //t.Add(new Temperature("Temperature #4", 4));
                        //t.Add(new Temperature("Temperature #5", 5));
                        f.Add(new Fan("Chassis #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis #2", 2));
                        f.Add(new Fan("CPU Pump", 3));
                        f.Add(new Fan("Chassis #3", 4));
                        c.Add(new Control("Chassis #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis #2", 2));
                        c.Add(new Control("CPU Pump", 3));
                        c.Add(new Control("Chassis #3", 4));

                        break;

                    case Model.B550M_Pro4: //NCT6796D-R
                        v.Add(new Voltage("Vcore", 0, 10, 10));
                        v.Add(new Voltage("+5V", 1, 2, 1));
                        v.Add(new Voltage("AVCC", 2, 10, 10));
                        v.Add(new Voltage("+3.3V", 3, 10, 10));
                        v.Add(new Voltage("+12V", 4, 56, 10));
                        v.Add(new Voltage("SoC", 5, 0, 1));
                        v.Add(new Voltage("DIMM", 6, 0, 1, 0));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("VPPM", 11, 3, 1));
                        v.Add(new Voltage("+1.8V", 14, 1, 1));

                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU", 8));

                        f.Add(new Fan("Chassis #3", 0));
                        c.Add(new Control("Chassis #3", 0));
                        f.Add(new Fan("CPU1", 1));
                        c.Add(new Control("CPU1", 1));
                        f.Add(new Fan("CPU Pump", 2));
                        c.Add(new Control("CPU Pump", 2));
                        f.Add(new Fan("Chassis #1", 3));
                        c.Add(new Control("Chassis #1", 3));
                        f.Add(new Fan("Chassis #2", 4));
                        c.Add(new Control("Chassis #2", 4));
                        f.Add(new Fan("Chassis #4", 6));
                        c.Add(new Control("Chassis #4", 6));

                        break;

                    case Model.X399_Phantom_Gaming_6: //NCT6779D
                        v.Add(new Voltage("Vcore", 0, 10, 10));
                        v.Add(new Voltage("Chipset 1.05V", 1, 0, 1));
                        v.Add(new Voltage("AVCC", 2, 10, 10));
                        v.Add(new Voltage("+3.3V", 3, 10, 10));
                        v.Add(new Voltage("+12V", 4, 56, 10));
                        v.Add(new Voltage("VDDCR SoC", 5, 0, 1));
                        v.Add(new Voltage("DIMM", 6, 0, 1));
                        v.Add(new Voltage("+3V Standby", 7, 10, 10));
                        v.Add(new Voltage("CMOS Battery", 8, 10, 10));
                        //v.Add(new Voltage("#Unused", 9, 0, 1, 0, true));
                        //v.Add(new Voltage("#Unused", 10, 0, 1, 0, true));
                        //v.Add(new Voltage("#Unused", 11, 0, 1, 0, true));
                        v.Add(new Voltage("+5V", 12, 20, 10));
                        v.Add(new Voltage("+1.8V", 13, 10, 10));
                        //v.Add(new Voltage("unused", 14, 34, 34, 0, true));
                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("Motherboard", 1));
                        t.Add(new Temperature("Auxiliary", 2));
                        t.Add(new Temperature("Chipset", 3));
                        t.Add(new Temperature("Core VRM", 4));
                        t.Add(new Temperature("Core SoC", 5));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.X570_Taichi:
                        v.Add(new Voltage("Vcore", 0, 10, 10));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));

                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU", 8));
                        t.Add(new Temperature("Southbridge", 9));

                        f.Add(new Fan("Chassis #3", 0));
                        f.Add(new Fan("CPU #1", 1));
                        f.Add(new Fan("CPU #2", 2));
                        f.Add(new Fan("Chassis #1", 3));
                        f.Add(new Fan("Chassis #2", 4));
                        f.Add(new Fan("Southbridge Fan", 5));
                        f.Add(new Fan("Chassis #4", 6));

                        c.Add(new Control("Chassis #3", 0));
                        c.Add(new Control("CPU #1", 1));
                        c.Add(new Control("CPU #2", 2));
                        c.Add(new Control("Chassis #1", 3));
                        c.Add(new Control("Chassis #2", 4));
                        c.Add(new Control("Southbridge Fan", 5));
                        c.Add(new Control("Chassis #4", 6));

                        break;

                    case Model.X570_Phantom_Gaming_ITX:
                        v.Add(new Voltage("+12V", 0));
                        v.Add(new Voltage("+5V", 1));
                        v.Add(new Voltage("Vcore", 2));
                        v.Add(new Voltage("Voltage #1", 3));
                        v.Add(new Voltage("DIMM", 4));
                        v.Add(new Voltage("CPU I/O", 5));
                        v.Add(new Voltage("CPU System Agent", 6));
                        v.Add(new Voltage("Voltage #2", 7));
                        v.Add(new Voltage("AVCC3", 8));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("VRef", 10));
                        v.Add(new Voltage("VSB", 11));
                        v.Add(new Voltage("AVSB", 12));
                        v.Add(new Voltage("CMOS Battery", 13));

                        t.Add(new Temperature("Motherboard", 0));
                        //t.Add(new Temperature("System", 1)); //Unused
                        t.Add(new Temperature("CPU", 2));
                        t.Add(new Temperature("Southbridge", 3));
                        f.Add(new Fan("CPU Fan #1", 0)); //CPU_FAN1
                        f.Add(new Fan("Chassis Fan #1", 1)); //CHA_FAN1/WP
                        f.Add(new Fan("CPU Fan #2", 2)); //CPU_FAN2 (WP)
                        f.Add(new Fan("Chipset Fan", 3));

                        c.Add(new Control("CPU Fan #1", 0));
                        c.Add(new Control("Chassis Fan", 1));
                        c.Add(new Control("CPU Fan #2", 2));
                        c.Add(new Control("Chipset Fan", 3));
                        break;

                    case Model.Z690_Extreme:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 20, 10));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 110, 10));
                        v.Add(new Voltage("CPU Input Auxiliary", 5, 1, 1));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3.3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, 1, 1));
                        v.Add(new Voltage("CPU 1.05V", 10, 1, 1));
                        v.Add(new Voltage("Chipset 0.82V", 11, 1, 1));
                        v.Add(new Voltage("Chipset 1.0V", 12));
                        v.Add(new Voltage("CPU System Agent", 13, 1, 1));
                        v.Add(new Voltage("+5V Standby", 14, 2.35f, 1));

                        f.Add(new Fan("CPU Fan #1", 1));
                        f.Add(new Fan("CPU Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #1", 3));
                        f.Add(new Fan("Chassis Fan #2", 4));
                        f.Add(new Fan("Chassis Fan #3", 0));
                        f.Add(new Fan("Chassis Fan #4", 5));
                        f.Add(new Fan("Chassis Fan #5", 6));

                        c.Add(new Control("CPU Fan #1", 1)); // CPU_FAN1
                        c.Add(new Control("CPU Fan #2", 2)); // CPU_FAN2/WP
                        c.Add(new Control("Chassis Fan #1", 3)); // CHA_FAN1/WP
                        c.Add(new Control("Chassis Fan #2", 4)); // CHA_FAN2/WP
                        c.Add(new Control("Chassis Fan #3", 0)); // CHA_FAN3/WP
                        c.Add(new Control("Chassis Fan #4", 5)); // CHA_FAN4/WP
                        c.Add(new Control("Chassis Fan #5", 6)); // CHA_FAN5/WP

                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        break;

                    case Model.Z690_Steel_Legend:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 20, 10));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 110, 10));
                        v.Add(new Voltage("CPU Input Auxiliary", 5, 1, 1));
                        v.Add(new Voltage("DRAM", 6));
                        v.Add(new Voltage("+3.3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, 1, 1));
                        v.Add(new Voltage("CPU 1.05V", 10, 1, 1));
                        v.Add(new Voltage("Chipset 0.82V", 11, 1, 1));
                        v.Add(new Voltage("Chipset 1.0V", 12));
                        v.Add(new Voltage("CPU System Agent", 13, 1, 1));
                        v.Add(new Voltage("+5V Standby", 14, 2.35f, 1));

                        f.Add(new Fan("CPU Fan #1", 1));
                        f.Add(new Fan("CPU Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #1", 3));
                        f.Add(new Fan("Chassis Fan #2", 4));
                        f.Add(new Fan("Chassis Fan #3", 0));
                        f.Add(new Fan("Chassis Fan #4", 5));
                        f.Add(new Fan("Chassis Fan #5", 6));

                        c.Add(new Control("CPU Fan #1", 1)); // CPU_FAN1
                        c.Add(new Control("CPU Fan #2", 2)); // CPU_FAN2/WP
                        c.Add(new Control("Chassis Fan #1", 3)); // CHA_FAN1/WP
                        c.Add(new Control("Chassis Fan #2", 4)); // CHA_FAN2/WP
                        c.Add(new Control("Chassis Fan #3", 0)); // CHA_FAN3/WP
                        c.Add(new Control("Chassis Fan #4", 5)); // CHA_FAN4/WP
                        c.Add(new Control("Chassis Fan #5", 6)); // CHA_FAN5/WP

                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("VRM", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        break;

                    case Model.Z790_Pro_RS:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 20, 10));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 110, 10));
                        v.Add(new Voltage("CPU Input Auxiliary", 5, 1, 1));
                        v.Add(new Voltage("Integrated Memory Controller", 6));
                        v.Add(new Voltage("+3.3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, 1, 1));
                        v.Add(new Voltage("CPU 1.05V", 10, 1, 1));
                        v.Add(new Voltage("Chipset 0.82V", 11, 1, 1));
                        v.Add(new Voltage("Chipset 1.0V", 12));
                        v.Add(new Voltage("CPU System Agent", 13, 1, 1));
                        v.Add(new Voltage("+5V Standby", 14, 2.35f, 1));

                        f.Add(new Fan("CPU Fan #1", 1));
                        f.Add(new Fan("CPU Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #1", 3));
                        f.Add(new Fan("Chassis Fan #2", 4));
                        f.Add(new Fan("Chassis Fan #3", 0));
                        f.Add(new Fan("Chassis Fan #4", 5));
                        f.Add(new Fan("Chassis Fan #5", 6));

                        c.Add(new Control("CPU Fan #1", 1)); // CPU_FAN1
                        c.Add(new Control("CPU Fan #2", 2)); // CPU_FAN2/WP
                        c.Add(new Control("Chassis Fan #1", 3)); // CHA_FAN1/WP
                        c.Add(new Control("Chassis Fan #2", 4)); // CHA_FAN2/WP
                        c.Add(new Control("Chassis Fan #3", 0)); // CHA_FAN3/WP
                        c.Add(new Control("Chassis Fan #4", 5)); // CHA_FAN4/WP
                        c.Add(new Control("Chassis Fan #5", 6)); // CHA_FAN5/WP

                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        break;

                    case Model.X570_Phantom_Gaming_4: // NCT6796D (-R?)
                        // internal on NCT6796D have a 1/2 voltage divider (by way of two 34kOhm resistors)
                        // "Six internal signals connected to the power supplies (CPUVCORE, AVSB, VBAT, VTT, 3VSB, 3VCC)"
                        // "All the internal inputs of the ADC, AVSB, VBAT, 3VSB, 3VCC utilize an integrated voltage divider
                        //  with both resistors equal to 34kOhm"
                        // it seems that VTT doesn't actually have the 1/2 divider

                        // external sources can have whatever divider that gets them in the 0V to 2.048V range

                        // assuming Vf = 0, then Ri = R1 and Rf = R2 (from voltage divider equation)

                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 2, 1));
                        v.Add(new Voltage("AVCC", 2, 1, 1));
                        v.Add(new Voltage("+3.3V", 3, 1, 1));
                        v.Add(new Voltage("+12V", 4, 56, 10));
                        v.Add(new Voltage("CPU SoC", 5));
                        v.Add(new Voltage("DIMM", 6));
                        v.Add(new Voltage("+3V Standby", 7, 1, 1));
                        v.Add(new Voltage("CMOS Battery", 8, 1, 1));
                        v.Add(new Voltage("DIMM Termination", 9));
                        //v.Add(new Voltage("Voltage #11", 10, true)); // unknown. VIN5 pin
                        v.Add(new Voltage("VPPM", 11, 3, 1));
                        v.Add(new Voltage("PREM CPU SoC", 12));
                        v.Add(new Voltage("DIMM Write", 13));
                        v.Add(new Voltage("+1.8V", 14, 1, 1));
                        //v.Add(new Voltage("Voltage #16", 15, true)); // unknown. VIN9 pin

                        t.Add(new Temperature("CPU", 8)); // AKA SMBUSMASTER0
                        t.Add(new Temperature("Chipset", 9)); // AKA SMBUSMASTER1
                        t.Add(new Temperature("Motherboard", 2)); // AKA SYSTIN

                        // no idea what these sources are actually connected to.
                        //t.Add(new Temperature("CPUTIN", 1));
                        //t.Add(new Temperature("Auxiliary Index #0", 3));
                        //t.Add(new Temperature("Auxiliary Index #1", 4));
                        //t.Add(new Temperature("Auxiliary Index #2", 5));
                        //t.Add(new Temperature("Auxiliary Index #3", 6));
                        //t.Add(new Temperature("Auxiliary Index #4", 7));
                        //t.Add(new Temperature("TSENSOR", 8));
                        //t.Add(new Temperature("VIRTUAL_TEMP", 24));

                        // CHA_FAN3 header
                        f.Add(new Fan("Chassis Fan #3", 0));
                        c.Add(new Control("Chassis Fan #3", 0));

                        // CPU_FAN1 header
                        f.Add(new Fan("CPU Fan #1", 1));
                        c.Add(new Control("CPU Fan #1", 1));

                        // CPU_FAN2/WP header
                        f.Add(new Fan("CPU Fan #2", 2));
                        c.Add(new Control("CPU Fan #2", 2));

                        // CHA_FAN1/WP header
                        f.Add(new Fan("Chassis Fan #1", 3));
                        c.Add(new Control("Chassis Fan #1", 3));

                        // CHA_FAN2/WP header
                        f.Add(new Fan("Chassis Fan #2", 4));
                        c.Add(new Control("Chassis Fan #2", 4));

                        // SB_FAN1 header
                        f.Add(new Fan("Chipset Fan", 5));
                        c.Add(new Control("Chipset Fan", 5));

                        // fan/control 6 is not exposed to a header
                        //f.Add(new Fan("Fan #7", 6));
                        //c.Add(new Control("Fan #7", 6));

                        break;

                    case Model.Z790_Taichi:
                        v.Add(new Voltage("+1.8V", 0));
                        v.Add(new Voltage("Chipset 0.82V", 1));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("CPU 1.05V", 4));
                        v.Add(new Voltage("Chipset 1.05V", 12, 5, 100));

                        f.Add(new Fan("Chassis Fan #5", 0));
                        f.Add(new Fan("Chassis Fan #6", 1));
                        f.Add(new Fan("Chassis Fan #3", 6));

                        c.Add(new Control("Chassis Fan #5", 0));
                        c.Add(new Control("Chassis Fan #6", 1));
                        c.Add(new Control("Chassis Fan #3", 6));
                        break;

                    case Model.Z790_Nova_WiFi:
                        if (index != 0)
                        {
                            // second SIO
                            v.Add(new Voltage("1.05V CPU", 0));
                            v.Add(new Voltage("CPU I/O", 1));
                            v.Add(new Voltage("0.82V Chipset", 4));
                            v.Add(new Voltage("1.05V Chipset", 12, 5, 100));

                            f.Add(new Fan("VRM", 0));
                            f.Add(new Fan("MOS", 1));

                            c.Add(new Control("VRM", 0));
                            c.Add(new Control("MOS", 1));
                        }
                        else
                        {
                            v.Add(new Voltage("Vcore", 0));
                            v.Add(new Voltage("+5V", 1, 20, 10));
                            v.Add(new Voltage("+3.3V", 3, 34, 34));
                            v.Add(new Voltage("+12V", 4, 110, 10));
                            v.Add(new Voltage("CPU Input Auxiliary", 5, 1, 1));
                            v.Add(new Voltage("CPU System Agent", 13, 1, 1));
                            v.Add(new Voltage("+5V Standby", 14, 235, 100));

                            f.Add(new Fan("Chassis #3", 0));
                            f.Add(new Fan("CPU #1", 1));
                            f.Add(new Fan("CPU #2", 2));
                            f.Add(new Fan("Chassis #1", 3));
                            f.Add(new Fan("Chassis #2", 4));
                            f.Add(new Fan("Chassis #4", 5));
                            f.Add(new Fan("Chassis #5", 6));

                            c.Add(new Control("Chassis #3", 0));
                            c.Add(new Control("CPU #1", 1));
                            c.Add(new Control("CPU #2", 2));
                            c.Add(new Control("Chassis #1", 3));
                            c.Add(new Control("Chassis #2", 4));
                            c.Add(new Control("Chassis #4", 5));
                            c.Add(new Control("Chassis #5", 6));

                            t.Add(new Temperature("CPU Core", 0));
                            t.Add(new Temperature("Motherboard", 2));
                            t.Add(new Temperature("External #1", 3));
                            t.Add(new Temperature("External #2", 4));
                            t.Add(new Temperature("External #3", 5));
                        }

                        break;

                    case Model.B650M_C: // NCT6799D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+12V", 1, 56, 10));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+5V", 4, 20, 10));
                        v.Add(new Voltage("+1.05V ALW", 5));
                        v.Add(new Voltage("+3.3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, 1, 1));
                        v.Add(new Voltage("Vcore SoC", 10, 1, 1));
                        v.Add(new Voltage("Vcore Misc", 11, 1, 1));
                        v.Add(new Voltage("+1.8V", 13, 1, 1));
                        v.Add(new Voltage("DIMM", 14));

                        t.Add(new Temperature("CPU Core", 9));
                        t.Add(new Temperature("Motherboard", 2));

                        f.Add(new Fan("CPU Fan #1", 1)); // CPU_FAN1
                        f.Add(new Fan("CPU Fan #2", 0)); // CPU_FAN2/WP
                        f.Add(new Fan("Chassis Fan #1", 3)); // CHA_FAN1/WP
                        f.Add(new Fan("Chassis Fan #2", 4)); // CHA_FAN2/WP
                        f.Add(new Fan("Chassis Fan #3", 6)); // CHA_FAN3/WP

                        c.Add(new Control("CPU Fan #1", 1)); // CPU_FAN1
                        c.Add(new Control("CPU Fan #2", 0)); // CPU_FAN2/WP
                        c.Add(new Control("Chassis Fan #1", 3)); // CHA_FAN1/WP
                        c.Add(new Control("Chassis Fan #2", 4)); // CHA_FAN2/WP
                        c.Add(new Control("Chassis Fan #3", 6)); // CHA_FAN3/WP
                        break;

                    case Model.B850M_STEEL_LEGEND_WIFI: // NCT6799D
                        v.Add(new Voltage("Vcore", 0, 10, 10));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));

                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("PCH TS10", 9));
                        t.Add(new Temperature("Thermistor Sensor", 24));

                        f.Add(new Fan("CPU Fan #1", 1)); // CPU_FAN1
                        f.Add(new Fan("CPU Fan #2 / Pump", 0)); // CPU_FAN2/PUMP
                        f.Add(new Fan("Chassis Fan #1", 3)); // CHA_FAN1
                        f.Add(new Fan("Chassis Fan #2", 4)); // CHA_FAN2
                        f.Add(new Fan("Chassis Fan #3", 6)); // CHA_FAN3

                        c.Add(new Control("CPU Fan #1", 1)); // CPU_FAN1
                        c.Add(new Control("CPU Fan #2 / Pump", 0)); // CPU_FAN2/PUMP
                        c.Add(new Control("Chassis Fan #1", 3)); // CHA_FAN1
                        c.Add(new Control("Chassis Fan #2", 4)); // CHA_FAN2
                        c.Add(new Control("Chassis Fan #3", 6)); // CHA_FAN3
                        break;

                    case Model.X870E_TAICHI: // NCT6799D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+12V", 1, 56, 10));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+5V", 4, 20, 10));
                        v.Add(new Voltage("+1.05V Always-on", 5));
                        v.Add(new Voltage("+3.3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Vcore SoC", 10, 1, 1));
                        v.Add(new Voltage("Vcore Misc", 11, 1, 1));
                        v.Add(new Voltage("+1.8V", 13, 1, 1));

                        t.Add(new Temperature("Motherboard", 2));

                        t.Add(new Temperature("Thermistor Sensor #1", 5)); // Thermistor Sensor 1
                        t.Add(new Temperature("Thermistor Sensor #2", 6)); // Thermistor Sensor 2
                        t.Add(new Temperature("Thermistor Sensor #3", 8)); // Thermistor Sensor 3

                        f.Add(new Fan("CPU Fan #1", 1)); // CPU_FAN1
                        f.Add(new Fan("CPU Fan #2", 2)); // CPU_FAN2
                        f.Add(new Fan("AIO Pump", 3)); // AIO_PUMP
                        f.Add(new Fan("Chassis Fan #1", 0)); // CHA_FAN1
                        f.Add(new Fan("Chassis Fan #2", 4)); // CHA_FAN2

                        c.Add(new Control("CPU Fan #1", 1)); // CPU_FAN1
                        c.Add(new Control("CPU Fan #2", 2)); // CPU_FAN2
                        c.Add(new Control("AIO Pump", 3)); // AIO_PUMP
                        c.Add(new Control("Chassis Fan #1", 0)); // CHA_FAN1
                        c.Add(new Control("Chassis Fan #2", 4)); // CHA_FAN2
                        break;

                    case Model.X870E_NOVA_WIFI: //NCT6796D-S
                        // Voltages: (VHIF and VIN10 are monitored in HWiNFO but not identified here yet)
                        v.Add(new Voltage("Vcore", 0)); // CPU Core Voltage
                        v.Add(new Voltage("+12V", 1, 56, 10));  // +12V
                        v.Add(new Voltage("Analog VCC", 2, 34, 34)); // AVCC
                        v.Add(new Voltage("+3.3V", 3, 34, 34)); // +3.3V
                        v.Add(new Voltage("+5V", 4, 20, 10)); // +5V
                        v.Add(new Voltage("+1.05 Standby", 5, 0, 1)); // +1.05V_ALW
                        v.Add(new Voltage("Voltage #4", 6, 0, 1)); // VIN4
                        v.Add(new Voltage("+3V Standby", 7, 34, 34)); // +3VSB
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34)); // VBAT
                        v.Add(new Voltage("CPU Termination", 9, 1, 1)); // VTT
                        v.Add(new Voltage("SoC", 10, 1, 1)); // VDDCR_SOC
                        v.Add(new Voltage("Voltage #6", 11, 34, 34, 0)); // VIN6
                        v.Add(new Voltage("Voltage #2", 12)); // VIN2
                        v.Add(new Voltage("+1.8V", 13, 10, 10, 0)); // +1.8V
                        v.Add(new Voltage("Voltage #7", 14, 0, 1, 0)); // VIN7
                        v.Add(new Voltage("Voltage #9", 15)); // VIN9

                        // Temperatures
                        t.Add(new Temperature("CPU Socket", 0)); // CPUTIN
                        t.Add(new Temperature("Motherboard", 1)); // SYSTIN
                        t.Add(new Temperature("Auxiliary #0", 2)); // AUXTIN0
                        t.Add(new Temperature("Auxiliary #1", 3)); // AUXTIN1
                        t.Add(new Temperature("Thermistor Sensor #1", 4)); // AUXTIN2 (Thermistor Sensor1)
                        t.Add(new Temperature("Thermistor Sensor #2", 5)); // AUXTIN3 (Thermistor Sensor2)
                        t.Add(new Temperature("Auxiliary #4", 6)); // AUXTIN4
                        t.Add(new Temperature("Thermistor Sensor #3", 7)); // AUXTIN5 (Thermistor Sensor3)
                        t.Add(new Temperature("CPU Core", 8)); // SMBUSMASTER0 (CPU Core)
                        t.Add(new Temperature("CPU (PECI)", 9)); // CPU (PECI)
                        t.Add(new Temperature("Virtual", 10)); // VIRTUAL_TEMP

                        // Fans
                        f.Add(new Fan("Chassis Fan #1", 0)); // CHA_FAN1
                        f.Add(new Fan("CPU Fan #1", 1)); // CPU_FAN1
                        f.Add(new Fan("CPU Fan #2", 2)); // CPU_FAN2
                        f.Add(new Fan("AIO Pump", 3)); // AIO_PUMP
                        f.Add(new Fan("Water Pump", 4)); // W_PUMP
                        f.Add(new Fan("Chassis Fan #2", 5)); // CHA_FAN2
                        f.Add(new Fan("Chassis Fan #3", 6)); // CHA_FAN3

                        // Controls
                        c.Add(new Control("Chassis Fan #1", 0)); // CHA_FAN1
                        c.Add(new Control("CPU Fan #1", 1)); // CPU_FAN1
                        c.Add(new Control("CPU Fan #2", 2)); // CPU_FAN2
                        c.Add(new Control("AIO Pump", 3)); // AIO_PUMP
                        c.Add(new Control("Water Pump", 4)); // W_PUMP
                        c.Add(new Control("Chassis Fan #2", 5)); // CHA_FAN2
                        c.Add(new Control("Chassis Fan #3", 6)); // CHA_FAN3
                        break;

                    case Model.B650M_HDV_M_2: //NCT6796D-S
                        v.Add(new Voltage("Vcore", 0)); // CPU Core Voltage
                        v.Add(new Voltage("+12V", 1, 56, 10)); // +12V
                        v.Add(new Voltage("Analog VCC", 2, 34, 34)); // AVCC
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+5V", 4, 20, 10));
                        v.Add(new Voltage("+1.05V Standby", 5, 0, 1)); // +1.05V_ALW
                        v.Add(new Voltage("Voltage #7", 6, 0, 1)); // VIN4
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, 1, 1)); // VTT
                        v.Add(new Voltage("CPU NB/SoC", 10, 1, 1)); // VDDCR_SOC
                        v.Add(new Voltage("CPU Misc", 11, 34, 34)); // VDD_MISC
                        v.Add(new Voltage("Voltage #13", 12, 0, 1)); // VIN2
                        v.Add(new Voltage("+1.8V", 13, 10, 10));
                        v.Add(new Voltage("CPU VDDIO", 14, 0, 1)); // VDDIO
                        v.Add(new Voltage("Voltage #9", 15, 0, 1));
                        // These volates are displayed in HwInfo, but there are only 16 voltage registers currenty defined
                        // They sit at registers 0x470, 0x471
                        //v.Add(new Voltage("VHIF", 16, 34, 34));
                        //v.Add(new Voltage("Voltage #18", 17, 0, 1)); // VIN10

                        t.Add(new Temperature("CPU Socket", 0)); // CPUTIN
                        t.Add(new Temperature("Motherboard", 1)); // SYSTIN
                        t.Add(new Temperature("Auxiliary #0", 2)); // AUXTIN0
                        t.Add(new Temperature("Auxiliary #1", 3)); // AUXTIN1
                        t.Add(new Temperature("T Sensor #1", 4)); // AUXTIN2 (T_SEN1)
                        t.Add(new Temperature("T Sensor #2", 5)); // AUXTIN3 (T_SEN2)
                        t.Add(new Temperature("Auxiliary #4", 6)); // AUXTIN4
                        t.Add(new Temperature("T Sensor #3", 7)); // AUXTIN5 (T_SEN3)
                        t.Add(new Temperature("CPU Core", 8)); // SMBUSMASTER0 (CPU Core)
                        t.Add(new Temperature("CPU (PECI)", 9)); // CPU (PECI)
                        t.Add(new Temperature("Virtual", 10)); // VIRTUAL_TEMP

                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan #1", 1)); // CPU1
                        f.Add(new Fan("CPU Fan #2", 2));
                        f.Add(new Fan("AIO Pump", 3));
                        f.Add(new Fan("Chassis Fan #2", 4)); // Chassis2
                        f.Add(new Fan("Fan #6", 5));
                        f.Add(new Fan("Chassis Fan #3", 6));

                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan #1", 1));
                        c.Add(new Control("CPU Fan #2", 2));
                        c.Add(new Control("AIO Pump", 3));
                        c.Add(new Control("Chassis Fan #2", 4));
                        c.Add(new Control("Fan #6", 5));
                        c.Add(new Control("Chassis Fan #3", 6));
                        break;

                    default:
                        v.Add(new Voltage("Vcore", 0, 10, 10));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("Temperature #1", 1));
                        t.Add(new Temperature("Temperature #2", 2));
                        t.Add(new Temperature("Temperature #3", 3));
                        t.Add(new Temperature("Temperature #4", 4));
                        t.Add(new Temperature("Temperature #5", 5));
                        t.Add(new Temperature("Temperature #6", 6));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;
            case Manufacturer.ASUS:
                string[] fanControlNames;
                switch (model)
                {
                    case Model.P8Z77_V: // NCT6779D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("Auxiliary", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));

                        break;

                    case Model.ROG_MAXIMUS_X_APEX: // NCT6793D
                        v.Add(new Voltage("Vcore", 0, 2, 2));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("CPU Graphics", 6, 2, 2));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Phase Locked Loop", 13));
                        v.Add(new Voltage("CPU VCCIO/IMC", 14));
                        t.Add(new Temperature("CPU (PECI)", 0));
                        t.Add(new Temperature("T2", 1));
                        t.Add(new Temperature("T1", 2));
                        t.Add(new Temperature("CPU", 3));
                        t.Add(new Temperature("PCH", 4));
                        t.Add(new Temperature("Temperature #4", 5));
                        t.Add(new Temperature("Temperature #5", 6));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.Z170_A: //NCT6793D
                        v.Add(new Voltage("Vcore", 0, 2, 2));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, 0, 1, 0, true));
                        v.Add(new Voltage("CPU Graphics", 6, 2, 2));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Phase Locked Loop", 13));
                        v.Add(new Voltage("CPU VCCIO/IMC", 14));
                        t.Add(new Temperature("CPU (PECI)", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU", 3));
                        t.Add(new Temperature("PCH", 4));
                        t.Add(new Temperature("Temperature #4", 5));
                        t.Add(new Temperature("Temperature #5", 6));

                        // CPU Fan Optional uses the same fancontrol as CPU Fan.
                        // Water Pump speed can only be read from the EC.
                        string[] fanNames = ["Chassis Fan 1", "CPU Fan", "Chassis Fan 2", "Chassis Fan 3", "Chassis Fan 4", "CPU Fan Optional"];
                        fanControlNames = ["Chassis Fan 1", "CPU Fan", "Chassis Fan 2", "Chassis Fan 3", "Chassis Fan 4", "Water Pump"];

                        for (int i = 0; i < fanNames.Length; i++)
                            f.Add(new Fan(fanNames[i], i));

                        for (int i = 0; i < fanControlNames.Length; i++)
                            c.Add(new Control(fanControlNames[i], i));

                        break;

                    case Model.B150M_C: //NCT6791D
                    case Model.B150M_C_D3: //NCT6791D
                        v.Add(new Voltage("Vcore", 0, 2, 2));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        //v.Add(new Voltage("Voltage #6", 5, 0, 1, 0, true));
                        //v.Add(new Voltage("CPU Graphics", 6, 2, 2));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("PCH", 9));
                        //v.Add(new Voltage("DIMM", 10, 1, 1));
                        //v.Add(new Voltage("CPU System Agent", 11));
                        //v.Add(new Voltage("PCH Core", 12));
                        //v.Add(new Voltage("Phase Locked Loop", 13));
                        //v.Add(new Voltage("CPU VCCIO/IMC", 14));

                        t.Add(new Temperature("CPU (PECI)", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));

                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("Chassis Fan #2", 2));

                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("System Fan #1", 0));
                        c.Add(new Control("System Fan #2", 2));

                        break;

                    case Model.TUF_GAMING_X570_PLUS_WIFI: //NCT6798D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));

                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 10));

                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 6));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chipset Fan", 4));
                        f.Add(new Fan("AIO Pump", 5));

                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("CPU Optional Fan", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chipset Fan", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;
                    case Model.TUF_GAMING_B550M_PLUS_WIFI: //NCT6798D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("PECI 0", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("System", 2));
                        t.Add(new Temperature("AUX 0", 3));
                        t.Add(new Temperature("AUX 1", 4));
                        t.Add(new Temperature("AUX 2", 5));
                        t.Add(new Temperature("AUX 3", 6));
                        t.Add(new Temperature("AUX 4", 7));
                        t.Add(new Temperature("SMBus 0", 8));
                        t.Add(new Temperature("SMBus 1", 9));
                        t.Add(new Temperature("PECI 1", 10));
                        t.Add(new Temperature("PCH Chip CPU Max", 11));
                        t.Add(new Temperature("PCH Chip", 12));
                        t.Add(new Temperature("PCH CPU", 13));
                        t.Add(new Temperature("PCH MCH", 14));
                        t.Add(new Temperature("Agent 0 DIMM 0", 15));
                        t.Add(new Temperature("Agent 0 DIMM 1", 16));
                        t.Add(new Temperature("Agent 1 DIMM 0", 17));
                        t.Add(new Temperature("Agent 1 DIMM 1", 18));
                        t.Add(new Temperature("Device 0", 19));
                        t.Add(new Temperature("Device 1", 20));
                        t.Add(new Temperature("PECI 0 Calibrated", 21));
                        t.Add(new Temperature("PECI 1 Calibrated", 22));
                        t.Add(new Temperature("Virtual", 23));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.TUF_GAMING_B760M_PLUS_WIFI_D4: //NCT6798D
                        v.Add(new Voltage("Vcore", 0, 15, 136));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("VTT", 9, 1, 1));
                        v.Add(new Voltage("DRAM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        v.Add(new Voltage("Voltage #16", 15, true));
                        v.Add(new Voltage("Voltage #17", 16, true));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Temperature #2", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Temperature #4", 3));
                        t.Add(new Temperature("CPU", 23));

                        fanControlNames = ["Chassis Fan 1", "CPU Fan", "CPU Optional Fan", "Chassis Fan 2", "Chassis Fan 3", "AIO Pump"];
                        System.Diagnostics.Debug.Assert(fanControlNames.Length == superIO.Fans.Length,
                                                        $"Expected {fanControlNames.Length} fan register in the SuperIO chip");

                        System.Diagnostics.Debug.Assert(superIO.Fans.Length == superIO.Controls.Length,
                                                        "Expected counts of cans controls and fan speed registers to be equal");

                        for (int i = 0; i < fanControlNames.Length; i++)
                            f.Add(new Fan(fanControlNames[i], i));

                        for (int i = 0; i < fanControlNames.Length; i++)
                            c.Add(new Control(fanControlNames[i], i));

                        break;

                    case Model.ROG_CROSSHAIR_VIII_HERO: // NCT6798D
                    case Model.ROG_CROSSHAIR_VIII_HERO_WIFI: // NCT6798D
                    case Model.ROG_CROSSHAIR_VIII_DARK_HERO: // NCT6798D
                    case Model.ROG_CROSSHAIR_VIII_FORMULA: // NCT6798D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("CPU SoC", 6));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("DIMM", 13));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("PECI 0", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("AUX 0", 3));
                        t.Add(new Temperature("AUX 1", 4));
                        t.Add(new Temperature("AUX 2", 5));
                        t.Add(new Temperature("AUX 3", 6));
                        t.Add(new Temperature("AUX 4", 7));
                        t.Add(new Temperature("SMBus 0", 8));
                        t.Add(new Temperature("SMBus 1", 9));
                        t.Add(new Temperature("PECI 1", 10));
                        t.Add(new Temperature("PCH Chip CPU Max", 11));
                        t.Add(new Temperature("PCH Chip", 12));
                        t.Add(new Temperature("PCH CPU", 13));
                        t.Add(new Temperature("PCH MCH", 14));
                        t.Add(new Temperature("Agent 0 DIMM 0", 15));
                        t.Add(new Temperature("Agent 0 DIMM 1", 16));
                        t.Add(new Temperature("Agent 1 DIMM 0", 17));
                        t.Add(new Temperature("Agent 1 DIMM 1", 18));
                        t.Add(new Temperature("Device 0", 19));
                        t.Add(new Temperature("Device 1", 20));
                        t.Add(new Temperature("PECI 0 Calibrated", 21));
                        t.Add(new Temperature("PECI 1 Calibrated", 22));
                        t.Add(new Temperature("Virtual", 23));

                        fanControlNames = ["Chassis Fan 1", "CPU Fan", "Chassis Fan 2", "Chassis Fan 3", "High Amp Fan", "Waterpump", "AIO Pump"];
                        System.Diagnostics.Debug.Assert(fanControlNames.Length == superIO.Fans.Length,
                                                        $"Expected {fanControlNames.Length} fan register in the SuperIO chip");

                        System.Diagnostics.Debug.Assert(superIO.Fans.Length == superIO.Controls.Length,
                                                        "Expected counts of cans controls and fan speed registers to be equal");

                        for (int i = 0; i < fanControlNames.Length; i++)
                            f.Add(new Fan(fanControlNames[i], i));

                        for (int i = 0; i < fanControlNames.Length; i++)
                            c.Add(new Control(fanControlNames[i], i));

                        break;

                    case Model.ROG_MAXIMUS_XI_FORMULA: //NC6798D
                    case Model.ROG_MAXIMUS_XI_HERO: //NCT6798D, same fan header layout as the XI Formula
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #8", 5));
                        v.Add(new Voltage("CPU Graphics", 6));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, 1, 1));
                        v.Add(new Voltage("DIMM", 10));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Phase Locked Loop", 13));
                        v.Add(new Voltage("CPU System Agent", 14));

                        t.Add(new Temperature("Motherboard", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU (Weighted)", 6));
                        t.Add(new Temperature("CPU (PECI)", 7));
                        t.Add(new Temperature("CPU", 8));

                        fanControlNames = ["Chassis Fan 1", "CPU Fan", "Chassis Fan 2", "Chassis Fan 3", "High Amp Fan", "Water Pump+", "AIO Pump"];
                        System.Diagnostics.Debug.Assert(fanControlNames.Length == superIO.Fans.Length,
                                                        $"Expected {fanControlNames.Length} fan register in the SuperIO chip");

                        System.Diagnostics.Debug.Assert(superIO.Fans.Length == superIO.Controls.Length,
                                                        "Expected counts of cans controls and fan speed registers to be equal");

                        for (int i = 0; i < fanControlNames.Length; i++)
                            f.Add(new Fan(fanControlNames[i], i));

                        for (int i = 0; i < fanControlNames.Length; i++)
                            c.Add(new Control(fanControlNames[i], i));

                        break;

                    case Model.ROG_MAXIMUS_XII_Z490_FORMULA: //NCT6798D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("3VCC", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("IVR Atom L2 Cluster #1", 5));
                        v.Add(new Voltage("Voltage #7", 6));
                        v.Add(new Voltage("3VSB", 7, 34, 34));
                        v.Add(new Voltage("VBat", 8, 34, 34));
                        v.Add(new Voltage("VTT", 9, 1, 1));
                        v.Add(new Voltage("Voltage #11", 10));
                        v.Add(new Voltage("IVR Atom L2 Cluster #0", 11, 1, 1));
                        v.Add(new Voltage("PCH", 12));
                        v.Add(new Voltage("Voltage #14", 13));
                        v.Add(new Voltage("Voltage #15", 14));

                        t.Add(new Temperature("Temperature #1", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Temperature #4", 4));
                        t.Add(new Temperature("Temperature #5", 5));
                        t.Add(new Temperature("Temperature #6", 6));
                        t.Add(new Temperature("Temperature #7", 7));
                        t.Add(new Temperature("PCH", 12));
                        t.Add(new Temperature("Temperature #9", 21));

                        fanControlNames = ["Chassis Fan 1", "CPU Fan", "Chassis Fan 2", "Chassis Fan 3", "Chassis Fan 4", "Waterpump", "AIO Pump"];

                        System.Diagnostics.Debug.Assert(fanControlNames.Length == superIO.Fans.Length,
                                                        $"Expected {fanControlNames.Length} fan register in the SuperIO chip");

                        System.Diagnostics.Debug.Assert(superIO.Fans.Length == superIO.Controls.Length,
                                                        "Expected counts of cans controls and fan speed registers to be equal");

                        for (int i = 0; i < fanControlNames.Length; i++)
                            f.Add(new Fan(fanControlNames[i], i));

                        for (int i = 0; i < fanControlNames.Length; i++)
                            c.Add(new Control(fanControlNames[i], i));

                        break;

                    case Model.ROG_MAXIMUS_X_HERO_WIFI_AC: //NCT6793D
                        v.Add(new Voltage("Vcore", 0, 2, 2));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("CPU Graphics", 6, 2, 2));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Phase Locked Loop", 13));
                        v.Add(new Voltage("CPU VCCIO/IMC", 14));
                        t.Add(new Temperature("CPU (PECI)", 0));
                        t.Add(new Temperature("T2", 1));
                        t.Add(new Temperature("Motherboard", 2)); //Verified via BIOS and HWinfo. HWinfo had T1 and Motherboard, but thye were the same.
                        t.Add(new Temperature("Temperature #3", 4));
                        t.Add(new Temperature("Temperature #4", 5));
                        t.Add(new Temperature("Temperature #5", 6));

                        // note: CPU_Opt, W_Pump+, EXT_FAN 1 & 2 are on the ASUS EC controller. Together with VRM og PCH temperatures. And additional voltages and power
                        fanControlNames = ["Chassis Fan 1", "CPU Fan", "Chassis Fan 2", "Chassis Fan 3", "AIO Pump", "HAMP"];

                        for (int i = 0; i < fanControlNames.Length; i++)
                            f.Add(new Fan(fanControlNames[i], i));

                        for (int i = 0; i < fanControlNames.Length; i++)
                            c.Add(new Control(fanControlNames[i], i));

                        break;

                    case Model.ROG_MAXIMUS_Z690_FORMULA: //NCT6798D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("3VCC", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("IVR Atom L2 Cluster #1", 5));
                        v.Add(new Voltage("Voltage #7", 6));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, 1, 1));
                        v.Add(new Voltage("Voltage #10", 10));
                        v.Add(new Voltage("IVR Atom L2 Cluster #0", 11, 1, 1));
                        v.Add(new Voltage("PCH", 12));
                        v.Add(new Voltage("Voltage #14", 13));
                        v.Add(new Voltage("Voltage #15", 14));

                        t.Add(new Temperature("Temperature #1", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Temperature #4", 4));
                        t.Add(new Temperature("Temperature #5", 5));
                        t.Add(new Temperature("Temperature #6", 6));
                        t.Add(new Temperature("Temperature #7", 7));
                        t.Add(new Temperature("PCH", 12));
                        t.Add(new Temperature("Temperature #9", 21));

                        fanControlNames = ["Chassis Fan 1", "CPU Fan", "Chassis Fan 2", "Chassis Fan 3", "Chassis Fan 4", "Waterpump", "AIO Pump"];

                        System.Diagnostics.Debug.Assert(fanControlNames.Length == superIO.Fans.Length,
                                                        $"Expected {fanControlNames.Length} fan register in the SuperIO chip");

                        System.Diagnostics.Debug.Assert(superIO.Fans.Length == superIO.Controls.Length,
                                                        "Expected counts of cans controls and fan speed registers to be equal");

                        for (int i = 0; i < fanControlNames.Length; i++)
                            f.Add(new Fan(fanControlNames[i], i));

                        for (int i = 0; i < fanControlNames.Length; i++)
                            c.Add(new Control(fanControlNames[i], i));

                        break;

                    case Model.ROG_MAXIMUS_Z690_HERO: //NCT6798D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("3VCC", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("IVR Atom L2 Cluster #1", 5));
                        v.Add(new Voltage("Voltage #7", 6));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, 1, 1));
                        v.Add(new Voltage("Voltage #11", 10));
                        v.Add(new Voltage("IVR Atom L2 Cluster #0", 11, 1, 1));
                        v.Add(new Voltage("PCH", 12));
                        v.Add(new Voltage("Voltage #14 ", 13));
                        v.Add(new Voltage("Voltage #15", 14));

                        t.Add(new Temperature("CPU Package", 0)); // Matches CPU Package in HWinfo & Armoury Crate.
                        t.Add(new Temperature("CPU (Weighted)", 1)); // Unsure about this one. HWinfo & Armoury Crate doesn't have anything that match my values. Varies from 34 (idle) to 42C (under load). Hwinfo is 31-32C for same.

                        t.Add(new Temperature("Motherboard", 2)); // Matches MB in HWinfo & Armoury Crate.
                        //t.Add(new Temperature("Temperature #4", 4));  // Constant at 15C
                        //t.Add(new Temperature("Temperature #5", 5));  // Varies from 15C to 123C. Probably bogus
                        //t.Add(new Temperature("Temperature #6", 6));  // Constant at 32C
                        //t.Add(new Temperature("Temperature #7", 7));  // Varies from 14C to 124C. Probably bogus
                        t.Add(new Temperature("PCH", 12)); // Chipset. Match HWinfo & Armoury Crate
                        t.Add(new Temperature("CPU", 21)); // Matches CPU in HWinfo & Armoury Crate.

                        // note that CPU Opt Fan is on the ASUS EC controller. Together with VRM, Temperature Sensor, WaterIn, WaterOut and WaterFlow + additional sensors.
                        fanControlNames = ["Chassis Fan 1", "CPU Fan", "Chassis Fan 2", "Chassis Fan 3", "Chassis Fan 4", "Waterpump", "AIO Pump"];

                        System.Diagnostics.Debug.Assert(fanControlNames.Length == superIO.Fans.Length,
                                                        $"Expected {fanControlNames.Length} fan register in the SuperIO chip");

                        System.Diagnostics.Debug.Assert(superIO.Fans.Length == superIO.Controls.Length,
                                                        "Expected counts of cans controls and fan speed registers to be equal");

                        for (int i = 0; i < fanControlNames.Length; i++)
                            f.Add(new Fan(fanControlNames[i], i));

                        for (int i = 0; i < fanControlNames.Length; i++)
                            c.Add(new Control(fanControlNames[i], i));

                        break;

                    case Model.ROG_MAXIMUS_Z690_EXTREME_GLACIAL: //NCT6798D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("3VCC", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("IVR Atom L2 Cluster #1", 5));
                        v.Add(new Voltage("Voltage #7", 6));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, 1, 1));
                        v.Add(new Voltage("Voltage #11", 10));
                        v.Add(new Voltage("IVR Atom L2 Cluster #0", 11, 1, 1));
                        v.Add(new Voltage("PCH", 12));
                        v.Add(new Voltage("Voltage #14", 13));
                        v.Add(new Voltage("Voltage #15", 14));

                        t.Add(new Temperature("Temperature #1", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        //t.Add(new Temperature("Temperature 03", 3));
                        t.Add(new Temperature("Temperature #4", 4));
                        t.Add(new Temperature("Temperature #5", 5));
                        t.Add(new Temperature("Temperature #6", 6));
                        t.Add(new Temperature("Temperature #7", 7));
                        t.Add(new Temperature("PCH", 12));
                        t.Add(new Temperature("Temperature #9", 21));

                        fanControlNames = ["Chassis Fan 1", "CPU Fan", "Radiator Fan 1", "Radiator Fan 2", "Chassis Fan 2", "Water Pump 1", "Water Pump 2"];
                        System.Diagnostics.Debug.Assert(fanControlNames.Length == superIO.Fans.Length,
                                                        $"Expected {fanControlNames.Length} fan register in the SuperIO chip");

                        System.Diagnostics.Debug.Assert(superIO.Fans.Length == superIO.Controls.Length,
                                                        "Expected counts of fan controls and fan speed registers to be equal");

                        for (int i = 0; i < fanControlNames.Length; i++)
                            f.Add(new Fan(fanControlNames[i], i));

                        for (int i = 0; i < fanControlNames.Length; i++)
                            c.Add(new Control(fanControlNames[i], i));

                        break;

                    case Model.ROG_MAXIMUS_Z790_HERO: //NCT6798D
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        //t.Add(new Temperature("Temperature #3", 3));
                        //t.Add(new Temperature("Temperature #4", 4));
                        //t.Add(new Temperature("Temperature #5", 5));
                        //t.Add(new Temperature("Temperature #6", 6));
                        //t.Add(new Temperature("Temperature #7", 7));
                        t.Add(new Temperature("Temperature #8", 8));
                        t.Add(new Temperature("Temperature #9", 9));
                        t.Add(new Temperature("Temperature #10", 10));
                        t.Add(new Temperature("Temperature #11", 11));
                        t.Add(new Temperature("Temperature #12", 12));
                        t.Add(new Temperature("Chipset", 13));
                        t.Add(new Temperature("Temperature #14", 14));
                        t.Add(new Temperature("Temperature #15", 15));
                        t.Add(new Temperature("Temperature #16", 16));
                        t.Add(new Temperature("Temperature #17", 17));
                        t.Add(new Temperature("Temperature #18", 18));
                        t.Add(new Temperature("Temperature #19", 19));
                        t.Add(new Temperature("Temperature #20", 20));
                        t.Add(new Temperature("Temperature #21", 21));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.ROG_MAXIMUS_Z790_DARK_HERO: //NCT6798D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("3VCC", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("IVR Atom L2 Cluster #1", 5));
                        v.Add(new Voltage("Voltage #6", 6));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, 1, 1));
                        v.Add(new Voltage("Voltage #11", 10, 1, 1));
                        v.Add(new Voltage("IVR Atom L2 Cluster #0", 11, 1, 1));
                        v.Add(new Voltage("PCH", 12));
                        v.Add(new Voltage("CPU System Agent", 13, 1, 1));
                        v.Add(new Voltage("CPU Input Auxiliary", 14, 1, 1));
                        v.Add(new Voltage("Voltage #15", 15));

                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 12));
                        t.Add(new Temperature("PCH", 13));
                        t.Add(new Temperature("CPU", 22));

                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));

                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_STRIX_B760_I_GAMING_WIFI: //NCT6798D

                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("3VCC", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, 1, 1));
                        v.Add(new Voltage("IMC VDD", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        v.Add(new Voltage("Voltage #16", 15, true));

                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        t.Add(new Temperature("Thermistor Sensor", 8));
                        t.Add(new Temperature("PCH", 13));
                        t.Add(new Temperature("CPU Calibrated", 22));

                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 5));

                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.ROG_STRIX_Z790_E_GAMING_WIFI_II: //NCT6798D

                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 12));
                        t.Add(new Temperature("PCH", 13));
                        t.Add(new Temperature("CPU", 22));

                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("Chassis FAN #5", 5));
                        f.Add(new Fan("AIO Pump", 6));

                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("Chassis Fan #5", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_STRIX_B550_I_GAMING: //NCT6798D
                        v.Add(new Voltage("Vcore", 0, 10, 10));
                        v.Add(new Voltage("+5V", 1, 4, 1)); //Probably not updating properly
                        v.Add(new Voltage("AVCC", 2, 10, 10));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1)); //Probably not updating properly
                        //v.Add(new Voltage("#Unused #5", 5, 0, 1, 0, true));
                        //v.Add(new Voltage("#Unused #6", 6, 0, 1, 0, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));

                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("PCH Chip CPU Max", 11));
                        t.Add(new Temperature("PCH Chip", 12));
                        t.Add(new Temperature("PCH CPU", 13));
                        t.Add(new Temperature("PCH MCH", 14));
                        t.Add(new Temperature("Agent 0 DIMM 0", 15));
                        //t.Add(new Temperature("Agent 0 DIMM 1", 16));
                        t.Add(new Temperature("Agent 1 DIMM 0", 17));
                        //t.Add(new Temperature("Agent 1 DIMM 1", 18));
                        t.Add(new Temperature("Device 0", 19));
                        t.Add(new Temperature("Device 1", 20));
                        t.Add(new Temperature("PECI 0 Calibrated", 21));
                        t.Add(new Temperature("PECI 1 Calibrated", 22));
                        t.Add(new Temperature("Virtual", 23));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                        {
                            switch (i)
                            {
                                case 0:
                                    f.Add(new Fan("Chassis Fan", 0));
                                    break;
                                case 1:
                                    f.Add(new Fan("CPU Fan", 1));
                                    break;
                                case 4:
                                    f.Add(new Fan("AIO Pump", 4));
                                    break;
                            }
                        }

                        for (int i = 0; i < superIO.Controls.Length; i++)
                        {
                            switch (i)
                            {
                                case 0:
                                    c.Add(new Control("Chassis Fan", 0));
                                    break;
                                case 1:
                                    c.Add(new Control("CPU Fan", 1));
                                    break;
                                case 4:
                                    c.Add(new Control("AIO Pump", 4));
                                    break;
                            }
                        }

                        break;

                    case Model.ROG_ZENITH_II_EXTREME: // NCT6798D
                        // Voltage = value + (value - Vf) * Ri / Rf.
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 6, 1));
                        v.Add(new Voltage("DIMM C/D", 11, 10, 10));
                        v.Add(new Voltage("DIMM A/B", 13));
                        v.Add(new Voltage("Phase Locked Loop", 14));

                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Temperature #3", 3));
                        t.Add(new Temperature("Temperature #4", 4));
                        t.Add(new Temperature("Temperature #5", 5));
                        t.Add(new Temperature("Temperature #6", 6));
                        t.Add(new Temperature("Temperature #7", 7));
                        t.Add(new Temperature("Temperature #21", 21));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                        {
                            switch (i)
                            {
                                case 0:
                                    f.Add(new Fan("Chassis Fan", 0));
                                    break;
                                case 1:
                                    f.Add(new Fan("CPU Fan", 1));
                                    break;
                                case 2:
                                    f.Add(new Fan("CPU Optional Fan", 2));
                                    break;
                                case 4:
                                    f.Add(new Fan("AIO Pump", 4));
                                    break;
                            }
                        }

                        for (int i = 0; i < superIO.Controls.Length; i++)
                        {
                            switch (i)
                            {
                                case 0:
                                    c.Add(new Control("Chassis Fan", 0));
                                    break;
                                case 1:
                                    c.Add(new Control("CPU Fan", 1));
                                    break;
                                case 2:
                                    c.Add(new Control("CPU Optional Fan", 2));
                                    break;
                                case 4:
                                    c.Add(new Control("AIO Pump", 4));
                                    break;
                            }
                        }

                        break;

                    case Model.ROG_STRIX_X570_I_GAMING: //NCT6798D
                        v.Add(new Voltage("Vcore", 0, 10, 10));
                        v.Add(new Voltage("+5V", 1, 4, 1)); //Probably not updating properly
                        v.Add(new Voltage("AVCC", 2, 10, 10));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1)); //Probably not updating properly
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Temperature #3", 3));
                        t.Add(new Temperature("Temperature #4", 4));
                        t.Add(new Temperature("Temperature #5", 5));
                        t.Add(new Temperature("Temperature #6", 6));
                        t.Add(new Temperature("Temperature #7", 7));
                        t.Add(new Temperature("Temperature #21", 21));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                        {
                            switch (i)
                            {
                                case 0:
                                    f.Add(new Fan("Chassis Fan", 0));
                                    break;
                                case 1:
                                    f.Add(new Fan("CPU Fan", 1));
                                    break;
                                case 4:
                                    f.Add(new Fan("AIO Pump", 4));
                                    break;
                            }
                        }

                        for (int i = 0; i < superIO.Controls.Length; i++)
                        {
                            switch (i)
                            {
                                case 0:
                                    c.Add(new Control("Chassis Fan", 0));
                                    break;
                                case 1:
                                    c.Add(new Control("CPU Fan", 1));
                                    break;
                                case 4:
                                    c.Add(new Control("AIO Pump", 4));
                                    break;
                            }
                        }

                        break;

                    case Model.ROG_STRIX_B550_F_GAMING_WIFI: // NCT6798D-R
                        v.Add(new Voltage("Vcore", 0, 2, 2));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU Core", 0));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.TUF_GAMING_A620M_PLUS: // NCT6799D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4.02f, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 10.98f, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        v.Add(new Voltage("Voltage #16", 15, true));

                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Temperature #1", 1));
                        t.Add(new Temperature("Temperature #3", 3));
                        t.Add(new Temperature("Temperature #5", 5));
                        t.Add(new Temperature("Temperature #6", 6));
                        t.Add(new Temperature("Temperature #7", 7));
                        t.Add(new Temperature("Temperature #8", 8));

                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        for (int i = 3; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        for (int i = 3; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.PRIME_B650_PLUS: // NCT6799D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("CPU VDDIO Memory", 10, 1, 1));

                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 3));

                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("AIO Pump", 5));

                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.ROG_CROSSHAIR_X670E_GENE: // NCT6799D
                    case Model.ROG_CROSSHAIR_X670E_HERO:
                        v.Add(new Voltage("Vcore", 0, 15, 136));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("VMISC", 5, 9, 82));
                        v.Add(new Voltage("CPU SoC", 6, 9, 82));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("VTT", 9, 34, 34));
                        v.Add(new Voltage("Chipset 0 VDD", 10, 1, 1));
                        v.Add(new Voltage("Chipset 1 VDD", 11, 1, 1));
                        v.Add(new Voltage("1.8V Standby", 12, 36, 47)); // HWiNFO 1.8V_ALW
                        v.Add(new Voltage("CPU VDDIO", 13, 9, 82));
                        v.Add(new Voltage("1.8V PLL", 14, 17, 36));
                        v.Add(new Voltage("Voltage #16", 15)); // HWiNFO VIN9

                        t.Add(new Temperature("CPU Core", 0)); // PECI_0 / SB-TSI
                        t.Add(new Temperature("Temperature #1", 1)); // CPUTIN, not shown by HWiNFO; rises under load, source unknown (VRM or Socket?)
                        t.Add(new Temperature("Motherboard", 2)); // SYSTIN
                        t.Add(new Temperature("Temperature #8", 8)); // TSENSOR
                        t.Add(new Temperature("CPU", 22)); // PECI_0_CAL

                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));

                        for (int i = 2; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.ROG_STRIX_X670E_A_GAMING_WIFI: // NCT6799D
                    case Model.ROG_STRIX_X670E_E_GAMING_WIFI: // NCT6799D
                    case Model.ROG_STRIX_X670E_F_GAMING_WIFI: // NCT6799D
                        v.Add(new Voltage("Vcore", 0, 2, 2)); // This is wrong
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9)); // This is wrong
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("VRM", 1)); // Aligned with BIOS value ROG_STRIX_X670E_E_GAMING_WIFI
                        t.Add(new Temperature("Motherboard", 2)); // Aligned with Armoury Crate ROG_STRIX_X670E_E_GAMING_WIFI
                        t.Add(new Temperature("Temperature #3", 3)); // No matching temp value
                        t.Add(new Temperature("Temperature #4", 4)); // No matching temp value
                        t.Add(new Temperature("Temperature #5", 5)); // No matching temp value
                        t.Add(new Temperature("Temperature #6", 6)); // No matching temp value
                        t.Add(new Temperature("Thermistor Sensor", 24)); // Aligned with Armoury Crate ROG_STRIX_X670E_E_GAMING_WIFI

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.ROG_STRIX_X870E_E_GAMING_WIFI: // NCT6701D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, true)); // Value does not match any in hwmonnitor
                        v.Add(new Voltage("CPU VDDIO Memory", 10, 1, 1));

                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU", 22));

                        fanControlNames = ["Chassis Fan #1", "CPU Fan", "Chassis Fan #2", "Chassis Fan #3", "Chassis Fan #4", "Chassis Fan #5", "AIO Pump"];

                        System.Diagnostics.Debug.Assert(fanControlNames.Length == superIO.Fans.Length, $"Expected {fanControlNames.Length} fan register in the SuperIO chip");
                        System.Diagnostics.Debug.Assert(superIO.Fans.Length == superIO.Controls.Length, "Expected counts of cans controls and fan speed registers to be equal");

                        for (int i = 0; i < fanControlNames.Length; i++)
                            f.Add(new Fan(fanControlNames[i], i));

                        for (int i = 0; i < fanControlNames.Length; i++)
                            c.Add(new Control(fanControlNames[i], i));

                        break;

                    case Model.PROART_X670E_CREATOR_WIFI: // NCT6799D
                        v.Add(new Voltage("Vcore", 0)); // This is wrong
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        //v.Add(new Voltage("CPU Termination", 9)); // This is wrong
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Thermistor Sensor", 24)); // Aligned with Armoury Crate
                        t.Add(new Temperature("Temperature #1", 1)); // Unknown, Possibly VRM with 23 offset

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.PRIME_X870_P: // NCT6701D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, 34, 34));
                        v.Add(new Voltage("CPU VDDIO Memory", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("+1.8V Standby", 12, true)); // Uknown values needed for tuning, hidden for now
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        v.Add(new Voltage("Voltage #16", 15, true));
                        // All voltage channels above 15 cannot be added?

                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 7));
                        t.Add(new Temperature("CPU", 22));

                        fanControlNames = ["Chassis Fan #1", "CPU Fan", "Chassis Fan #2", "Chassis Fan #3", "CPU_OPT", "Chassis Fan #4", "AIO Pump"];

                        for (int i = 0; i < fanControlNames.Length; i++)
                            f.Add(new Fan(fanControlNames[i], i));

                        for (int i = 0; i < fanControlNames.Length; i++)
                            c.Add(new Control(fanControlNames[i], i));

                        break;

                    case Model.ROG_STRIX_X870_I_GAMING_WIFI: // NCT6701D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4.02f, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 10.98f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("VTT", 9, 34, 34));
                        v.Add(new Voltage("CPU VDDIO Memory", 10, 34, 34));
                        v.Add(new Voltage("VMISC", 11, 34, 34));
                        v.Add(new Voltage("1.8V Standby", 12, 7.66f, 10));

                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));

                        f.Add(new Fan("Chassis", 0));
                        f.Add(new Fan("CPU", 1));
                        f.Add(new Fan("Chipset / Disk", 5));
                        f.Add(new Fan("AIO Pump", 6));

                        c.Add(new Control("Chassis", 0));
                        c.Add(new Control("CPU", 1));
                        c.Add(new Control("Chipset / Disk", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_CROSSHAIR_X870E_APEX: // NCT6701D
                        {
                            v.Add(new Voltage("Vcore", 0, 15, 136));
                            v.Add(new Voltage("+5V", 1, 4, 1));
                            v.Add(new Voltage("AVSB", 2, 34, 34));
                            v.Add(new Voltage("+3.3V", 3, 34, 34));
                            v.Add(new Voltage("+12V", 4, 11, 1));
                            v.Add(new Voltage("VMISC", 5, 9, 82));
                            v.Add(new Voltage("CPU SoC", 6, 9, 82));
                            v.Add(new Voltage("+3V Standby", 7, 34, 34));
                            v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                            v.Add(new Voltage("VTT", 9, 34, 34));
                            v.Add(new Voltage("Chipset 0 VDD", 10, 1, 1));
                            v.Add(new Voltage("Chipset 1 VDD", 11, 1, 1));
                            v.Add(new Voltage("Chipset Standby", 12));
                            v.Add(new Voltage("CPU VDDIO Memory", 13, 9, 82));
                            v.Add(new Voltage("1.8V PLL", 14, 17, 36));

                            // The following mappings only apply when FanXpert is off in Armoury Crate.
                            t.Add(new Temperature("CPU Package", 26)); // CPU PACKAGE
                            t.Add(new Temperature("CPU Socket", 1)); // CPUTIN
                            t.Add(new Temperature("Motherboard", 2)); // SYSTIN
                            t.Add(new Temperature("DIMM Thermistor", 28));

                            // BIOS 1804 or above moved CPU Temp Sensor to 21
                            t.Add(new Temperature("CPU", 21)); // PECI_0_CAL

                            // For BIOS 1803 or older
                            t.Add(new Temperature("CPU", 22)); // PECI_1_CAL

                            // Add all unmapped temperature sensors
                            for (int i = 0; i < superIO.Temperatures.Length; i++)
                            {
                                // 21 and 22 are not used at the same time
                                if (i is not (1 or 2 or 21 or 22 or 26 or 28))
                                {
                                    t.Add(new Temperature($"Temperature #{i}", i));
                                }
                            }

                            fanControlNames = ["Chassis Fan #1", "CPU Fan", "Chassis Fan #2", "Extra Flow Fan", "Unused", "Water Pump", "AIO Pump"];

                            System.Diagnostics.Debug.Assert(fanControlNames.Length == superIO.Fans.Length, $"Expected {fanControlNames.Length} fan register in the SuperIO chip");
                            System.Diagnostics.Debug.Assert(superIO.Fans.Length == superIO.Controls.Length, "Expected counts of fan controls and fan speed registers to be equal");

                            for (int i = 0; i < fanControlNames.Length; i++)
                            {
                                f.Add(new Fan(fanControlNames[i], i));
                            }

                            for (int i = 0; i < fanControlNames.Length; i++)
                            {
                                c.Add(new Control(fanControlNames[i], i));
                            }
                        }

                        break;

                    case Model.ROG_CROSSHAIR_X870E_HERO: // NCT6701D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, true)); // Value does not match any in hwmonitor
                        v.Add(new Voltage("CPU VDDIO Memory", 10, 1, 1));

                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU", 22));

                        fanControlNames = ["Chassis Fan #1", "CPU Fan", "Chassis Fan #2", "Chassis Fan #3", "Chassis Fan #4", "Water Pump", "AIO Pump"];

                        System.Diagnostics.Debug.Assert(fanControlNames.Length == superIO.Fans.Length, $"Expected {fanControlNames.Length} fan register in the SuperIO chip");
                        System.Diagnostics.Debug.Assert(superIO.Fans.Length == superIO.Controls.Length, "Expected counts of fan controls and fan speed registers to be equal");

                        for (int i = 0; i < fanControlNames.Length; i++)
                            f.Add(new Fan(fanControlNames[i], i));

                        for (int i = 0; i < fanControlNames.Length; i++)
                            c.Add(new Control(fanControlNames[i], i));

                        break;

                    case Model.ROG_CROSSHAIR_X870E_GLACIAL: // NCT6701D
                        v.Add(new Voltage("Vcore", 0, 15, 136));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("VMISC", 5, 9, 82));
                        v.Add(new Voltage("CPU SoC", 6, 9, 82));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("VTT", 9, 34, 34));
                        v.Add(new Voltage("Chipset 0 VDD", 10, 1, 1));
                        v.Add(new Voltage("Chipset 1 VDD", 11, 1, 1));
                        v.Add(new Voltage("Chipset Standby", 12));
                        v.Add(new Voltage("CPU VDDIO Memory", 13, 9, 82));
                        v.Add(new Voltage("1.8V PLL", 14, 17, 36));

                        t.Add(new Temperature("VRM", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Temperature #3", 3));
                        t.Add(new Temperature("Temperature #4", 4));
                        t.Add(new Temperature("Temperature #5", 5));
                        t.Add(new Temperature("Temperature #6", 6));
                        t.Add(new Temperature("Temperature #7", 7));
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("Temperature #26", 26));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.PROART_X870E_CREATOR_WIFI: // NCT6701D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));

                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU", 22));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;

                    case Model.PROART_B760_CREATOR_D4: // NCT6798D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("3VCC", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("IVR Atom L2 Cluster #1", 5));
                        v.Add(new Voltage("Voltage #7", 6));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9, 1, 1));
                        v.Add(new Voltage("Voltage #11", 10));
                        v.Add(new Voltage("IVR Atom L2 Cluster #0", 11, 1, 1));
                        v.Add(new Voltage("PCH", 12));
                        v.Add(new Voltage("Voltage #14", 13));
                        v.Add(new Voltage("Voltage #15", 14));

                        t.Add(new Temperature("CPU Package", 0)); // PECI_0, CPU Package
                        t.Add(new Temperature("CPU", 1)); // CPUTIN, CPU
                        t.Add(new Temperature("Motherboard", 2)); // SYSTIN, MOTHERBOARD
                        t.Add(new Temperature("Thermistor Sensor", 8)); // TSENSOR
                        t.Add(new Temperature("PCH", 13)); // PCH_CHIP_TEMP
                        t.Add(new Temperature("PECI 0 Calibrated", 22)); // PECI_0_CAL, CPU

                        f.Add(new Fan("Chassis Fan #1", 0)); // CHA_FAN_1
                        f.Add(new Fan("CPU Fan", 1)); // CPU_FAN
                        f.Add(new Fan("Chassis Fan #2", 2)); // CHA_FAN_2
                        f.Add(new Fan("Chassis Fan #3", 3)); // CHA_FAN_3
                        f.Add(new Fan("Chassis Fan #4", 4)); // CHA_FAN_4
                        f.Add(new Fan("CPU Optional Fan", 5)); // CPU_OPT
                        f.Add(new Fan("AIO Pump", 6)); // AIO_PUMP

                        c.Add(new Control("Chassis Fan #1", 0)); // CHA_FAN_1
                        c.Add(new Control("CPU Fan", 1)); // CPU_FAN
                        c.Add(new Control("Chassis Fan #2", 2)); // CHA_FAN_2
                        c.Add(new Control("Chassis Fan #3", 3)); // CHA_FAN_3
                        c.Add(new Control("Chassis Fan #4", 4)); // CHA_FAN_4
                        c.Add(new Control("CPU Optional Fan", 5)); // CPU_OPT
                        c.Add(new Control("AIO Pump", 6)); // AIO_PUMP

                        break;

                    case Model.ROG_STRIX_B850_A_GAMING_WIFI: // NCT6701D
                    case Model.TUF_GAMING_B850_BTF_WIFI_W: // NCT6701D
                    case Model.TUF_GAMING_X870_PRO_WIFI7_W_NEO: // NCT6701D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4.02f, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 10.98f, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU VDDIO Memory", 10, 34, 34));
                        v.Add(new Voltage("VMisc", 11, 34, 34));
                        v.Add(new Voltage("1.8V Standby", 12, 7.66f, 10));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        v.Add(new Voltage("Voltage #16", 15, true));

                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 26));
                        t.Add(new Temperature("CPU", 21));

                        if (model == Model.TUF_GAMING_X870_PRO_WIFI7_W_NEO)
                        {
                            t.Add(new Temperature("Temperature #14", 27));
                            t.Add(new Temperature("T_Sensor", 24));

                            fanControlNames = ["Chassis Fan #1", "CPU Fan", "Chassis Fan #2", "Chassis Fan #3", "Chassis Fan #4", "Water Pump+", "AIO Pump"];
                        }
                        else
                        {
                            t.Add(new Temperature("VRM", 1));
                            t.Add(new Temperature("T_Sensor", 24));

                            fanControlNames = ["CPU Fan", "CPU Optional Fan", "Chassis Fan #1", "Chassis Fan #2", "Chassis Fan #3", "Chassis Fan #4", "AIO Pump"];
                        }

                        System.Diagnostics.Debug.Assert(fanControlNames.Length == superIO.Fans.Length, $"Expected {fanControlNames.Length} fan register in the SuperIO chip");
                        System.Diagnostics.Debug.Assert(superIO.Fans.Length == superIO.Controls.Length, "Expected counts of fans, controls and fan speed registers to be equal");

                        for (int i = 0; i < fanControlNames.Length; i++)
                            f.Add(new Fan(fanControlNames[i], i));

                        for (int i = 0; i < fanControlNames.Length; i++)
                            c.Add(new Control(fanControlNames[i], i));

                        break;

                    case Model.ROG_STRIX_B850_E_GAMING_WIFI: // NCT6701D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4.02f, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 10.98f, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("VTT", 9, 34, 34));
                        v.Add(new Voltage("CPU VDDIO Memory", 10, 34, 34));
                        v.Add(new Voltage("VMisc", 11, 34, 34));
                        v.Add(new Voltage("1.8V Standby", 12, 7.66f, 10));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        v.Add(new Voltage("Voltage #16", 15, true));

                        t.Add(new Temperature("CPU", 21));
                        //t.Add(new Temperature("CPU Package", 7));
                        t.Add(new Temperature("Motherboard", 2));
                        //t.Add(new Temperature("VRM", 1));

                        fanControlNames = ["Chassis Fan #1", "CPU Fan", "Chassis Fan #2", "Chassis Fan #3", "Chassis Fan #4", "Chassis Fan #5", "AIO Pump"];

                        System.Diagnostics.Debug.Assert(fanControlNames.Length == superIO.Fans.Length, $"Expected {fanControlNames.Length} fan register in the SuperIO chip");
                        System.Diagnostics.Debug.Assert(superIO.Fans.Length == superIO.Controls.Length, "Expected counts of cans controls and fan speed registers to be equal");

                        for (int i = 0; i < fanControlNames.Length; i++)
                            f.Add(new Fan(fanControlNames[i], i));

                        for (int i = 0; i < fanControlNames.Length; i++)
                            c.Add(new Control(fanControlNames[i], i));

                        break;

                    case Model.ROG_STRIX_B850_I_GAMING_WIFI: // NCT6701D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4.02f, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 10.98f, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("VTT", 9, 34, 34));
                        v.Add(new Voltage("CPU VDDIO Memory", 10, 34, 34));
                        v.Add(new Voltage("VMISC", 11, 34, 34));
                        v.Add(new Voltage("1,8V Standby", 12, 7.66f, 10));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        v.Add(new Voltage("Voltage #16", 15, true));

                        t.Add(new Temperature("Temperature #1", 1)); // Not the CPU and not shown by HWiNFO, maybe VRM
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("T-Sensor", 6));

                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("CPU Package", 26));

                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Extra Flow Fan", 5));
                        f.Add(new Fan("AIO Pump", 6));

                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Extra Flow Fan", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.TUF_GAMING_B850M_PLUS_II: // NCT6701D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4.02f, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 10.98f, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("VTT", 9, 34, 34));
                        v.Add(new Voltage("CPU VDDIO Memory", 10, 34, 34));
                        v.Add(new Voltage("VMISC", 11, 34, 34));
                        v.Add(new Voltage("1,8V Standby", 12, 7.66f, 10));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        v.Add(new Voltage("Voltage #16", 15, true));

                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("T-Sensor", 6));
                        
                        f.Add(new Fan("Chassis Fan #1", 0)); // CHA_FAN_1
                        f.Add(new Fan("CPU Fan", 1)); // CPU_FAN
                        f.Add(new Fan("Chassis Fan #2", 2)); // CHA_FAN_2
                        f.Add(new Fan("Chassis Fan #3", 3)); // CHA_FAN_3
                        f.Add(new Fan("CPU Optional Fan", 4)); // CPU_OPT
                        f.Add(new Fan("AIO Pump", 5)); // AIO_PUMP

                        c.Add(new Control("Chassis Fan #1", 0)); // CHA_FAN_1
                        c.Add(new Control("CPU Fan", 1)); // CPU_FAN
                        c.Add(new Control("Chassis Fan #2", 2)); // CHA_FAN_2
                        c.Add(new Control("Chassis Fan #3", 3)); // CHA_FAN_3
                        c.Add(new Control("CPU Optional Fan", 4)); // CPU_OPT
                        c.Add(new Control("AIO Pump", 5)); // AIO_PUMP
                        break;

                    case Model.B150_PRO_GAMING:
                    case Model.B150_PRO_GAMING_AURA:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10));
                        v.Add(new Voltage("CPU System Agent", 11));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU Graphics", 14));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Water Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Water Pump", 5));

                        break;

                    case Model.B150_PRO_GAMING_D3:
                    case Model.H170_PRO_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10));
                        v.Add(new Voltage("CPU System Agent", 11));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU Graphics", 14));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));

                        break;

                    case Model.B150_A:
                    case Model.B150M_PRO_GAMING:
                    case Model.B150M_D_D3:
                    case Model.B150M_ET:
                    case Model.B150M_ET_D3:
                    case Model.B150M_F_PLUS:
                    case Model.B150M_K:
                    case Model.B150M_K_D3:
                    case Model.B150M_V_PLUS:
                    case Model.B250_MINING_EXPERT:
                    case Model.B250M_BASALT:
                    case Model.B250M_DRAGON:
                    case Model.B250M_KYLIN:
                    case Model.B250M_PIXIU:
                    case Model.E3M_PLUS_V5:
                    case Model.EX_B150M_V:
                    case Model.EX_B150M_V3:
                    case Model.EX_B150M_V5:
                    case Model.EX_B150M_V5_D3:
                    case Model.EX_B250M_V3:
                    case Model.EX_H110M_V3:
                    case Model.H110I_PLUS:
                    case Model.H110I_PLUS_D3:
                    case Model.H110I_PLUS_D3_MS:
                    case Model.H110M_A:
                    case Model.H110M_A_D3:
                    case Model.H110M_A_DP:
                    case Model.H110M_A_M_2:
                    case Model.H110M_C_D3:
                    case Model.H110M_C_D3_BR:
                    case Model.H110M_D_D3:
                    case Model.H110M_E:
                    case Model.H110M_E_D3:
                    case Model.H110M_E_M_2:
                    case Model.H110M_F:
                    case Model.H110M_K:
                    case Model.H110M_K_D3:
                    case Model.H110M_PLUS:
                    case Model.H110M_PLUS_D3:
                    case Model.H110S1:
                    case Model.H110S2:
                    case Model.H110T:
                    case Model.PRIME_B250M_D:
                    case Model.PRIME_B250M_J:
                    case Model.PRIME_B250M_K:
                    case Model.PRIME_H110M2:
                    case Model.Q170S1:
                    case Model.Q170T:
                    case Model.STRIX_B250G_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.B150_PLUS:
                    case Model.B150_PRO:
                    case Model.B150M_A_D3:
                    case Model.B150M_C_D3_BR:
                    case Model.B150M_C_BR:
                    case Model.B150M_PLUS:
                    case Model.B150M_PLUS_D3:
                    case Model.B250M_C_PRO:
                    case Model.E3_PRO_V5:
                    case Model.EX_B150_V7:
                    case Model.H170_PLUS_D3:
                    case Model.H170_PRO:
                    case Model.H170_PRO_USB_3_1:
                    case Model.H170I_PLUS_D3:
                    case Model.H170I_PRO:
                    case Model.H170M_E_D3:
                    case Model.PRIME_B250_PLUS:
                    case Model.PRIME_B250M_A:
                    case Model.PRIME_B250M_C:
                    case Model.PRIME_B250M_PLUS:
                    case Model.PRIME_B250M_PLUS_BR:
                    case Model.PRIME_H270M_PLUS:
                    case Model.PRIME_Q270M_C:
                    case Model.PRIME_Z270_P:
                    case Model.PRIME_Z270M_PLUS:
                    case Model.PRIME_Z270M_PLUS_BR:
                    case Model.Q170M_C:
                    case Model.Q270M_CM_A:
                    case Model.Z170_K:
                    case Model.Z170_P:
                    case Model.Z170_P_D3:
                    case Model.Z170I_PRO_GAMING:
                    case Model.Z170M_E_D3:
                    case Model.Z270_DRAGON:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));

                        break;

                    case Model.B150_PLUS_D3:
                    case Model.B150_PRO_D3:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));

                        break;

                    case Model.B150I_PRO_GAMING_AURA:
                    case Model.B150I_PRO_GAMING_WIFI_AURA:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Water Pump", 2));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Water Pump", 2));

                        break;

                    case Model.B150M_A:
                    case Model.B150M_A_M_2:
                    case Model.H110_PLUS:
                    case Model.H170M_PLUS:
                    case Model.H170M_PLUS_BR:
                    case Model.Q170M_CM_B:
                    case Model.Q170M2:
                    case Model.STRIX_Z270G_GAMING:
                    case Model.Z170M_PLUS:
                    case Model.Z170M_PLUS_BR:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));

                        break;

                    case Model.B150M_D:
                    case Model.EX_H110M_V:
                    case Model.H110M_C:
                    case Model.H110M_C_BR:
                    case Model.H110M_C_PS:
                    case Model.H110M_C2:
                    case Model.H110M_CS:
                    case Model.H110M_CS_BR:
                    case Model.H110M_D:
                    case Model.H110M_R:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.E3_PRO_GAMING_V5:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10));
                        v.Add(new Voltage("CPU System Agent", 11));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Water Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Water Pump", 5));

                        break;

                    case Model.EX_B250_V7:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Water Pump", 5));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Water Pump", 5));

                        break;

                    case Model.H110M2_D3:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.MAXIMUS_IX_APEX:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.MAXIMUS_IX_CODE:
                    case Model.MAXIMUS_IX_FORMULA:
                    case Model.MAXIMUS_IX_HERO:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("AIO Pump", 4));
                        f.Add(new Fan("High Amp Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("AIO Pump", 4));
                        c.Add(new Control("High Amp Fan", 5));

                        break;

                    case Model.MAXIMUS_IX_EXTREME:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("Radiator Fan #1A", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Radiator Fan #2A", 3));
                        f.Add(new Fan("Water Pump #1", 4));
                        f.Add(new Fan("Water Pump #2", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("Radiator Fan #1A", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Radiator Fan #2A", 3));
                        c.Add(new Control("Water Pump #1", 4));
                        c.Add(new Control("Water Pump #2", 5));

                        break;

                    case Model.MAXIMUS_VIII_EXTREME:
                    case Model.MAXIMUS_VIII_FORMULA:
                    case Model.MAXIMUS_VIII_GENE:
                    case Model.MAXIMUS_VIII_HERO:
                    case Model.MAXIMUS_VIII_HERO_ALPHA:
                    case Model.MAXIMUS_VIII_RANGER:
                    case Model.P10S_WS:
                    case Model.SABERTOOTH_Z170_MARK_1:
                    case Model.SABERTOOTH_Z170_S:
                    case Model.Z170_AR:
                    case Model.Z170_DELUXE:
                    case Model.Z170_PREMIUM:
                    case Model.Z170_WS:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));

                        break;

                    case Model.MAXIMUS_VIII_IMPACT:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.PRIME_B250_A:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan", 2));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 2));

                        break;

                    case Model.PRIME_B250_PRO:
                    case Model.PRIME_H270_PRO:
                    case Model.PRIME_Z270_K:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.PRIME_H110M_P:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.PRIME_H270_PLUS:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));

                        break;

                    case Model.PRIME_Z270_A:
                    case Model.PRIME_Z270_AR:
                    case Model.STRIX_Z270E_GAMING:
                    case Model.STRIX_Z270F_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("AIO Pump", 4));
                        f.Add(new Fan("High Amp Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 4));
                        c.Add(new Control("High Amp Fan", 5));

                        break;

                    case Model.STRIX_B250F_GAMING:
                    case Model.STRIX_H270F_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("CPU Graphics", 13, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 14));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.STRIX_B250H_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("CPU Optional Fan", 3));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.STRIX_B250I_GAMING:
                    case Model.STRIX_H270I_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.STRIX_Z270H_GAMING:
                    case Model.STRIX_Z270H_GAMING_K1:
                    case Model.TUF_Z270_MARK_2:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("PCH", 4));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("AIO Pump", 4));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.STRIX_Z270I_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("CPU Graphics", 13, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 14));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.TROOPER_B150_D3:
                    case Model.TROOPER_H110_D3:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("CPU Graphics", 6, 1, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("CPU System Agent", 11));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));

                        break;

                    case Model.TUF_Z270_MARK_1:
                    case Model.Z270_WS:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("High Amp Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("High Amp Fan", 5));

                        break;

                    case Model.Z170_PRO_GAMING:
                    case Model.Z170_PRO_GAMING_AURA:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10));
                        v.Add(new Voltage("CPU System Agent", 11));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("CPU VCCIO", 13));
                        v.Add(new Voltage("CPU Graphics", 14));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));

                        break;

                    case Model.Z170_E:
                    case Model.Z170_PRO:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));

                        break;

                    case Model.B360M_BASALT:
                    case Model.B360M_DRAGON:
                    case Model.B360M_DRAGON_S:
                    case Model.B360M_KYLIN:
                    case Model.B360M_PIXIU:
                    case Model.B360M_PIXIU_V2:
                    case Model.B365M_BASALT:
                    case Model.B365M_KYLIN:
                    case Model.B365M_PIXIU:
                    case Model.CSM_PRO_E1:
                    case Model.CSM_PRO_E1_R2_0:
                    case Model.CSM_PRO_E3:
                    case Model.EX_B360M_V:
                    case Model.EX_B360M_V3:
                    case Model.EX_B360M_V5:
                    case Model.EX_B365M_V:
                    case Model.EX_B365M_V5:
                    case Model.EX_H310M_V3:
                    case Model.EX_H310M_V3_R2_0:
                    case Model.H310A_EM_A:
                    case Model.H310I_IM_A_R2_0:
                    case Model.H310M_IM_A:
                    case Model.PRIME_B360M_D:
                    case Model.PRIME_B360M_K:
                    case Model.PRIME_B365M_K:
                    case Model.PRIME_H310M_A:
                    case Model.PRIME_H310M_A_R2_0:
                    case Model.PRIME_H310M_C:
                    case Model.PRIME_H310M_C_R2_0:
                    case Model.PRIME_H310M_C_PS_R2_0:
                    case Model.PRIME_H310M_CS_R2_0:
                    case Model.PRIME_H310M_D:
                    case Model.PRIME_H310M_D_R2_0:
                    case Model.PRIME_H310M_DASH:
                    case Model.PRIME_H310M_DASH_R2_0:
                    case Model.PRIME_H310M_E:
                    case Model.PRIME_H310M_E_R2_0:
                    case Model.PRIME_H310M_E_R2_0_BR:
                    case Model.PRIME_H310M_E_BR:
                    case Model.PRIME_H310M_F:
                    case Model.PRIME_H310M_F_R2_0:
                    case Model.PRIME_H310M_K:
                    case Model.PRIME_H310M_K_R2_0:
                    case Model.PRIME_H310M_R_R2_0:
                    case Model.PRIME_H310M2_R2_0:
                    case Model.PRIME_H310M2_R2_0_FPT_II:
                    case Model.PRIME_H310T:
                    case Model.PRIME_H310T_R2_0:
                    case Model.PRO_H310M_R_R2_0_WIFI:
                    case Model.TUF_B360M_E_GAMING:
                    case Model.TUF_H310M_PLUS_GAMING:
                    case Model.TUF_H310M_PLUS_GAMING_R2_0:
                    case Model.TUF_H310M_PLUS_GAMING_BR:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.B365M_A_FPT:
                    case Model.PRIME_B360_PLUS:
                    case Model.PRIME_B360M_A:
                    case Model.PRIME_B365M_A:
                    case Model.PRIME_H310_PLUS:
                    case Model.PRIME_H310_PLUS_R2_0:
                    case Model.PRIME_H310I_PLUS:
                    case Model.PRIME_H310I_PLUS_R2_0:
                    case Model.TUF_B360M_PLUS_GAMING:
                    case Model.TUF_B360M_PLUS_GAMING_S:
                    case Model.TUF_B360M_PLUS_GAMING_BR:
                    case Model.TUF_B365M_PLUS_GAMING:
                    case Model.TUF_H310_PLUS_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 4));

                        break;

                    case Model.CSM_PRO_E3_R2_0:
                    case Model.PRIME_B360M_C:
                    case Model.PRIME_B365M_C:
                    case Model.PRIME_Q370M_C:
                    case Model.Q370M_IM_A:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));

                        break;

                    case Model.H370_MINING_MASTER:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #2", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #2", 4));

                        break;

                    case Model.PRIME_B365_PLUS:
                    case Model.PRIME_H370_A:
                    case Model.PRIME_H370_PLUS:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 4));
                        f.Add(new Fan("Chassis Fan #3", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 4));
                        c.Add(new Control("Chassis Fan #3", 5));

                        break;

                    case Model.PRIME_H370M_PLUS:
                    case Model.ROG_STRIX_B360_G_GAMING:
                    case Model.ROG_STRIX_B365_G_GAMING:
                    case Model.TUF_B360_PLUS_GAMING:
                    case Model.TUF_B360_PLUS_GAMING_S:
                    case Model.TUF_B360_PRO_GAMING:
                    case Model.TUF_B360_PRO_GAMING_WIFI:
                    case Model.TUF_B365_PLUS_GAMING:
                    case Model.TUF_H370_PRO_GAMING:
                    case Model.TUF_H370_PRO_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.PRIME_J4005I_C:
                    case Model.PRIME_J4005I_C_BR:
                    case Model.PRIME_N4000T:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        c.Add(new Control("Chassis Fan", 0));

                        break;

                    case Model.PRIME_Z370_A:
                    case Model.PRIME_Z370_A_II:
                    case Model.ROG_STRIX_Z370_E_GAMING:
                    case Model.ROG_STRIX_Z370_F_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("CPU Graphics", 6, 1, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU VCCIO", 14));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("M.2 Fan", 2));
                        f.Add(new Fan("AIO Pump", 4));
                        f.Add(new Fan("Chassis Fan #2", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("M.2 Fan", 2));
                        c.Add(new Control("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan #2", 5));

                        break;

                    case Model.PRIME_Z370_P:
                    case Model.PRIME_Z370_P_II:
                    case Model.Z370_DRAGON:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.PRIME_Z370M_PLUS_II:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));

                        break;

                    case Model.PRIME_Z390_A:
                    case Model.PRIME_Z390_A_H10:
                    case Model.ROG_STRIX_Z390_E_GAMING:
                    case Model.ROG_STRIX_Z390_F_GAMING:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 10.98f, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.22f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("M.2 Fan", 3));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("M.2 Fan", 3));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.PRIME_Z390_P:
                    case Model.PRIME_Z390M_PLUS:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.PRO_WS_C246_ACE:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 10.98f, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.22f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_MAXIMUS_X_CODE:
                    case Model.ROG_MAXIMUS_X_FORMULA:
                    case Model.ROG_MAXIMUS_X_HERO:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("AIO Pump", 4));
                        f.Add(new Fan("High Amp Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("AIO Pump", 4));
                        c.Add(new Control("High Amp Fan", 5));

                        break;

                    case Model.ROG_MAXIMUS_XI_APEX:
                    case Model.ROG_MAXIMUS_XI_CODE:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("High Amp Fan", 4));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("High Amp Fan", 4));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_MAXIMUS_XI_EXTREME:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Radiator Fan #1", 3));
                        f.Add(new Fan("Radiator Fan #2", 4));
                        f.Add(new Fan("Water Pump #1", 5));
                        f.Add(new Fan("Water Pump #2", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Radiator Fan #1", 3));
                        c.Add(new Control("Radiator Fan #2", 4));
                        c.Add(new Control("Water Pump #1", 5));
                        c.Add(new Control("Water Pump #2", 6));

                        break;

                    case Model.ROG_MAXIMUS_XI_GENE:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_STRIX_B360_F_GAMING:
                    case Model.ROG_STRIX_H370_F_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("CPU Graphics", 6, 1, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent / VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("M.2 Fan", 3));
                        f.Add(new Fan("Chassis Fan #2", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("M.2 Fan", 3));
                        c.Add(new Control("Chassis Fan #2", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.ROG_STRIX_B360_H_GAMING:
                    case Model.ROG_STRIX_B360_H_GAMING_OPTANE:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("PCH", 3));
                        t.Add(new Temperature("T_Sensor", 4));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.ROG_STRIX_B360_I_GAMING:
                    case Model.ROG_STRIX_H370_I_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("T_Sensor", 4));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.ROG_STRIX_B365_F_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("CPU Graphics", 6, 1, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("M.2 Fan", 3));
                        f.Add(new Fan("Chassis Fan #2", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("M.2 Fan", 3));
                        c.Add(new Control("Chassis Fan #2", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.ROG_STRIX_Z370_G_GAMING:
                    case Model.ROG_STRIX_Z370_G_GAMING_WIFI_AC:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("CPU Graphics", 6, 1, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU VCCIO", 14));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));

                        break;

                    case Model.ROG_STRIX_Z370_H_GAMING:
                    case Model.TUF_Z370_PRO_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("PCH", 4));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("AIO Pump", 4));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.ROG_STRIX_Z370_I_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("CPU Graphics", 13, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 14));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.ROG_STRIX_Z390_H_GAMING:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("T_Sensor", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("AIO Pump", 4));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.ROG_STRIX_Z390_I_GAMING:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("CPU Graphics", 6, 1, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.TUF_Z370_PLUS_GAMING:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Water Pump", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Water Pump", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.TUF_Z370_PLUS_GAMING_II:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.TUF_Z390_PLUS_GAMING:
                    case Model.TUF_Z390_PLUS_GAMING_WIFI:
                    case Model.TUF_Z390M_PRO_GAMING:
                    case Model.TUF_Z390M_PRO_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("AIO Pump", 4));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.TUF_Z390_PRO_GAMING:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("AIO Pump", 4));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.WS_C246_PRO:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #2", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #1", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("Chassis Fan #3", 6));
                        c.Add(new Control("Chassis Fan #2", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #1", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("Chassis Fan #3", 6));

                        break;

                    case Model.WS_Z390_PRO:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 6, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.22f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Core PLL", 13, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("High Amp Fan", 4));
                        f.Add(new Fan("Water Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("High Amp Fan", 4));
                        c.Add(new Control("Water Pump", 6));

                        break;

                    case Model.B460M_BASALT:
                    case Model.B460M_KYLIN:
                    case Model.B460M_N:
                    case Model.B460M_P:
                    case Model.EX_B460M_V5:
                    case Model.EX_H410M_V3:
                    case Model.PRIME_B460M_K:
                    case Model.PRIME_H410M_CS:
                    case Model.PRIME_H410M_D:
                    case Model.PRIME_H410M_E:
                    case Model.PRIME_H410M_F:
                    case Model.PRIME_H410M_K:
                    case Model.PRIME_H410M_R:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.B560M_N:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH VCCIN 1.8V", 12, 0.5f, 1));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.B560M_P:
                    case Model.B560M_T:
                    case Model.EX_B560M_V5:
                    case Model.EX_H510M_V3:
                    case Model.PRIME_B560M_K:
                    case Model.PRIME_H510M_D:
                    case Model.PRIME_H510M_E:
                    case Model.PRIME_H510M_F:
                    case Model.PRIME_H510M_K:
                    case Model.PRIME_H510M_R:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH VCCIN 1.8V", 12, 0.5f, 1));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.PRIME_B460_PLUS:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));

                        break;

                    case Model.PRIME_B460I_PLUS:
                    case Model.PRIME_H410I_PLUS:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.PRIME_B460M_A:
                    case Model.PRIME_B460M_AJ:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("CPU Optional Fan", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));

                        break;

                    case Model.PRIME_B460M_A_R2_0:
                    case Model.PRIME_H410M_K_R2_0:
                    case Model.PRIME_H510M_E_R2_0:
                    case Model.PRIME_H510M_F_R2_0:
                    case Model.PRIME_H510M_F_R3_0:
                    case Model.PRIME_H510M_K_R2_0:
                    case Model.PRIME_H510M_R_R2_0:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.PRIME_B560_PLUS:
                    case Model.PRIME_B560_PLUS_AC_HES:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH VCCIN 1.8V", 12, 0.5f, 1));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));

                        break;

                    case Model.PRIME_B560M_A:
                    case Model.PRIME_B560M_A_AC:
                    case Model.TUF_GAMING_B560M_E:
                    case Model.TUF_GAMING_B560M_PLUS:
                    case Model.TUF_GAMING_B560M_PLUS_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH VCCIN 1.8V", 12, 0.5f, 1));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));

                        break;

                    case Model.PRIME_H410M_A:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));

                        break;

                    case Model.PRIME_H410M_K_R3_0:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));

                        break;

                    case Model.PRIME_H470_PLUS:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.PRIME_H470M_PLUS:
                    case Model.PRIME_Z490_P:
                    case Model.PRIME_Z490_V:
                    case Model.PRIME_Z490M_PLUS:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 8));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.PRIME_H510M_A:
                    case Model.PRIME_H510M_A_WIFI:
                    case Model.PRO_B560M_C:
                    case Model.PRO_B560M_CT:
                    case Model.PRO_Q570M_C:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH VCCIN 1.8V", 12, 0.5f, 1));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));

                        break;

                    case Model.PRIME_H510M_A_R2_0:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));

                        break;

                    case Model.PRIME_H510M_C_PS:
                    case Model.PRO_H510M_C:
                    case Model.PRO_H510M_CT:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH VCCIN 1.8V", 12, 0.5f, 1));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 8));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.PRIME_H510T2_CSM:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH VCCIN 1.8V", 12, 0.5f, 1));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.PRIME_H570_PLUS:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH VCCIN 1.8V", 12, 0.5f, 1));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.PRIME_H570M_PLUS:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH VCCIN 1.8V", 12, 0.5f, 1));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.PRIME_Z490_A:
                    case Model.ROG_STRIX_Z490_E_GAMING:
                    case Model.ROG_STRIX_Z490_F_GAMING:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("VCCIO Mem OC", 5));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.238f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("M.2 Fan", 3));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("M.2 Fan", 3));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.PRIME_Z590_A:
                    case Model.ROG_STRIX_Z590_F_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("VCCIO Mem OC", 5, 1, 1));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 3, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.PRIME_Z590_P:
                    case Model.PRIME_Z590_P_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH VCCIN 1.8V", 12, 0.5f, 1));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 8));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.PRIME_Z590_V:
                    case Model.ROG_STRIX_B560_G_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH VCCIN 1.8V", 12, 0.5f, 1));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 8));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.PRIME_Z590M_PLUS:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH VCCIN 1.8V", 12, 0.5f, 1));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 8));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.PRO_B460M_C:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));

                        break;

                    case Model.PRO_H410M_C:
                    case Model.PRO_H410M_C2:
                    case Model.PRO_H410T:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.PRO_Q470M_C:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));

                        break;

                    case Model.PRO_WS_W480_ACE:
                    case Model.PROART_Z490_CREATOR_10G:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("VCCIO Mem OC", 5));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.238f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_MAXIMUS_XII_APEX:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 6, 1));
                        v.Add(new Voltage("VCCIO Mem OC", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.238f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_MAXIMUS_XII_EXTREME:
                    case Model.ROG_MAXIMUS_XII_EXTREME_GUNDAM:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 6, 1));
                        v.Add(new Voltage("VCCIO Mem OC", 5));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.238f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Radiator Fan #1", 3));
                        f.Add(new Fan("Radiator Fan #2", 4));
                        f.Add(new Fan("Water Pump #1", 5));
                        f.Add(new Fan("Water Pump #2", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Radiator Fan #1", 3));
                        c.Add(new Control("Radiator Fan #2", 4));
                        c.Add(new Control("Water Pump #1", 5));
                        c.Add(new Control("Water Pump #2", 6));

                        break;

                    case Model.ROG_MAXIMUS_XII_HERO_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 6, 1));
                        v.Add(new Voltage("VCCIO Mem OC", 5));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.238f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("High Amp Fan", 4));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("High Amp Fan", 4));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_MAXIMUS_XIII_APEX:
                    case Model.ROG_STRIX_Z590_E_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("VCCIO Mem OC", 5));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.238f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_MAXIMUS_XIII_EXTREME:
                    case Model.ROG_MAXIMUS_XIII_EXTREME_GLACIAL:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("VCCIO Mem OC", 5));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.238f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Radiator Fan #1", 3));
                        f.Add(new Fan("Radiator Fan #2", 4));
                        f.Add(new Fan("Water Pump #1", 5));
                        f.Add(new Fan("Water Pump #2", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Radiator Fan #1", 3));
                        c.Add(new Control("Radiator Fan #2", 4));
                        c.Add(new Control("Water Pump #1", 5));
                        c.Add(new Control("Water Pump #2", 6));

                        break;

                    case Model.ROG_MAXIMUS_XIII_HERO:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("VCCIO Mem OC", 5));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.238f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("High Amp Fan", 4));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("High Amp Fan", 4));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_STRIX_B460_F_GAMING:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 8));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("AIO Pump", 4));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.ROG_STRIX_B460_G_GAMING:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 8));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.ROG_STRIX_B460_H_GAMING:
                    case Model.TUF_GAMING_B460_PLUS:
                    case Model.TUF_GAMING_B460_PRO_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 8));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("AIO Pump", 4));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.ROG_STRIX_B460_I_GAMING:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 8));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.ROG_STRIX_B560_A_GAMING_WIFI:
                    case Model.ROG_STRIX_B560_E_GAMING_WIFI:
                    case Model.ROG_STRIX_B560_F_GAMING_WIFI:
                    case Model.TUF_GAMING_B560_KIMETSU_NO_YAIBA:
                    case Model.TUF_GAMING_B560_PLUS_WIFI:
                    case Model.TUF_GAMING_H570_PRO:
                    case Model.TUF_GAMING_H570_PRO_WIFI:
                    case Model.TUF_GAMING_Z590_PLUS:
                    case Model.TUF_GAMING_Z590_PLUS_WIFI:
                    case Model.Z590_WIFI_GUNDAM_EDITION:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH VCCIN 1.8V", 12, 0.5f, 1));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 8));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.ROG_STRIX_B560_I_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("VCCIO Mem OC", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 8));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.ROG_STRIX_H470_I_GAMING:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 8));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 4));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.ROG_STRIX_Z490_A_GAMING:
                    case Model.ROG_STRIX_Z490_H_GAMING:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("VCCIO Mem OC", 5));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.238f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("M.2 Fan", 3));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("M.2 Fan", 3));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_STRIX_Z490_G_GAMING:
                    case Model.ROG_STRIX_Z490_G_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("VCCIO Mem OC", 5));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.238f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Water Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Water Pump", 5));

                        break;

                    case Model.ROG_STRIX_Z490_I_GAMING:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("VCCIO Mem OC", 5));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.238f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_STRIX_Z590_A_GAMING_WIFI:
                    case Model.ROG_STRIX_Z590_A_GAMING_WIFI_II:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("VCCIO Mem OC", 5, 1, 1));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 3, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_STRIX_Z590_I_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("VCCIO Mem OC", 5));
                        v.Add(new Voltage("CPU Graphics", 6, 0.11f, 1));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.238f, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("CPU System Agent", 14, 1, 1));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.TUF_GAMING_B460M_PLUS:
                    case Model.TUF_GAMING_B460M_PLUS_WIFI:
                    case Model.TUF_GAMING_B460M_PRO:
                        v.Add(new Voltage("Vcore", 0, 1, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU System Agent", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));

                        break;

                    case Model.TUF_GAMING_H470_PRO:
                    case Model.TUF_GAMING_H470_PRO_WIFI:
                    case Model.TUF_GAMING_Z490_PLUS:
                    case Model.TUF_GAMING_Z490_PLUS_WIFI:
                    case Model.Z490_GUNDAM_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("CPU VCCIO", 11, 1, 1));
                        v.Add(new Voltage("PCH Core", 12));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 8));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("AIO Pump", 4));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("AIO Pump", 4));

                        break;

                    case Model.B660M_N_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.B660M_P_D4:
                    case Model.B660M_T_D4:
                    case Model.B760M_AYW_WIFI_D4:
                    case Model.B760M_G_D4:
                    case Model.B760M_P_D4:
                    case Model.B760M_P_D4_R2_0:
                    case Model.B760M_P_D4_R3_0:
                    case Model.B760M_T_D4:
                    case Model.B760M_T_D4_R2_0:
                    case Model.EX_B660M_V5_D4:
                    case Model.EX_B660M_V5_PRO_D4:
                    case Model.EX_B760M_V5_D4:
                    case Model.EX_H610M_V3_D4:
                    case Model.H610M_G_D4:
                    case Model.PRIME_B660M_K_D4:
                    case Model.PRIME_B760M_F_D4:
                    case Model.PRIME_B760M_K_D4:
                    case Model.PRIME_H610M_C_PS_D4:
                    case Model.PRIME_H610M_CS_D4:
                    case Model.PRIME_H610M_D_D4:
                    case Model.PRIME_H610M_F_D4:
                    case Model.PRIME_H610M_F_D4_R2_0:
                    case Model.PRIME_H610M_F_D4_R3_0:
                    case Model.PRIME_H610M_F_WIFI_D4:
                    case Model.PRIME_H610M_K_D4:
                    case Model.PRIME_H610M_K_D4_ARGB:
                    case Model.PRIME_H610M_R_D4:
                    case Model.PRIME_H610M2_FPT:
                    case Model.PRIME_H610M2_TF:
                    case Model.PRIME_H610M5_FPT_CSM:
                    case Model.PRO_H610M_C_D4:
                    case Model.PRO_H610M_CT_D4:
                    case Model.PRO_H610M_CT2_D4:
                    case Model.PRO_H610T_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.B760M_MAX_GAMING_WIFI:
                    case Model.PRIME_B760M_A_AX6:
                    case Model.PRIME_B760M_A_AX6_II:
                    case Model.TUF_GAMING_B660M_PLUS_WIFI:
                    case Model.TUF_GAMING_B760M_BTF_WIFI:
                    case Model.TUF_GAMING_B760M_PLUS:
                    case Model.TUF_GAMING_B760M_PLUS_II:
                    case Model.TUF_GAMING_B760M_PLUS_WIFI:
                    case Model.TUF_GAMING_B760M_PLUS_WIFI_II:
                    case Model.TX_GAMING_B760M_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.B760M_AYW_PRO_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.B760M_AYW_WIFI:
                    case Model.B760M_AYW_WIFI_II:
                    case Model.B760M_P:
                    case Model.B760M_P_R2_0:
                    case Model.B760M_T:
                    case Model.B760M_T_R2_0:
                    case Model.B760M_YT_CLIMBER:
                    case Model.EX_B760M_V5:
                    case Model.EX_B760M_V5_PLUS:
                    case Model.EX_B760M_V7:
                    case Model.EX_B760M_V7_II:
                    case Model.PRIME_B760M_F:
                    case Model.PRIME_B760M_F_WIFI:
                    case Model.PRIME_B760M_K:
                    case Model.PRIME_H610M_A:
                    case Model.PRIME_H610M_A_WIFI:
                    case Model.PRIME_H610M_D:
                    case Model.PRIME_H610M_E:
                    case Model.PRIME_H610M_K:
                    case Model.PRIME_H610M_K_ARGB:
                    case Model.PRO_B660M_C:
                    case Model.PRO_B760M_C:
                    case Model.PRO_B760M_CT:
                    case Model.PRO_Q670M_C:
                    case Model.PRO_Q670M_CE:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));

                        break;

                    case Model.B760M_AYW_WIFI_D4_II:
                    case Model.H610M_AYW_D4:
                    case Model.PRIME_B760M_R_D4:
                    case Model.PRIME_H610M_A_D4:
                    case Model.PRIME_H610M_A_WIFI_D4:
                    case Model.PRIME_H610M_E_D4:
                    case Model.PRIME_H610M_P_D4_CSM:
                    case Model.PRO_B660M_C_D4:
                    case Model.PRO_B660M_C2_D4:
                    case Model.PRO_Q670M_CE_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));

                        break;

                    case Model.PRIME_B660_PLUS_D4:
                    case Model.PRIME_B760_PLUS_D4:
                    case Model.PRIME_H670_PLUS_D4:
                    case Model.PRIME_H770_PLUS_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.PRIME_B660M_A_AC_D4:
                    case Model.PRIME_B660M_A_D4:
                    case Model.PRIME_B660M_A_WIFI_D4:
                    case Model.PRIME_B660M_AJ_D4:
                    case Model.PRIME_B760M_A_AX_D4:
                    case Model.PRIME_B760M_A_D4:
                    case Model.PRIME_B760M_A_WIFI_D4:
                    case Model.PRIME_B760M_AJ_D4:
                    case Model.TUF_GAMING_B660M_E_D4:
                    case Model.TUF_GAMING_B760M_E_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));

                        break;

                    case Model.PRIME_B760_PLUS:
                    case Model.PRIME_H770_PLUS:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.PRIME_B760_PLUS_TW_D5:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #5", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        f.Add(new Fan("Chassis Fan #4", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #5", 2));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #4", 6));

                        break;

                    case Model.PRIME_B760M_A:
                    case Model.PRIME_B760M_A_AX:
                    case Model.PRIME_B760M_A_II:
                    case Model.PRIME_B760M_A_WIFI:
                    case Model.PRIME_B760M_A_WIFI_II:
                    case Model.PRIME_B760M_PLUS:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));

                        break;

                    case Model.PRIME_H610I_PLUS:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.PRIME_H610I_PLUS_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.PRIME_H610M_CS:
                    case Model.PRIME_H610M_CS_2_5G:
                    case Model.PRIME_H610M_F:
                    case Model.PRIME_H610M_F_WIFI:
                    case Model.PRIME_H610M_R:
                    case Model.PRO_H610M_C:
                    case Model.PRO_H610T:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.PRIME_N100I_D_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 8));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.PRIME_Z690_A:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.PRIME_Z690_P:
                    case Model.PRIME_Z690_P_WIFI:
                    case Model.PRIME_Z790_P:
                    case Model.PRIME_Z790_P_WIFI:
                    case Model.PRIME_Z790_V_AX:
                    case Model.PRIME_Z790_V_WIFI:
                    case Model.PRIME_Z790M_PLUS:
                    case Model.Z790_GAMING_WIFI7:
                    case Model.Z790_MAX_GAMING_WIFI7:
                    case Model.Z790_AYW_OC_WIFI:
                    case Model.Z790_AYW_WIFI_W:
                    case Model.Z790_AYW_WIFI_W_II:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.PRIME_Z690_P_D4:
                    case Model.PRIME_Z690_P_WIFI_D4:
                    case Model.PRIME_Z690M_PLUS_D4:
                    case Model.PRIME_Z790_P_D4:
                    case Model.PRIME_Z790_P_WIFI_D4:
                    case Model.PRIME_Z790M_PLUS_D4:
                    case Model.TUF_GAMING_B660_PLUS_WIFI_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.PRIME_Z790_A_WIFI:
                    case Model.TUF_GAMING_B760_PLUS_WIFI:
                    case Model.TUF_GAMING_Z790_BTF_WIFI:
                    case Model.TUF_GAMING_Z790_PLUS_WIFI:
                    case Model.TX_GAMING_B760_BTF_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        f.Add(new Fan("Chassis Fan #4", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #4", 6));

                        break;

                    case Model.PRO_WS_W680_ACE:
                    case Model.PRO_WS_W680_ACE_IPMI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Water Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Water Pump", 6));

                        break;

                    case Model.PRO_WS_W680M_ACE_SE:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("Water Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("Water Pump", 6));

                        break;

                    case Model.PROART_B660_CREATOR_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("T_Sensor", 8));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.PROART_B760_CREATOR:
                    case Model.PROART_B760_CREATOR_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("T_Sensor", 8));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.PROART_Z690_CREATOR_WIFI:
                    case Model.PROART_Z790_CREATOR_WIFI:
                    case Model.ROG_STRIX_Z690_A_GAMING_WIFI:
                    case Model.ROG_STRIX_Z690_E_GAMING_WIFI:
                    case Model.ROG_STRIX_Z690_F_GAMING_WIFI:
                    case Model.ROG_STRIX_Z790_A_GAMING_WIFI:
                    case Model.ROG_STRIX_Z790_A_GAMING_WIFI_II:
                    case Model.ROG_STRIX_Z790_A_GAMING_WIFI_S:
                    case Model.ROG_STRIX_Z790_E_GAMING_WIFI:
                    case Model.ROG_STRIX_Z790_F_GAMING_WIFI:
                    case Model.ROG_STRIX_Z790_F_GAMING_WIFI_II:
                    case Model.ROG_STRIX_Z790_H_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("Chassis Fan #5", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("Chassis Fan #5", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_MAXIMUS_Z690_APEX:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_MAXIMUS_Z690_EXTREME:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Radiator Fan #1", 3));
                        f.Add(new Fan("Radiator Fan #2", 4));
                        f.Add(new Fan("Water Pump #1", 5));
                        f.Add(new Fan("Water Pump #2", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Radiator Fan #1", 3));
                        c.Add(new Control("Radiator Fan #2", 4));
                        c.Add(new Control("Water Pump #1", 5));
                        c.Add(new Control("Water Pump #2", 6));

                        break;

                    case Model.ROG_MAXIMUS_Z690_HERO_EVA:
                    case Model.ROG_MAXIMUS_Z790_HERO_BTF:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_MAXIMUS_Z790_APEX:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_MAXIMUS_Z790_APEX_ENCORE:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Extra Flow Fan", 3));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Extra Flow Fan", 3));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_MAXIMUS_Z790_EXTREME:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Radiator Fan #1", 3));
                        f.Add(new Fan("Radiator Fan #2", 4));
                        f.Add(new Fan("Water Pump #1", 5));
                        f.Add(new Fan("Water Pump #2", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Radiator Fan #1", 3));
                        c.Add(new Control("Radiator Fan #2", 4));
                        c.Add(new Control("Water Pump #1", 5));
                        c.Add(new Control("Water Pump #2", 6));

                        break;

                    case Model.ROG_MAXIMUS_Z790_FORMULA:
                    case Model.ROG_MAXIMUS_Z790_HERO_EVA_02:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_STRIX_B660_A_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        t.Add(new Temperature("T_Sensor", 8));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.ROG_STRIX_B660_A_GAMING_WIFI_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        t.Add(new Temperature("T_Sensor", 8));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.ROG_STRIX_B660_F_GAMING_WIFI:
                    case Model.ROG_STRIX_B760_A_GAMING_WIFI:
                    case Model.ROG_STRIX_B760_F_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        t.Add(new Temperature("T_Sensor", 8));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        f.Add(new Fan("Chassis Fan #4", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #4", 6));

                        break;

                    case Model.ROG_STRIX_B660_G_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        t.Add(new Temperature("T_Sensor", 8));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.ROG_STRIX_B660_I_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.ROG_STRIX_B760_A_GAMING_WIFI_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        t.Add(new Temperature("T_Sensor", 8));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        f.Add(new Fan("Chassis Fan #4", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #4", 6));

                        break;

                    case Model.ROG_STRIX_B760_G_GAMING_WIFI:
                    case Model.ROG_STRIX_B760_G_GAMING_WIFI_S:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        t.Add(new Temperature("T_Sensor", 8));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.ROG_STRIX_B760_G_GAMING_WIFI_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        t.Add(new Temperature("T_Sensor", 8));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.ROG_STRIX_Z690_A_GAMING_WIFI_D4:
                    case Model.ROG_STRIX_Z790_A_GAMING_WIFI_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("Chassis Fan #5", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("Chassis Fan #5", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_STRIX_Z690_G_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_STRIX_Z690_I_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_STRIX_Z790_I_GAMING_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("VRM Heatsink Fan", 2));
                        f.Add(new Fan("Chipset Fan", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("VRM Heatsink Fan", 2));
                        c.Add(new Control("Chipset Fan", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.TUF_GAMING_B660M_PLUS_D4:
                    case Model.TUF_GAMING_B660M_PLUS_WIFI_D4:
                    case Model.TUF_GAMING_B760M_BTF_WIFI_D4:
                    case Model.TUF_GAMING_B760M_PLUS_D4:
                    case Model.TX_GAMING_B760M_WIFI_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));

                        break;

                    case Model.TUF_GAMING_B760_PLUS_WIFI_D4:
                    case Model.TUF_GAMING_Z790_PLUS_D4:
                    case Model.TUF_GAMING_Z790_PLUS_WIFI_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        f.Add(new Fan("Chassis Fan #4", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #4", 6));

                        break;

                    case Model.TUF_GAMING_H670_PRO_WIFI_D4:
                    case Model.TUF_GAMING_Z690_PLUS_D4:
                    case Model.TUF_GAMING_Z690_PLUS_WIFI_D4:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("DIMM", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.TUF_GAMING_H770_PRO_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("CPU Optional Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        f.Add(new Fan("Chassis Fan #4", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #4", 6));

                        break;

                    case Model.TUF_GAMING_Z690_PLUS:
                    case Model.TUF_GAMING_Z690_PLUS_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 3));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.TUF_GAMING_Z790_PRO_WIFI:
                        v.Add(new Voltage("Vcore", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", GetNuvotonPeciIndex(superIO)));
                        t.Add(new Temperature("CPU Package", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Chipset", 13));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        f.Add(new Fan("AIO Pump", 5));
                        f.Add(new Fan("Chassis Fan #4", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 3));
                        c.Add(new Control("Chassis Fan #3", 4));
                        c.Add(new Control("AIO Pump", 5));
                        c.Add(new Control("Chassis Fan #4", 6));

                        break;

                    case Model.B860M_AYW_GAMING_WIFI:
                    case Model.B860M_BRO:
                    case Model.B860M_E:
                    case Model.EX_B860M_V5:
                    case Model.EX_B860M_V5_PLUS:
                    case Model.H810M_AYW_GAMING_WIFI:
                    case Model.PRIME_B860M_K:
                    case Model.PRIME_H810M_A:
                    case Model.PRIME_H810M_A_WIFI:
                    case Model.PRIME_H810M_E:
                    case Model.PRIME_H810M_K:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));

                        break;

                    case Model.B860M_MAX_GAMING_AX:
                    case Model.PRIME_B860_PLUS:
                    case Model.PRIME_B860_PLUS_WIFI:
                    case Model.TUF_GAMING_B860_PLUS_WIFI:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.PRIME_B860_N:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.PRIME_B860M_A:
                    case Model.PRIME_B860M_A_WIFI:
                    case Model.TUF_GAMING_B860M_PLUS:
                    case Model.TUF_GAMING_B860M_PLUS_WIFI:
                    case Model.TX_GAMING_B860M_WIFI:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.PRIME_B860M_N:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.PRIME_H810M_X_2_5G:
                    case Model.PRO_H810T:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));

                        break;

                    case Model.PRIME_Z890_P:
                    case Model.PRIME_Z890_P_WIFI:
                    case Model.PRIME_Z890M_PLUS_WIFI:
                    case Model.ROG_STRIX_B860_A_GAMING_WIFI:
                    case Model.ROG_STRIX_B860_F_GAMING_WIFI:
                    case Model.TUF_GAMING_Z890_PLUS_WIFI:
                    case Model.Z890_AYW_GAMING_WIFI_W:
                    case Model.Z890_MAX_GAMING_WIFI7:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 24));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.PRO_B860M_C:
                    case Model.PRO_B860M_CT:
                    case Model.PRO_H810M_C:
                    case Model.PRO_H810M_C_II:
                    case Model.PRO_H810M_CT:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 6));

                        break;

                    case Model.PRO_Q870I_C:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 24));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan", 6));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan", 6));

                        break;

                    case Model.PRO_Q870M_C:
                    case Model.PRO_Q870M_C_V2:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 24));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #1", 5));
                        f.Add(new Fan("Chassis Fan #2", 6));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #1", 5));
                        c.Add(new Control("Chassis Fan #2", 6));

                        break;

                    case Model.PRO_WS_W880_ACE_SE:
                    case Model.PRO_WS_Z890_ACE_SE:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("Chassis Fan #5", 5));
                        f.Add(new Fan("Water Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("Chassis Fan #5", 5));
                        c.Add(new Control("Water Pump", 6));

                        break;

                    case Model.PROART_Z890_CREATOR_WIFI:
                    case Model.ROG_STRIX_Z890_A_GAMING_WIFI:
                    case Model.ROG_STRIX_Z890_A_GAMING_WIFI_S:
                    case Model.ROG_STRIX_Z890_E_GAMING_WIFI:
                    case Model.ROG_STRIX_Z890_F_GAMING_WIFI:
                    case Model.ROG_STRIX_Z890_H_GAMING_WIFI:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("Chassis Fan #5", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("Chassis Fan #5", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_MAXIMUS_Z890_APEX:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Extra Flow Fan", 3));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Extra Flow Fan", 3));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_MAXIMUS_Z890_EXTREME:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Radiator Fan #1", 3));
                        f.Add(new Fan("Radiator Fan #2", 4));
                        f.Add(new Fan("Water Pump #1", 5));
                        f.Add(new Fan("Water Pump #2", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Radiator Fan #1", 3));
                        c.Add(new Control("Radiator Fan #2", 4));
                        c.Add(new Control("Water Pump #1", 5));
                        c.Add(new Control("Water Pump #2", 6));

                        break;

                    case Model.ROG_MAXIMUS_Z890_HERO:
                    case Model.ROG_MAXIMUS_Z890_HERO_BTF:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("Water Pump", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("Water Pump", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_STRIX_B860_G_GAMING_WIFI:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 24));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("CPU Optional Fan", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_STRIX_B860_I_GAMING_WIFI:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 24));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.ROG_STRIX_Z890_I_GAMING_WIFI:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("VRM Heatsink Fan", 2));
                        f.Add(new Fan("Extra Flow Fan", 3));
                        f.Add(new Fan("Chipset Fan", 5));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("VRM Heatsink Fan", 2));
                        c.Add(new Control("Extra Flow Fan", 3));
                        c.Add(new Control("Chipset Fan", 5));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    case Model.TUF_GAMING_Z890_PRO_WIFI:
                        v.Add(new Voltage("VRM Core Input", 0, 0.11f, 1));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVSB", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        v.Add(new Voltage("CPU Memory Controller", 10, 1.22f, 1));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        // Depending on the BIOS version, the CPU temperature is at index 21 or 22
                        t.Add(new Temperature("CPU", 21));
                        t.Add(new Temperature("CPU", 22));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("VRM", 24));
                        t.Add(new Temperature("CPU Package", 26));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Chassis Fan #2", 2));
                        f.Add(new Fan("Chassis Fan #3", 3));
                        f.Add(new Fan("Chassis Fan #4", 4));
                        f.Add(new Fan("AIO Pump", 6));
                        c.Add(new Control("Chassis Fan #1", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Chassis Fan #2", 2));
                        c.Add(new Control("Chassis Fan #3", 3));
                        c.Add(new Control("Chassis Fan #4", 4));
                        c.Add(new Control("AIO Pump", 6));

                        break;

                    default:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("Temperature #1", 1));
                        t.Add(new Temperature("Temperature #2", 2));
                        t.Add(new Temperature("Temperature #3", 3));
                        t.Add(new Temperature("Temperature #4", 4));
                        t.Add(new Temperature("Temperature #5", 5));
                        t.Add(new Temperature("Temperature #6", 6));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;
            case Manufacturer.MSI:
                switch (model)
                {
                    case Model.B360M_PRO_VDH: // NCT6797D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        //v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("CPU I/O", 6));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("CPU System Agent", 10));
                        //v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Northbridge/SoC", 12));
                        v.Add(new Voltage("DIMM", 13, 1, 1));
                        //v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Auxiliary", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        t.Add(new Temperature("Temperature #1", 5));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("System Fan #1", 2));
                        f.Add(new Fan("System Fan #2", 3));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("System Fan #1", 2));
                        c.Add(new Control("System Fan #2", 3));

                        break;

                    case Model.B450A_PRO: // NCT6797D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        //v.Add(new Voltage("Voltage #6", 5, false));
                        //v.Add(new Voltage("CPU I/O", 6));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("CPU System Agent", 10));
                        //v.Add(new Voltage("Voltage #12", 11, false));
                        v.Add(new Voltage("Northbridge/SoC", 12));
                        v.Add(new Voltage("DIMM", 13, 1, 1));
                        //v.Add(new Voltage("Voltage #15", 14, false));
                        //t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("CPU", 1));
                        t.Add(new Temperature("System", 2));
                        t.Add(new Temperature("VRM MOS", 3));
                        t.Add(new Temperature("PCH", 5));
                        t.Add(new Temperature("SMBus 0", 8));
                        f.Add(new Fan("Pump Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("System Fan #1", 2));
                        f.Add(new Fan("System Fan #2", 3));
                        f.Add(new Fan("System Fan #3", 4));
                        f.Add(new Fan("System Fan #4", 5));
                        c.Add(new Control("Pump Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("System Fan #1", 2));
                        c.Add(new Control("System Fan #2", 3));
                        c.Add(new Control("System Fan #3", 4));
                        c.Add(new Control("System Fan #4", 5));

                        break;

                    case Model.Z270_PC_MATE: // NCT6795D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("CPU I/O", 6));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("CPU System Agent", 10));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("PCH", 12));
                        v.Add(new Voltage("DIMM", 13, 1, 1));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Auxiliary", 1));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Pump Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("System Fan #1", 2));
                        f.Add(new Fan("System Fan #2", 3));
                        f.Add(new Fan("System Fan #3", 4));
                        f.Add(new Fan("System Fan #4", 5));
                        c.Add(new Control("Pump Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("System Fan #1", 2));
                        c.Add(new Control("System Fan #2", 3));
                        c.Add(new Control("System Fan #3", 4));
                        c.Add(new Control("System Fan #4", 5));

                        break;

                    case Model.X570_Gaming_Plus:
                        // NCT6797D
                        // NCT771x : PCIe 1, M.2 1, not supported
                        // RF35204 : VRM not supported

                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+5V", 1, 4, 1));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+12V", 4, 11, 1));
                        //v.Add(new Voltage("Voltage #6", 5));
                        v.Add(new Voltage("Voltage #4", 6));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        //v.Add(new Voltage("Voltage #11", 10));
                        v.Add(new Voltage("Voltage #11", 11));
                        v.Add(new Voltage("CPU NB/SoC", 12));
                        v.Add(new Voltage("DIMM", 13, 1, 1));
                        v.Add(new Voltage("Voltage #14", 14));

                        //t.Add(new Temperature("Unknown Temperature #1", 1));
                        t.Add(new Temperature("System", 2));
                        t.Add(new Temperature("MOS", 3));
                        t.Add(new Temperature("Chipset", 5));
                        t.Add(new Temperature("CPU", 9));

                        f.Add(new Fan("Pump Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("System Fan #1", 2));
                        f.Add(new Fan("System Fan #2", 3));
                        f.Add(new Fan("System Fan #3", 4));
                        f.Add(new Fan("System Fan #4", 5));
                        f.Add(new Fan("Chipset Fan", 6));

                        c.Add(new Control("Pump Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("System Fan #1", 2));
                        c.Add(new Control("System Fan #2", 3));
                        c.Add(new Control("System Fan #3", 4));
                        c.Add(new Control("System Fan #4", 5));
                        c.Add(new Control("Chipset Fan", 6));

                        break;

                    case Model.X570_MS7C35:
                        // NCT6797D
                        // NCT7802Y (on SMBus): SYS_FAN5, CPU 1.8V, Chipset SoC, Chipset CLDO - not supported
                        // Unknown: PCIe 1, PCIe 3, M.2_1

                        v.Add(new Voltage("Vcore", 0));           // CPUVCORE
                        v.Add(new Voltage("+5V", 1, 12, 3));      // VIN1
                        v.Add(new Voltage("AVCC", 2, 34, 34));    // AVSB, +3.3V analog power
                        v.Add(new Voltage("+3.3V", 3, 34, 34));   // 3VCC
                        v.Add(new Voltage("+12V", 4, 220, 20));  // VIN0
                        v.Add(new Voltage("VRM MOS", 6, true)); // VIN4, temperature input
                        v.Add(new Voltage("+3.3V Standby", 7, 34, 34));   // 3VSB, +3.3V digital power
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34, 0)); // VBAT
                        v.Add(new Voltage("CPU 1.8V", 9));        // VTT, CPU_1P8
                        v.Add(new Voltage("CPU VDDP", 10));       // VIN5
                        v.Add(new Voltage("Voltage #6", 11, true));    // VIN6, temperature input
                        v.Add(new Voltage("CPU NB/SoC", 12));     // VIN2, VCCP_NB
                        v.Add(new Voltage("DIMM", 13, 1, 1));     // VIN3
                        v.Add(new Voltage("+5V Standby", 14, 768, 330));  // VIN7, ATX_5VSB

                        t.Add(new Temperature("CPU Socket", 1));  // CPUTIN, 10k at top side of the socket
                        t.Add(new Temperature("System", 2));      // SYSTIN, P-3906
                        t.Add(new Temperature("VRM MOS", 3));     // AUXTIN0, CPUMOSTIN, 10k at left side of cpu vrm
                        t.Add(new Temperature("Chipset", 5));     // AUXTIN2, 10k at back side of the chipset
                        t.Add(new Temperature("CPU", 23));
                        // Add Thermistor Sensors for voltage inputs that are marked ad
                        t.Add(new Temperature("MOS CPU", 24));  // (VIN 4 Voltage) NTC Near MOSFET CPU VRM
                        t.Add(new Temperature("PCH", 25));      // (Voltage #6) X570 Platform Control HUB TEMP (NTC On Bottom of PCB)

                        f.Add(new Fan("Pump Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("System Fan #1", 2));
                        f.Add(new Fan("System Fan #2", 3));
                        f.Add(new Fan("System Fan #3", 4));
                        f.Add(new Fan("System Fan #4", 5));
                        f.Add(new Fan("Chipset Fan", 6));

                        c.Add(new Control("Pump Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("System Fan #1", 2));
                        c.Add(new Control("System Fan #2", 3));
                        c.Add(new Control("System Fan #3", 4));
                        c.Add(new Control("System Fan #4", 5));
                        c.Add(new Control("Chipset Fan", 6));

                        break;

                    case Model.Z390_GAMING_EDGE_AC: // NCT6797D
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("+5V", 1, ri: 4, rf: 1));

                        t.Add(new Temperature("System", 2));
                        t.Add(new Temperature("MOS", 1));
                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("M.2", 3));
                        t.Add(new Temperature("PCI-E", 4));
                        t.Add(new Temperature("CPU Socket", 5));

                        c.Add(new Control("Pump Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("System Fan #1", 5));
                        c.Add(new Control("System Fan #2", 2));
                        c.Add(new Control("System Fan #3", 4));
                        c.Add(new Control("System Fan #4", 3));
                        c.Add(new Control("System Fan #5", 6));

                        f.Add(new Fan("Pump Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("System Fan #1", 5));
                        f.Add(new Fan("System Fan #2", 2));
                        f.Add(new Fan("System Fan #3", 4));
                        f.Add(new Fan("System Fan #4", 3));
                        f.Add(new Fan("System Fan #5", 6));
                        break;

                    default:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("CPU Termination", 9));
                        v.Add(new Voltage("Voltage #11", 10, true));
                        v.Add(new Voltage("Voltage #12", 11, true));
                        v.Add(new Voltage("Voltage #13", 12, true));
                        v.Add(new Voltage("Voltage #14", 13, true));
                        v.Add(new Voltage("Voltage #15", 14, true));
                        t.Add(new Temperature("CPU Core", 0));
                        t.Add(new Temperature("Temperature #1", 1));
                        t.Add(new Temperature("Temperature #2", 2));
                        t.Add(new Temperature("Temperature #3", 3));
                        t.Add(new Temperature("Temperature #4", 4));
                        t.Add(new Temperature("Temperature #5", 5));
                        t.Add(new Temperature("Temperature #6", 6));

                        for (int i = 0; i < superIO.Fans.Length; i++)
                            f.Add(new Fan("Fan #" + (i + 1), i));

                        for (int i = 0; i < superIO.Controls.Length; i++)
                            c.Add(new Control("Fan #" + (i + 1), i));

                        break;
                }

                break;

            default:
                v.Add(new Voltage("Vcore", 0));
                v.Add(new Voltage("Voltage #2", 1, true));
                v.Add(new Voltage("AVCC", 2, 34, 34));
                v.Add(new Voltage("+3.3V", 3, 34, 34));
                v.Add(new Voltage("Voltage #5", 4, true));
                v.Add(new Voltage("Voltage #6", 5, true));
                v.Add(new Voltage("Voltage #7", 6, true));
                v.Add(new Voltage("+3V Standby", 7, 34, 34));
                v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                v.Add(new Voltage("CPU Termination", 9));
                v.Add(new Voltage("Voltage #11", 10, true));
                v.Add(new Voltage("Voltage #12", 11, true));
                v.Add(new Voltage("Voltage #13", 12, true));
                v.Add(new Voltage("Voltage #14", 13, true));
                v.Add(new Voltage("Voltage #15", 14, true));
                t.Add(new Temperature("CPU Core", 0));
                t.Add(new Temperature("Temperature #1", 1));
                t.Add(new Temperature("Temperature #2", 2));
                t.Add(new Temperature("Temperature #3", 3));
                t.Add(new Temperature("Temperature #4", 4));
                t.Add(new Temperature("Temperature #5", 5));
                t.Add(new Temperature("Temperature #6", 6));

                for (int i = 0; i < superIO.Fans.Length; i++)
                    f.Add(new Fan("Fan #" + (i + 1), i));

                for (int i = 0; i < superIO.Controls.Length; i++)
                    c.Add(new Control("Fan #" + (i + 1), i));

                break;
        }
    }

    /// <summary>
    /// Number of the CPU's own temperature (PECI 0, calibrated) in the list of temperatures, which differs between the chips.
    /// </summary>
    private static int GetNuvotonPeciIndex(ISuperIO superIO)
    {
        return superIO.Chip is Chip.NCT6798D or Chip.NCT6799D ? 22 : 21;
    }

    private static void GetWinbondConfigurationEhf(Manufacturer manufacturer, Model model, IList<Voltage> v, IList<Temperature> t, IList<Fan> f, IList<Control> c)
    {
        switch (manufacturer)
        {
            case Manufacturer.ASRock:
                switch (model)
                {
                    case Model.AOD790GX_128M: // W83627EHF
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 4, 10, 10));
                        v.Add(new Voltage("+5V", 5, 20, 10));
                        v.Add(new Voltage("+12V", 6, 28, 5));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("CPU Fan", 0));
                        f.Add(new Fan("Chassis Fan", 1));
                        c.Add(new Control("System Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Auxiliary Fan", 2));

                        break;

                    default:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        v.Add(new Voltage("Voltage #10", 9, true));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Auxiliary", 1));
                        t.Add(new Temperature("System", 2));
                        f.Add(new Fan("System Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Auxiliary Fan", 2));
                        f.Add(new Fan("CPU Fan #2", 3));
                        f.Add(new Fan("Auxiliary Fan #2", 4));
                        c.Add(new Control("System Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Auxiliary Fan", 2));

                        break;
                }

                break;

            default:
                v.Add(new Voltage("Vcore", 0));
                v.Add(new Voltage("Voltage #2", 1, true));
                v.Add(new Voltage("AVCC", 2, 34, 34));
                v.Add(new Voltage("+3.3V", 3, 34, 34));
                v.Add(new Voltage("Voltage #5", 4, true));
                v.Add(new Voltage("Voltage #6", 5, true));
                v.Add(new Voltage("Voltage #7", 6, true));
                v.Add(new Voltage("+3V Standby", 7, 34, 34));
                v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                v.Add(new Voltage("Voltage #10", 9, true));
                t.Add(new Temperature("CPU", 0));
                t.Add(new Temperature("Auxiliary", 1));
                t.Add(new Temperature("System", 2));
                f.Add(new Fan("System Fan", 0));
                f.Add(new Fan("CPU Fan", 1));
                f.Add(new Fan("Auxiliary Fan", 2));
                f.Add(new Fan("CPU Fan #2", 3));
                f.Add(new Fan("Auxiliary Fan #2", 4));
                c.Add(new Control("System Fan", 0));
                c.Add(new Control("CPU Fan", 1));
                c.Add(new Control("Auxiliary Fan", 2));

                break;
        }
    }

    private static void GetWinbondConfigurationHg(Manufacturer manufacturer, Model model, IList<Voltage> v, IList<Temperature> t, IList<Fan> f, IList<Control> c)
    {
        switch (manufacturer)
        {
            case Manufacturer.ASRock:
                switch (model)
                {
                    case Model._880GMH_USB3: // W83627DHG-P
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+5V", 5, 15, 7.5f));
                        v.Add(new Voltage("+12V", 6, 56, 10));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Power Fan", 2));
                        c.Add(new Control("System Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Auxiliary Fan", 2));

                        break;

                    default:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Auxiliary", 1));
                        t.Add(new Temperature("System", 2));
                        f.Add(new Fan("System Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Auxiliary Fan", 2));
                        f.Add(new Fan("CPU Fan #2", 3));
                        f.Add(new Fan("Auxiliary Fan #2", 4));
                        c.Add(new Control("System Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Auxiliary Fan", 2));

                        break;
                }

                break;
            case Manufacturer.ASUS:
                switch (model)
                {
                    case Model.P6T: // W83667HG
                    case Model.P6X58D_E: // W83667HG
                    case Model.RAMPAGE_II_GENE: // W83667HG
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+12V", 1, 11.5f, 1.91f));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+5V", 4, 15, 7.5f));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Power Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        c.Add(new Control("System Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Auxiliary Fan", 2));

                        break;

                    case Model.RAMPAGE_EXTREME: // W83667HG
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("+12V", 1, 12, 2));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("+5V", 4, 15, 7.5f));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Motherboard", 2));
                        f.Add(new Fan("Chassis Fan #1", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Power Fan", 2));
                        f.Add(new Fan("Chassis Fan #2", 3));
                        f.Add(new Fan("Chassis Fan #3", 4));
                        c.Add(new Control("System Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Auxiliary Fan", 2));

                        break;

                    default:
                        v.Add(new Voltage("Vcore", 0));
                        v.Add(new Voltage("Voltage #2", 1, true));
                        v.Add(new Voltage("AVCC", 2, 34, 34));
                        v.Add(new Voltage("+3.3V", 3, 34, 34));
                        v.Add(new Voltage("Voltage #5", 4, true));
                        v.Add(new Voltage("Voltage #6", 5, true));
                        v.Add(new Voltage("Voltage #7", 6, true));
                        v.Add(new Voltage("+3V Standby", 7, 34, 34));
                        v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                        t.Add(new Temperature("CPU", 0));
                        t.Add(new Temperature("Auxiliary", 1));
                        t.Add(new Temperature("System", 2));
                        f.Add(new Fan("System Fan", 0));
                        f.Add(new Fan("CPU Fan", 1));
                        f.Add(new Fan("Auxiliary Fan", 2));
                        f.Add(new Fan("CPU Fan #2", 3));
                        f.Add(new Fan("Auxiliary Fan #2", 4));
                        c.Add(new Control("System Fan", 0));
                        c.Add(new Control("CPU Fan", 1));
                        c.Add(new Control("Auxiliary Fan", 2));

                        break;
                }

                break;

            default:
                v.Add(new Voltage("Vcore", 0));
                v.Add(new Voltage("Voltage #2", 1, true));
                v.Add(new Voltage("AVCC", 2, 34, 34));
                v.Add(new Voltage("+3.3V", 3, 34, 34));
                v.Add(new Voltage("Voltage #5", 4, true));
                v.Add(new Voltage("Voltage #6", 5, true));
                v.Add(new Voltage("Voltage #7", 6, true));
                v.Add(new Voltage("+3V Standby", 7, 34, 34));
                v.Add(new Voltage("CMOS Battery", 8, 34, 34));
                t.Add(new Temperature("CPU", 0));
                t.Add(new Temperature("Auxiliary", 1));
                t.Add(new Temperature("System", 2));
                f.Add(new Fan("System Fan", 0));
                f.Add(new Fan("CPU Fan", 1));
                f.Add(new Fan("Auxiliary Fan", 2));
                f.Add(new Fan("CPU Fan #2", 3));
                f.Add(new Fan("Auxiliary Fan #2", 4));
                c.Add(new Control("System Fan", 0));
                c.Add(new Control("CPU Fan", 1));
                c.Add(new Control("Auxiliary Fan", 2));

                break;
        }
    }

    public override string GetReport()
    {
        StringBuilder sb = new();
        sb.AppendLine(_superIO.GetReport());
        sb.AppendLine();
        sb.AppendLine("Temperature debug (SuperIO read):");

        try
        {
            // If there are named sensors created, iterate them; otherwise use superIO.Temperatures
            if (_temperatures != null && _temperatures.Count > 0)
            {
                foreach (Sensor s in _temperatures)
                {
                    int idx = s.Index;
                    float? v = _readTemperature != null ? _readTemperature(idx) : null;
                    sb.Append("  Index ").Append(idx).Append(" \"").Append(s.Name).Append("\": ");
                    sb.AppendLine(v.HasValue ? v.Value.ToString("F2", CultureInfo.InvariantCulture) : "null");
                }
            }
            else
            {
                // Fallback: dump raw superIO.Temperatures if available
                var temps = (_superIO?.Temperatures);
                if (temps != null)
                {
                    for (int i = 0; i < temps.Length; i++)
                    {
                        sb.Append("  Raw Index ").Append(i).Append(": ");
                        sb.AppendLine(temps[i].HasValue ? temps[i].Value.ToString("F2", CultureInfo.InvariantCulture) : "null");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            sb.AppendLine("  Exception while reading temperatures: " + ex.Message);
        }

        return sb.ToString();
    }

    public override void Update()
    {
        _superIO.Update();

        foreach (Sensor sensor in _voltages)
        {
            float? value = _readVoltage(sensor.Index);
            if (value.HasValue)
            {
                sensor.Value = value + ((value - sensor.Parameters[2].Value) * sensor.Parameters[0].Value / sensor.Parameters[1].Value);
                ActivateSensor(sensor);
            }
        }

        foreach (Sensor sensor in _temperatures)
        {
            float? value = _readTemperature(sensor.Index);
            if (value.HasValue)
            {
                sensor.Value = value + sensor.Parameters[0].Value;
                ActivateSensor(sensor);
            }
            else
            {
                if (_motherboard.Model == Model.X570_MS7C35) // Add Temp Value for CPU MOS TEMPERATURE & PCH TEMPERATURE
                {
                    float? voltage = null;

                    if (sensor.Index == 24)
                    {
                        voltage = _readVoltage(6);
                    }
                    else if (sensor.Index == 25)
                    {
                        voltage = _readVoltage(11);
                    }

                    if (!voltage.HasValue || voltage.Value <= 0)
                        continue;

                    double R = (10000.0 * voltage.Value / (2.048 - 1.0));            //Convert voltage measured to resistance value
                    double T = ((298.15 * 3435.0) / ((298.15 * Math.Log(R / 10000.0)) + 3435.0));  // Use R value in steinhart and hart equation, calculate temperature value in kelvin
                    float Tc = (float)(T - 273.15);                            // Converting kelvin to celsius

                    sensor.Value = Tc + sensor.Parameters[0].Value;
                    ActivateSensor(sensor);
                }
            }
        }

        foreach (Sensor sensor in _fans)
        {
            float? value = _readFan(sensor.Index);
            if (value.HasValue)
            {
                sensor.Value = value;
                ActivateSensor(sensor);
            }
        }

        foreach (Sensor sensor in _controls)
        {
            sensor.Value = _readControl(sensor.Index);
        }

        _postUpdate();
    }

    public override void Close()
    {
        foreach (Sensor sensor in _controls)
        {
            // restore all controls back to default
            _superIO.SetControl(sensor.Index, null);
        }

        base.Close();
    }

    private delegate float? ReadValueDelegate(int index);

    private delegate void UpdateDelegate();
}
