// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using Microsoft.Win32;

namespace RPF.RecentLaunch.Benchmarks;

/// <summary>Measures construction of GTK recent-item launch commands.</summary>
public class RecentLaunchBenchmarks
{
    /// <summary>The prefix built before measurement.</summary>
    private string[] _prefix = null!;

    /// <summary>Gets or sets the encoded argument size scenario.</summary>
    [Params("ordinary", "chunked", "oversized")]
    public string Scenario { get; set; } = string.Empty;

    /// <summary>Prepares arguments outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        const int encodedArgumentLength = 20_000;
        const int oversizedArgumentCount = 8;
        const string program = "/usr/bin/rpf";
        var argument = Scenario switch
        {
            "ordinary" => "--profile=100%",
            "chunked" or "oversized" => new string('%', encodedArgumentLength),
            _ => throw new InvalidOperationException("Unknown scenario."),
        };
        _prefix = new string[(Scenario == "oversized" ? oversizedArgumentCount : 1) + 1];
        _prefix[0] = program;
        for (var index = 1; index < _prefix.Length; index++)
        {
            _prefix[index] = argument;
        }
    }

    /// <summary>Builds the per-item command from the prepared input.</summary>
    /// <returns>The GTK bookmark command.</returns>
    [Benchmark]
    public string ForBookmarkItem() => GtkRecentLaunchCommand.ForBookmarkItem("rpf", _prefix, "file:///tmp/space%20name");
}
