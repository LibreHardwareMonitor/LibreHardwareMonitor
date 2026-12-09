// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Structures;
using LibreHardwareMonitor.Hardware;

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal sealed class RyzenSmu : IRyzenSmu
{
    private readonly DeviceHost _deviceHost;
    private CPUAmdPmtReadPacket _packet;
    private byte[] _table;

    public RyzenSmu(DeviceHost deviceHost)
    {
        _deviceHost = deviceHost;
    }

    public uint GetSmuVersion()
    {
        EnsureTable();
        return _packet.TableVersion;
    }

    public long GetCodeName()
    {
        EnsureTable();

        RyzenSmuCpuCodeName codeName = ResolveCodeName(_packet.TableVersion);
        if (codeName == RyzenSmuCpuCodeName.Undefined && TryGetCpuFamilyModel(out uint family, out uint model))
        {
            codeName = ResolveCodeName(family, model);
        }

        return (long)codeName;
    }

    public long[] ReadPmTable(int size)
    {
        EnsureTable();
        if (size <= 0 || _table.Length == 0)
        {
            return [];
        }

        long[] result = new long[size];
        Buffer.BlockCopy(_table, 0, result, 0, Math.Min(_table.Length, size * sizeof(long)));
        return result;
    }

    public void UpdatePmTable()
    {
        ReadTable();
    }

    public void ResolvePmTable(out uint version, out uint tableBase)
    {
        EnsureTable();
        version = _packet.TableVersion;
        tableBase = (uint)_packet.PhysicalAddress;
    }

    public void Close()
    { }

    public void Dispose() => Close();

    private void EnsureTable()
    {
        if (_table == null)
        {
            ReadTable();
        }
    }

    private void ReadTable()
    {
        _table = [];
        _packet = default;

        if (!_deviceHost.TryGet(out DriverDevice driver))
        {
            return;
        }

        if (!TryGetCpuFamilyModel(out uint family, out uint model))
        {
            return;
        }

        if (!TryGetPmtMessageProfile(family, model, out PmtMessageProfile profile))
        {
            return;
        }

        if (!Mutexes.WaitPciBus(5000))
        {
            return;
        }

        try
        {
            if (!driver.TryGetAmdPMTConfiguration(0, out CPUAmdPmtConfigurationPacket configuration, out _))
            {
                return;
            }

            var packet = CPUAmdPmtReadPacket.Create(configuration.Bus,
                                                    configuration.Device,
                                                    configuration.Function,
                                                    configuration.MessageRegister,
                                                    configuration.ResponseRegister,
                                                    configuration.ArgumentRegisters,
                                                    profile.EnableMessage,
                                                    profile.VersionMessage,
                                                    profile.TransferMessage,
                                                    profile.TransferArgument,
                                                    profile.SetMessage,
                                                    profile.SetArgument,
                                                    profile.AddressMessage,
                                                    profile.AddressArgument);

            if (driver.TryReadAmdPMT(ref packet, out byte[] table, out _) && table.Length > 0)
            {
                _table = table;
                _packet = packet;
            }
        }
        finally
        {
            Mutexes.ReleasePciBus();
        }
    }

    private bool TryGetCpuFamilyModel(out uint family, out uint model)
    {
        family = 0;
        model = 0;

        if (!_deviceHost.TryGet(out DriverDevice driver) ||
            !driver.TryExecuteCPUID(ProcessorTarget.Default, 1, 0, out CPUCpuidPacket packet, out _))
        {
            return false;
        }

        uint signature = packet.Eax;
        uint baseFamily = (signature >> 8) & 0xF;
        uint baseModel = (signature >> 4) & 0xF;

        family = baseFamily == 0xF ? baseFamily + ((signature >> 20) & 0xFF) : baseFamily;
        model = baseFamily is 0x6 or 0xF ? baseModel | (((signature >> 16) & 0xF) << 4) : baseModel;
        return true;
    }

    private static RyzenSmuCpuCodeName ResolveCodeName(uint pmTableVersion)
    {
        return pmTableVersion switch
        {
            0x001E0004 => RyzenSmuCpuCodeName.RavenRidge,
            0x00240802 or 0x00240803 or 0x00240902 or 0x00240903 => RyzenSmuCpuCodeName.Matisse,
            0x002D0803 or 0x002D0903 or 0x00380804 or 0x00380805 or 0x00380904 or 0x00380905 => RyzenSmuCpuCodeName.Vermeer,
            0x00370000 or 0x00370001 or 0x00370002 or 0x00370003 or 0x00370004 or 0x00370005 => RyzenSmuCpuCodeName.Renoir,
            0x00400005 => RyzenSmuCpuCodeName.Cezanne,
            0x00540004 or 0x00540104 => RyzenSmuCpuCodeName.Raphael,
            _ => RyzenSmuCpuCodeName.Undefined
        };
    }

    private static RyzenSmuCpuCodeName ResolveCodeName(uint family, uint model)
    {
        uint familyModel = (family << 8) | model;
        return familyModel switch
        {
            0x1710 or 0x1711 or 0x1718 => RyzenSmuCpuCodeName.RavenRidge,
            0x1720 => RyzenSmuCpuCodeName.Picasso,
            0x1760 or 0x1768 or 0x1790 => RyzenSmuCpuCodeName.Renoir,
            0x1771 => RyzenSmuCpuCodeName.Matisse,
            0x1921 => RyzenSmuCpuCodeName.Vermeer,
            0x1950 or 0x1951 => RyzenSmuCpuCodeName.Cezanne,
            0x1960 or 0x1961 => RyzenSmuCpuCodeName.Raphael,
            0x1970 or 0x1974 or 0x1975 => RyzenSmuCpuCodeName.Phoenix,
            0x1978 => RyzenSmuCpuCodeName.Phoenix2,
            0x1A44 => RyzenSmuCpuCodeName.GraniteRidge,
            _ => RyzenSmuCpuCodeName.Undefined
        };
    }

    private static bool TryGetPmtMessageProfile(uint family, uint model, out PmtMessageProfile profile)
    {
        uint familyModel = (family << 8) | model;
        switch (familyModel)
        {
            case 0x1700:
            case 0x1701:
            case 0x1708:
                profile = new PmtMessageProfile(14, 13, 10, 0, 11, 0, 12, 0);
                return true;
            case 0x1710:
            case 0x1711:
            case 0x1718:
            case 0x1720:
                profile = new PmtMessageProfile(0, 12, 61, 3, 10, 3, 11, 3);
                return true;
            case 0x1730:
            case 0x1731:
            case 0x1770:
            case 0x1771:
            case 0x1900:
            case 0x1901:
            case 0x1908:
            case 0x1909:
            case 0x1920:
            case 0x1921:
                profile = new PmtMessageProfile(0, 8, 5, 0, 0, 0, 6, 0);
                return true;
            case 0x1760:
            case 0x1768:
            case 0x1790:
                profile = new PmtMessageProfile(0, 6, 101, 3, 0, 0, 102, 0);
                return true;
            case 0x17A0:
            case 0x1940:
            case 0x1941:
            case 0x1944:
            case 0x1950:
            case 0x1951:
            case 0x1958:
            case 0x1970:
            case 0x1974:
            case 0x1975:
            case 0x1978:
            case 0x1A20:
            case 0x1A21:
            case 0x1A24:
                profile = new PmtMessageProfile(0, 6, 101, 0, 0, 0, 102, 0);
                return true;
            case 0x1910:
            case 0x1911:
            case 0x1918:
            case 0x1919:
            case 0x1960:
            case 0x1961:
            case 0x19A0:
            case 0x19A1:
            case 0x1A40:
            case 0x1A41:
            case 0x1A44:
                profile = new PmtMessageProfile(0, 5, 3, 0, 0, 0, 4, 0);
                return true;
            default:
                profile = default;
                return false;
        }
    }
}
