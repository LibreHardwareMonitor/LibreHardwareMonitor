// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;
using System.Reflection;
using System.Runtime.Versioning;
using System.Security.Principal;
using System.Text;
using BlackSharp.Platform.Startup.Models;
using BlackSharp.Platform.Startup.Platform.Linux;
using BlackSharp.Platform.Startup.Utilities;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Services;
using Microsoft.Win32.TaskScheduler;
using ScheduledTask = Microsoft.Win32.TaskScheduler.Task;

namespace LibreHardwareMonitor.Avalonia.UI.Services;

/// <summary>
/// Reads and updates the Avalonia application's Windows or Linux sign-in entry.
/// </summary>
internal sealed class AppStartupService : IAppStartupService
{
    /// <summary>
    /// The display name for the application in startup entries.
    /// </summary>
    private const string ApplicationName = "LibreHardwareMonitor";

    /// <summary>
    /// The prefix for per-user Windows tasks created by the Avalonia application.
    /// </summary>
    private const string WindowsTaskPrefix = "LibreHardwareMonitor Avalonia ";

    /// <summary>
    /// The name of the desktop entry in the user's autostart directory.
    /// </summary>
    private const string LinuxDesktopFileName = "librehardwaremonitor-avalonia.desktop";

    /// <inheritdoc/>
    public bool IsSupported => OperatingSystem.IsWindows() || OperatingSystem.IsLinux();

    /// <inheritdoc/>
    public StartupRegistration GetRegistration()
    {
        if (OperatingSystem.IsWindows())
        {
            using var service = new TaskService();
            using var task = service.GetTask(WindowsTaskPrefix + GetWindowsUserSid());

            if (!IsActiveWindowsRegistration(task))
                return default;

            return new StartupRegistration(true, task.Definition.Settings.Priority switch
            {
                ProcessPriorityClass.Idle or ProcessPriorityClass.BelowNormal => StartupPriority.Low,
                ProcessPriorityClass.Normal => StartupPriority.Normal,
                ProcessPriorityClass.AboveNormal or ProcessPriorityClass.High or ProcessPriorityClass.RealTime => StartupPriority.High,
                _ => null
            });
        }

        return OperatingSystem.IsLinux() ? GetLinuxRegistration(GetLinuxDesktopEntryPath()) : default;
    }

    /// <inheritdoc/>
    public void SetEnabled(bool enabled, StartupPriority priority) =>
        SetRegistration(enabled, priority, requireActiveRegistration: false);

    /// <inheritdoc/>
    public void UpdatePriority(StartupPriority priority) =>
        SetRegistration(true, priority, requireActiveRegistration: true);

    /// <summary>
    /// Routes a sign-in registration change to the current operating system.
    /// </summary>
    /// <param name="enabled">Whether the registration should be enabled.</param>
    /// <param name="priority">The priority for an enabled registration.</param>
    /// <param name="requireActiveRegistration">Whether the current application must already have an active registration.</param>
    /// <exception cref="PlatformNotSupportedException">The operating system does not support desktop sign-in registration.</exception>
    private static void SetRegistration(bool enabled, StartupPriority priority, bool requireActiveRegistration)
    {
        if (OperatingSystem.IsWindows())
            SetWindowsEntryEnabled(enabled, priority, requireActiveRegistration);
        else if (OperatingSystem.IsLinux())
            SetLinuxEntryEnabled(GetLinuxDesktopEntryPath(), enabled, priority, requireActiveRegistration);
        else
            throw new PlatformNotSupportedException("Desktop sign-in registration requires Windows or Linux.");
    }

    /// <summary>
    /// Gets the security identifier of the current Windows user.
    /// </summary>
    /// <returns>The current user's security identifier.</returns>
    /// <exception cref="InvalidOperationException">The current user has no security identifier.</exception>
    [SupportedOSPlatform("windows")]
    private static string GetWindowsUserSid()
    {
        using var identity = WindowsIdentity.GetCurrent();

        return identity.User?.Value
            ?? throw new InvalidOperationException("The current Windows user has no security identifier.");
    }

    /// <summary>
    /// Creates, refreshes or removes the current user's Windows logon task.
    /// </summary>
    /// <param name="enabled">Whether the logon task should be registered.</param>
    /// <param name="priority">The process priority to configure when registering the logon task.</param>
    /// <param name="requireActiveRegistration">Whether the current application must already have an active logon task.</param>
    /// <exception cref="ArgumentOutOfRangeException">The logon task is being registered with an undefined priority.</exception>
    /// <exception cref="InvalidOperationException">An active logon task is required and the current application has none.</exception>
    [SupportedOSPlatform("windows")]
    private static void SetWindowsEntryEnabled(bool enabled, StartupPriority priority, bool requireActiveRegistration)
    {
        var userSid = GetWindowsUserSid();
        var taskName = WindowsTaskPrefix + userSid;

        using var service = new TaskService();
        using var task = service.GetTask(taskName);

        if (!enabled)
        {
            if (IsCurrentWindowsTask(task))
                service.RootFolder.DeleteTask(taskName, exceptionOnNotExists: false);

            return;
        }

        var processPriority = priority switch
        {
            StartupPriority.Low => ProcessPriorityClass.BelowNormal,
            StartupPriority.Normal => ProcessPriorityClass.Normal,
            StartupPriority.High => ProcessPriorityClass.AboveNormal,
            _ => throw new ArgumentOutOfRangeException(nameof(priority))
        };

        if (IsActiveWindowsRegistration(task))
        {
            // Update the priority of the task that launches this installation.
            if (task.Definition.Settings.Priority != processPriority)
            {
                task.Definition.Settings.Priority = processPriority;
                task.RegisterChanges();
            }

            return;
        }

        if (requireActiveRegistration)
            throw new InvalidOperationException("The application has no active sign-in entry.");

        // Register the priority with the rest of the per-user logon task definition.
        var command = CreateStartupCommand();
        var arguments = string.Join(" ", command.Arguments.Select(StartupArgumentQuoting.QuoteWindowsArgument));
        using var definition = service.NewTask();

        definition.RegistrationInfo.Description = ApplicationName;

        definition.Principal.UserId = userSid;
        definition.Principal.LogonType = TaskLogonType.InteractiveToken;
        definition.Principal.RunLevel = TaskRunLevel.LUA; // The UI does not require elevated privileges.

        definition.Triggers.Add(new LogonTrigger { UserId = userSid, Enabled = true });

        definition.Settings.MultipleInstances = TaskInstancesPolicy.IgnoreNew;
        definition.Settings.DisallowStartIfOnBatteries = false;
        definition.Settings.StopIfGoingOnBatteries = false;
        definition.Settings.StartWhenAvailable = true;
        definition.Settings.ExecutionTimeLimit = TimeSpan.Zero;
        definition.Settings.Priority = processPriority;

        definition.Actions.Add(new ExecAction(command.ExecutablePath, arguments, command.WorkingDirectory));

        using var registeredTask = service.RootFolder.RegisterTaskDefinition(
            taskName, definition, TaskCreation.CreateOrUpdate, userSid, null, TaskLogonType.InteractiveToken);
    }

    /// <summary>
    /// Resolves the desktop entry inside the user's XDG autostart directory.
    /// </summary>
    /// <returns>The desktop entry's absolute path.</returns>
    /// <exception cref="InvalidOperationException">No absolute configuration directory is available.</exception>
    private static string GetLinuxDesktopEntryPath()
    {
        var directory = LinuxDesktopAutostartRegistration.GetCurrentUserAutostartDirectory();

        if (!Path.IsPathFullyQualified(directory))
        {
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            if (!Path.IsPathFullyQualified(profile))
                throw new InvalidOperationException("The current user has no absolute configuration directory.");

            // XDG requires absolute paths. Use the profile default for a relative XDG_CONFIG_HOME value.
            directory = Path.Combine(profile, ".config", "autostart");
        }

        return Path.Combine(directory, LinuxDesktopFileName);
    }

    /// <summary>
    /// Reads the launch priority of an enabled desktop entry for this installation.
    /// </summary>
    /// <param name="entryPath">The path of the XDG desktop entry.</param>
    /// <returns>The enabled state and configured priority for this installation.</returns>
    private static StartupRegistration GetLinuxRegistration(string entryPath)
    {
        string[] lines;

        try
        {
            lines = File.ReadAllLines(entryPath);
        }
        catch (IOException exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return default;
        }

        if (lines.Any(line => line.Trim() is "Hidden=true" or "X-GNOME-Autostart-enabled=false"))
            return default;

        var commandLine = lines.FirstOrDefault(line => line.StartsWith("Exec=", StringComparison.Ordinal));

        if (commandLine == null)
            return default;

        ReadOnlySpan<char> arguments = commandLine.AsSpan("Exec=".Length);

        if (!TryReadDesktopArgument(ref arguments, out string executable))
            return default;

        List<string> startupArguments = [];

        // Read the desktop command arguments in launch order.
        while (!arguments.TrimStart().IsEmpty)
        {
            if (!TryReadDesktopArgument(ref arguments, out string argument))
                return default;

            startupArguments.Add(argument);
        }

        return IsCurrentInstallation(executable, startupArguments.FirstOrDefault())
            ? new StartupRegistration(true, LinuxStartupProcessPriority.GetRegisteredPriority(startupArguments))
            : default;
    }

    /// <summary>
    /// Checks the executable action of a registered Windows task.
    /// </summary>
    /// <param name="task">The registered task. A null value specifies a missing task.</param>
    /// <returns>Whether the task has a single action that starts this installation.</returns>
    [SupportedOSPlatform("windows")]
    private static bool IsCurrentWindowsTask(ScheduledTask task) =>
        task?.Definition.Actions.Count == 1 && task.Definition.Actions[0] is ExecAction action && IsCurrentWindowsCommand(action);

    /// <summary>
    /// Checks the task's state, executable action and logon triggers.
    /// </summary>
    /// <param name="task">The registered task. A null value specifies a missing task.</param>
    /// <returns>Whether an enabled task starts the current installation at sign-in.</returns>
    [SupportedOSPlatform("windows")]
    private static bool IsActiveWindowsRegistration(ScheduledTask task) =>
        task?.Enabled == true && IsCurrentWindowsTask(task) && HasEnabledLogonTrigger(task.Definition.Triggers);

    /// <summary>
    /// Checks the task's triggers for an enabled sign-in trigger.
    /// </summary>
    /// <param name="triggers">The triggers configured in the task definition.</param>
    /// <returns>Whether at least one sign-in trigger is enabled.</returns>
    [SupportedOSPlatform("windows")]
    private static bool HasEnabledLogonTrigger(IEnumerable<Trigger> triggers) =>
        triggers.Any(trigger => trigger is LogonTrigger { Enabled: true });

    /// <summary>
    /// Checks the executable and the assembly argument of a Windows logon action.
    /// </summary>
    /// <param name="action">The task's executable action.</param>
    /// <returns>Whether the action starts the current installation.</returns>
    [SupportedOSPlatform("windows")]
    private static bool IsCurrentWindowsCommand(ExecAction action)
    {
        string assemblyPath = action.Arguments?.Trim();

        if (assemblyPath?.Length >= 2 && assemblyPath[0] == '"' && assemblyPath[^1] == '"')
            assemblyPath = assemblyPath[1..^1];

        return IsCurrentInstallation(action.Path, assemblyPath);
    }

    /// <summary>
    /// Matches an existing executable to the current app host or managed entry assembly.
    /// </summary>
    /// <param name="executable">The registered executable path.</param>
    /// <param name="assemblyPath">The registered assembly argument. A null value specifies no assembly.</param>
    /// <returns>Whether the registration starts this installation.</returns>
    private static bool IsCurrentInstallation(string executable, string assemblyPath)
    {
        if (string.IsNullOrEmpty(executable) || !Path.IsPathFullyQualified(executable) || !File.Exists(executable))
            return false;

        bool windows = OperatingSystem.IsWindows();
        var comparison = windows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        string applicationAssembly = Assembly.GetEntryAssembly()?.Location;

        if (IsDotnetHost(executable))
            return File.Exists(applicationAssembly) && string.Equals(assemblyPath, applicationAssembly, comparison);

        if (string.Equals(executable, Environment.ProcessPath, comparison))
            return true;

        // Derive the standard app host path when the application is running through dotnet.
        return !string.IsNullOrEmpty(applicationAssembly) &&
               string.Equals(executable, Path.ChangeExtension(applicationAssembly, windows ? ".exe" : null), comparison);
    }

    /// <summary>
    /// Reads the next argument from a desktop entry command.
    /// </summary>
    /// <param name="command">The unread portion of the command.</param>
    /// <param name="argument">The decoded argument. A null value indicates an absent or incomplete argument.</param>
    /// <returns>Whether the command contains a complete argument.</returns>
    private static bool TryReadDesktopArgument(ref ReadOnlySpan<char> command, out string argument)
    {
        command = command.TrimStart();
        argument = null;

        if (command.IsEmpty)
            return false;

        if (command[0] != '"')
        {
            int separator = command.IndexOfAny(' ', '\t');
            int length = separator < 0 ? command.Length : separator;

            ReadOnlySpan<char> token = command[..length];

            if (token.Contains('"'))
                return false;

            argument = token.ToString().Replace("%%", "%", StringComparison.Ordinal);
            command = command[length..];
            return true;
        }

        StringBuilder value = new();

        // Decode the quoted argument until its closing quote.
        for (int index = 1; index < command.Length; ++index)
        {
            char character = command[index];

            if (character == '"')
            {
                if (index + 1 < command.Length && !char.IsWhiteSpace(command[index + 1]))
                    return false;

                argument = value.ToString().Replace("%%", "%", StringComparison.Ordinal);
                command = command[(index + 1)..];
                return true;
            }

            if (character == '\\' && index + 1 < command.Length)
                character = command[++index];

            value.Append(character);
        }

        return false;
    }

    /// <summary>
    /// Writes the Linux desktop entry for this installation.
    /// </summary>
    /// <param name="path">The absolute path of the XDG desktop entry.</param>
    /// <param name="enabled">Whether the desktop entry should exist.</param>
    /// <param name="priority">The process priority to configure when creating the desktop entry.</param>
    /// <param name="requireActiveRegistration">Whether the current application must already have an active desktop entry.</param>
    /// <exception cref="ArgumentOutOfRangeException">The desktop entry is being created with an undefined priority.</exception>
    /// <exception cref="InvalidOperationException">An active desktop entry is required and the current application has none.</exception>
    private static void SetLinuxEntryEnabled(string path, bool enabled, StartupPriority priority, bool requireActiveRegistration)
    {
        if (!enabled)
        {
            if (GetLinuxRegistration(path).IsEnabled)
                File.Delete(path);

            return;
        }

        if (requireActiveRegistration && !GetLinuxRegistration(path).IsEnabled)
            throw new InvalidOperationException("The application has no active sign-in entry.");

        var application = CreateStartupCommand();

        var command = new StartupCommand(application.ExecutablePath,
            [.. application.Arguments, LinuxStartupProcessPriority.CreateArgument(priority)], application.WorkingDirectory);

        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";

        try
        {
            LinuxDesktopAutostartRegistration.SetEnabled(temporaryPath, ApplicationName, command, true);
            File.Move(temporaryPath, path, true);
        }
        finally
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Ignore I/O and permission errors when deleting the temporary entry.
            }
        }
    }

    /// <summary>
    /// Builds the sign-in command for the running application host or dotnet executable.
    /// </summary>
    /// <returns>The executable, arguments and working directory to register.</returns>
    /// <exception cref="InvalidOperationException">The executable or managed entry assembly path is unavailable.</exception>
    private static StartupCommand CreateStartupCommand()
    {
        var executable = Environment.ProcessPath
            ?? throw new InvalidOperationException("The application executable path is unavailable.");

        var directory = AppContext.BaseDirectory;

        if (!IsDotnetHost(executable))
            return new StartupCommand(executable, [], directory);

        // A dotnet host needs the managed entry assembly as its first argument.
        var assemblyPath = Assembly.GetEntryAssembly()?.Location;

        if (string.IsNullOrEmpty(assemblyPath))
            throw new InvalidOperationException("The application entry assembly path is unavailable.");

        return new StartupCommand(executable, [assemblyPath], directory);
    }

    /// <summary>
    /// Checks whether an executable path names the dotnet host.
    /// </summary>
    /// <param name="executable">The executable path.</param>
    /// <returns>Whether the file name is dotnet, with or without an extension.</returns>
    private static bool IsDotnetHost(string executable) =>
        string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase);
}
