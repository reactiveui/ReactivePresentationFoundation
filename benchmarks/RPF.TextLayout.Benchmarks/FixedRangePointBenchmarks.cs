// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures hit testing and text search on pages with explicit glyph origins.</summary>
public class FixedRangePointBenchmarks
{
    /// <summary>The document viewer.</summary>
    private readonly FixedUiaUnitBenchmarks _fixture = new();

    /// <summary>Gets or sets the number of pages.</summary>
    [Params(1, 4)]
    public int Pages { get; set; }

    /// <summary>Builds the viewer and positions the glyphs.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _fixture.Pages = Pages;
        _fixture.SetupDocument(true);
    }

    /// <summary>Hits the first visible line.</summary>
    /// <returns>The insertion range.</returns>
    [Benchmark]
    public ITextRangeProvider Hit() => _fixture.HitFirstLine();

    /// <summary>Searches for a word on the last page.</summary>
    /// <returns>Whether the word was found.</returns>
    [Benchmark]
    public int Search() => _fixture.FindTheNeedle();
}
