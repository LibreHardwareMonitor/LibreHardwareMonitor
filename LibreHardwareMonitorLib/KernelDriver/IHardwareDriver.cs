using System;
using BlackSharp.Hardware.Memory.Access;

namespace LibreHardwareMonitor.KernelDriver;

internal interface IHardwareDriver : IDisposable
{
    string Name { get; }

    bool TryOpen();

    IIntelMsr CreateIntelMsr();

    IAmdFamily0F CreateAmdFamily0F();

    IAmdFamily10 CreateAmdFamily10();

    IAmdFamily17 CreateAmdFamily17();

    ILpcPort CreateLpcPort();

    ILpcAcpiEc CreateLpcAcpiEc();

    IChromeOsEc CreateChromeOsEc();

    IIsaBridgeEc CreateIsaBridgeEc();

    IGigabyteIteController CreateGigabyteIteController();

    IRyzenSmu CreateRyzenSmu();

    INvidiaTemperatureAccess CreateNvidia();

    IMemoryHardwareAccess CreateMemory();
}
