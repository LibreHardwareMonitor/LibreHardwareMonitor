// SPDX-License-Identifier: MPL-2.0

using System;

namespace LibreHardwareMonitor.Hardware.Cpu;

/// <summary>
/// Decodes legacy AMD core clock ratios and measured reference clock samples.
/// </summary>
internal static class AmdLegacyClockDecoder
{
    /// <summary>
    /// Addresses the per-core COFVID status register.
    /// </summary>
    internal const uint CofVidStatusRegister = 0xC0010071;

    /// <summary>
    /// Addresses the Family 14h miscellaneous-control register containing the main PLL frequency ID.
    /// </summary>
    internal const ushort Family14ClockTimingControlRegister = 0x00D4;

    /// <summary>
    /// Specifies the active calibration duration in microseconds for each reference clock sample.
    /// </summary>
    internal const uint CalibrationDurationMicroseconds = 2_000;

    /// <summary>
    /// Specifies the number of reference clock samples collected at initialization.
    /// </summary>
    internal const int CalibrationSampleCount = 3;

    /// <summary>
    /// Limits the number of requests used to collect the initialization samples.
    /// </summary>
    internal const int CalibrationAttemptCount = 5;

    /// <summary>
    /// Masks the 48-bit non-halted cycle counter.
    /// </summary>
    private const ulong ClockCounterMask = (1UL << 48) - 1;

    /// <summary>
    /// Masks the FID and DID fields of the legacy COFVID register.
    /// </summary>
    private const uint CofVidFrequencyMask = 0x1FF;

    /// <summary>
    /// Defines the nominal reference clock for a half-step core multiplier.
    /// </summary>
    private const double NominalReferenceClockHz = 200_000_000;

    /// <summary>
    /// Defines the nominal reference clock for Family 12h and 14h PLL ratios.
    /// </summary>
    private const double NominalPllReferenceClockHz = 100_000_000;

    /// <summary>
    /// Bounds the plausible measured frequency relative to the documented nominal reference.
    /// </summary>
    private const double ReferenceClockToleranceFactor = 2.0;

    /// <summary>
    /// Limits the relative difference between two agreeing reference clock samples.
    /// </summary>
    private const double MaximumSampleDifferenceRatio = 0.01;

    /// <summary>
    /// Determines whether the family uses one of the supported legacy COFVID clock layouts.
    /// </summary>
    /// <param name="family">The CPU family reported by CPUID.</param>
    /// <returns>Whether the family has a supported legacy layout.</returns>
    internal static bool IsSupportedFamily(int family)
    {
        return GetNominalReferenceClockHz(family).HasValue;
    }

    /// <summary>
    /// Gets the nominal reference clock for the family's multiplier encoding.
    /// </summary>
    /// <param name="family">The CPU family reported by CPUID.</param>
    /// <returns>The nominal reference clock in hertz, or <see langword="null"/> for an unsupported family.</returns>
    internal static double? GetNominalReferenceClockHz(int family)
    {
        return family switch
        {
            0x10 or 0x11 or 0x15 or 0x16 => NominalReferenceClockHz,
            0x12 or 0x14 => NominalPllReferenceClockHz,
            _ => null
        };
    }

    /// <summary>
    /// Decodes the configured core clock ratio from a family-specific COFVID status.
    /// </summary>
    /// <param name="family">The CPU family reported by CPUID.</param>
    /// <param name="cofVidEax">The low 32 bits of the COFVID status register for the core.</param>
    /// <param name="clockTimingControl">The Family 14h main PLL register, or <see langword="null"/> if unavailable.</param>
    /// <returns>The ratio of core clock to reference clock, or <see langword="null"/> for unsupported encodings.</returns>
    internal static double? DecodeCoreMultiplier(int family, uint cofVidEax, uint? clockTimingControl)
    {
        switch (family)
        {
            case 0x10:
            case 0x15:
            case 0x16:
            {
                uint dividerId = (cofVidEax >> 6) & 7;

                // AMD BKDGs 31116, 42301 and 48751 place CurCpuFid at MSRC001_0071[5:0].
                uint frequencyId = cofVidEax & 0x3F;

                if (dividerId > 4 || (family == 0x10 && frequencyId > 0x2F))
                {
                    return null;
                }

                return 0.5 * (frequencyId + 0x10) / (1 << (int)dividerId);
            }

            case 0x11:
            {
                uint dividerId = (cofVidEax >> 6) & 7;

                if (dividerId > 3)
                {
                    return null;
                }

                // AMD BKDG 41256 defines the Family 11h FID offset as 08h.
                return 0.5 * ((cofVidEax & 0x3F) + 0x08) / (1 << (int)dividerId);
            }

            case 0x12:
            {
                uint frequencyId = (cofVidEax >> 4) & 0x1F;
                double? divisor = (cofVidEax & 0xF) switch
                {
                    0 => 1,
                    1 => 1.5,
                    2 => 2,
                    3 => 3,
                    4 => 4,
                    5 => 6,
                    6 => 8,
                    7 => 12,
                    8 => 16,
                    _ => null
                };

                return (frequencyId + 0x10) / divisor;
            }

            case 0x14:
            {
                uint integralId = (cofVidEax >> 4) & 0x1F;
                uint fractionalId = cofVidEax & 0xF;

                if (integralId > 0x19 || fractionalId > 3 || clockTimingControl is not uint pllRegister)
                {
                    return null;
                }

                // Hardware ignores the lowest fractional bit for divisors of 16 and higher.
                if (integralId >= 15)
                {
                    fractionalId &= 0b10;
                }

                return ((pllRegister & 0x1F) + 0x10) / (integralId + fractionalId * 0.25 + 1);
            }

            default:
                return null;
        }
    }

    /// <summary>
    /// Calculates the reference clock from a non-halted cycle sample and its matching COFVID ratio.
    /// </summary>
    /// <param name="family">The CPU family reported by CPUID.</param>
    /// <param name="counterDelta">The unsigned difference between the final and initial cycle counts.</param>
    /// <param name="elapsedNanoseconds">The sample duration in nanoseconds.</param>
    /// <param name="startCofVidEax">The low 32 bits of the initial COFVID status.</param>
    /// <param name="endCofVidEax">The low 32 bits of the final COFVID status.</param>
    /// <param name="clockTimingControl">The Family 14h main PLL register, or <see langword="null"/> if unavailable.</param>
    /// <returns>The measured reference clock in hertz, or <see langword="null"/> if the sample is unusable.</returns>
    internal static double? DecodeReferenceClockHz(
        int family,
        ulong counterDelta,
        ulong elapsedNanoseconds,
        uint startCofVidEax,
        uint endCofVidEax,
        uint? clockTimingControl)
    {
        if (elapsedNanoseconds == 0 || ((startCofVidEax ^ endCofVidEax) & CofVidFrequencyMask) != 0)
        {
            return null;
        }

        ulong cycles = counterDelta & ClockCounterMask;

        if (cycles == 0)
        {
            return null;
        }

        double coreClockHz = cycles * (1_000_000_000.0 / elapsedNanoseconds);

        return DecodeReferenceClockHz(family, coreClockHz, endCofVidEax, clockTimingControl);
    }

    /// <summary>
    /// Derives the reference clock from an externally measured core frequency and its COFVID ratio.
    /// </summary>
    /// <param name="family">The CPU family reported by CPUID.</param>
    /// <param name="coreClockHz">The measured active core frequency in hertz.</param>
    /// <param name="cofVidEax">The low 32 bits of the COFVID status sampled at that frequency.</param>
    /// <param name="clockTimingControl">The Family 14h main PLL register, or <see langword="null"/> if unavailable.</param>
    /// <returns>The measured reference clock in hertz, or <see langword="null"/> if the clock is implausible.</returns>
    internal static double? DecodeReferenceClockHz(int family, double coreClockHz, uint cofVidEax, uint? clockTimingControl)
    {
        double? multiplier = DecodeCoreMultiplier(family, cofVidEax, clockTimingControl);

        if (!multiplier.HasValue)
        {
            return null;
        }

        double clock = coreClockHz / multiplier.Value;
        double nominalClock = GetNominalReferenceClockHz(family).GetValueOrDefault();

        return clock >= nominalClock / ReferenceClockToleranceFactor && clock <= nominalClock * ReferenceClockToleranceFactor
            ? clock
            : (double?)null;
    }

    /// <summary>
    /// Calculates a representative reference clock only when at least two samples agree.
    /// </summary>
    /// <param name="samples">A buffer containing the successful samples, sorted in place.</param>
    /// <param name="count">The number of valid samples at the beginning of the buffer.</param>
    /// <returns>The median in hertz, or <see langword="null"/> if no samples agree.</returns>
    internal static double? GetMedianReferenceClockHz(double[] samples, int count)
    {
        if (count < 2)
        {
            return null;
        }

        Array.Sort(samples, 0, count);

        // When the entire range agrees, use the median to limit the impact of individual samples.
        if (GetRelativeDifference(samples[0], samples[count - 1]) <= MaximumSampleDifferenceRatio)
        {
            int middle = count / 2;

            return (count & 1) == 0 ? (samples[middle - 1] + samples[middle]) / 2 : samples[middle];
        }

        double bestDifference = MaximumSampleDifferenceRatio;
        double? bestClock = null;

        // Compare adjacent values in the sorted buffer to find the closest matching pair.
        for (int index = 1; index < count; ++index)
        {
            double lower = samples[index - 1];
            double upper = samples[index];
            double difference = GetRelativeDifference(lower, upper);

            if (difference <= bestDifference)
            {
                bestDifference = difference;
                bestClock = (lower + upper) / 2;
            }
        }

        return bestClock;
    }

    /// <summary>
    /// Calculates the relative separation of two sorted positive clock samples.
    /// </summary>
    /// <param name="lower">The lower reference clock in hertz.</param>
    /// <param name="upper">The higher reference clock in hertz.</param>
    /// <returns>The difference relative to the higher sample.</returns>
    private static double GetRelativeDifference(double lower, double upper)
    {
        return (upper - lower) / upper;
    }
}
