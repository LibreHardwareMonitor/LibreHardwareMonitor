// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.LibraryLoader;

namespace LibreHardwareMonitor.Interop;

// Managed binding to the public C API in PresentMon 2.6.0 (API 3.4).
// API declarations: Copyright (C) 2017-2024 Intel Corporation, MIT (Licenses/PresentMon.txt).
// Load the middleware belonging to the installed service, as required by the SDK.
// No PresentMon binaries, ETW consumer, or hardware telemetry are bundled here.
internal sealed class PresentMon : IDisposable
{
    private const string DllName = "PresentMonAPI2.dll";
    private const int MaxSwapChains = 64;
    private const int FrameCapacity = 256;
    private FreeLibrarySafeHandle _module;
    private IntPtr _session;
    private IntPtr _query;
    private IntPtr _frameQuery;
    private uint _processId;
    private QueryElement[] _elements;
    private byte[] _blob;
    private byte[] _frames;
    private int _stride;
    private int _frameStride;
    private int _timestampOffset;
    private ulong _lastFrameTimestamp;

    internal PresentMon(string path)
    {
        try
        {
            OpenSession(path);
            RegisterFpsQuery();
            RegisterTimestampQuery();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private unsafe void OpenSession(string path)
    {
        if (!Path.IsPathRooted(path) || !File.Exists(path) ||
            !string.Equals(Path.GetFileName(path), DllName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The registered PresentMon middleware path is unavailable.");

        // Preload the registered service DLL so DllImport can bind by name without changing the process search path.
        fixed (char* pathPointer = path)
        {
            HMODULE module = PInvoke.LoadLibraryEx(pathPointer, default,
                LOAD_LIBRARY_FLAGS.LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR | LOAD_LIBRARY_FLAGS.LOAD_LIBRARY_SEARCH_SYSTEM32);
            _module = new FreeLibrarySafeHandle((IntPtr)module, true);
        }

        if (_module.IsInvalid)
            throw new Win32Exception(Marshal.GetLastWin32Error());

        int status = pmGetApiVersion(out ApiVersion version);
        if (status != 0)
            throw new InvalidOperationException($"PresentMon: Get API version failed (PM_STATUS {status}).");

        if (version.Major != 3 || version.Minor < 4)
            throw new InvalidOperationException($"PresentMon API 3.4 or newer 3.x is required; found {version.Major}.{version.Minor}.");

        status = pmOpenSession(out _session);
        if (status != 0)
            throw new InvalidOperationException($"PresentMon: Open session failed (PM_STATUS {status}).");

        // Flush more frequently than the query offset to include the last completed frames.
        status = pmSetEtwFlushPeriod(_session, 100);
        if (status != 0)
            throw new InvalidOperationException($"PresentMon: Set ETW flush period failed (PM_STATUS {status}).");
    }

    private void RegisterFpsQuery()
    {
        _elements =
        [
            new QueryElement { Metric = Metric.SwapChainAddress, Stat = Statistic.NewestPoint },
            new QueryElement { Metric = Metric.PresentedFps, Stat = Statistic.Average },
            new QueryElement { Metric = Metric.DisplayedFps, Stat = Statistic.Average }
        ];

        // Average over one second, ending 200 ms behind real time so display events can arrive.
        int status = pmRegisterDynamicQuery(_session, out _query, _elements, (ulong)_elements.Length, 1000, 200);
        if (status != 0)
            throw new InvalidOperationException($"PresentMon: Register FPS query failed (PM_STATUS {status}).");

        // The SDK writes offsets back into each element. Fields need not be contiguous.
        ulong end = 0;
        foreach (QueryElement element in _elements)
        {
            if (element.DataSize != 8 || element.DataOffset > 4096)
                throw new InvalidOperationException("Unexpected PresentMon query layout.");

            end = Math.Max(end, element.DataOffset + element.DataSize);
        }

        // Dynamic query records are padded to 16 bytes by the 3.4 middleware.
        _stride = checked((int)((end + 15) & ~15UL));
        _blob = new byte[_stride * MaxSwapChains];
    }

    private void RegisterTimestampQuery()
    {
        // Dynamic queries can retain the last value when rendering stops. Use frame
        // timestamps to reject stale results instead of treating cached FPS as live data.
        QueryElement[] frameElements = [new QueryElement { Metric = Metric.CpuStartQpc, Stat = Statistic.None }];

        int status = pmRegisterFrameQuery(_session, out _frameQuery, frameElements, 1, out uint frameSize);
        if (status != 0)
            throw new InvalidOperationException($"PresentMon: Register freshness query failed (PM_STATUS {status}).");

        if (frameSize < 8 || frameSize > 4096 ||
            frameElements[0].DataSize != 8 || frameElements[0].DataOffset > frameSize - 8)
            throw new InvalidOperationException("Unexpected PresentMon frame query layout.");

        _frameStride = (int)frameSize;
        _timestampOffset = (int)frameElements[0].DataOffset;
        _frames = new byte[_frameStride * FrameCapacity];
    }

    internal static string GetInstalledPath()
    {
        using RegistryKey machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using RegistryKey key = machine.OpenSubKey(@"SOFTWARE\INTEL\PresentMon\Service");
        return key?.GetValue("sharedMiddlewarePath") as string
            ?? throw new InvalidOperationException("PresentMon Service is not installed. Install PresentMon 2.6 or newer.");
    }

    internal void Track(uint processId)
    {
        if (_processId == processId)
            return;

        if (_processId != 0)
        {
            uint previous = _processId;
            _processId = 0;

            int status = pmStopTrackingProcess(_session, previous);
            if (status != 0)
                throw new InvalidOperationException($"PresentMon: Stop tracking failed (PM_STATUS {status}).");
        }

        _lastFrameTimestamp = 0;

        if (processId != 0)
        {
            int status = pmStartTrackingProcess(_session, processId);
            if (status != 0)
                throw new InvalidOperationException($"PresentMon: Start tracking failed (PM_STATUS {status}).");

            _processId = processId;
        }
    }

    internal (float? Presented, float? Displayed, ulong SwapChain) Poll()
    {
        if (_processId == 0 || !HasRecentFrames())
            return default;

        uint swapChains = MaxSwapChains;
        Array.Clear(_blob, 0, _blob.Length);

        int status = pmPollDynamicQuery(_query, _processId, _blob, ref swapChains);
        if (status != 0)
            throw new InvalidOperationException($"PresentMon: Poll FPS failed (PM_STATUS {status}).");

        if (swapChains > MaxSwapChains)
            throw new InvalidOperationException("Invalid PresentMon swap chain count.");

        (float? Presented, float? Displayed, ulong SwapChain) result = default;
        for (int i = 0; i < swapChains; i++)
        {
            int offset = i * _stride;
            ulong address = BitConverter.ToUInt64(_blob, offset + (int)_elements[0].DataOffset);
            float? presented = ValidFps(BitConverter.ToDouble(_blob, offset + (int)_elements[1].DataOffset));
            float? displayed = ValidFps(BitConverter.ToDouble(_blob, offset + (int)_elements[2].DataOffset));

            // Select the busiest swap chain when a process has several.
            if (address != 0 && presented > 0 && (!result.Presented.HasValue || presented > result.Presented))
                result = (presented, displayed, address);
        }

        return result;
    }

    private bool HasRecentFrames()
    {
        // Bound work even if a client polls slowly or an application produces many frames.
        for (int batch = 0; batch < 16; batch++)
        {
            uint count = FrameCapacity;

            int status = pmConsumeFrames(_frameQuery, _processId, _frames, ref count);
            if (status != 0)
                throw new InvalidOperationException($"PresentMon: Read frame timestamps failed (PM_STATUS {status}).");

            if (count > FrameCapacity)
                throw new InvalidOperationException("Invalid PresentMon frame count.");

            for (int i = 0; i < count; i++)
                _lastFrameTimestamp = Math.Max(_lastFrameTimestamp, BitConverter.ToUInt64(_frames, i * _frameStride + _timestampOffset));

            if (count < FrameCapacity)
                break;
        }

        // CPU_START_QPC and Stopwatch use the same Windows performance counter.
        ulong now = (ulong)Stopwatch.GetTimestamp();
        return _lastFrameTimestamp != 0 && _lastFrameTimestamp <= now &&
               now - _lastFrameTimestamp <= 2UL * (ulong)Stopwatch.Frequency;
    }

    private static float? ValidFps(double value) =>
        double.IsNaN(value) || double.IsInfinity(value) || value < 0 || value > float.MaxValue ? null : (float)value;

    public void Dispose()
    {
        if (_session != IntPtr.Zero)
        {
            if (_processId != 0)
                pmStopTrackingProcess(_session, _processId);

            if (_frameQuery != IntPtr.Zero)
                pmFreeFrameQuery(_frameQuery);

            if (_query != IntPtr.Zero)
                pmFreeDynamicQuery(_query);

            pmCloseSession(_session);
        }

        _processId = 0;
        _frameQuery = _query = _session = IntPtr.Zero;
        _module?.Dispose();
        _module = null;
    }

    // Numeric values and field widths follow PresentMonAPI.h, API 3.4.
    private enum Metric
    {
        SwapChainAddress = 1,
        CpuStartQpc = 7,
        DisplayedFps = 11,
        PresentedFps = 12
    }

    private enum Statistic
    {
        None = 0,
        Average = 1,
        NewestPoint = 12
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct QueryElement
    {
        public Metric Metric;
        public Statistic Stat;
        public uint DeviceId;
        public uint ArrayIndex;
        public ulong DataOffset;
        public ulong DataSize;
    }

    [StructLayout(LayoutKind.Sequential, Size = 40)]
    private struct ApiVersion
    {
        public ushort Major;
        public ushort Minor;
        public ushort Patch;
    }

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int pmGetApiVersion(out ApiVersion version);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int pmOpenSession(out IntPtr session);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int pmCloseSession(IntPtr session);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int pmSetEtwFlushPeriod(IntPtr session, uint periodMs);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int pmStartTrackingProcess(IntPtr session, uint processId);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int pmStopTrackingProcess(IntPtr session, uint processId);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int pmRegisterDynamicQuery(IntPtr session, out IntPtr query, [In, Out] QueryElement[] elements, ulong count, double window, double offset);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int pmFreeDynamicQuery(IntPtr query);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int pmPollDynamicQuery(IntPtr query, uint processId, [Out] byte[] data, ref uint count);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int pmRegisterFrameQuery(IntPtr session, out IntPtr query, [In, Out] QueryElement[] elements, ulong count, out uint size);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int pmFreeFrameQuery(IntPtr query);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int pmConsumeFrames(IntPtr query, uint processId, [Out] byte[] data, ref uint count);
}
