// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.App.Smoke.Tests;

/// <summary>Describes how a published application starts on the current system.</summary>
internal static class ApplicationLauncher
{
    /// <summary>Creates the start information of a captured application process.</summary>
    /// <param name="application">The assembly, or the executable inside a macOS application bundle.</param>
    /// <returns>The start information, to which arguments and environment variables can be added.</returns>
    internal static ProcessStartInfo Create(string application)
    {
        var isAssembly = Path.GetExtension(application.AsSpan()).Equals(".dll", StringComparison.OrdinalIgnoreCase);
        var start = new ProcessStartInfo(isAssembly ? "dotnet" : application)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        if (isAssembly)
        {
            start.ArgumentList.Add(application);
        }

        return start;
    }
}
