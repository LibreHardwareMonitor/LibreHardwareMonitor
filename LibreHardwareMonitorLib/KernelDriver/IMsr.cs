using LibreHardwareMonitor.Hardware;

namespace LibreHardwareMonitor.KernelDriver;

public interface IMsr : IHardwareModule
{
    bool ReadMsr(uint index, out uint eax, out uint edx);

    bool ReadMsr(uint index, out uint eax, out uint edx, GroupAffinity affinity);
}
