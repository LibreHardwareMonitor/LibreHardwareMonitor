// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// Partial Copyright (C) Michael Möller <mmoeller@openhardwaremonitor.org> and Contributors.
// All Rights Reserved.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aga.Controls.Tree;
using Aga.Controls.Tree.NodeControls;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.Hardware.Storage;
using LibreHardwareMonitor.KernelDriver;
using LibreHardwareMonitor.Windows.Forms.UI.Themes;
using LibreHardwareMonitor.Windows.Forms.Utilities;
using PawnIoDriver = LibreHardwareMonitor.KernelDriver.PawnIo.PawnIo;

namespace LibreHardwareMonitor.Windows.Forms.UI;

public sealed partial class MainForm : Form
{
    private const string HardwareDriverSettingName = "hardwareDriver";

    private ToolStripMenuItem _autoThemeMenuItem;
    private readonly UserOption _autoStart;
    private readonly Computer _computer;
    private readonly object _driveWakeupLock = new();
    private readonly SensorGadget _gadget;
    private readonly Logger _logger;
    private readonly UserRadioGroup _loggingInterval;
    private readonly UserRadioGroup _smartUpdateCycle;
    private readonly UserRadioGroup _updateInterval;
    private readonly UserOption _logSensors;
    private readonly UserOption _excludeUsbDevices;
    private readonly UserOption _forceDriveWakeup;
    private readonly UserOption _minimizeOnClose;
    private readonly UserOption _minimizeToTray;
    private readonly PlotPanel _plotPanel;
    private readonly UserOption _readBatterySensors;
    private readonly UserOption _readCpuSensors;
    private readonly UserOption _readFanControllersSensors;
    private readonly UserOption _readGpuSensors;
    private readonly UserOption _readPowerMonitorSensors;
    private readonly UserOption _readHddSensors;
    private readonly UserOption _readMainboardSensors;
    private readonly UserOption _readNicSensors;
    private readonly UserOption _readPsuSensors;
    private readonly UserOption _readRamSensors;
    private readonly Node _root;
    private readonly Dictionary<string, UserOption> _categoryOptions = new();
    private readonly UserOption _runWebServer;
    private readonly UserRadioGroup _sensorValuesTimeWindow;
    private readonly PersistentSettings _settings;
    private readonly TaskCompletionSource<bool> _sessionWebStopped;
    private readonly StartupOptions _startupOptions;
    private readonly UserOption _showGadget;
    private readonly StartupManager _startupManager = new();
    private readonly SystemTray _systemTray;
    private readonly UnitManager _unitManager;
    private readonly SynchronizationContext _uiContext;
    private readonly UpdateVisitor _updateVisitor = new();

    private int _delayCount;
    private bool _driveWakeupEnabled;
    private bool _changingHardware;
    private bool _closeAfterHardwareChange;
    private bool _closing;
    private Form _plotForm;
    private UserRadioGroup _plotLocation;
    private UserRadioGroup _splitPanelScalingSetting;
    private bool _selectionDragging;
    private IDictionary<ISensor, Color> _sensorPlotColors = new Dictionary<ISensor, Color>();
    private UserOption _showPlot;
    private UserRadioGroup _strokeThickness;
    private double _plotStrokeThickness = 2;

    public MainForm() : this(new StartupOptions())
    { }

    internal MainForm(StartupOptions options)
    {
        _startupOptions = options;
        InitializeComponent();
        _uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

        _settings = new PersistentSettings();
        _settings.Load(Path.ChangeExtension(Application.ExecutablePath, ".config"));

        HardwareDriver.Kind = GetConfiguredHardwareDriver(_settings);

        _unitManager = new UnitManager(_settings);

        // make sure the buffers used for double buffering are not disposed
        // after each draw call
        BufferedGraphicsManager.Current.MaximumBuffer = Screen.PrimaryScreen.Bounds.Size;

        // set the DockStyle here, to avoid conflicts with the MainMenu
        splitContainer.Dock = DockStyle.Fill;

        Font = SystemFonts.MessageBoxFont;
        treeView.Font = SystemFonts.MessageBoxFont;

        // Set the bounds immediately, so that our child components can be
        // properly placed.
        Bounds = new Rectangle
        {
            X = _settings.GetValue("mainForm.Location.X", Location.X),
            Y = _settings.GetValue("mainForm.Location.Y", Location.Y),
            Width = _settings.GetValue("mainForm.Width", 470),
            Height = _settings.GetValue("mainForm.Height", 640)
        };

        Theme setTheme = Theme.All.FirstOrDefault(theme => _settings.GetValue("theme", "auto") == theme.Id);
        if (setTheme != null)
        {
            Theme.Current = setTheme;
        }
        else
        {
            Theme.SetAutoTheme();
        }

        _plotPanel = new PlotPanel(_settings, _unitManager) { Font = SystemFonts.MessageBoxFont, Dock = DockStyle.Fill };

        nodeCheckBox.IsVisibleValueNeeded += NodeCheckBox_IsVisibleValueNeeded;
        nodeTextBoxText.DrawText += NodeTextBoxText_DrawText;
        nodeTextBoxValue.DrawText += NodeTextBoxText_DrawText;
        nodeTextBoxMin.DrawText += NodeTextBoxText_DrawText;
        nodeTextBoxMax.DrawText += NodeTextBoxText_DrawText;
        nodeTextBoxText.EditorShowing += NodeTextBoxText_EditorShowing;

        for (int i = 1; i < treeView.Columns.Count; i++)
        {
            TreeColumn column = treeView.Columns[i];
            column.Width = Math.Max(20, Math.Min(400, _settings.GetValue("treeView.Columns." + column.Header + ".Width", column.Width)));
        }

        TreeModel treeModel = new();
        _root = new Node(Environment.MachineName) { Image = EmbeddedResources.GetImage("computer.png") };

        treeModel.Nodes.Add(_root);
        treeView.Model = treeModel;
        treeModel.StructureChanged += TreeModel_StructureChanged;

        _computer = new Computer(_settings);

        _systemTray = new SystemTray(_computer, _settings, _unitManager);
        _systemTray.HideShowCommand += HideShowClick;
        _systemTray.ExitCommand += ExitClick;

        if (Software.OperatingSystem.IsUnix)
        {
            // Unix
            treeView.RowHeight = Math.Max(treeView.RowHeight, 18);
            splitContainer.BorderStyle = BorderStyle.None;
            splitContainer.SplitterWidth = 4;
            treeView.BorderStyle = BorderStyle.Fixed3D;
            _plotPanel.BorderStyle = BorderStyle.Fixed3D;
            gadgetMenuItem.Visible = false;
            minCloseMenuItem.Visible = false;
            minTrayMenuItem.Visible = false;
            startMinMenuItem.Visible = false;
        }
        else
        {
            // Windows
            treeView.RowHeight = Math.Max(treeView.Font.Height + 1, 18);
            _gadget = new SensorGadget(_computer, _settings, _unitManager);
            _gadget.HideShowCommand += HideShowClick;
        }

        treeView.ShowNodeToolTips = true;
        NodeToolTipProvider tooltipProvider = new();
        nodeTextBoxText.ToolTipProvider = tooltipProvider;
        nodeTextBoxValue.ToolTipProvider = tooltipProvider;
        _logger = new Logger(_computer);
        var saved = _settings.GetValue("logger.fileRotation", 0); // 0 = PerSession, 1 = Daily.
        _logger.FileRotationMethod = (LoggerFileRotation)Math.Max(0, Math.Min(saved, 1));
        perSessionFileRotationMenuItem.Checked = _logger.FileRotationMethod == LoggerFileRotation.PerSession;
        dailyFileRotationMenuItem.Checked = _logger.FileRotationMethod == LoggerFileRotation.Daily;

        _forceDriveWakeup = new UserOption("forceDriveWakeupItem", false, forceDriveWakeupItem, _settings);
        _forceDriveWakeup.Changed += delegate
        {
            lock (_driveWakeupLock)
                _driveWakeupEnabled = _forceDriveWakeup.Value;

            foreach (StorageDevice device in _computer.Hardware.OfType<StorageDevice>())
                ApplyDriveWakeup(device);
        };

        _computer.HardwareAdded += HardwareAdded;
        _computer.HardwareRemoved += HardwareRemoved;

        if (HardwareDriver.Kind == HardwareDriverKind.PawnIo)
        {
            try
            {
                if (ConfirmPawnIoSetup(out bool install) && install)
                    InstallPawnIo();
            }
            catch (Exception exception)
            {
                MessageBox.Show(exception.Message, "PawnIO", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        _computer.Open();

        backgroundUpdater.DoWork += BackgroundUpdater_DoWork;
        timer.Enabled = true;

        UserOption showHiddenSensors = new("hiddenMenuItem", false, hiddenMenuItem, _settings);
        showHiddenSensors.Changed += delegate { treeModel.ForceVisible = showHiddenSensors.Value; };

        UserOption showValue = new("valueMenuItem", true, valueMenuItem, _settings);
        showValue.Changed += delegate { treeView.Columns[1].IsVisible = showValue.Value; };

        UserOption showMin = new("minMenuItem", false, minMenuItem, _settings);
        showMin.Changed += delegate { treeView.Columns[2].IsVisible = showMin.Value; };

        UserOption showMax = new("maxMenuItem", true, maxMenuItem, _settings);
        showMax.Changed += delegate { treeView.Columns[3].IsVisible = showMax.Value; };

        _ = new UserOption(options.StartHidden ? null : "startMinMenuItem", options.StartHidden, startMinMenuItem, _settings);
        _minimizeToTray = new UserOption(options.StartHidden ? null : "minTrayMenuItem", true, minTrayMenuItem, _settings);
        _minimizeToTray.Changed += delegate { _systemTray.IsMainIconEnabled = _minimizeToTray.Value; };

        _minimizeOnClose = new UserOption("minCloseMenuItem", false, minCloseMenuItem, _settings);

        _autoStart = new UserOption(null, _startupManager.Startup, startupMenuItem, _settings);
        _autoStart.Changed += delegate
        {
            try
            {
                _startupManager.Startup = _autoStart.Value;
            }
            catch (InvalidOperationException)
            {
                MessageBox.Show("Updating the auto-startup option failed.",
                                "Error",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error);

                _autoStart.Value = _startupManager.Startup;
            }
        };

        InitializeHardwareDriverMenu();

        _readMainboardSensors = CreateHardwareOption(mainboardMenuItem);
        _readMainboardSensors.Changed += delegate { _computer.IsMotherboardEnabled = _readMainboardSensors.Value; };

        _readCpuSensors = CreateHardwareOption(cpuMenuItem);
        _readCpuSensors.Changed += delegate { _computer.IsCpuEnabled = _readCpuSensors.Value; };

        _readRamSensors = CreateHardwareOption(ramMenuItem);
        _readRamSensors.Changed += delegate { _computer.IsMemoryEnabled = _readRamSensors.Value; };

        _readGpuSensors = CreateHardwareOption(gpuMenuItem);
        _readGpuSensors.Changed += delegate { _computer.IsGpuEnabled = _readGpuSensors.Value; };

        _readPowerMonitorSensors = CreateHardwareOption(powerMonitorMenuItem);
        _readPowerMonitorSensors.Changed += delegate { _computer.IsPowerMonitorEnabled = _readPowerMonitorSensors.Value; };

        _readFanControllersSensors = CreateHardwareOption(fanControllerMenuItem);
        _readFanControllersSensors.Changed += delegate { _computer.IsControllerEnabled = _readFanControllersSensors.Value; };

        _excludeUsbDevices = new UserOption("excludeUsbDevicesItem", false, excludeUsbDevicesItem, _settings);
        _excludeUsbDevices.Changed += delegate { StorageDevice.ExcludeUsbDevices = _excludeUsbDevices.Value; };

        _readHddSensors = CreateHardwareOption(hddMenuItem);
        _readHddSensors.Changed += delegate { _computer.IsStorageEnabled = _readHddSensors.Value; };

        _readNicSensors = CreateHardwareOption(nicMenuItem);
        _readNicSensors.Changed += delegate { _computer.IsNetworkEnabled = _readNicSensors.Value; };

        _readPsuSensors = CreateHardwareOption(psuMenuItem);
        _readPsuSensors.Changed += delegate { _computer.IsPsuEnabled = _readPsuSensors.Value; };

        _readBatterySensors = CreateHardwareOption(batteryMenuItem);
        _readBatterySensors.Changed += delegate { _computer.IsBatteryEnabled = _readBatterySensors.Value; };

        _showGadget = new UserOption(options.StartHidden ? null : "gadgetMenuItem", false, gadgetMenuItem, _settings);

        // Prevent Menu From Closing When UnClicking Hardware Items
        menuItemFileHardware.DropDown.Closing += StopFileHardwareMenuFromClosing;

        _showGadget.Changed += delegate
        {
            if (_gadget != null)
                _gadget.Visible = _showGadget.Value;
        };

        celsiusMenuItem.Checked = _unitManager.TemperatureUnit == TemperatureUnit.Celsius;
        fahrenheitMenuItem.Checked = !celsiusMenuItem.Checked;

        Server = new HttpServer(_root,
                                _computer,
                                options.WebServer == true ? IPAddress.Loopback.ToString() : _settings.GetValue("listenerIp", "?"),
                                options.WebServer == true ? options.WebPort ?? 8085 : _settings.GetValue("listenerPort", 8085),
                                !options.WebNoAuth && _settings.GetValue("authenticationEnabled", false),
                                _settings.GetValue("authenticationUserName", ""),
                                _settings.GetValue("authenticationPassword", ""));

        if (Server.PlatformNotSupported)
        {
            webMenuItemSeparator.Visible = false;
            webMenuItem.Visible = false;
        }

        serverInterfacePortMenuItem.Enabled = options.WebServer != true;
        authWebServerMenuItem.Enabled = !options.WebNoAuth;
        authWebServerMenuItem.Checked = Server.AuthEnabled;
        _runWebServer = new UserOption(options.WebServer.HasValue ? null : "runWebServerMenuItem", options.WebServer ?? false, runWebServerMenuItem, _settings);

        _logSensors = new UserOption("logSensorsMenuItem", false, logSensorsMenuItem, _settings);

        _loggingInterval = new UserRadioGroup("loggingInterval",
                                              0,
                                              new[]
                                              {
                                                  log1sMenuItem,
                                                  log2sMenuItem,
                                                  log5sMenuItem,
                                                  log10sMenuItem,
                                                  log30sMenuItem,
                                                  log1minMenuItem,
                                                  log2minMenuItem,
                                                  log5minMenuItem,
                                                  log10minMenuItem,
                                                  log30minMenuItem,
                                                  log1hMenuItem,
                                                  log2hMenuItem,
                                                  log6hMenuItem
                                              },
                                              _settings);

        _loggingInterval.Changed += (sender, e) =>
        {
            switch (_loggingInterval.Value)
            {
                case 0:
                    _logger.LoggingInterval = new TimeSpan(0, 0, 1);
                    break;
                case 1:
                    _logger.LoggingInterval = new TimeSpan(0, 0, 2);
                    break;
                case 2:
                    _logger.LoggingInterval = new TimeSpan(0, 0, 5);
                    break;
                case 3:
                    _logger.LoggingInterval = new TimeSpan(0, 0, 10);
                    break;
                case 4:
                    _logger.LoggingInterval = new TimeSpan(0, 0, 30);
                    break;
                case 5:
                    _logger.LoggingInterval = new TimeSpan(0, 1, 0);
                    break;
                case 6:
                    _logger.LoggingInterval = new TimeSpan(0, 2, 0);
                    break;
                case 7:
                    _logger.LoggingInterval = new TimeSpan(0, 5, 0);
                    break;
                case 8:
                    _logger.LoggingInterval = new TimeSpan(0, 10, 0);
                    break;
                case 9:
                    _logger.LoggingInterval = new TimeSpan(0, 30, 0);
                    break;
                case 10:
                    _logger.LoggingInterval = new TimeSpan(1, 0, 0);
                    break;
                case 11:
                    _logger.LoggingInterval = new TimeSpan(2, 0, 0);
                    break;
                case 12:
                    _logger.LoggingInterval = new TimeSpan(6, 0, 0);
                    break;
            }
        };

        const string updateIntervalSetting = "updateIntervalMenuItem";
        int intervalIndex = options.UpdateInterval.HasValue
            ? Array.IndexOf(StartupOptions.UpdateIntervals, options.UpdateInterval.Value)
            : _settings.GetValue(updateIntervalSetting, 2);
        _updateInterval = new UserRadioGroup(options.UpdateInterval.HasValue || options.AllowWebConfig ? null : updateIntervalSetting,
                                             intervalIndex,
                                             new[]
                                             {
                                                 updateInterval250msMenuItem,
                                                 updateInterval500msMenuItem,
                                                 updateInterval1sMenuItem,
                                                 updateInterval2sMenuItem,
                                                 updateInterval5sMenuItem,
                                                 updateInterval10sMenuItem
                                             },
                                             _settings);

        _updateInterval.Changed += (sender, e) => timer.Interval = StartupOptions.UpdateIntervals[_updateInterval.Value];

        _smartUpdateCycle = new UserRadioGroup("smartUpdateCycle",
                                               0,
                                               new[]
                                               {
                                                   smartUpdateFollowUpdateIntervalMenuItem,
                                                   smartUpdate10CyclesMenuItem,
                                                   smartUpdate25CyclesMenuItem,
                                                   smartUpdate50CyclesMenuItem,
                                                   smartUpdate100CyclesMenuItem
                                               },
                                               _settings);

        _smartUpdateCycle.Changed += (sender, e) =>
        {
            StorageDevice.SmartUpdateCycleCount = _smartUpdateCycle.Value switch
            {
                1 => 10,
                2 => 25,
                3 => 50,
                4 => 100,
                _ => 1
            };
        };

        _sensorValuesTimeWindow = new UserRadioGroup("sensorValuesTimeWindow",
                                                     10,
                                                     new[]
                                                     {
                                                         timeWindow30sMenuItem,
                                                         timeWindow1minMenuItem,
                                                         timeWindow2minMenuItem,
                                                         timeWindow5minMenuItem,
                                                         timeWindow10minMenuItem,
                                                         timeWindow30minMenuItem,
                                                         timeWindow1hMenuItem,
                                                         timeWindow2hMenuItem,
                                                         timeWindow6hMenuItem,
                                                         timeWindow12hMenuItem,
                                                         timeWindow24hMenuItem
                                                     },
                                                     _settings);

        perSessionFileRotationMenuItem.Checked = _logger.FileRotationMethod == LoggerFileRotation.PerSession;
        dailyFileRotationMenuItem.Checked = _logger.FileRotationMethod == LoggerFileRotation.Daily;

        _sensorValuesTimeWindow.Changed += (_, _) => ApplySensorValuesTimeWindow();

        InitializeTheme();
        InitializePlotForm();
        InitializeSplitter();

        startupMenuItem.Visible = _startupManager.IsAvailable;

        if (options.AllowWebConfig)
        {
            _sessionWebStopped = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Server.SessionUpdateInterval = GetOrSetUpdateIntervalAsync;
            Server.SessionCategories = (categories, enabled) => RunSessionRequestAsync(() => GetOrSetCategoriesAsync(categories, enabled));
        }

        _runWebServer.Changed += delegate
        {
            if (_runWebServer.Value)
                SessionWebServerStartFailed = !Server.StartHttpListener() && options.WebServer == true;
            else
                Server.StopHttpListener();
        };

        if (SessionWebServerStartFailed)
        {
            CloseApplication(saveConfiguration: false);
            return;
        }

        FormClosed += MainForm_FormClosed;
        if (startMinMenuItem.Checked)
        {
            if (!minTrayMenuItem.Checked)
            {
                WindowState = FormWindowState.Minimized;
                Show();
            }
        }
        else
        {
            Show();
        }

        // Make sure the settings are saved when the user logs off
        Microsoft.Win32.SystemEvents.SessionEnded += SessionEnded;
        Microsoft.Win32.SystemEvents.PowerModeChanged += PowerModeChanged;
    }

    private UserOption CreateHardwareOption(ToolStripMenuItem menuItem)
    {
        string settingName = _startupOptions.EnablesCategory(menuItem.Name) ? null : menuItem.Name;
        var option = new UserOption(settingName, true, menuItem, _settings);
        _categoryOptions.Add(menuItem.Name, option);
        return option;
    }

    private void StopFileHardwareMenuFromClosing(object sender, ToolStripDropDownClosingEventArgs e)
    {
        if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked)
        {
            e.Cancel = true;
        }
    }

    public bool AuthWebServerMenuItemChecked
    {
        get { return authWebServerMenuItem.Checked; }
        set { authWebServerMenuItem.Checked = value; }
    }

    public HttpServer Server { get; }

    internal bool SessionWebServerStartFailed { get; private set; }

    private Task<int?> GetOrSetUpdateIntervalAsync(int? milliseconds)
    {
        return RunSessionRequestAsync(() =>
        {
            if (milliseconds.HasValue)
                _updateInterval.Value = Array.IndexOf(StartupOptions.UpdateIntervals, milliseconds.Value);

            return Task.FromResult<int?>(timer.Interval);
        });
    }

    private async Task<T> RunSessionRequestAsync<T>(Func<Task<T>> request)
    {
        if (_sessionWebStopped.Task.IsCompleted)
            return default;

        TaskCompletionSource<T> result = new(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            _uiContext.Post(async _ =>
            {
                try
                {
                    result.TrySetResult(_closing || _closeAfterHardwareChange ? default : await request());
                }
                catch (Exception ex)
                {
                    result.TrySetException(ex);
                }
            }, null);
        }
        catch (Exception ex) when (ex is InvalidAsynchronousStateException or InvalidOperationException)
        {
            // The message loop can exit between checking for shutdown and posting the request.
            return default;
        }

        Task completed = await Task.WhenAny(result.Task, _sessionWebStopped.Task).ConfigureAwait(false);
        return completed == result.Task ? await result.Task.ConfigureAwait(false) : default;
    }

    private async Task<Dictionary<string, bool>> GetOrSetCategoriesAsync(string[] categories, bool? enabled)
    {
        if (_changingHardware)
            return null;

        if (enabled.HasValue)
        {
            // Apply categories in the same order as startup (e.g. CPU before Intel GPU discovery).
            UserOption[] changes = StartupOptions.CategorySettings
                .Where(entry => categories.Contains(entry.Key))
                .Select(entry => _categoryOptions[entry.Value])
                .Where(option => option.Value != enabled.Value)
                .ToArray();
            if (changes.Length != 0 && !await ChangeHardwareAsync(() => SetCategoryValues(changes, enabled.Value)))
                return null;
        }

        return StartupOptions.CategorySettings.ToDictionary(entry => entry.Key, entry => _categoryOptions[entry.Value].Value);
    }

    private static void SetCategoryValues(UserOption[] changes, bool enabled)
    {
        int index = 0;
        try
        {
            for (; index < changes.Length; index++)
                changes[index].SetValue(enabled, persist: false);
        }
        catch
        {
            // A setter can fail after updating its enable flag. Restore that entry as well as earlier ones.
            for (; index >= 0; index--)
            {
                try
                {
                    changes[index].SetValue(!enabled, persist: false);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                }
            }

            throw;
        }
    }

    private void BackgroundUpdater_DoWork(object sender, DoWorkEventArgs e)
    {
        _computer.Accept(_updateVisitor);

        if (_logSensors != null && _logSensors.Value && _delayCount >= 4)
            _logger.Log();

        if (_delayCount < 4)
            _delayCount++;

        _plotPanel.InvalidatePlot();
    }

    private void ApplySensorValuesTimeWindow()
    {
        TimeSpan timeWindow = TimeSpan.Zero;
        switch (_sensorValuesTimeWindow.Value)
        {
            case 0:
                timeWindow = new TimeSpan(0, 0, 30);
                break;
            case 1:
                timeWindow = new TimeSpan(0, 1, 0);
                break;
            case 2:
                timeWindow = new TimeSpan(0, 2, 0);
                break;
            case 3:
                timeWindow = new TimeSpan(0, 5, 0);
                break;
            case 4:
                timeWindow = new TimeSpan(0, 10, 0);
                break;
            case 5:
                timeWindow = new TimeSpan(0, 30, 0);
                break;
            case 6:
                timeWindow = new TimeSpan(1, 0, 0);
                break;
            case 7:
                timeWindow = new TimeSpan(2, 0, 0);
                break;
            case 8:
                timeWindow = new TimeSpan(6, 0, 0);
                break;
            case 9:
                timeWindow = new TimeSpan(12, 0, 0);
                break;
            case 10:
                timeWindow = new TimeSpan(24, 0, 0);
                break;
        }

        _computer.Accept(new SensorVisitor(delegate(ISensor sensor) { sensor.ValuesTimeWindow = timeWindow; }));
    }

    private void PowerModeChanged(object sender, Microsoft.Win32.PowerModeChangedEventArgs eventArgs)
    {
        if (eventArgs.Mode == Microsoft.Win32.PowerModes.Resume)
            _uiContext.Post(_ => ResetHardware(), null);
    }

    private void SessionEnded(object sender, Microsoft.Win32.SessionEndedEventArgs eventArgs)
    {
        _uiContext.Send(_ => CloseApplication(), null);
    }

    private void ResetHardware()
    {
        if (!_changingHardware && !_closing)
            _computer.Reset();
    }

    private void InitializeTheme()
    {
        mainMenu.Renderer = new ThemedToolStripRenderer();
        treeContextMenu.Renderer = new ThemedToolStripRenderer();
        ThemedVScrollIndicator.AddToControl(treeView);
        ThemedHScrollIndicator.AddToControl(treeView);

        string themeSetting = _settings.GetValue("theme", "auto");
        bool themeSelected = false;

        void ClearThemeMenu()
        {
            foreach (ToolStripItem x in themeMenuItem.DropDownItems)
            {
                if (x is ToolStripMenuItem tmi)
                {
                    tmi.Checked = false;
                }
            }
        }

        if (Theme.SupportsAutoThemeSwitching())
        {
            _autoThemeMenuItem = new ToolStripMenuItem();
            _autoThemeMenuItem.Text = "Auto";
            _autoThemeMenuItem.Click += (o, e) =>
            {
                ClearThemeMenu();
                _autoThemeMenuItem.Checked = true;
                Theme.SetAutoTheme();
                _settings.SetValue("theme", "auto");
                PlotSelectionChanged(o, e);
            };
            themeMenuItem.DropDownItems.Add(_autoThemeMenuItem);
        }

        foreach (Theme theme in Theme.All)
        {
            ToolStripMenuItem item = new ToolStripMenuItem();
            item.Text = theme.DisplayName;
            item.Click += (o, e) =>
            {
                ClearThemeMenu();
                item.Checked = true;
                Theme.Current = theme;
                _settings.SetValue("theme", theme.Id);
                PlotSelectionChanged(o, e);
            };
            themeMenuItem.DropDownItems.Add(item);

            if (themeSetting == theme.Id)
            {
                item.PerformClick();
                themeSelected = true;
            }
        }

        if (!themeSelected)
        {
            themeMenuItem.DropDownItems[0].PerformClick();
        }

        Theme.Current.Apply(this);
    }

    private void InitializeSplitter()
    {
        // Clamp to the current container size: a very short/narrow window (e.g. shrunk to show only the plot)
        // makes the saved/default distance out of range, and WinForms throws on startup.
        int size = splitContainer.Orientation == Orientation.Horizontal ? splitContainer.Height : splitContainer.Width;
        int max = size - splitContainer.Panel2MinSize - splitContainer.SplitterWidth;
        if (max >= splitContainer.Panel1MinSize)
            splitContainer.SplitterDistance = Math.Max(splitContainer.Panel1MinSize, Math.Min(_settings.GetValue("splitContainer.SplitterDistance", 400), max));

        splitContainer.SplitterMoved += delegate { _settings.SetValue("splitContainer.SplitterDistance", splitContainer.SplitterDistance); };
    }

    private void InitializePlotForm()
    {
        _plotForm = new Form { FormBorderStyle = FormBorderStyle.SizableToolWindow, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual };
        AddOwnedForm(_plotForm);
        _plotForm.Bounds = new Rectangle
        {
            X = _settings.GetValue("plotForm.Location.X", -100000),
            Y = _settings.GetValue("plotForm.Location.Y", 100),
            Width = _settings.GetValue("plotForm.Width", 600),
            Height = _settings.GetValue("plotForm.Height", 400)
        };

        _showPlot = new UserOption("plotMenuItem", false, plotMenuItem, _settings);
        _plotLocation = new UserRadioGroup("plotLocation", 0, new[] { plotWindowMenuItem, plotBottomMenuItem, plotRightMenuItem }, _settings);
        _splitPanelScalingSetting = new UserRadioGroup("splitPanelScalingSetting", 0, new[] { splitPanelPercentageScalingMenuItem, splitPanelFixedPlotScalingMenuItem, splitPanelFixedSensorScalingMenuItem }, _settings);

        _showPlot.Changed += delegate
        {
            if (_plotLocation.Value == 0)
            {
                if (_showPlot.Value && Visible)
                {
                    Theme.Current.Apply(_plotForm);
                    _plotForm.Show();
                }
                else
                    _plotForm.Hide();
            }
            else
            {
                splitContainer.Panel2Collapsed = !_showPlot.Value;
            }

            treeView.Invalidate();
        };

        _strokeThickness = new UserRadioGroup("plotStroke", 1, new[] { strokeThickness1ptMenuItem, strokeThickness2ptMenuItem, strokeThickness3ptMenuItem, strokeThickness4ptMenuItem }, _settings);

        _strokeThickness.Changed += (sender, e) =>
        {
            _plotStrokeThickness = (_strokeThickness.Value >= 0 && _strokeThickness.Value <= 3)
                                                   ? _strokeThickness.Value + 1
                                                   : 4;
            _plotPanel.UpdateStrokeThickness(_plotStrokeThickness);
        };

        _plotLocation.Changed += delegate
        {
            switch (_plotLocation.Value)
            {
                case 0:
                    splitContainer.Panel2.Controls.Clear();
                    splitContainer.Panel2Collapsed = true;
                    _plotForm.Controls.Add(_plotPanel);
                    if (_showPlot.Value && Visible)
                        _plotForm.Show();
                    break;
                case 1:
                    _plotForm.Controls.Clear();
                    _plotForm.Hide();
                    splitContainer.Orientation = Orientation.Horizontal;
                    splitContainer.Panel2.Controls.Add(_plotPanel);
                    splitContainer.Panel2Collapsed = !_showPlot.Value;
                    break;
                case 2:
                    _plotForm.Controls.Clear();
                    _plotForm.Hide();
                    splitContainer.Orientation = Orientation.Vertical;
                    splitContainer.Panel2.Controls.Add(_plotPanel);
                    splitContainer.Panel2Collapsed = !_showPlot.Value;
                    break;
            }
        };

        _splitPanelScalingSetting.Changed += delegate
        {
            switch (_splitPanelScalingSetting.Value)
            {
                case 0:
                    splitContainer.FixedPanel = FixedPanel.None;
                    break;
                case 1:
                    splitContainer.FixedPanel = FixedPanel.Panel2;
                    break;
                case 2:
                    splitContainer.FixedPanel = FixedPanel.Panel1;
                    break;
            }
        };

        _plotForm.FormClosing += delegate(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                // just switch off the plotting when the user closes the form
                if (_plotLocation.Value == 0)
                {
                    _showPlot.Value = false;
                }

                e.Cancel = true;
            }
        };

        void MoveOrResizePlotForm(object sender, EventArgs e)
        {
            if (_plotForm.WindowState != FormWindowState.Minimized)
            {
                _settings.SetValue("plotForm.Location.X", _plotForm.Bounds.X);
                _settings.SetValue("plotForm.Location.Y", _plotForm.Bounds.Y);
                _settings.SetValue("plotForm.Width", _plotForm.Bounds.Width);
                _settings.SetValue("plotForm.Height", _plotForm.Bounds.Height);
            }
        }

        _plotForm.Move += MoveOrResizePlotForm;
        _plotForm.Resize += MoveOrResizePlotForm;

        _plotForm.VisibleChanged += delegate
        {
            Rectangle bounds = new(_plotForm.Location, _plotForm.Size);
            Screen screen = Screen.FromRectangle(bounds);
            Rectangle intersection = Rectangle.Intersect(screen.WorkingArea, bounds);
            if (intersection.Width < Math.Min(16, bounds.Width) ||
                intersection.Height < Math.Min(16, bounds.Height))
            {
                _plotForm.Location = new Point(screen.WorkingArea.Width / 2 - bounds.Width / 2,
                                               screen.WorkingArea.Height / 2 - bounds.Height / 2);
            }
        };

        VisibleChanged += delegate
        {
            if (Visible && _showPlot.Value && _plotLocation.Value == 0)
                _plotForm.Show();
            else
                _plotForm.Hide();
        };

        Theme.Current.Apply(_plotForm);
    }

    private void InsertSorted(IList<Node> nodes, HardwareNode node)
    {
        int i = 0;
        while (i < nodes.Count && nodes[i] is HardwareNode && ((HardwareNode)nodes[i]).Hardware.HardwareType <= node.Hardware.HardwareType)
            i++;

        nodes.Insert(i, node);
    }

    private void SubHardwareAdded(IHardware hardware, Node node)
    {
        HardwareNode hardwareNode = new(hardware, _settings, _unitManager);
        hardwareNode.PlotSelectionChanged += PlotSelectionChanged;
        InsertSorted(node.Nodes, hardwareNode);
        foreach (IHardware subHardware in hardware.SubHardware)
            SubHardwareAdded(subHardware, hardwareNode);
    }

    private void ApplyDriveWakeup(StorageDevice device)
    {
        lock (_driveWakeupLock)
            device.ForceWakeup = _driveWakeupEnabled;
    }

    private void HardwareAdded(IHardware hardware)
    {
        if (hardware is StorageDevice device)
            ApplyDriveWakeup(device);

        SubHardwareAdded(hardware, _root);
        PlotSelectionChanged(this, null);
    }

    private void HardwareRemoved(IHardware hardware)
    {
        List<HardwareNode> nodesToRemove = new();
        foreach (Node node in _root.Nodes)
        {
            if (node is HardwareNode hardwareNode && hardwareNode.Hardware == hardware)
                nodesToRemove.Add(hardwareNode);
        }

        foreach (HardwareNode hardwareNode in nodesToRemove)
        {
            _root.Nodes.Remove(hardwareNode);
            hardwareNode.PlotSelectionChanged -= PlotSelectionChanged;
        }

        PlotSelectionChanged(this, null);
    }

    private void NodeTextBoxText_DrawText(object sender, DrawEventArgs e)
    {
        if (e.Node.Tag is Node node)
        {
            if (node.IsVisible)
            {
                if (plotMenuItem.Checked && node is SensorNode sensorNode && _sensorPlotColors.TryGetValue(sensorNode.Sensor, out Color color))
                    e.TextColor = color;
            }
            else
                e.TextColor = Color.DarkGray;
        }
    }

    private void PlotSelectionChanged(object sender, EventArgs e)
    {
        List<ISensor> selected = new();
        IDictionary<ISensor, Color> colors = new Dictionary<ISensor, Color>();
        int colorIndex = 0;

        foreach (TreeNodeAdv node in treeView.AllNodes)
        {
            if (node.Tag is SensorNode sensorNode)
            {
                if (sensorNode.Plot)
                {
                    if (!sensorNode.PenColor.HasValue)
                    {
                        colors.Add(sensorNode.Sensor,
                                   Theme.Current.PlotColorPalette[colorIndex % Theme.Current.PlotColorPalette.Length]);
                    }

                    selected.Add(sensorNode.Sensor);
                }

                colorIndex++;
            }
        }

        // if a sensor is assigned a color that's already being used by another
        // sensor, try to assign it a new color. This is done only after the
        // previous loop sets an unchanging default color for all sensors, so that
        // colors jump around as little as possible as sensors get added/removed
        // from the plot
        var usedColors = new List<Color>();
        foreach (ISensor curSelectedSensor in selected)
        {
            if (!colors.ContainsKey(curSelectedSensor))
                continue;

            Color curColor = colors[curSelectedSensor];
            if (usedColors.Contains(curColor))
            {
                foreach (Color potentialNewColor in Theme.Current.PlotColorPalette)
                {
                    if (!colors.Values.Contains(potentialNewColor))
                    {
                        colors[curSelectedSensor] = potentialNewColor;
                        usedColors.Add(potentialNewColor);
                        break;
                    }
                }
            }
            else
            {
                usedColors.Add(curColor);
            }
        }

        foreach (TreeNodeAdv node in treeView.AllNodes)
        {
            if (node.Tag is SensorNode sensorNode && sensorNode.Plot && sensorNode.PenColor.HasValue)
                colors.Add(sensorNode.Sensor, sensorNode.PenColor.Value);
        }

        _sensorPlotColors = colors;
        _plotPanel.SetSensors(selected, colors, _plotStrokeThickness);
    }

    private void NodeTextBoxText_EditorShowing(object sender, CancelEventArgs e)
    {
        e.Cancel = !(treeView.CurrentNode != null && (treeView.CurrentNode.Tag is SensorNode || treeView.CurrentNode.Tag is HardwareNode));
    }

    private void NodeCheckBox_IsVisibleValueNeeded(object sender, NodeControlValueEventArgs e)
    {
        e.Value = e.Node.Tag is SensorNode && plotMenuItem.Checked;
    }

    private static HardwareDriverKind GetConfiguredHardwareDriver(PersistentSettings settings)
    {
        string value = settings.GetValue(HardwareDriverSettingName, HardwareDriverKind.Hawk.ToString());

        return Enum.TryParse(value, true, out HardwareDriverKind driverKind)
            ? driverKind
            : HardwareDriverKind.Hawk;
    }

    private void InitializeHardwareDriverMenu()
    {
        ToolStripMenuItem hardwareDriverMenuItem = new()
        {
            Text = "Hardware Driver"
        };

        ToolStripRadioButtonMenuItem hawkDriverMenuItem = new("HAWK")
        {
            CheckOnClick = false,
            Checked = HardwareDriver.Kind == HardwareDriverKind.Hawk
        };

        ToolStripRadioButtonMenuItem pawnIoMenuItem = new("PawnIO")
        {
            CheckOnClick = false,
            Checked = HardwareDriver.Kind == HardwareDriverKind.PawnIo
        };

        hawkDriverMenuItem.Click += async (_, _) => await SelectDriverAsync(HardwareDriverKind.Hawk);
        pawnIoMenuItem.Click += async (_, _) => await SelectDriverAsync(HardwareDriverKind.PawnIo);

        hardwareDriverMenuItem.DropDownItems.AddRange(new ToolStripItem[]
        {
            hawkDriverMenuItem,
            pawnIoMenuItem
        });

        int insertIndex = optionsMenuItem.DropDownItems.IndexOf(separatorMenuItem);

        if (insertIndex >= 0)
        {
            optionsMenuItem.DropDownItems.Insert(insertIndex + 1, hardwareDriverMenuItem);
        }
        else
        {
            optionsMenuItem.DropDownItems.Insert(optionsMenuItem.DropDownItems.Count, hardwareDriverMenuItem);
        }

        async Task SelectDriverAsync(HardwareDriverKind driverKind)
        {
            hardwareDriverMenuItem.Enabled = false;

            try
            {
                await SelectHardwareDriverAsync(driverKind);
            }
            finally
            {
                if (!IsDisposed && !_closing)
                {
                    hawkDriverMenuItem.Checked = HardwareDriver.Kind == HardwareDriverKind.Hawk;
                    pawnIoMenuItem.Checked = HardwareDriver.Kind == HardwareDriverKind.PawnIo;
                    hardwareDriverMenuItem.Enabled = true;
                }
            }
        }
    }

    private bool ConfirmPawnIoSetup(out bool install)
    {
        Version version = PawnIoDriver.Version;
        install = false;

        string message;

        if (version == null)
        {
            if (PawnIoDriver.CanOpenDevice())
                return true;

            message = "PawnIO is not installed, do you want to install it?";
        }
        else
        {
            if (version >= new Version(2, 0, 0, 0))
                return true;

            message = "PawnIO is outdated, do you want to update it?";
        }

        IWin32Window owner = IsHandleCreated ? this : null;

        install = MessageBox.Show(owner, message, nameof(LibreHardwareMonitor), MessageBoxButtons.OKCancel) == DialogResult.OK;

        return install || version != null;
    }

    private static void InstallPawnIo()
    {
        using Stream resource = typeof(MainForm).Assembly
            .GetManifestResourceStream("LibreHardwareMonitor.Windows.Forms.Resources.PawnIO_setup.exe");

        if (resource == null)
            throw new InvalidOperationException("The bundled PawnIO installer is missing.");

        string path = Path.Combine(Path.GetTempPath(), $"PawnIO_setup_{Guid.NewGuid():N}.exe");
        bool installerCreated = false;

        try
        {
            using (FileStream installer = new(path, FileMode.CreateNew, FileAccess.Write))
            {
                installerCreated = true;
                resource.CopyTo(installer);
            }

            using Process process = Process.Start(new ProcessStartInfo(path, "-install"));
            process?.WaitForExit();
        }
        finally
        {
            if (installerCreated)
            {
                try
                {
                    File.Delete(path);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    Debug.WriteLine(exception.Message);
                }
            }
        }
    }

    private async Task SelectHardwareDriverAsync(HardwareDriverKind driverKind)
    {
        if (_changingHardware || _closing || HardwareDriver.Kind == driverKind)
            return;

        try
        {
            if (driverKind == HardwareDriverKind.PawnIo)
            {
                if (!ConfirmPawnIoSetup(out bool install))
                    return;

                if (install)
                    await Task.Run(InstallPawnIo);
            }

            if (!_closing && !IsDisposed && await ChangeHardwareAsync(() => ApplyHardwareDriver(driverKind)))
                SaveConfiguration();
        }
        catch (Exception exception)
        {
            if (!_closing && !IsDisposed)
                MessageBox.Show(this, exception.Message, "Hardware Driver", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ApplyHardwareDriver(HardwareDriverKind driverKind)
    {
        _delayCount = 0;
        _computer.SwitchHardwareDriver(driverKind);
        _logger.StartNewSession();
        _settings.SetValue(HardwareDriverSettingName, driverKind.ToString());
    }

    private async Task<bool> ChangeHardwareAsync(Action change)
    {
        if (_changingHardware || _closing)
            return false;

        _changingHardware = true;
        menuItemFileHardware.Enabled = false;
        bool timerWasEnabled = timer.Enabled;
        timer.Stop();

        try
        {
            await Task.WhenAll(WaitForBackgroundUpdateAsync(), Server.PauseRequestsAsync());

            if (_closeAfterHardwareChange)
                return false;

            try
            {
                change();
            }
            finally
            {
                if (_computer.IsOpen)
                {
                    ApplySensorValuesTimeWindow();
                    RestoreCollapsedNodeState(treeView.Root);
                }
            }

            return true;
        }
        finally
        {
            _changingHardware = false;

            if (_closeAfterHardwareChange)
            {
                CloseApplication();
            }
            else
            {
                Server.ResumeRequests();
                menuItemFileHardware.Enabled = true;
                timer.Enabled = timerWasEnabled && _computer.IsOpen;
            }
        }
    }

    private Task WaitForBackgroundUpdateAsync()
    {
        if (!backgroundUpdater.IsBusy)
            return Task.CompletedTask;

        TaskCompletionSource<bool> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        backgroundUpdater.RunWorkerCompleted += OnCompleted;
        return completion.Task;

        void OnCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            backgroundUpdater.RunWorkerCompleted -= OnCompleted;
            completion.SetResult(true);
        }
    }

    private void ExitClick(object sender, EventArgs e)
    {
        CloseApplication();
    }

    private void Timer_Tick(object sender, EventArgs e)
    {
        if (_changingHardware || _closing)
            return;

        treeView.Invalidate();
        _systemTray.Redraw();
        _gadget?.Redraw();

        if (!backgroundUpdater.IsBusy)
            backgroundUpdater.RunWorkerAsync();
    }

    private void SaveConfiguration()
    {
        if (_plotPanel == null || _settings == null)
            return;

        _plotPanel.SetCurrentSettings();

        foreach (TreeColumn column in treeView.Columns)
            _settings.SetValue("treeView.Columns." + column.Header + ".Width", column.Width);

        if (_startupOptions.WebServer != true)
        {
            _settings.SetValue("listenerIp", Server.ListenerIp);
            _settings.SetValue("listenerPort", Server.ListenerPort);
        }

        if (!_startupOptions.WebNoAuth)
        {
            _settings.SetValue("authenticationEnabled", Server.AuthEnabled);
            _settings.SetValue("authenticationUserName", Server.UserName);
            _settings.SetValue("authenticationPassword", Server.PasswordSHA256);
        }

        string fileName = Path.ChangeExtension(Application.ExecutablePath, ".config");

        try
        {
            _settings.Save(fileName);
        }
        catch (UnauthorizedAccessException)
        {
            MessageBox.Show("Access to the path '" +
                            fileName +
                            "' is denied. " +
                            "The current settings could not be saved.",
                            "Error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
        }
        catch (IOException)
        {
            MessageBox.Show("The path '" +
                            fileName +
                            "' is not writeable. " +
                            "The current settings could not be saved.",
                            "Error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
        }
    }

    private void MainForm_Load(object sender, EventArgs e)
    {
        Rectangle newBounds = new()
        {
            X = _settings.GetValue("mainForm.Location.X", Location.X),
            Y = _settings.GetValue("mainForm.Location.Y", Location.Y),
            Width = _settings.GetValue("mainForm.Width", 470),
            Height = _settings.GetValue("mainForm.Height", 640)
        };

        Rectangle fullWorkingArea = new(int.MaxValue, int.MaxValue, int.MinValue, int.MinValue);

        foreach (Screen screen in Screen.AllScreens)
            fullWorkingArea = Rectangle.Union(fullWorkingArea, screen.Bounds);

        Rectangle intersection = Rectangle.Intersect(fullWorkingArea, newBounds);
        if (intersection.Width < 20 || intersection.Height < 20 || !_settings.Contains("mainForm.Location.X"))
        {
            newBounds.X = (Screen.PrimaryScreen.WorkingArea.Width / 2) - (newBounds.Width / 2);
            newBounds.Y = (Screen.PrimaryScreen.WorkingArea.Height / 2) - (newBounds.Height / 2);
        }

        Bounds = newBounds;

        RestoreCollapsedNodeState(treeView.Root);
    }

    private void TreeModel_StructureChanged(object sender, TreePathEventArgs e)
    {
        // The tree view expands every node it rebuilds, so collapse the ones that were collapsed.
        TreeNodeAdv node = treeView.FindNode(e.Path);
        if (node != null)
            RestoreCollapsedNodeState(node);
    }

    private static void RestoreCollapsedNodeState(TreeNodeAdv node)
    {
        foreach (TreeNodeAdv child in node.Children)
            RestoreCollapsedNodeState(child);

        if (node.IsExpanded && node.Tag is IExpandPersistNode { Expanded: false })
            node.IsExpanded = false;
    }

    private void CloseApplication(bool saveConfiguration = true)
    {
        if (_changingHardware)
        {
            _closeAfterHardwareChange = true;
            return;
        }

        if (_closing)
            return;

        _closing = true;
        _sessionWebStopped?.TrySetResult(true);

        FormClosed -= MainForm_FormClosed;

        Microsoft.Win32.SystemEvents.SessionEnded -= SessionEnded;
        Microsoft.Win32.SystemEvents.PowerModeChanged -= PowerModeChanged;

        Visible = false;
        _systemTray.IsMainIconEnabled = false;
        timer.Enabled = false;
        _computer.Close();
        if (saveConfiguration)
            SaveConfiguration();
        if (_runWebServer.Value)
            Server.Quit();

        _systemTray.Dispose();
        timer.Dispose();
        backgroundUpdater.Dispose();

        Application.Exit();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);

        if (e.Cancel || !_changingHardware)
            return;

        if (e.CloseReason == CloseReason.WindowsShutDown)
        {
            _closeAfterHardwareChange = true;
            SaveConfiguration();
            return;
        }

        _closeAfterHardwareChange = true;
        e.Cancel = true;
    }

    private void MainForm_FormClosed(object sender, FormClosedEventArgs e)
    {
        CloseApplication();
    }

    private void AboutMenuItem_Click(object sender, EventArgs e)
    {
        _ = new AboutBox().ShowDialog();
    }

    private void TreeView_Click(object sender, EventArgs e)
    {
        if (!(e is MouseEventArgs m) || (m.Button != MouseButtons.Left && m.Button != MouseButtons.Right))
            return;

        NodeControlInfo info = treeView.GetNodeControlInfoAt(new Point(m.X, m.Y));
        if (m.Button == MouseButtons.Left && info.Node != null)
        {
            if (info.Node.Tag is IExpandPersistNode expandPersistNode)
            {
                expandPersistNode.Expanded = info.Node.IsExpanded;
            }
            return;
        }

        treeView.SelectedNode = info.Node;
        if (info.Node != null)
        {
            if (info.Node.Tag is SensorNode node && node.Sensor != null)
            {
                treeContextMenu.Items.Clear();
                if (node.Sensor.Parameters.Count > 0)
                {
                    ToolStripItem item = new ToolStripMenuItem("Parameters...");
                    item.Click += delegate { ShowParameterForm(node.Sensor); };
                    treeContextMenu.Items.Add(item);
                }

                if (nodeTextBoxText.EditEnabled)
                {
                    ToolStripItem item = new ToolStripMenuItem("Rename");
                    item.Click += delegate { nodeTextBoxText.BeginEdit(); };
                    treeContextMenu.Items.Add(item);

                    if (node.HasCustomName)
                    {
                        ToolStripItem resetItem = new ToolStripMenuItem("Revert to Default");
                        resetItem.Click += delegate
                        {
                            node.Text = string.Empty;
                            treeView.Invalidate();
                        };

                        treeContextMenu.Items.Add(resetItem);
                    }
                }

                if (node.IsVisible)
                {
                    ToolStripItem item = new ToolStripMenuItem("Hide");
                    item.Click += delegate { node.IsVisible = false; };
                    treeContextMenu.Items.Add(item);
                }
                else
                {
                    ToolStripItem item = new ToolStripMenuItem("Unhide");
                    item.Click += delegate { node.IsVisible = true; };
                    treeContextMenu.Items.Add(item);
                }

                treeContextMenu.Items.Add(new ToolStripSeparator());
                {
                    ToolStripItem item = new ToolStripMenuItem("Pen Color...");
                    item.Click += delegate
                    {
                        ColorDialog dialog = new() { Color = node.PenColor.GetValueOrDefault() };
                        if (dialog.ShowDialog() == DialogResult.OK)
                            node.PenColor = dialog.Color;
                    };

                    treeContextMenu.Items.Add(item);
                }

                {
                    ToolStripItem item = new ToolStripMenuItem("Reset Pen Color");
                    item.Click += delegate { node.PenColor = null; };
                    treeContextMenu.Items.Add(item);
                }

                treeContextMenu.Items.Add(new ToolStripSeparator());
                {
                    ToolStripMenuItem item = new("Show in Tray") { Checked = _systemTray.Contains(node.Sensor) };
                    item.Click += delegate
                    {
                        if (item.Checked)
                            _systemTray.Remove(node.Sensor);
                        else
                            _systemTray.Add(node.Sensor, true);
                    };

                    treeContextMenu.Items.Add(item);
                }

                if (_gadget != null)
                {
                    ToolStripMenuItem item = new("Show in Gadget") { Checked = _gadget.Contains(node.Sensor) };
                    item.Click += delegate
                    {
                        if (item.Checked)
                        {
                            _gadget.Remove(node.Sensor);
                        }
                        else
                        {
                            _gadget.Add(node.Sensor);
                        }
                    };

                    treeContextMenu.Items.Add(item);
                }

                if (node.Sensor.Control != null)
                {
                    treeContextMenu.Items.Add(new ToolStripSeparator());
                    IControl control = node.Sensor.Control;
                    ToolStripMenuItem controlItem = new("Control");
                    ToolStripItem defaultItem = new ToolStripMenuItem("Default") { Checked = control.ControlMode == ControlMode.Default };
                    controlItem.DropDownItems.Add(defaultItem);
                    defaultItem.Click += delegate { control.SetDefault(); };
                    ToolStripMenuItem manualItem = new("Manual");
                    controlItem.DropDownItems.Add(manualItem);
                    manualItem.Checked = control.ControlMode == ControlMode.Software;
                    for (int i = 0; i <= 100; i += 5)
                    {
                        if (i <= control.MaxSoftwareValue &&
                            i >= control.MinSoftwareValue)
                        {
                            ToolStripMenuItem item = new ToolStripRadioButtonMenuItem(i + " %");
                            manualItem.DropDownItems.Add(item);
                            item.Checked = control.ControlMode == ControlMode.Software && Math.Round(control.SoftwareValue) == i;
                            int softwareValue = i;
                            item.Click += delegate { control.SetSoftware(softwareValue); };
                        }
                    }

                    treeContextMenu.Items.Add(controlItem);
                }

                treeContextMenu.Show(treeView, new Point(m.X, m.Y));
            }

            if (info.Node.Tag is HardwareNode hardwareNode && hardwareNode.Hardware != null)
            {
                treeContextMenu.Items.Clear();

                if (nodeTextBoxText.EditEnabled)
                {
                    ToolStripItem item = new ToolStripMenuItem("Rename");
                    item.Click += delegate { nodeTextBoxText.BeginEdit(); };
                    treeContextMenu.Items.Add(item);

                    if (hardwareNode.HasCustomName)
                    {
                        ToolStripItem resetItem = new ToolStripMenuItem("Revert to Default");
                        resetItem.Click += delegate
                        {
                            hardwareNode.Text = string.Empty;
                            treeView.Invalidate();
                        };

                        treeContextMenu.Items.Add(resetItem);
                    }
                }

                treeContextMenu.Show(treeView, new Point(m.X, m.Y));
            }
        }
    }

    private void SaveReportMenuItem_Click(object sender, EventArgs e)
    {
        string report = _computer.GetReport();
        if (saveFileDialog.ShowDialog() == DialogResult.OK)
        {
            using (TextWriter w = new StreamWriter(saveFileDialog.FileName))
            {
                w.Write(report);
            }
        }
    }

    private void SysTrayHideShow()
    {
        Visible = !Visible;
        if (Visible)
            Activate();
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_SYSCOMMAND = 0x112;
        const int WM_WININICHANGE = 0x001A;
        const int SC_MINIMIZE = 0xF020;
        const int SC_CLOSE = 0xF060;

        if (_minimizeToTray.Value && m.Msg == WM_SYSCOMMAND && m.WParam.ToInt64() == SC_MINIMIZE)
        {
            SysTrayHideShow();
        }
        else if (m.Msg == WM_WININICHANGE && Marshal.PtrToStringUni(m.LParam) == "ImmersiveColorSet" && _autoThemeMenuItem?.Checked == true)
        {
            Theme.SetAutoTheme();
        }
        else if (_minimizeOnClose.Value && m.Msg == WM_SYSCOMMAND && m.WParam.ToInt64() == SC_CLOSE)
        {
            //Apparently the user wants to minimize rather than close
            //Now we still need to check if we're going to the tray or not
            //Note: the correct way to do this would be to send out SC_MINIMIZE,
            //but since the code here is so simple,
            //that would just be a waste of time.
            if (_minimizeToTray.Value)
                SysTrayHideShow();
            else
                WindowState = FormWindowState.Minimized;
        }
        else
        {
            base.WndProc(ref m);
        }
    }

    private void HideShowClick(object sender, EventArgs e)
    {
        SysTrayHideShow();
    }

    private void ShowParameterForm(ISensor sensorForm)
    {
        ParameterForm form = new() { Parameters = sensorForm.Parameters, captionLabel = { Text = sensorForm.Name } };
        form.ShowDialog();
    }

    private void TreeView_NodeMouseDoubleClick(object sender, TreeNodeAdvMouseEventArgs e)
    {
        if (e.Node.Tag is SensorNode node && node.Sensor != null && node.Sensor.Parameters.Count > 0)
            ShowParameterForm(node.Sensor);
    }

    private void CelsiusMenuItem_Click(object sender, EventArgs e)
    {
        celsiusMenuItem.Checked = true;
        fahrenheitMenuItem.Checked = false;
        _unitManager.TemperatureUnit = TemperatureUnit.Celsius;
    }

    private void FahrenheitMenuItem_Click(object sender, EventArgs e)
    {
        celsiusMenuItem.Checked = false;
        fahrenheitMenuItem.Checked = true;
        _unitManager.TemperatureUnit = TemperatureUnit.Fahrenheit;
    }

    private void ResetMinMaxMenuItem_Click(object sender, EventArgs e)
    {
        _computer.Accept(new SensorVisitor(delegate(ISensor sensorClick)
        {
            sensorClick.ResetMin();
            sensorClick.ResetMax();
        }));
    }

    private void ExpandAllNodes_Click(object sender, EventArgs e)
    {
        treeView.ExpandAll();

        foreach (var node in treeView.AllNodes)
        {
            if (node.Tag is IExpandPersistNode expandPersistNode)
            {
                expandPersistNode.Expanded = true;
            }
        }
    }

    private void CollapseAllNodes_Click(object sender, EventArgs e)
    {
        treeView.CollapseAll();

        foreach (var node in treeView.AllNodes)
        {
            if (node.Tag is IExpandPersistNode expandPersistNode)
            {
                expandPersistNode.Expanded = false;
            }
        }
    }

    private void resetPlotMenuItem_Click(object sender, EventArgs e)
    {
        _computer.Accept(new SensorVisitor(delegate (ISensor sensorClick)
        {
            sensorClick.ClearValues();
        }));
    }

    private void MainForm_MoveOrResize(object sender, EventArgs e)
    {
        if (WindowState != FormWindowState.Minimized)
        {
            _settings.SetValue("mainForm.Location.X", Bounds.X);
            _settings.SetValue("mainForm.Location.Y", Bounds.Y);
            _settings.SetValue("mainForm.Width", Bounds.Width);
            _settings.SetValue("mainForm.Height", Bounds.Height);
        }
    }

    private void ResetClick(object sender, EventArgs e)
    {
        if (_changingHardware || _closing)
            return;

        // disable the fallback MainIcon during reset, otherwise icon visibility
        // might be lost
        _systemTray.IsMainIconEnabled = false;
        _computer.Reset();
        // restore the MainIcon setting
        _systemTray.IsMainIconEnabled = _minimizeToTray.Value;
    }

    private void TreeView_MouseMove(object sender, MouseEventArgs e)
    {
        _selectionDragging &= (e.Button & (MouseButtons.Left | MouseButtons.Right)) > 0;
        if (_selectionDragging)
            treeView.SelectedNode = treeView.GetNodeAt(e.Location);
    }

    private void TreeView_MouseDown(object sender, MouseEventArgs e)
    {
        _selectionDragging = true;
    }

    private void TreeView_MouseUp(object sender, MouseEventArgs e)
    {
        _selectionDragging = false;
    }

    private void TreeView_SizeChanged(object sender, EventArgs e)
    {
        int newWidth = treeView.Width;
        for (int i = 1; i < treeView.Columns.Count; i++)
        {
            if (treeView.Columns[i].IsVisible)
                newWidth -= treeView.Columns[i].Width;
        }
        treeView.Columns[0].Width = newWidth;
    }

    private void TreeView_KeyDown(object sender, KeyEventArgs e)
    {
        if (treeView.SelectedNode != null)
        {
            switch (e.KeyCode)
            {
                case Keys.Right:
                    if (treeView.SelectedNode.Tag is IExpandPersistNode expandPersistNodeR)
                    {
                        expandPersistNodeR.Expanded = true;
                    }
                    return;
                case Keys.Left:
                    if (treeView.SelectedNode.Tag is IExpandPersistNode expandPersistNodeL)
                    {
                        expandPersistNodeL.Expanded = false;
                    }
                    return;
            }
        }
    }

    private void TreeView_ColumnWidthChanged(TreeColumn column)
    {
        int index = treeView.Columns.IndexOf(column);
        int columnsWidth = 0;
        foreach (TreeColumn treeColumn in treeView.Columns)
        {
            if (treeColumn.IsVisible)
                columnsWidth += treeColumn.Width;
        }

        int nextColumnIndex = index + 1;
        while (nextColumnIndex < treeView.Columns.Count && treeView.Columns[nextColumnIndex].IsVisible == false)
            nextColumnIndex++;

        if (nextColumnIndex < treeView.Columns.Count) {
            int diff = treeView.Width - columnsWidth;
            treeView.Columns[nextColumnIndex].Width = Math.Max(20, treeView.Columns[nextColumnIndex].Width + diff);
        }
    }

    private void ServerInterfacePortMenuItem_Click(object sender, EventArgs e)
    {
        new InterfacePortForm(this).ShowDialog();
    }

    private void AuthWebServerMenuItem_Click(object sender, EventArgs e)
    {
        new AuthForm(this).ShowDialog();
    }

    private void perSessionFileRotationMenuItem_Click(object sender, EventArgs e)
    {
        dailyFileRotationMenuItem.Checked = false;
        perSessionFileRotationMenuItem.Checked = true;
        _logger.FileRotationMethod = LoggerFileRotation.PerSession;
        _settings.SetValue("logger.fileRotation", (int)LoggerFileRotation.PerSession);
    }

    private void dailyFileRotationMenuItem_Click(object sender, EventArgs e)
    {
        dailyFileRotationMenuItem.Checked = true;
        perSessionFileRotationMenuItem.Checked = false;
        _logger.FileRotationMethod = LoggerFileRotation.Daily;
        _settings.SetValue("logger.fileRotation", (int)LoggerFileRotation.Daily);
    }
}
