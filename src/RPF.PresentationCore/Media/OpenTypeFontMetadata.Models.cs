// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Defines immutable value groups for raw face metadata.</summary>
internal sealed partial class OpenTypeFontMetadata
{
    /// <summary>Stores raw horizontal-header line metrics in design units.</summary>
    /// <param name="Ascent">The signed hhea ascender.</param>
    /// <param name="Descent">The signed hhea descender.</param>
    /// <param name="LineGap">The signed hhea line gap.</param>
    internal readonly record struct OpenTypeHorizontalMetrics(short Ascent, short Descent, short LineGap);

    /// <summary>Stores raw decoration coordinates without layout adjustments.</summary>
    /// <param name="Position">The signed design-unit position.</param>
    /// <param name="Thickness">The signed design-unit thickness.</param>
    internal readonly record struct OpenTypeDecorationMetrics(short Position, short Thickness);

    /// <summary>Stores the OS/2 typographic and Windows line fields.</summary>
    /// <param name="Ascent">The signed typographic ascent.</param>
    /// <param name="Descent">The signed typographic descent.</param>
    /// <param name="LineGap">The signed typographic line gap.</param>
    /// <param name="WindowsAscent">The unsigned Windows ascent.</param>
    /// <param name="WindowsDescent">The unsigned Windows descent.</param>
    internal readonly record struct OpenTypeTypographicMetrics(short Ascent, short Descent, short LineGap, ushort WindowsAscent, ushort WindowsDescent);

    /// <summary>Stores letter heights introduced by OS/2 version 2.</summary>
    /// <param name="XHeight">The signed x-height in design units.</param>
    /// <param name="CapHeight">The signed capital height in design units.</param>
    internal readonly record struct OpenTypeLetterHeights(short XHeight, short CapHeight);

    /// <summary>Stores optical sizes introduced by OS/2 version 5.</summary>
    /// <param name="Lower">The inclusive lower optical size in TWIPs.</param>
    /// <param name="Upper">The exclusive upper optical size in TWIPs.</param>
    internal readonly record struct OpenTypeOpticalSizes(ushort Lower, ushort Upper);

    /// <summary>Stores version-aware raw OS/2 fields, retaining absent fields explicitly.</summary>
    /// <param name="Version">The declared table version.</param>
    /// <param name="WeightClass">The raw weight classification.</param>
    /// <param name="WidthClass">The raw width classification.</param>
    /// <param name="EmbeddingFlags">The uninterpreted fsType bits, including historical reserved bits.</param>
    /// <param name="SelectionFlags">The uninterpreted fsSelection bits.</param>
    /// <param name="Strikeout">The raw strikeout position and thickness.</param>
    /// <param name="Typographic">The line fields, absent in legacy shortened version 0.</param>
    /// <param name="LetterHeights">The heights, absent before version 2.</param>
    /// <param name="OpticalSizes">The optical sizes, absent before version 5.</param>
    internal sealed record OpenTypeOs2Metadata(
        ushort Version,
        ushort WeightClass,
        ushort WidthClass,
        ushort EmbeddingFlags,
        ushort SelectionFlags,
        OpenTypeDecorationMetrics Strikeout,
        OpenTypeTypographicMetrics? Typographic,
        OpenTypeLetterHeights? LetterHeights,
        OpenTypeOpticalSizes? OpticalSizes);

    /// <summary>Stores raw fields from the common post header; glyph names are not decoded.</summary>
    /// <param name="Version">The declared 16.16 format identifier.</param>
    /// <param name="ItalicAngleRaw">The signed 16.16 italic angle.</param>
    /// <param name="Underline">The underline top position and thickness in design units.</param>
    /// <param name="FixedPitchRaw">The uninterpreted fixed-pitch indicator.</param>
    internal sealed record OpenTypePostMetadata(uint Version, int ItalicAngleRaw, OpenTypeDecorationMetrics Underline, uint FixedPitchRaw);
}
