// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using System.Diagnostics;
using System.IO;
using HidSharp;

namespace LibreHardwareMonitor.Hardware.Controller.Nzxt;

// Smart Device V2 and RGB & Fan Controllers share the three-channel nzxt-smart2 protocol.
internal sealed class SmartDeviceV2 : Hardware
{
    private const int ChannelCount = 3;
    private readonly Sensor[] _fans = new Sensor[ChannelCount];
    private readonly Sensor[] _duties = new Sensor[ChannelCount];
    private readonly byte?[] _originalDuty = new byte?[ChannelCount];
    private readonly byte[] _input = new byte[64];
    private readonly byte[] _status = new byte[64];
    private readonly Stopwatch _reportAge = new();
    private readonly HidStream _stream;

    public SmartDeviceV2(HidDevice dev, ISettings settings)
        : base(dev.ProductID is 0x2006 or 0x200D or 0x200F ? "NZXT Smart Device V2" : "NZXT RGB & Fan Controller", new Identifier(dev), settings)
    {
        if (!dev.TryOpen(out _stream))
            return;

        _stream.ReadTimeout = 0;
        _stream.WriteTimeout = 250;

        // Enable periodic reports at 500 ms. The separate fan detection command
        // (60 03) resets the duty cycles and can disrupt an existing fan curve.
        if (!TryWrite([0x60, 0x02, 0x01, 0xE8, 0x01, 0x01, 0xE8, 0x01]))
        {
            _stream.Close();
            return;
        }

        for (int i = 0; i < ChannelCount; i++)
        {
            _fans[i] = new Sensor($"Fan #{i + 1}", i, SensorType.Fan, this, settings);
            _duties[i] = new Sensor($"Fan #{i + 1}", i, SensorType.Control, this, settings);
            _duties[i].Control = new Control(_duties[i], settings, 0, 100);
            ActivateSensor(_fans[i]);
            ActivateSensor(_duties[i]);
        }

        IsValid = true;
    }

    public override HardwareType HardwareType => HardwareType.Cooler;
    public bool IsValid { get; }

    public override void Update()
    {
        if (!TryReadSpeedReport())
        {
            if (_reportAge.IsRunning && _reportAge.ElapsedMilliseconds >= 3000)
            {
                _reportAge.Reset();
                for (int i = 0; i < ChannelCount; i++)
                    _fans[i].Value = _duties[i].Value = null;
            }

            return;
        }

        _reportAge.Restart();
        for (int i = 0; i < ChannelCount; i++)
        {
            // Type 1 is a voltage-controlled fan, type 2 is PWM. Empty ports
            // can still report a nonzero duty, so do not infer presence from it.
            byte type = _status[16 + i];
            byte duty = _status[40 + i];
            if (type is not (1 or 2) || duty > 100)
            {
                if (type == 0)
                    _originalDuty[i] = null;

                _fans[i].Value = _duties[i].Value = null;
                continue;
            }

            _fans[i].Value = _status[24 + i * 2] | (_status[25 + i * 2] << 8);
            _duties[i].Value = duty;

            IControl control = _duties[i].Control;
            if (control.ControlMode != ControlMode.Software)
            {
                RestoreDuty(i);
                continue;
            }

            float requested = control.SoftwareValue;
            if (requested is >= 0 and <= 100)
            {
                // Zero stops the fan, so do not round a positive request down to zero.
                byte target = (byte)Math.Ceiling(requested);
                if (target != duty)
                {
                    _originalDuty[i] ??= duty;
                    SetDuty(i, target);
                }
            }
        }
    }

    private bool TryReadSpeedReport()
    {
        bool found = false;
        try
        {
            // Drain queued reports without waiting for the next reporting interval.
            for (int i = 0; i < 32; i++)
            {
                int length = _stream.Read(_input);
                if (length == 0)
                    return found;

                if (length >= 40 + ChannelCount && _input[0] == 0x67 && _input[1] == 0x02)
                {
                    Array.Copy(_input, _status, length);
                    found = true;
                }
            }
        }
        catch (TimeoutException)
        {
            return found;
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            return false;
        }

        // The queue may still contain newer data. Wait for the next update.
        return false;
    }

    private bool SetDuty(int channel, byte duty)
    {
        byte[] command = new byte[64];
        command[0] = 0x62;
        command[1] = 0x01;
        command[2] = (byte)(1 << channel);
        command[3 + channel] = duty;
        return TryWrite(command);
    }

    private bool TryWrite(byte[] command)
    {
        try
        {
            _stream.Write(command);
            return true;
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or ObjectDisposedException)
        {
            return false;
        }
    }

    private void RestoreDuty(int channel)
    {
        if (_originalDuty[channel] is byte duty && SetDuty(channel, duty))
            _originalDuty[channel] = null;
    }

    public override void Close()
    {
        for (int i = 0; i < ChannelCount; i++)
            RestoreDuty(i);

        _stream?.Close();
        base.Close();
    }
}
