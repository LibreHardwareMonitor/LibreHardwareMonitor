namespace LibreHardwareMonitor.KernelDriver;

public interface ISuperIoRegister : IHardwareModule
{
    byte ReadRegister(ushort address);

    bool TryReadRegister(ushort address, out byte value);

    void WriteRegister(ushort address, byte value);

    byte ReadRegister(byte bank, byte register);

    bool TryReadRegister(byte bank, byte register, out byte value);

    void WriteRegister(byte bank, byte register, byte value);
}
