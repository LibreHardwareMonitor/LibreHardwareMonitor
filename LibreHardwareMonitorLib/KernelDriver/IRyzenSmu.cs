namespace LibreHardwareMonitor.KernelDriver;

public interface IRyzenSmu : IHardwareModule
{
    uint GetSmuVersion();

    long GetCodeName();

    long[] ReadPmTable(int size);

    void UpdatePmTable();

    void ResolvePmTable(out uint version, out uint tableBase);
}
