namespace LibreHardwareMonitor.KernelDriver;

public interface IGigabyteIteController : IHardwareModule
{
    bool TryAcquire(out bool enabled);

    bool TrySetEnabled(bool enabled);

    bool TryRelease();
}
