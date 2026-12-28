namespace LibreHardwareMonitor.KernelDriver;

public struct SuperIoRuntimeRegistration
{
    public SuperIoRuntimeVendor Vendor { get; set; }

    public SuperIoRuntimeKind AccessKind { get; set; }

    public uint RawChipId { get; set; }

    public uint RawRevision { get; set; }

    public ushort ConfigIndexPort { get; set; }

    public ushort ConfigDataPort { get; set; }

    public ushort RuntimeIndexPort { get; set; }

    public ushort RuntimeDataPort { get; set; }

    public ushort RuntimeBankPort { get; set; }

    public ushort BaseAddress { get; set; }

    public byte LogicalDeviceNumber { get; set; }

    public byte BankSelectRegister { get; set; }

    public byte RuntimeAddressRegister { get; set; }

    public bool ValidateSelectedRegister { get; set; }
}
