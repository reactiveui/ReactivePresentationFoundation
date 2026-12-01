// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Holds the glyphs and positions of one shaped run.</summary>
/// <param name="codepoints">The glyph identifiers.</param>
/// <param name="clusters">The input offsets of the glyph clusters.</param>
/// <param name="points">The positioned glyph origins.</param>
/// <param name="width">The total run advance.</param>
internal sealed class SkiaShapingResult(uint[] codepoints, uint[] clusters, SKPoint[] points, float width)
{
    /// <summary>Gets the glyph identifiers.</summary>
    internal uint[] Codepoints { get; } = codepoints;

    /// <summary>Gets the input offsets of the glyph clusters.</summary>
    internal uint[] Clusters { get; } = clusters;

    /// <summary>Gets the positioned glyph origins.</summary>
    internal SKPoint[] Points { get; } = points;

    /// <summary>Gets the total run advance.</summary>
    internal float Width { get; } = width;
}
