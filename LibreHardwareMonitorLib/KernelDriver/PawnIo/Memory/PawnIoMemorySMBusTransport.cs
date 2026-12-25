using System;
using System.Collections.Generic;
using System.Text;
using BlackSharp.Driver.Models;
using BlackSharp.Driver.Synchronization;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace LibreHardwareMonitor.KernelDriver.PawnIo;

/// <summary>
/// Adapts caller-owned PawnIO SMBus modules to the driver-neutral Memory transport contract.
/// </summary>
internal sealed class PawnIoMemorySMBusTransport : IMemorySMBusTransport, IMemorySMBusReceiveByteTransport
{
    private const int ReadDirection = 1;
    private const int WriteDirection = 0;
    private const int ByteProtocol = 1;
    private const int ByteDataProtocol = 2;
    private const int WordDataProtocol = 3;
    private const int ProcessCallProtocol = 4;
    private const int BlockDataProtocol = 5;
    private const int I2CBlockDataProtocol = 8;
    private const int MaximumBlockLength = 32;

    private readonly IReadOnlyList<PawnIoController> _controllers;
    private readonly IReadOnlyList<MemorySMBusController> _controllerDescriptions;

    public PawnIoMemorySMBusTransport(IReadOnlyList<PawnIoMemoryModule> modules)
    {
        var controllers = new List<PawnIoController>();
        var descriptions = new List<MemorySMBusController>();

        foreach (var module in modules ?? [])
        {
            if (!TryIdentify(module, out string name, out ushort baseAddress, out ushort vendorId, out ushort deviceId))
            {
                continue;
            }

            int controllerCount = module.Kind == PawnIoMemoryModuleKind.IntelSkylakeImc ? 2 : 1;

            for (int moduleIndex = 0; moduleIndex < controllerCount; ++moduleIndex)
            {
                uint index = (uint)controllers.Count;
                bool hasWriteProtection = module.Kind == PawnIoMemoryModuleKind.IntelI801 && ReadWriteProtection(module);

                ushort maximumTransferLength = module.Kind == PawnIoMemoryModuleKind.IntelI801
                    ? (ushort)MaximumBlockLength
                    : (ushort)2;

                controllers.Add(new PawnIoController(module, moduleIndex));

                descriptions.Add(new MemorySMBusController
                {
                    Index = index,
                    Type = ToControllerType(module.Kind),
                    Name = module.Kind == PawnIoMemoryModuleKind.IntelSkylakeImc
                        ? $"{name} #{moduleIndex}"
                        : name,
                    VendorID = vendorId,
                    DeviceID = deviceId,
                    IsEnabled = true,
                    HasSPDWriteProtection = hasWriteProtection,
                    SMBusBaseAddress = baseAddress,
                    MaximumTransferLength = maximumTransferLength
                });
            }
        }

        _controllers = controllers.AsReadOnly();
        _controllerDescriptions = descriptions.AsReadOnly();
    }

    public IDisposable AcquireExclusiveAccess() => DriverHardwareAccessMutexes.AcquireSMBusAccess();

    public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
    {
        controllers = _controllerDescriptions;
        failure = null;

        return true;
    }

    public bool TryReceiveByte(uint controllerIndex, ushort address, out byte value, out MemoryAccessError error)
    {
        value = 0;

        if (!TryGetController(controllerIndex, out PawnIoController controller) || address > 0x7F)
        {
            error = new MemoryAccessError(MemoryAccessErrorKind.InvalidRequest);
            return false;
        }

        if (!PrepareController(controller, out error))
        {
            return false;
        }

        // EE1004 page detection needs a commandless SMBus receive byte. A byte-data read sends a register address first.
        var input = new long[9];
        input[0] = address;
        input[1] = ReadDirection;
        input[3] = ByteProtocol;

        var output = new long[5];
        if (!Execute(controller.Module.Device, "ioctl_smbus_xfer", input, output, out error))
        {
            return false;
        }

        value = (byte)output[0];
        return true;
    }

    public bool TryRead(
        uint controllerIndex,
        ushort address,
        ushort command,
        ushort length,
        MemorySMBusTransferFlags flags,
        out byte[] data,
        out MemoryAccessError error)
    {
        data = [];

        if (!TryGetController(controllerIndex, out PawnIoController controller) ||
            address > 0x7F || command > 0xFF || length == 0 || length > MaximumBlockLength)
        {
            error = new MemoryAccessError(MemoryAccessErrorKind.InvalidRequest);
            return false;
        }

        if (length > GetMaximumTransferLength(controller.Module.Kind))
        {
            error = new MemoryAccessError(MemoryAccessErrorKind.Unsupported);
            return false;
        }

        if (!PrepareController(controller, out error))
        {
            return false;
        }

        int protocol;

        switch (length)
        {
            case 1:
                protocol = ByteDataProtocol;
                break;
            case 2:
                protocol = WordDataProtocol;
                break;
            default:
                protocol = I2CBlockDataProtocol;
                break;
        }

        var input = new long[9];
        input[0] = address;
        input[1] = ReadDirection;
        input[2] = command;
        input[3] = protocol;

        if (protocol == I2CBlockDataProtocol)
        {
            input[4] = length;
        }

        var output = new long[5];
        if (!Execute(controller.Module.Device, "ioctl_smbus_xfer", input, output, out error))
        {
            return false;
        }

        if (protocol == I2CBlockDataProtocol)
        {
            int returnedLength = Math.Min((int)output[0], MaximumBlockLength);

            if (returnedLength < length)
            {
                error = new MemoryAccessError(MemoryAccessErrorKind.TransportFailure);
                return false;
            }

            data = new byte[length];
            for (int i = 0; i < length; ++i)
            {
                data[i] = GetPackedByte(output, sizeof(long) + i);
            }
        }
        else
        {
            data = new byte[length];

            long value = output[0];

            for (int i = 0; i < length; ++i)
            {
                data[i] = (byte)(value >> (i * 8));
            }
        }

        ApplyWordSwap(data, flags);

        error = MemoryAccessError.None;
        return true;
    }

    public bool TryWrite(
        uint controllerIndex,
        ushort address,
        ushort command,
        byte[] data,
        MemorySMBusTransferAccessKind accessKind,
        MemorySMBusTransferFlags flags,
        out MemoryAccessError error)
    {
        if (!TryGetController(controllerIndex, out PawnIoController controller) ||
            address > 0x7F || command > 0xFF || data == null || data.Length == 0 || data.Length > MaximumBlockLength)
        {
            error = new MemoryAccessError(MemoryAccessErrorKind.InvalidRequest);
            return false;
        }

        if (accessKind == MemorySMBusTransferAccessKind.ProcessCallRead &&
            (controller.Module.Kind != PawnIoMemoryModuleKind.IntelI801 || data.Length != sizeof(ushort)))
        {
            error = new MemoryAccessError(MemoryAccessErrorKind.Unsupported);
            return false;
        }

        if (accessKind != MemorySMBusTransferAccessKind.Default &&
            accessKind != MemorySMBusTransferAccessKind.ProcessCallRead)
        {
            error = new MemoryAccessError(MemoryAccessErrorKind.Unsupported);
            return false;
        }

        if (data.Length > GetMaximumTransferLength(controller.Module.Kind) &&
            controller.Module.Kind == PawnIoMemoryModuleKind.IntelSkylakeImc)
        {
            error = new MemoryAccessError(MemoryAccessErrorKind.Unsupported);
            return false;
        }

        if (!PrepareController(controller, out error))
        {
            return false;
        }

        byte[] payload = (byte[])data.Clone();

        ApplyWordSwap(payload, flags);

        int protocol;
        if (accessKind == MemorySMBusTransferAccessKind.ProcessCallRead)
        {
            protocol = ProcessCallProtocol;
        }
        else if (payload.Length == 1)
        {
            protocol = ByteDataProtocol;
        }
        else if (payload.Length == 2)
        {
            protocol = WordDataProtocol;
        }
        else
        {
            protocol = controller.Module.Kind == PawnIoMemoryModuleKind.IntelI801
                ? I2CBlockDataProtocol
                : BlockDataProtocol;
        }

        var input = new long[9];
        input[0] = address;
        input[1] = protocol == ProcessCallProtocol ? ReadDirection : WriteDirection;
        input[2] = command;
        input[3] = protocol;

        if (protocol == BlockDataProtocol || protocol == I2CBlockDataProtocol)
        {
            SetPackedByte(input, 0, (byte)payload.Length);

            for (int i = 0; i < payload.Length; ++i)
            {
                SetPackedByte(input, i + 1, payload[i]);
            }
        }
        else
        {
            for (int i = 0; i < payload.Length; ++i)
            {
                input[4] |= (long)payload[i] << (i * 8);
            }
        }

        var output = new long[5];
        return Execute(controller.Module.Device, "ioctl_smbus_xfer", input, output, out error);
    }

    private static ushort GetMaximumTransferLength(PawnIoMemoryModuleKind kind)
    {
        return kind == PawnIoMemoryModuleKind.IntelI801 ? (ushort)MaximumBlockLength : (ushort)2;
    }

    private static void ApplyWordSwap(byte[] data, MemorySMBusTransferFlags flags)
    {
        if ((flags & MemorySMBusTransferFlags.WordSwap) != 0 && data.Length == sizeof(ushort))
        {
            (data[0], data[1]) = (data[1], data[0]);
        }
    }

    private bool TryGetController(uint index, out PawnIoController controller)
    {
        if (index < _controllers.Count)
        {
            controller = _controllers[(int)index];
            return true;
        }

        controller = null;
        return false;
    }

    private static bool PrepareController(PawnIoController controller, out MemoryAccessError error)
    {
        if (controller.Module.Kind != PawnIoMemoryModuleKind.IntelSkylakeImc)
        {
            error = MemoryAccessError.None;
            return true;
        }

        return Execute(
            controller.Module.Device,
            "ioctl_smbus_index",
            new[] { (long)controller.ModuleIndex },
            [],
            out error);
    }

    private static bool TryIdentify(
        PawnIoMemoryModule module,
        out string name,
        out ushort baseAddress,
        out ushort vendorId,
        out ushort deviceId)
    {
        name = string.Empty;
        baseAddress = 0;
        vendorId = 0;
        deviceId = 0;

        var output = new long[3];
        if (!Execute(module.Device, "ioctl_identity", [], output, out _))
        {
            return false;
        }

        name = DecodeName(output[0]);
        baseAddress = (ushort)output[1];
        vendorId = (ushort)output[2];
        deviceId = (ushort)(output[2] >> 16);

        return true;
    }

    private static bool ReadWriteProtection(PawnIoMemoryModule module)
    {
        var output = new long[1];
        return Execute(module.Device, "ioctl_write_protection", [], output, out _) && output[0] != 0;
    }

    private static bool Execute(
        PawnIo device,
        string operation,
        long[] input,
        long[] output,
        out MemoryAccessError error)
    {
        try
        {
            int result = device.ExecuteHr(
                operation,
                input,
                (uint)input.Length,
                output,
                (uint)output.Length,
                out _);

            if (result == 0)
            {
                error = MemoryAccessError.None;
                return true;
            }

            error = NormalizeError(result);
            return false;
        }
        catch (Exception exception)
        {
            error = new MemoryAccessError(MemoryAccessErrorKind.TransportFailure, exception.HResult);
            return false;
        }
    }

    private static MemoryAccessError NormalizeError(int nativeCode)
    {
        int win32Code = nativeCode & 0xFFFF;
        MemoryAccessErrorKind kind;

        switch (win32Code)
        {
            case 2:    // ERROR_FILE_NOT_FOUND
            case 21:   // ERROR_NOT_READY
            case 55:   // ERROR_DEV_NOT_EXIST
            case 433:  // ERROR_NO_SUCH_DEVICE
            case 1167: // ERROR_DEVICE_NOT_CONNECTED
                kind = MemoryAccessErrorKind.DeviceMissing;
                break;
            case 5:
                kind = MemoryAccessErrorKind.PermissionDenied;
                break;
            case 50:
                kind = MemoryAccessErrorKind.Unsupported;
                break;
            case 87:
            case 122:
                kind = MemoryAccessErrorKind.InvalidRequest;
                break;
            case 121:
            case 1460:
                kind = MemoryAccessErrorKind.Timeout;
                break;
            case 170:
                kind = MemoryAccessErrorKind.Busy;
                break;
            default:
                kind = MemoryAccessErrorKind.TransportFailure;
                break;
        }

        return new MemoryAccessError(kind, nativeCode);
    }

    private static string DecodeName(long value)
    {
        byte[] bytes = BitConverter.GetBytes(value);

        int length = Array.IndexOf(bytes, (byte)0);
        if (length < 0)
        {
            length = bytes.Length;
        }

        return Encoding.ASCII.GetString(bytes, 0, length);
    }

    private static byte GetPackedByte(long[] cells, int byteOffset)
    {
        int cell = byteOffset / sizeof(long);
        int shift = (byteOffset % sizeof(long)) * 8;

        return (byte)(cells[cell] >> shift);
    }

    private static void SetPackedByte(long[] cells, int byteOffset, byte value)
    {
        int cell = 4 + (byteOffset / sizeof(long));
        int shift = (byteOffset % sizeof(long)) * 8;

        cells[cell] |= (long)value << shift;
    }

    private static MemorySMBusControllerType ToControllerType(PawnIoMemoryModuleKind kind)
    {
        switch (kind)
        {
            case PawnIoMemoryModuleKind.IntelI801:
                return MemorySMBusControllerType.IntelI801;
            case PawnIoMemoryModuleKind.AmdPiix4:
                return MemorySMBusControllerType.AmdPiix4;
            case PawnIoMemoryModuleKind.NuvotonNct679x:
                return MemorySMBusControllerType.NuvotonNct679x;
            case PawnIoMemoryModuleKind.IntelSkylakeImc:
                return MemorySMBusControllerType.IntelSkylakeIMC;
            default:
                return MemorySMBusControllerType.Unknown;
        }
    }

    private sealed class PawnIoController
    {
        public PawnIoController(PawnIoMemoryModule module, int moduleIndex)
        {
            Module = module;
            ModuleIndex = moduleIndex;
        }

        public PawnIoMemoryModule Module { get; }

        public int ModuleIndex { get; }
    }
}
