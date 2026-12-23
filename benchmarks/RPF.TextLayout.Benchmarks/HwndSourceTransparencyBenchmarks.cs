// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures public source construction with native child transparency parameters.</summary>
public class HwndSourceTransparencyBenchmarks
{
    /// <summary>Gets or sets whether the modern transparency flag is requested.</summary>
    [Params(false, true)]
    public bool Transparent { get; set; }

    /// <summary>Constructs and disposes the portable source using the public parameter contract.</summary>
    /// <returns>The effective layered state.</returns>
    [Benchmark]
    public bool CreateChild()
    {
        const int childStyle = 0x40000000;
        using var source = new HwndSource(new HwndSourceParameters("benchmark")
        {
            WindowStyle = childStyle,
            UsesPerPixelTransparency = Transparent,
            UsesPerPixelOpacity = !Transparent,
        });
        return source.UsesPerPixelOpacity;
    }
}
