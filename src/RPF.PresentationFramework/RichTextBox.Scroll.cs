// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Resolves document viewport geometry and scrollbar interaction.</summary>
public partial class RichTextBox
{
    /// <summary>The scrollbar gutter width.</summary>
    private const double ScrollGutter = 12;

    /// <summary>The minimum draggable thumb length.</summary>
    private const double MinimumThumbLength = 8;

    /// <summary>The bounded number of visibility resolution passes.</summary>
    private const int ScrollResolutionPasses = 4;

    /// <summary>The scrollbar track brush.</summary>
    private static readonly Brush ScrollTrackBrush = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#E5E5E5"));

    /// <summary>The scrollbar thumb brush.</summary>
    private static readonly Brush ScrollThumbBrush = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#888888"));

    /// <summary>The resolved document viewport.</summary>
    private Rect _richViewport;

    /// <summary>The resolved vertical gutter visibility.</summary>
    private bool _showVerticalScrollBar;

    /// <summary>The resolved horizontal gutter visibility.</summary>
    private bool _showHorizontalScrollBar;

    /// <summary>Whether the active pointer press belongs to scroll chrome.</summary>
    private bool _scrollPointerPressed;

    /// <summary>Whether the current thumb drag is vertical.</summary>
    private bool _verticalThumbDrag;

    /// <summary>Whether the current thumb drag is horizontal.</summary>
    private bool _horizontalThumbDrag;

    /// <summary>The pointer displacement within the pressed thumb.</summary>
    private double _thumbPointerOffset;

    /// <summary>Checks whether a point is within a rectangle.</summary>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="point">The point.</param>
    /// <returns>Whether the point is contained.</returns>
    private static bool ContainsScrollPoint(in Rect rectangle, Point point) =>
        point.X >= rectangle.X && point.X < rectangle.Right && point.Y >= rectangle.Y && point.Y < rectangle.Bottom;

    /// <summary>Resolves one axis visibility.</summary>
    /// <param name="visibility">The axis policy.</param>
    /// <param name="overflow">Whether the axis overflows.</param>
    /// <returns>Whether the gutter is visible.</returns>
    private static bool ShowsScrollBar(ScrollBarVisibility visibility, bool overflow) => visibility == ScrollBarVisibility.Visible || (visibility == ScrollBarVisibility.Auto && overflow);

    /// <summary>Resolves visible gutters and shapes the document at the final width.</summary>
    /// <param name="size">The control size.</param>
    /// <returns>The resolved document layout.</returns>
    private RichLayout ResolveScrollLayout(Size size) => ResolveScrollLayout(size, true, out _, out _);

    /// <summary>Shapes the document without publishing a measurement viewport.</summary>
    /// <param name="size">The control size.</param>
    /// <param name="publishViewport">Whether to publish geometry and clamp offsets.</param>
    /// <param name="vertical">Whether the vertical gutter is visible.</param>
    /// <param name="horizontal">Whether the horizontal gutter is visible.</param>
    /// <returns>The resolved document layout.</returns>
    private RichLayout ResolveScrollLayout(Size size, bool publishViewport, out bool vertical, out bool horizontal)
    {
        vertical = ShowsScrollBar(VerticalScrollBarVisibility, _showVerticalScrollBar);
        horizontal = ShowsScrollBar(HorizontalScrollBarVisibility, _showHorizontalScrollBar);
        Rect viewport = default;
        RichLayout? layout = null;
        for (var pass = 0; pass <= ScrollResolutionPasses; pass++)
        {
            viewport = new(
                ContentInset,
                ContentInset,
                Math.Max(0, size.Width - ContentInsets - (vertical ? ScrollGutter : 0)),
                Math.Max(0, size.Height - ContentInsets - (horizontal ? ScrollGutter : 0)));
            layout = BuildLayout(double.IsFinite(viewport.Width) ? Math.Max(1, viewport.Width) : double.PositiveInfinity);
            var nextVertical = ShowsScrollBar(VerticalScrollBarVisibility, layout.End.Y + layout.EndHeight > viewport.Height);
            var nextHorizontal = ShowsScrollBar(HorizontalScrollBarVisibility, layout.Width > viewport.Width);
            if ((nextVertical == vertical && nextHorizontal == horizontal) || pass >= ScrollResolutionPasses)
            {
                break;
            }

            vertical = nextVertical;
            horizontal = nextHorizontal;
        }

        ArgumentNullException.ThrowIfNull(layout);
        if (publishViewport)
        {
            _richViewport = viewport;
            _showVerticalScrollBar = vertical;
            _showHorizontalScrollBar = horizontal;
            ClampVerticalOffset(layout);
        }

        return layout;
    }

    /// <summary>Gets the track for an axis.</summary>
    /// <param name="vertical">Whether the axis is vertical.</param>
    /// <returns>The track rectangle.</returns>
    private Rect ScrollTrack(bool vertical) => vertical
        ? new(_richViewport.Right, ContentInset, ScrollGutter, _richViewport.Height)
        : new(ContentInset, _richViewport.Bottom, _richViewport.Width, ScrollGutter);

    /// <summary>Gets a thumb from the current extent and viewport.</summary>
    /// <param name="layout">The document layout.</param>
    /// <param name="vertical">Whether the axis is vertical.</param>
    /// <returns>The thumb rectangle.</returns>
    private Rect ScrollThumb(RichLayout layout, bool vertical)
    {
        var track = ScrollTrack(vertical);
        var length = vertical ? track.Height : track.Width;
        var extent = vertical ? layout.End.Y + layout.EndHeight : layout.Width;
        var maximum = vertical ? MaximumVerticalOffset(layout) : MaximumHorizontalOffset(layout);
        var offset = vertical ? _verticalOffset : _horizontalOffset;
        var thumbLength = Math.Min(length, Math.Max(MinimumThumbLength, length * Math.Min(1, length / Math.Max(1, extent))));
        var position = maximum > 0 ? (length - thumbLength) * offset / maximum : 0;
        return vertical ? new(track.X, track.Y + position, track.Width, thumbLength) : new(track.X + position, track.Y, thumbLength, track.Height);
    }

    /// <summary>Draws scrollbar chrome outside the document clip.</summary>
    /// <param name="context">The drawing context.</param>
    /// <param name="layout">The document layout.</param>
    private void DrawScrollBars(DrawingContext context, RichLayout layout)
    {
        if (_showVerticalScrollBar)
        {
            context.DrawRectangle(ScrollTrackBrush, null, ScrollTrack(true));
            context.DrawRectangle(ScrollThumbBrush, null, ScrollThumb(layout, true));
        }

        if (!_showHorizontalScrollBar)
        {
            return;
        }

        context.DrawRectangle(ScrollTrackBrush, null, ScrollTrack(false));
        context.DrawRectangle(ScrollThumbBrush, null, ScrollThumb(layout, false));
    }

    /// <summary>Captures a scrollbar press or pages the document.</summary>
    /// <param name="position">The pointer position.</param>
    /// <returns>Whether the pointer belongs to scroll chrome.</returns>
    private bool TryPressScrollBar(Point position)
    {
        var layout = ResolveScrollLayout(new(Bounds.Width, Bounds.Height));
        var vertical = _showVerticalScrollBar && ContainsScrollPoint(ScrollTrack(true), position);
        var horizontal = _showHorizontalScrollBar && ContainsScrollPoint(ScrollTrack(false), position);
        if (!vertical && !horizontal)
        {
            return !ContainsScrollPoint(_richViewport, position);
        }

        PressScrollAxis(layout, position, vertical);
        return true;
    }

    /// <summary>Starts a thumb drag or pages along an axis.</summary>
    /// <param name="layout">The document layout.</param>
    /// <param name="position">The pointer position.</param>
    /// <param name="vertical">Whether the axis is vertical.</param>
    private void PressScrollAxis(RichLayout layout, Point position, bool vertical)
    {
        _scrollPointerPressed = true;
        var thumb = ScrollThumb(layout, vertical);
        var coordinate = vertical ? position.Y : position.X;
        var thumbStart = vertical ? thumb.Y : thumb.X;
        if (ContainsScrollPoint(thumb, position))
        {
            _verticalThumbDrag = vertical;
            _horizontalThumbDrag = !vertical;
            _thumbPointerOffset = coordinate - thumbStart;
            return;
        }

        var page = vertical ? _richViewport.Height : _richViewport.Width;
        var offset = vertical ? _verticalOffset : _horizontalOffset;
        var target = Math.Max(0, offset + (coordinate < thumbStart ? -page : page));
        SetScrollAxisOffset(vertical, target);
    }

    /// <summary>Sets one document axis offset.</summary>
    /// <param name="vertical">Whether the axis is vertical.</param>
    /// <param name="target">The target offset.</param>
    private void SetScrollAxisOffset(bool vertical, double target)
    {
        if (vertical)
        {
            ScrollToVerticalOffset(target);
        }
        else
        {
            ScrollToHorizontalOffset(target);
        }
    }

    /// <summary>Updates the offset during a scrollbar thumb drag.</summary>
    /// <param name="position">The pointer position.</param>
    private void MoveScrollThumb(Point position)
    {
        if (!_verticalThumbDrag && !_horizontalThumbDrag)
        {
            return;
        }

        var layout = ResolveScrollLayout(new(Bounds.Width, Bounds.Height));
        var vertical = _verticalThumbDrag;
        var track = ScrollTrack(vertical);
        var thumb = ScrollThumb(layout, vertical);
        var travel = vertical ? track.Height - thumb.Height : track.Width - thumb.Width;
        var coordinate = vertical ? position.Y - track.Y : position.X - track.X;
        var maximum = vertical ? MaximumVerticalOffset(layout) : MaximumHorizontalOffset(layout);
        var target = travel > 0 ? Math.Clamp((coordinate - _thumbPointerOffset) / travel, 0, 1) * maximum : 0;
        if (vertical)
        {
            ScrollToVerticalOffset(target);
        }
        else
        {
            ScrollToHorizontalOffset(target);
        }
    }
}
