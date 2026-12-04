using LibreHardwareMonitor.Hardware;

namespace LibreHardwareMonitor.KernelDriver;

/// <summary>
/// Provides legacy AMD clock, state and register access.
/// </summary>
public interface IAmdFamily10 : IMsr
{
    /// <summary>
    /// Measures the reference clock using a core frequency sample and its COFVID ratio.
    /// </summary>
    /// <param name="family">The CPU family reported by CPUID.</param>
    /// <param name="affinity">The affinity of the logical processor to sample.</param>
    /// <param name="clockTimingControl">The Family 14h PLL register, or <see langword="null"/> if unavailable.</param>
    /// <param name="referenceClockHz">Receives the measured reference clock in hertz on success.</param>
    /// <returns>Whether the sample yielded a usable reference clock.</returns>
    bool TryMeasureReferenceClockHz(int family, GroupAffinity affinity, uint? clockTimingControl, out double referenceClockHz);

    /// <summary>
    /// Checks whether C-state residency data can be read.
    /// </summary>
    /// <returns>Whether residency data is available.</returns>
    bool HaveCstateResidencyInfo();

    /// <summary>
    /// Attempts to read C-state residency values.
    /// </summary>
    /// <param name="values">Receives the residency values on success.</param>
    /// <returns>Whether the values were read.</returns>
    bool TryReadCstateResidency(out byte[] values);

    /// <summary>
    /// Attempts to read an AMD miscellaneous-control register.
    /// </summary>
    /// <param name="cpu">The processor index.</param>
    /// <param name="offset">The register offset.</param>
    /// <param name="value">Receives the register value on success.</param>
    /// <returns>Whether the register was read.</returns>
    bool TryReadMiscCtl(int cpu, uint offset, out uint value);

    /// <summary>
    /// Attempts to read an AMD SMN register.
    /// </summary>
    /// <param name="offset">The SMN register offset.</param>
    /// <param name="value">Receives the register value on success.</param>
    /// <returns>Whether the register was read.</returns>
    bool TryReadSmu(uint offset, out uint value);
}
