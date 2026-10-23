// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;

namespace RPF.Linux.AtSpi.Benchmarks;

/// <summary>Runs the accessibility benchmarks selected on the command line, for example <c>--filter *Mirror*</c>.</summary>
internal static class Program
{
    /// <summary>Starts the benchmark switcher.</summary>
    /// <param name="args">The command line.</param>
    /// <returns>The exit code.</returns>
    internal static int Main(string[] args)
    {
        _ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
        return 0;
    }
}
