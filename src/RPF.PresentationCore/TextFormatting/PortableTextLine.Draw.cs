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

    /// <summary>Draws a glyph run inside the transforms and clips of the text effects that cover it, with the last foreground the effects set.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="effects">The text effects, or null.</param>
    /// <param name="foreground">The foreground of the run.</param>
    /// <param name="glyphRun">The glyph run.</param>
    private static void DrawGlyphsWithEffects(DrawingContext drawingContext, IReadOnlyList<TextEffect>? effects, Brush foreground, GlyphRun glyphRun)
    {
        var pushed = 0;
        try
        {
            foreach (var effect in effects ?? [])
            {
                if (effect.Transform is { } transform && !ReferenceEquals(transform, Transform.Identity))
                {
                    drawingContext.PushTransform(transform);
                    pushed++;
                }

                if (effect.Clip is { } clip)
                {
                    drawingContext.PushClip(clip);
                    pushed++;
                }

                foreground = effect.Foreground ?? foreground;
            }

            drawingContext.DrawGlyphRun(foreground, glyphRun);
        }
        finally
        {
            for (var count = 0; count < pushed; count++)
            {
                drawingContext.Pop();
            }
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
        _bounds = bounds.IsEmpty ? new(_layout.IsRightToLeft ? ParagraphWidthReal - Start - Width : Start, 0, Width, 0) : bounds;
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
        drawingContext?.PushGuidelineSet(BaselineGuidelines.Get(baselineY));
        try
        {
            bounds.Union(RenderMarker(drawingContext, origin));
            var order = _layout.FlowOrder;
            for (var i = 0; i < order.Length; i++)
            {
                var index = order[i];
                var segment = _layout.Segments[index];
                if (segment.UnsplitShape is { } shape && i + 1 < order.Length && IsSimpleTextLine()
                    && TryJoinSimpleText(segment, order[i + 1], shape) is { } joined)
                {
                    segment = joined;
                    i++;
                }

                bounds.Union(RenderSegment(drawingContext, segment, index, origin));
            }

            bounds.Union(RenderSymbol(drawingContext, origin));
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

    /// <summary>Uses the original nominal run when a line break has not separated or shortened its parts.</summary>
    /// <param name="prefix">The leading spaces.</param>
    /// <param name="nextIndex">The index of the following text.</param>
    /// <param name="shape">The original run.</param>
    /// <returns>The combined segment or null for an altered run.</returns>
    private LineSegment? TryJoinSimpleText(LineSegment prefix, int nextIndex, ShapedRunData shape)
    {
        var suffix = _layout.Segments[nextIndex];
        if (prefix.Level != 0 || suffix.Level != 0 || !ReferenceEquals(prefix.Run, suffix.Run)
            || prefix.Index + prefix.Length != suffix.Index || prefix.Length + suffix.Length != shape.Length
            || prefix.Width + suffix.Width != shape.GetTotalWidth())
        {
            return null;
        }

        var text = string.Concat(prefix.Text, suffix.Text);
        return new(LineSegmentKind.Text, prefix.Run, prefix.Index, shape.Length, prefix.Properties)
        {
            Text = text,
            Shaped = shape,
            Offset = prefix.Offset,
            Width = prefix.Width + suffix.Width,
            BaselineShift = prefix.BaselineShift,
        };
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
            LineSegmentKind.Tab => RenderTabLeader(drawingContext, segment, origin),
            _ => Rect.Empty,
        };
    }

    /// <summary>Gets the baseline origin of a segment.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="origin">The top left of the line.</param>
    /// <returns>The left end of the baseline of a left-to-right segment and the right end of a right-to-left segment.</returns>
    private Point GetBaselineOrigin(LineSegment segment, Point origin) =>
        GetBaselineOrigin(_layout.ContentStart + segment.Offset, segment.Width, segment.IsRightToLeft, _layout.Baseline + segment.BaselineShift, origin);

    /// <summary>Gets the baseline origin of the glyphs that cover a stretch of the line.</summary>
    /// <param name="flowStart">The distance of the start of the run from the start edge of the paragraph, in ideal units.</param>
    /// <param name="width">The advance of the run in ideal units.</param>
    /// <param name="rightToLeft">Whether the glyphs of the run read from right to left.</param>
    /// <param name="baseline">The distance of the baseline from the top of the line, in ideal units.</param>
    /// <param name="origin">The top left of the line.</param>
    /// <returns>The left end of the baseline of a left-to-right run and the right end of a right-to-left run.</returns>
    private Point GetBaselineOrigin(int flowStart, int width, bool rightToLeft, int baseline, Point origin)
    {
        var units = _layout.Units;
        var left = GetPhysicalLeft(flowStart, width, origin.X);
        var x = rightToLeft ? left + units.ToReal(width) : left;
        return new(x, origin.Y + units.ToReal(baseline));
    }

    /// <summary>Maps a stretch of the line, measured from the start edge of the paragraph in the direction of the text flow, to its left edge on the surface.</summary>
    /// <param name="flowStart">The distance of the start of the stretch from the start edge of the paragraph, in ideal units.</param>
    /// <param name="width">The width of the stretch in ideal units.</param>
    /// <param name="originX">The left of the paragraph on the surface.</param>
    /// <returns>The left edge of the stretch.</returns>
    private double GetPhysicalLeft(int flowStart, int width, double originX) =>
        originX + _layout.Units.ToReal(_layout.IsRightToLeft ? _layout.ParagraphWidth - flowStart - width : flowStart);

    /// <summary>Draws the leader characters that fill a tab.</summary>
    /// <param name="drawingContext">The drawing context, or null.</param>
    /// <param name="segment">The tab segment.</param>
    /// <param name="origin">The top left of the line.</param>
    /// <returns>The ink bounds of the leader.</returns>
    private Rect RenderTabLeader(DrawingContext? drawingContext, LineSegment segment, Point origin)
    {
        if (segment.Properties is not { } properties)
        {
            return Rect.Empty;
        }

        var baselineOrigin = GetBaselineOrigin(segment, origin);
        GlyphRun? glyphRun;
        if (segment.TabLeader == 0 && _layout.Paragraph.Tabs is not { Count: > 0 })
        {
            glyphRun = CreateTabSpace(segment, properties, baselineOrigin);
        }
        else
        {
            var leader = LineTabLeaders.Create(segment, _layout, true);
            glyphRun = leader is null ? null : LineGlyphRuns.Create(leader, PixelsPerDip, baselineOrigin);
        }

        if (glyphRun is null)
        {
            return Rect.Empty;
        }

        if (drawingContext is not null && properties.ForegroundBrush is { } foreground)
        {
            DrawGlyphsWithEffects(drawingContext, segment.Effects, foreground, glyphRun);
        }

        var ink = glyphRun.ComputeInkBoundingBox();
        return ink.IsEmpty ? Rect.Empty : new(baselineOrigin.X + ink.X, baselineOrigin.Y + ink.Y, ink.Width, ink.Height);
    }

    /// <summary>Represents an ordinary tab in the drawing as one space advanced to the tab stop.</summary>
    /// <param name="segment">The positioned tab.</param>
    /// <param name="properties">The formatting of the tab.</param>
    /// <param name="origin">The tab baseline.</param>
    /// <returns>The space run, or null if the face has no space glyph.</returns>
    private GlyphRun? CreateTabSpace(LineSegment segment, TextRunProperties properties, Point origin)
    {
        if (segment.Width <= 0 || !properties.Typeface.TryGetGlyphTypeface(out var face) || !face.CharacterToGlyphMap.TryGetValue(' ', out var space))
        {
            return null;
        }

        double[] advances = [_layout.Units.ToReal(segment.Width)];
        GlyphRunAdvanceWidths.RoundAdvances(properties.FontRenderingEmSize, advances);
        return new(face, segment.Level, false, properties.FontRenderingEmSize, (float)PixelsPerDip, [space], origin, advances, null!, [' '], null!, null!, null!, null!);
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
        var left = GetPhysicalLeft(_layout.ContentStart + segment.Offset, segment.Width, origin.X);
        var width = units.ToReal(segment.Width);
        _ = LineBuilder.TryGetExtent(segment, units, out var height, out var baseline);
        var box = new Rect(left, baselineOrigin.Y - units.ToReal(baseline), width, units.ToReal(height));
        if (drawingContext is not null && properties.BackgroundBrush is { } background)
        {
            drawingContext.DrawRectangle(background, null, box);
        }

        var glyphRun = LineGlyphRuns.Create(segment, PixelsPerDip, baselineOrigin, drawingContext is not null && !IsSimpleTextLine());
        var ink = box;
        if (glyphRun is not null)
        {
            // White space leaves no ink box; other glyphs without ink (a font without outlines) are measured by their layout box.
            var glyphInk = glyphRun.ComputeInkBoundingBox();
            var inkless = segment.Text.AsSpan().IsWhiteSpace() ? Rect.Empty : box;
            ink = glyphInk.IsEmpty ? inkless : new(baselineOrigin.X + glyphInk.X, baselineOrigin.Y + glyphInk.Y, glyphInk.Width, glyphInk.Height);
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
            DrawGlyphsWithEffects(drawingContext, segment.Effects, properties.ForegroundBrush, glyphRun);
            return;
        }

        if (string.IsNullOrWhiteSpace(segment.Text))
        {
            return;
        }

        var flow = segment.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        var formatted = new FormattedText(segment.Text, properties.CultureInfo, flow, properties.Typeface, properties.FontRenderingEmSize, properties.ForegroundBrush, PixelsPerDip)
        {
            PrefersMeasurerLayout = true,
        };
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
        var left = GetPhysicalLeft(_layout.ContentStart + segment.Offset, segment.Width, origin.X);
        var rightToLeft = _layout.IsRightToLeft;

        // The object is always drawn as if it ran in the direction of the paragraph, from its start edge in the flow.
        var x = rightToLeft ? left + units.ToReal(segment.Width) : left;
        var top = baselineY - (segment.Metrics?.Baseline ?? 0);
        if (drawingContext is not null)
        {
            drawingContext.PushGuidelineSet(BaselineGuidelines.Get(baselineY));
            try
            {
                embedded.Draw(drawingContext, new(x, top), rightToLeft, false);
            }
            finally
            {
                drawingContext.Pop();
            }
        }

        var box = embedded.ComputeBoundingBox(rightToLeft, false);
        if (box.IsEmpty)
        {
            return Rect.Empty;
        }

        return new(rightToLeft ? x - box.X - box.Width : x + box.X, top + box.Y, box.Width, box.Height);
    }
}
