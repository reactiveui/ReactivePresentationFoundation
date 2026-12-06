// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/FullTextLine.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Collapsing of a portable line.</summary>
internal sealed partial class PortableTextLine
{
    /// <inheritdoc/>
    public override bool HasCollapsed => _layout.HasCollapsed;

    /// <inheritdoc/>
    public override TextLine Collapse(params TextCollapsingProperties[] collapsingPropertiesList)
    {
        ThrowIfDisposed();
        if (!HasOverflowed && !KeepsState())
        {
            return this;
        }

        if (collapsingPropertiesList is null || collapsingPropertiesList.Length == 0 || collapsingPropertiesList[0] is null)
        {
            throw new ArgumentNullException(nameof(collapsingPropertiesList));
        }

        return LineCollapsing.Collapse(_layout, collapsingPropertiesList[0]) is { } collapsed ? new PortableTextLine(collapsed) : this;
    }

    /// <inheritdoc/>
    public override IList<TextCollapsedRange> GetTextCollapsedRanges()
    {
        ThrowIfDisposed();
        return _layout.CollapsedRange is { } range ? [range] : null!;
    }

    /// <summary>Gets whether the line keeps the state that lets it collapse without overflowing: a <c>FullTextLine</c> of a paragraph that is always collapsible or has a tab leader.</summary>
    /// <returns>False for a line that WPF formats as a <c>SimpleTextLine</c>, which collapses only when it has overflowed.</returns>
    private bool KeepsState() => _layout.Context?.KeepsState == true && !IsSimpleTextLine();

    /// <summary>Hit tests the collapsing symbol, which stands for the whole collapsed range.</summary>
    /// <param name="x">The distance from the start edge of the paragraph in ideal units.</param>
    /// <returns>The hit at the start or the end of the collapsed range when the distance is over the symbol, the start of the line when it holds only the symbol, otherwise null.</returns>
    private CharacterHit? TryHitCollapsedSymbol(int x)
    {
        if (_layout.IsSymbolOnly)
        {
            return new(_layout.FirstIndex, 0);
        }

        if (_layout is not { CollapsedRange: { } range, Symbol: not null })
        {
            return null;
        }

        var lineEnd = _layout.ContentStart + _layout.ContentWidth;
        if (x < lineEnd - _layout.SymbolWidth)
        {
            return null;
        }

        return lineEnd - x < _layout.SymbolWidth / Half ? new(range.TextSourceCharacterIndex, range.Length) : new(range.TextSourceCharacterIndex, 0);
    }

    /// <summary>Draws the collapsing symbol after the content of the line.</summary>
    /// <param name="drawingContext">The drawing context, or null.</param>
    /// <param name="origin">The top left of the line.</param>
    /// <returns>The ink bounds of the symbol.</returns>
    private Rect RenderSymbol(DrawingContext? drawingContext, Point origin) =>
        RenderAuxiliary(drawingContext, _layout.Symbol, _layout.ContentStart + _layout.ContentWidth - _layout.SymbolWidth, origin);

    /// <summary>Draws the marker of the line before its main text.</summary>
    /// <param name="drawingContext">The drawing context, or null.</param>
    /// <param name="origin">The top left of the line.</param>
    /// <returns>The ink bounds of the marker.</returns>
    private Rect RenderMarker(DrawingContext? drawingContext, Point origin) =>
        _layout.Marker is { } marker ? RenderAuxiliary(drawingContext, marker.Segments, _layout.ContentStart - _layout.TextStart + marker.Start, origin) : Rect.Empty;

    /// <summary>Draws text that is not part of the text source of the line, one segment after the other on the baseline.</summary>
    /// <param name="drawingContext">The drawing context, or null.</param>
    /// <param name="segments">The shaped segments, or null.</param>
    /// <param name="flow">The distance of the first segment from the start edge of the paragraph, in ideal units.</param>
    /// <param name="origin">The top left of the line.</param>
    /// <returns>The ink bounds of the segments.</returns>
    private Rect RenderAuxiliary(DrawingContext? drawingContext, List<LineSegment>? segments, int flow, Point origin)
    {
        var bounds = Rect.Empty;
        foreach (var segment in segments ?? [])
        {
            var baselineOrigin = GetBaselineOrigin(flow, segment.Width, segment.IsRightToLeft, _layout.Baseline, origin);
            var glyphRun = LineGlyphRuns.Create(segment, PixelsPerDip, baselineOrigin);
            flow += segment.Width;
            if (glyphRun is null)
            {
                continue;
            }

            var ink = glyphRun.ComputeInkBoundingBox();
            if (drawingContext is not null)
            {
                RenderGlyphs(drawingContext, segment, glyphRun, baselineOrigin);
            }

            bounds.Union(ink.IsEmpty ? Rect.Empty : new(baselineOrigin.X + ink.X, baselineOrigin.Y + ink.Y, ink.Width, ink.Height));
        }

        return bounds;
    }

    /// <summary>Draws the glyphs of a segment on its background.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="segment">The segment.</param>
    /// <param name="glyphRun">The glyph run.</param>
    /// <param name="baselineOrigin">The baseline origin of the glyph run.</param>
    private void RenderGlyphs(DrawingContext drawingContext, LineSegment segment, GlyphRun glyphRun, Point baselineOrigin)
    {
        var properties = segment.Properties!;
        if (properties.BackgroundBrush is { } background)
        {
            var width = _layout.Units.ToReal(segment.Width);
            var left = segment.IsRightToLeft ? baselineOrigin.X - width : baselineOrigin.X;
            _ = LineBuilder.TryGetExtent(segment, _layout.Units, out var height, out var baseline);
            drawingContext.DrawRectangle(background, null, new(left, baselineOrigin.Y - _layout.Units.ToReal(baseline), width, _layout.Units.ToReal(height)));
        }

        if (properties.ForegroundBrush is null)
        {
            return;
        }

        drawingContext.DrawGlyphRun(properties.ForegroundBrush, glyphRun);
    }
}
