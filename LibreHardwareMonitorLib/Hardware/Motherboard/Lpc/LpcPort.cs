// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// Partial Copyright (C) Michael Möller <mmoeller@openhardwaremonitor.org> and Contributors.
// All Rights Reserved.

using LibreHardwareMonitor.KernelDriver;

namespace LibreHardwareMonitor.Hardware.Motherboard.Lpc;

internal class LpcPort
{
    private readonly ILpcPort _lpcPort;
    private ushort _nuvotonChipId;

    public LpcPort(ushort registerPort, ushort valuePort)
    {
        RegisterPort = registerPort;
        ValuePort = valuePort;
        _lpcPort = HardwareDriver.Instance.CreateLpcPort();
        _lpcPort.SelectSlot(registerPort == 0x2e ? 0 : 1);
    }

    public ushort RegisterPort { get; }

    public ushort ValuePort { get; }

    public byte ReadIoPort(ushort port)
    {
        return _lpcPort.ReadPort(port);
    }

    public void WriteIoPort(ushort port, byte value)
    {
        _lpcPort.WritePort(port, value);
    }

    public byte ReadByte(byte register)
    {
        return _lpcPort.ReadByte(register);
    }

    public void WriteByte(byte register, byte value)
    {
        _lpcPort.WriteByte(register, value);
    }

    public ushort ReadWord(byte register)
    {
        return _lpcPort.ReadWord(register);
    }

    public bool TryReadWord(byte register, out ushort value)
    {
        value = ReadWord(register);
        return value != 0xFFFF;
    }

    public void FindBars()
    {
        _lpcPort.FindBars();
    }

    public ISuperIoRegister CreateSuperIoRegister(SuperIoRuntimeRegistration registration)
    {
        if (registration.Vendor == SuperIoRuntimeVendor.NuvotonWinbond)
        {
            _nuvotonChipId = (ushort)(registration.RawChipId >> 16);
        }

        return _lpcPort.CreateSuperIoRegister(registration);
    }

    public void Select(byte logicalDeviceNumber)
    {
        _lpcPort.SelectLogicalDevice(logicalDeviceNumber);
    }

    public void WinbondNuvotonFintekEnter()
    {
        _lpcPort.EnterConfigurationMode(SuperIoConfigurationMode.WinbondNuvotonFintek);
    }

    public void WinbondNuvotonFintekExit()
    {
        _lpcPort.ExitConfigurationMode(SuperIoConfigurationMode.WinbondNuvotonFintek);
    }

    public bool TryEnableNct6701DHardwareMonitor(ushort expectedChipId)
    {
        const byte activationRegister = 0x30;
        const byte enabledValue = 0x01;

        byte activationState = ReadByte(activationRegister);

        if (_lpcPort is INct6701DHardwareMonitorActivation activation)
        {
            return (activationState != byte.MaxValue && (activationState & enabledValue) != 0) ||
                   activation.TryEnableNct6701DHardwareMonitor(expectedChipId);
        }

        if (activationState == 0)
            WriteByte(activationRegister, enabledValue);

        return true;
    }

    public void NuvotonDisableIOSpaceLock(ushort expectedChipId)
    {
        _nuvotonChipId = expectedChipId;
        _lpcPort.DisableNuvotonHardwareMonitorIoSpaceLock(expectedChipId);
    }

    public void NuvotonDisableIOSpaceLock()
    {
        if (_nuvotonChipId != 0)
        {
            _lpcPort.DisableNuvotonHardwareMonitorIoSpaceLock(_nuvotonChipId);
        }
    }

    public void IT87Enter()
    {
        _lpcPort.EnterConfigurationMode(SuperIoConfigurationMode.IteLegacy);
    }

    public void IT87Exit()
    {
        _lpcPort.ExitConfigurationMode(SuperIoConfigurationMode.IteLegacy);
    }

    public void SmscEnter()
    {
        _lpcPort.EnterConfigurationMode(SuperIoConfigurationMode.Smsc);
    }

    public void SmscExit()
    {
        _lpcPort.ExitConfigurationMode(SuperIoConfigurationMode.Smsc);
    }

    public void Close() => _lpcPort.Close();
}
