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
        NamedPipeOptions pipeOptions;
        try
        {
            pipeOptions = NamedPipeOptions.Parse(args);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }

        if (!AllRequiredFilesAvailable(showDialog: !pipeOptions.Enabled.HasValue))
            return pipeOptions.Enabled.HasValue ? 1 : 0;

        HardwareLocalization.Culture = CultureInfo.GetCultureInfo("en-US");

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (MainForm form = new MainForm(pipeOptions))
        {
            if (form.SessionPipeStartError != null)
            {
                Console.Error.WriteLine($"Could not start the local named pipe: {form.SessionPipeStartError}");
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

    private static bool IsFileAvailable(string fileName, bool showDialog)
    {
        string path = Path.GetDirectoryName(Application.ExecutablePath) + Path.DirectorySeparatorChar;
        if (!File.Exists(path + fileName))
        {
            string message = "The following file could not be found: " + fileName + "\nPlease extract all files from the archive.";
            if (showDialog)
                MessageBox.Show(message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            else
                Console.Error.WriteLine(message);
            return false;
        }
        return true;
    }

    private static bool AllRequiredFilesAvailable(bool showDialog)
    {
        if (!IsFileAvailable("Aga.Controls.dll", showDialog))
            return false;

        if (!IsFileAvailable("LibreHardwareMonitorLib.dll", showDialog))
            return false;

        if (!IsFileAvailable("OxyPlot.dll", showDialog))
            return false;

        if (!IsFileAvailable("OxyPlot.WindowsForms.dll", showDialog))
            return false;

        return true;
    }
}
