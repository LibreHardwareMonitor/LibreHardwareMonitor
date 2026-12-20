// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace LibreHardwareMonitor.Windows.Forms.Utilities;

/// <summary>Local, read-only access to the same sensor tree served by /data.json.</summary>
internal sealed class LocalSensorPipe : IDisposable
{
    private const int Instances = 2;
    private const int MaxCommandBytes = 256;
    private const int MaxResponseBytes = 1024 * 1024;
    private static readonly byte[] Busy = Encoding.UTF8.GetBytes("{\"error\":\"busy\"}");
    private static readonly byte[] Unknown = Encoding.UTF8.GetBytes("{\"error\":\"unknown command\"}");
    private static readonly byte[] TooLarge = Encoding.UTF8.GetBytes("{\"error\":\"sensor tree exceeds 1 MiB\"}");

    private readonly NamedPipeServerStream[] _listeners = new NamedPipeServerStream[Instances];
    private readonly Func<byte[]> _readSnapshot;
    private int _stopped;

    internal LocalSensorPipe(Func<byte[]> readSnapshot, SecurityIdentifier reader)
    {
        _readSnapshot = readSnapshot;
        using WindowsIdentity owner = WindowsIdentity.GetCurrent();
        using Process process = Process.GetCurrentProcess();
        string name = $@"\\.\pipe\LibreHardwareMonitor.Snapshot.{process.Id}";
        // A secondary account needs data access, without the right to create more instances of the server.
        string readers = reader == null || reader == owner.User ? "" : $"(A;;0x12019b;;;{reader.Value})";
        RawSecurityDescriptor descriptor = new($"D:P(A;;GA;;;{owner.User.Value}){readers}");
        byte[] security = new byte[descriptor.BinaryLength];
        descriptor.GetBinaryForm(security, 0);
        GCHandle pin = GCHandle.Alloc(security, GCHandleType.Pinned);
        try
        {
            SecurityAttributes attributes = new() { Length = Marshal.SizeOf<SecurityAttributes>(), Descriptor = pin.AddrOfPinnedObject() };
            for (int i = 0; i < _listeners.Length; i++)
                _listeners[i] = Open(name, i == 0, ref attributes);
            foreach (NamedPipeServerStream pipe in _listeners)
                _ = Task.Run(() => ListenAsync(pipe));
        }
        catch
        {
            Dispose();
            throw;
        }
        finally
        {
            pin.Free();
        }
    }

    private static NamedPipeServerStream Open(string name, bool first, ref SecurityAttributes attributes)
    {
        const uint Duplex = 3, Overlapped = 0x40000000, FirstInstance = 0x80000, RejectRemoteClients = 8;
        // .NET Framework's pipe constructor cannot request PIPE_REJECT_REMOTE_CLIENTS. Windows enforces locality even for a granted SID.
        SafePipeHandle handle = CreateNamedPipe(name, Duplex | Overlapped | (first ? FirstInstance : 0), RejectRemoteClients, Instances,
                                                8192, 512, 0, ref attributes);
        try
        {
            if (handle.IsInvalid)
                throw new Win32Exception(Marshal.GetLastWin32Error());
            return new NamedPipeServerStream(PipeDirection.InOut, true, false, handle);
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SecurityAttributes
    {
        internal int Length;
        internal IntPtr Descriptor;
        internal int Inherit;
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateNamedPipeW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafePipeHandle CreateNamedPipe(string name, uint openMode, uint pipeMode, uint maxInstances,
                                                         uint outputSize, uint inputSize, uint timeout, ref SecurityAttributes attributes);

    private async Task ListenAsync(NamedPipeServerStream pipe)
    {
        byte[] length = new byte[sizeof(int)];
        byte[] command = new byte[MaxCommandBytes];
        while (Volatile.Read(ref _stopped) == 0)
        {
            bool connected = false;
            try
            {
                await pipe.WaitForConnectionAsync().ConfigureAwait(false);
                connected = true;
                while (await ReadExactlyAsync(pipe, length, length.Length).ConfigureAwait(false))
                {
                    int count = BitConverter.ToInt32(length, 0);
                    if (count <= 0 || count > command.Length || !await ReadExactlyAsync(pipe, command, count).ConfigureAwait(false))
                        break;

                    byte[] reply = Encoding.ASCII.GetString(command, 0, count) == "LATEST" ? _readSnapshot() ?? Busy : Unknown;
                    if (reply.Length > MaxResponseBytes)
                        reply = TooLarge;
                    byte[] size = BitConverter.GetBytes(reply.Length);
                    await pipe.WriteAsync(size, 0, size.Length).ConfigureAwait(false);
                    await pipe.WriteAsync(reply, 0, reply.Length).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                // An individual read or sensor-tree traversal must not terminate the listener serving the next connection.
                if (Volatile.Read(ref _stopped) == 0)
                    Debug.WriteLine($"Local sensor pipe request ended: {ex.Message}");
            }
            finally
            {
                try
                {
                    if (connected && Volatile.Read(ref _stopped) == 0)
                        pipe.Disconnect();
                }
                catch (IOException) { }
                catch (ObjectDisposedException) { }
            }
        }
    }

    private static async Task<bool> ReadExactlyAsync(Stream pipe, byte[] buffer, int count)
    {
        int offset = 0;
        while (offset < count)
        {
            int read = await pipe.ReadAsync(buffer, offset, count - offset).ConfigureAwait(false);
            if (read == 0)
                return false;
            offset += read;
        }
        return true;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _stopped, 1) != 0)
            return;
        foreach (NamedPipeServerStream pipe in _listeners)
            pipe?.Dispose();
    }
}
