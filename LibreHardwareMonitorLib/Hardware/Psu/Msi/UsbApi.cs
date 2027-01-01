// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) 2024 demorfi<demorfi@gmail.com>
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using System.Linq;
using System.Text;
using HidSharp;

namespace LibreHardwareMonitor.Hardware.Psu.Msi;

internal static class UsbApi
{
    public enum IndexInfo : int
    {
        VOLTS_12V1 = 0,
        VOLTS_12V2 = 2,
        VOLTS_12V3 = 4,
        VOLTS_12V4 = 6,
        VOLTS_12V5 = 8,
        VOLTS_12 = 10,
        VOLTS_5 = 12,
        VOLTS_3V3 = 14,
        AMPS_12V1 = 1,
        AMPS_12V2 = 3,
        AMPS_12V3 = 5,
        AMPS_12V4 = 7,
        AMPS_12V5 = 9,
        AMPS_12 = 11,
        AMPS_5 = 13,
        AMPS_3V3 = 15,

        PSU_OUT = 16,
        EFFICIENCY = 17,
        TEMP = 18,
        FAN_RPM = 19,
        RUNTIME = 20
    }

    public enum Ai1600TsIndexInfo
    {
        CURRENT_12 = 0,
        CURRENT_5 = 1,
        CURRENT_3V3 = 2,
        CONNECTOR_1_PIN_1 = 3,
        CONNECTOR_1_PIN_2 = 4,
        CONNECTOR_1_PIN_3 = 5,
        CONNECTOR_1_PIN_4 = 6,
        CONNECTOR_1_PIN_5 = 7,
        CONNECTOR_1_PIN_6 = 8,
        CONNECTOR_2_PIN_1 = 9,
        CONNECTOR_2_PIN_2 = 10,
        CONNECTOR_2_PIN_3 = 11,
        CONNECTOR_2_PIN_4 = 12,
        CONNECTOR_2_PIN_5 = 13,
        CONNECTOR_2_PIN_6 = 14,
        PSU_OUT = 15,
        EFFICIENCY = 16,
        TEMP = 17,
        FAN_RPM = 18,
        VOLTS_12 = 19,
        VOLTS_5 = 20,
        VOLTS_3V3 = 21
    }

    public static FirmwareInfo FwInfo(HidStream stream)
    {
        if (!Request(stream, new byte[2] { 0xFA, 0x51 }, out byte[] productArr, 1))
            throw new ProtocolError(stream.Device, "Can't read product name");

        static string ArrayToString(byte[] ar)
        {
            return Encoding.ASCII.GetString(ar.TakeWhile(x => x != 0).ToArray());
        }

        return new FirmwareInfo { Vendor = "MSI", Product = ArrayToString(productArr) };
    }

    private static float Linear11ToFloat32(ushort val)
    {
        int exp = (short)val >> 11;
        int mant = ((short)(val & 0x7ff) << 5) >> 5;
        return mant * (float)Math.Pow(2, exp);
    }

    private static bool Request(HidStream stream, byte[] command, out byte[] response, int offset = 0)
    {
        byte[] buffer = new byte[64];
        Array.Copy(command, 0, buffer, 1, 2);
        stream.Write(buffer);

        byte[] reply = stream.Read();
        if (reply.Length < 2)
        {
            response = Array.Empty<byte>();
            return false;
        }

        int responseOffset = 2 + offset;
        int responseLength = Math.Min(48, Math.Max(0, reply.Length - responseOffset));
        response = new byte[responseLength];
        Array.Copy(reply, responseOffset, response, 0, responseLength);

        return reply[0] == buffer[0] && reply[1] == buffer[1];
    }

    public static float[] InfoList(HidStream stream)
    {
        int length = Enum.GetNames(typeof(IndexInfo)).Length;
        float[] info = new float[length];

        if (!Request(stream, new byte[2] { 0x51, 0xE0 }, out byte[] basic))
            throw new ProtocolError(stream.Device, "Can't read basic info");

        // basic has information only about the first 20 sensors
        for (int i = 0; i < 20; i++)
        {
            byte[] replyData = new byte[4];
            Array.Copy(basic, (i * 2) + 1, replyData, 0, 2);
            info[i] = Linear11ToFloat32((ushort)BitConverter.ToInt32(replyData, 0));
        }

        // runtime info
        Request(stream, new byte[2] { 0x51, 0xD1 }, out byte[] runtime);
        info[(int)IndexInfo.RUNTIME] = BitConverter.ToInt32(runtime, 0) / 100;

        return info;
    }

    public static float[] InfoListAi1600Ts(HidStream stream)
    {
        // Skip the HID report ID and the two echoed command bytes.
        if (!Request(stream, new byte[2] { 0x51, 0xE0 }, out byte[] data, 1) || data.Length < 44)
            throw new ProtocolError(stream.Device, "Can't read AI1600TS info");

        return ParseAi1600Ts(data);
    }

    // Payload layout shared with BlackSharp.Hardware.PSU MSIPSUDevice.
    internal static float[] ParseAi1600Ts(byte[] data)
    {
        if (data == null)
            throw new ArgumentNullException(nameof(data));

        if (data.Length < 44)
            throw new ArgumentException("The AI1600TS telemetry packet is too short.", nameof(data));

        float[] info = new float[Enum.GetNames(typeof(Ai1600TsIndexInfo)).Length];
        info[(int)Ai1600TsIndexInfo.CURRENT_12] = DecodeUnsignedMantissaLinear11(ReadUInt16LittleEndian(data, 0));
        info[(int)Ai1600TsIndexInfo.CURRENT_5] = DecodeUnsignedMantissaLinear11(ReadUInt16LittleEndian(data, 2));
        info[(int)Ai1600TsIndexInfo.CURRENT_3V3] = DecodeUnsignedMantissaLinear11(ReadUInt16LittleEndian(data, 4));

        for (int pin = 0; pin < 6; pin++)
        {
            info[(int)Ai1600TsIndexInfo.CONNECTOR_1_PIN_1 + pin] = DecodeUnsignedMantissaLinear11(ReadUInt16LittleEndian(data, 6 + pin * 2));
            info[(int)Ai1600TsIndexInfo.CONNECTOR_2_PIN_1 + pin] = DecodeUnsignedMantissaLinear11(ReadUInt16LittleEndian(data, 18 + pin * 2));
        }

        info[(int)Ai1600TsIndexInfo.PSU_OUT] = DecodeUnsignedMantissaLinear11(ReadUInt16LittleEndian(data, 30));
        info[(int)Ai1600TsIndexInfo.EFFICIENCY] = DecodeUnsignedMantissaLinear11(ReadUInt16LittleEndian(data, 32));
        info[(int)Ai1600TsIndexInfo.TEMP] = DecodeUnsignedMantissaLinear11(ReadUInt16LittleEndian(data, 34));
        info[(int)Ai1600TsIndexInfo.FAN_RPM] = DecodeUnsignedMantissaLinear11(ReadUInt16LittleEndian(data, 36));
        info[(int)Ai1600TsIndexInfo.VOLTS_12] = DecodeUnsignedMantissaLinear11(ReadUInt16LittleEndian(data, 38));
        info[(int)Ai1600TsIndexInfo.VOLTS_5] = DecodeUnsignedMantissaLinear11(ReadUInt16LittleEndian(data, 40));
        info[(int)Ai1600TsIndexInfo.VOLTS_3V3] = DecodeUnsignedMantissaLinear11(ReadUInt16LittleEndian(data, 42));
        return info;
    }

    private static ushort ReadUInt16LittleEndian(byte[] data, int offset)
    {
        return (ushort)(data[offset] | (data[offset + 1] << 8));
    }

    private static float DecodeUnsignedMantissaLinear11(ushort value)
    {
        int exponent = value >> 11;
        if ((exponent & 0x10) != 0)
            exponent -= 0x20;

        int mantissa = value & 0x07FF;
        return mantissa * (float)Math.Pow(2, exponent);
    }

    public struct FirmwareInfo
    {
        public string Vendor;
        public string Product;
    }
}
