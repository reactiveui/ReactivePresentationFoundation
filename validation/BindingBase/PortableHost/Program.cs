// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;
using RPF.Wpf.Compatibility;

namespace RPF.BindingBase.PortableHost;

/// <summary>Runs an unchanged Microsoft-reference-compiled binding fixture in the real compatibility loader.</summary>
internal static class Program
{
    /// <summary>The independent fixture's completion marker.</summary>
    private const int Success = 31;

    /// <summary>Runs one independently compiled entry method and retains its actual observation.</summary>
    /// <param name="args">The requested fixture method.</param>
    /// <returns>Zero after a successful observation.</returns>
    private static int Main(string[] args)
    {
        var method = args.Length == 0 ? "ProbeHierarchyAndTransfers" : args[0];
        try
        {
            var sourceSdk = method == "ProbeSourceSdk";
            var file = sourceSdk ? "BindingSourceSdk.dll" : "BindingBaseCompatibilityFixture.dll";
            var type = sourceSdk ? "BindingSourceSdk.BindingCard" : "BindingBaseCompatibilityFixture.Entry";
            var result = WpfCompatibilityHost.Run(Path.Combine(AppContext.BaseDirectory, file), type, sourceSdk ? "Probe" : method);
            Write(new { method, success = result == Success, result });
            return result == Success ? 0 : 1;
        }
        catch (Exception error)
        {
            Write(new { method, success = false, exceptionType = error.GetType().FullName, error.Message });
            return 1;
        }
    }

    /// <summary>Retains the actual result independently of console output.</summary>
    /// <typeparam name="T">The observation record.</typeparam>
    /// <param name="observation">The observation to retain.</param>
    private static void Write<T>(T observation) => File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "observed.json"), JsonSerializer.Serialize(observation));
}
