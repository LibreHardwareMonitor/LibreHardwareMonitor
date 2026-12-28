namespace LibreHardwareMonitor.KernelDriver;

public interface INvidia : IHardwareModule
{
    int ThermalChannelCount { get; }

    int MemoryTemperatureSensorCount { get; }

    bool IsAvailable { get; }

    bool TryReadThermalChannels(uint bus, uint device, uint function, float?[] temperatures);

    bool TryReadMemoryTemperatures(uint bus, uint device, uint function, float?[] temperatures);
}

internal interface INvidiaTemperatureAccess : INvidia
{
    NvidiaReadStatus ReadThermalChannels(uint bus, uint device, uint function, float?[] temperatures);

    NvidiaReadStatus ReadMemoryTemperatures(uint bus, uint device, uint function, float?[] temperatures);
}

internal enum NvidiaReadStatus
{
    Unavailable,
    Success,
    Busy
}
