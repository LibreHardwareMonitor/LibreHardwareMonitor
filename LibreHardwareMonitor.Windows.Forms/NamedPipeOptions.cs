// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.

using System;
using System.Security.Principal;

namespace LibreHardwareMonitor.Windows.Forms;

internal sealed class NamedPipeOptions
{
    internal bool? Enabled { get; private set; }
    internal SecurityIdentifier Reader { get; private set; }

    internal static NamedPipeOptions Parse(string[] args)
    {
        NamedPipeOptions options = new();
        foreach (string argument in args)
        {
            string[] parts = argument.Split(['='], 2);
            string value = parts.Length == 2 ? parts[1] : null;
            switch (parts[0])
            {
                case "--named-pipe":
                    if (value == null || string.Equals(value, "on", StringComparison.OrdinalIgnoreCase))
                        options.Enabled = true;
                    else if (string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                        options.Enabled = false;
                    else
                        throw new ArgumentException("--named-pipe accepts on or off.");
                    break;
                case "--named-pipe-reader":
                    if (string.IsNullOrWhiteSpace(value) || !value.StartsWith("S-1-", StringComparison.OrdinalIgnoreCase))
                        throw new ArgumentException("--named-pipe-reader requires a Windows account or group SID.");
                    if (Software.OperatingSystem.IsUnix)
                        throw new ArgumentException("The local named pipe requires Windows.");
                    options.Reader = new SecurityIdentifier(value);
                    break;
            }
        }

        if (options.Enabled == true && Software.OperatingSystem.IsUnix)
            throw new ArgumentException("The local named pipe requires Windows.");
        if (options.Reader != null && options.Enabled != true)
            throw new ArgumentException("--named-pipe-reader requires --named-pipe or --named-pipe=on.");

        return options;
    }
}
