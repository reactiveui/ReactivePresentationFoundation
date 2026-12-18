// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Defines immutable raw glyph data without applying rasterizer behavior.</summary>
internal sealed partial class OpenTypeGlyphGraph
{
    /// <summary>Bounds the work and allocations of decoding one reachable glyph graph.</summary>
    /// <param name="MaximumGlyphs">The positive maximum number of unique decoded glyph nodes.</param>
    /// <param name="MaximumPoints">The nonnegative total simple-glyph point budget across unique nodes.</param>
    /// <param name="MaximumComponents">The nonnegative total component-record budget across unique nodes.</param>
    /// <param name="MaximumInstructionBytes">The nonnegative total copied glyph-instruction byte budget.</param>
    /// <param name="MaximumDepth">The nonnegative maximum number of component edges on a root-to-leaf path.</param>
    internal readonly record struct ReadLimits(int MaximumGlyphs, int MaximumPoints, int MaximumComponents, int MaximumInstructionBytes, int MaximumDepth);

    /// <summary>Stores the font's declared maximum-profile values used for outline rendering.</summary>
    /// <param name="MaxPoints">The declared point limit for a simple glyph.</param>
    /// <param name="MaxContours">The declared contour limit for a simple glyph.</param>
    /// <param name="MaxCompositePoints">The declared flattened point limit for a composite glyph.</param>
    /// <param name="MaxCompositeContours">The declared flattened contour limit for a composite glyph.</param>
    /// <param name="MaxComponentElements">The declared direct component limit for a composite glyph.</param>
    /// <param name="MaxComponentDepth">The declared maximum component-edge depth.</param>
    internal readonly record struct MaximumProfile(ushort MaxPoints, ushort MaxContours, ushort MaxCompositePoints, ushort MaxCompositeContours, ushort MaxComponentElements, ushort MaxComponentDepth);

    /// <summary>Stores declared glyph-header bounds rather than recomputed curve bounds.</summary>
    /// <param name="XMin">The signed minimum x coordinate.</param>
    /// <param name="YMin">The signed minimum y coordinate.</param>
    /// <param name="XMax">The signed maximum x coordinate.</param>
    /// <param name="YMax">The signed maximum y coordinate.</param>
    internal readonly record struct GlyphBounds(short XMin, short YMin, short XMax, short YMax);

    /// <summary>Stores one accumulated point and its expanded source flags; the coordinates are integers except in the exact outlines of a variable font instance.</summary>
    /// <param name="X">The accumulated x coordinate in design units.</param>
    /// <param name="Y">The accumulated y coordinate in design units.</param>
    /// <param name="Flags">The logical flags with the storage-only repeat bit cleared.</param>
    internal readonly record struct GlyphPoint(double X, double Y, byte Flags);

    /// <summary>Stores signed F2DOT14 values without applying a transform or offset policy.</summary>
    /// <param name="XScale">The raw xscale coefficient.</param>
    /// <param name="Scale01">The raw scale01 coefficient.</param>
    /// <param name="Scale10">The raw scale10 coefficient.</param>
    /// <param name="YScale">The raw yscale coefficient.</param>
    internal readonly record struct ComponentTransform(short XScale, short Scale01, short Scale10, short YScale);

    /// <summary>Stores one composite component without resolving point attachments or phantom points.</summary>
    /// <param name="Flags">All original component flags.</param>
    /// <param name="GlyphId">The referenced glyph identifier.</param>
    /// <param name="Argument1">The signed x offset, an integer except in a variable font instance, or unsigned parent-point number.</param>
    /// <param name="Argument2">The signed y offset or unsigned child-point number.</param>
    /// <param name="Transform">The raw affine coefficients.</param>
    internal readonly record struct Component(ushort Flags, ushort GlyphId, double Argument1, double Argument2, ComponentTransform Transform);

    /// <summary>Stores a decoded raw glyph; absent loca data differs from a zero-contour header.</summary>
    internal sealed class Glyph
    {
        /// <summary>Initializes a new instance of the <see cref="Glyph"/> class.</summary>
        /// <param name="glyphId">The glyph identifier.</param>
        /// <param name="contourCount">The original signed contour count, or null for an empty loca interval.</param>
        /// <param name="bounds">The declared bounds, or null for an empty loca interval.</param>
        /// <param name="contourEnds">The simple contour endpoint indices.</param>
        /// <param name="points">The decoded simple points.</param>
        /// <param name="components">The raw composite records.</param>
        /// <param name="instructions">The uninterpreted instruction bytes.</param>
        internal Glyph(ushort glyphId, short? contourCount, GlyphBounds? bounds, ushort[] contourEnds, GlyphPoint[] points, Component[] components, byte[] instructions)
        {
            GlyphId = glyphId;
            ContourCount = contourCount;
            Bounds = bounds;
            ContourEnds = Array.AsReadOnly(contourEnds);
            Points = Array.AsReadOnly(points);
            Components = Array.AsReadOnly(components);
            Instructions = Array.AsReadOnly(instructions);
        }

        /// <summary>Gets the glyph identifier.</summary>
        internal ushort GlyphId { get; }

        /// <summary>Gets the raw contour count; null means no glyph header exists.</summary>
        internal short? ContourCount { get; }

        /// <summary>Gets the declared header bounds, if a header exists.</summary>
        internal GlyphBounds? Bounds { get; }

        /// <summary>Gets the strictly increasing simple contour endpoint indices.</summary>
        internal IReadOnlyList<ushort> ContourEnds { get; }

        /// <summary>Gets the simple glyph's decoded points without inserting implied on-curve points.</summary>
        internal IReadOnlyList<GlyphPoint> Points { get; private set; }

        /// <summary>Gets the original-order component records, including all placement and metric flags.</summary>
        internal IReadOnlyList<Component> Components { get; private set; }

        /// <summary>Gets copied raw glyph instructions, which are not executed.</summary>
        internal IReadOnlyList<byte> Instructions { get; }

        /// <summary>Replaces the points of a simple glyph with the exact points of a variable font instance.</summary>
        /// <param name="points">The exclusively owned points.</param>
        internal void ReplacePoints(GlyphPoint[] points) => Points = Array.AsReadOnly(points);

        /// <summary>Replaces the components of a composite glyph with those of a variable font instance, whose offsets are exact.</summary>
        /// <param name="components">The exclusively owned components.</param>
        internal void ReplaceComponents(Component[] components) => Components = Array.AsReadOnly(components);
    }

    /// <summary>Groups the mutable storage used by one bounded iterative traversal.</summary>
    private sealed class TraversalState
    {
        /// <summary>Initializes a new instance of the <see cref="TraversalState"/> class.</summary>
        /// <param name="glyphCount">The bounded number of possible glyph identifiers.</param>
        internal TraversalState(int glyphCount) => GlyphCount = glyphCount;

        /// <summary>Gets the exclusive limit of the glyph identifiers.</summary>
        internal int GlyphCount { get; }

        /// <summary>Gets the uniquely decoded nodes.</summary>
        internal Dictionary<ushort, Glyph> Nodes { get; } = [];

        /// <summary>Gets the active and completed states of the visited glyphs; a glyph without an entry was not visited.</summary>
        internal Dictionary<ushort, byte> States { get; } = [];

        /// <summary>Gets the completed subtree heights of the visited glyphs; a glyph without an entry has height zero.</summary>
        internal Dictionary<ushort, int> Heights { get; } = [];

        /// <summary>Gets the active iterative traversal path.</summary>
        internal List<Frame> Stack { get; } = [];
    }
}
