using LibreHardwareMonitor.Hardware;

namespace LibreHardwareMonitor.KernelDriver;

public interface IAmdFamily17 : IHardwareModule
{
    bool TryReadSmn(uint offset, out uint value);

    bool ReadMsr(uint index, out uint eax, out uint edx);

    bool ReadMsr(uint index, out uint eax, out uint edx, GroupAffinity affinity);

    bool ReadMsr(uint index, out ulong value);

    bool ReadMsr(uint index, out ulong value, GroupAffinity affinity);
}
