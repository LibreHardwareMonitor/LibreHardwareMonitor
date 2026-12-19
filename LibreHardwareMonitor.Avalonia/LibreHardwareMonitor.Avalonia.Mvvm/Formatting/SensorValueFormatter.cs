// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using BlackSharp.Core.Converters;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Hardware;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Formatting;

/// <summary>
/// Formats sensor values with localized formats and unit labels.
/// </summary>
public static class SensorValueFormatter
{
    /// <summary>
    /// Formats a sensor value with the unit for its measurement type.
    /// </summary>
    /// <param name="sensorType">The sensor measurement type. A null type produces empty text.</param>
    /// <param name="value">The raw reading. Temperature uses degrees Celsius and durations use seconds.</param>
    /// <param name="temperatureUnit">The unit used to display temperature readings.</param>
    /// <returns>The localized reading or unavailable text. A null measurement type returns an empty string.</returns>
    /// <exception cref="ArgumentException">The duration value is not a number.</exception>
    /// <exception cref="OverflowException">The duration exceeds the range of <see cref="TimeSpan"/>.</exception>
    public static string Format(SensorType? sensorType, float? value, TemperatureUnit temperatureUnit = TemperatureUnit.Celsius)
    {
        if (!sensorType.HasValue)
            return string.Empty;

        if (!value.HasValue)
            return LanguageResources.ValueUnavailable;

        // Scale byte measurements and format durations separately from scalar readings.
        if (sensorType == SensorType.Data)
            return FormatBytes(value.Value, false);

        if (sensorType == SensorType.Throughput)
            return FormatBytes(value.Value, true);

        if (sensorType == SensorType.TimeSpan)
            return TimeSpan.FromSeconds(value.Value).ToString("g", CultureInfo.CurrentCulture);

        if (sensorType == SensorType.Temperature)
        {
            return temperatureUnit switch
            {
                TemperatureUnit.Fahrenheit => string.Format(CultureInfo.CurrentCulture,
                    LanguageResources.ValueTemperatureFahrenheitFormat,
                    TemperatureConverter.CelsiusToFahrenheit(value.Value)),

                _ => string.Format(CultureInfo.CurrentCulture, LanguageResources.ValueTemperatureFormat, value.Value)
            };
        }

        string format;

        // Select the resource format for the scalar measurement type.
        switch (sensorType)
        {
            case SensorType.Voltage: format = LanguageResources.ValueVoltageFormat; break;
            case SensorType.Current: format = LanguageResources.ValueCurrentFormat; break;
            case SensorType.Power: format = LanguageResources.ValuePowerFormat; break;
            case SensorType.Clock: format = LanguageResources.ValueClockFormat; break;

            case SensorType.Load:
            case SensorType.Control:
            case SensorType.Level: format = LanguageResources.ValuePercentFormat; break;

            case SensorType.Fan: format = LanguageResources.ValueFanFormat; break;
            case SensorType.Flow: format = LanguageResources.ValueFlowFormat; break;
            case SensorType.Factor: format = LanguageResources.ValueFactorFormat; break;
            case SensorType.Frequency: format = LanguageResources.ValueFrequencyFormat; break;
            case SensorType.Timing: format = LanguageResources.ValueTimingFormat; break;
            case SensorType.Energy: format = LanguageResources.ValueEnergyFormat; break;
            case SensorType.Noise: format = LanguageResources.ValueNoiseFormat; break;
            case SensorType.Conductivity: format = LanguageResources.ValueConductivityFormat; break;
            case SensorType.Humidity: format = LanguageResources.ValueHumidityFormat; break;

            default: format = LanguageResources.ValueNumberFormat; break;
        }

        return string.Format(CultureInfo.CurrentCulture, format, value.Value);
    }

    /// <summary>
    /// Formats data or throughput using a scaled byte unit.
    /// </summary>
    /// <param name="value">The reading in bytes or bytes per second.</param>
    /// <param name="perSecond">Whether the value represents bytes per second.</param>
    /// <returns>The localized scaled byte count.</returns>
    private static string FormatBytes(float value, bool perSecond)
    {
        string[] units =
        {
            LanguageResources.UnitBytes,
            LanguageResources.UnitKilobytes,
            LanguageResources.UnitMegabytes,
            LanguageResources.UnitGigabytes,
            LanguageResources.UnitTerabytes,
            LanguageResources.UnitPetabytes
        };

        double amount = value;
        int unit = 0;

        // Divide the reading by 1024 for each larger unit until the magnitude fits or the unit list ends.
        while (Math.Abs(amount) >= 1024 && unit < units.Length - 1)
        {
            amount /= 1024;
            unit++;
        }

        string format = perSecond ? LanguageResources.ValueThroughputFormat : LanguageResources.ValueDataFormat;

        return string.Format(CultureInfo.CurrentCulture, format, amount, units[unit]);
    }
}
