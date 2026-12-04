namespace LibreHardwareMonitor.KernelDriver;

public enum IsaBridgeMmioState
{
    Unknown = -999,
    Original = -1,
    Disabled = 0,
    Enabled2E = 1,
    Enabled4E = 2,
    EnabledBoth = 3
}
