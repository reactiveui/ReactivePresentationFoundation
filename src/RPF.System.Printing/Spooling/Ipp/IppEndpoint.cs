// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace System.Printing.Spooling.Ipp;

/// <summary>Where a print server listens for IPP requests: an HTTP address, and for a local CUPS server the path of its Unix domain socket.</summary>
/// <param name="Address">The HTTP address of the server.</param>
/// <param name="SocketPath">The path of the Unix domain socket to connect through; null to connect to the address.</param>
internal sealed record IppEndpoint(Uri Address, string? SocketPath)
{
    /// <summary>The port of IPP.</summary>
    private const int IppPort = 631;

    /// <summary>The address requests through a Unix domain socket name as their host.</summary>
    private static readonly Uri LocalAddress = new("http://localhost/");

    /// <summary>The paths CUPS creates its Unix domain socket at: on Linux, and on macOS.</summary>
    private static readonly string[] SocketPaths = ["/run/cups/cups.sock", "/private/var/run/cupsd"];

    /// <summary>Finds the CUPS server of this machine: the one the CUPS_SERVER variable names, else the one whose socket exists.</summary>
    /// <returns>The endpoint; null when the machine runs no CUPS server the print system can see.</returns>
    internal static IppEndpoint? FindCups() => FindCups(Environment.GetEnvironmentVariable("CUPS_SERVER"), File.Exists);

    /// <summary>Finds a CUPS server.</summary>
    /// <param name="configured">The value of the CUPS_SERVER variable: the path of a socket, or a host with an optional port; null or empty for none.</param>
    /// <param name="exists">Tells whether a socket exists at a path.</param>
    /// <returns>The endpoint; null when no server is configured and no socket exists.</returns>
    internal static IppEndpoint? FindCups(string? configured, Func<string, bool> exists)
    {
        if (!string.IsNullOrEmpty(configured))
        {
            return configured.StartsWith('/') ? new(LocalAddress, configured) : FromHost(configured);
        }

        foreach (var path in SocketPaths)
        {
            if (exists(path))
            {
                return new(LocalAddress, path);
            }
        }

        return null;
    }

    /// <summary>Creates the endpoint of a server named by its host and an optional port.</summary>
    /// <param name="host">The host, with or without a port.</param>
    /// <returns>The endpoint; null when the text is no host.</returns>
    private static IppEndpoint? FromHost(string host)
    {
        if (!Uri.TryCreate($"http://{host}/", UriKind.Absolute, out var address))
        {
            return null;
        }

        return new(address.IsDefaultPort ? new UriBuilder(address) { Port = IppPort }.Uri : address, null);
    }
}
