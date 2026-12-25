namespace LibreHardwareMonitor.KernelDriver.PawnIo;

internal class LpcPort : ILpcPort, ILpcPortIo
{
    internal const string ModuleResourceName = $"{nameof(LibreHardwareMonitor)}.Resources.PawnIo.LpcIO.bin";

    private readonly long[] _doubleArgArray = new long[2];
    private readonly PawnIo _pawnIO = PawnIo.LoadModuleFromResource(typeof(LpcPort).Assembly, ModuleResourceName);
    private readonly long[] _singleArgArray = new long[1];
    private readonly long[] _singleResultArray = new long[1];
    private ushort _registerPort = 0x2E;
    private ushort _valuePort = 0x2F;

    public void SelectSlot(int slot)
    {
        _registerPort = slot == 0 ? (ushort)0x2E : (ushort)0x4E;
        _valuePort = (ushort)(_registerPort + 1);
        _singleArgArray[0] = slot;
        _pawnIO.Execute("ioctl_select_slot", _singleArgArray, 0);
    }

    public void FindBars()
    {
        _pawnIO.Execute("ioctl_find_bars", [], 0);
    }

    public ISuperIoRegister CreateSuperIoRegister(SuperIoRuntimeRegistration registration)
    {
        return new RawSuperIoRegister(this, registration);
    }

    public void EnterConfigurationMode(SuperIoConfigurationMode mode)
    {
        switch (mode)
        {
            case SuperIoConfigurationMode.WinbondNuvotonFintek:
                WritePort(_registerPort, 0x87);
                WritePort(_registerPort, 0x87);
                break;
            case SuperIoConfigurationMode.IteLegacy:
                WritePort(_registerPort, 0x87);
                WritePort(_registerPort, 0x01);
                WritePort(_registerPort, 0x55);
                WritePort(_registerPort, _registerPort == 0x4E ? (byte)0xAA : (byte)0x55);
                break;
            case SuperIoConfigurationMode.Smsc:
                WritePort(_registerPort, 0x55);
                break;
        }
    }

    public void ExitConfigurationMode(SuperIoConfigurationMode mode)
    {
        switch (mode)
        {
            case SuperIoConfigurationMode.IteLegacy:
                // Do not exit config mode for the secondary SuperIO.
                if (_registerPort != 0x4E)
                {
                    WritePort(_registerPort, 0x02);
                    WritePort(_valuePort, 0x02);
                }

                break;
            case SuperIoConfigurationMode.WinbondNuvotonFintek:
            case SuperIoConfigurationMode.Smsc:
                WritePort(_registerPort, 0xAA);
                break;
        }
    }

    public void SelectLogicalDevice(byte logicalDeviceNumber)
    {
        WriteByte(0x07, logicalDeviceNumber);
    }

    public void DisableNuvotonHardwareMonitorIoSpaceLock(ushort expectedChipId)
    {
        const byte chipIdRegister = 0x20;
        const byte ioSpaceLockRegister = 0x28;
        const byte ioSpaceLockBit = 0x10;

        if (expectedChipId is 0 or ushort.MaxValue || ReadWord(chipIdRegister) != expectedChipId)
            return;

        byte options = ReadByte(ioSpaceLockRegister);

        if ((options & ioSpaceLockBit) != 0)
            WriteByte(ioSpaceLockRegister, (byte)(options & ~ioSpaceLockBit));
    }

    public byte ReadPort(ushort port) => TryReadPort(port, out byte value) ? value : (byte)0;

    public bool TryReadPort(ushort port, out byte value)
    {
        _singleArgArray[0] = port;
        value = 0;

        if (_pawnIO.ExecuteHr("ioctl_pio_inb", _singleArgArray, 1, _singleResultArray, 1, out uint count) != 0 || count != 1)
            return false;

        value = (byte)_singleResultArray[0];
        return true;
    }

    public void WritePort(ushort port, byte value) => TryWritePort(port, value);

    public bool TryWritePort(ushort port, byte value)
    {
        _doubleArgArray[0] = port;
        _doubleArgArray[1] = value;
        return _pawnIO.ExecuteHr("ioctl_pio_outb", _doubleArgArray, 2, [], 0, out _) == 0;
    }

    public byte ReadByte(byte register)
    {
        _singleArgArray[0] = register;
        return (byte)_pawnIO.Execute("ioctl_superio_inb", _singleArgArray, 1)[0];
    }

    public ushort ReadWord(byte register)
    {
        _singleArgArray[0] = register;
        return (ushort)_pawnIO.Execute("ioctl_superio_inw", _singleArgArray, 1)[0];
    }

    public void WriteByte(byte register, byte value)
    {
        _doubleArgArray[0] = register;
        _doubleArgArray[1] = value;
        _pawnIO.Execute("ioctl_superio_outb", _doubleArgArray, 0);
    }

    public void Close() => _pawnIO.Close();

    public void Dispose() => Close();
}
