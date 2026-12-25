// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using LibreHardwareMonitor.Avalonia.Localization.Services;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Services;

/// <summary>
/// Loads application settings from JSON. Saves by replacing the settings file.
/// </summary>
public sealed class AppSettingsStore
{
    /// <summary>
    /// The JSON formatting options. Property names and enum strings use camel case.
    /// </summary>
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, false) }
    };

    /// <summary>
    /// The absolute path of the settings file.
    /// </summary>
    private readonly string _path;

    /// <summary>
    /// Creates a store for the specified settings file.
    /// </summary>
    /// <param name="path">The settings file path. A null value selects settings.json in the application base directory.</param>
    /// <exception cref="ArgumentException">The supplied path is invalid.</exception>
    public AppSettingsStore(string path = null)
    {
        _path = Path.GetFullPath(path ?? Path.Combine(AppContext.BaseDirectory, "settings.json"));
    }

    /// <summary>
    /// Reads the settings file and normalizes its values.
    /// </summary>
    /// <returns>The settings from the file. Returns defaults if the file cannot be read as settings.</returns>
    public AppSettings Load()
    {
        try
        {
            using FileStream stream = new(_path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            using JsonDocument document = JsonDocument.Parse(stream);

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return new();
            }

            JsonObject values = ReadSettingsProperties(document.RootElement);

            return Normalize(DeserializeSettings(values));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return new();
        }
    }

    /// <summary>
    /// Saves the settings to a temporary file and replaces the settings file with it.
    /// </summary>
    /// <param name="settings">The application settings to serialize. A null value is serialized as JSON null.</param>
    /// <exception cref="IOException">A file operation failed.</exception>
    /// <exception cref="UnauthorizedAccessException">Access to a required path was denied.</exception>
    /// <exception cref="JsonException">A setting could not be represented as JSON.</exception>
    public void Save(AppSettings settings)
    {
        string directory = Path.GetDirectoryName(_path);
        Directory.CreateDirectory(directory);

        // Create the temporary path in the destination directory.
        string temporaryPath = Path.Combine(directory, $".settings-{Guid.NewGuid():N}.tmp");

        try
        {
            using (FileStream stream = new(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, settings, _jsonOptions);

                // Flush the serialized contents to disk.
                stream.Flush(true);
            }

            // Replace the settings file with the completed temporary file.
            File.Move(temporaryPath, _path, true);
        }
        finally
        {
            try
            {
                // Remove the temporary file if it still exists.
                File.Delete(temporaryPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Ignore file system errors during temporary file removal.
            }
        }
    }

    /// <summary>
    /// Reads the stored settings into a case-insensitive JSON object.
    /// </summary>
    /// <param name="root">The root JSON object from the settings file.</param>
    /// <returns>The settings properties with cleaned expansion states.</returns>
    private static JsonObject ReadSettingsProperties(JsonElement root)
    {
        JsonObject values = new(new JsonNodeOptions { PropertyNameCaseInsensitive = true });

        // Copy each readable root property. Filter the entries in the expansion-state object.
        foreach (JsonProperty property in root.EnumerateObject())
        {
            string name = ReadPropertyName(property);
            if (name == null)
                continue;

            try
            {
                values[name] = string.Equals(name, "expandedNodes", StringComparison.OrdinalIgnoreCase) &&
                               property.Value.ValueKind == JsonValueKind.Object
                    ? ReadExpandedNodes(property.Value)
                    : property.Value.Deserialize<JsonNode>();
            }
            catch (JsonException)
            {
                // Remove an earlier value when the latest value cannot be decoded.
                values.Remove(name);
            }
        }

        return values;
    }

    /// <summary>
    /// Reads Boolean expansion states by case-sensitive node identifier.
    /// An invalid later value removes an earlier state for the same identifier.
    /// </summary>
    /// <param name="expandedNodes">The JSON object containing stored expansion states.</param>
    /// <returns>The valid expansion states.</returns>
    private static JsonObject ReadExpandedNodes(JsonElement expandedNodes)
    {
        JsonObject states = new(new JsonNodeOptions());

        // Copy each Boolean state with a readable identifier.
        foreach (JsonProperty node in expandedNodes.EnumerateObject())
        {
            string identifier = ReadPropertyName(node);
            if (identifier == null)
                continue;

            if (node.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                states[identifier] = node.Value.GetBoolean();
            }
            else
            {
                // Remove the state for a node whose value is invalid.
                states.Remove(identifier);
            }
        }

        return states;
    }

    /// <summary>
    /// Decodes a JSON property name.
    /// </summary>
    /// <param name="property">The JSON property whose name is decoded.</param>
    /// <returns>The decoded property name or null.</returns>
    private static string ReadPropertyName(JsonProperty property)
    {
        try
        {
            return property.Name;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// Deserializes the settings.
    /// </summary>
    /// <param name="values">The properties read from the settings file.</param>
    /// <returns>The deserialized settings with defaults for omitted properties.</returns>
    private static AppSettings DeserializeSettings(JsonObject values)
    {
        try
        {
            return values.Deserialize<AppSettings>(_jsonOptions);
        }
        catch (JsonException)
        {
            JsonObject validValues = new();

            // Copy each known property that can be deserialized as its declared type.
            foreach (JsonPropertyInfo property in _jsonOptions.GetTypeInfo(typeof(AppSettings)).Properties)
            {
                if (!values.TryGetPropertyValue(property.Name, out JsonNode value))
                    continue;

                try
                {
                    value.Deserialize(property.PropertyType, _jsonOptions);
                    validValues.Add(property.Name, value?.DeepClone());
                }
                catch (JsonException)
                {
                    // Omit invalid values so their settings retain the defaults.
                }
            }

            return validValues.Deserialize<AppSettings>(_jsonOptions);
        }
    }

    /// <summary>
    /// Normalizes the saved language name. Restores defaults for unsupported sizes and choice values.
    /// </summary>
    /// <param name="settings">The deserialized settings.</param>
    /// <returns>The settings with adjusted values.</returns>
    private static AppSettings Normalize(AppSettings settings)
    {
        AppSettings defaults = new();

        // Match the saved choices against the supported values. Use defaults for missing values.
        return settings with
        {
            Language = string.IsNullOrWhiteSpace(settings.Language) ? defaults.Language : AppCulture.Normalize(settings.Language),
            FontFamily = settings.FontFamily ?? defaults.FontFamily,
            FontSize = AppSettingsChoices.IsValidFontSize(settings.FontSize) ? settings.FontSize : defaults.FontSize,

            UpdateIntervalMilliseconds = GetSupportedValue(settings.UpdateIntervalMilliseconds, AppSettingsChoices.UpdateIntervals, defaults.UpdateIntervalMilliseconds),
            HistorySeconds = GetSupportedValue(settings.HistorySeconds, AppSettingsChoices.HistoryLengths, defaults.HistorySeconds),
            SmartUpdateCycleCount = GetSupportedValue(settings.SmartUpdateCycleCount, AppSettingsChoices.SmartUpdateCycles, defaults.SmartUpdateCycleCount),

            HardwareDriver = OperatingSystem.IsWindows() ? settings.HardwareDriver : defaults.HardwareDriver,
            ExpandedNodes = settings.ExpandedNodes ?? defaults.ExpandedNodes
        };
    }

    /// <summary>
    /// Selects the saved value if it appears among the available choices.
    /// </summary>
    /// <typeparam name="T">The type of the settings value.</typeparam>
    /// <param name="value">The value from the settings file.</param>
    /// <param name="choices">The available values.</param>
    /// <param name="fallback">The value to use for an unsupported value.</param>
    /// <returns>The saved value or the fallback.</returns>
    private static T GetSupportedValue<T>(T value, IReadOnlyList<T> choices, T fallback) => choices.Contains(value) ? value : fallback;
}
