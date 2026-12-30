// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.FontInstance.Benchmarks;

/// <summary>Measures simple and composite outlines of an installed variable face on Windows.</summary>
public class InstalledOutlineBenchmarks
{
    /// <summary>The selected variable face.</summary>
    private GlyphTypeface _face = null!;

    /// <summary>The requested glyph.</summary>
    private ushort _glyph;

    /// <summary>Gets or sets the simple or composite character.</summary>
    [Params('A', 'é')]
    public char Character { get; set; } = 'A';

    /// <summary>Resolves an installed named instance without measuring catalog initialization.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var type = new Typeface(new FontFamily("Sitka Display"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        if (!type.TryGetGlyphTypeface(out _face!) || !string.Equals(Path.GetFileName(_face.FontUri.LocalPath), "SitkaVF.ttf", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("This workload requires the Windows Sitka variable font.");
        }

        _glyph = _face.CharacterToGlyphMap[Character];
    }

    /// <summary>Returns the bounds of the independently editable public outline.</summary>
    /// <returns>The design outline in device-independent units.</returns>
    [Benchmark]
    public Rect ReadInstalledOutline()
    {
        const double size = 12.5;
        return _face.GetGlyphOutline(_glyph, size, 0).Bounds;
    }
}
