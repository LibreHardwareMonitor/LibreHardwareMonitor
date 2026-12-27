// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using BlackSharp.Driver.Interop.Enums;

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal sealed class SuperIoRegister : ISuperIoRegister
{
    private readonly uint _chipHandle;
    private readonly DeviceHost _deviceHost;
    private readonly SuperIoRuntimeRegistration _registration;
    private volatile bool _closed;

    public SuperIoRegister(DeviceHost deviceHost, uint chipHandle, SuperIoRuntimeRegistration registration)
    {
        _deviceHost = deviceHost;
        _chipHandle = chipHandle;
        _registration = registration;
    }

    public byte ReadRegister(ushort address)
    {
        return ReadRegister(GetAddressBank(address), (byte)(address & 0xFF));
    }

    public bool TryReadRegister(ushort address, out byte value)
    {
        return TryReadRegister(GetAddressBank(address), (byte)(address & 0xFF), out value);
    }

    public void WriteRegister(ushort address, byte value)
    {
        if (_registration.AccessKind is SuperIoRuntimeKind.BankedIndexedIo or SuperIoRuntimeKind.NuvotonEsio)
        {
            WriteRegister((byte)(address >> 8), (byte)(address & 0xFF), value);
            return;
        }

        WriteRuntimeRegister((byte)(address & 0xFF), value, 0, MainboardChipRegisterAccessFlags.None);
    }

    public byte ReadRegister(byte bank, byte register)
    {
        return TryReadRuntimeRegister(bank, register, out byte value) ? value : (byte)0xFF;
    }

    public bool TryReadRegister(byte bank, byte register, out byte value)
    {
        try
        {
            if (TryReadRuntimeRegister(bank, register, out value))
                return true;
        }
        catch
        {
            // Treat driver exceptions as failed reads.
        }

        value = 0xFF;
        return false;
    }

    public void WriteRegister(byte bank, byte register, byte value)
    {
        WriteRuntimeRegister(register, value, bank, CreateAccessFlags());
    }

    public void Close() => _closed = true;

    public void Dispose() => Close();

    private byte GetAddressBank(ushort address)
    {
        return _registration.AccessKind is SuperIoRuntimeKind.BankedIndexedIo or SuperIoRuntimeKind.NuvotonEsio
            ? (byte)(address >> 8)
            : (byte)0;
    }

    private bool TryReadRuntimeRegister(byte bank, byte register, out byte value)
    {
        value = byte.MaxValue;

        if (_closed || !_deviceHost.TryAcquire(out var lease))
            return false;

        using (lease)
        {
            return lease.Driver.TryReadMainboardChipRegister(_chipHandle,
                                                              MainboardChipRegisterSpace.Runtime,
                                                              register,
                                                              bank,
                                                              CreateAccessFlags(),
                                                              out value,
                                                              out _);
        }
    }

    private void WriteRuntimeRegister(byte register, byte value, byte bank, MainboardChipRegisterAccessFlags flags)
    {
        if (_closed || !_deviceHost.TryAcquire(out var lease))
            return;

        using (lease)
        {
            lease.Driver.TryWriteMainboardChipRegister(_chipHandle,
                                                       MainboardChipRegisterSpace.Runtime,
                                                       register,
                                                       value,
                                                       bank,
                                                       flags,
                                                       out _);
        }
    }

    private MainboardChipRegisterAccessFlags CreateAccessFlags()
    {
        return _registration.AccessKind switch
        {
            SuperIoRuntimeKind.BankedIndexedIo => MainboardChipRegisterAccessFlags.UseBank,
            SuperIoRuntimeKind.NuvotonEsio => MainboardChipRegisterAccessFlags.UseEsioPageMutex,
            _ => MainboardChipRegisterAccessFlags.None
        };
    }
}
