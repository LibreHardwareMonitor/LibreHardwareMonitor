// SPDX-License-Identifier: MPL-2.0

using System.Collections;
using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using LibreHardwareMonitor.Avalonia.Localization.Services;
using LibreHardwareMonitor.Avalonia.Monitoring.Services;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Services;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;
using LibreHardwareMonitor.Avalonia.UI.MockData;
using LibreHardwareMonitor.Avalonia.UI.Services;
using LibreHardwareMonitor.Avalonia.UI.Views;
using AvaloniaApplication = Avalonia.Application;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.UI.Application;

/// <summary>
/// Creates the main window and starts sensor monitoring for the desktop application.
/// </summary>
public sealed partial class App : AvaloniaApplication,
    ISettingsDialogService,
    IAppSettingsService,
    IAppExitService,
    IWindowVisibilityService
{
    /// <summary>
    /// The JSON store for application settings.
    /// </summary>
    private readonly AppSettingsStore _settingsStore = new();

    /// <summary>
    /// The service that reads and changes the desktop sign-in entry.
    /// </summary>
    private readonly IAppStartupService _startupService = new AppStartupService();

    /// <summary>
    /// The active settings, including the current tree expansion states.
    /// </summary>
    private AppSettings _settings;

    /// <summary>
    /// The dictionary of localized strings merged into the application resources.
    /// </summary>
    private ResourceDictionary _localizedResources;

    /// <summary>
    /// The canonical name of the last culture applied at runtime.
    /// </summary>
    private string _currentCultureName;

    /// <summary>
    /// The sensor monitor for the desktop session.
    /// </summary>
    private SensorMonitor _monitor;

    /// <summary>
    /// The main window that owns the settings dialog.
    /// </summary>
    private MainWindow _mainWindow;

    /// <summary>
    /// The view model for the hardware tree, sensor readings and monitoring status.
    /// </summary>
    private MainWindowViewModel _viewModel;

    /// <summary>
    /// The view model supplied to the current settings dialog.
    /// </summary>
    private SettingsWindowViewModel _settingsViewModel;

    /// <summary>
    /// The stopwatch timestamp of the first tray click in a potential double-click.
    /// </summary>
    private long? _firstTrayClickTimestamp;

    /// <summary>
    /// The timer that schedules a deferred write of tree expansion states.
    /// </summary>
    private DispatcherTimer _expansionSaveTimer;

    /// <summary>
    /// Whether the tree expansion states have unsaved changes.
    /// </summary>
    private bool _expansionChanged;

    /// <summary>
    /// Loads the application XAML. Initializes the design resources in the preview.
    /// Applies the saved language and appearance at runtime.
    /// </summary>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);

        if (Design.IsDesignMode)
        {
            ApplyLanguage(AppCulture.DefaultName);

            Global.FontManager = new MockFontService();
            RequestedThemeVariant = ThemeVariant.Dark;
        }
        else
        {
            Global.FontManager = new FontService();
            _settings = _settingsStore.Load();

            ApplyLanguage(_settings.Language);
            ApplyAppearance(_settings);
        }
    }

    /// <summary>
    /// Creates the main window, applies settings and connects live sensor updates.
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (!Design.IsDesignMode && ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            LinuxStartupProcessPriority.Apply(desktop.Args);

            _viewModel = new MainWindowViewModel(_settings, this, this, this);

            bool minimizeAfterOpening = _settings.StartMinimized && OperatingSystem.IsLinux();

            _mainWindow = new MainWindow(_viewModel)
            {
                WindowState = _settings.StartMinimized && !minimizeAfterOpening ? WindowState.Minimized : WindowState.Normal,
                ShowActivated = !_settings.StartMinimized
            };

            if (minimizeAfterOpening)
                _mainWindow.Opened += MinimizeOpenedWindow;

            desktop.MainWindow = _mainWindow;

            InitializeTrayIcon();

            // Schedule a settings write when a tree node changes expansion state.
            _expansionSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _expansionSaveTimer.Tick += (_, _) => SaveExpansionState();
            _viewModel.ExpansionChanged += RememberExpansion;

            _monitor = new SensorMonitor(_settings.ToSensorMonitorOptions());
            _monitor.SnapshotAvailable += snapshot => Dispatcher.UIThread.Post(() => _viewModel.Apply(snapshot));
            _monitor.ErrorOccurred += message => Dispatcher.UIThread.Post(() => _viewModel.ShowError(message));

            desktop.Exit += OnDesktopExit;

            _monitor.Start();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Initializes the tray icon.
    /// </summary>
    private void InitializeTrayIcon()
    {
        ((NativeMenuItem)Resources["SettingsTrayItem"]).Command = _viewModel.OpenSettingsCommand;
        ((NativeMenuItem)Resources["HideShowTrayItem"]).Command = _viewModel.ToggleWindowVisibilityCommand;
        ((NativeMenuItem)Resources["ExitTrayItem"]).Command = _viewModel.ExitCommand;

        _mainWindow.PropertyChanged += OnMainWindowPropertyChanged;
        UpdateTrayWindowHeader();

        TrayIcon.GetIcons(this)[0].IsVisible = _settings.ShowTrayIcon;
    }

    /// <summary>
    /// Updates the tray menu when the main window visibility changes.
    /// </summary>
    /// <param name="sender">The main window.</param>
    /// <param name="e">The changed property and its values.</param>
    private void OnMainWindowPropertyChanged(object sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Visual.IsVisibleProperty)
        {
            UpdateTrayWindowHeader();
        }
    }

    /// <summary>
    /// Sets the localized tray action for the current main window visibility.
    /// </summary>
    private void UpdateTrayWindowHeader()
    {
        var item = (NativeMenuItem)Resources["HideShowTrayItem"];
        item.Header = _mainWindow.IsVisible ? LanguageResources.TrayHide : LanguageResources.TrayShow;
    }

    /// <summary>
    /// Shows the main window when two tray clicks occur within the system double-click interval.
    /// </summary>
    /// <param name="sender">The clicked tray icon.</param>
    /// <param name="e">The click event data.</param>
    private void OnTrayIconClicked(object sender, EventArgs e)
    {
        var timestamp = Stopwatch.GetTimestamp();
        var interval = PlatformSettings.GetDoubleTapTime(PointerType.Mouse);

        if (_firstTrayClickTimestamp is not long firstClick || Stopwatch.GetElapsedTime(firstClick, timestamp) > interval)
        {
            _firstTrayClickTimestamp = timestamp;
            return;
        }

        _firstTrayClickTimestamp = null;
        ShowMainWindow();
    }

    /// <summary>
    /// Unsubscribes the opening handler and minimizes the window.
    /// </summary>
    /// <param name="sender">The window that opened.</param>
    /// <param name="e">The event data.</param>
    private static void MinimizeOpenedWindow(object sender, EventArgs e)
    {
        var window = (Window)sender;
        window.Opened -= MinimizeOpenedWindow;
        window.WindowState = WindowState.Minimized;
    }

    /// <summary>
    /// Waits for the sensor monitor to close its session and saves pending tree expansion states.
    /// </summary>
    /// <param name="sender">The desktop application lifetime.</param>
    /// <param name="e">The desktop exit event data.</param>
    private void OnDesktopExit(object sender, ControlledApplicationLifetimeExitEventArgs e)
    {
        _mainWindow.PropertyChanged -= OnMainWindowPropertyChanged;

        TrayIcon.SetIcons(this, null);

        try
        {
            _monitor.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            Trace.TraceError("Could not close the sensor monitor: {0}", exception);
        }

        SaveExpansionState();
    }

    /// <inheritdoc/>
    void IAppExitService.Exit()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.TryShutdown();
        }
    }

    /// <inheritdoc/>
    void IWindowVisibilityService.ToggleWindowVisibility()
    {
        if (_mainWindow.IsVisible)
        {
            _mainWindow.Hide();
        }
        else
        {
            ShowMainWindow();
        }
    }

    /// <summary>
    /// Restores a minimized main window. Shows the window if hidden and activates it.
    /// </summary>
    private void ShowMainWindow()
    {
        if (_mainWindow.WindowState == WindowState.Minimized)
        {
            _mainWindow.WindowState = WindowState.Normal;
        }

        if (!_mainWindow.IsVisible)
        {
            _mainWindow.Show();
        }

        _mainWindow.Activate();
    }

    /// <inheritdoc/>
    async Task ISettingsDialogService.ShowAsync()
    {
        bool isStartupSupported = _startupService.IsSupported;

        if (isStartupSupported)
        {
            try
            {
                StartupRegistration registration = _startupService.GetRegistration();

                _settings = _settings with
                {
                    StartAtLogin = registration.IsEnabled,
                    StartupPriority = registration.Priority ?? _settings.StartupPriority
                };
            }
            catch (Exception exception)
            {
                isStartupSupported = false;
                Trace.TraceError("Could not read the desktop sign-in entry: {0}", exception);
            }
        }

        _settingsViewModel = new SettingsWindowViewModel(_settings, Global.FontManager, this, isStartupSupported);

        try
        {
            ShowMainWindow();

            await new SettingsWindow(_settingsViewModel).ShowDialog(_mainWindow);
        }
        finally
        {
            _settingsViewModel = null;
        }
    }

    /// <inheritdoc/>
    async Task IAppSettingsService.ApplyAsync(AppSettings updatedSettings)
    {
        var previousMonitorOptions = _settings.ToSensorMonitorOptions();
        var updatedMonitorOptions = updatedSettings.ToSensorMonitorOptions();

        // Save changed options for the next launch when the polling task has stopped.
        bool monitorOptionsApplied = previousMonitorOptions != updatedMonitorOptions &&
                                     await _monitor.TryApplyOptionsAsync(updatedMonitorOptions);

        // Use the current tree state in the settings being saved.
        updatedSettings = updatedSettings with { ExpandedNodes = _settings.ExpandedNodes };

        bool startupEnabledChanged = updatedSettings.StartAtLogin != _settings.StartAtLogin;
        bool startupPriorityChanged = updatedSettings.StartAtLogin && updatedSettings.StartupPriority != _settings.StartupPriority;
        bool settingsSaved = false;

        try
        {
            _settingsStore.Save(updatedSettings);
            settingsSaved = true;

            if (startupEnabledChanged)
                _startupService.SetEnabled(updatedSettings.StartAtLogin, updatedSettings.StartupPriority);
            else if (startupPriorityChanged)
                _startupService.UpdatePriority(updatedSettings.StartupPriority);
        }
        catch (Exception applyError) when (settingsSaved || monitorOptionsApplied)
        {
            List<Exception> errors = [applyError];

            // Restore the previous settings if changing the sign-in entry failed.
            if (settingsSaved)
            {
                try
                {
                    _settingsStore.Save(_settings);
                }
                catch (Exception restoreError)
                {
                    errors.Add(restoreError);
                }
            }

            // Restore the previous monitor options if they were applied.
            if (monitorOptionsApplied)
            {
                try
                {
                    await _monitor.TryApplyOptionsAsync(previousMonitorOptions);
                }
                catch (Exception restoreError)
                {
                    errors.Add(restoreError);
                }
            }

            if (errors.Count > 1)
                throw new AggregateException(errors);

            throw;
        }

        _settings = updatedSettings;
        _expansionSaveTimer.Stop();
        _expansionChanged = false;

        ApplyLanguage(_settings.Language);
        ApplyAppearance(_settings);
        _viewModel.ApplySettings(_settings);

        _firstTrayClickTimestamp = null;
        TrayIcon.GetIcons(this)[0].IsVisible = _settings.ShowTrayIcon;
    }

    /// <summary>
    /// Sets the application culture when it changes.
    /// Notifies the active view models of the language change.
    /// </summary>
    /// <param name="language">The requested culture name. Unsupported values select the default culture.</param>
    private void ApplyLanguage(string language)
    {
        string cultureName = AppCulture.Normalize(language);

        if (_currentCultureName == cultureName)
            return;

        AppCulture.SetCurrent(cultureName);
        UpdateLocalizedResources(cultureName);
        _currentCultureName = cultureName;

        if (_mainWindow != null)
        {
            UpdateTrayWindowHeader();
        }

        _viewModel?.RefreshLocalization();
        _settingsViewModel?.RefreshLocalization();
    }

    /// <summary>
    /// Replaces the localized resource dictionary with the default strings and the requested translations.
    /// </summary>
    /// <param name="cultureName">The name of the culture to load.</param>
    private void UpdateLocalizedResources(string cultureName)
    {
        ResourceDictionary translations = new();
        CopyTranslations(translations, AppCulture.DefaultName);

        if (cultureName != AppCulture.DefaultName)
            CopyTranslations(translations, cultureName);

        if (_localizedResources != null)
            Resources.MergedDictionaries.Remove(_localizedResources);

        Resources.MergedDictionaries.Add(translations);
        _localizedResources = translations;
    }

    /// <summary>
    /// Assigns the string resources for a culture to the target dictionary.
    /// </summary>
    /// <param name="translations">The dictionary to populate. Matching keys are overwritten.</param>
    /// <param name="cultureName">The name of the culture to load.</param>
    private static void CopyTranslations(ResourceDictionary translations, string cultureName)
    {
        CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);

        // Copy each string entry from the culture's resource set into the dictionary.
        foreach (DictionaryEntry resource in LanguageResources.ResourceManager.GetResourceSet(culture, true, true))
        {
            if (resource.Value is string text)
                translations[resource.Key] = text;
        }
    }

    /// <summary>
    /// Applies the theme and font preferences.
    /// </summary>
    /// <param name="settings">The settings that supply the appearance preferences.</param>
    private void ApplyAppearance(AppSettings settings)
    {
        RequestedThemeVariant = settings.Theme switch
        {
            AppTheme.Light => ThemeVariant.Light,
            AppTheme.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };

        Global.FontManager.GlobalFontFamily = settings.FontFamily;
        Global.FontManager.GlobalFontSize = settings.FontSize;
    }

    /// <summary>
    /// Records a node's expansion state. Restarts the timer for saving the settings.
    /// </summary>
    /// <param name="nodeId">The identifier of the changed node.</param>
    /// <param name="isExpanded">Whether the node is expanded.</param>
    private void RememberExpansion(string nodeId, bool isExpanded)
    {
        _settings.ExpandedNodes[nodeId] = isExpanded;
        _expansionChanged = true;

        _expansionSaveTimer.Stop();
        _expansionSaveTimer.Start();
    }

    /// <summary>
    /// Stops the save timer. Writes the settings if they contain unsaved expansion states.
    /// Logs file access errors.
    /// </summary>
    private void SaveExpansionState()
    {
        _expansionSaveTimer.Stop();

        if (!_expansionChanged)
            return;

        try
        {
            _settingsStore.Save(_settings);
            _expansionChanged = false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceError("Could not save the hardware tree state: {0}", exception);
        }
    }
}
