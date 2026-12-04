// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/GridViewHeaderRowPresenter.cs.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Drags the headers of <see cref="GridViewHeaderRowPresenter"/> to reorder the columns.</summary>
public partial class GridViewHeaderRowPresenter
{
    /// <summary>Stores the distance in device independent pixels that the pointer must move before a header is dragged.</summary>
    private const double ThresholdX = 4.0;

    /// <summary>Stores how many header heights the pointer may leave the row vertically before the drop is canceled.</summary>
    private const double VerticalDropSlack = 2.0;

    /// <summary>Stores the tolerance of the comparison of positions.</summary>
    private const double PositionTolerance = 0.00001;

    /// <summary>Stores the middle of a span.</summary>
    private const double Middle = 0.5;

    /// <summary>Stores the rectangles that the headers were arranged in, followed by the one of the padding header.</summary>
    private readonly List<Rect> _headersPositionList = [];

    /// <summary>Stores the header that follows the pointer while a header is dragged.</summary>
    private GridViewColumnHeader? _floatingHeader;

    /// <summary>Stores the separator that marks where the dragged header will drop.</summary>
    private Separator? _indicator;

    /// <summary>Stores the header that is pressed or dragged.</summary>
    private GridViewColumnHeader? _draggingSrcHeader;

    /// <summary>Stores where the pointer was pressed, or where the drag began, in the coordinates of the presenter.</summary>
    private Point _startPos;

    /// <summary>Stores where the pointer was pressed in the coordinates of the header.</summary>
    private Point _relativeStartPos;

    /// <summary>Stores where the pointer is, in the coordinates of the presenter.</summary>
    private Point _currentPos;

    /// <summary>Stores the index of the position where the dragged header was.</summary>
    private int _startColumnIndex;

    /// <summary>Stores the index of the position where the dragged header will drop.</summary>
    private int _desColumnIndex;

    /// <summary>Stores whether a header is being dragged.</summary>
    private bool _isHeaderDragging;

    /// <summary>Stores whether a header was pressed and may start a drag.</summary>
    private bool _prepareDragging;

    /// <summary>Gets the rectangles that the headers were arranged in, followed by the one of the padding header.</summary>
    private List<Rect> HeadersPositionList => _headersPositionList;

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (FindHeader(e.OriginalSource ?? e.Source) is { } header && AllowsColumnReorder)
        {
            PrepareHeaderDrag(header, e.GetPosition(this), e.GetPosition(header), false);
            MakeParentItemsControlGotFocus();
        }

        e.Handled = true;
        base.OnMouseLeftButtonDown(e);
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        _prepareDragging = false;
        if (_isHeaderDragging)
        {
            FinishHeaderDrag(false);
        }

        e.Handled = true;
        base.OnMouseLeftButtonUp(e);
    }

    /// <inheritdoc/>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e.LeftButton == MouseButtonState.Pressed && _prepareDragging)
        {
            _currentPos = e.GetPosition(this);
            _desColumnIndex = FindIndexByPosition(_currentPos, true);
            if (!_isHeaderDragging)
            {
                if (Math.Abs(_currentPos.X - _startPos.X) > ThresholdX + PositionTolerance)
                {
                    StartHeaderDrag();
                    InvalidateMeasure();
                }
            }
            else
            {
                var visibility = IsMousePositionValid(_floatingHeader!, _currentPos, VerticalDropSlack) ? Visibility.Visible : Visibility.Hidden;
                _indicator!.Visibility = visibility;
                _floatingHeader!.Visibility = visibility;
                InvalidateArrange();
            }
        }

        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (e.LeftButton == MouseButtonState.Pressed && _isHeaderDragging)
        {
            FinishHeaderDrag(true);
        }

        _prepareDragging = false;
    }

    /// <summary>Determines whether the pointer is close enough to the row for a drop.</summary>
    /// <param name="floatingHeader">The floating header, whose height measures the distance.</param>
    /// <param name="currentPos">The position of the pointer.</param>
    /// <param name="arrange">How many header heights the pointer may be outside the row.</param>
    /// <returns>True when a drop would move the column.</returns>
    private static bool IsMousePositionValid(FrameworkElement floatingHeader, Point currentPos, double arrange) =>
        -floatingHeader.Height * arrange <= currentPos.Y + PositionTolerance && currentPos.Y <= (floatingHeader.Height * (arrange + 1)) + PositionTolerance;

    /// <summary>Finds the header that an event came from.</summary>
    /// <param name="source">The source of the event.</param>
    /// <returns>The header whose parent is this presenter, or null.</returns>
    private GridViewColumnHeader? FindHeader(object? source)
    {
        for (var current = source as DependencyObject; current is not null; current = Media.VisualTreeHelper.GetParent(current))
        {
            if (current is GridViewColumnHeader header)
            {
                return ReferenceEquals(header.Parent, this) ? header : null;
            }
        }

        return null;
    }

    /// <summary>Measures the indicator and the floating header while a header is dragged.</summary>
    /// <param name="constraint">The size available to the presenter.</param>
    private void MeasureDragVisuals(Size constraint)
    {
        if (!_isHeaderDragging)
        {
            return;
        }

        _indicator!.Measure(constraint);
        _floatingHeader!.Measure(constraint);
    }

    /// <summary>Arranges the indicator and the floating header while a header is dragged.</summary>
    /// <param name="arrangeSize">The size of the presenter.</param>
    private void ArrangeDragVisuals(Size arrangeSize)
    {
        if (!_isHeaderDragging)
        {
            return;
        }

        Point floatingOrigin = new(_currentPos.X - _relativeStartPos.X, 0);
        Rect floatingRect = new(floatingOrigin, HeadersPositionList[_startColumnIndex].Size);
        _floatingHeader!.Arrange(floatingRect);
        Size indicatorSize = new(_indicator!.DesiredSize.Width, arrangeSize.Height);
        Rect indicatorRect = new(FindPositionByIndex(_desColumnIndex), indicatorSize);
        _indicator.Arrange(indicatorRect);
    }

    /// <summary>Cancels a drag of a header when the escape key is pressed, and prepares for the drag to continue.</summary>
    /// <param name="sender">The items control.</param>
    /// <param name="e">The key event.</param>
    private void OnColumnHeadersPresenterKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || !_isHeaderDragging)
        {
            return;
        }

        var srcHeader = _draggingSrcHeader!;
        FinishHeaderDrag(true);
        PrepareHeaderDrag(srcHeader, _currentPos, _relativeStartPos, true);
        InvalidateArrange();
    }

    /// <summary>Finds where the pointer is among the headers.</summary>
    /// <param name="startPos">The position of the pointer.</param>
    /// <param name="findNearestColumn">True to find the nearest border between headers, false to find the header the pointer is over.</param>
    /// <returns>The index of the header, or of the header after the border.</returns>
    private int FindIndexByPosition(Point startPos, bool findNearestColumn)
    {
        if (startPos.X < 0.0)
        {
            return 0;
        }

        var index = -1;
        for (var i = 0; i < HeadersPositionList.Count; i++)
        {
            index++;
            var rect = HeadersPositionList[i];
            var startX = rect.X;
            var endX = startX + rect.Width;
            if (startPos.X < startX - PositionTolerance || startPos.X > endX + PositionTolerance)
            {
                continue;
            }

            if (findNearestColumn && startPos.X >= ((startX + endX) * Middle) - PositionTolerance && i != HeadersPositionList.Count - 1)
            {
                index++;
            }

            break;
        }

        return index;
    }

    /// <summary>Gets the left edge of a header.</summary>
    /// <param name="index">The index of the header.</param>
    /// <returns>The position.</returns>
    private Point FindPositionByIndex(int index) => new(HeadersPositionList[index].X, 0);

    /// <summary>Remembers a header that was pressed, which starts a drag when the pointer moves.</summary>
    /// <param name="header">The header.</param>
    /// <param name="pos">The position of the pointer in the coordinates of the presenter.</param>
    /// <param name="relativePos">The position of the pointer in the coordinates of the header.</param>
    /// <param name="cancelInvoke">True when the drag was canceled with the escape key.</param>
    private void PrepareHeaderDrag(GridViewColumnHeader header, Point pos, Point relativePos, bool cancelInvoke)
    {
        if (header.Role != GridViewColumnHeaderRole.Normal)
        {
            return;
        }

        _prepareDragging = true;
        _isHeaderDragging = false;
        _draggingSrcHeader = header;
        _startPos = pos;
        _relativeStartPos = relativePos;
        if (cancelInvoke)
        {
            return;
        }

        _startColumnIndex = FindIndexByPosition(_startPos, false);
    }

    /// <summary>Starts the drag of the pressed header: blocks the columns and shows a floating copy.</summary>
    private void StartHeaderDrag()
    {
        _startPos = _currentPos;
        _isHeaderDragging = true;
        _draggingSrcHeader!.SuppressClickEvent = true;
        Columns?.BlockWrite();
        InternalChildren.RemoveInternal(_floatingHeader!);
        AddFloatingHeader(_draggingSrcHeader);
        UpdateFloatingHeader(_draggingSrcHeader);
    }

    /// <summary>Ends the drag of a header and, unless it was canceled, moves the column.</summary>
    /// <param name="isCancel">True when the drag was canceled.</param>
    private void FinishHeaderDrag(bool isCancel)
    {
        _prepareDragging = false;
        _isHeaderDragging = false;
        if (isCancel)
        {
            _draggingSrcHeader!.SuppressClickEvent = false;
        }
        else
        {
            _draggingSrcHeader!.EndClickSuppressionAtRelease();
        }

        _floatingHeader!.Visibility = Visibility.Hidden;
        _floatingHeader.ResetFloatingHeaderCanvasBackground();
        _indicator!.Visibility = Visibility.Hidden;
        Columns?.UnblockWrite();
        if (isCancel || Columns is not { } columns || !IsMousePositionValid(_floatingHeader, _currentPos, VerticalDropSlack))
        {
            return;
        }

        var newColumnIndex = _startColumnIndex >= _desColumnIndex ? _desColumnIndex : _desColumnIndex - 1;
        columns.Move(_startColumnIndex, newColumnIndex);
    }
}
