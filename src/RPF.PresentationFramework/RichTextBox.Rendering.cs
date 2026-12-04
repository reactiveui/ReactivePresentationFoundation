// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using MS.Internal.Annotations.Component;
using RPF.Presentation;

namespace System.Windows.Controls;

/// <summary>Lays out and renders editable flow content.</summary>
public partial class RichTextBox
{
    /// <summary>Defines the default line height ratio.</summary>
    private const double RichLineHeightRatio = 1.4;

    /// <summary>Defines the midpoint of a line.</summary>
    private const double HalfLine = 0.5;

    /// <summary>Stores the selection brush.</summary>
    private static readonly Brush RichSelectionBrush = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#6E4682E6"));

    /// <summary>Stores the hosted inline visuals.</summary>
    private readonly List<UIElement> _inlineChildren = [];

    /// <summary>Stores the vertical scrolling offset.</summary>
    private double _verticalOffset;

    /// <summary>Stores the horizontal scrolling offset.</summary>
    private double _horizontalOffset;

    /// <summary>Identifies the most recent rendering invocation.</summary>
    private ulong _richRenderInvocation;

    /// <summary>Gets the horizontal scrolling offset.</summary>
    internal override double HorizontalOffsetCore => _horizontalOffset;

    /// <summary>Gets the vertical scrolling offset.</summary>
    internal override double VerticalOffsetCore => _verticalOffset;

    /// <summary>Gets the bounds of a shaped cluster or insertion position.</summary>
    /// <param name = "offset">The UTF-16 offset.</param>
    /// <returns>The control-relative bounds.</returns>
    public Rect GetCharacterRect(int offset)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(offset, Document.PlainText.Length);
        return FromTextSpace(GetTextSpaceCharacterRect(offset));
    }

    /// <summary>Finds a document position from a control-relative point.</summary>
    /// <param name = "point">The point.</param>
    /// <param name = "snapToText">Whether points outside the content snap to text.</param>
    /// <returns>The position, or null outside content when snapping is disabled.</returns>
    public Documents.TextPointer? GetPositionFromPoint(Point point, bool snapToText)
    {
        _ = ResolveScrollLayout(LayoutSize);
        var outside = !ContainsScrollPoint(_richViewport, ToTextSpace(point));
        return !snapToText && outside ? null : Documents.TextPointer.FromTextOffset(Document, HitTestOffset(point)).GetInsertionPosition(Documents.LogicalDirection.Forward);
    }

    /// <summary>Finds the closest insertion offset to a control-relative point.</summary>
    /// <param name = "point">The point.</param>
    /// <returns>The UTF-16 insertion offset.</returns>
    public int HitTestPosition(Point point) => HitTestOffset(point);

    /// <summary>Gets the bounds of a shaped cluster or insertion position in the coordinates the document is laid out in.</summary>
    /// <param name="offset">The UTF-16 offset.</param>
    /// <returns>The bounds relative to the area the document is laid out in.</returns>
    internal Rect GetTextSpaceCharacterRect(int offset)
    {
        var layout = ResolveScrollLayout(LayoutSize);
        foreach (var glyph in layout.Glyphs)
        {
            if (offset < glyph.Start + glyph.Length)
            {
                return GlyphRect(glyph);
            }
        }

        return new(layout.End.X - _horizontalOffset, layout.End.Y - _verticalOffset, 1, layout.EndHeight);
    }

    /// <summary>Scrolls the document to a horizontal offset.</summary>
    /// <param name = "offset">The nonnegative finite offset.</param>
    internal override void ScrollToHorizontalOffsetCore(double offset)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        if (!double.IsFinite(offset))
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        var layout = ResolveScrollLayout(LayoutSize);
        _horizontalOffset = HorizontalScrollBarVisibility == ScrollBarVisibility.Disabled ? 0 : Math.Min(offset, MaximumHorizontalOffset(layout));
        InvalidateOffsets();
    }

    /// <summary>Scrolls the document to a vertical offset.</summary>
    /// <param name = "offset">The nonnegative offset.</param>
    internal override void ScrollToVerticalOffsetCore(double offset)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        if (!double.IsFinite(offset))
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        var layout = ResolveScrollLayout(LayoutSize);
        _verticalOffset = VerticalScrollBarVisibility == ScrollBarVisibility.Disabled ? 0 : Math.Min(offset, MaximumVerticalOffset(layout));
        InvalidateOffsets();
    }

    /// <summary>Scrolls to expose the active insertion endpoint.</summary>
    internal void EnsureCaretVisible()
    {
        if (LayoutSize.Height <= 0 || TextServices.Measurer is null)
        {
            return;
        }

        var rectangle = GetTextSpaceCharacterRect(CaretOffset);
        var target = _verticalOffset;
        if (rectangle.Y < 0)
        {
            target += rectangle.Y;
        }
        else if (rectangle.Y + rectangle.Height > _richViewport.Bottom)
        {
            target += rectangle.Y + rectangle.Height - _richViewport.Bottom;
        }

        ScrollToVerticalOffset(Math.Max(0, target));
        var horizontalTarget = _horizontalOffset;
        if (rectangle.X < 0)
        {
            horizontalTarget += rectangle.X;
        }
        else if (rectangle.X > _richViewport.Right - 1)
        {
            horizontalTarget += rectangle.X - _richViewport.Right + 1;
        }

        ScrollToHorizontalOffset(Math.Max(0, horizontalTarget));
    }

    /// <summary>Finds the closest shaped insertion offset.</summary>
    /// <param name = "point">The control-relative point.</param>
    /// <returns>The UTF-16 insertion offset.</returns>
    internal int HitTestOffset(Point point)
    {
        point = ToTextSpace(point);
        var layout = ResolveScrollLayout(LayoutSize);
        var x = point.X + _horizontalOffset;
        var y = point.Y + _verticalOffset;
        return y >= layout.Height ? Text.Length : FindClosestOffset(layout.Glyphs, x, y);
    }

    /// <summary>Draws decorations belonging to a text cluster.</summary>
    /// <param name = "drawingContext">The drawing context.</param>
    /// <param name = "glyph">The text cluster.</param>
    /// <param name = "rectangle">The cluster bounds.</param>
    /// <param name="isCurrent">The source authority check.</param>
    /// <returns>Whether the captured source remains current.</returns>
    private static bool DrawDecorations(DrawingContext drawingContext, RichGlyph glyph, Rect rectangle, Func<bool> isCurrent)
    {
        if (!glyph.HasText)
        {
            return isCurrent();
        }

        var locations = 0;
        for (Documents.TextElement? element = glyph.Element; element is not null; element = element.DecorationParent)
        {
            if (element.TextDecorations is not { } decorations)
            {
                continue;
            }

            foreach (var decoration in decorations)
            {
                var location = 1 << (int)decoration.Location;
                if ((locations & location) != 0)
                {
                    continue;
                }

                locations |= location;
                var lineY = decoration.Location switch
                {
                    TextDecorationLocation.OverLine => rectangle.Y,
                    TextDecorationLocation.Strikethrough => rectangle.Y + (rectangle.Height * HalfLine),
                    _ => rectangle.Y + rectangle.Height - 1,
                };
                drawingContext.DrawRectangle(glyph.Element.Foreground, null, new(rectangle.X, lineY, rectangle.Width, 1));
                if (!isCurrent())
                {
                    return false;
                }
            }
        }

        return isCurrent();
    }

    /// <summary>Finds the nearest insertion edge on a visual line.</summary>
    /// <param name = "glyphs">The shaped glyphs.</param>
    /// <param name = "x">The horizontal position.</param>
    /// <param name = "y">The vertical position.</param>
    /// <returns>The logical insertion offset.</returns>
    private static int FindClosestOffset(List<RichGlyph> glyphs, double x, double y)
    {
        var line = FindLineOrdinal(glyphs, x, y);
        var nearest = double.PositiveInfinity;
        var offset = 0;
        foreach (var glyph in glyphs)
        {
            if (glyph.LineOrdinal != line)
            {
                continue;
            }

            var distance = Math.Min(Math.Abs(x - glyph.X), Math.Abs(x - glyph.X - glyph.Width));
            if (distance < nearest)
            {
                nearest = distance;
                offset = FindGlyphOffset(glyph, x);
            }
        }

        return offset;
    }

    /// <summary>Converts a visual edge into a logical insertion offset.</summary>
    /// <param name = "glyph">The shaped cluster.</param>
    /// <param name = "x">The horizontal position.</param>
    /// <returns>The logical insertion offset.</returns>
    private static int FindGlyphOffset(RichGlyph glyph, double x)
    {
        if (!glyph.HasText)
        {
            return glyph.Start;
        }

        var rightHalf = x >= glyph.X + (glyph.Width * HalfLine);
        return rightHalf != glyph.IsRightToLeft ? glyph.Start + glyph.Length : glyph.Start;
    }

    /// <summary>Finds the visual line nearest a point.</summary>
    /// <param name = "glyphs">The shaped glyphs.</param>
    /// <param name = "x">The horizontal position, which decides between lines at the same height such as the cells of a table row.</param>
    /// <param name = "y">The vertical position.</param>
    /// <returns>The visual line identity.</returns>
    private static int FindLineOrdinal(List<RichGlyph> glyphs, double x, double y)
    {
        var line = 0;
        var nearest = double.PositiveInfinity;
        var nearestAcross = double.PositiveInfinity;
        foreach (var glyph in glyphs)
        {
            var distance = Math.Max(0, Math.Max(glyph.Y - y, y - glyph.Y - glyph.Height));
            var across = Math.Max(0, Math.Max(glyph.X - x, x - glyph.X - glyph.Width));
            if (distance < nearest || (distance <= nearest && across < nearestAcross))
            {
                nearest = distance;
                nearestAcross = across;
                line = glyph.LineOrdinal;
            }
        }

        return line;
    }

    /// <summary>Measures text or an embedded visual.</summary>
    /// <param name = "text">The text element.</param>
    /// <param name = "element">The document element.</param>
    /// <param name = "face">The font face.</param>
    /// <param name = "width">The available width.</param>
    /// <returns>The element size.</returns>
    private static Size MeasureGlyph(string text, Documents.TextElement element, Typeface face, double width)
    {
        if (element is not Documents.InlineUIContainer { Child: { } child })
        {
            return TextServices.MeasureFormatted(text, ScriptFontSize(element), face);
        }

        child.Measure(new(width, double.PositiveInfinity));
        return child.DesiredSize;
    }

    /// <summary>Clamps scrolling after document or viewport changes.</summary>
    /// <param name = "layout">The current document layout.</param>
    private void ClampVerticalOffset(RichLayout layout)
    {
        _verticalOffset = VerticalScrollBarVisibility == ScrollBarVisibility.Disabled ? 0 : Math.Clamp(_verticalOffset, 0, MaximumVerticalOffset(layout));
        _horizontalOffset = HorizontalScrollBarVisibility == ScrollBarVisibility.Disabled ? 0 : Math.Clamp(_horizontalOffset, 0, MaximumHorizontalOffset(layout));
    }

    /// <summary>Draws the active insertion caret.</summary>
    /// <param name = "drawingContext">The drawing context.</param>
    /// <param name = "layout">The shaped document layout.</param>
    private void DrawCaret(DrawingContext drawingContext, RichLayout layout)
    {
        if (!IsCaretVisible || SelectedLength != 0)
        {
            return;
        }

        var rectangle = GetTextSpaceCharacterRect(CaretOffset);
        foreach (var glyph in layout.Glyphs)
        {
            if (CaretOffset >= glyph.Start && CaretOffset < glyph.Start + glyph.Length && glyph.IsRightToLeft)
            {
                rectangle = new(rectangle.X + rectangle.Width, rectangle.Y, 1, rectangle.Height);
                break;
            }
        }

        var x = Math.Clamp(rectangle.X, 0, Math.Max(0, _richViewport.Right - 1));
        drawingContext.DrawRectangle(CaretBrush ?? Foreground, null, new(x, rectangle.Y, 1, rectangle.Height));
    }

    /// <summary>Draws embedded visuals under the active text clip.</summary>
    /// <param name = "drawingContext">The drawing context.</param>
    /// <param name = "glyphs">The document clusters.</param>
    /// <param name="isCurrent">The source authority check.</param>
    /// <returns>Whether the captured source remains current.</returns>
    private bool DrawEmbeddedVisuals(DrawingContext drawingContext, List<RichGlyph> glyphs, Func<bool> isCurrent)
    {
        foreach (var glyph in glyphs)
        {
            if (glyph.Element is not Documents.InlineUIContainer { Child: { } child })
            {
                continue;
            }

            var rectangle = GlyphRect(glyph);
            child.Arrange(rectangle);
            if (!isCurrent())
            {
                return false;
            }

            drawingContext.DrawVisual(child);
            if (!isCurrent())
            {
                return false;
            }

            if (IsSelected(glyph))
            {
                drawingContext.DrawRectangle(SelectionDrawBrush, null, rectangle);
                if (!isCurrent())
                {
                    return false;
                }
            }
        }

        return isCurrent();
    }

    /// <summary>Draws text backgrounds, selection, and decorations outside glyph effects.</summary>
    /// <param name="drawingContext">The recording target.</param>
    /// <param name="glyphs">The document clusters.</param>
    /// <param name="isCurrent">The source authority check.</param>
    /// <returns>Whether the captured source remains current.</returns>
    private bool DrawGlyphBackgrounds(DrawingContext drawingContext, List<RichGlyph> glyphs, Func<bool> isCurrent)
    {
        var highlights = ResolveHighlights();
        foreach (var glyph in glyphs)
        {
            if (!IsInRenderBand(glyph.Y, glyph.Height))
            {
                continue;
            }

            if (!DrawGlyphBackground(drawingContext, highlights, glyph, isCurrent))
            {
                return false;
            }
        }

        return isCurrent();
    }

    /// <summary>Draws the text background, highlight, selection and decorations of one cluster.</summary>
    /// <param name="drawingContext">The recording target.</param>
    /// <param name="highlights">The spans of the highlights.</param>
    /// <param name="glyph">The shaped cluster.</param>
    /// <param name="isCurrent">The source authority check.</param>
    /// <returns>Whether the captured source remains current.</returns>
    private bool DrawGlyphBackground(DrawingContext drawingContext, HighlightSpan[] highlights, RichGlyph glyph, Func<bool> isCurrent)
    {
        var rectangle = GlyphRect(glyph);
        if (GetInlineBackground(glyph.Element) is { } background)
        {
            drawingContext.DrawRectangle(background, null, rectangle);
            if (!isCurrent())
            {
                return false;
            }
        }

        if (!DrawHighlight(drawingContext, highlights, glyph, rectangle, isCurrent))
        {
            return false;
        }

        if (IsSelected(glyph))
        {
            drawingContext.DrawRectangle(SelectionDrawBrush, null, rectangle);
            if (!isCurrent())
            {
                return false;
            }
        }

        return DrawDecorations(drawingContext, glyph, rectangle, isCurrent);
    }

    /// <summary>Draws uniformly effected shaped partitions in their containing line's coordinates.</summary>
    /// <param name="drawingContext">The recording target.</param>
    /// <param name="chunks">The shaped partitions.</param>
    /// <param name="isCurrent">The source authority check.</param>
    /// <returns>Whether the captured source remains current.</returns>
    private bool DrawTextChunks(DrawingContext drawingContext, List<RichChunk> chunks, Func<bool> isCurrent)
    {
        foreach (var chunk in chunks)
        {
            if (!IsInRenderBand(chunk.Y, chunk.Height))
            {
                continue;
            }

            var formatted = new FormattedText(chunk.Text, Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, chunk.Face, chunk.FontSize, chunk.Foreground);
            if (!isCurrent())
            {
                return false;
            }

            if (chunk.Effects.Length == 0)
            {
                DrawChunkText(drawingContext, chunk, formatted);
                if (!isCurrent())
                {
                    return false;
                }

                continue;
            }

            var pushes = 0;
            try
            {
                var lineOrigin = new TranslateTransform(chunk.LineOriginX - _horizontalOffset, chunk.Y + ScriptDrop(chunk.Element) - _verticalOffset);
                TextEffectRenderSupport.PushResource(drawingContext, lineOrigin, null, ref pushes);
                if (!isCurrent() || !TextEffectRenderSupport.DrawText(drawingContext, formatted, chunk.Effects, new(chunk.X - chunk.LineOriginX, 0), isCurrent))
                {
                    return false;
                }
            }
            finally
            {
                for (var index = 0; index < pushes; index++)
                {
                    drawingContext.Pop();
                }
            }
        }

        return isCurrent();
    }

    /// <summary>Converts a shaped cluster into control-relative bounds.</summary>
    /// <param name = "glyph">The shaped cluster.</param>
    /// <returns>The control-relative bounds.</returns>
    private Rect GlyphRect(RichGlyph glyph) => new(glyph.X - _horizontalOffset, glyph.Y - _verticalOffset, glyph.Width, glyph.Height);

    /// <summary>Checks whether a cluster intersects the selection.</summary>
    /// <param name = "glyph">The shaped cluster.</param>
    /// <returns>Whether the cluster is selected.</returns>
    private bool IsSelected(RichGlyph glyph) => PageSelection is { } page
        ? page.Covers(glyph.Start - HighlightOffset, glyph.Length)
        : IsSelectionVisible && SelectedLength > 0 && !IsTableCellRangeSelected && glyph.Start < SelectedStart + SelectedLength && glyph.Start + glyph.Length > SelectedStart;

    /// <summary>Gets the maximum horizontal document offset.</summary>
    /// <param name = "layout">The current document layout.</param>
    /// <returns>The maximum horizontal offset.</returns>
    private double MaximumHorizontalOffset(RichLayout layout) => Math.Max(0, layout.Width - _richViewport.Width);

    /// <summary>Gets the maximum offset for the document and viewport.</summary>
    /// <param name = "layout">The current document layout.</param>
    /// <returns>The maximum vertical offset.</returns>
    private double MaximumVerticalOffset(RichLayout layout) => Math.Max(0, layout.Height - _richViewport.Height);

    /// <summary>Attaches current inline visuals and removes obsolete ones.</summary>
    private void SynchronizeInlineChildren()
    {
        if (_layoutSource is not null)
        {
            return;
        }

        var current = new List<UIElement>();
        foreach (var segment in Document.GetSegments())
        {
            if (segment.Element is not Documents.InlineUIContainer { Child: { } child })
            {
                continue;
            }

            current.Add(child);
            if (!_inlineChildren.Contains(child))
            {
                AttachInlineVisual(child);
                _inlineChildren.Add(child);
            }
        }

        AttachBlockContainers(Document.Blocks, current);
        for (var index = _inlineChildren.Count - 1; index >= 0; index--)
        {
            if (!current.Contains(_inlineChildren[index]))
            {
                DetachInlineVisual(_inlineChildren[index]);
                _inlineChildren.RemoveAt(index);
            }
        }
    }
}
