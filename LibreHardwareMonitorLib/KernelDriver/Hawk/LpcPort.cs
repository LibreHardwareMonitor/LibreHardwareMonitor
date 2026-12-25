// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal sealed class HawkLpcPort : ILpcPort, ILpcPortIo, INct6701DHardwareMonitorActivation
{
    private readonly DeviceHost _deviceHost;
    private volatile bool _closed;
    private SuperIoConfigurationMode _configurationMode;
    private byte? _logicalDeviceNumber;
    private ushort _registerPort = 0x2E;
    private ushort _valuePort = 0x2F;

    public HawkLpcPort(DeviceHost deviceHost)
    {
        _deviceHost = deviceHost;
    }

    public void SelectSlot(int slot)
    {
        _registerPort = slot == 0 ? (ushort)0x2E : (ushort)0x4E;
        _valuePort = (ushort)(_registerPort + 1);
    }

    public void FindBars()
    { }

    public ISuperIoRegister CreateSuperIoRegister(SuperIoRuntimeRegistration registration)
    {
        if (TryAcquire(out var lease))
        {
            using (lease)
            {
                if (lease.Driver.TryRegisterMainboardChipTransport(CreateMainboardChipInfo(registration), out var packet, out _))
                    return new SuperIoRegister(_deviceHost, packet.ChipIndex, registration);
            }
        }

        return new RawSuperIoRegister(this, registration);
    }

    public void EnterConfigurationMode(SuperIoConfigurationMode mode)
    {
        _configurationMode = mode;
        _logicalDeviceNumber = null;
    }

    public void ExitConfigurationMode(SuperIoConfigurationMode mode)
    {
        _configurationMode = SuperIoConfigurationMode.Current;
        _logicalDeviceNumber = null;
    }

    public void SelectLogicalDevice(byte logicalDeviceNumber)
    {
        _logicalDeviceNumber = logicalDeviceNumber;
    }

    public bool TryEnableNct6701DHardwareMonitor(ushort expectedChipId)
    {
        if (!TryAcquire(out var lease))
            return false;

        using (lease)
            return lease.Driver.TryEnableNct6701DHardwareMonitor(_registerPort, expectedChipId, out _);
    }

    public void DisableNuvotonHardwareMonitorIoSpaceLock(ushort expectedChipId)
    {
        if (!TryAcquire(out var lease))
            return;

        using (lease)
            lease.Driver.TryDisableNuvotonHardwareMonitorIoSpaceLock(_registerPort, expectedChipId, out _);
    }

    public byte ReadPort(ushort port) => TryReadPort(port, out byte value) ? value : (byte)0xFF;

    public bool TryReadPort(ushort port, out byte value)
    {
        value = 0;
        if (!TryAcquire(out var lease))
            return false;

        using (lease)
        {
            if (!lease.Driver.TryReadHardwareAccessValue(DriverHardwareAccessSpace.IoPort, port, 0, sizeof(byte), out ulong result, out _))
                return false;

            value = (byte)result;
            return true;
        }
    }

    public void WritePort(ushort port, byte value) => TryWritePort(port, value);

    public bool TryWritePort(ushort port, byte value)
    {
        if (!TryAcquire(out var lease))
            return false;

        using (lease)
            return TryWritePort(lease.Driver, port, value);
    }

    public byte ReadByte(byte register)
    {
        if (!TryAcquireConfiguration(out var lease, out var mode))
            return byte.MaxValue;

        using (lease)
            return ReadByte(lease.Driver, mode, register);
    }

    public ushort ReadWord(byte register)
    {
        if (!TryAcquireConfiguration(out var lease, out var mode))
            return ushort.MaxValue;

        using (lease)
        {
            byte high = ReadByte(lease.Driver, mode, register);
            byte low = ReadByte(lease.Driver, mode, (byte)(register + 1));
            return (ushort)((high << 8) | low);
        }
    }

    public void WriteByte(byte register, byte value)
    {
        if (!TryAcquire(out var lease))
            return;

        using (lease)
        {
            if (TryWritePort(lease.Driver, _registerPort, register))
                TryWritePort(lease.Driver, _valuePort, value);
        }
    }

    public void Close() => _closed = true;

    public void Dispose() => Close();

    private bool TryAcquire(out DeviceHost.Lease lease)
    {
        lease = default;
        return !_closed && _deviceHost.TryAcquire(out lease);
    }

    private bool TryAcquireConfiguration(out DeviceHost.Lease lease, out MainboardChipConfigurationMode mode)
    {
        lease = default;
        return TryGetMainboardChipConfigurationMode(_configurationMode, out mode) && TryAcquire(out lease);
    }

    private byte ReadByte(DriverDevice driver, MainboardChipConfigurationMode mode, byte register)
    {
        return driver.TryReadMainboardChipConfiguration(_registerPort, mode, register, _logicalDeviceNumber, out byte value, out _)
            ? value
            : byte.MaxValue;
    }

    private static bool TryWritePort(DriverDevice driver, ushort port, byte value)
    {
        return driver.TryWriteHardwareAccessValue(DriverHardwareAccessSpace.IoPort, port, 0, sizeof(byte), value, out _);
    }

    private static MainboardChipInfo CreateMainboardChipInfo(SuperIoRuntimeRegistration registration)
    {
        var flags = MainboardChipFlags.HasConfigPort | MainboardChipFlags.HasRuntimeIo;

        if (registration.AccessKind == SuperIoRuntimeKind.BankedIndexedIo ||
            registration.AccessKind == SuperIoRuntimeKind.NuvotonEsio)
        {
            flags |= MainboardChipFlags.HasBankedRuntimeIo;
        }

        switch (registration.AccessKind)
        {
            case SuperIoRuntimeKind.NuvotonEsio:
                flags |= MainboardChipFlags.RuntimeUsesEsioPageMutex;
                break;
            case SuperIoRuntimeKind.DirectIo:
                flags |= MainboardChipFlags.RuntimeUsesDirectIo;
                break;
        }

        return new MainboardChipInfo
        {
            Size = (uint)System.Runtime.InteropServices.Marshal.SizeOf<MainboardChipInfo>(),
            Version = InteropConstants.MAINBOARD_CHIP_INFO_VERSION,
            Vendor = ToMainboardChipVendor(registration.Vendor),
            AccessKind = ToMainboardChipAccessKind(registration.AccessKind),
            RawChipID = registration.RawChipId,
            RawRevision = registration.RawRevision,
            Flags = flags,
            ConfigIndexPort = registration.ConfigIndexPort,
            ConfigDataPort = registration.ConfigDataPort,
            RuntimeIndexPort = registration.RuntimeIndexPort,
            RuntimeDataPort = registration.RuntimeDataPort,
            RuntimeBankPort = registration.RuntimeBankPort,
            BaseAddress = registration.BaseAddress,
            LogicalDeviceNumber = registration.LogicalDeviceNumber,
            BankSelectRegister = registration.BankSelectRegister,
            RuntimeAddressRegister = registration.RuntimeAddressRegister,
            ChipHandle = 0,
        };
    }

    private static MainboardChipVendor ToMainboardChipVendor(SuperIoRuntimeVendor vendor)
    {
        return vendor switch
        {
            SuperIoRuntimeVendor.National => MainboardChipVendor.National,
            SuperIoRuntimeVendor.Smsc => MainboardChipVendor.Smsc,
            SuperIoRuntimeVendor.NuvotonWinbond => MainboardChipVendor.NuvotonWinbond,
            SuperIoRuntimeVendor.Ite => MainboardChipVendor.Ite,
            SuperIoRuntimeVendor.Fintek => MainboardChipVendor.Fintek,
            SuperIoRuntimeVendor.Via => MainboardChipVendor.Via,
            SuperIoRuntimeVendor.AsusEmbeddedController => MainboardChipVendor.AsusEmbeddedController,
            SuperIoRuntimeVendor.Aspeed => MainboardChipVendor.Aspeed,
            _ => MainboardChipVendor.Unknown
        };
    }

    private static MainboardChipAccessKind ToMainboardChipAccessKind(SuperIoRuntimeKind accessKind)
    {
        return accessKind switch
        {
            SuperIoRuntimeKind.BankedIndexedIo => MainboardChipAccessKind.SuperIoBankedIndexedIo,
            SuperIoRuntimeKind.NuvotonEsio => MainboardChipAccessKind.SuperIoBankedIndexedIo,
            SuperIoRuntimeKind.DirectIo => MainboardChipAccessKind.SuperIoIndexedIo,
            _ => MainboardChipAccessKind.SuperIoIndexedIo
        };
    }

    private static bool TryGetMainboardChipConfigurationMode
    (
        SuperIoConfigurationMode mode,
        out MainboardChipConfigurationMode configurationMode)
    {
        switch (mode)
        {
            case SuperIoConfigurationMode.WinbondNuvotonFintek:
                configurationMode = MainboardChipConfigurationMode.WinbondNuvotonFintek;
                return true;
            case SuperIoConfigurationMode.IteLegacy:
                configurationMode = MainboardChipConfigurationMode.IteLegacy;
                return true;
            case SuperIoConfigurationMode.Smsc:
                configurationMode = MainboardChipConfigurationMode.Smsc;
                return true;
            default:
                configurationMode = default;
                return false;
        }
    }
}
