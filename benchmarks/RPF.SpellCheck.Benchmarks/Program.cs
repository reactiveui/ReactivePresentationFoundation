// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using BenchmarkDotNet.Running;

namespace RPF.SpellCheck.Benchmarks;

/// <summary>Runs the spell check benchmarks, or a check loop to trace.</summary>
internal static class Program
{
    /// <summary>Runs the selected benchmarks, or with <c>--check-loop &lt;stems&gt; &lt;rounds&gt;</c> checks the correct words of a compound dictionary in a loop for a trace.</summary>
    /// <param name="args">BenchmarkDotNet arguments, or the check loop arguments.</param>
    private static void Main(string[] args)
    {
        if (args is ["--check-loop", var size, var count] && int.TryParse(size, CultureInfo.InvariantCulture, out var stems) && int.TryParse(count, CultureInfo.InvariantCulture, out var rounds))
        {
            RunCheckLoop(stems, rounds, Console.Out);
            return;
        }

        _ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }

    /// <summary>Checks the correct words of a compound dictionary in a loop and reports the bytes the loop allocated on its thread.</summary>
    /// <param name="stems">The number of words of the list.</param>
    /// <param name="rounds">The number of times every word is checked.</param>
    /// <param name="output">The writer of the report.</param>
    private static void RunCheckLoop(int stems, int rounds, TextWriter output)
    {
        using var workload = CompoundSpellingWorkload.Create(stems);
        var correct = workload.CorrectWords;
        var accepted = 0;
        for (var index = 0; index < correct.Length; index++)
        {
            accepted += workload.IsCorrect(correct[index]) ? 1 : 0;
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var round = 0; round < rounds; round++)
        {
            for (var index = 0; index < correct.Length; index++)
            {
                accepted += workload.IsCorrect(correct[index]) ? 1 : 0;
            }
        }

        var elapsed = Stopwatch.GetElapsedTime(start);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        var checks = (long)rounds * correct.Length;
        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"checks {checks}, accepted {accepted}, {elapsed.TotalNanoseconds / checks:F1} ns per check, {(double)allocated / checks:F2} bytes per check"));
    }
}
