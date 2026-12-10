// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using BlackSharp.Core.Globalization;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Localization.Services;

/// <summary>
/// Selects a supported culture for localized resources and formatting.
/// </summary>
public static class AppCulture
{
    /// <summary>
    /// Holds the UI culture captured at type initialization.
    /// </summary>
    private static readonly CultureInfo _systemUICulture = CultureInfo.CurrentUICulture;

    /// <summary>
    /// Gets the regional formatting culture captured at type initialization.
    /// </summary>
    public static CultureInfo SystemFormattingCulture { get; } = CultureInfo.CurrentCulture;

    /// <summary>
    /// Identifies the fallback culture for unsupported language names.
    /// </summary>
    public const string DefaultName = "en-US";

    /// <summary>
    /// Stores the culture names supported by the application resources.
    /// </summary>
    private static readonly IReadOnlyList<string> _supportedCultureNames = Array.AsReadOnly(new[]
    {
        DefaultName,
        "de-DE"
    });

    /// <summary>
    /// Gets the supported user interface culture names.
    /// </summary>
    public static IReadOnlyList<string> SupportedCultureNames => _supportedCultureNames;

    /// <summary>
    /// Finds the supported culture that best matches the captured system UI culture.
    /// </summary>
    /// <returns>The exact supported match, the first match by language, or <see cref="DefaultName"/>.</returns>
    public static string GetSystemDefaultName()
    {
        CultureInfo systemCulture = _systemUICulture;

        // Prefer an exact culture match.
        if (TryGetSupportedName(systemCulture.Name, out string supportedName))
        {
            return supportedName;
        }

        // Find the first supported culture with the same two-letter language code.
        foreach (string name in _supportedCultureNames)
        {
            CultureInfo supportedCulture = CultureInfo.GetCultureInfo(name);

            if (string.Equals(supportedCulture.TwoLetterISOLanguageName,
                systemCulture.TwoLetterISOLanguageName,
                StringComparison.OrdinalIgnoreCase))
            {
                return name;
            }
        }

        return DefaultName;
    }

    /// <summary>
    /// Checks whether a culture has application resources.
    /// </summary>
    /// <param name="cultureName">The culture name to check. Matching is case-insensitive.</param>
    /// <returns><see langword="true"/> for a supported name. Otherwise, <see langword="false"/>.</returns>
    public static bool IsSupported(string cultureName)
    {
        return TryGetSupportedName(cultureName, out _);
    }

    /// <summary>
    /// Resolves a supported culture name or falls back to the default language.
    /// </summary>
    /// <param name="cultureName">The requested culture name. Matching is case-insensitive.</param>
    /// <returns>The canonical supported name or <see cref="DefaultName"/> for an unsupported or null name.</returns>
    public static string Normalize(string cultureName)
    {
        return TryGetSupportedName(cultureName, out string supportedName)
            ? supportedName
            : DefaultName;
    }

    /// <summary>
    /// Sets the localized resource culture.
    /// </summary>
    /// <param name="cultureName">The requested culture name. Unsupported or null names use <see cref="DefaultName"/>.</param>
    public static void SetCurrent(string cultureName)
    {
        CultureInfo culture = CultureInfo.GetCultureInfo(Normalize(cultureName));

        LanguageResources.Culture = culture;

        CultureUtilities.SetCurrent(culture);
    }

    /// <summary>
    /// Finds the canonical name of a supported culture.
    /// </summary>
    /// <param name="cultureName">The culture name to search for.</param>
    /// <param name="supportedName">The canonical matching name or <see langword="null"/> when there is no match.</param>
    /// <returns><see langword="true"/> for an exact match, ignoring case. Otherwise, <see langword="false"/>.</returns>
    private static bool TryGetSupportedName(string cultureName, out string supportedName)
    {
        // Compare each supported name to the requested name and return its canonical spelling.
        foreach (string name in _supportedCultureNames)
        {
            if (string.Equals(name, cultureName, StringComparison.OrdinalIgnoreCase))
            {
                supportedName = name;
                return true;
            }
        }

        supportedName = null;
        return false;
    }
}
