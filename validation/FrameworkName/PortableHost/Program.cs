// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;
using RPF.Wpf.Compatibility;

namespace RPF.FrameworkName.PortableHost;

/// <summary>Runs a genuine Microsoft-WPF-compiled fixture without changing its binary.</summary>
internal static class Program
{
    /// <summary>The independently compiled fixture's expected completion marker.</summary>
    private const int Success = 31;

    /// <summary>The measured name lookup count.</summary>
    private const int LookupIterations = 4096;

    /// <summary>Runs the field probe before separately resolving the new metadata type.</summary>
    /// <param name="args">An optional isolated signature-gap probe method.</param>
    /// <returns>Zero only after the requested fixture calls succeed.</returns>
    private static int Main(string[] args)
    {
        if (args.Length != 0 && args[0] == "lookup")
        {
            var allocation = WpfCompatibilityHost.Run(Path.Combine(AppContext.BaseDirectory, "NameLookupFixture.dll"), "NameCompatibilityFixture.LookupProbe", "Measure");
            Write(new { iterations = LookupIterations, allocatedBytes = allocation });
            return allocation >= 0 ? 0 : 1;
        }

        var path = Path.Combine(AppContext.BaseDirectory, "NameCompatibilityFixture.dll");
        var method = args.Length == 0 ? "ProbeProperty" : args[0];
        var type = args.Length == 0 ? "NameCompatibilityFixture.Entry" : "NameCompatibilityFixture.KnownSignatureGaps";
        try
        {
            var propertyResult = WpfCompatibilityHost.Run(path, type, method);
            if (args.Length != 0)
            {
                Write(new { success = true, method, propertyResult });
                return 0;
            }

            method = "ProbeMetadata";
            var metadataResult = WpfCompatibilityHost.Run(path, "NameCompatibilityFixture.Entry", method);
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
