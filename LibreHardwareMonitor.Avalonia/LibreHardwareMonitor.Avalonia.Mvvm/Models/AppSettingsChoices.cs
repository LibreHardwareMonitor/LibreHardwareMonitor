// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// Defines the supported settings values.
/// </summary>
internal static class AppSettingsChoices
{
    /// <summary>
    /// Gets the supported sensor polling intervals in milliseconds.
    /// </summary>
    public static IReadOnlyList<int> UpdateIntervals { get; } = Array.AsReadOnly(new[] { 250, 500, 1000, 2000, 5000, 10000 });

    /// <summary>
    /// Gets the supported sensor history retention periods in seconds.
    /// </summary>
    public static IReadOnlyList<int> HistoryLengths { get; } = Array.AsReadOnly(new[] { 30, 60, 120, 300, 600, 1800, 3600, 7200, 21600, 43200, 86400 });

    /// <summary>
    /// Gets the supported polling cycle counts between storage S.M.A.R.T. updates.
    /// </summary>
    public static IReadOnlyList<uint> SmartUpdateCycles { get; } = Array.AsReadOnly(new uint[] { 1, 10, 25, 50, 100 });

    /// <summary>
    /// Checks whether the font size falls within the supported range.
    /// </summary>
    /// <param name="size">The font size in device-independent units.</param>
    /// <returns><see langword="true"/> for a size from 8 through 28.</returns>
    public static bool IsValidFontSize(double size) => size is >= 8 and <= 28;
}
