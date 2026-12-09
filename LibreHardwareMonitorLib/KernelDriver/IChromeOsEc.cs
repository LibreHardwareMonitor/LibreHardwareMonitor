namespace LibreHardwareMonitor.KernelDriver;

/// <summary>
/// Provides ChromeOS embedded-controller sensor access.
/// </summary>
public interface IChromeOsEc : IHardwareModule
{
    /// <summary>
    /// Attempts to execute a supported embedded-controller command.
    /// </summary>
    /// <param name="version">The command version.</param>
    /// <param name="command">The command identifier.</param>
    /// <param name="outsize">The number of request bytes.</param>
    /// <param name="insize">The expected number of response bytes.</param>
    /// <param name="data">The request bytes.</param>
    /// <param name="response">Receives the response on success.</param>
    /// <returns>Whether the command succeeded.</returns>
    bool TryEcCommand(int version, int command, int outsize, int insize, byte[] data, out byte[] response);

    /// <summary>
    /// Attempts to read a range of the embedded-controller memory map.
    /// </summary>
    /// <param name="offset">The memory-map offset.</param>
    /// <param name="bytes">The number of bytes to read.</param>
    /// <param name="data">Receives the bytes on success.</param>
    /// <returns>Whether the range was read.</returns>
    bool TryReadMemmap(byte offset, byte bytes, out byte[] data);
}
