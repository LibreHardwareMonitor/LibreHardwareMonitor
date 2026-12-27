// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// Partial Copyright (C) Michael Möller <mmoeller@openhardwaremonitor.org> and Contributors.
// All Rights Reserved.

using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using LibreHardwareMonitor.KernelDriver;

namespace LibreHardwareMonitor.Hardware.Cpu;

internal sealed class Amd10Cpu : AmdCpu
{
    /// <summary>
    /// The number of hertz in one megahertz.
    /// </summary>
    private const double HertzPerMegahertz = 1_000_000;

    /// <summary>
    /// The CPU family that derives its multiplier from the main PLL frequency ID.
    /// </summary>
    private const uint PllClockFamily = 0x14;

    private readonly Sensor _busClock;
    private readonly Sensor[] _coreClocks;
    private readonly Sensor _coreTemperature;
    private readonly Sensor _coreVoltage;
    private readonly Sensor[] _cStatesResidency;
    private readonly bool _hasSmuTemperatureRegister;
    private readonly bool _isSvi2;
    private readonly Sensor _northbridgeVoltage;
    private readonly FileStream _temperatureStream;

    /// <summary>
    /// The measured reference clock in hertz, or null if calibration did not produce a valid result.
    /// </summary>
    private readonly double? _measuredReferenceClockHz;

    private readonly IAmdFamily10 _amdFamily10;

    public Amd10Cpu(int processorIndex, CpuId[][] cpuId, ISettings settings) : base(processorIndex, cpuId, settings)
    {
        _amdFamily10 = HardwareDriver.Instance.CreateAmdFamily10();

        // AMD family 1Xh processors support only one temperature sensor
        _coreTemperature = new Sensor("CPU Cores", 0, SensorType.Temperature, this, new[] { new ParameterDescription("Offset [°C]", "Temperature offset.", 0) }, settings);

        _coreVoltage = new Sensor("CPU Cores", 0, SensorType.Voltage, this, settings);
        ActivateSensor(_coreVoltage);

        _northbridgeVoltage = new Sensor("Northbridge", 1, SensorType.Voltage, this, settings);
        ActivateSensor(_northbridgeVoltage);

        _isSvi2 = (_family == 0x15 && _model >= 0x10) || _family == 0x16;

        _hasSmuTemperatureRegister = _family == 0x15 && _model is >= 0x60 and <= 0x7F;

        // get the pci address for the Miscellaneous Control registers
        _busClock = new Sensor("Bus Speed", 0, SensorType.Clock, this, settings);
        _coreClocks = new Sensor[_coreCount];
        for (int i = 0; i < _coreClocks.Length; i++)
        {
            _coreClocks[i] = new Sensor(CoreString(i), i + 1, SensorType.Clock, this, settings);
        }

        _measuredReferenceClockHz = MeasureReferenceClockHz(cpuId[0][0].Affinity);

        if (_measuredReferenceClockHz is double referenceClockHz)
        {
            _busClock.Value = (float)(referenceClockHz / HertzPerMegahertz);
            ActivateSensor(_busClock);
        }

        // the file reader for lm-sensors support on Linux
        _temperatureStream = null;

        if (Software.OperatingSystem.IsUnix)
        {
            foreach (string path in Directory.GetDirectories("/sys/class/hwmon/"))
            {
                string name = null;
                try
                {
                    using StreamReader reader = new(path + "/device/name");

                    name = reader.ReadLine();
                }
                catch (IOException)
                { }

                _temperatureStream = name switch
                {
                    "k10temp" => new FileStream(path + "/device/temp1_input", FileMode.Open, FileAccess.Read, FileShare.ReadWrite),
                    _ => _temperatureStream
                };
            }
        }

        if (_amdFamily10.HaveCstateResidencyInfo())
        {
            _cStatesResidency = new[] { new Sensor("CPU Package C2", 0, SensorType.Level, this, settings), new Sensor("CPU Package C3", 1, SensorType.Level, this, settings) };
            ActivateSensor(_cStatesResidency[0]);
            ActivateSensor(_cStatesResidency[1]);
        }

        Update();
    }

    /// <summary>
    /// Measures a reference clock from agreeing samples on one logical processor.
    /// </summary>
    /// <param name="affinity">The logical processor to sample.</param>
    /// <returns>The reference clock in hertz, or null if the samples do not agree.</returns>
    private double? MeasureReferenceClockHz(GroupAffinity affinity)
    {
        if (!AmdLegacyClockDecoder.IsSupportedFamily((int)_family) || !TryReadClockTimingControl(out uint? clockTimingControl))
        {
            return null;
        }

        double[] samples = new double[AmdLegacyClockDecoder.CalibrationSampleCount];
        int sampleCount = 0;

        // Collect valid reference clock samples, allowing extra attempts when a measurement fails.
        for (int i = 0; i < AmdLegacyClockDecoder.CalibrationAttemptCount && sampleCount < samples.Length; i++)
        {
            if (_amdFamily10.TryMeasureReferenceClockHz((int)_family, affinity, clockTimingControl, out double referenceClockHz))
            {
                samples[sampleCount++] = referenceClockHz;
            }
        }

        return AmdLegacyClockDecoder.GetMedianReferenceClockHz(samples, sampleCount);
    }

    public override string GetReport()
    {
        StringBuilder r = new();
        r.Append(base.GetReport());
        r.Append("Measured Reference Clock (MHz): ");
        r.AppendLine((_measuredReferenceClockHz / HertzPerMegahertz)?.ToString(CultureInfo.InvariantCulture) ?? "Unavailable");

        if (_measuredReferenceClockHz is null && AmdLegacyClockDecoder.GetNominalReferenceClockHz((int)_family) is double nominalClockHz)
        {
            r.AppendLine($"Nominal Reference Clock Fallback (MHz): {(nominalClockHz / HertzPerMegahertz).ToString(CultureInfo.InvariantCulture)}");
        }

        if (_family == PllClockFamily && TryReadClockTimingControl(out uint? clockTimingControl) && clockTimingControl is uint value)
        {
            r.Append("PCI Register D18F3xD4: ");
            r.AppendLine(value.ToString("X8", CultureInfo.InvariantCulture));
        }

        r.AppendLine();
        return r.ToString();
    }

    /// <summary>
    /// Reads the Family 14h register containing the main PLL frequency ID.
    /// </summary>
    /// <param name="clockTimingControl">Receives the register, or null if the family does not need it or the read fails.</param>
    /// <returns>Whether the family needs no PLL register or the register could be read.</returns>
    private bool TryReadClockTimingControl(out uint? clockTimingControl)
    {
        clockTimingControl = null;

        if (_family != PllClockFamily)
        {
            return true;
        }

        if (!_amdFamily10.TryReadMiscCtl(Index, AmdLegacyClockDecoder.Family14ClockTimingControlRegister, out uint value))
        {
            return false;
        }

        clockTimingControl = value;

        return true;
    }

    private static string ReadFirstLine(Stream stream)
    {
        StringBuilder stringBuilder = new();

        try
        {
            stream.Seek(0, SeekOrigin.Begin);
            int b = stream.ReadByte();
            while (b is not -1 and not 10)
            {
                stringBuilder.Append((char)b);
                b = stream.ReadByte();
            }
        }
        catch
        { }

        return stringBuilder.ToString();
    }

    public override void Update()
    {
        base.Update();

        if (_temperatureStream == null)
        {
            bool isValueValid = true;
            uint value = 0;
            try
            {
                if (_hasSmuTemperatureRegister)
                    isValueValid = ReadSmuRegister(SMU_REPORTED_TEMP_CTRL_OFFSET, out value);
                else
                    isValueValid = _amdFamily10.TryReadMiscCtl(Index, REPORTED_TEMPERATURE_CONTROL_REGISTER, out value);
            }
            catch
            {
                isValueValid = false;
            }

            if (isValueValid && DecodeReportedTemperature(value) is float temperature)
            {
                _coreTemperature.Value = temperature + _coreTemperature.Parameters[0].Value;
                ActivateSensor(_coreTemperature);
            }
            else
            {
                DeactivateSensor(_coreTemperature);
            }
        }
        else
        {
            string s = ReadFirstLine(_temperatureStream);
            try
            {
                _coreTemperature.Value = 0.001f * long.Parse(s, CultureInfo.InvariantCulture);
                ActivateSensor(_coreTemperature);
            }
            catch
            {
                DeactivateSensor(_coreTemperature);
            }
        }

        RefreshCoreClocksAndVoltages();

        if (_cStatesResidency != null)
        {
            if (_amdFamily10.TryReadCstateResidency(out byte[] results) && results.Length >= _cStatesResidency.Length)
            {
                for (int i = 0; i < _cStatesResidency.Length; i++)
                {
                    _cStatesResidency[i].Value = results[i] / 256f * 100;
                }
            }
        }
    }

    private float? DecodeReportedTemperature(uint value)
    {
        const uint temperatureSelectMask = 0x30000;
        uint temperatureSelect = value & temperatureSelectMask;

        // The indirect register exposes live Tctl only with selector 00b.
        if (_hasSmuTemperatureRegister && temperatureSelect != 0)
        {
            return null;
        }

        uint rawTemperature = value >> 21;
        bool hasTemperatureOffset = (_family is 0x15 or 0x16) && temperatureSelect == temperatureSelectMask;

        if (hasTemperatureOffset && _family == 0x15 && _model <= 0x0F)
        {
            // Family 15h models 00h–0Fh use CurTmp[10:2] in the offset range.
            rawTemperature &= 0x7FC;
        }

        return rawTemperature / 8.0f - (hasTemperatureOffset ? 49.0f : 0);
    }

    /// <summary>
    /// Updates the per-core P-state clocks and aggregates the voltages reported by readable cores.
    /// </summary>
    private void RefreshCoreClocksAndVoltages()
    {
        double? referenceClockHz = _measuredReferenceClockHz ?? AmdLegacyClockDecoder.GetNominalReferenceClockHz((int)_family);
        TryReadClockTimingControl(out uint? clockTimingControl);

        float? maxCoreVoltage = null;
        float? maxNbVoltage = null;

        // Read each core's COFVID status and use successful reads for its clock and the voltage maxima.
        for (int i = 0; i < _coreClocks.Length; i++)
        {
            Thread.Sleep(1);

            if (!_amdFamily10.ReadMsr(AmdLegacyClockDecoder.CofVidStatusRegister, out uint curEax, out _, _cpuId[i][0].Affinity))
            {
                _coreClocks[i].Value = null;
                continue;
            }

            if (referenceClockHz is double clockHz && AmdLegacyClockDecoder.DecodeCoreMultiplier((int)_family, curEax, clockTimingControl) is double multiplier)
            {
                _coreClocks[i].Value = (float)(multiplier * clockHz / HertzPerMegahertz);

                ActivateSensor(_coreClocks[i]);
            }
            else
            {
                _coreClocks[i].Value = null;
            }

            float SVI2Volt(uint vid) => vid < 0b1111_1000 ? 1.5500f - (0.00625f * vid) : 0;

            float SVI1Volt(uint vid) => vid < 0x7C ? 1.550f - (0.0125f * vid) : 0;

            float newCoreVoltage, newNbVoltage;
            uint coreVid60 = (curEax >> 9) & 0x7F;
            if (_isSvi2)
            {
                newCoreVoltage = SVI2Volt((curEax >> 13 & 0x80) | coreVid60);
                newNbVoltage = SVI2Volt(curEax >> 24);
            }
            else
            {
                newCoreVoltage = SVI1Volt(coreVid60);
                newNbVoltage = SVI1Volt(curEax >> 25);
            }

            if (maxCoreVoltage == null || newCoreVoltage > maxCoreVoltage)
            {
                maxCoreVoltage = newCoreVoltage;
            }

            if (maxNbVoltage == null || newNbVoltage > maxNbVoltage)
            {
                maxNbVoltage = newNbVoltage;
            }
        }

        _coreVoltage.Value = maxCoreVoltage;
        _northbridgeVoltage.Value = maxNbVoltage;
    }

    private bool ReadSmuRegister(uint address, out uint value)
    {
        value = 0;
        if (!Mutexes.WaitPciBus(10))
            return false;

        try
        {
            return _amdFamily10.TryReadSmu(address, out value);
        }
        catch
        {
            return false;
        }
        finally
        {
            Mutexes.ReleasePciBus();
        }
    }

    public override void Close()
    {
        base.Close();
        _temperatureStream?.Close();
        _amdFamily10.Close();
    }

    // ReSharper disable InconsistentNaming
    private const uint REPORTED_TEMPERATURE_CONTROL_REGISTER = 0xA4;
    private const uint SMU_REPORTED_TEMP_CTRL_OFFSET = 0xD8200CA4;
    // ReSharper restore InconsistentNaming
}
