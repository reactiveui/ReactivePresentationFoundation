// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using BenchmarkDotNet.Running;

namespace RPF.PropertySystem.Benchmarks;

/// <summary>Runs the dependency property change workloads.</summary>
internal static class Program
{
    /// <summary>Runs BenchmarkDotNet, or one workload in a loop for an EventPipe trace.</summary>
    /// <param name="args">BenchmarkDotNet arguments, or <c>--trace</c>, the workload name and the number of operations.</param>
    private static void Main(string[] args)
    {
        if (args is ["--trace", var workload, var count] && int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out var operations))
        {
            var benchmarks = new PropertyChangeBenchmarks();
            benchmarks.Setup();
            var inherited = new InheritedPropertyBenchmarks();
            inherited.Setup();
            Action operation = workload switch
            {
                "set" => benchmarks.SetChangingValue,
                "callback" => benchmarks.SetChangingValueWithCallback,
                "binding" => benchmarks.SetBindingSource,
                "inherited" => inherited.SetInheritedValue,
                "clear" => benchmarks.SetAndClearValue,
                "current" => benchmarks.SetCurrentChangingValue,
                "coerced" => benchmarks.SetCoercedValue,
                "unchanged" => benchmarks.SetUnchangedValue,
                "style" => benchmarks.ReplaceEqualStyleValue,
                _ => throw new ArgumentException("Unknown workload.", nameof(args)),
            };

            for (var index = 0; index < operations; index++)
            {
                operation();
            }

            return;
        }

        _ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}
