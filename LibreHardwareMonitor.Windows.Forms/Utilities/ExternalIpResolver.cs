// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace LibreHardwareMonitor.Windows.Forms.Utilities;

/// <summary>
/// Finds the public address seen on the internet for connections leaving from a given local address.
/// </summary>
internal sealed class ExternalIpResolver : IDisposable
{
    private const string Host = "api.ipify.org";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SuccessLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan FailureLifetime = TimeSpan.FromMinutes(1);

    private readonly Dictionary<string, Entry> _entries = new();

    public ExternalIpResolver()
    {
        NetworkChange.NetworkAddressChanged += NetworkAddressChanged;
    }

    public void Dispose()
    {
        NetworkChange.NetworkAddressChanged -= NetworkAddressChanged;
    }

    /// <summary>
    /// Returns the last known result without blocking and starts a new lookup when it is out of date.
    /// </summary>
    public string Get(string localAddress)
    {
        lock (_entries)
        {
            if (!_entries.TryGetValue(localAddress, out Entry entry))
                _entries.Add(localAddress, entry = new Entry());

            if (!entry.Pending && DateTime.UtcNow >= entry.Expires)
            {
                entry.Pending = true;
                _ = Task.Run(() => UpdateAsync(localAddress, entry));
            }

            return entry.Value;
        }
    }

    private void NetworkAddressChanged(object sender, EventArgs e)
    {
        // The same local address can lead to another public address after switching networks.
        lock (_entries)
            _entries.Clear();
    }

    private async Task UpdateAsync(string localAddress, Entry entry)
    {
        string result = null;

        try
        {
            using TcpClient client = new TcpClient(new IPEndPoint(IPAddress.Parse(localAddress), 0));
            Task<string> request = RequestAsync(client);
            if (await Task.WhenAny(request, Task.Delay(Timeout)).ConfigureAwait(false) == request)
            {
                result = await request.ConfigureAwait(false);
            }
            else
            {
                // Disposing the client aborts the request; observe the resulting exception.
                _ = request.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
            }
        }
        catch (Exception)
        {
            // Offline, no route from this adapter, blocked by a firewall etc.
        }

        lock (_entries)
        {
            entry.Value = result ?? "-";
            entry.Expires = DateTime.UtcNow + (result != null ? SuccessLifetime : FailureLifetime);
            entry.Pending = false;
        }
    }

    private static async Task<string> RequestAsync(TcpClient client)
    {
        IPAddress[] addresses = await Dns.GetHostAddressesAsync(Host).ConfigureAwait(false);
        await client.ConnectAsync(addresses.First(x => x.AddressFamily == AddressFamily.InterNetwork), 443).ConfigureAwait(false);

        using SslStream stream = new SslStream(client.GetStream());
        await stream.AuthenticateAsClientAsync(Host).ConfigureAwait(false);

        // HTTP/1.0 keeps the response unchunked and closes the connection afterwards.
        byte[] request = Encoding.ASCII.GetBytes($"GET / HTTP/1.0\r\nHost: {Host}\r\n\r\n");
        await stream.WriteAsync(request, 0, request.Length).ConfigureAwait(false);

        using StreamReader reader = new StreamReader(stream, Encoding.ASCII);
        string status = await reader.ReadLineAsync().ConfigureAwait(false);
        if (status == null || !status.Contains(" 200 "))
            return null;

        string line;
        while (!string.IsNullOrEmpty(line = await reader.ReadLineAsync().ConfigureAwait(false)))
        { }

        string body = await reader.ReadLineAsync().ConfigureAwait(false);
        return IPAddress.TryParse(body?.Trim(), out IPAddress address) ? address.ToString() : null;
    }

    private sealed class Entry
    {
        public string Value = "...";
        public DateTime Expires = DateTime.MinValue;
        public bool Pending;
    }
}
