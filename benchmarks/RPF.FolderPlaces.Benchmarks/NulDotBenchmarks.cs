// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using RPF.FolderLinkAot.Tests;

namespace RPF.FolderPlaces.Benchmarks;

/// <summary>Measures the shared resolver with normal and NUL-terminated dot places.</summary>
public class NulDotBenchmarks
{
    /// <summary>The source-linked resolver adapter.</summary>
    private SingleDotBenchmarkAdapter _adapter = null!;

    /// <summary>Gets or sets the named input scenario.</summary>
    [Params("fixture", "dot-nul")]
    public string Scenario { get; set; } = string.Empty;

    /// <summary>Prepares the input and optionally checks the expected implementation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _adapter = new(Scenario == "dot-nul" ? ".\0ignored" : "fixture");
        var expected = Environment.GetEnvironmentVariable("RPF_BENCHMARK_NUL_EXPECTATION");
        if (Scenario == "dot-nul" && expected is not null)
        {
            var shouldAccept = expected switch
            {
                "accept" => true,
                "reject" => false,
                _ => throw new InvalidOperationException("Unknown benchmark expectation."),
            };
            if (_adapter.RunShared() != shouldAccept)
            {
                throw new InvalidOperationException("The benchmark loaded unexpected resolver behavior.");
            }
        }
    }

    /// <summary>Runs resolution and consumes the result or rejection.</summary>
    /// <returns>Whether the input was accepted.</returns>
    [Benchmark]
    public bool Shared() => _adapter.RunShared();
}
