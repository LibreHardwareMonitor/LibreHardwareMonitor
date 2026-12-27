using BlackSharp.Hardware.Memory.Access;

namespace LibreHardwareMonitor.KernelDriver.PawnIo;

internal sealed class PawnIoMemoryHardware : IMemoryHardwareAccess
{
    public PawnIoMemoryHardware(IMemorySMBusTransport smBus)
    {
        SMBus = smBus;
    }

    public IMemorySMBusTransport SMBus { get; }

    public bool TryGetMemoryControllerAccess(out IMemoryControllerAccess access)
    {
        access = null;
        return false;
    }
}
