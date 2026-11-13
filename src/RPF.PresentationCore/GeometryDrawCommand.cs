// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Retains a live geometry with its fill and stroke resources.</summary>
/// <param name="Brush">The optional fill.</param>
/// <param name="Pen">The optional stroke.</param>
/// <param name="Geometry">The live geometry.</param>
public sealed record GeometryDrawCommand(Brush? Brush, Pen? Pen, Geometry Geometry) : DrawCommand
{
    /// <summary>Gets a value indicating whether the geometry represents value-based primitive arguments.</summary>
    internal bool IsGeneratedPrimitive { get; init; }

    /// <summary>Gets the glyph run the geometry outlines, so a writer of text such as XPS serialization can keep the run as text.</summary>
    internal GlyphRun? GlyphRun { get; init; }

    /// <summary>Gets the live clocks to preserve when producing an independent primitive drawing.</summary>
    internal IReadOnlyList<(DependencyProperty Property, AnimationClock? Clock)>? PrimitiveClocks { get; init; }
}
