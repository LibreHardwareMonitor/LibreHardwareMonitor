using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace LibreHardwareMonitor.KernelDriver;

internal sealed class RawSuperIoRegister : ISuperIoRegister
{
    private const byte NuvotonEsioPageReleased = 0xFF;
    private static readonly TimeSpan NuvotonEsioWaitTimeout = TimeSpan.FromMilliseconds(500);

    private readonly ILpcPortIo _port;
    private readonly SuperIoRuntimeRegistration _registration;

    public RawSuperIoRegister(ILpcPortIo port, SuperIoRuntimeRegistration registration)
    {
        _port = port;
        _registration = registration;
    }

    public byte ReadRegister(ushort address)
    {
        return TryReadRegister(address, out byte value) ? value : (byte)0xFF;
    }

    public bool TryReadRegister(ushort address, out byte value)
    {
        byte bank = (byte)(address >> 8);
        byte register = (byte)(address & 0xFF);

        return TryReadRegister(bank, register, out value);
    }

    public void WriteRegister(ushort address, byte value)
    {
        WriteRegister((byte)(address >> 8), (byte)(address & 0xFF), value);
    }

    public byte ReadRegister(byte bank, byte register)
    {
        return TryReadRegister(bank, register, out byte value) ? value : (byte)0xFF;
    }

    public bool TryReadRegister(byte bank, byte register, out byte value)
    {
        value = 0xFF;

        try
        {
            switch (_registration.AccessKind)
            {
                case SuperIoRuntimeKind.DirectIo:
                    value = ReadPort((ushort)(_registration.BaseAddress + register));
                    return true;

                case SuperIoRuntimeKind.NuvotonEsio:
                    value = ReadNuvotonEsioRegister(bank, register);
                    return true;

                case SuperIoRuntimeKind.BankedIndexedIo:
                    SelectBank(bank);
                    value = ReadIndexedRegister(register);
                    return IsSelectedRegisterValid(register);

                default:
                    value = ReadIndexedRegister(register);
                    return IsSelectedRegisterValid(register);
            }
        }
        catch
        {
            value = 0xFF;
            return false;
        }
    }

    public void WriteRegister(byte bank, byte register, byte value)
    {
        try
        {
            switch (_registration.AccessKind)
            {
                case SuperIoRuntimeKind.DirectIo:
                    WritePort((ushort)(_registration.BaseAddress + register), value);
                    break;

                case SuperIoRuntimeKind.NuvotonEsio:
                    WriteNuvotonEsioRegister(bank, register, value);
                    break;

                case SuperIoRuntimeKind.BankedIndexedIo:
                    SelectBank(bank);
                    WriteIndexedRegister(register, value);
                    break;

                default:
                    WriteIndexedRegister(register, value);
                    break;
            }
        }
        catch
        { }
    }

    public void Close()
    { }

    public void Dispose() => Close();

    private byte ReadIndexedRegister(byte register)
    {
        WritePort(_registration.RuntimeIndexPort, register);
        return ReadPort(_registration.RuntimeDataPort);
    }

    private void WriteIndexedRegister(byte register, byte value)
    {
        WritePort(_registration.RuntimeIndexPort, register);
        WritePort(_registration.RuntimeDataPort, value);

        if (_registration.ValidateSelectedRegister)
        {
            ReadPort(_registration.RuntimeIndexPort);
        }
    }

    private bool IsSelectedRegisterValid(byte register)
    {
        return !_registration.ValidateSelectedRegister ||
               ReadPort(_registration.RuntimeIndexPort) == register;
    }

    private void SelectBank(byte bank)
    {
        if (_registration.RuntimeBankPort != 0 &&
            _registration.RuntimeBankPort != _registration.RuntimeDataPort)
        {
            WritePort(_registration.RuntimeBankPort, bank);
            return;
        }

        if (_registration.BankSelectRegister == 0)
        {
            return;
        }

        WritePort(_registration.RuntimeIndexPort, _registration.BankSelectRegister);
        WritePort(_registration.RuntimeDataPort, bank);
    }

    private byte ReadNuvotonEsioRegister(byte page, byte index)
    {
        WaitForNuvotonEsioPageRelease();

        WritePort(_registration.RuntimeBankPort, page);

        try
        {
            WritePort(_registration.RuntimeIndexPort, index);
            return ReadPort(_registration.RuntimeDataPort);
        }
        finally
        {
            WritePort(_registration.RuntimeBankPort, NuvotonEsioPageReleased);
        }
    }

    private void WriteNuvotonEsioRegister(byte page, byte index, byte value)
    {
        WaitForNuvotonEsioPageRelease();

        WritePort(_registration.RuntimeBankPort, page);

        try
        {
            WritePort(_registration.RuntimeIndexPort, index);
            WritePort(_registration.RuntimeDataPort, value);
        }
        finally
        {
            WritePort(_registration.RuntimeBankPort, NuvotonEsioPageReleased);
        }
    }

    private void WaitForNuvotonEsioPageRelease()
    {
        Stopwatch timeout = Stopwatch.StartNew();

        while (true)
        {
            byte access = ReadPort(_registration.RuntimeBankPort);
            if (access == NuvotonEsioPageReleased || timeout.Elapsed >= NuvotonEsioWaitTimeout)
            {
                if (access != NuvotonEsioPageReleased)
                    WritePort(_registration.RuntimeBankPort, NuvotonEsioPageReleased);

                return;
            }

            Thread.Sleep(1);
        }
    }

    private byte ReadPort(ushort port)
    {
        if (!_port.TryReadPort(port, out byte value))
            throw new IOException($"Could not read Super I/O port 0x{port:X4}.");

        return value;
    }

    private void WritePort(ushort port, byte value)
    {
        if (!_port.TryWritePort(port, value))
            throw new IOException($"Could not write Super I/O port 0x{port:X4}.");
    }
}
