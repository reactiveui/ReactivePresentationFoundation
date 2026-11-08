// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from dotnet/wpf v10.0.13, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Represents a formatted line of text with metrics, drawing, and caret navigation.</summary>
[SuppressMessage("Design", "SST2300", Justification = "WPF requires a public abstract Dispose method with disposal implemented by each derived line.")]
public abstract class TextLine : IDisposable
{
    /// <summary>Stores the scale at which the line was formatted.</summary>
    private double _pixelsPerDip;

    /// <summary>Initializes a new instance of the <see cref="TextLine"/> class at the default text scale.</summary>
    protected TextLine()
        : this(TextDpi.DefaultPixelsPerDip)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextLine"/> class at the supplied text scale.</summary>
    /// <param name="pixelsPerDip">The scale used by the text source.</param>
    protected TextLine(double pixelsPerDip) => _pixelsPerDip = pixelsPerDip;

    /// <summary>Gets or sets the number of physical pixels per device-independent pixel.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves WPF accessor metadata without compiler-generated accessor attributes.")]
    public double PixelsPerDip
    {
        get => _pixelsPerDip;
        set => _pixelsPerDip = value;
    }

    /// <summary>Gets whether the line exceeds the paragraph width.</summary>
    public abstract bool HasOverflowed { get; }

    /// <summary>Gets whether the line has been collapsed.</summary>
    public abstract bool HasCollapsed { get; }

    /// <summary>Gets whether the formatter truncated the line.</summary>
    public virtual bool IsTruncated => false;

    /// <summary>Gets the number of source characters in the line.</summary>
    public abstract int Length { get; }

    /// <summary>Gets the number of trailing whitespace characters in the line.</summary>
    public abstract int TrailingWhitespaceLength { get; }

    /// <summary>Gets the number of source characters after the line that affect its formatting.</summary>
    public abstract int DependentLength { get; }

    /// <summary>Gets the number of newline characters at the end of the line.</summary>
    public abstract int NewlineLength { get; }

    /// <summary>Gets the distance from the paragraph start to the line start.</summary>
    public abstract double Start { get; }

    /// <summary>Gets the line width excluding trailing whitespace.</summary>
    public abstract double Width { get; }

    /// <summary>Gets the line width including trailing whitespace.</summary>
    public abstract double WidthIncludingTrailingWhitespace { get; }

    /// <summary>Gets the line height.</summary>
    public abstract double Height { get; }

    /// <summary>Gets the height of the text in the line.</summary>
    public abstract double TextHeight { get; }

    /// <summary>Gets the height of the visible content in the line.</summary>
    public abstract double Extent { get; }

    /// <summary>Gets the distance from the top of the line to its baseline.</summary>
    public abstract double Baseline { get; }

    /// <summary>Gets the distance from the top of the text to its baseline.</summary>
    public abstract double TextBaseline { get; }

    /// <summary>Gets the distance from the top of the line to the marker baseline.</summary>
    public abstract double MarkerBaseline { get; }

    /// <summary>Gets the height of the marker.</summary>
    public abstract double MarkerHeight { get; }

    /// <summary>Gets the signed distance that ink extends past the leading alignment edge.</summary>
    public abstract double OverhangLeading { get; }

    /// <summary>Gets the signed distance that ink extends past the trailing alignment edge.</summary>
    public abstract double OverhangTrailing { get; }

    /// <summary>Gets the signed distance that ink extends past the bottom alignment edge.</summary>
    public abstract double OverhangAfter { get; }

    /// <summary>Releases the resources used by the line.</summary>
    public abstract void Dispose();

    /// <summary>Draws the line at the supplied origin.</summary>
    /// <param name="drawingContext">The drawing context that receives the line.</param>
    /// <param name="origin">The origin of the line.</param>
    /// <param name="inversion">The axes to invert.</param>
    public abstract void Draw(DrawingContext drawingContext, Point origin, InvertAxes inversion);

    /// <summary>Creates a collapsed line using the supplied properties.</summary>
    /// <param name="collapsingPropertiesList">The properties used to collapse the line.</param>
    /// <returns>The resulting line.</returns>
    public abstract TextLine Collapse(params TextCollapsingProperties[] collapsingPropertiesList);

    /// <summary>Gets the ranges removed from the line when it was collapsed.</summary>
    /// <returns>The collapsed ranges, or null when there are none.</returns>
    public abstract IList<TextCollapsedRange> GetTextCollapsedRanges();

    /// <summary>Gets the character hit at a distance along the line.</summary>
    /// <param name="distance">The distance from the line start in the text flow direction.</param>
    /// <returns>The character hit at the supplied distance.</returns>
    public abstract CharacterHit GetCharacterHitFromDistance(double distance);

    /// <summary>Gets the distance along the line to a character hit.</summary>
    /// <param name="characterHit">The character hit to locate.</param>
    /// <returns>The distance from the line start in the text flow direction.</returns>
    public abstract double GetDistanceFromCharacterHit(CharacterHit characterHit);

    /// <summary>Gets the next caret stop.</summary>
    /// <param name="characterHit">The current caret position.</param>
    /// <returns>The next caret position.</returns>
    public abstract CharacterHit GetNextCaretCharacterHit(CharacterHit characterHit);

    /// <summary>Gets the previous caret stop.</summary>
    /// <param name="characterHit">The current caret position.</param>
    /// <returns>The previous caret position.</returns>
    public abstract CharacterHit GetPreviousCaretCharacterHit(CharacterHit characterHit);

    /// <summary>Gets the caret stop reached by backspacing.</summary>
    /// <param name="characterHit">The current caret position.</param>
    /// <returns>The caret position after backspacing.</returns>
    public abstract CharacterHit GetBackspaceCaretCharacterHit(CharacterHit characterHit);

    /// <summary>Gets the bounds of a character range in the line.</summary>
    /// <param name="firstTextSourceCharacterIndex">The index of the first character in the range.</param>
    /// <param name="textLength">The number of characters in the range.</param>
    /// <returns>The bounds of the range.</returns>
    public abstract IList<TextBounds> GetTextBounds(int firstTextSourceCharacterIndex, int textLength);

    /// <summary>Gets the source run spans in the line.</summary>
    /// <returns>The source run spans.</returns>
    public abstract IList<TextSpan<TextRun>> GetTextRunSpans();

    /// <summary>Gets the glyph runs and their source indexes.</summary>
    /// <returns>The indexed glyph runs.</returns>
    public abstract IEnumerable<IndexedGlyphRun> GetIndexedGlyphRuns();

    /// <summary>Gets the state carried over when formatting the next line.</summary>
    /// <returns>The continuation state, or null when none is needed.</returns>
    public abstract TextLineBreak GetTextLineBreak();
}
