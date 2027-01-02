// SPDX-License-Identifier: MPL-2.0
// Adapted from: https://github.com/Blacktempel/BlackSharp.Hardware/tree/master/BlackSharp.Hardware.PSU

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LibreHardwareMonitor.Hardware.Psu.Msi;

/// <summary>
/// Provides the MSI PSU protocol for reading model information and telemetry registers.
/// </summary>
internal sealed class MsiPsuProtocol
{
    /// <summary>
    /// Contains the HID report identifier and the two echoed command bytes.
    /// </summary>
    private const int ReportHeaderLength = 3;

    /// <summary>
    /// Limits report buffer sizes accepted from a device descriptor.
    /// </summary>
    private const int MaximumReportLength = 4096;

    /// <summary>
    /// Limits exchanges for model information and common telemetry.
    /// </summary>
    private const int MaximumAttempts = 3;

    /// <summary>
    /// Limits each optional register request to one exchange.
    /// </summary>
    private const int OptionalRegisterAttempts = 1;

    /// <summary>
    /// Requests the PSU's product name.
    /// </summary>
    private const byte ModelCommand = 0xFA;

    /// <summary>
    /// Selects the product name for the model request.
    /// </summary>
    private const byte ModelSubcommand = 0x51;

    /// <summary>
    /// Requests a telemetry register.
    /// </summary>
    private const byte ReadCommand = 0x51;

    /// <summary>
    /// Identifies a busy reply when the remaining payload is zero-filled.
    /// </summary>
    private const byte BusyReply = 0xFE;

    /// <summary>
    /// Lists the TS session, fan and protection registers.
    /// </summary>
    private static readonly MsiPsuRegister[] _optionalTSRegisters =
    {
        MsiPsuRegister.SessionRuntime,
        MsiPsuRegister.FanStatus,
        MsiPsuRegister.FanMode,
        MsiPsuRegister.Safeguard,
        MsiPsuRegister.Protection
    };

    /// <summary>
    /// Supplies streams and physical report lengths for the endpoint.
    /// </summary>
    private readonly IMsiPsuTransport _transport;

    /// <summary>
    /// Stores the report transport used for PSU requests.
    /// </summary>
    /// <param name="transport">The report stream source.</param>
    /// <exception cref="ArgumentNullException">The transport is <see langword="null"/>.</exception>
    internal MsiPsuProtocol(IMsiPsuTransport transport)
    {
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
    }

    /// <summary>
    /// Reads the null-terminated ASCII product name from the PSU.
    /// </summary>
    /// <param name="model">Receives the model name, or an empty string on failure.</param>
    /// <returns>Whether a nonempty model name was read.</returns>
    internal bool TryReadModel(out string model)
    {
        model = string.Empty;

        try
        {
            using Stream stream = _transport.Open();

            if (stream == null || !TryExchange(stream, ModelCommand, ModelSubcommand, MaximumAttempts, out byte[] payload))
            {
                return false;
            }

            int terminator = Array.IndexOf(payload, (byte)0);
            model = Encoding.ASCII.GetString(payload, 0, terminator < 0 ? payload.Length : terminator).Trim();

            return model.Length != 0;
        }
        catch (Exception exception) when (IsTransportFailure(exception))
        {
            return false;
        }
    }

    /// <summary>
    /// Replaces the readings with the successfully decoded values.
    /// </summary>
    /// <param name="variant">The selected telemetry layout.</param>
    /// <param name="readings">The destination for the current batch.</param>
    /// <returns>Whether at least one request supplied valid readings.</returns>
    /// <exception cref="ArgumentNullException">The readings destination is <see langword="null"/>.</exception>
    internal bool Update(MsiPsuVariant variant, IDictionary<MsiPsuSensorKey, float> readings)
    {
        if (readings == null)
        {
            throw new ArgumentNullException(nameof(readings));
        }

        readings.Clear();

        try
        {
            using Stream stream = _transport.Open();

            if (stream == null)
            {
                return false;
            }

            bool succeeded = ReadRegister(stream, MsiPsuRegister.InputVoltage, MaximumAttempts, readings);
            succeeded |= ReadRegister(stream, MsiPsuRegister.TotalRuntime, MaximumAttempts, readings);

            if (TryExchange(stream, ReadCommand, (byte)MsiPsuRegister.Telemetry, MaximumAttempts, out byte[] telemetry))
            {
                succeeded |= MsiPsuDecoder.TryDecodeTelemetry(variant, telemetry, readings);
            }

            if (variant == MsiPsuVariant.TS)
            {
                // Read the optional session, fan and protection registers for this TS device.
                foreach (MsiPsuRegister register in _optionalTSRegisters)
                {
                    succeeded |= ReadRegister(stream, register, OptionalRegisterAttempts, readings);
                }
            }

            return succeeded;
        }
        catch (Exception exception) when (IsTransportFailure(exception))
        {
            return readings.Count != 0;
        }
    }

    /// <summary>
    /// Reads and decodes a common or optional telemetry register.
    /// </summary>
    /// <param name="stream">The open report stream.</param>
    /// <param name="register">The telemetry register.</param>
    /// <param name="attempts">The maximum number of exchanges.</param>
    /// <param name="readings">The current batch of readings.</param>
    /// <returns>Whether the register supplied valid readings.</returns>
    private bool ReadRegister(Stream stream, MsiPsuRegister register, int attempts, IDictionary<MsiPsuSensorKey, float> readings)
    {
        return TryExchange(stream, ReadCommand, (byte)register, attempts, out byte[] payload) &&
            MsiPsuDecoder.TryDecodeRegister(register, payload, readings);
    }

    /// <summary>
    /// Sends a command pair and extracts a matching report's payload.
    /// </summary>
    /// <param name="stream">The open report stream.</param>
    /// <param name="command">The MSI command byte.</param>
    /// <param name="subcommand">The register or product selector.</param>
    /// <param name="attempts">The maximum number of exchanges.</param>
    /// <param name="payload">Receives the bytes following the report header.</param>
    /// <returns>Whether a matching nonbusy response was received.</returns>
    private bool TryExchange(Stream stream, byte command, byte subcommand, int attempts, out byte[] payload)
    {
        payload = Array.Empty<byte>();

        int inputLength = _transport.InputReportLength;
        int outputLength = _transport.OutputReportLength;

        if (inputLength <= ReportHeaderLength || inputLength > MaximumReportLength ||
            outputLength < ReportHeaderLength || outputLength > MaximumReportLength)
        {
            return false;
        }

        byte[] request = new byte[outputLength];
        byte[] response = new byte[inputLength];
        request[1] = command;
        request[2] = subcommand;

        // Send the requested command pair on each attempt and check the returned report header.
        for (int attempt = 0; attempt < attempts; ++attempt)
        {
            try
            {
                stream.Write(request, 0, request.Length);
                int bytesRead = stream.Read(response, 0, response.Length);

                if (bytesRead <= ReportHeaderLength ||
                    response[0] != request[0] ||
                    response[1] != command ||
                    response[2] != subcommand ||
                    IsBusyReply(response, bytesRead))
                {
                    continue;
                }

                payload = new byte[bytesRead - ReportHeaderLength];
                Buffer.BlockCopy(response, ReportHeaderLength, payload, 0, payload.Length);

                return true;
            }
            catch (Exception exception) when (IsTransportFailure(exception))
            {
                // Retry the same command after a failed stream operation.
            }
        }

        return false;
    }

    /// <summary>
    /// Checks for a busy marker followed by zero-filled payload bytes.
    /// </summary>
    /// <param name="report">The received report buffer.</param>
    /// <param name="bytesRead">The number of received bytes.</param>
    /// <returns>Whether the payload consists of a busy marker and padding.</returns>
    private static bool IsBusyReply(byte[] report, int bytesRead)
    {
        if (report[ReportHeaderLength] != BusyReply)
        {
            return false;
        }

        // Inspect the remaining received payload bytes for data beyond the busy marker.
        for (int index = ReportHeaderLength + 1; index < bytesRead; ++index)
        {
            if (report[index] != 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Identifies failures caused by unavailable or interrupted report streams.
    /// </summary>
    /// <param name="exception">The stream operation's exception.</param>
    /// <returns>Whether the failure can be reported as an unsuccessful request.</returns>
    private static bool IsTransportFailure(Exception exception)
    {
        return exception is IOException or TimeoutException or UnauthorizedAccessException or ObjectDisposedException;
    }
}
