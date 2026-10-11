// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;
using RPF.Wpf.Compatibility;

namespace RPF.MetadataPrerequisite.PortableHost;

/// <summary>Runs a genuine Microsoft-WPF-compiled fixture without changing its binary.</summary>
internal static class Program
{
    /// <summary>The independently compiled fixture's expected completion marker.</summary>
    private const int Success = 31;

    /// <summary>The number of measured metadata lookups.</summary>
    private const int LookupIterations = 4096;

    /// <summary>Runs the genuine metadata fixture or the separately compiled lookup allocation observer.</summary>
    /// <param name="args">An optional lookup mode marker.</param>
    /// <returns>Zero only after the requested observations succeed.</returns>
    private static int Main(string[] args)
    {
        if (args.Length != 0)
        {
            var allocation = WpfCompatibilityHost.Run(Path.Combine(AppContext.BaseDirectory, "MetadataLookupFixture.dll"), "MetadataCompatibilityFixture.LookupProbe", "Measure");
            Write(new { iterations = LookupIterations, allocatedBytes = allocation });
            return allocation >= 0 ? 0 : 1;
        }

        var path = Path.Combine(AppContext.BaseDirectory, "MetadataCompatibilityFixture.dll");
        var method = "ProbePropertyMetadata";
        try
        {
            var propertyResult = WpfCompatibilityHost.Run(path, "MetadataCompatibilityFixture.Entry", method);
            method = "ProbeUIPropertyMetadata";
            var metadataResult = WpfCompatibilityHost.Run(path, "MetadataCompatibilityFixture.Entry", method);
            var success = propertyResult == Success && metadataResult == Success;
            Write(new { success, propertyResult, metadataResult });
            return success ? 0 : 1;
        }
        catch (Exception exception)
        {
            Write(new { success = false, method, exceptionType = exception.GetType().FullName, exception.Message });
            return 1;
        }
    }

    /// <summary>Retains the actual result independently of console availability.</summary>
    /// <typeparam name="T">The observation record type.</typeparam>
    /// <param name="value">The actual observation.</param>
    private static void Write<T>(T value) => File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "observed.json"), JsonSerializer.Serialize(value));
}
