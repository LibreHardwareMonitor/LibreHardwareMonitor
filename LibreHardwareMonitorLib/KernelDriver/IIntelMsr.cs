namespace LibreHardwareMonitor.KernelDriver;

public interface IIntelMsr : IMsr
{
    bool ReadMsr(uint index, out ulong value);
}
