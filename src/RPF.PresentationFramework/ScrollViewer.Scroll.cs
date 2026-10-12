// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Handles physical scrolling and scrollbar chrome.</summary>
public partial class ScrollViewer
{
    /// <summary>The physical distance of one line scroll.</summary>
    private const double LineDistance = 16;

    /// <summary>The scrollbar track brush.</summary>
    private static readonly Brush TrackBrush = new SolidColorBrush(Color.Parse("#E5E5E5"));

    /// <summary>The scrollbar thumb brush.</summary>
    private static readonly Brush ThumbBrush = new SolidColorBrush(Color.Parse("#888888"));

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
    public void ScrollToRightEnd() => ScrollToHorizontalOffset(ScrollableWidth);

    /// <summary>Performs ScrollToTop in physical viewport units.</summary>
    public void ScrollToTop() => ScrollToVerticalOffset(0);

    /// <summary>Performs ScrollToBottom in physical viewport units.</summary>
    public void ScrollToBottom() => ScrollToVerticalOffset(ScrollableHeight);

    /// <summary>Performs ScrollToHome in physical viewport units.</summary>
    public void ScrollToHome() => ScrollToTop();

    /// <summary>Performs ScrollToEnd in physical viewport units.</summary>
    public void ScrollToEnd() => ScrollToBottom();

    /// <summary>Scrolls to a clamped horizontal content offset.</summary>
    /// <param name="offset">The requested physical offset.</param>
    public void ScrollToHorizontalOffset(double offset)
    {
        VerifyAccess();
        if (double.IsNaN(offset))
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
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
    protected override void OnMouseWheel(Input.MouseWheelEventArgs e)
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
        const double MinimumThumb = 8;
        var length = vertical ? ViewportHeight : ViewportWidth;
        var extent = vertical ? ExtentHeight : ExtentWidth;
        var maximum = vertical ? ScrollableHeight : ScrollableWidth;
        var offset = vertical ? VerticalOffset : HorizontalOffset;
        var thumbLength = Math.Min(length, Math.Max(MinimumThumb, length * Math.Min(1, length / Math.Max(1, extent))));
        var position = maximum > 0 ? (length - thumbLength) * offset / maximum : 0;
        var track = vertical
            ? new Rect(_viewportBounds.Right, _viewportBounds.Y, ScrollGutter, length)
            : new Rect(_viewportBounds.X, _viewportBounds.Bottom, length, ScrollGutter);
        var thumb = vertical
            ? new Rect(track.X, track.Y + position, track.Width, thumbLength)
            : new Rect(track.X + position, track.Y, thumbLength, track.Height);
        context.DrawRectangle(TrackBrush, null, track);
        context.DrawRectangle(ThumbBrush, null, thumb);
    }
}
