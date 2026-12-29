// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// Partial Copyright (C) Michael Möller <mmoeller@openhardwaremonitor.org> and Contributors.
// All Rights Reserved.

using System;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using BlackSharp.Hardware.Localization;
using LibreHardwareMonitor.Windows.Forms.UI;

namespace LibreHardwareMonitor.Windows.Forms;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        StartupOptions options;
        try
        {
            options = StartupOptions.Parse(args);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }

        if (!AllRequiredFilesAvailable(showDialog: args.Length == 0))
            return 1;

        HardwareLocalization.Culture = CultureInfo.GetCultureInfo("en-US");

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (MainForm form = new MainForm(options))
        {
            if (form.SessionWebServerStartFailed)
            {
                Console.Error.WriteLine($"Could not start the web server on 127.0.0.1:{options.WebPort ?? 8085}.");
                return 1;
            }

            form.FormClosed += delegate
            {
                Application.Exit();
            };
            Application.Run();
        }

        return 0;
    }

    private static bool AllRequiredFilesAvailable(bool showDialog)
    {
        string directory = Path.GetDirectoryName(Application.ExecutablePath);
        string[] requiredFiles = ["Aga.Controls.dll", "LibreHardwareMonitorLib.dll", "OxyPlot.dll", "OxyPlot.WindowsForms.dll"];
        foreach (string fileName in requiredFiles)
        {
            if (File.Exists(Path.Combine(directory, fileName)))
                continue;

            string message = $"The following file could not be found: {fileName}\nPlease extract all files from the archive.";
            if (showDialog)
                MessageBox.Show(message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            else
                Console.Error.WriteLine(message);

            return false;
        }

        return true;
    }
}
