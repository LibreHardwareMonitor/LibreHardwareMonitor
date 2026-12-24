// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System.Collections.Generic;

namespace LibreHardwareMonitor.Hardware.Network;

/// <summary>
/// Additional information exposed by network adapter hardware.
/// </summary>
public interface INetworkHardware : IHardware
{
    /// <summary>
    /// Gets the local IPv4 addresses of the adapter. Empty when the adapter is not connected.
    /// </summary>
    IReadOnlyList<string> IPv4Addresses { get; }
}
