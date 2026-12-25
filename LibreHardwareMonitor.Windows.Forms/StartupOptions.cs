// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LibreHardwareMonitor.Windows.Forms;

internal sealed class StartupOptions
{
    internal static readonly int[] UpdateIntervals = [250, 500, 1000, 2000, 5000, 10000];

    // Computer's hardware category names and their Windows Forms preference keys.
    internal static IReadOnlyDictionary<string, string> CategorySettings { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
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

    internal bool? WebServer { get; private set; }
    internal int? WebPort { get; private set; }
    internal bool WebNoAuth { get; private set; }
    internal bool AllowWebConfig { get; private set; }
    internal int? UpdateInterval { get; private set; }
    internal bool StartHidden { get; private set; }

    internal static bool IsSupportedUpdateInterval(int milliseconds) => Array.IndexOf(UpdateIntervals, milliseconds) >= 0;

    internal bool EnablesCategory(string settingName) => _enabledCategorySettings.Contains(settingName);

    internal static bool TryParseCategories(string value, out string[] names)
    {
        if (string.Equals(value?.Trim(), "all", StringComparison.OrdinalIgnoreCase))
        {
            names = CategorySettings.Keys.ToArray();
            return true;
        }

        var selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string token in (value ?? "").Split(','))
        {
            string name = token.Trim();
            if (!CategorySettings.ContainsKey(name))
            {
                names = null;
                return false;
            }
            selected.Add(name);
        }

        names = CategorySettings.Keys.Where(selected.Contains).ToArray();
        return true;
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
                case "--web-server":
                    if (value == null || string.Equals(value, "on", StringComparison.OrdinalIgnoreCase))
                        options.WebServer = true;
                    else if (string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                        options.WebServer = false;
                    else
                        throw new ArgumentException("--web-server accepts on or off.");
                    break;
                case "--web-port":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int port) || port < 1 || port > 65535)
                        throw new ArgumentException("--web-port requires a port number from 1 to 65535.");

                    options.WebPort = port;
                    break;
                case "--web-no-auth" when value == null:
                    options.WebNoAuth = true;
                    break;
                case "--allow-web-config" when value == null:
                    options.AllowWebConfig = true;
                    break;
                case "--update-interval":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int interval) || !IsSupportedUpdateInterval(interval))
                        throw new ArgumentException("--update-interval requires one of the following values in milliseconds: " + string.Join(", ", UpdateIntervals) + ".");

                    options.UpdateInterval = interval;
                    break;
                case "--enable-categories":
                    if (!TryParseCategories(value, out string[] names))
                        throw new ArgumentException("--enable-categories requires ALL or a comma-separated list of: " + string.Join(", ", CategorySettings.Keys) + ".");

                    foreach (string name in names)
                        options._enabledCategorySettings.Add(CategorySettings[name]);
                    break;
                case "--start-hidden" when value == null:
                    options.StartHidden = true;
                    break;
                default:
                    throw new ArgumentException("Unrecognized argument: " + argument);
            }
        }

        if (options.WebServer != true && (options.WebPort.HasValue || options.WebNoAuth || options.AllowWebConfig))
            throw new ArgumentException("--web-port, --web-no-auth and --allow-web-config require --web-server or --web-server=on.");

        return options;
    }
}
