// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;

namespace LibreHardwareMonitor.Avalonia.UI.Services;

/// <summary>
/// Encodes and applies the nice value for a Linux sign-in launch.
/// </summary>
internal static class LinuxStartupProcessPriority
{
    /// <summary>
    /// The command-line prefix for the nice value passed by the desktop entry.
    /// </summary>
    private const string ArgumentPrefix = "--lhm-startup-nice=";

    /// <summary>
    /// The native selector for a Linux thread identifier or the calling thread.
    /// </summary>
    private const int ProcessSelector = 0;

    /// <summary>
    /// The native error for a thread identifier that no longer exists.
    /// </summary>
    private const int NoSuchProcessError = 3;

    /// <summary>
    /// Creates the sign-in command-line argument for the configured priority.
    /// </summary>
    /// <param name="priority">The startup priority to encode.</param>
    /// <returns>The argument with a Linux nice value of 5, 0 or -5.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The startup priority is undefined.</exception>
    internal static string CreateArgument(StartupPriority priority) =>
        ArgumentPrefix + GetNiceValue(priority).ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Reads the first nice argument from the registered desktop command.
    /// </summary>
    /// <param name="arguments">The decoded arguments of the desktop command. A null value supplies no arguments.</param>
    /// <returns>The configured startup priority. Commands with no nice argument use Normal. An invalid nice argument returns null.</returns>
    internal static StartupPriority? GetRegisteredPriority(IEnumerable<string> arguments)
    {
        string argument = FindPriorityArgument(arguments);
        return argument == null ? StartupPriority.Normal : DecodePriority(argument);
    }

    /// <summary>
    /// Applies a recognized sign-in nice value to the calling thread and the other current Linux threads.
    /// Logs failures to apply the priority.
    /// </summary>
    /// <param name="args">The application's command-line arguments. A null value supplies no priority.</param>
    internal static void Apply(string[] args)
    {
        if (!OperatingSystem.IsLinux())
            return;

        string argument = FindPriorityArgument(args);

        if (argument == null)
            return;

        var priority = DecodePriority(argument);

        if (!priority.HasValue)
            return;

        int nice = GetNiceValue(priority.Value);

        try
        {
            // Set the calling thread first. Linux tasks inherit the nice value of their creating thread.
            if (SetPriority(ProcessSelector, 0, nice) != 0)
            {
                Trace.TraceWarning("Could not set sign-in nice value {0} (errno {1}).", nice, Marshal.GetLastPInvokeError());
                return;
            }

            // Set the nice value for each thread listed in the process. A thread may exit during enumeration.
            foreach (var thread in Directory.EnumerateDirectories("/proc/self/task"))
            {
                if (!int.TryParse(Path.GetFileName(thread), NumberStyles.None, CultureInfo.InvariantCulture, out int threadId))
                    continue;

                if (SetPriority(ProcessSelector, threadId, nice) != 0)
                {
                    int error = Marshal.GetLastPInvokeError();

                    if (error != NoSuchProcessError)
                        Trace.TraceWarning("Could not set sign-in nice value for thread {0} (errno {1}).", threadId, error);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DllNotFoundException or EntryPointNotFoundException)
        {
            Trace.TraceWarning("Could not finish setting the sign-in process priority: {0}", exception.Message);
        }
    }

    /// <summary>
    /// Finds the first sign-in priority argument in launch order.
    /// </summary>
    /// <param name="arguments">The command-line arguments. A null value supplies no arguments.</param>
    /// <returns>The first argument with the priority prefix. A missing argument returns null.</returns>
    private static string FindPriorityArgument(IEnumerable<string> arguments) =>
        arguments?.FirstOrDefault(argument => argument.StartsWith(ArgumentPrefix, StringComparison.Ordinal));

    /// <summary>
    /// Maps the value in a sign-in priority argument to a startup priority.
    /// </summary>
    /// <param name="argument">The command-line argument with the priority prefix.</param>
    /// <returns>The corresponding priority. An unrecognized value returns null.</returns>
    private static StartupPriority? DecodePriority(string argument) => argument.AsSpan(ArgumentPrefix.Length) switch
    {
        "5" => StartupPriority.Low,
        "0" => StartupPriority.Normal,
        "-5" => StartupPriority.High,
        _ => null
    };

    /// <summary>
    /// Maps a startup priority to the corresponding Linux nice value.
    /// </summary>
    /// <param name="priority">The startup priority.</param>
    /// <returns>The numeric nice value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The startup priority is undefined.</exception>
    private static int GetNiceValue(StartupPriority priority) => priority switch
    {
        StartupPriority.Low => 5,
        StartupPriority.Normal => 0,
        StartupPriority.High => -5,
        _ => throw new ArgumentOutOfRangeException(nameof(priority))
    };

    /// <summary>
    /// Sets the nice value for one Linux thread.
    /// </summary>
    /// <param name="which">The native priority selector.</param>
    /// <param name="who">The thread identifier. Zero selects the calling thread.</param>
    /// <param name="priority">The requested nice value.</param>
    /// <returns>Zero on success. A nonzero value indicates an error.</returns>
    [DllImport("libc", EntryPoint = "setpriority", SetLastError = true)]
    private static extern int SetPriority(int which, int who, int priority);
}
