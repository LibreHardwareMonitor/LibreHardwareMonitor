using System;

namespace LibreHardwareMonitor.KernelDriver.PawnIo;

internal enum PawnIoMemoryModuleKind
{
    IntelI801,
    AmdPiix4,
    NuvotonNct679x,
    IntelSkylakeImc
}

internal sealed class PawnIoMemoryModule : IDisposable
{
    public PawnIoMemoryModule(PawnIoMemoryModuleKind kind, PawnIo device, int? piix4Port = null)
    {
        Kind = kind;
        Device = device ?? throw new ArgumentNullException(nameof(device));
        Piix4Port = piix4Port;
    }

    public PawnIoMemoryModuleKind Kind { get; }

    public int? Piix4Port { get; }

    public PawnIo Device { get; private set; }

    public void Dispose()
    {
        Device?.Close();
        Device = null;
    }
}
