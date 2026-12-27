// SPDX-License-Identifier: MPL-2.0

using LibreHardwareMonitor.Avalonia.Localization.Services;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

namespace LibreHardwareMonitor.Avalonia.UI.MockData;

/// <summary>
/// Provides sample settings for the XAML designer.
/// </summary>
public static class SettingsWindowDesignData
{
    /// <summary>
    /// Gets the sample settings view model with the Display category selected.
    /// </summary>
    public static SettingsWindowViewModel SettingsWindow { get; } = CreateSettingsWindow();

    /// <summary>
    /// Creates a settings draft with sample display preferences and design services.
    /// </summary>
    /// <returns>The view model with the Display category selected.</returns>
    private static SettingsWindowViewModel CreateSettingsWindow()
    {
        AppSettings settings = new()
        {
            Language = AppCulture.DefaultName,
            FontFamily = "Segoe UI",
            FontSize = 12,
            ShowHiddenSensors = true,
            ShowMinColumn = false
        };

        SettingsWindowViewModel viewModel = new(settings, new MockFontService(), new MockAppSettingsService(), isStartupSupported: true);
        viewModel.SelectedCategory = viewModel.Categories.First(choice => Equals(choice.Value, SettingsCategory.Display));

        return viewModel;
    }
}
