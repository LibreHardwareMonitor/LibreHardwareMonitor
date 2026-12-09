using System;

namespace LibreHardwareMonitor.KernelDriver.PawnIo;

public class LpcCrOSEc : IChromeOsEc
{
    private readonly PawnIo _pawnIO = PawnIo.LoadModuleFromResource(typeof(LpcCrOSEc).Assembly, $"{nameof(LibreHardwareMonitor)}.Resources.PawnIo.LpcCrOSEC.bin");

    public bool TryEcCommand(int version, int command, int outsize, int insize, byte[] data, out byte[] response)
    {
        response = [];

        long[] inArray = new long[38];
        inArray[0] = version;
        inArray[1] = command;
        inArray[2] = outsize;
        inArray[3] = insize;

        // Start packing data into inArray at the 4th long (8 bytes)
        Buffer.BlockCopy(data, 0, inArray, 4 * 8, data.Length);

        try
        {
            long[] outArray = _pawnIO.Execute("ioctl_ec_command", inArray, 1 + (int)Math.Ceiling(insize / 8.0));
            if (outArray[0] < 0)
            {
                return false;
            }

            response = new byte[insize];
            Buffer.BlockCopy(outArray, 8, response, 0, insize);

            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool TryReadMemmap(byte offset, byte bytes, out byte[] data)
    {
        data = [];

        try
        {
            long[] inArray = [offset, bytes];
            long[] outArray = _pawnIO.Execute("ioctl_ec_readmem", inArray, (int)Math.Ceiling(bytes / 8.0));

            data = new byte[bytes];
            Buffer.BlockCopy(outArray, 0, data, 0, bytes);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public void Close() => _pawnIO.Close();

    public void Dispose() => Close();
}
