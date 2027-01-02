// SPDX-License-Identifier: MPL-2.0

using System.IO;

namespace LibreHardwareMonitor.Hardware.Psu.Msi;

/// <summary>
/// Opens report streams for one MSI PSU HID endpoint.
/// </summary>
internal interface IMsiPsuTransport
{
    /// <summary>
    /// Gets the input report size in bytes, including the report identifier.
    /// </summary>
    int InputReportLength { get; }

    /// <summary>
    /// Gets the output report size in bytes, including the report identifier.
    /// </summary>
    int OutputReportLength { get; }

    /// <summary>
    /// Opens a report stream.
    /// </summary>
    /// <returns>The stream owned by the caller.</returns>
    Stream Open();
}
