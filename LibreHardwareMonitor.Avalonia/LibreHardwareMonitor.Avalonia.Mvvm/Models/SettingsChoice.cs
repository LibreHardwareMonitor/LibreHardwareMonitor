// SPDX-License-Identifier: MPL-2.0

using CommunityToolkit.Mvvm.ComponentModel;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// Pairs a settings value with a label provider.
/// </summary>
/// <param name="value">The value associated with the choice.</param>
/// <param name="getLabel">The function that supplies the current label.</param>
public sealed class SettingsChoice(object value, Func<string> getLabel) : ObservableObject
{
    /// <summary>
    /// Gets the value associated with the choice.
    /// </summary>
    public object Value { get; } = value;

    /// <summary>
    /// Gets the label returned by the label provider.
    /// </summary>
    public string Label => getLabel();

    /// <summary>
    /// Raises the property change notification for the label.
    /// </summary>
    internal void RefreshLabel() => OnPropertyChanged(nameof(Label));
}
