namespace LibreHardwareMonitor.KernelDriver;

public struct IsaBridgeMmioMapping
{
    public int Index;
    public long BaseAddress;
    public long SuperIoSize;
    public long ChipId;
}
