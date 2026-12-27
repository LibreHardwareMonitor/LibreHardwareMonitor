using System;
using System.Collections.Generic;
using System.Reflection;
using BlackSharp.Driver.Synchronization;

namespace LibreHardwareMonitor.KernelDriver.PawnIo;

/// <summary>
/// Owns the PawnIO SMBus modules. Loading and unloading deliberately stays in the caller layer;
/// BlackSharp.Hardware.Memory only receives the resulting transport capability.
/// </summary>
internal sealed class PawnIoMemoryModuleSet : IDisposable
{
    private readonly List<PawnIoMemoryModule> _modules = new();

    public PawnIoMemoryModuleSet()
    {
        var assembly = typeof(PawnIoMemoryModuleSet).Assembly;

        TryLoad(assembly, PawnIoMemoryModuleKind.IntelI801, "SmbusI801.bin");
        TryLoad(assembly, PawnIoMemoryModuleKind.AmdPiix4, "SmbusPIIX4.bin", 0);
        TryLoad(assembly, PawnIoMemoryModuleKind.AmdPiix4, "SmbusPIIX4.bin", 1);
        TryLoad(assembly, PawnIoMemoryModuleKind.NuvotonNct679x, "SmbusNCT6793.bin");
        TryLoad(assembly, PawnIoMemoryModuleKind.IntelSkylakeImc, "SmbusIntelSkylakeIMC.bin");
    }

    public IReadOnlyList<PawnIoMemoryModule> Modules => _modules;

    public void Dispose()
    {
        foreach (PawnIoMemoryModule module in _modules)
        {
            module.Dispose();
        }

        _modules.Clear();
    }

    private void TryLoad(Assembly assembly, PawnIoMemoryModuleKind kind, string fileName, int? piix4Port = null)
    {
        PawnIo device = null;
        try
        {
            device = PawnIo.LoadModuleFromResource(
                assembly,
                $"{nameof(LibreHardwareMonitor)}.Resources.PawnIo.{fileName}");

            if (!device.IsLoaded)
                return;

            if (piix4Port is int port && !TrySelectPiix4Port(device, port))
            {
                if (port != 0)
                    return;

                // The module already opens on its primary I/O base.
                piix4Port = null;
            }

            _modules.Add(new PawnIoMemoryModule(kind, device, piix4Port));
            device = null;
        }
        catch
        {
            // A module that does not match the current chipset is an unavailable capability,
            // not a failure of the remaining memory stack.
        }
        finally
        {
            device?.Close();
        }
    }

    private static bool TrySelectPiix4Port(PawnIo device, int port)
    {
        try
        {
            // Each module holds its selected I/O base. Serialize selection with other SMBus traffic.
            using IDisposable guard = DriverHardwareAccessMutexes.AcquireSMBusAccess();

            return device.ExecuteHr("ioctl_piix4_port_sel", [(long)port], 1, new long[1], 1, out uint returnSize) == 0 &&
                   returnSize == 1;
        }
        catch
        {
            return false;
        }
    }
}
