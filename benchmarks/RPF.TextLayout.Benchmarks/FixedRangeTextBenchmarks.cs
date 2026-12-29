// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Reads full and bounded text from a fixed viewer's automation range.</summary>
public class FixedRangeTextBenchmarks
{
    /// <summary>The viewer and its layout fixture.</summary>
    private readonly FixedUiaUnitBenchmarks _fixture = new();

    /// <summary>The range created after layout.</summary>
    private ITextRangeProvider _range = null!;

    /// <summary>Gets or sets the number of pages.</summary>
    [Params(4, 24)]
    public int Pages { get; set; }

    /// <summary>Gets or sets the maximum returned length.</summary>
    [Params(-1, 32)]
    public int Limit { get; set; }

    /// <summary>Builds and lays out the document once.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _fixture.Pages = Pages;
        _fixture.SetupDocument();
        _range = _fixture.DocumentRange;
    }

    /// <summary>Reads text through the UI Automation provider.</summary>
    /// <returns>The requested text.</returns>
    [Benchmark]
    public string Read() => _range.GetText(Limit);
}
