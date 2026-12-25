// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) Blacktempel.
// Partial copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

namespace LibreHardwareMonitor.KernelDriver.Hawk;

internal readonly struct PmtMessageProfile
{
    public PmtMessageProfile
    (
        uint enableMessage,
        uint versionMessage,
        uint transferMessage,
        uint transferArgument,
        uint setMessage,
        uint setArgument,
        uint addressMessage,
        uint addressArgument)
    {
        EnableMessage = enableMessage;
        VersionMessage = versionMessage;
        TransferMessage = transferMessage;
        TransferArgument = transferArgument;
        SetMessage = setMessage;
        SetArgument = setArgument;
        AddressMessage = addressMessage;
        AddressArgument = addressArgument;
    }

    public uint EnableMessage { get; }

    public uint VersionMessage { get; }

    public uint TransferMessage { get; }

    public uint TransferArgument { get; }

    public uint SetMessage { get; }

    public uint SetArgument { get; }

    public uint AddressMessage { get; }

    public uint AddressArgument { get; }
}
