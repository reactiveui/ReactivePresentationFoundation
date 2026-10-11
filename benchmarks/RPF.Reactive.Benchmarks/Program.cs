// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;

namespace RPF.Reactive.Benchmarks;

/// <summary>Runs the reactive observable benchmarks, or a steady notification loop for an allocation trace.</summary>
internal static class Program
{
    /// <summary>The argument that selects the trace loop.</summary>
    private const string TraceArgument = "--trace";

    /// <summary>The default number of notifications of the trace loop.</summary>
    private const int DefaultNotifications = 1_000_000;

    /// <summary>Runs the selected benchmarks, or the trace loop with <c>--trace [notifications]</c>.</summary>
    /// <param name="args">BenchmarkDotNet arguments, or the trace arguments.</param>
    private static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == TraceArgument)
        {
            var notifications = args.Length > 1 ? int.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : DefaultNotifications;
            NotificationLoop.Run(notifications, Console.Out);
            return;
        }

        _ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}
