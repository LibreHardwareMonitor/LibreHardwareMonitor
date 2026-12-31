// SPDX-License-Identifier: MPL-2.0

using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreHardwareMonitor.Avalonia.Localization.Services;
using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Services;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// Holds the current sensor tree and monitoring status for the main window.
/// </summary>
public sealed class MainWindowViewModel : ObservableObject
{
    /// <summary>
    /// The reconciler for applying snapshots to the sensor tree.
    /// </summary>
    private readonly SensorTreeReconciler _tree;

    /// <summary>
    /// The service that opens the settings dialog.
    /// </summary>
    private readonly ISettingsDialogService _settingsDialogService;

    /// <summary>
    /// The service that requests application exit.
    /// </summary>
    private readonly IAppExitService _appExitService;

    /// <summary>
    /// The service that toggles the visibility of the main window.
    /// </summary>
    private readonly IWindowVisibilityService _windowVisibilityService;

    /// <summary>
    /// The most recent sensor snapshot supplied to <see cref="Apply"/>.
    /// </summary>
    private SensorTreeSnapshot _latestSnapshot;

    /// <summary>
    /// The recorded monitoring error. A null value indicates that no error is recorded.
    /// </summary>
    private string _monitoringError;

    private string _status = LanguageResources.StatusSearching;

    private bool _showValueColumn;
    private bool _showMinColumn;
    private bool _showMaxColumn;

    /// <summary>
    /// Initializes the sensor tree and window preferences.
    /// </summary>
    /// <param name="settings">The initial preferences. A null value selects the defaults.</param>
    /// <param name="settingsDialogService">The service that opens the settings dialog. A null value disables the settings command.</param>
    /// <param name="appExitService">The service that requests application exit. A null value disables the exit command.</param>
    /// <param name="windowVisibilityService">The service that toggles the main window. A null value disables the visibility command.</param>
    public MainWindowViewModel(AppSettings settings = null,
        ISettingsDialogService settingsDialogService = null,
        IAppExitService appExitService = null,
        IWindowVisibilityService windowVisibilityService = null)
    {
        settings ??= new AppSettings();

        _settingsDialogService = settingsDialogService;
        _appExitService = appExitService;
        _windowVisibilityService = windowVisibilityService;

        OpenSettingsCommand = new AsyncRelayCommand(OpenSettingsAsync, CanOpenSettings);
        ToggleWindowVisibilityCommand = new RelayCommand(ToggleWindowVisibility, CanToggleWindowVisibility);
        ExitCommand = new RelayCommand(Exit, CanExit);

        OpenSettingsCommand.CanExecuteChanged += (_, _) => ToggleWindowVisibilityCommand.NotifyCanExecuteChanged();

        _tree = new SensorTreeReconciler(settings.ExpandedNodes);
        _tree.ExpansionChanged += (identifier, isExpanded) => ExpansionChanged?.Invoke(identifier, isExpanded);

        ApplySettings(settings);
    }

    /// <summary>
    /// Occurs when a tracked node changes its expansion state.
    /// </summary>
    public event Action<string, bool> ExpansionChanged;

    /// <summary>
    /// Gets the root nodes of the sensor tree.
    /// </summary>
    public ObservableCollection<SensorTreeNodeViewModel> Hardware { get; } = new();

    /// <summary>
    /// Gets the command that opens the settings dialog.
    /// </summary>
    public IAsyncRelayCommand OpenSettingsCommand { get; }

    /// <summary>
    /// Gets the command that toggles the visibility of the main window.
    /// </summary>
    public IRelayCommand ToggleWindowVisibilityCommand { get; }

    /// <summary>
    /// Gets the command that requests application exit.
    /// </summary>
    public IRelayCommand ExitCommand { get; }

    /// <summary>
    /// Gets the localized sensor name column header.
    /// </summary>
    public string SensorColumnHeader => LanguageResources.ColumnSensor;

    /// <summary>
    /// Gets the localized current value column header.
    /// </summary>
    public string ValueColumnHeader => LanguageResources.ColumnValue;

    /// <summary>
    /// Gets the localized minimum value column header.
    /// </summary>
    public string MinColumnHeader => LanguageResources.ColumnMinimum;

    /// <summary>
    /// Gets the localized maximum value column header.
    /// </summary>
    public string MaxColumnHeader => LanguageResources.ColumnMaximum;

    /// <summary>
    /// Gets whether the current value column is visible.
    /// </summary>
    public bool ShowValueColumn
    {
        get { return _showValueColumn; }
        private set { SetProperty(ref _showValueColumn, value); }
    }

    /// <summary>
    /// Gets whether the minimum value column is visible.
    /// </summary>
    public bool ShowMinColumn
    {
        get { return _showMinColumn; }
        private set { SetProperty(ref _showMinColumn, value); }
    }

    /// <summary>
    /// Gets whether the maximum value column is visible.
    /// </summary>
    public bool ShowMaxColumn
    {
        get { return _showMaxColumn; }
        private set { SetProperty(ref _showMaxColumn, value); }
    }

    /// <summary>
    /// Sets column visibility and the temperature unit. Reconciles the cached snapshot if the unit changes.
    /// </summary>
    /// <param name="settings">The column visibility and temperature preferences.</param>
    public void ApplySettings(AppSettings settings)
    {
        ShowValueColumn = settings.ShowValueColumn;
        ShowMinColumn = settings.ShowMinColumn;
        ShowMaxColumn = settings.ShowMaxColumn;

        if (_tree.TemperatureUnit != settings.TemperatureUnit)
        {
            _tree.TemperatureUnit = settings.TemperatureUnit;

            if (_latestSnapshot != null)
                _tree.Reconcile(Hardware, _latestSnapshot.Roots);
        }
    }

    /// <summary>
    /// Gets the latest localized monitoring status.
    /// </summary>
    public string Status
    {
        get { return _status; }
        private set { SetProperty(ref _status, value); }
    }

    /// <summary>
    /// Stores the sensor snapshot and clears the previous monitoring error.
    /// Reconciles the tree. Updates the monitoring status.
    /// </summary>
    /// <param name="snapshot">The latest sensor tree snapshot.</param>
    public void Apply(SensorTreeSnapshot snapshot)
    {
        _latestSnapshot = snapshot;
        _monitoringError = null;

        _tree.Reconcile(Hardware, snapshot.Roots);
        UpdateStatus();
    }

    /// <summary>
    /// Raises change notifications for the column headers.
    /// Reconciles the latest snapshot when available. Updates the localized status.
    /// </summary>
    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(SensorColumnHeader));
        OnPropertyChanged(nameof(ValueColumnHeader));
        OnPropertyChanged(nameof(MinColumnHeader));
        OnPropertyChanged(nameof(MaxColumnHeader));

        if (_latestSnapshot != null)
            _tree.Reconcile(Hardware, _latestSnapshot.Roots);

        UpdateStatus();
    }

    /// <summary>
    /// Formats the monitoring status from the current error or snapshot.
    /// </summary>
    private void UpdateStatus()
    {
        if (_monitoringError != null)
        {
            Status = string.Format(CultureInfo.CurrentCulture, LanguageResources.StatusMonitoringUnavailableFormat, _monitoringError);
            return;
        }

        if (_latestSnapshot == null)
        {
            Status = LanguageResources.StatusSearching;
            return;
        }

        string format = _latestSnapshot.Roots.Count > 0 && _latestSnapshot.Roots[0].Children.Count == 0
            ? LanguageResources.StatusUpdatedNoHardwareFormat
            : LanguageResources.StatusUpdatedFormat;

        CultureInfo systemCulture = AppCulture.SystemFormattingCulture;

        Status = string.Format(systemCulture, format, _latestSnapshot.Updated.ToString("T", systemCulture));
    }

    /// <summary>
    /// Records a monitoring error and updates the localized status.
    /// </summary>
    /// <param name="message">The monitoring error detail. A null value clears the recorded error.</param>
    public void ShowError(string message)
    {
        _monitoringError = message;

        UpdateStatus();
    }

    /// <summary>
    /// Checks whether a settings dialog service is available.
    /// </summary>
    /// <returns>True when the dialog service is set.</returns>
    private bool CanOpenSettings() => _settingsDialogService != null;

    /// <summary>
    /// Opens the settings dialog through the configured service.
    /// </summary>
    /// <returns>The dialog service's task.</returns>
    private Task OpenSettingsAsync() => _settingsDialogService.ShowAsync();

    /// <summary>
    /// Checks whether the main window can be hidden or shown.
    /// </summary>
    /// <returns>True when the visibility service is set and the settings command is idle.</returns>
    private bool CanToggleWindowVisibility() => _windowVisibilityService != null && !OpenSettingsCommand.IsRunning;

    /// <summary>
    /// Requests a change to the main window visibility through the configured service.
    /// </summary>
    private void ToggleWindowVisibility() => _windowVisibilityService?.ToggleWindowVisibility();

    /// <summary>
    /// Checks whether an application exit service is available.
    /// </summary>
    /// <returns>True when the exit service is set.</returns>
    private bool CanExit() => _appExitService != null;

    /// <summary>
    /// Requests application exit if an exit service is available.
    /// </summary>
    private void Exit() => _appExitService?.Exit();
}
