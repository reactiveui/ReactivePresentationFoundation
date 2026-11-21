// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/SimpleTextLine.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Drawing of a portable line.</summary>
internal sealed partial class PortableTextLine
{
    /// <inheritdoc/>
    public override void Draw(DrawingContext drawingContext, Point origin, InvertAxes inversion)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        ThrowIfDisposed();
        if (inversion == InvertAxes.None)
        {
            _ = Render(drawingContext, origin);
            return;
        }

        var horizontal = (inversion & InvertAxes.Horizontal) != 0;
        var vertical = (inversion & InvertAxes.Vertical) != 0;
        drawingContext.PushTransform(new MatrixTransform(
            horizontal ? -1 : 1,
            0,
            0,
            vertical ? -1 : 1,
            horizontal ? _layout.Units.ToReal(_layout.ParagraphWidth) : 0,
            vertical ? Height : 0));
        try
        {
            _ = Render(drawingContext, origin);
        }
        finally
        {
            drawingContext.Pop();
        }
    }

    /// <summary>Gets the ink bounds of the line relative to its origin, computing them on first use.</summary>
    /// <returns>The bounds, or an empty rectangle at the start of the line when nothing is drawn.</returns>
    private Rect GetBounds()
    {
        ThrowIfDisposed();
        if (_bounds is { } known)
        {
            return known;
        }

        var bounds = Render(null, new(0, 0));
        _bounds = bounds.IsEmpty ? new(Start, 0, 0, 0) : bounds;
        return _bounds.Value;
    }

    /// <summary>Draws the segments of the line, or only measures them when there is no drawing context.</summary>
    /// <param name="drawingContext">The drawing context, or null.</param>
    /// <param name="origin">The top left of the line.</param>
    /// <returns>The union of the ink bounds of the segments.</returns>
    private Rect Render(DrawingContext? drawingContext, Point origin)
    {
        var baselineY = origin.Y + _layout.Units.ToReal(_layout.Baseline);
        var bounds = Rect.Empty;
        var guidelines = new GuidelineSet(null, [baselineY, 0], true);
        drawingContext?.PushGuidelineSet(guidelines);
        try
        {
            foreach (var index in _layout.FlowOrder)
            {
                bounds.Union(RenderSegment(drawingContext, _layout.Segments[index], index, origin));
            }
        }
        finally
        {
            drawingContext?.Pop();
        }

        if (!bounds.IsEmpty)
        {
            bounds.X -= origin.X;
            bounds.Y -= origin.Y;
        }

        return bounds;
    }

    /// <summary>Draws one segment.</summary>
    /// <param name="drawingContext">The drawing context, or null.</param>
    /// <param name="segment">The segment.</param>
    /// <param name="index">The index of the segment.</param>
    /// <param name="origin">The top left of the line.</param>
    /// <returns>The ink bounds of the segment.</returns>
    private Rect RenderSegment(DrawingContext? drawingContext, LineSegment segment, int index, Point origin)
    {
        return segment.Kind switch
        {
            LineSegmentKind.Text => RenderText(drawingContext, segment, index, origin),
            LineSegmentKind.Embedded => RenderEmbedded(drawingContext, segment, origin),
            _ => Rect.Empty,
        };
    }

    /// <summary>Gets the baseline origin of a segment.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="origin">The top left of the line.</param>
    /// <returns>The left end of the baseline of a left-to-right segment and the right end of a right-to-left segment.</returns>
    private Point GetBaselineOrigin(LineSegment segment, Point origin)
    {
        var units = _layout.Units;
        var left = origin.X + units.ToReal(_layout.ContentStart + segment.Offset);
        var x = segment.IsRightToLeft ? left + units.ToReal(segment.Width) : left;
        return new(x, origin.Y + units.ToReal(_layout.Baseline + segment.BaselineShift));
    }

    /// <summary>Draws a text segment: background, glyphs and decorations.</summary>
    /// <param name="drawingContext">The drawing context, or null.</param>
    /// <param name="segment">The segment.</param>
    /// <param name="index">The index of the segment.</param>
    /// <param name="origin">The top left of the line.</param>
    /// <returns>The ink bounds of the segment.</returns>
    private Rect RenderText(DrawingContext? drawingContext, LineSegment segment, int index, Point origin)
    {
        var properties = segment.Properties!;
        var units = _layout.Units;
        var baselineOrigin = GetBaselineOrigin(segment, origin);
        var left = origin.X + units.ToReal(_layout.ContentStart + segment.Offset);
        var width = units.ToReal(segment.Width);
        _ = LineBuilder.TryGetExtent(segment, units, out var height, out var baseline);
        var box = new Rect(left, baselineOrigin.Y - units.ToReal(baseline), width, units.ToReal(height));
        if (drawingContext is not null && properties.BackgroundBrush is { } background)
        {
            drawingContext.DrawRectangle(background, null, box);
        }

        var glyphRun = LineGlyphRuns.Create(segment, PixelsPerDip, baselineOrigin);
        var ink = box;
        if (glyphRun is not null)
        {
            var glyphInk = glyphRun.ComputeInkBoundingBox();
            ink = glyphInk.IsEmpty ? box : new(baselineOrigin.X + glyphInk.X, baselineOrigin.Y + glyphInk.Y, glyphInk.Width, glyphInk.Height);
        }

        if (drawingContext is null || properties.ForegroundBrush is null)
        {
            return ink;
        }

        DrawText(drawingContext, segment, glyphRun, baselineOrigin);
        if (index < _layout.TrailingSegment)
        {
            DrawDecorations(drawingContext, segment, new(left, baselineOrigin.Y), _layout.Paragraph.TextDecorations, width);
        }

        return ink;
    }

    /// <summary>Draws the glyphs of a segment, or its text through a formatted text when the segment has no glyphs.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="segment">The segment.</param>
    /// <param name="glyphRun">The glyph run, or null.</param>
    /// <param name="baselineOrigin">The baseline origin.</param>
    private void DrawText(DrawingContext drawingContext, LineSegment segment, GlyphRun? glyphRun, Point baselineOrigin)
    {
        var properties = segment.Properties!;
        if (glyphRun is not null)
        {
            drawingContext.DrawGlyphRun(properties.ForegroundBrush, glyphRun);
            return;
        }

        if (string.IsNullOrWhiteSpace(segment.Text))
        {
            return;
        }

        var flow = segment.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        var formatted = new FormattedText(segment.Text, properties.CultureInfo, flow, properties.Typeface, properties.FontRenderingEmSize, properties.ForegroundBrush, PixelsPerDip);
        var x = segment.IsRightToLeft ? baselineOrigin.X - formatted.Width : baselineOrigin.X;
        drawingContext.DrawText(formatted, new(x, baselineOrigin.Y - formatted.Baseline));
    }

    /// <summary>Draws an embedded object.</summary>
    /// <param name="drawingContext">The drawing context, or null.</param>
    /// <param name="segment">The segment.</param>
    /// <param name="origin">The top left of the line.</param>
    /// <returns>The bounds of the object.</returns>
    private Rect RenderEmbedded(DrawingContext? drawingContext, LineSegment segment, Point origin)
    {
        var units = _layout.Units;
        var embedded = (TextEmbeddedObject)segment.Run;
        var baselineY = origin.Y + units.ToReal(_layout.Baseline + segment.BaselineShift);
        var left = origin.X + units.ToReal(_layout.ContentStart + segment.Offset);
        var top = baselineY - (segment.Metrics?.Baseline ?? 0);
        var rightToLeft = segment.IsRightToLeft;
        if (drawingContext is not null)
        {
            drawingContext.PushGuidelineSet(new(null, [baselineY, 0], true));
            try
            {
                embedded.Draw(drawingContext, new(left, top), rightToLeft, false);
            }
            finally
            {
                drawingContext.Pop();
            }
        }

        var box = embedded.ComputeBoundingBox(rightToLeft, false);
        return box.IsEmpty ? Rect.Empty : new(left + box.X, top + box.Y, box.Width, box.Height);
    }
}
