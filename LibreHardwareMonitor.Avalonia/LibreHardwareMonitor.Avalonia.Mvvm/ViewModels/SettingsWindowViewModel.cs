// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreHardwareMonitor.Avalonia.Localization.Services;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Services;
using LibreHardwareMonitor.KernelDriver;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// Holds the editable settings draft. Sends confirmed changes to the settings service.
/// </summary>
public sealed partial class SettingsWindowViewModel : ObservableObject
{
    /// <summary>
    /// The service that receives confirmed settings.
    /// </summary>
    private readonly IAppSettingsService _settingsService;

    /// <summary>
    /// The registered choices whose labels can be refreshed.
    /// </summary>
    private readonly List<SettingsChoice> _choices = [];

    /// <summary>
    /// The current draft settings.
    /// </summary>
    private AppSettings _draft;

    /// <summary>
    /// Gets or sets whether the settings submission is in progress.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ApplyCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
    private bool _isBusy;

    /// <summary>
    /// Gets or sets the latest validation or submission error. A null value indicates that no error is present.
    /// </summary>
    [ObservableProperty]
    private string _errorMessage;

    /// <summary>
    /// Gets or sets the selected category choice.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGeneralSelected))]
    [NotifyPropertyChangedFor(nameof(IsDisplaySelected))]
    [NotifyPropertyChangedFor(nameof(IsMonitoringSelected))]
    [NotifyPropertyChangedFor(nameof(IsHardwareSelected))]
    private SettingsChoice _selectedCategory;

    /// <summary>
    /// Initializes the draft with the supplied settings. Builds the choices and selects the initial category.
    /// </summary>
    /// <param name="initial">The application settings to edit.</param>
    /// <param name="fonts">The source of the installed font families and current font family.</param>
    /// <param name="settingsService">The service that receives confirmed settings.</param>
    /// <param name="isStartupSupported">Whether the platform supports launching the application at sign-in.</param>
    public SettingsWindowViewModel(AppSettings initial, IFontService fonts, IAppSettingsService settingsService,
        bool isStartupSupported)
    {
        _settingsService = settingsService;
        IsStartupSupported = isStartupSupported;

        string resolvedFont = fonts.GlobalFontFamily;

        string[] fontFamilies = fonts.GetSystemFontFamilies()
            .Append(resolvedFont)
            .Where(font => !string.IsNullOrWhiteSpace(font))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        // Select the saved font if it is available. Fall back to the resolved font or the first available family.
        string fontFamily = fontFamilies.FirstOrDefault(font => string.Equals(font, initial.FontFamily, StringComparison.OrdinalIgnoreCase))
            ?? fontFamilies.FirstOrDefault(font => string.Equals(font, resolvedFont, StringComparison.OrdinalIgnoreCase))
            ?? fontFamilies.FirstOrDefault()
            ?? string.Empty;

        bool supportsPawnIo = Software.OperatingSystem.IsWindows8OrGreater;

        _draft = initial with
        {
            FontFamily = fontFamily,
            HardwareDriver = supportsPawnIo ? initial.HardwareDriver : HardwareDriverKind.Hawk
        };

        // Initialize category choices and select the first category.
        Categories = CreateChoices(Enum.GetValues<SettingsCategory>(), GetCategoryLabel);
        _selectedCategory = Categories[0];

        StartupPriorityOptions = CreateChoices(Enum.GetValues<StartupPriority>(), priority => priority switch
        {
            StartupPriority.Low => LanguageResources.SettingsStartupPriorityLow,
            StartupPriority.High => LanguageResources.SettingsStartupPriorityHigh,
            _ => LanguageResources.SettingsStartupPriorityNormal
        });

        Languages = CreateChoices(AppCulture.SupportedCultureNames, language => language switch
        {
            "en-US" => "English",
            "de-DE" => "Deutsch",
            _ => CultureInfo.GetCultureInfo(language).NativeName
        });

        ThemeOptions = CreateChoices(Enum.GetValues<AppTheme>(), theme => theme switch
        {
            AppTheme.Light => LanguageResources.SettingsLight,
            AppTheme.Dark => LanguageResources.SettingsDark,
            _ => LanguageResources.SettingsSystem
        });

        FontFamilies = CreateChoices(fontFamilies, font => font);

        TemperatureOptions = CreateChoices(Enum.GetValues<TemperatureUnit>(), unit => unit switch
        {
            TemperatureUnit.Celsius => LanguageResources.SettingsCelsius,
            TemperatureUnit.Fahrenheit => LanguageResources.SettingsFahrenheit,
            _ => throw new ArgumentOutOfRangeException(nameof(unit))
        });

        // Format polling intervals in milliseconds or seconds. Format longer history periods in minutes or hours.
        UpdateIntervals = CreateChoices(AppSettingsChoices.UpdateIntervals, milliseconds => milliseconds < 1000
            ? $"{milliseconds} ms"
            : FormatDuration(milliseconds / 1000.0));

        HistoryLengths = CreateChoices(AppSettingsChoices.HistoryLengths, seconds => FormatDuration(seconds));

        SmartUpdateCycles = CreateChoices(AppSettingsChoices.SmartUpdateCycles, cycles => cycles == 1
            ? LanguageResources.SettingsSmartEveryCycle
            : string.Format(CultureInfo.CurrentCulture, LanguageResources.SettingsSmartEveryCycles, cycles));

        HardwareDriverKind[] hardwareDrivers = supportsPawnIo ? Enum.GetValues<HardwareDriverKind>() : [HardwareDriverKind.Hawk];
        HardwareDriverOptions = CreateChoices(hardwareDrivers, driver =>
            driver == HardwareDriverKind.PawnIo ? "PawnIO" : "HAWK");
    }

    /// <summary>
    /// Occurs when saving succeeds or the draft is canceled.
    /// </summary>
    public event Action CloseRequested;

    /// <summary>
    /// Gets the available settings categories.
    /// </summary>
    public IReadOnlyList<SettingsChoice> Categories { get; }

    /// <summary>
    /// Gets the process priority choices for automatic startup.
    /// </summary>
    public IReadOnlyList<SettingsChoice> StartupPriorityOptions { get; }

    /// <summary>
    /// Gets the supported application languages with their native labels.
    /// </summary>
    public IReadOnlyList<SettingsChoice> Languages { get; }

    /// <summary>
    /// Gets the available theme choices.
    /// </summary>
    public IReadOnlyList<SettingsChoice> ThemeOptions { get; }

    /// <summary>
    /// Gets the installed font family choices plus the resolved family.
    /// </summary>
    public IReadOnlyList<SettingsChoice> FontFamilies { get; }

    /// <summary>
    /// Gets the available temperature unit choices.
    /// </summary>
    public IReadOnlyList<SettingsChoice> TemperatureOptions { get; }

    /// <summary>
    /// Gets the supported sensor polling intervals. Each value is in milliseconds.
    /// </summary>
    public IReadOnlyList<SettingsChoice> UpdateIntervals { get; }

    /// <summary>
    /// Gets the supported sensor history retention periods. Each value is in seconds.
    /// </summary>
    public IReadOnlyList<SettingsChoice> HistoryLengths { get; }

    /// <summary>
    /// Gets the supported polling cycle counts between storage S.M.A.R.T. updates.
    /// </summary>
    public IReadOnlyList<SettingsChoice> SmartUpdateCycles { get; }

    /// <summary>
    /// Gets the hardware driver choices.
    /// </summary>
    public IReadOnlyList<SettingsChoice> HardwareDriverOptions { get; }

    /// <summary>
    /// Gets whether the General category is selected.
    /// </summary>
    public bool IsGeneralSelected => CurrentCategory == SettingsCategory.General;

    /// <summary>
    /// Gets whether the Display category is selected.
    /// </summary>
    public bool IsDisplaySelected => CurrentCategory == SettingsCategory.Display;

    /// <summary>
    /// Gets whether the Monitoring category is selected.
    /// </summary>
    public bool IsMonitoringSelected => CurrentCategory == SettingsCategory.Monitoring;

    /// <summary>
    /// Gets whether the Hardware category is selected.
    /// </summary>
    public bool IsHardwareSelected => CurrentCategory == SettingsCategory.Hardware;

    /// <summary>
    /// Gets whether the application is running on Windows.
    /// </summary>
    public bool ShowWindowsDriverSettings => Software.OperatingSystem.IsWindows8OrGreater;

    /// <summary>
    /// Gets the selected category. Falls back to General if the selection has no category value.
    /// </summary>
    private SettingsCategory CurrentCategory => SelectedCategory?.Value is SettingsCategory category ? category : SettingsCategory.General;

    /// <summary>
    /// Gets or sets the selected application language choice.
    /// The getter returns <see langword="null"/> if no choice matches. The setter accepts a choice with a culture name.
    /// </summary>
    public SettingsChoice SelectedLanguageChoice
    {
        get => FindChoice(Languages, Language);

        set
        {
            if (value?.Value is string selected)
            {
                Language = selected;
            }
        }
    }

    /// <summary>
    /// Gets or sets the draft application culture. Unsupported culture names resolve to English.
    /// </summary>
    public string Language
    {
        get => _draft.Language;
        set => UpdateDraft(_draft with { Language = AppCulture.Normalize(value) }, nameof(SelectedLanguageChoice));
    }

    /// <summary>
    /// Gets or sets the selected theme choice.
    /// The getter returns <see langword="null"/> if no choice matches. The setter accepts a choice with a theme value.
    /// </summary>
    public SettingsChoice SelectedThemeChoice
    {
        get => FindChoice(ThemeOptions, Theme);

        set
        {
            if (value?.Value is AppTheme selected)
            {
                Theme = selected;
            }
        }
    }

    /// <summary>
    /// Gets or sets the application's theme preference.
    /// </summary>
    public AppTheme Theme
    {
        get => _draft.Theme;
        set => UpdateDraft(_draft with { Theme = value }, nameof(SelectedThemeChoice));
    }

    /// <summary>
    /// Gets or sets the selected font family choice.
    /// The getter returns <see langword="null"/> if no choice matches. The setter accepts a choice with a family name.
    /// </summary>
    public SettingsChoice SelectedFontFamilyChoice
    {
        get => FindChoice(FontFamilies, FontFamily);

        set
        {
            if (value?.Value is string selected)
            {
                FontFamily = selected;
            }
        }
    }

    /// <summary>
    /// Gets or sets the draft font family name. A null assignment stores an empty name.
    /// </summary>
    public string FontFamily
    {
        get => _draft.FontFamily;
        set => UpdateDraft(_draft with { FontFamily = value ?? string.Empty }, nameof(SelectedFontFamilyChoice));
    }

    /// <summary>
    /// Gets or sets the draft font size in device-independent units.
    /// </summary>
    public double FontSize
    {
        get => _draft.FontSize;
        set => UpdateDraft(_draft with { FontSize = value });
    }

    /// <summary>
    /// Gets or sets the selected temperature unit choice.
    /// The getter returns <see langword="null"/> if no choice matches. The setter accepts a choice with a temperature unit.
    /// </summary>
    public SettingsChoice SelectedTemperatureChoice
    {
        get => FindChoice(TemperatureOptions, TemperatureUnit);

        set
        {
            if (value?.Value is TemperatureUnit selected)
            {
                TemperatureUnit = selected;
            }
        }
    }

    /// <summary>
    /// Gets or sets the preferred temperature unit.
    /// </summary>
    public TemperatureUnit TemperatureUnit
    {
        get => _draft.TemperatureUnit;
        set => UpdateDraft(_draft with { TemperatureUnit = value }, nameof(SelectedTemperatureChoice));
    }

    /// <summary>
    /// Gets or sets whether the sensor list includes hidden sensors.
    /// </summary>
    public bool ShowHiddenSensors
    {
        get => _draft.ShowHiddenSensors;
        set => UpdateDraft(_draft with { ShowHiddenSensors = value });
    }

    /// <summary>
    /// Gets or sets whether the sensor list shows the current value column.
    /// </summary>
    public bool ShowValueColumn
    {
        get => _draft.ShowValueColumn;
        set => UpdateDraft(_draft with { ShowValueColumn = value });
    }

    /// <summary>
    /// Gets or sets whether the sensor list shows the minimum value column.
    /// </summary>
    public bool ShowMinColumn
    {
        get => _draft.ShowMinColumn;
        set => UpdateDraft(_draft with { ShowMinColumn = value });
    }

    /// <summary>
    /// Gets or sets whether the sensor list shows the maximum value column.
    /// </summary>
    public bool ShowMaxColumn
    {
        get => _draft.ShowMaxColumn;
        set => UpdateDraft(_draft with { ShowMaxColumn = value });
    }

    /// <summary>
    /// Gets or sets the selected sensor polling interval choice.
    /// The getter returns <see langword="null"/> if no choice matches. The setter accepts a choice with a millisecond count.
    /// </summary>
    public SettingsChoice SelectedUpdateIntervalChoice
    {
        get => FindChoice(UpdateIntervals, UpdateIntervalMilliseconds);

        set
        {
            if (value?.Value is int selected)
            {
                UpdateIntervalMilliseconds = selected;
            }
        }
    }

    /// <summary>
    /// Gets or sets the time between sensor polling cycles in milliseconds.
    /// </summary>
    public int UpdateIntervalMilliseconds
    {
        get => _draft.UpdateIntervalMilliseconds;
        set => UpdateDraft(_draft with { UpdateIntervalMilliseconds = value }, nameof(SelectedUpdateIntervalChoice));
    }

    /// <summary>
    /// Gets or sets the selected sensor history retention period choice.
    /// The getter returns <see langword="null"/> if no choice matches. The setter accepts a choice with a second count.
    /// </summary>
    public SettingsChoice SelectedHistoryChoice
    {
        get => FindChoice(HistoryLengths, HistorySeconds);

        set
        {
            if (value?.Value is int selected)
            {
                HistorySeconds = selected;
            }
        }
    }

    /// <summary>
    /// Gets or sets the retention period for sensor readings in seconds.
    /// </summary>
    public int HistorySeconds
    {
        get => _draft.HistorySeconds;
        set => UpdateDraft(_draft with { HistorySeconds = value }, nameof(SelectedHistoryChoice));
    }

    /// <summary>
    /// Gets or sets the selected storage S.M.A.R.T. cadence choice.
    /// The getter returns <see langword="null"/> if no choice matches. The setter accepts a choice with a polling cycle count.
    /// </summary>
    public SettingsChoice SelectedSmartUpdateCycleChoice
    {
        get => FindChoice(SmartUpdateCycles, SmartUpdateCycleCount);

        set
        {
            if (value?.Value is uint selected)
            {
                SmartUpdateCycleCount = selected;
            }
        }
    }

    /// <summary>
    /// Gets or sets the number of polling cycles between storage S.M.A.R.T. updates.
    /// </summary>
    public uint SmartUpdateCycleCount
    {
        get => _draft.SmartUpdateCycleCount;
        set => UpdateDraft(_draft with { SmartUpdateCycleCount = value }, nameof(SelectedSmartUpdateCycleChoice));
    }

    /// <summary>
    /// Gets or sets the selected hardware driver choice.
    /// The getter returns <see langword="null"/> if no choice matches. The setter accepts a choice with a driver value.
    /// </summary>
    public SettingsChoice SelectedHardwareDriverChoice
    {
        get => FindChoice(HardwareDriverOptions, HardwareDriver);

        set
        {
            if (value?.Value is HardwareDriverKind selected)
            {
                HardwareDriver = selected;
            }
        }
    }

    /// <summary>
    /// Gets or sets the configured hardware driver.
    /// </summary>
    public HardwareDriverKind HardwareDriver
    {
        get => _draft.HardwareDriver;
        set => UpdateDraft(_draft with { HardwareDriver = value }, nameof(SelectedHardwareDriverChoice));
    }

    /// <summary>
    /// Gets or sets whether motherboard monitoring is enabled.
    /// </summary>
    public bool EnableMotherboard
    {
        get => _draft.EnableMotherboard;
        set => UpdateDraft(_draft with { EnableMotherboard = value });
    }

    /// <summary>
    /// Gets or sets whether processor monitoring is enabled.
    /// </summary>
    public bool EnableCpu
    {
        get => _draft.EnableCpu;
        set => UpdateDraft(_draft with { EnableCpu = value });
    }

    /// <summary>
    /// Gets or sets whether memory monitoring is enabled.
    /// </summary>
    public bool EnableMemory
    {
        get => _draft.EnableMemory;
        set => UpdateDraft(_draft with { EnableMemory = value });
    }

    /// <summary>
    /// Gets or sets whether graphics adapter monitoring is enabled.
    /// </summary>
    public bool EnableGpu
    {
        get => _draft.EnableGpu;
        set => UpdateDraft(_draft with { EnableGpu = value });
    }

    /// <summary>
    /// Gets or sets whether power meter monitoring is enabled.
    /// </summary>
    public bool EnablePowerMonitor
    {
        get => _draft.EnablePowerMonitor;
        set => UpdateDraft(_draft with { EnablePowerMonitor = value });
    }

    /// <summary>
    /// Gets or sets whether fan controller monitoring is enabled.
    /// </summary>
    public bool EnableController
    {
        get => _draft.EnableController;
        set => UpdateDraft(_draft with { EnableController = value });
    }

    /// <summary>
    /// Gets or sets whether storage device monitoring is enabled.
    /// </summary>
    public bool EnableStorage
    {
        get => _draft.EnableStorage;
        set => UpdateDraft(_draft with { EnableStorage = value });
    }

    /// <summary>
    /// Gets or sets whether network adapter monitoring is enabled.
    /// </summary>
    public bool EnableNetwork
    {
        get => _draft.EnableNetwork;
        set => UpdateDraft(_draft with { EnableNetwork = value });
    }

    /// <summary>
    /// Gets or sets whether power supply monitoring is enabled.
    /// </summary>
    public bool EnablePsu
    {
        get => _draft.EnablePsu;
        set => UpdateDraft(_draft with { EnablePsu = value });
    }

    /// <summary>
    /// Gets or sets whether battery monitoring is enabled.
    /// </summary>
    public bool EnableBattery
    {
        get => _draft.EnableBattery;
        set => UpdateDraft(_draft with { EnableBattery = value });
    }

    /// <summary>
    /// Gets or sets whether USB devices are excluded from storage monitoring.
    /// </summary>
    public bool ExcludeUsbDevices
    {
        get => _draft.ExcludeUsbDevices;
        set => UpdateDraft(_draft with { ExcludeUsbDevices = value });
    }

    /// <summary>
    /// Gets or sets whether storage monitoring may wake sleeping drives.
    /// </summary>
    public bool ForceDriveWakeup
    {
        get => _draft.ForceDriveWakeup;
        set => UpdateDraft(_draft with { ForceDriveWakeup = value });
    }

    /// <summary>
    /// Gets or sets the preference for starting with the main window minimized.
    /// </summary>
    public bool StartMinimized
    {
        get => _draft.StartMinimized;
        set => UpdateDraft(_draft with { StartMinimized = value });
    }

    /// <summary>
    /// Gets or sets the preference for minimizing the main window on a user-initiated close request.
    /// </summary>
    public bool MinimizeOnClose
    {
        get => _draft.MinimizeOnClose;
        set => UpdateDraft(_draft with { MinimizeOnClose = value });
    }

    /// <summary>
    /// Gets or sets the draft sign-in preference on supported desktops. Returns false when startup registration is unavailable.
    /// </summary>
    public bool StartAtLogin
    {
        get => IsStartupSupported && _draft.StartAtLogin;

        set
        {
            if (IsStartupSupported)
                UpdateDraft(_draft with { StartAtLogin = value }, nameof(IsStartupPriorityEnabled));
        }
    }

    /// <summary>
    /// Gets whether the platform supports launching the application at sign-in.
    /// </summary>
    public bool IsStartupSupported { get; }

    /// <summary>
    /// Gets the translated tooltip for the automatic startup option.
    /// </summary>
    public string StartAtLoginToolTip => IsStartupSupported
        ? LanguageResources.SettingsStartAtLoginToolTip
        : LanguageResources.SettingsStartAtLoginUnavailableToolTip;

    /// <summary>
    /// Gets whether automatic startup is supported and selected in the draft.
    /// </summary>
    public bool IsStartupPriorityEnabled => StartAtLogin;

    /// <summary>
    /// Gets the choice matching the draft priority. Returns <see langword="null"/> when no choice matches.
    /// The setter accepts a priority choice when automatic startup is enabled.
    /// </summary>
    public SettingsChoice SelectedStartupPriorityChoice
    {
        get => FindChoice(StartupPriorityOptions, _draft.StartupPriority);

        set
        {
            if (IsStartupPriorityEnabled && value?.Value is StartupPriority priority)
                UpdateDraft(_draft with { StartupPriority = priority });
        }
    }

    /// <summary>
    /// Raises property change notifications for the choice labels and the startup tooltip.
    /// </summary>
    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(StartAtLoginToolTip));

        // Raise the label change notification for each registered choice.
        foreach (SettingsChoice choice in _choices)
        {
            choice.RefreshLabel();
        }
    }

    /// <summary>
    /// Builds and registers a choice for each supplied value.
    /// </summary>
    /// <typeparam name="T">The type of the choice value.</typeparam>
    /// <param name="values">The values to expose as choices.</param>
    /// <param name="format">The function that formats a label for a value.</param>
    /// <returns>The choices in the supplied order.</returns>
    private IReadOnlyList<SettingsChoice> CreateChoices<T>(IEnumerable<T> values, Func<T, string> format)
    {
        SettingsChoice[] choices = values.Select(value => new SettingsChoice(value, () => format(value))).ToArray();
        _choices.AddRange(choices);

        return choices;
    }

    /// <summary>
    /// Looks up the localized label for a category.
    /// </summary>
    /// <param name="category">The category to label.</param>
    /// <returns>The localized category label.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The category is undefined.</exception>
    private static string GetCategoryLabel(SettingsCategory category) => category switch
    {
        SettingsCategory.General => LanguageResources.SettingsGeneral,
        SettingsCategory.Display => LanguageResources.SettingsDisplay,
        SettingsCategory.Monitoring => LanguageResources.SettingsMonitoring,
        SettingsCategory.Hardware => LanguageResources.SettingsHardware,
        _ => throw new ArgumentOutOfRangeException(nameof(category))
    };

    /// <summary>
    /// Formats a duration as a value with its unit.
    /// </summary>
    /// <param name="seconds">The duration in seconds.</param>
    /// <returns>The duration in seconds, minutes, or hours.</returns>
    private static string FormatDuration(double seconds) => seconds switch
    {
        >= 3600 => $"{seconds / 3600:g} h",
        >= 60 => $"{seconds / 60:g} min",
        _ => $"{seconds:g} s"
    };

    /// <summary>
    /// Finds the first choice that equals the requested value.
    /// </summary>
    /// <param name="choices">The choices to search.</param>
    /// <param name="value">The value to match.</param>
    /// <returns>The matching choice or <see langword="null"/> if there is no match.</returns>
    private static SettingsChoice FindChoice(IReadOnlyList<SettingsChoice> choices, object value) =>
        choices.FirstOrDefault(choice => Equals(choice.Value, value));

    /// <summary>
    /// Replaces the draft and raises property change notifications if it changed.
    /// </summary>
    /// <param name="settings">The updated draft.</param>
    /// <param name="relatedPropertyName">An additional property to notify. A null value omits the additional notification.</param>
    /// <param name="propertyName">The changed property. The compiler supplies the caller name by default.</param>
    private void UpdateDraft(AppSettings settings, string relatedPropertyName = null, [CallerMemberName] string propertyName = null)
    {
        if (SetProperty(ref _draft, settings, propertyName) && relatedPropertyName != null)
        {
            OnPropertyChanged(relatedPropertyName);
        }
    }

    /// <summary>
    /// Checks whether draft commands can run.
    /// </summary>
    /// <returns><see langword="true"/> when no settings submission is active.</returns>
    private bool CanEdit() => !IsBusy;

    /// <summary>
    /// Submits the draft with the dialog left open.
    /// </summary>
    /// <returns>A task that completes when the submission attempt finishes.</returns>
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private Task ApplyAsync() => CommitAsync(false);

    /// <summary>
    /// Submits the draft and requests closure on success.
    /// </summary>
    /// <returns>A task that completes when the submission attempt finishes.</returns>
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private Task SaveAsync() => CommitAsync(true);

    /// <summary>
    /// Requests dialog closure.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void Cancel() => CloseRequested?.Invoke();

    /// <summary>
    /// Submits the draft to the settings service and validates it.
    /// </summary>
    /// <param name="close">Whether a successful submission requests closure.</param>
    /// <returns>A task that completes when the submission attempt finishes.</returns>
    private async Task CommitAsync(bool close)
    {
        AppSettings settings = _draft;
        ErrorMessage = AppSettingsChoices.IsValidFontSize(settings.FontSize) ? null : LanguageResources.SettingsValidationFontSize;

        if (ErrorMessage is not null)
        {
            return;
        }

        try
        {
            // Disable editing when the submission is still pending.
            Task submission = _settingsService.ApplyAsync(settings);

            if (!submission.IsCompleted)
                IsBusy = true;

            await submission;

            SetProperty(ref _draft, settings, string.Empty);
        }
        catch (Exception exception)
        {
            ErrorMessage = string.Format(CultureInfo.CurrentCulture, LanguageResources.SettingsSaveErrorFormat, exception.Message);
            return;
        }
        finally
        {
            IsBusy = false;
        }

        if (close)
        {
            CloseRequested?.Invoke();
        }
    }
}
