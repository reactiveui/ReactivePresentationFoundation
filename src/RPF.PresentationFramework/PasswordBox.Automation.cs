// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <content>The selection and the length of the password as the text pattern of UI Automation reads them, without the characters.</content>
public sealed partial class PasswordBox
{
    /// <summary>Gets the number of characters of the password.</summary>
    internal int AutomationLength => _password.Length;

    /// <summary>Gets the scroll viewer of the template that shows the mask, or null when the template has none.</summary>
    internal ScrollViewer? AutomationScrollViewer
    {
        get
        {
            for (var visual = _view?.ParentVisual; visual is not null; visual = visual.ParentVisual)
            {
                if (visual is ScrollViewer viewer)
                {
                    return viewer;
                }
            }

            return null;
        }
    }

    /// <summary>Gets the area in which the mask is shown, in the coordinates of the control.</summary>
    internal Rect AutomationMaskArea => _view is not null ? ViewMaskArea(_view) : OwnMaskArea();

    /// <summary>Gets a value indicating whether automation scrolled the mask away from the caret and nothing has changed since.</summary>
    private bool OffsetIsPinned => _pinnedCaret == _caret && _pinnedLength == _password.Length;

    /// <summary>Gets the selection.</summary>
    /// <param name="start">Receives the first selected offset.</param>
    /// <param name="end">Receives the offset after the last selected character.</param>
    internal void GetAutomationSelection(out int start, out int end)
    {
        start = SelectionStart;
        end = start + SelectionLength;
    }

    /// <summary>Gets the rectangle that the masked characters of a stretch of the password take.</summary>
    /// <param name="start">The first offset.</param>
    /// <param name="end">The offset after the last character.</param>
    /// <returns>The rectangle in the coordinates of the control; empty when the mask is not laid out.</returns>
    internal Rect GetAutomationSpanRect(int start, int end)
    {
        var area = AutomationMaskArea;
        if (area.IsEmpty)
        {
            return Rect.Empty;
        }

        var mask = Mask();
        var first = Math.Clamp(start, 0, mask.Length);
        var last = Math.Clamp(end, first, mask.Length);
        var left = WidthOf(mask.AsSpan(0, first));
        return new(area.X + left - _horizontalOffset, area.Y, WidthOf(mask.AsSpan(0, last)) - left, LineHeight);
    }

    /// <summary>Gets the offset of the masked character that is nearest to a point.</summary>
    /// <param name="point">The point in the coordinates of the control.</param>
    /// <returns>The offset, or -1 when the mask is not laid out.</returns>
    internal int GetAutomationOffsetFromPoint(Point point) => AutomationMaskArea.IsEmpty ? -1 : HitOffset(point);

    /// <summary>Gets the part of the mask that is in view.</summary>
    /// <param name="start">Receives the offset of the first character in view.</param>
    /// <param name="end">Receives the offset after the last character in view.</param>
    /// <returns>False when the mask is not laid out.</returns>
    internal bool TryGetAutomationVisibleRange(out int start, out int end)
    {
        start = 0;
        end = 0;
        var area = AutomationMaskArea;
        if (area.IsEmpty)
        {
            return false;
        }

        start = HitOffset(area.TopLeft);
        end = HitOffset(area.TopRight);
        return end >= start;
    }

    /// <summary>Scrolls the mask so that a stretch of it is in view; nothing moves when it is in view already. The mask stays where it is until the caret or the password changes.</summary>
    /// <param name="start">The first offset.</param>
    /// <param name="end">The offset after the last character.</param>
    /// <param name="alignToTop">True to bring the start to the left edge, false to bring the end to the right edge.</param>
    internal void ScrollIntoViewForAutomation(int start, int end, bool alignToTop)
    {
        var area = AutomationMaskArea;
        if (area.IsEmpty)
        {
            return;
        }

        var mask = Mask();
        var first = Math.Clamp(start, 0, mask.Length);
        var last = Math.Clamp(end, first, mask.Length);
        var left = WidthOf(mask.AsSpan(0, first));
        var right = WidthOf(mask.AsSpan(0, last));
        if (left >= _horizontalOffset && right <= _horizontalOffset + area.Width)
        {
            return;
        }

        var wanted = alignToTop ? left : right - area.Width;
        _horizontalOffset = Math.Clamp(wanted, 0, Math.Max(0, WidthOf(mask) - area.Width));
        _pinnedCaret = _caret;
        _pinnedLength = _password.Length;
        InvalidateContent();
    }

    /// <summary>Selects a range of the password.</summary>
    /// <param name="start">The first offset.</param>
    /// <param name="end">The offset after the last character.</param>
    internal void SelectForAutomation(int start, int end)
    {
        _anchor = _password.Boundary(Math.Clamp(start, 0, _password.Length), false);
        MoveCaret(_password.Boundary(Math.Clamp(end, 0, _password.Length), true), true);
    }

    /// <summary>Gets how much of a rendered extent shows: layout clips what lies beyond the explicit size or the maximum.</summary>
    /// <param name="rendered">The rendered extent.</param>
    /// <param name="explicitSize">The Width or Height, or NaN.</param>
    /// <param name="maximum">The MaxWidth or MaxHeight.</param>
    /// <returns>The extent that is visible.</returns>
    private static double VisibleExtent(double rendered, double explicitSize, double maximum) =>
        Math.Min(rendered, Math.Min(maximum, double.IsNaN(explicitSize) ? double.PositiveInfinity : explicitSize));

    /// <summary>Gets the area that a view in the template shows the mask in.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The area in the coordinates of the control; empty when the view has no size.</returns>
    private Rect ViewMaskArea(PasswordBoxView view)
    {
        var viewSize = view.RenderSize;
        if (viewSize.Width <= 0 || viewSize.Height <= 0)
        {
            return Rect.Empty;
        }

        Rect area = new(view.TranslatePoint(default, this), viewSize);

        // The view may be as wide as the whole mask; only what the scroll viewer around it shows is in view.
        if (AutomationScrollViewer is { } viewer)
        {
            area.Intersect(new(viewer.TranslatePoint(default, this), viewer.RenderSize));
        }

        return area;
    }

    /// <summary>Gets the area that the control itself shows the mask in.</summary>
    /// <returns>The area in the coordinates of the control; empty when the control has no room.</returns>
    private Rect OwnMaskArea()
    {
        var left = TextInset + Padding.Left;
        var top = TextInset + Padding.Top;
        var width = Math.Max(0, VisibleExtent(RenderSize.Width, Width, MaxWidth) - left - TextInset - Padding.Right);
        var height = Math.Max(0, VisibleExtent(RenderSize.Height, Height, MaxHeight) - top - TextInset - Padding.Bottom);
        return width > 0 && height > 0 ? new(left, top, width, height) : Rect.Empty;
    }
}
