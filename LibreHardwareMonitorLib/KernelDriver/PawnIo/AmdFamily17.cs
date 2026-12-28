using LibreHardwareMonitor.Hardware;

namespace LibreHardwareMonitor.KernelDriver.PawnIo;

public class AmdFamily17 : IAmdFamily17
{
    private readonly PawnIo _pawnIo = PawnIo.LoadModuleFromResource(typeof(AmdFamily0F).Assembly, $"{nameof(LibreHardwareMonitor)}.Resources.PawnIo.AMDFamily17.bin");

    public bool TryReadSmn(uint offset, out uint value)
    {
        value = 0;

        try
        {
            long[] result = _pawnIo.Execute("ioctl_read_smn", [offset], 1);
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

    public bool ReadMsr(uint index, out ulong eaxedx)
    {
        long[] inArray = new long[1];
        inArray[0] = index;
        eaxedx = 0;
        try
        {
            long[] outArray = _pawnIo.Execute("ioctl_read_msr", inArray, 1);
            eaxedx = (ulong)outArray[0];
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

    public bool ReadMsr(uint index, out ulong eaxedx, GroupAffinity affinity)
    {
        GroupAffinity previousAffinity = ThreadAffinity.Set(affinity);
        bool result = ReadMsr(index, out eaxedx);
        ThreadAffinity.Set(previousAffinity);
        return result;
    }

    public void Close() => _pawnIo.Close();

    public void Dispose() => Close();
}
