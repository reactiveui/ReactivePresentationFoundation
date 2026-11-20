// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMTextRun.cs.
using System.Globalization;

namespace System.Windows.Documents;

/// <summary>A text run of a fixed page as the page structure sees it: the text of one <see cref="Glyphs"/> element with its place on the page.</summary>
internal sealed class FixedSomTextRun
{
    /// <summary>The lowest bidirectional level that reads right to left.</summary>
    private const int RightToLeftBit = 1;

    /// <summary>Initializes a new instance of the <see cref="FixedSomTextRun"/> class.</summary>
    /// <param name="source">The text run of the element.</param>
    /// <param name="markupIndex">The index of the element in markup order.</param>
    /// <param name="boundingRect">The bounds of the run in the coordinates of the page.</param>
    /// <param name="matrix">The transform from the element to the page.</param>
    private FixedSomTextRun(FixedTextRun source, int markupIndex, Rect boundingRect, Matrix matrix)
    {
        Source = source;
        MarkupIndex = markupIndex;
        BoundingRect = boundingRect;
        Matrix = matrix;
    }

    /// <summary>Gets the text run of the element.</summary>
    internal FixedTextRun Source { get; }

    /// <summary>Gets the index of the element in markup order.</summary>
    internal int MarkupIndex { get; }

    /// <summary>Gets the bounds of the run in the coordinates of the page.</summary>
    internal Rect BoundingRect { get; }

    /// <summary>Gets the transform from the element to the page, with its offsets.</summary>
    internal Matrix Matrix { get; }

    /// <summary>Gets the width of a typical character, in the coordinates of the page.</summary>
    internal double DefaultCharWidth { get; private set; }

    /// <summary>Gets a value indicating whether the text holds only white space.</summary>
    internal bool IsWhiteSpace { get; private set; }

    /// <summary>Gets a value indicating whether the text reads right to left.</summary>
    internal bool IsRtl { get; private set; }

    /// <summary>Gets a value indicating whether the glyphs lie sideways.</summary>
    internal bool IsSideways { get; private set; }

    /// <summary>Gets the culture of the text.</summary>
    internal CultureInfo Culture { get; private set; } = CultureInfo.InvariantCulture;

    /// <summary>Gets or sets the block that holds the run.</summary>
    internal FixedSomBlock? Block { get; set; }

    /// <summary>Creates the run of a text run of a page.</summary>
    /// <param name="source">The text run of the element.</param>
    /// <param name="markupIndex">The index of the element in markup order.</param>
    /// <param name="page">The page.</param>
    /// <returns>The run, or null when the element has no glyph run or no usable size.</returns>
    internal static FixedSomTextRun? Create(FixedTextRun source, int markupIndex, FixedPage page)
    {
        var glyphs = source.Glyphs;
        if (glyphs.FontRenderingEmSize <= 0 || glyphs.ToGlyphRun() is not { } glyphRun)
        {
            return null;
        }

        var bounds = FixedTextContainer.GetBounds(source, page);
        if (bounds.IsEmpty)
        {
            return null;
        }

        var matrix = GetMatrix(glyphs, page);
        var typeface = glyphRun.GlyphTypeface;
        var width = typeface.XHeight > 0 ? typeface.XHeight * glyphs.FontRenderingEmSize : GetFirstAdvance(glyphRun);
        if (!matrix.IsIdentity)
        {
            width *= Math.Sqrt((matrix.M11 * matrix.M11) + (matrix.M21 * matrix.M21));
        }

        return new(source, markupIndex, bounds, matrix)
        {
            DefaultCharWidth = width,
            IsWhiteSpace = IsAllWhiteSpace(source.Text),
            IsRtl = (glyphs.BidiLevel & RightToLeftBit) != 0,
            IsSideways = glyphs.IsSideways,
            Culture = glyphs.Language.GetSpecificCulture(),
        };
    }

    /// <summary>Compares two runs of a block in reading order.</summary>
    /// <param name="first">The first run.</param>
    /// <param name="second">The second run.</param>
    /// <returns>A negative number when the first run comes first, a positive number when it comes last.</returns>
    internal static int Compare(FixedSomTextRun first, FixedSomTextRun second)
    {
        if (first.Block?.IsRtl != true)
        {
            return first.MarkupIndex - second.MarkupIndex;
        }

        var thisRect = first.BoundingRect;
        var otherRect = second.BoundingRect;
        if (!first.Matrix.IsIdentity && first.Matrix.HasInverse)
        {
            var inversion = first.Matrix;
            inversion.Invert();
            thisRect.Transform(inversion);
            thisRect.Offset(first.Matrix.OffsetX, first.Matrix.OffsetY);
            otherRect.Transform(inversion);
            otherRect.Offset(first.Matrix.OffsetX, first.Matrix.OffsetY);
        }

        thisRect.Offset(first.Matrix.OffsetX, first.Matrix.OffsetY);
        otherRect.Offset(second.Matrix.OffsetX, second.Matrix.OffsetY);
        if (FixedSomCompare.IsSameLine(otherRect.Top - thisRect.Top, thisRect.Height, otherRect.Height))
        {
            return thisRect.Left < otherRect.Left ? 1 : -1;
        }

        return thisRect.Top < otherRect.Top ? -1 : 1;
    }

    /// <summary>Gets the transform from an element to its page as a matrix.</summary>
    /// <param name="element">The element.</param>
    /// <param name="page">The page.</param>
    /// <returns>The matrix that maps the origin, the x axis and the y axis of the element to the page.</returns>
    private static Matrix GetMatrix(UIElement element, FixedPage page)
    {
        var transform = element.TransformToAncestor(page);
        Point zero = new(0, 0);
        Point unitX = new(1, 0);
        Point unitY = new(0, 1);
        var origin = transform.Transform(zero);
        var x = transform.Transform(unitX);
        var y = transform.Transform(unitY);
        return new(x.X - origin.X, x.Y - origin.Y, y.X - origin.X, y.Y - origin.Y, origin.X, origin.Y);
    }

    /// <summary>Gets the advance of the first glyph of a glyph run.</summary>
    /// <param name="glyphRun">The glyph run.</param>
    /// <returns>The advance, or zero when the run has no glyphs.</returns>
    private static double GetFirstAdvance(GlyphRun glyphRun) => glyphRun.AdvanceWidths.Count > 0 ? glyphRun.AdvanceWidths[0] : 0;

    /// <summary>Gets whether a text holds only white space.</summary>
    /// <param name="text">The text.</param>
    /// <returns>True when every character is white space.</returns>
    private static bool IsAllWhiteSpace(string text)
    {
        for (var index = 0; index < text.Length; index++)
        {
            if (!char.IsWhiteSpace(text[index]))
            {
                return false;
            }
        }

        return true;
    }
}
