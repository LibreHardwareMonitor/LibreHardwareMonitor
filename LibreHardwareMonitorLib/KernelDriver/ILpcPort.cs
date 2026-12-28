namespace LibreHardwareMonitor.KernelDriver;

public interface ILpcPort : IHardwareModule
{
    void SelectSlot(int slot);

    void FindBars();

    ISuperIoRegister CreateSuperIoRegister(SuperIoRuntimeRegistration registration);

    void EnterConfigurationMode(SuperIoConfigurationMode mode);

    void ExitConfigurationMode(SuperIoConfigurationMode mode);

    void SelectLogicalDevice(byte logicalDeviceNumber);

    void DisableNuvotonHardwareMonitorIoSpaceLock(ushort expectedChipId);

    byte ReadPort(ushort port);

    void WritePort(ushort port, byte value);

    byte ReadByte(byte register);

    ushort ReadWord(byte register);

    void WriteByte(byte register, byte value);
}

internal interface ILpcPortIo
{
    bool TryReadPort(ushort port, out byte value);
    bool TryWritePort(ushort port, byte value);
}

internal interface INct6701DHardwareMonitorActivation
{
    bool TryEnableNct6701DHardwareMonitor(ushort expectedChipId);
}
