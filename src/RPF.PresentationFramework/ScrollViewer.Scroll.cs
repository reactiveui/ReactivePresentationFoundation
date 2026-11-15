// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Handles physical scrolling and scrollbar chrome.</summary>
public partial class ScrollViewer
{
    /// <summary>The physical distance of one line scroll.</summary>
    private const double LineDistance = 16;

    /// <summary>The minimum draggable thumb length.</summary>
    private const double MinimumThumb = 8;

    /// <summary>The scrollbar track brush.</summary>
    private static readonly Brush TrackBrush = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#E5E5E5"));

    /// <summary>The scrollbar thumb brush.</summary>
    private static readonly Brush ThumbBrush = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#888888"));

    /// <summary>Whether a scrollbar thumb currently owns pointer motion.</summary>
    private bool _draggingThumb;

    /// <summary>Whether the active thumb belongs to the vertical axis.</summary>
    private bool _draggingVertical;

    /// <summary>The pointer displacement within the pressed thumb.</summary>
    private double _thumbPointerOffset;

    /// <summary>Performs LineLeft in physical viewport units.</summary>
    public void LineLeft() => ScrollToHorizontalOffset(HorizontalOffset - LineDistance);

    /// <summary>Performs LineRight in physical viewport units.</summary>
    public void LineRight() => ScrollToHorizontalOffset(HorizontalOffset + LineDistance);

    /// <summary>Performs LineUp in physical viewport units.</summary>
    public void LineUp() => ScrollToVerticalOffset(VerticalOffset - LineDistance);

    /// <summary>Performs LineDown in physical viewport units.</summary>
    public void LineDown() => ScrollToVerticalOffset(VerticalOffset + LineDistance);

    /// <summary>Performs PageLeft in physical viewport units.</summary>
    public void PageLeft() => ScrollToHorizontalOffset(HorizontalOffset - ViewportWidth);

    /// <summary>Performs PageRight in physical viewport units.</summary>
    public void PageRight() => ScrollToHorizontalOffset(HorizontalOffset + ViewportWidth);

    /// <summary>Performs PageUp in physical viewport units.</summary>
    public void PageUp() => ScrollToVerticalOffset(VerticalOffset - ViewportHeight);

    /// <summary>Performs PageDown in physical viewport units.</summary>
    public void PageDown() => ScrollToVerticalOffset(VerticalOffset + ViewportHeight);

    /// <summary>Performs ScrollToLeftEnd in physical viewport units.</summary>
    public void ScrollToLeftEnd() => ScrollToHorizontalOffset(0);

    /// <summary>Performs ScrollToRightEnd in physical viewport units.</summary>
    public void ScrollToRightEnd() => ScrollToHorizontalOffset(double.PositiveInfinity);

    /// <summary>Performs ScrollToTop in physical viewport units.</summary>
    public void ScrollToTop() => ScrollToVerticalOffset(0);

    /// <summary>Performs ScrollToBottom in physical viewport units.</summary>
    public void ScrollToBottom() => ScrollToVerticalOffset(double.PositiveInfinity);

    /// <summary>Performs ScrollToHome in physical viewport units.</summary>
    public void ScrollToHome()
    {
        ScrollToLeftEnd();
        ScrollToTop();
    }

    /// <summary>Performs ScrollToEnd in physical viewport units.</summary>
    public void ScrollToEnd()
    {
        ScrollToLeftEnd();
        ScrollToBottom();
    }

    /// <summary>Scrolls to a clamped horizontal content offset.</summary>
    /// <param name="offset">The requested physical offset.</param>
    public void ScrollToHorizontalOffset(double offset)
    {
        VerifyAccess();
        if (double.IsNaN(offset))
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        if (Template is not null && ScrollInfo is { } info)
        {
            info.SetHorizontalOffset(Math.Clamp(offset, 0, ScrollableLength(info.ExtentWidth, info.ViewportWidth, HorizontalScrollBarVisibility)));
            _ = SyncScrollInfo();
            return;
        }

        if (!_hasViewport)
        {
            _pendingHorizontalOffset = offset;
        }

        var maximum = HorizontalScrollBarVisibility == ScrollBarVisibility.Disabled ? 0 : ScrollableWidth;
        SetValue(HorizontalOffsetPropertyKey, Math.Clamp(offset, 0, maximum));
        if (!_hasViewport || Template is not null)
        {
            return;
        }

        ArrangeViewport();
    }

    /// <summary>Scrolls to a clamped vertical content offset.</summary>
    /// <param name="offset">The requested physical offset.</param>
    public void ScrollToVerticalOffset(double offset)
    {
        VerifyAccess();
        if (double.IsNaN(offset))
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        if (Template is not null && ScrollInfo is { } info)
        {
            info.SetVerticalOffset(Math.Clamp(offset, 0, ScrollableLength(info.ExtentHeight, info.ViewportHeight, VerticalScrollBarVisibility)));
            _ = SyncScrollInfo();
            return;
        }

        if (!_hasViewport)
        {
            _pendingVerticalOffset = offset;
        }

        var maximum = VerticalScrollBarVisibility == ScrollBarVisibility.Disabled ? 0 : ScrollableHeight;
        SetValue(VerticalOffsetPropertyKey, Math.Clamp(offset, 0, maximum));
        if (!_hasViewport || Template is not null)
        {
            return;
        }

        ArrangeViewport();
    }

    /// <summary>Scrolls unhandled wheel input and bubbles unchanged offsets.</summary>
    /// <param name="e">The routed wheel packet.</param>
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (e.Handled || e.Delta == 0)
        {
            return;
        }

        const double WheelDetent = 120;
        const double LinesPerDetent = 3;
        var horizontal = e.IsHorizontal || (Input.Keyboard.Modifiers & Input.ModifierKeys.Shift) != 0;
        var before = horizontal ? HorizontalOffset : VerticalOffset;
        var change = e.Delta / WheelDetent * LinesPerDetent * LineDistance;
        if (horizontal)
        {
            ScrollToHorizontalOffset(before + (e.IsHorizontal ? change : -change));
        }
        else
        {
            ScrollToVerticalOffset(before - change);
        }

        e.Handled = Math.Abs(before - (horizontal ? HorizontalOffset : VerticalOffset)) > 0;
    }

    /// <summary>Starts thumb capture or pages toward a track press.</summary>
    /// <param name="position">The element-local pointer position.</param>
    protected override void OnPointerPressed(Point position)
    {
        base.OnPointerPressed(position);
        _draggingThumb = false;
        if (!CanInteractWithScrollChrome())
        {
            return;
        }

        if (!TryGetScrollAxis(position, out var vertical))
        {
            return;
        }

        var thumb = ScrollThumb(vertical);
        var coordinate = vertical ? position.Y : position.X;
        var start = vertical ? thumb.Y : thumb.X;
        if (ContainsScrollPoint(thumb, position))
        {
            _draggingThumb = true;
            _draggingVertical = vertical;
            _thumbPointerOffset = coordinate - start;
            return;
        }

        var page = vertical ? ViewportHeight : ViewportWidth;
        var offset = vertical ? VerticalOffset : HorizontalOffset;
        SetScrollOffset(vertical, offset + (coordinate < start ? -page : page));
    }

    /// <summary>Moves a captured thumb even when the pointer leaves its track.</summary>
    /// <param name="position">The element-local pointer position.</param>
    protected override void OnPointerMoved(Point position)
    {
        base.OnPointerMoved(position);
        if (!_draggingThumb || !IsEnabled || Template is not null)
        {
            return;
        }

        var vertical = _draggingVertical;
        var track = ScrollTrack(vertical);
        var thumb = ScrollThumb(vertical);
        var travel = vertical ? track.Height - thumb.Height : track.Width - thumb.Width;
        var coordinate = vertical ? position.Y - track.Y : position.X - track.X;
        var maximum = vertical ? ScrollableHeight : ScrollableWidth;
        var target = travel > 0 ? Math.Clamp((coordinate - _thumbPointerOffset) / travel, 0, 1) * maximum : 0;
        SetScrollOffset(vertical, target);
    }

    /// <summary>Releases the active scrollbar thumb capture.</summary>
    /// <param name="position">The element-local pointer position.</param>
    protected override void OnPointerReleased(Point position)
    {
        base.OnPointerReleased(position);
        _draggingThumb = false;
    }

    /// <summary>Checks whether a pointer belongs to a scrollbar rectangle.</summary>
    /// <param name="rectangle">The scrollbar rectangle.</param>
    /// <param name="point">The pointer position.</param>
    /// <returns>Whether the point is inside the rectangle.</returns>
    private static bool ContainsScrollPoint(Rect rectangle, Point point) =>
        point.X >= rectangle.X && point.X < rectangle.Right && point.Y >= rectangle.Y && point.Y < rectangle.Bottom;

    /// <summary>Resolves the visible scrollbar containing a pointer.</summary>
    /// <param name="position">The element-local pointer position.</param>
    /// <param name="vertical">Whether the resolved axis is vertical.</param>
    /// <returns>Whether the pointer belongs to a visible scrollbar.</returns>
    private bool TryGetScrollAxis(Point position, out bool vertical)
    {
        vertical = ComputedVerticalScrollBarVisibility == Visibility.Visible && ContainsScrollPoint(ScrollTrack(true), position);
        return vertical || (ComputedHorizontalScrollBarVisibility == Visibility.Visible && ContainsScrollPoint(ScrollTrack(false), position));
    }

    /// <summary>Checks whether the arranged built-in scrollbar chrome accepts input.</summary>
    /// <returns>Whether the built-in chrome is interactive.</returns>
    private bool CanInteractWithScrollChrome() => IsEnabled && Template is null && _hasViewport;

    /// <summary>Updates one physical scrolling axis.</summary>
    /// <param name="vertical">Whether to update the vertical axis.</param>
    /// <param name="offset">The requested offset.</param>
    private void SetScrollOffset(bool vertical, double offset)
    {
        if (vertical)
        {
            ScrollToVerticalOffset(offset);
        }
        else
        {
            ScrollToHorizontalOffset(offset);
        }
    }

    /// <summary>Gets the scrollbar track outside the content viewport.</summary>
    /// <param name="vertical">Whether to get the vertical track.</param>
    /// <returns>The track rectangle.</returns>
    private Rect ScrollTrack(bool vertical) => vertical
        ? new(_viewportBounds.Right, _viewportBounds.Y, ScrollGutter, ViewportHeight)
        : new(_viewportBounds.X, _viewportBounds.Bottom, ViewportWidth, ScrollGutter);

    /// <summary>Gets the proportional thumb used for rendering and input.</summary>
    /// <param name="vertical">Whether to get the vertical thumb.</param>
    /// <returns>The thumb rectangle.</returns>
    private Rect ScrollThumb(bool vertical)
    {
        var track = ScrollTrack(vertical);
        var length = vertical ? track.Height : track.Width;
        var extent = vertical ? ExtentHeight : ExtentWidth;
        var maximum = vertical ? ScrollableHeight : ScrollableWidth;
        var offset = vertical ? VerticalOffset : HorizontalOffset;
        var thumbLength = Math.Min(length, Math.Max(MinimumThumb, length * Math.Min(1, length / Math.Max(1, extent))));
        var position = maximum > 0 ? (length - thumbLength) * offset / maximum : 0;
        return vertical
            ? new(track.X, track.Y + position, track.Width, thumbLength)
            : new(track.X + position, track.Y, thumbLength, track.Height);
    }

    /// <summary>Draws visible scrollbar tracks and proportional thumbs.</summary>
    /// <param name="context">The drawing context.</param>
    private void DrawScrollBars(DrawingContext context)
    {
        if (ComputedVerticalScrollBarVisibility == Visibility.Visible)
        {
            DrawScrollBar(context, true);
        }

        if (ComputedHorizontalScrollBarVisibility != Visibility.Visible)
        {
            return;
        }

        DrawScrollBar(context, false);
    }

    /// <summary>Draws one scrollbar outside the content clip.</summary>
    /// <param name="context">The drawing context.</param>
    /// <param name="vertical">Whether the axis is vertical.</param>
    private void DrawScrollBar(DrawingContext context, bool vertical)
    {
        context.DrawRectangle(TrackBrush, null, ScrollTrack(vertical));
        context.DrawRectangle(ThumbBrush, null, ScrollThumb(vertical));
    }
}
