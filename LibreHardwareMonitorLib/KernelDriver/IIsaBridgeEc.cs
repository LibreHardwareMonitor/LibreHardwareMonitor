namespace LibreHardwareMonitor.KernelDriver;

public interface IIsaBridgeEc : IHardwareModule
{
    bool FindSuperIoMMIO(out IsaBridgeMmioMapping firstMmio, out IsaBridgeMmioMapping secondMmio);

    bool ReadMmio(long superIoIndex, long offset, long size, out byte value);

    bool WriteMmio(long superIoIndex, long offset, long size, byte value);

    bool Map();

    bool Unmap();

    bool GetOriginalState(out IsaBridgeMmioState state);

    bool TryGetCurrentState(out IsaBridgeMmioState state);

    bool TrySetState(IsaBridgeMmioState state);
}
