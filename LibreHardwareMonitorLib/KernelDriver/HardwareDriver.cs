using System;
using LibreHardwareMonitor.Hardware;

namespace LibreHardwareMonitor.KernelDriver;

public static class HardwareDriver
{
    private static readonly object _syncRoot = new();
    private static IHardwareDriver _instance;
    private static int _computerSessions;
    private static Computer _switchingComputer;
    private static HardwareDriverKind _kind;

    /// <summary>
    /// Gets or sets the driver selected for computer sessions.
    /// </summary>
    /// <exception cref="InvalidOperationException">The selection changes during an open computer session.</exception>
    public static HardwareDriverKind Kind
    {
        get
        {
            lock (_syncRoot)
            {
                return _kind;
            }
        }
        set
        {
            lock (_syncRoot)
            {
                if (value == _kind)
                    return;

                ThrowIfAnyComputerSession(null);
                SetKind(value);
            }
        }
    }

    internal static IHardwareDriver Instance
    {
        get
        {
            lock (_syncRoot)
            {
                return _instance ??= CreateDriver(Kind);
            }
        }
    }

    internal static Hawk.DeviceHost GetStorageDeviceHost()
    {
        lock (_syncRoot)
        {
            return !Software.OperatingSystem.IsUnix && Instance is Hawk.HardwareDriver hawk
                ? hawk.StorageDeviceHost
                : null;
        }
    }

    internal static void BeginComputerDriverSwitch(Computer computer)
    {
        lock (_syncRoot)
        {
            if (_switchingComputer != null || _computerSessions != 1)
                throw new InvalidOperationException("Close other computer sessions before switching the hardware driver.");

            _switchingComputer = computer;
        }
    }

    internal static bool IsCurrentDriverAvailable()
    {
        lock (_syncRoot)
            return _instance?.TryOpen() == true;
    }

    internal static void ResetFailedOpen()
    {
        lock (_syncRoot)
        {
            if (_instance is Hawk.HardwareDriver hawk)
                hawk.ResetFailedOpen();
        }
    }

    internal static void SetComputerDriverKind(Computer computer, HardwareDriverKind kind)
    {
        lock (_syncRoot)
        {
            ThrowIfAnyComputerSession(computer);
            SetKind(kind);
        }
    }

    internal static void EndComputerDriverSwitch()
    {
        lock (_syncRoot)
        {
            _switchingComputer = null;
        }
    }

    internal static void OpenComputerSession(Computer computer)
    {
        lock (_syncRoot)
        {
            if (_switchingComputer != null && _switchingComputer != computer)
                throw new InvalidOperationException("A computer session is switching the hardware driver.");

            if (_computerSessions == 0)
            {
                try
                {
                    if (Software.OperatingSystem.IsWindows8OrGreater)
                        Mutexes.Open();

                    OpCode.Open();
                }
                catch
                {
                    CloseComputerResources();
                    throw;
                }
            }

            ++_computerSessions;
        }
    }

    internal static void CloseComputerSession()
    {
        lock (_syncRoot)
        {
            if (--_computerSessions == 0)
                CloseComputerResources();
        }
    }

    /// <summary>
    /// Releases the selected driver after all computer sessions have closed.
    /// </summary>
    /// <exception cref="InvalidOperationException">A computer session is still open.</exception>
    public static void Close()
    {
        lock (_syncRoot)
        {
            ThrowIfAnyComputerSession(null);
            DisposeDriver();
        }
    }

    private static void ThrowIfAnyComputerSession(Computer computer)
    {
        if (_computerSessions != 0 || (_switchingComputer != null && _switchingComputer != computer))
            throw new InvalidOperationException("Close all computer sessions before changing or closing the hardware driver.");
    }

    private static void SetKind(HardwareDriverKind kind)
    {
        if (_kind == kind)
            return;

        DisposeDriver();
        _kind = kind;
    }

    private static void CloseComputerResources()
    {
        try
        {
            DisposeDriver();
        }
        finally
        {
            try
            {
                OpCode.Close();
            }
            finally
            {
                Mutexes.Close();
            }
        }
    }

    private static void DisposeDriver()
    {
        IHardwareDriver driver = _instance;
        _instance = null;

        driver?.Dispose();
    }

    private static IHardwareDriver CreateDriver(HardwareDriverKind driverKind)
    {
        return driverKind switch
        {
            HardwareDriverKind.PawnIo => new PawnIo.HardwareDriver(),
            _ => new Hawk.HardwareDriver()
        };
    }
}
