namespace LibreHardwareMonitor.KernelDriver;

public interface ILpcAcpiEc : IHardwareModule
{
    byte ReadPort(byte port);

    void WritePort(byte port, byte value);
}
