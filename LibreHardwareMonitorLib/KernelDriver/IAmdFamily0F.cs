namespace LibreHardwareMonitor.KernelDriver;

/// <summary>
/// Provides AMD Family 0Fh-specific temperature access.
/// </summary>
public interface IAmdFamily0F : IMsr
{
    /// <summary>
    /// Attempts to read a core's thermtrip register.
    /// </summary>
    /// <param name="cpuIndex">The processor index.</param>
    /// <param name="coreIndex">The core index.</param>
    /// <param name="value">Receives the register value on success.</param>
    /// <returns>Whether the register was read.</returns>
    bool TryGetThermtrip(int cpuIndex, uint coreIndex, out uint value);
}
