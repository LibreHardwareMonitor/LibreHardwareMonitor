// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// Partial Copyright (C) Michael Möller <mmoeller@openhardwaremonitor.org> and Contributors.
// All Rights Reserved.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using LibreHardwareMonitor.Hardware.Battery;
using LibreHardwareMonitor.Hardware.Controller.AeroCool;
using LibreHardwareMonitor.Hardware.Controller.AquaComputer;
using LibreHardwareMonitor.Hardware.Controller.Arctic;
using LibreHardwareMonitor.Hardware.Controller.Heatmaster;
using LibreHardwareMonitor.Hardware.Controller.MSI;
using LibreHardwareMonitor.Hardware.Controller.Nzxt;
using LibreHardwareMonitor.Hardware.Controller.Razer;
using LibreHardwareMonitor.Hardware.Controller.TBalancer;
using LibreHardwareMonitor.Hardware.Cpu;
using LibreHardwareMonitor.Hardware.Gpu;
using LibreHardwareMonitor.Hardware.Memory;
using LibreHardwareMonitor.Hardware.Motherboard;
using LibreHardwareMonitor.Hardware.Network;
using LibreHardwareMonitor.Hardware.PowerMonitor;
using LibreHardwareMonitor.Hardware.PresentMon;
using LibreHardwareMonitor.Hardware.Psu.Corsair;
using LibreHardwareMonitor.Hardware.Psu.Msi;
using LibreHardwareMonitor.Hardware.Storage;
using LibreHardwareMonitor.KernelDriver;

namespace LibreHardwareMonitor.Hardware;

/// <summary>
/// Stores all hardware groups and decides which devices should be enabled and updated.
/// </summary>
public class Computer : IComputer
{
    private readonly List<IGroup> _groups = new();
    private readonly object _lock = new();
    private readonly ISettings _settings;
    private readonly HardwareCategory[] _categories;
    private readonly HardwareCategory _battery = new(HardwareCategoryKind.Battery);
    private readonly HardwareCategory _controller = new(HardwareCategoryKind.Controller);
    private readonly HardwareCategory _cpu = new(HardwareCategoryKind.Cpu);
    private readonly HardwareCategory _gpu = new(HardwareCategoryKind.Gpu);
    private readonly HardwareCategory _memory = new(HardwareCategoryKind.Memory);
    private readonly HardwareCategory _motherboard = new(HardwareCategoryKind.Motherboard);
    private readonly HardwareCategory _network = new(HardwareCategoryKind.Network);
    private readonly HardwareCategory _powerMonitor = new(HardwareCategoryKind.PowerMonitor);
    private readonly HardwareCategory _presentMon = new(HardwareCategoryKind.PresentMon);
    private readonly HardwareCategory _psu = new(HardwareCategoryKind.Psu);
    private readonly HardwareCategory _storage = new(HardwareCategoryKind.Storage);

    private bool _groupOperationInProgress;
    private bool _open;
    private SMBios _smbios;

    /// <summary>
    /// Creates a new <see cref="IComputer" /> instance with basic initial <see cref="Settings" />.
    /// </summary>
    public Computer()
        : this(null)
    { }

    /// <summary>
    /// Creates a new <see cref="IComputer" /> instance with additional <see cref="ISettings" />.
    /// </summary>
    /// <param name="settings">Computer settings that will be transferred to each <see cref="IHardware" />.</param>
    public Computer(ISettings settings)
    {
        _settings = settings ?? new Settings();
        _categories = [_motherboard, _cpu, _memory, _gpu, _powerMonitor, _controller, _storage, _network, _psu, _battery, _presentMon];
    }

    /// <inheritdoc />
    public event HardwareEventHandler HardwareAdded;

    /// <inheritdoc />
    public event HardwareEventHandler HardwareRemoved;

    /// <inheritdoc />
    public IList<IHardware> Hardware
    {
        get
        {
            lock (_lock)
            {
                List<IHardware> list = new();

                foreach (IGroup group in _groups)
                    list.AddRange(group.Hardware);

                return list;
            }
        }
    }

    /// <summary>
    /// Gets or sets the process to monitor with PresentMon. Zero follows the foreground window.
    /// PresentMon monitoring must be enabled separately through <see cref="IsPresentMonEnabled"/>.
    /// </summary>
    public uint PresentMonProcessId { get; set; }

    /// <summary>
    /// Enables FPS sensors using the installed PresentMon service on Windows x64.
    /// The service is contacted only when this option is enabled.
    /// </summary>
    public bool IsPresentMonEnabled
    {
        get => _presentMon.Enabled;
        set => SetGroupEnabled(_presentMon, value);
    }

    /// <inheritdoc />
    public bool IsBatteryEnabled
    {
        get => _battery.Enabled;
        set => SetGroupEnabled(_battery, value);
    }

    /// <inheritdoc />
    public bool IsControllerEnabled
    {
        get => _controller.Enabled;
        set => SetGroupEnabled(_controller, value);
    }

    /// <inheritdoc />
    public bool IsCpuEnabled
    {
        get => _cpu.Enabled;
        set => SetGroupEnabled(_cpu, value);
    }

    /// <inheritdoc />
    public bool IsGpuEnabled
    {
        get => _gpu.Enabled;
        set => SetGroupEnabled(_gpu, value);
    }

    /// <inheritdoc />
    public bool IsPowerMonitorEnabled
    {
        get => _powerMonitor.Enabled;
        set => SetGroupEnabled(_powerMonitor, value);
    }

    /// <inheritdoc />
    public bool IsMemoryEnabled
    {
        get => _memory.Enabled;
        set => SetGroupEnabled(_memory, value);
    }

    /// <inheritdoc />
    public bool IsMotherboardEnabled
    {
        get => _motherboard.Enabled;
        set => SetGroupEnabled(_motherboard, value);
    }

    /// <inheritdoc />
    public bool IsNetworkEnabled
    {
        get => _network.Enabled;
        set => SetGroupEnabled(_network, value);
    }

    /// <inheritdoc />
    public bool IsPsuEnabled
    {
        get => _psu.Enabled;
        set => SetGroupEnabled(_psu, value);
    }

    /// <inheritdoc />
    public bool IsStorageEnabled
    {
        get => _storage.Enabled;
        set => SetGroupEnabled(_storage, value);
    }

    /// <summary>
    /// Contains computer information table read in accordance with <see href="https://www.dmtf.org/standards/smbios">System Management BIOS (SMBIOS) Reference Specification</see>.
    /// </summary>
    public SMBios SMBios
    {
        get
        {
            lock (_lock)
            {
                if (!_open)
                    throw new InvalidOperationException("SMBIOS cannot be accessed before opening.");

                return _smbios;
            }
        }
    }

    //// <inheritdoc />
    public string GetReport()
    {
        lock (_lock)
        {
            using StringWriter w = new(CultureInfo.InvariantCulture);

            w.WriteLine();
            w.WriteLine(nameof(LibreHardwareMonitor) + " Report");
            w.WriteLine();

            Version version = typeof(Computer).Assembly.GetName().Version;

            NewSection(w);
            w.Write("Version: ");
            w.WriteLine(version.ToString());
            w.WriteLine();

            NewSection(w);
            w.Write("Common Language Runtime: ");
            w.WriteLine(Environment.Version.ToString());
            w.Write("Operating System: ");
            w.WriteLine(Environment.OSVersion.ToString());
            w.Write("Process Type: ");
            w.WriteLine(IntPtr.Size == 4 ? "32-Bit" : "64-Bit");
            w.WriteLine();

            NewSection(w);
            w.WriteLine("Sensors");
            w.WriteLine();

            foreach (IGroup group in _groups)
            {
                foreach (IHardware hardware in group.Hardware)
                    ReportHardwareSensorTree(hardware, w, string.Empty);
            }

            w.WriteLine();

            NewSection(w);
            w.WriteLine("Parameters");
            w.WriteLine();

            foreach (IGroup group in _groups)
            {
                foreach (IHardware hardware in group.Hardware)
                    ReportHardwareParameterTree(hardware, w, string.Empty);
            }

            w.WriteLine();

            foreach (IGroup group in _groups)
            {
                string report = group.GetReport();
                if (!string.IsNullOrEmpty(report))
                {
                    NewSection(w);
                    w.Write(report);
                }

                foreach (IHardware hardware in group.Hardware)
                    ReportHardware(hardware, w);
            }

            return w.ToString();
        }
    }

    /// <summary>
    /// Triggers the <see cref="IVisitor.VisitComputer" /> method for the given observer.
    /// </summary>
    /// <param name="visitor">Observer who call to devices.</param>
    public void Accept(IVisitor visitor)
    {
        if (visitor == null)
            throw new ArgumentNullException(nameof(visitor));

        visitor.VisitComputer(this);
    }

    /// <summary>
    /// Triggers the <see cref="IElement.Accept" /> method with the given visitor for each device in each group.
    /// </summary>
    /// <param name="visitor">Observer who call to devices.</param>
    public void Traverse(IVisitor visitor)
    {
        lock (_lock)
        {
            bool operationInProgress = _groupOperationInProgress;
            _groupOperationInProgress = true;

            try
            {
                for (int i = 0; i < _groups.Count; i++)
                {
                    IReadOnlyList<IHardware> hardware = _groups[i].Hardware;

                    for (int j = 0; j < hardware.Count; j++)
                        hardware[j].Accept(visitor);
                }

                if (!operationInProgress && _open)
                    SynchronizeGroups();
            }
            finally
            {
                _groupOperationInProgress = operationInProgress;
            }
        }
    }

    private void HardwareAddedEvent(IHardware hardware)
    {
        HardwareAdded?.Invoke(hardware);
    }

    private void HardwareRemovedEvent(IHardware hardware)
    {
        HardwareRemoved?.Invoke(hardware);
    }

    private void Add(IGroup group)
    {
        if (group == null)
            return;

        lock (_lock)
        {
            if (_groups.Contains(group))
                return;

            _groups.Add(group);

            if (group is IHardwareChanged hardwareChanged)
            {
                hardwareChanged.HardwareAdded += HardwareAddedEvent;
                hardwareChanged.HardwareRemoved += HardwareRemovedEvent;
            }
        }

        if (HardwareAdded != null)
        {
            foreach (IHardware hardware in group.Hardware)
                HardwareAdded(hardware);
        }
    }

    private void Remove(IGroup group)
    {
        lock (_lock)
        {
            if (!_groups.Contains(group))
                return;

            _groups.Remove(group);

            if (group is IHardwareChanged hardwareChanged)
            {
                hardwareChanged.HardwareAdded -= HardwareAddedEvent;
                hardwareChanged.HardwareRemoved -= HardwareRemovedEvent;
            }
        }

        try
        {
            if (HardwareRemoved != null)
            {
                foreach (IHardware hardware in group.Hardware)
                    HardwareRemoved(hardware);
            }
        }
        finally
        {
            group.Close();
        }
    }

    private void SetGroupEnabled(HardwareCategory category, bool enabled)
    {
        lock (_lock)
        {
            category.Enabled = enabled;
            if (!_open || _groupOperationInProgress)
                return;

            _groupOperationInProgress = true;

            try
            {
                SynchronizeGroups();
            }
            finally
            {
                _groupOperationInProgress = false;
            }
        }
    }

    /// <summary>
    /// Opens a computer session and initializes its enabled hardware groups.
    /// </summary>
    public void Open() => Open(false);

    /// <summary>
    /// Gets whether this computer has an open hardware session.
    /// </summary>
    public bool IsOpen
    {
        get
        {
            lock (_lock)
                return _open;
        }
    }

    private void Open(bool requireDriver)
    {
        lock (_lock)
        {
            if (_open || _groupOperationInProgress)
                return;

            _groupOperationInProgress = true;

            try
            {
                HardwareDriver.OpenComputerSession(this);

                try
                {
                    if (requireDriver)
                    {
                        IHardwareDriver driver = HardwareDriver.Instance;

                        if (!driver.TryOpen())
                            throw new InvalidOperationException($"Could not open the {driver.Name} driver.");
                    }

                    _smbios = new SMBios();
                    SynchronizeGroups();

                    _open = true;
                }
                catch (Exception openError)
                {
                    try
                    {
                        CloseSession();
                    }
                    catch (Exception closeError)
                    {
                        throw new AggregateException(openError, closeError);
                    }

                    throw;
                }
            }
            finally
            {
                _groupOperationInProgress = false;
            }
        }
    }

    private void SynchronizeGroups()
    {
        const int maxPasses = 32;

        for (int pass = 0; pass < maxPasses; ++pass)
        {
            bool changed = false;

            foreach (HardwareCategory category in _categories)
            {
                if (category.Enabled == (category.Groups.Count > 0))
                    continue;

                if (category.Enabled)
                    AddCategoryGroups(category);
                else
                    RemoveCategoryGroups(category);

                changed = true;
            }

            if (!changed)
                return;
        }

        if (_categories.Any(category => category.Enabled != (category.Groups.Count > 0)))
            throw new InvalidOperationException("Hardware category changes requested by event handlers did not settle.");
    }

    private void AddCategoryGroups(HardwareCategory category)
    {
        try
        {
            foreach (IGroup group in CreateGroups(category.Kind))
            {
                category.Groups.Add(group);
                Add(group);
            }
        }
        catch (Exception openError)
        {
            try
            {
                RemoveCategoryGroups(category);
            }
            catch (Exception closeError)
            {
                throw new AggregateException(openError, closeError);
            }

            throw;
        }
    }

    private IEnumerable<IGroup> CreateGroups(HardwareCategoryKind kind)
    {
        switch (kind)
        {
            case HardwareCategoryKind.Motherboard:
                yield return new MotherboardGroup(_smbios, _settings);
                break;
            case HardwareCategoryKind.Cpu:
                yield return new CpuGroup(_settings);
                break;
            case HardwareCategoryKind.Memory:
                yield return new MemoryGroup(_settings);
                break;
            case HardwareCategoryKind.Gpu:
                yield return new AmdGpuGroup(_settings);
                yield return new NvidiaGroup(_settings);

                if (_cpu.Enabled)
                    yield return CreateIntelGpuGroup();

                break;
            case HardwareCategoryKind.PowerMonitor:
                yield return new PowerMonitorGroup(_settings);
                break;
            case HardwareCategoryKind.Controller:
                yield return new TBalancerGroup(_settings);
                yield return new HeatmasterGroup(_settings);
                yield return new AquaComputerGroup(_settings);
                yield return new AeroCoolGroup(_settings);
                yield return new NzxtGroup(_settings);
                yield return new RazerGroup(_settings);
                yield return new ArcticGroup(_settings);
                yield return new MsiGroup(_settings);
                break;
            case HardwareCategoryKind.Storage:
                yield return new StorageGroup(_settings);
                break;
            case HardwareCategoryKind.Network:
                yield return new NetworkGroup(_settings);
                break;
            case HardwareCategoryKind.Psu:
                yield return new CorsairPsuGroup(_settings);
                yield return new MsiPsuGroup(_settings);
                break;
            case HardwareCategoryKind.PresentMon:
                yield return new PresentMonGroup(_settings, () => PresentMonProcessId);
                break;
            case HardwareCategoryKind.Battery:
                yield return new BatteryGroup(_settings);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }

    private void RemoveCategoryGroups(HardwareCategory category)
    {
        try
        {
            RemoveGroups(category.Groups);
        }
        finally
        {
            category.Groups.Clear();
        }
    }

    private static void NewSection(TextWriter writer)
    {
        for (int i = 0; i < 8; i++)
            writer.Write("----------");

        writer.WriteLine();
        writer.WriteLine();
    }

    private static int CompareSensor(ISensor a, ISensor b)
    {
        int c = a.SensorType.CompareTo(b.SensorType);
        if (c == 0)
            return a.Index.CompareTo(b.Index);

        return c;
    }

    private static void ReportHardwareSensorTree(IHardware hardware, TextWriter w, string space)
    {
        w.WriteLine("{0}|", space);
        w.WriteLine("{0}+- {1} ({2})", space, hardware.Name, hardware.Identifier);

        ISensor[] sensors = hardware.Sensors;
        Array.Sort(sensors, CompareSensor);

        foreach (ISensor sensor in sensors)
            w.WriteLine("{0}|  +- {1,-14} : {2,8:G6} {3,8:G6} {4,8:G6} ({5})", space, sensor.Name, sensor.Value, sensor.Min, sensor.Max, sensor.Identifier);

        foreach (IHardware subHardware in hardware.SubHardware)
            ReportHardwareSensorTree(subHardware, w, "|  ");
    }

    private static void ReportHardwareParameterTree(IHardware hardware, TextWriter w, string space)
    {
        w.WriteLine("{0}|", space);
        w.WriteLine("{0}+- {1} ({2})", space, hardware.Name, hardware.Identifier);

        ISensor[] sensors = hardware.Sensors;
        Array.Sort(sensors, CompareSensor);

        foreach (ISensor sensor in sensors)
        {
            string innerSpace = space + "|  ";
            if (sensor.Parameters.Count > 0)
            {
                w.WriteLine("{0}|", innerSpace);
                w.WriteLine("{0}+- {1} ({2})", innerSpace, sensor.Name, sensor.Identifier);

                foreach (IParameter parameter in sensor.Parameters)
                {
                    string innerInnerSpace = innerSpace + "|  ";
                    w.WriteLine("{0}+- {1} : {2}", innerInnerSpace, parameter.Name, string.Format(CultureInfo.InvariantCulture, "{0} : {1}", parameter.DefaultValue, parameter.Value));
                }
            }
        }

        foreach (IHardware subHardware in hardware.SubHardware)
            ReportHardwareParameterTree(subHardware, w, "|  ");
    }

    private static void ReportHardware(IHardware hardware, TextWriter w)
    {
        string hardwareReport = hardware.GetReport();
        if (!string.IsNullOrEmpty(hardwareReport))
        {
            NewSection(w);
            w.Write(hardwareReport);
        }

        foreach (IHardware subHardware in hardware.SubHardware)
            ReportHardware(subHardware, w);
    }

    /// <summary>
    /// Closes the hardware groups and releases this computer session.
    /// </summary>
    public void Close()
    {
        lock (_lock)
        {
            if (!_open || _groupOperationInProgress)
                return;

            _groupOperationInProgress = true;

            try
            {
                CloseSession();
            }
            finally
            {
                _groupOperationInProgress = false;
            }
        }
    }

    /// <summary>
    /// Reopens the current computer session using the selected hardware driver.
    /// </summary>
    /// <param name="driverKind">The driver to open.</param>
    /// <exception cref="InvalidOperationException">The session cannot switch drivers or the requested driver cannot be opened.</exception>
    public void SwitchHardwareDriver(HardwareDriverKind driverKind)
    {
        if (driverKind is not HardwareDriverKind.Hawk and not HardwareDriverKind.PawnIo)
            throw new ArgumentOutOfRangeException(nameof(driverKind));

        if (driverKind == HardwareDriverKind.PawnIo && Software.OperatingSystem.IsUnix)
            throw new PlatformNotSupportedException("PawnIO requires Windows.");

        lock (_lock)
        {
            if (!_open || _groupOperationInProgress)
                throw new InvalidOperationException("The computer must have an open session to switch drivers.");

            HardwareDriverKind previousKind = HardwareDriver.Kind;

            // If the requested driver is already in use, no action is needed.
            if (previousKind == driverKind)
                return;

            HardwareDriver.BeginComputerDriverSwitch(this);

            try
            {
                bool previousDriverAvailable = HardwareDriver.IsCurrentDriverAvailable();

                try
                {
                    Close();

                    // Set the new driver kind and reopen the session.
                    HardwareDriver.SetComputerDriverKind(this, driverKind);
                    Open(true);
                }
                catch (Exception switchError)
                {
                    try
                    {
                        // If the driver switch fails, attempt to restore the previous driver and reopen the session.
                        HardwareDriver.SetComputerDriverKind(this, previousKind);
                        Open(previousDriverAvailable);
                    }
                    catch (Exception restoreError)
                    {
                        throw new AggregateException("The driver switch and reopening the previous session failed.", switchError, restoreError);
                    }

                    throw;
                }
            }
            finally
            {
                HardwareDriver.EndComputerDriverSwitch();
            }
        }
    }

    /// <summary>
    /// Recreates the hardware groups within the current computer session.
    /// </summary>
    public void Reset()
    {
        lock (_lock)
        {
            if (!_open || _groupOperationInProgress)
                return;

            _groupOperationInProgress = true;
            try
            {
                RemoveGroups();
                HardwareDriver.ResetFailedOpen();
                SynchronizeGroups();
            }
            finally
            {
                _groupOperationInProgress = false;
            }
        }
    }

    private void CloseSession()
    {
        try
        {
            RemoveGroups();
        }
        finally
        {
            _smbios = null;
            _open = false;

            HardwareDriver.CloseComputerSession();
        }
    }

    private void RemoveGroups()
    {
        try
        {
            IGroup[] groups = _groups.ToArray();
            Array.Reverse(groups);
            RemoveGroups(groups);
        }
        finally
        {
            foreach (HardwareCategory category in _categories)
                category.Groups.Clear();
        }
    }

    private void RemoveGroups(IEnumerable<IGroup> groups)
    {
        List<Exception> failures = null;

        foreach (IGroup group in groups)
        {
            try
            {
                Remove(group);
            }
            catch (Exception exception)
            {
                // Continue closing the remaining groups and report failures after cleanup.
                (failures ??= []).Add(exception);
            }
        }

        if (failures is { Count: 1 })
            ExceptionDispatchInfo.Capture(failures[0]).Throw();

        if (failures != null)
            throw new AggregateException(failures);
    }

    private IGroup CreateIntelGpuGroup()
    {
        IGroup existingCpuGroup = _cpu.Groups.FirstOrDefault();
        IGroup cpuGroup = existingCpuGroup ?? new CpuGroup(_settings);
        try
        {
            return new IntelGpuGroup(cpuGroup.Hardware.Select(hardware => hardware as IntelCpu).ToList(), _settings);
        }
        finally
        {
            if (existingCpuGroup == null)
                cpuGroup.Close();
        }
    }

    private enum HardwareCategoryKind
    {
        Motherboard,
        Cpu,
        Memory,
        Gpu,
        PowerMonitor,
        Controller,
        Storage,
        Network,
        Psu,
        Battery,
        PresentMon
    }

    private sealed class HardwareCategory(HardwareCategoryKind kind)
    {
        public readonly HardwareCategoryKind Kind = kind;
        public readonly List<IGroup> Groups = new();
        public bool Enabled;
    }

    /// <summary>
    /// <see cref="Computer" /> specific additional settings passed to its <see cref="IHardware" />.
    /// </summary>
    private class Settings : ISettings
    {
        public bool Contains(string name)
        {
            return false;
        }

        public void SetValue(string name, string value)
        { }

        public string GetValue(string name, string value)
        {
            return value;
        }

        public void Remove(string name)
        { }
    }
}
