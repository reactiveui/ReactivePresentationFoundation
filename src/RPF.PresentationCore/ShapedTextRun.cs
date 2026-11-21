// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Media;

/// <summary>The glyphs of one font and direction of a shaped run of text.</summary>
/// <param name="Start">The position of the first character of the run in the text.</param>
/// <param name="Length">The number of characters of the run.</param>
/// <param name="FontFile">The path of the font file the glyphs belong to, or null when it is not known.</param>
/// <param name="FamilyName">The family name of the font, with which a font file is looked up when the path is not known; or null.</param>
/// <param name="Weight">The weight of the font.</param>
/// <param name="Style">The style of the font.</param>
/// <param name="Simulations">The bold and oblique styles the renderer simulates.</param>
/// <param name="IsRightToLeft">Whether the run is right to left.</param>
/// <param name="X">The distance from the left of the text to the left of the run.</param>
/// <param name="Width">The width of the run.</param>
/// <param name="GlyphIndices">The glyphs from the left of the run to its right.</param>
/// <param name="Advances">The advance of each glyph, which puts the glyph at the position the renderer draws it at.</param>
/// <param name="VerticalOffsets">The distance each glyph is raised above the baseline, or null for none.</param>
/// <param name="Clusters">The position, relative to the start of the run, of the first character of each glyph's cluster.</param>
public sealed record ShapedTextRun(
    int Start,
    int Length,
    string? FontFile,
    string? FamilyName,
    FontWeight Weight,
    FontStyle Style,
    StyleSimulations Simulations,
    bool IsRightToLeft,
    double X,
    double Width,
    IReadOnlyList<ushort> GlyphIndices,
    IReadOnlyList<double> Advances,
    IReadOnlyList<double>? VerticalOffsets,
    IReadOnlyList<int> Clusters)
{
    /// <summary>Gets the index of the face in its font file when the file is a collection (<c>.ttc</c>, <c>.otc</c>); zero otherwise.</summary>
    public int FaceIndex { get; init; }
}
