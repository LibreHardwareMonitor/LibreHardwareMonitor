// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using System.Collections.Generic;
using LibreHardwareMonitor.Interop;

namespace LibreHardwareMonitor.Hardware.Gpu;

internal sealed class EvgaIcx3
{
    private const byte I2cAddress = 0x2D;
    private const byte RegFanControl = 80;
    private const byte RegTempSensor = 102;
    private const byte RegReadInformation = 177;
    private const byte RegEnableWrite = 178;

    private const int FanControlSize = 0x09;
    private const int TempSensorSize = 0x13;
    private const int ReadInformationSize = 0x06;
    private const int EnableWriteSize = 0x05;

    public const int MaxFans = 4;
    public const int NumTempSensors = 9;

    private const byte WriteEnabled = 0xFC;
    private const byte WriteDisabled = 0xFE;

    private const ushort NvidiaVendorId = 0x10DE;
    private const ushort EvgaSubVendorId = 0x3842;

    private static readonly byte[] WriteEnablePayload = [EnableWriteSize - 1, 198, 235, 234, 21];
    private static readonly byte[] WriteDisablePayload = [EnableWriteSize - 1, 144, 235, 203, 52];

    public static readonly string[] TempSensorNames =
    [
        "iCX GPU2",
        "iCX MEM1",
        "iCX MEM2",
        "iCX MEM3",
        "iCX PWR1",
        "iCX PWR2",
        "iCX PWR3",
        "iCX PWR4",
        "iCX PWR5"
    ];

    public static readonly string[] FanNames =
    [
        "iCX Fan 1",
        "iCX Fan 2",
        "iCX Fan 3",
        "iCX Ext. Fan"
    ];

    private enum ProductIdCode : byte
    {
        None = 0,
        E221_E222_XC3 = 1,
        E227_E228_FTW3 = 2,
        E223_KINGPIN_HYBRID = 3,
        E230_FTW3 = 4,
        E229_XC3 = 5,
        E221_E222_XC3_HYBRID = 6,
        E221_E222_XC3_HC = 7,
        E227_E228_FTW3_HYBRID = 8,
        E227_E228_FTW3_HC = 9,
        E223_KINGPIN_HC = 10,
        E222_XC3_LPC54113 = 17,
        E227_E228_FTW3_LPC54113 = 18,
        E251_KINGPIN_HYBRID = 19,
        E230_FTW3_LPC54113 = 20,
        E229_XC3_LPC54113 = 21,
        E227_E228_FTW3_HYBRID_LPC54113 = 24,
        E251_KINGPIN_HC = 26,
        E221_XC3_STM32L431 = 33,
        E230_E238_FTW3_STM32L431 = 36,
        E229_E237_XC3_STM32L431 = 37,
        E250_FTW3 = 50,
        E250_FTW3_HYBRID = 56
    }

    private enum FanMode : byte
    {
        Default = 0,
        GpuControl = 1,
        Rpm = 2,
        GpuRpmOffset = 3,
        McuCurve = 4,
        Mode3 = 5
    }

    private static readonly HashSet<(ushort DeviceId, ushort SubDeviceId)> SupportedCards =
    [
        (0x2486, 0x3665), // EVGA GeForce RTX 3060 Ti FTW3 Gaming
        (0x2486, 0x3667), // EVGA GeForce RTX 3060 Ti FTW3 Ultra
        (0x2489, 0x4667), // EVGA GeForce RTX 3060 Ti FTW3 Ultra LHR
        (0x2484, 0x3751), // EVGA GeForce RTX 3070 Black Gaming
        (0x2484, 0x3753), // EVGA GeForce RTX 3070 XC3 Gaming
        (0x2484, 0x3755), // EVGA GeForce RTX 3070 XC3 Ultra
        (0x2488, 0x4755), // EVGA GeForce RTX 3070 XC3 Ultra LHR
        (0x2488, 0x4455), // EVGA GeForce RTX 3070 XC3 Ultra Gaming
        (0x2484, 0x3767), // EVGA GeForce RTX 3070 FTW3 Ultra
        (0x2488, 0x4767), // EVGA GeForce RTX 3070 FTW3 Ultra LHR
        (0x2482, 0x3783), // EVGA GeForce RTX 3070 Ti XC3 Gaming
        (0x2482, 0x3785), // EVGA GeForce RTX 3070 Ti XC3 Ultra
        (0x2482, 0x3485), // EVGA GeForce RTX 3070 Ti XC3 Ultra v2
        (0x2482, 0x3797), // EVGA GeForce RTX 3070 Ti FTW3 Ultra
        (0x2482, 0x3497), // EVGA GeForce RTX 3070 Ti FTW3 Ultra v2
        (0x2206, 0x3881), // EVGA GeForce RTX 3080 XC3 Black
        (0x2216, 0x4881), // EVGA GeForce RTX 3080 XC3 Black LHR
        (0x2206, 0x3883), // EVGA GeForce RTX 3080 XC3 Gaming
        (0x2216, 0x4883), // EVGA GeForce RTX 3080 XC3 Gaming LHR
        (0x2206, 0x3885), // EVGA GeForce RTX 3080 XC3 Ultra
        (0x2216, 0x4885), // EVGA GeForce RTX 3080 XC3 Ultra LHR
        (0x2206, 0x3888), // EVGA GeForce RTX 3080 XC3 Ultra Hybrid
        (0x2216, 0x4888), // EVGA GeForce RTX 3080 XC3 Ultra Hybrid LHR
        (0x2206, 0x3889), // EVGA GeForce RTX 3080 XC3 Ultra Hydro Copper
        (0x2206, 0x3895), // EVGA GeForce RTX 3080 FTW3 Gaming
        (0x2206, 0x3897), // EVGA GeForce RTX 3080 FTW3 Ultra
        (0x2216, 0x4297), // EVGA GeForce RTX 3080 FTW3 Ultra v2 LHR
        (0x2216, 0x4897), // EVGA GeForce RTX 3080 FTW3 Ultra LHR
        (0x2206, 0x3898), // EVGA GeForce RTX 3080 FTW3 Ultra Hybrid
        (0x2216, 0x4898), // EVGA GeForce RTX 3080 FTW3 Ultra Hybrid LHR
        (0x220A, 0x4878), // EVGA GeForce RTX 3080 FTW3 Ultra Hybrid Gaming LHR
        (0x2206, 0x3899), // EVGA GeForce RTX 3080 FTW3 Ultra Hydro Copper
        (0x220A, 0x4865), // EVGA GeForce RTX 3080 XC3 Ultra 12G
        (0x220A, 0x4877), // EVGA GeForce RTX 3080 FTW3 Ultra 12GB
        (0x220A, 0x4879), // EVGA GeForce RTX 3080 FTW3 Ultra Hydro Copper 12G
        (0x2208, 0x3953), // EVGA GeForce RTX 3080 Ti XC3 Gaming
        (0x2208, 0x3955), // EVGA GeForce RTX 3080 Ti XC3 Ultra Gaming
        (0x2208, 0x3958), // EVGA GeForce RTX 3080 Ti XC3 Gaming Hybrid
        (0x2208, 0x3959), // EVGA GeForce RTX 3080 Ti XC3 Gaming Hydro Copper
        (0x2208, 0x3967), // EVGA GeForce RTX 3080 Ti FTW3 Ultra
        (0x2208, 0x3968), // EVGA GeForce RTX 3080 Ti FTW3 Ultra Hybrid
        (0x2208, 0x3969), // EVGA GeForce RTX 3080 Ti FTW3 Ultra Hydro Copper
        (0x2204, 0x3971), // EVGA GeForce RTX 3090 XC3 Black
        (0x2204, 0x3973), // EVGA GeForce RTX 3090 XC3 Gaming
        (0x2204, 0x3975), // EVGA GeForce RTX 3090 XC3 Ultra
        (0x2204, 0x3978), // EVGA GeForce RTX 3090 XC3 Ultra Hybrid
        (0x2204, 0x3979), // EVGA GeForce RTX 3090 XC3 Ultra Hydro Copper
        (0x2204, 0x3985), // EVGA GeForce RTX 3090 FTW3 Gaming
        (0x2204, 0x3987), // EVGA GeForce RTX 3090 FTW3 Ultra
        (0x2204, 0x3982), // EVGA GeForce RTX 3090 FTW3 Ultra v2
        (0x2204, 0x3387), // EVGA GeForce RTX 3090 FTW3 Ultra v3
        (0x2204, 0x3988), // EVGA GeForce RTX 3090 FTW3 Ultra Hybrid
        (0x2204, 0x3989), // EVGA GeForce RTX 3090 FTW3 Ultra Hydro Copper
        (0x2204, 0x3998), // EVGA GeForce RTX 3090 K|NGP|N Hybrid
        (0x2204, 0x3999), // EVGA GeForce RTX 3090 K|NGP|N Hydro Copper
        (0x2203, 0x4981), // EVGA GeForce RTX 3090 Ti FTW3 Black Gaming
        (0x2203, 0x4983), // EVGA GeForce RTX 3090 Ti FTW3 Gaming
        (0x2203, 0x4985), // EVGA GeForce RTX 3090 Ti FTW3 Ultra Gaming
    ];

    private readonly NvApi.NvPhysicalGpuHandle _handle;
    private readonly byte _portId;
    private readonly uint _isPortIdSet;

    public byte ProductId { get; }
    public byte MajorVersion { get; }
    public byte MinorVersion { get; }
    public bool[] AvailableFans { get; }

    private EvgaIcx3(NvApi.NvPhysicalGpuHandle handle, byte portId, uint isPortIdSet, byte productId, byte majorVersion, byte minorVersion)
    {
        _handle = handle;
        _portId = portId;
        _isPortIdSet = isPortIdSet;
        ProductId = productId;
        MajorVersion = majorVersion;
        MinorVersion = minorVersion;
        AvailableFans = GetAvailableFans(productId);
    }

    public static EvgaIcx3 TryCreate(NvApi.NvPhysicalGpuHandle handle)
    {
        if (NvApi.NvAPI_I2CReadEx == null || NvApi.NvAPI_GPU_GetPCIIdentifiers == null)
            return null;

        if (NvApi.NvAPI_GPU_GetPCIIdentifiers(handle, out uint deviceId, out uint subSystemId, out _, out _) != NvApi.NvStatus.OK)
            return null;

        ushort pciVendor = (ushort)(deviceId & 0xFFFF);
        ushort pciDevice = (ushort)(deviceId >> 16);
        ushort subVendor = (ushort)(subSystemId & 0xFFFF);
        ushort subDevice = (ushort)(subSystemId >> 16);

        if (pciVendor != NvidiaVendorId || subVendor != EvgaSubVendorId || !SupportedCards.Contains((pciDevice, subDevice)))
            return null;

        ReadOnlySpan<(uint IsPortIdSet, byte PortId)> portCandidates =
        [
            (0, 0),
            (1, 0),
            (1, 1),
            (1, 2),
            (1, 3)
        ];

        byte[] infoBuffer = new byte[ReadInformationSize];
        foreach ((uint isPortIdSet, byte portId) in portCandidates)
        {
            if (TryReadBlock(handle, portId, isPortIdSet, RegReadInformation, infoBuffer) && infoBuffer[2] == I2cAddress)
            {
                return new EvgaIcx3(handle, portId, isPortIdSet, infoBuffer[3], infoBuffer[4], infoBuffer[5]);
            }
        }

        return null;
    }

    private static bool[] GetAvailableFans(byte productId)
    {
        bool[] available = new bool[MaxFans];

        switch ((ProductIdCode)productId)
        {
            case ProductIdCode.E221_E222_XC3:
            case ProductIdCode.E229_XC3:
            case ProductIdCode.E222_XC3_LPC54113:
            case ProductIdCode.E229_XC3_LPC54113:
            case ProductIdCode.E221_XC3_STM32L431:
            case ProductIdCode.E229_E237_XC3_STM32L431:
                available[0] = true;
                available[1] = true;
                available[2] = true;
                break;

            case ProductIdCode.E227_E228_FTW3:
            case ProductIdCode.E230_FTW3:
            case ProductIdCode.E227_E228_FTW3_LPC54113:
            case ProductIdCode.E230_FTW3_LPC54113:
            case ProductIdCode.E230_E238_FTW3_STM32L431:
            case ProductIdCode.E250_FTW3:
                available[0] = true;
                available[1] = true;
                available[2] = true;
                available[3] = true;
                break;

            case ProductIdCode.E223_KINGPIN_HYBRID:
            case ProductIdCode.E227_E228_FTW3_HYBRID:
            case ProductIdCode.E251_KINGPIN_HYBRID:
            case ProductIdCode.E227_E228_FTW3_HYBRID_LPC54113:
            case ProductIdCode.E250_FTW3_HYBRID:
                available[0] = true;
                available[1] = true;
                available[3] = true;
                break;

            case ProductIdCode.E227_E228_FTW3_HC:
            case ProductIdCode.E223_KINGPIN_HC:
            case ProductIdCode.E251_KINGPIN_HC:
                available[3] = true;
                break;

            case ProductIdCode.E221_E222_XC3_HC:
                break;

            default:
                available[0] = true;
                available[1] = true;
                break;
        }

        return available;
    }

    public bool TryReadTemperatures(float[] temperatures)
    {
        if (temperatures == null || temperatures.Length < NumTempSensors)
            return false;

        byte[] buffer = new byte[TempSensorSize];
        if (!TryReadBlock(_handle, _portId, _isPortIdSet, RegTempSensor, buffer))
            return false;

        for (int i = 0; i < NumTempSensors; i++)
        {
            short raw = (short)(buffer[1 + (2 * i)] | (buffer[1 + (2 * i) + 1] << 8));
            temperatures[i] = raw / 10.0f;
        }

        return true;
    }

    public bool TryReadFanStatus(int fanIndex, out ushort rpm, out byte dutyStatus)
    {
        rpm = 0;
        dutyStatus = 0;

        if (fanIndex is < 0 or >= MaxFans || !AvailableFans[fanIndex])
            return false;

        byte[] buffer = new byte[FanControlSize];
        if (!TryReadBlock(_handle, _portId, _isPortIdSet, (byte)(RegFanControl + fanIndex), buffer))
            return false;

        dutyStatus = buffer[5];
        rpm = (ushort)(buffer[6] | (buffer[7] << 8));
        return true;
    }

    public bool SetFanDuty(int fanIndex, byte duty)
    {
        if (fanIndex is < 0 or >= MaxFans || !AvailableFans[fanIndex])
            return false;

        if (duty > 100)
            duty = 100;

        if (!EnableWrite(true))
            return false;

        byte[] payload = new byte[FanControlSize];
        payload[0] = FanControlSize - 1;
        payload[1] = (byte)FanMode.Rpm;
        payload[4] = duty;

        byte reg = (byte)(RegFanControl + fanIndex);
        if (!TryWriteBlock(_handle, _portId, _isPortIdSet, reg, payload))
            return false;

        byte[] readback = new byte[FanControlSize];
        return TryReadBlock(_handle, _portId, _isPortIdSet, reg, readback) &&
               readback[1] == (byte)FanMode.Rpm &&
               readback[4] == duty;
    }

    public bool RestoreFanAuto(int fanIndex)
    {
        if (fanIndex is < 0 or >= MaxFans || !AvailableFans[fanIndex])
            return false;

        if (!EnableWrite(true))
            return false;

        byte mode = (byte)(fanIndex <= 1 ? FanMode.GpuControl : FanMode.GpuRpmOffset);

        byte[] payload = new byte[FanControlSize];
        payload[0] = FanControlSize - 1;
        payload[1] = mode;

        byte reg = (byte)(RegFanControl + fanIndex);
        if (!TryWriteBlock(_handle, _portId, _isPortIdSet, reg, payload))
            return false;

        byte[] readback = new byte[FanControlSize];
        return TryReadBlock(_handle, _portId, _isPortIdSet, reg, readback) &&
               readback[1] == mode &&
               readback[2] == 0 &&
               readback[3] == 0 &&
               readback[4] == 0;
    }

    public bool EnableWrite(bool enable)
    {
        byte[] payload = enable ? WriteEnablePayload : WriteDisablePayload;
        if (!TryWriteBlock(_handle, _portId, _isPortIdSet, RegEnableWrite, payload))
            return false;

        byte[] readback = new byte[EnableWriteSize];
        if (!TryReadBlock(_handle, _portId, _isPortIdSet, RegEnableWrite, readback))
            return false;

        return readback[1] == (enable ? WriteEnabled : WriteDisabled);
    }

    private static bool TryReadBlock(NvApi.NvPhysicalGpuHandle handle, byte portId, uint isPortIdSet, byte register, byte[] data)
    {
        if (NvApi.NvAPI_I2CReadEx == null)
            return false;

        byte[] regAddress = [register];

        unsafe
        {
            fixed (byte* pData = data)
            fixed (byte* pRegAddr = regAddress)
            {
                NvApi.NvI2CInfo i2cInfo = new()
                {
                    Version = (uint)NvApi.MAKE_NVAPI_VERSION<NvApi.NvI2CInfo>(3),
                    DisplayMask = 0,
                    IsDDCPort = 0,
                    I2CDevAddress = I2cAddress << 1,
                    I2CRegAddress = (IntPtr)pRegAddr,
                    RegAddrSize = 1,
                    Data = (IntPtr)pData,
                    Size = (uint)data.Length,
                    I2CSpeed = NvApi.NVAPI_I2C_SPEED_DEPRECATED,
                    I2CSpeedKhz = NvApi.NvI2CSpeed.Speed100Khz,
                    PortId = portId,
                    IsPortIdSet = isPortIdSet
                };

                uint readData = 0;
                return NvApi.NvAPI_I2CReadEx(handle, ref i2cInfo, ref readData) == NvApi.NvStatus.OK;
            }
        }
    }

    private static bool TryWriteBlock(NvApi.NvPhysicalGpuHandle handle, byte portId, uint isPortIdSet, byte register, byte[] data)
    {
        if (NvApi.NvAPI_I2CWriteEx == null)
            return false;

        byte[] regAddress = [register];

        unsafe
        {
            fixed (byte* pData = data)
            fixed (byte* pRegAddr = regAddress)
            {
                NvApi.NvI2CInfo i2cInfo = new()
                {
                    Version = (uint)NvApi.MAKE_NVAPI_VERSION<NvApi.NvI2CInfo>(3),
                    DisplayMask = 0,
                    IsDDCPort = 0,
                    I2CDevAddress = I2cAddress << 1,
                    I2CRegAddress = (IntPtr)pRegAddr,
                    RegAddrSize = 1,
                    Data = (IntPtr)pData,
                    Size = (uint)data.Length,
                    I2CSpeed = NvApi.NVAPI_I2C_SPEED_DEPRECATED,
                    I2CSpeedKhz = NvApi.NvI2CSpeed.Speed100Khz,
                    PortId = portId,
                    IsPortIdSet = isPortIdSet
                };

                uint writeData = 0;
                return NvApi.NvAPI_I2CWriteEx(handle, ref i2cInfo, ref writeData) == NvApi.NvStatus.OK;
            }
        }
    }
}
