// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/DocumentGrid.cs.
using System.Windows;
using System.Windows.Media;

namespace MS.Internal.Documents;

/// <summary>The scrolling of the document grid: the extent, the viewport, the offsets and the page and row navigation.</summary>
internal sealed partial class DocumentGrid
{
    /// <inheritdoc/>
    public bool CanHorizontallyScroll { get; set; }

    /// <inheritdoc/>
    public bool CanVerticallyScroll { get; set; }

    /// <inheritdoc/>
    public double ExtentWidth => _rowCache.ExtentWidth;

    /// <inheritdoc/>
    public double ExtentHeight => _rowCache.ExtentHeight;

    /// <inheritdoc/>
    public double ViewportWidth => _viewportWidth;

    /// <inheritdoc/>
    public double ViewportHeight => _viewportHeight;

    /// <inheritdoc/>
    public double HorizontalOffset => Math.Max(Math.Min(_horizontalOffset, ExtentWidth - ViewportWidth), 0.0);

    /// <inheritdoc/>
    public double VerticalOffset => Math.Max(Math.Min(_verticalOffset, ExtentHeight - ViewportHeight), 0.0);

    /// <summary>Gets the distance of a step of the mouse wheel.</summary>
    private static double MouseWheelScrollAmount => LineScrollAmount * SystemParameters.WheelScrollLines;

    /// <summary>Gets a value indicating whether the mouse wheel scrolls by lines; otherwise it scrolls by pages.</summary>
    private static bool IsMouseWheelScrollingByLines => SystemParameters.WheelScrollLines > 0;

    /// <inheritdoc/>
    public void LineUp()
    {
        if (CanVerticallyScroll)
        {
            SetVerticalOffsetInternal(VerticalOffset - LineScrollAmount);
        }
    }

    /// <inheritdoc/>
    public void LineDown()
    {
        if (CanVerticallyScroll)
        {
            SetVerticalOffsetInternal(VerticalOffset + LineScrollAmount);
        }
    }

    /// <inheritdoc/>
    public void LineLeft()
    {
        if (CanHorizontallyScroll)
        {
            SetHorizontalOffsetInternal(HorizontalOffset - LineScrollAmount);
        }
    }

    /// <inheritdoc/>
    public void LineRight()
    {
        if (CanHorizontallyScroll)
        {
            SetHorizontalOffsetInternal(HorizontalOffset + LineScrollAmount);
        }
    }

    /// <inheritdoc/>
    public void PageUp() => SetVerticalOffsetInternal(VerticalOffset - ViewportHeight);

    /// <inheritdoc/>
    public void PageDown() => SetVerticalOffsetInternal(VerticalOffset + ViewportHeight);

    /// <inheritdoc/>
    public void PageLeft() => SetHorizontalOffsetInternal(HorizontalOffset - ViewportWidth);

    /// <inheritdoc/>
    public void PageRight() => SetHorizontalOffsetInternal(HorizontalOffset + ViewportWidth);

    /// <inheritdoc/>
    public void MouseWheelUp()
    {
        if (CanVerticallyScroll && IsMouseWheelScrollingByLines)
        {
            SetVerticalOffsetInternal(VerticalOffset - MouseWheelScrollAmount);
        }
        else
        {
            PageUp();
        }
    }

    /// <inheritdoc/>
    public void MouseWheelDown()
    {
        if (CanVerticallyScroll && IsMouseWheelScrollingByLines)
        {
            SetVerticalOffsetInternal(VerticalOffset + MouseWheelScrollAmount);
        }
        else
        {
            PageDown();
        }
    }

    /// <inheritdoc/>
    public void MouseWheelLeft()
    {
        if (CanHorizontallyScroll && IsMouseWheelScrollingByLines)
        {
            SetHorizontalOffsetInternal(HorizontalOffset - MouseWheelScrollAmount);
        }
        else
        {
            PageLeft();
        }
    }

    /// <inheritdoc/>
    public void MouseWheelRight()
    {
        if (CanHorizontallyScroll && IsMouseWheelScrollingByLines)
        {
            SetHorizontalOffsetInternal(HorizontalOffset + MouseWheelScrollAmount);
        }
        else
        {
            PageRight();
        }
    }

    /// <inheritdoc/>
    public void SetHorizontalOffset(double offset)
    {
        if (LayoutTransformMath.AreClose(_horizontalOffset, offset))
        {
            return;
        }

        if (double.IsNaN(offset))
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        if (_documentLayoutsPending == 0)
        {
            SetHorizontalOffsetInternal(offset);
        }
        else
        {
            QueueUpdateDocumentLayout(new(offset, ViewMode.SetHorizontalOffset));
        }
    }

    /// <inheritdoc/>
    public void SetVerticalOffset(double offset)
    {
        if (LayoutTransformMath.AreClose(_verticalOffset, offset))
        {
            return;
        }

        if (double.IsNaN(offset))
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        if (_documentLayoutsPending == 0)
        {
            SetVerticalOffsetInternal(offset);
        }
        else
        {
            QueueUpdateDocumentLayout(new(offset, ViewMode.SetVerticalOffset));
        }
    }

    /// <inheritdoc/>
    public Rect MakeVisible(Visual visual, Rect rectangle)
    {
        if (Content is { } content && visual is not null)
        {
            var position = content.GetObjectPosition(visual);
            MakeContentPositionVisible(new(visual, position, rectangle));
        }

        return rectangle;
    }

    /// <inheritdoc/>
    public void MakePageVisible(int pageNumber)
    {
        if (pageNumber < 0)
        {
            SetVerticalOffsetInternal(0.0);
            SetHorizontalOffsetInternal(0.0);
        }
        else if (pageNumber >= _pageCache.PageCount || _rowCache.RowCount == 0)
        {
            if (_pageCache.IsPaginationCompleted && _rowCache.HasValidLayout)
            {
                SetVerticalOffsetInternal(ExtentHeight);
                SetHorizontalOffsetInternal(ExtentWidth);
            }
            else
            {
                // The page is not known yet: the grid goes there when the layout is complete.
                _pageJumpAfterLayout = true;
                _pageJumpAfterLayoutPageNumber = pageNumber;
            }
        }
        else
        {
            var scrolledRow = _rowCache.GetRowForPageNumber(pageNumber);
            SetVerticalOffsetInternal(scrolledRow.VerticalOffset);
            SetHorizontalOffsetInternal(GetHorizontalOffsetForPage(scrolledRow, pageNumber));
        }
    }

    /// <inheritdoc/>
    public void ScrollToNextRow()
    {
        var nextRow = _firstVisibleRow + 1;
        if (nextRow < _rowCache.RowCount)
        {
            SetVerticalOffsetInternal(_rowCache.GetRow(nextRow).VerticalOffset);
        }
    }

    /// <inheritdoc/>
    public void ScrollToPreviousRow()
    {
        var previousRow = _firstVisibleRow - 1;
        if (previousRow >= 0 && previousRow < _rowCache.RowCount)
        {
            SetVerticalOffsetInternal(_rowCache.GetRow(previousRow).VerticalOffset);
        }
    }

    /// <inheritdoc/>
    public void ScrollToHome() => SetVerticalOffsetInternal(0);

    /// <inheritdoc/>
    public void ScrollToEnd() => SetVerticalOffsetInternal(ExtentHeight);

    /// <summary>Sets the horizontal offset, which clips to the extent when it is read.</summary>
    /// <param name="offset">The offset.</param>
    private void SetHorizontalOffsetInternal(double offset)
    {
        if (LayoutTransformMath.AreClose(_horizontalOffset, offset))
        {
            return;
        }

        if (double.IsNaN(offset))
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        _horizontalOffset = offset;
        InvalidateMeasure();
        InvalidateDocumentScrollInfo();
        UpdateTextView();
    }

    /// <summary>Sets the vertical offset, which clips to the extent when it is read.</summary>
    /// <param name="offset">The offset.</param>
    private void SetVerticalOffsetInternal(double offset)
    {
        if (LayoutTransformMath.AreClose(_verticalOffset, offset))
        {
            return;
        }

        if (double.IsNaN(offset))
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        _verticalOffset = offset;
        InvalidateMeasure();
        InvalidateDocumentScrollInfo();
        UpdateTextView();
    }

    /// <summary>Gets the horizontal offset that shows a page at the left edge.</summary>
    /// <param name="row">The row of the page.</param>
    /// <param name="pageNumber">The page.</param>
    /// <returns>The offset.</returns>
    private double GetHorizontalOffsetForPage(RowInfo row, int pageNumber)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, row.FirstPage);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageNumber, row.FirstPage + row.PageCount);

        // A row of pages of other sizes is centered.
        var horizontalOffset = _pageCache.DynamicPageSizes ? Math.Max(0.0, (ExtentWidth - row.RowSize.Width) / Half) : 0.0;
        for (var i = row.FirstPage; i < pageNumber; i++)
        {
            horizontalOffset += (_pageCache.GetPageSize(i).Width * Scale) + HorizontalPageSpacing;
        }

        return horizontalOffset;
    }
}
