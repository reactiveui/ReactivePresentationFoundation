// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/FullTextLine.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Collapses an overflowing line: the content is formatted again in the width that is left after the collapsing symbol, and the symbol follows it.</summary>
internal static class LineCollapsing
{
    /// <summary>Collapses a line.</summary>
    /// <param name="source">The layout of the line to collapse.</param>
    /// <param name="properties">The collapsing properties.</param>
    /// <returns>The layout of the collapsed line, or null when the line already fits the requested width.</returns>
    internal static LineLayout? Collapse(LineLayout source, TextCollapsingProperties properties)
    {
        var units = source.Units;
        var original = source.Context ?? throw new InvalidOperationException("The line cannot be collapsed because it does not keep its formatting state.");
        var width = units.ToReal(source.ContentWidth + source.TextStart);
        if (CompareReal(properties.Width, width, units) > 0)
        {
            return null;
        }

        var symbol = properties.Symbol is { } run ? ShapeSymbol(run, original) : null;
        var constraint = properties.Width - (LineBuilder.SumWidths(symbol) / LineUnits.IdealPerDip);
        var collapsed = constraint > 0 ? FormatContent(source, original, properties.Style, symbol, LineUnits.ToIdeal(constraint)) : CreateSymbolOnly(source, original, symbol);
        collapsed.HasCollapsed = true;
        collapsed.HasOverflowed = false;
        collapsed.Break = null;
        collapsed.TextBaseline = 0;
        collapsed.TextHeight = 0;
        collapsed.Height = source.Height;
        collapsed.Baseline = source.Baseline;
        collapsed.PreviousBreak = source.PreviousBreak;
        collapsed.Context = original;
        if (collapsed.Length < source.Length)
        {
            var collapsedWidth = units.ToReal(collapsed.ContentWidth + collapsed.TextStart);
            collapsed.CollapsedRange = new(source.FirstIndex + collapsed.Length, source.Length - collapsed.Length, width - collapsedWidth);
            collapsed.Length = source.Length;
        }

        return collapsed;
    }

    /// <summary>Formats the content of the line again in a narrower width.</summary>
    /// <param name="source">The layout of the line to collapse.</param>
    /// <param name="original">The context of the line.</param>
    /// <param name="style">The collapsing style.</param>
    /// <param name="symbol">The shaped symbol, or null.</param>
    /// <param name="constraint">The width in ideal units that the content may use together with the indentation.</param>
    /// <returns>The layout of the content followed by the symbol.</returns>
    private static LineLayout FormatContent(LineLayout source, LineContext original, TextCollapsingStyle style, List<LineSegment>? symbol, int constraint)
    {
        var context = new LineContext(original.Source, original.Paragraph, original.Cache, original.Units, original.FirstIndex, original.ParagraphWidth)
        {
            ForceWrap = true,
            BreakAlways = style == TextCollapsingStyle.TrailingCharacter,
            FormatWidth = constraint,
            CollapsingSymbol = symbol,
            Marker = original.Marker,
        };
        return PortableTextFormatter.BuildLayout(context, source.PreviousBreak);
    }

    /// <summary>Creates the layout of a collapsed line that has no room for any content.</summary>
    /// <param name="source">The layout of the line to collapse.</param>
    /// <param name="original">The context of the line.</param>
    /// <param name="symbol">The shaped symbol, or null.</param>
    /// <returns>The layout, which holds only the symbol at the start of the line.</returns>
    private static LineLayout CreateSymbolOnly(LineLayout source, LineContext original, List<LineSegment>? symbol)
    {
        var width = LineBuilder.SumWidths(symbol);
        return new()
        {
            Units = source.Units,
            Paragraph = source.Paragraph,
            FirstIndex = source.FirstIndex,
            ParagraphWidth = source.ParagraphWidth,
            ContentWidth = width,
            TrailingSegment = 0,
            PixelsPerDip = source.PixelsPerDip,
            Symbol = symbol,
            SymbolWidth = width,
            IsSymbolOnly = true,
            Context = original,
        };
    }

    /// <summary>Shapes a collapsing symbol in the direction of the paragraph.</summary>
    /// <param name="run">The symbol run.</param>
    /// <param name="context">The context of the line.</param>
    /// <returns>The shaped segments in logical order.</returns>
    private static List<LineSegment> ShapeSymbol(TextRun run, LineContext context)
    {
        if (run is not TextCharacters characters)
        {
            throw new NotSupportedException("The portable TextFormatter collapses lines only with a TextCharacters symbol.");
        }

        var reference = characters.CharacterBufferReference;
        var text = new string(reference.CharacterBuffer.GetSpan(reference.OffsetToFirstChar, characters.Length));
        var level = context.IsRightToLeft ? Bidi.RightToLeftLevel : Bidi.LeftToRightLevel;
        List<LineSegment> segments = [];
        var offset = 0;
        foreach (var shaped in LineShaping.Shape(text, characters.Properties, context.IsRightToLeft, context.Units))
        {
            segments.Add(new(LineSegmentKind.Text, run, offset, shaped.Length, characters.Properties)
            {
                Text = text.Substring(offset, shaped.Length),
                Shaped = shaped,
                Level = level,
                Width = shaped.GetTotalWidth(),
            });
            offset += shaped.Length;
        }

        return segments;
    }

    /// <summary>Compares two distances the way the formatter does, after rounding to device pixels in Display mode.</summary>
    /// <param name="x">The first distance.</param>
    /// <param name="y">The second distance.</param>
    /// <param name="units">The unit conversion.</param>
    /// <returns>A positive number when the first distance is greater, a negative one when it is smaller and zero when they are equal.</returns>
    private static int CompareReal(double x, double y, in LineUnits units)
    {
        if (units.Mode == TextFormattingMode.Display)
        {
            x = Math.Round(x * units.PixelsPerDip) / units.PixelsPerDip;
            y = Math.Round(y * units.PixelsPerDip) / units.PixelsPerDip;
        }

        return x.CompareTo(y);
    }
}
