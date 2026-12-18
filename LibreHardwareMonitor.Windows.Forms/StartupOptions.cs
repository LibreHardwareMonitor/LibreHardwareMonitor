// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using System.Collections.Generic;
using System.Globalization;

namespace LibreHardwareMonitor.Windows.Forms;

internal sealed class StartupOptions
{
    internal static readonly int[] UpdateIntervals = [250, 500, 1000, 2000, 5000, 10000];

    // Computer's hardware category names and their Windows Forms preference keys.
    private static readonly Dictionary<string, string> _categorySettings = new(StringComparer.OrdinalIgnoreCase)
    {
        ["motherboard"] = "mainboardMenuItem",
        ["cpu"] = "cpuMenuItem",
        ["memory"] = "ramMenuItem",
        ["gpu"] = "gpuMenuItem",
        ["powerMonitor"] = "powerMonitorMenuItem",
        ["controller"] = "fanControllerMenuItem",
        ["storage"] = "hddMenuItem",
        ["network"] = "nicMenuItem",
        ["psu"] = "psuMenuItem",
        ["battery"] = "batteryMenuItem"
    };

    private readonly HashSet<string> _enabledCategorySettings = new();

    internal bool WebServer { get; private set; }
    internal int? WebPort { get; private set; }
    internal bool WebNoAuth { get; private set; }
    internal bool AllowWebInterval { get; private set; }
    internal int? UpdateInterval { get; private set; }
    internal bool StartHidden { get; private set; }

    internal static bool IsSupportedUpdateInterval(int milliseconds) => Array.IndexOf(UpdateIntervals, milliseconds) >= 0;

    internal bool EnablesCategory(string settingName) => _enabledCategorySettings.Contains(settingName);

    private void EnableCategories(string value)
    {
        value = value?.Trim();
        if (string.Equals(value, "all", StringComparison.OrdinalIgnoreCase))
        {
            _enabledCategorySettings.UnionWith(_categorySettings.Values);
            return;
        }

        foreach (string token in (value ?? "").Split(','))
        {
            if (!_categorySettings.TryGetValue(token.Trim(), out string settingName))
                throw new ArgumentException("--enable-categories requires ALL or a comma-separated list of: " + string.Join(", ", _categorySettings.Keys) + ".");

            _enabledCategorySettings.Add(settingName);
        }
    }

    internal static StartupOptions Parse(string[] args)
    {
        StartupOptions options = new();
        foreach (string argument in args)
        {
            string[] parts = argument.Split(['='], 2);
            string value = parts.Length == 2 ? parts[1] : null;
            switch (parts[0])
            {
                case "--web-server" when value == null:
                    options.WebServer = true;
                    break;
                case "--web-port":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int port) || port < 1 || port > 65535)
                        throw new ArgumentException("--web-port requires a port number from 1 to 65535.");

                    options.WebPort = port;
                    break;
                case "--web-no-auth" when value == null:
                    options.WebNoAuth = true;
                    break;
                case "--allow-web-interval" when value == null:
                    options.AllowWebInterval = true;
                    break;
                case "--update-interval":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int interval) || !IsSupportedUpdateInterval(interval))
                        throw new ArgumentException("--update-interval requires one of the following values in milliseconds: " + string.Join(", ", UpdateIntervals) + ".");

                    options.UpdateInterval = interval;
                    break;
                case "--enable-categories":
                    options.EnableCategories(value);
                    break;
                case "--start-hidden" when value == null:
                    options.StartHidden = true;
                    break;
                default:
                    throw new ArgumentException("Unrecognized argument: " + argument);
            }
        }

        if (!options.WebServer && (options.WebPort.HasValue || options.WebNoAuth || options.AllowWebInterval))
            throw new ArgumentException("--web-port, --web-no-auth and --allow-web-interval require --web-server.");

        return options;
    }
}
