// SPDX-License-Identifier: MPL-2.0

using BlackSharp.MVVM.ComponentModel;
using BlackSharp.UI.Avalonia.Global;
using LibreHardwareMonitor.Avalonia.Mvvm.Services;

namespace LibreHardwareMonitor.Avalonia.UI.Services;

/// <summary>
/// Provides the font service implementation.
/// </summary>
public sealed class FontService : ViewModelBase, IFontService
{
    /// <inheritdoc/>
    public string GlobalFontFamily
    {
        get => GlobalFontSettings.Current.FontFamily.Name;
        set
        {
            var fontFamily = GlobalFontSettings.ResolveFontFamily(value);

            if (GlobalFontSettings.Current.FontFamily == fontFamily)
                return;

            GlobalFontSettings.Current.FontFamily = fontFamily;
            OnPropertyChanged(nameof(GlobalFontFamily));
        }
    }

    /// <inheritdoc/>
    public double GlobalFontSize
    {
        get => GlobalFontSettings.Current.FontSize;
        set
        {
            double previousSize = GlobalFontSettings.Current.FontSize;
            GlobalFontSettings.Current.FontSize = value;

            if (GlobalFontSettings.Current.FontSize != previousSize)
                OnPropertyChanged(nameof(GlobalFontSize));
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> GetSystemFontFamilies()
    {
        return GlobalFontSettings.GetSystemFontFamilies();
    }
}
