# LibreHardwareMonitor
[![GitHub license](https://img.shields.io/github/license/LibreHardwareMonitor/LibreHardwareMonitor?label=License)](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/master/LICENSE)

[![NuGet](https://img.shields.io/nuget/v/LibreHardwareMonitorLib?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/LibreHardwareMonitorLib/)
[![NuGet (Prerelases)](https://img.shields.io/nuget/vpre/LibreHardwareMonitorLib?label=NuGet-Prerelease&logo=nuget&logoColor=white)](https://www.nuget.org/packages/LibreHardwareMonitorLib/)
[![Downloads](https://img.shields.io/nuget/dt/LibreHardwareMonitorLib?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/LibreHardwareMonitorLib/)

Libre Hardware Monitor is free software that can monitor the temperature sensors, fan speeds, voltages, load and clock speeds of your computer. 

## What's included?
| Name| Build Status |
| --- | --- |
| **LibreHardwareMonitorLib** <br /> Library that allows you to use all features in your own application | [![Build status](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/actions/workflows/master.yml/badge.svg)](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/actions) |
| **LibreHardwareMonitor.Windows.Forms** <br /> Windows Forms based application that presents all data in a graphical interface | [![Build status](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/actions/workflows/master.yml/badge.svg)](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/actions) |
| **LibreHardwareMonitor.Avalonia** <br /> Avalonia based application that presents all data in a graphical interface <br/> _In development, not recommended yet_ | [![Build status](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/actions/workflows/master.yml/badge.svg)](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/actions) |

## What can it do?
You can read information from devices such as:
- Motherboards
- Intel and AMD processors
- NVIDIA, AMD and Intel graphics cards
- HDD, SSD and NVMe hard drives
- Network cards

## Where can I download it?
You can download the latest release [here](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases).

### Nightly builds
If you have a **GitHub** account, you can download nightly builds [here](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/actions).

Otherwise, you can download the *latest* nightly build
[here (Windows.Forms)](https://nightly.link/LibreHardwareMonitor/LibreHardwareMonitor/workflows/master/master/LibreHardwareMonitor.Windows.Forms.zip)
or [here (Avalonia)](https://nightly.link/LibreHardwareMonitor/LibreHardwareMonitor/workflows/master/master/LibreHardwareMonitor.Avalonia%20%28win-x64%29.zip).

## Starting a Windows Forms monitoring session

A launcher can start the web server, enable hardware categories and set the hardware update interval for one run. This PowerShell example enables CPU, memory and motherboard monitoring at a one-second interval.

```powershell
.\LibreHardwareMonitor.Windows.Forms.exe --web-server --enable-categories=cpu,memory,motherboard --update-interval=1000 --allow-web-config
```

`--web-server` listens on `127.0.0.1:8085`. Use `--web-port=<port>` to choose another port. The server uses the saved authentication settings unless you pass `--web-no-auth`. With authentication off, other processes on the same computer can also access the server.

`--web-server=on` is equivalent to `--web-server`. Use `--web-server=off` to start without an HTTP listener even when **Run** is enabled in the saved web server settings. Omitting the switch uses the saved preference. An explicit override and changes to **Run** made during that session apply only to that process. The port, no-auth and web-configuration switches require an explicitly enabled server.

Pass `--enable-categories` a comma-separated list of hardware categories. Names are case-insensitive. The supported keys are `motherboard`, `cpu`, `memory`, `gpu`, `powerMonitor`, `controller`, `storage`, `network`, `psu` and `battery`. Listed categories are enabled for this launch, and other categories use their saved preferences. Use `--enable-categories=ALL` to enable every category.

Add `--start-hidden` to start in the notification area. Unattended launchers need the usual administrator privileges and driver setup. If an instance is already serving data, a launcher can reuse its feed. Use separate application directories for simultaneous instances so each has its own settings file.

`--update-interval=<milliseconds>` selects the same hardware sampling interval as **Options → Update Interval**. Supported values are `250`, `500`, `1000`, `2000`, `5000` and `10000`. Add `--allow-web-config` to `--web-server` to read and change the interval and hardware categories over the loopback server. Both endpoints use the same credentials as `/data.json` when authentication is enabled.

```powershell
$interval = 'http://127.0.0.1:8085/api/session/update-interval'
Invoke-RestMethod $interval
Invoke-RestMethod -Method Put -Uri "${interval}?milliseconds=2000"
```

Both requests return the effective interval in milliseconds, for example `{"milliseconds":2000}`.

The category endpoint accepts the same names and `ALL` as the startup switch.

```powershell
$categories = 'http://127.0.0.1:8085/api/session/categories'
Invoke-RestMethod $categories
Invoke-RestMethod -Method Put -Uri "${categories}?names=cpu,memory,motherboard&enabled=true"
Invoke-RestMethod -Method Put -Uri "${categories}?names=storage&enabled=false"
```

Each response lists all ten category names with a Boolean indicating whether monitoring is enabled. Read `/data.json` to see which devices and sensor values are available. Repeating a PUT with the same values is safe. Hardware reads can briefly return HTTP 503 while categories change. An ordinary launch uses the saved GUI preferences again.

## How can I help improve it?
The LibreHardwareMonitor team welcomes feedback and contributions!<br/>
You can check if it works properly on your motherboard. For many manufacturers, the way of reading data differs a bit, so if you notice any inaccuracies, please send us a pull request. If you have any suggestions or improvements, don't hesitate to create an issue.

### Which .NET versions are supported?

| Target | Library | Windows.Forms | Avalonia |
| --- | --- | --- | --- |
| .NET Framework 4.7.2 | ✅ | ✅ | ❌ |
| .NET Framework 4.8.1 | ✅ | ✅ | ❌ |
| .NET Standard 2.0 | ✅ | ✅ | ❌ |
| .NET 10 | ✅ | ✅ | ✅ |
| .NET 11 | ✅ | ❌ | ❌ |

## Developer information
**Integrate the library in own application**
1. Add the [LibreHardwareMonitorLib](https://www.nuget.org/packages/LibreHardwareMonitorLib/) NuGet package to your application.
2. Use the sample code below.

**Sample code**
```c#
Computer computer = new Computer
{
    IsCpuEnabled = true,
    IsGpuEnabled = true,
    IsMemoryEnabled = true,
    IsMotherboardEnabled = true,
    IsControllerEnabled = true,
    IsNetworkEnabled = true,
    IsStorageEnabled = true,
    IsPowerMonitorEnabled = true,
};

computer.Open();
computer.Accept(new UpdateVisitor());

foreach (IHardware hardware in computer.Hardware)
{
    Console.WriteLine("Hardware: {0}", hardware.Name);
    
    foreach (IHardware subhardware in hardware.SubHardware)
    {
        Console.WriteLine("\tSubhardware: {0}", subhardware.Name);
        
        foreach (ISensor sensor in subhardware.Sensors)
            Console.WriteLine("\t\tSensor: {0}, value: {1}", sensor.Name, sensor.Value);
    }

    foreach (ISensor sensor in hardware.Sensors)
        Console.WriteLine("\tSensor: {0}, value: {1}", sensor.Name, sensor.Value);
}

computer.Close();

public class UpdateVisitor : IVisitor
{
    public void VisitComputer(IComputer computer) => computer.Traverse(this);

    public void VisitHardware(IHardware hardware)
    {
        hardware.Update();
        foreach (IHardware subHardware in hardware.SubHardware)
            subHardware.Accept(this);
    }

    public void VisitSensor(ISensor sensor) { }

    public void VisitParameter(IParameter parameter) { }
}
```

**Administrator rights**

Some sensors require administrator privileges to access the data. Restart your IDE with admin privileges,
or add an [app.manifest](https://learn.microsoft.com/en-us/windows/win32/sbscs/application-manifests) file
to your project with requestedExecutionLevel on requireAdministrator.

### Used kernel drivers

- **HAWK** comes with the fully portable [BlackSharp.Driver](https://github.com/Blacktempel/BlackSharp.Driver)
  on Windows and Linux, with optional DKMS modules on Linux.
- **PawnIO** provides hardware access on Windows through the [PawnIO driver](https://github.com/namazso/PawnIO)
  and its [modules.](https://github.com/namazso/PawnIO.Modules)
  The Windows.Forms app includes a PawnIO driver installer.

In WinForms, select the driver under **Options → Hardware Driver**.

Applications using the library can set
`HardwareDriver.Kind` to `HardwareDriverKind.Hawk` or `HardwareDriverKind.PawnIo` before calling `Computer.Open()`.
Both types are in the `LibreHardwareMonitor.KernelDriver` namespace.

Close all open computer sessions before changing the selected driver or calling `HardwareDriver.Close()`.

## Warning

> [!WARNING]
> We're **not affiliated** with `librehardwaremonitor.com`.<br>
> For your safety, please avoid using that site.

## Acknowledgements

Many thanks to all contributors listed below, and to JetBrains for providing tooling.

<a href="https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=LibreHardwareMonitor/LibreHardwareMonitor" />
</a>

## License
LibreHardwareMonitor is free and open source software licensed under MPL 2.0.
Some parts of LibreHardwareMonitor are licensed under different terms, see
[THIRD-PARTY-LICENSES](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/master/THIRD-PARTY-NOTICES.txt).
