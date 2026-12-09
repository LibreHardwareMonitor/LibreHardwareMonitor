using System.Diagnostics;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.Hardware.Cpu;

namespace LibreHardwareMonitor.KernelDriver.PawnIo;

public class AmdFamily10 : IAmdFamily10
{
    private readonly PawnIo _pawnIo = PawnIo.LoadModuleFromResource(typeof(AmdFamily0F).Assembly, $"{nameof(LibreHardwareMonitor)}.Resources.PawnIo.AMDFamily10.bin");

    /// <inheritdoc />
    public bool TryMeasureReferenceClockHz(int family, GroupAffinity affinity, uint? clockTimingControl, out double referenceClockHz)
    {
        referenceClockHz = 0;

        if (affinity == GroupAffinity.Undefined || affinity.Mask == 0)
        {
            return false;
        }

        GroupAffinity previousAffinity = ThreadAffinity.Set(affinity);

        try
        {
            long[] result = _pawnIo.Execute("ioctl_measure_tsc_multiplier", [], 2);

            if (result.Length < 2 || result[0] <= 0)
            {
                return false;
            }

            double coreFrequencyHz = result[0] * (double)Stopwatch.Frequency;
            uint cofVid = unchecked((uint)result[1]);

            if (AmdLegacyClockDecoder.DecodeReferenceClockHz(family, coreFrequencyHz, cofVid, clockTimingControl) is not double measuredClockHz)
            {
                return false;
            }

            referenceClockHz = measuredClockHz;

            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            ThreadAffinity.Set(previousAffinity);
        }
    }

    public bool HaveCstateResidencyInfo()
    {
        return TryReadCstateResidency(out _);
    }

    public bool TryReadCstateResidency(out byte[] values)
    {
        values = [];

        try
        {
            long[] result = _pawnIo.Execute("ioctl_read_cstate_residency", [], 2);
            values = [(byte)result[0], (byte)result[1]];

            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool TryReadMiscCtl(int cpu, uint offset, out uint value)
    {
        value = 0;

        try
        {
            long[] result = _pawnIo.Execute("ioctl_read_miscctl", [cpu, offset], 1);
            value = (uint)result[0];

            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool TryReadSmu(uint offset, out uint value)
    {
        value = 0;

        try
        {
            long[] result = _pawnIo.Execute("ioctl_read_smu", [offset], 1);
            value = (uint)result[0];

            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool ReadMsr(uint index, out uint eax, out uint edx)
    {
        long[] inArray = new long[1];
        inArray[0] = index;
        eax = 0;
        edx = 0;
        try
        {
            long[] outArray = _pawnIo.Execute("ioctl_read_msr", inArray, 1);
            eax = (uint)outArray[0];
            edx = (uint)(outArray[0] >> 32);
        }
        catch
        {
            return false;
        }

        return true;
    }

    public bool ReadMsr(uint index, out uint eax, out uint edx, GroupAffinity affinity)
    {
        GroupAffinity previousAffinity = ThreadAffinity.Set(affinity);
        bool result = ReadMsr(index, out eax, out edx);
        ThreadAffinity.Set(previousAffinity);
        return result;
    }

    public void Close() => _pawnIo.Close();

    public void Dispose() => Close();
}
