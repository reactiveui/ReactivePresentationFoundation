// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing.Spooling;
using System.Printing.Spooling.Ipp;
using System.Printing.Spooling.WinSpool;

namespace RPF.Printing.Tests;

/// <summary>Creates the real platform backend without the in-memory fallback.</summary>
internal static class NativePrintingFixture
{
    /// <summary>Gets the queue provisioned by the integration host.</summary>
    /// <returns>The configured queue name.</returns>
    internal static string QueueName()
    {
        var name = Environment.GetEnvironmentVariable("RPF_TEST_PRINTER");
        if (string.IsNullOrWhiteSpace(name))
        {
            Skip.Test("Set RPF_TEST_PRINTER to an installed local queue; requires Windows spooler or local CUPS.");
            return string.Empty;
        }

        return name;
    }

    /// <summary>Creates the HTTP transport owned by the test.</summary>
    /// <returns>The disposable transport.</returns>
    internal static HttpIppTransport CreateTransport() => new(new IppEndpoint(new Uri("http://localhost:631/"), null));

    /// <summary>Creates the native read-only integration backend.</summary>
    /// <param name="transport">The transport owned by the test.</param>
    /// <returns>The native backend.</returns>
    internal static IPrintSpooler CreateSpooler(HttpIppTransport transport) => OperatingSystem.IsWindows()
        ? new WinSpoolPrintSpooler(new WinSpoolNative(), Environment.MachineName)
        : new IppPrintSpooler(transport, Environment.MachineName);
}
