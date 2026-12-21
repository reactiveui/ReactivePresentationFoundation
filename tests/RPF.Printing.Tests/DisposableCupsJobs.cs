// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing.Spooling.Ipp;

namespace RPF.Printing.Tests;

/// <summary>Limits native job tests to an explicit disposable queue on the local CUPS socket.</summary>
internal static class DisposableCupsJobs
{
    /// <summary>Opens the local socket, ignoring remote server configuration.</summary>
    /// <returns>The transport connected to the local disposable CUPS server.</returns>
    internal static HttpIppTransport OpenTransport()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_TEST_DISPOSABLE_QUEUE") != "RPF-CI")
        {
            Skip.Test("Requires Linux and RPF_TEST_DISPOSABLE_QUEUE=RPF-CI with a disabled, accepting disposable queue.");
        }

        return new(new IppEndpoint(new Uri("http://localhost/"), "/run/cups/cups.sock"));
    }
}
