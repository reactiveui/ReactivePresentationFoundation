// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;

namespace FoundationRealCarrier.Consumer;

/// <summary>Runs the public type-forwarding reflection probe.</summary>
internal static class Program
{
    /// <summary>Runs the probe with the reviewed inputs.</summary>
    /// <param name="args">Pins, routes, framework, role, and carrier path.</param>
    /// <returns>Zero for successful reflection, one for failures, or two for invalid arguments.</returns>
    private static int Main(string[] args)
    {
        const int expectedArgumentCount = 5;
        const int usageExitCode = 2;
        if (args.Length != expectedArgumentCount)
        {
            TextWriter error = Console.Error;
            error.WriteLine("usage: Consumer reviewed-pins.json remaining-25.tsv tfm Compiler|Runtime carrier.dll");
            return usageExitCode;
        }

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(args[0]));
        var probe = new RuntimeProbe(document.RootElement, args);
        return probe.Run(Console.Out);
    }
}
