using System;

namespace LibreHardwareMonitor.KernelDriver;

public interface IHardwareModule : IDisposable
{
    void Close();
}
