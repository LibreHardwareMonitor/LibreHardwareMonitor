// SPDX-License-Identifier: MPL-2.0

using System;
using System.IO;
using HidSharp;

namespace LibreHardwareMonitor.Hardware.Psu.Msi;

/// <summary>
/// Opens MSI PSU report streams through HidSharp.
/// </summary>
internal sealed class HidSharpMsiPsuTransport : IMsiPsuTransport
{
    /// <summary>
    /// Limits each native read and write operation in milliseconds.
    /// </summary>
    private const int IOTimeoutMilliseconds = 500;

    /// <summary>
    /// Contains the HID endpoint opened for each request batch.
    /// </summary>
    private readonly HidDevice _device;

    /// <summary>
    /// Stores the HID endpoint used for PSU requests.
    /// </summary>
    /// <param name="device">The MSI PSU endpoint.</param>
    /// <exception cref="ArgumentNullException">The endpoint is <see langword="null"/>.</exception>
    internal HidSharpMsiPsuTransport(HidDevice device)
    {
        _device = device ?? throw new ArgumentNullException(nameof(device));
    }

    /// <inheritdoc />
    public int InputReportLength => _device.GetMaxInputReportLength();

    /// <inheritdoc />
    public int OutputReportLength => _device.GetMaxOutputReportLength();

    /// <inheritdoc />
    public Stream Open()
    {
        HidStream stream = _device.Open();

        try
        {
            stream.ReadTimeout = IOTimeoutMilliseconds;
            stream.WriteTimeout = IOTimeoutMilliseconds;

            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
}
