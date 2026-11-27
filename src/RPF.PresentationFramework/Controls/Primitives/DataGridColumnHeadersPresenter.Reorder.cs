// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/DataGridColumnHeadersPresenter.cs.

using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls.Primitives;

/// <summary>Drags the column headers of <see cref="DataGridColumnHeadersPresenter"/> to reorder the columns.</summary>
public partial class DataGridColumnHeadersPresenter
{
    /// <summary>Stores how many header heights the pointer may leave the headers vertically before a drop does nothing.</summary>
    private const double DragFactor = 2.0;

    /// <summary>Stores the middle of a span.</summary>
    private const double Middle = 0.5;

    /// <summary>Stores the tolerance of the comparison of positions.</summary>
    private const double PositionTolerance = 0.00001;

    /// <summary>Stores whether a header was pressed and may start a drag.</summary>
    private bool _prepareColumnHeaderDragging;

    /// <summary>Stores whether a header is being dragged.</summary>
    private bool _isColumnHeaderDragging;

    /// <summary>Stores the header that is pressed or dragged.</summary>
    private DataGridColumnHeader? _draggingSrcColumnHeader;

    /// <summary>Stores where the pointer was pressed, then where the last drag change was raised, in the coordinates of the presenter.</summary>
    private Point _columnHeaderDragStartPosition;

    /// <summary>Stores where the pointer was pressed in the coordinates of the header.</summary>
    private Point _columnHeaderDragStartRelativePosition;

    /// <summary>Stores where the pointer is, in the coordinates of the presenter.</summary>
    private Point _columnHeaderDragCurrentPosition;

    /// <summary>Stores the control that marks where the dragged header drops.</summary>
    private Control? _columnHeaderDropLocationIndicator;

    /// <summary>Stores the control that follows the pointer.</summary>
    private Control? _columnHeaderDragIndicator;

    /// <summary>Gets a value indicating whether a column header is being dragged.</summary>
    internal bool IsColumnHeaderDragging => _isColumnHeaderDragging;

    /// <summary>Gets the control that follows the pointer while a header is dragged, or null.</summary>
    internal Control? ColumnHeaderDragIndicator => _columnHeaderDragIndicator;

    /// <summary>Gets the control that marks where the dragged header drops, or null.</summary>
    internal Control? ColumnHeaderDropLocationIndicator => _columnHeaderDropLocationIndicator;

    /// <summary>Gets the grid that shows the headers, or null.</summary>
    internal DataGrid? ParentDataGrid
    {
        get
        {
            for (var parent = VisualTreeHelper.GetParent(this); parent is not null; parent = VisualTreeHelper.GetParent(parent))
            {
                if (parent is DataGrid grid)
                {
                    return grid;
                }
            }

            return null;
        }
    }

    /// <summary>Remembers the header that was pressed so that a drag can start, when the grid lets the user reorder the column.</summary>
    /// <param name="e">The press.</param>
    internal void OnHeaderMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (ParentDataGrid is not { } grid)
        {
            return;
        }

        RemoveDragIndicators();
        if (FindHit(e.GetPosition(this), false).Header is { Column: { } column } header)
        {
            _ = grid.CanUserReorderColumns && column.CanUserReorder && PrepareColumnHeaderDrag(header, e.GetPosition(this), e.GetPosition(header));
            return;
        }

        _isColumnHeaderDragging = false;
        _prepareColumnHeaderDragging = false;
        _draggingSrcColumnHeader = null;
        InvalidateArrange();
    }

    /// <summary>Starts or continues the drag of a header while the button is down.</summary>
    /// <param name="e">The move.</param>
    internal void OnHeaderMouseMove(MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || !_prepareColumnHeaderDragging)
        {
            return;
        }

        _columnHeaderDragCurrentPosition = e.GetPosition(this);
        if (!_isColumnHeaderDragging)
        {
            _ = Math.Abs(_columnHeaderDragCurrentPosition.X - _columnHeaderDragStartPosition.X) > SystemParameters.MinimumHorizontalDragDistance + PositionTolerance
                && StartColumnHeaderDrag();
            return;
        }

        var visibility = IsMousePositionValidForColumnDrag(DragFactor, out _) ? Visibility.Visible : Visibility.Collapsed;
        _columnHeaderDragIndicator?.Visibility = visibility;
        _columnHeaderDropLocationIndicator?.Visibility = visibility;
        InvalidateArrange();
        var delta = new DragDeltaEventArgs(
            _columnHeaderDragCurrentPosition.X - _columnHeaderDragStartPosition.X,
            _columnHeaderDragCurrentPosition.Y - _columnHeaderDragStartPosition.Y);
        _columnHeaderDragStartPosition = _columnHeaderDragCurrentPosition;
        ParentDataGrid?.NotifyColumnHeaderDragDelta(delta);
    }

    /// <summary>Ends the drag when the button is released.</summary>
    /// <param name="e">The release.</param>
    internal void OnHeaderMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (!_isColumnHeaderDragging)
        {
            ClearColumnHeaderDragInfo();
            return;
        }

        _columnHeaderDragCurrentPosition = e.GetPosition(this);
        _ = FinishColumnHeaderDrag(false);
    }

    /// <summary>Cancels the drag when the header loses the mouse capture while the button is down.</summary>
    internal void OnHeaderLostMouseCapture()
    {
        _ = _isColumnHeaderDragging && Mouse.LeftButton == MouseButtonState.Pressed && FinishColumnHeaderDrag(true);
    }

    /// <summary>Cancels the drag of a header, as the Escape key does; an RPF addition to WPF.</summary>
    /// <returns>True when a drag was canceled.</returns>
    internal bool CancelColumnHeaderDrag()
    {
        if (!_isColumnHeaderDragging)
        {
            return false;
        }

        var header = _draggingSrcColumnHeader;
        _ = FinishColumnHeaderDrag(true);
        header?.ReleaseDragCapture();
        return true;
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size constraint)
    {
        var desired = base.MeasureOverride(constraint);
        if (!_isColumnHeaderDragging)
        {
            return desired;
        }

        var (width, height) = desired;
        if (_columnHeaderDragIndicator is { } drag)
        {
            drag.Measure(new(double.PositiveInfinity, constraint.Height));
            width = Math.Max(width, drag.DesiredSize.Width);
            height = Math.Max(height, drag.DesiredSize.Height);
        }

        if (_columnHeaderDropLocationIndicator is { } drop)
        {
            drop.Measure(constraint);
            width = Math.Max(width, drop.DesiredSize.Width);
            height = Math.Max(height, drop.DesiredSize.Height);
        }

        return new(Math.Min(constraint.Width, width), height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        var size = base.ArrangeOverride(arrangeBounds);
        if (!_isColumnHeaderDragging)
        {
            return size;
        }

        _columnHeaderDragIndicator?.Arrange(new(
            new Point(_columnHeaderDragCurrentPosition.X - _columnHeaderDragStartRelativePosition.X, 0),
            new Size(_columnHeaderDragIndicator.Width, _columnHeaderDragIndicator.Height)));
        if (_columnHeaderDropLocationIndicator is not { } drop)
        {
            return size;
        }

        var width = drop.Width;
        drop.Arrange(new(new Point(FindHit(_columnHeaderDragCurrentPosition, true).X - (width * Middle), 0), new Size(width, drop.Height)));
        return size;
    }

    /// <summary>Removes the indicators of a drag that did not finish.</summary>
    private void RemoveDragIndicators()
    {
        if (_columnHeaderDragIndicator is { } drag)
        {
            RemoveVisualChild(drag);
            _columnHeaderDragIndicator = null;
        }

        if (_columnHeaderDropLocationIndicator is not { } drop)
        {
            return;
        }

        RemoveVisualChild(drop);
        _columnHeaderDropLocationIndicator = null;
    }

    /// <summary>Forgets the pressed header and removes the indicators.</summary>
    private void ClearColumnHeaderDragInfo()
    {
        _isColumnHeaderDragging = false;
        _prepareColumnHeaderDragging = false;
        _draggingSrcColumnHeader = null;
        RemoveDragIndicators();
    }

    /// <summary>Remembers a header that was pressed, which starts a drag when the pointer moves.</summary>
    /// <param name="header">The header.</param>
    /// <param name="position">The position of the pointer in the coordinates of the presenter.</param>
    /// <param name="relativePosition">The position of the pointer in the coordinates of the header.</param>
    /// <returns>True.</returns>
    private bool PrepareColumnHeaderDrag(DataGridColumnHeader header, Point position, Point relativePosition)
    {
        _prepareColumnHeaderDragging = true;
        _isColumnHeaderDragging = false;
        _draggingSrcColumnHeader = header;
        _columnHeaderDragStartPosition = position;
        _columnHeaderDragStartRelativePosition = relativePosition;
        return true;
    }

    /// <summary>Determines whether a column may be dropped at a display index: a frozen column only among the frozen columns and another column not among them.</summary>
    /// <param name="source">The dragged header.</param>
    /// <param name="displayIndex">The display index of the drop position.</param>
    /// <returns>True when the drop is allowed.</returns>
    private bool IsDropAllowedAt(DataGridColumnHeader source, int displayIndex)
    {
        var frozenCount = ParentDataGrid?.FrozenColumnCount ?? 0;
        var isDraggingColumnFrozen = source.Column?.IsFrozen ?? false;
        return isDraggingColumnFrozen == (displayIndex < frozenCount);
    }

    /// <summary>Determines whether the pointer is close enough to the headers for a drop.</summary>
    /// <param name="source">The dragged header.</param>
    /// <param name="dragFactor">How many header heights the pointer may be above or below the headers.</param>
    /// <returns>True when the pointer is within the range.</returns>
    private bool IsPointerWithinDragRange(DataGridColumnHeader source, double dragFactor)
    {
        var height = _columnHeaderDragIndicator is null ? source.RenderSize.Height : Math.Max(source.RenderSize.Height, _columnHeaderDragIndicator.Height);
        return -height * dragFactor <= _columnHeaderDragCurrentPosition.Y + PositionTolerance
            && _columnHeaderDragCurrentPosition.Y <= (height * (dragFactor + 1)) + PositionTolerance;
    }

    /// <summary>Determines whether a drop at the position of the pointer would move the column.</summary>
    /// <param name="dragFactor">How many header heights the pointer may be above or below the headers.</param>
    /// <param name="nearestDisplayIndex">The display index that the column would get.</param>
    /// <returns>True when the pointer is at a valid position.</returns>
    private bool IsMousePositionValidForColumnDrag(double dragFactor, out int nearestDisplayIndex)
    {
        nearestDisplayIndex = FindHit(_columnHeaderDragCurrentPosition, true).DisplayIndex;
        return _draggingSrcColumnHeader is { } source && IsDropAllowedAt(source, nearestDisplayIndex) && IsPointerWithinDragRange(source, dragFactor);
    }

    /// <summary>Starts the drag of the pressed header: raises the events and shows the indicators unless the drag is canceled.</summary>
    /// <returns>True.</returns>
    private bool StartColumnHeaderDrag()
    {
        if (ParentDataGrid is not { } grid || _draggingSrcColumnHeader is not { Column: { } column } source)
        {
            return true;
        }

        _columnHeaderDragStartPosition = _columnHeaderDragCurrentPosition;
        grid.NotifyColumnHeaderDragStarted(new(_columnHeaderDragStartPosition.X, _columnHeaderDragStartPosition.Y));
        var reordering = new DataGridColumnReorderingEventArgs(column)
        {
            DragIndicator = new DataGridColumnFloatingHeader { ReferenceHeader = source },
            DropLocationIndicator = new DataGridColumnDropSeparator { ReferenceHeader = source },
        };
        grid.NotifyColumnReordering(reordering);
        if (reordering.Cancel)
        {
            return FinishColumnHeaderDrag(true);
        }

        _columnHeaderDragIndicator = reordering.DragIndicator;
        _columnHeaderDropLocationIndicator = reordering.DropLocationIndicator;
        _isColumnHeaderDragging = true;
        AttachIndicator(_columnHeaderDragIndicator, column.DragIndicatorStyle ?? grid.DragIndicatorStyle);
        AttachIndicator(_columnHeaderDropLocationIndicator, grid.DropLocationIndicatorStyle);
        source.SuppressClickEvent = true;
        InvalidateMeasure();
        return true;
    }

    /// <summary>Gives an indicator its style and makes it a visual child.</summary>
    /// <param name="indicator">The indicator, or null.</param>
    /// <param name="style">The style.</param>
    private void AttachIndicator(Control? indicator, Style? style)
    {
        if (indicator is null)
        {
            return;
        }

        indicator.Style = style;
        indicator.CoerceValue(WidthProperty);
        indicator.CoerceValue(HeightProperty);
        AddVisualChild(indicator);
    }

    /// <summary>Ends the drag of a header and, unless it was canceled, moves the column.</summary>
    /// <param name="isCancel">True when the drag was canceled.</param>
    /// <returns>True.</returns>
    private bool FinishColumnHeaderDrag(bool isCancel)
    {
        if (ParentDataGrid is not { } grid || _draggingSrcColumnHeader is not { } source)
        {
            ClearColumnHeaderDragInfo();
            return true;
        }

        _prepareColumnHeaderDragging = false;
        _isColumnHeaderDragging = false;
        source.SuppressClickEvent = false;
        HideIndicators();
        grid.NotifyColumnHeaderDragCompleted(new(
            _columnHeaderDragCurrentPosition.X - _columnHeaderDragStartPosition.X,
            _columnHeaderDragCurrentPosition.Y - _columnHeaderDragStartPosition.Y,
            isCancel));
        source.InvalidateArrange();
        if (!isCancel)
        {
            MoveDraggedColumn(grid, source);
        }

        _draggingSrcColumnHeader = null;
        _columnHeaderDragIndicator = null;
        _columnHeaderDropLocationIndicator = null;
        return true;
    }

    /// <summary>Gives the dragged column the display index of the drop position, when the pointer is at a valid position.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="source">The dragged header.</param>
    private void MoveDraggedColumn(DataGrid grid, DataGridColumnHeader source)
    {
        var valid = IsMousePositionValidForColumnDrag(DragFactor, out var newDisplayIndex);
        if (source.Column is not { } column || !valid || newDisplayIndex == column.DisplayIndex)
        {
            return;
        }

        column.DisplayIndex = newDisplayIndex;
        grid.NotifyColumnReordered(new(column));
    }

    /// <summary>Hides and detaches the indicators of a drag.</summary>
    private void HideIndicators()
    {
        if (_columnHeaderDragIndicator is { } drag)
        {
            drag.Visibility = Visibility.Collapsed;
            (drag as DataGridColumnFloatingHeader)?.ClearHeader();
            RemoveVisualChild(drag);
        }

        if (_columnHeaderDropLocationIndicator is not { } drop)
        {
            return;
        }

        drop.Visibility = Visibility.Collapsed;
        (drop as DataGridColumnDropSeparator)?.ReferenceHeader = null;
        RemoveVisualChild(drop);
    }

    /// <summary>Finds the display index, the left edge and the header at a position among the realized headers.</summary>
    /// <param name="position">The position in the coordinates of the presenter.</param>
    /// <param name="findNearestColumn">True to find the nearest border between headers, false to find the header at the position.</param>
    /// <returns>The display index of the header at the position or of the header after the nearest border, the left edge of that header or border, and the header when it was asked for.</returns>
    private (int DisplayIndex, double X, DataGridColumnHeader? Header) FindHit(Point position, bool findNearestColumn)
    {
        if (position.X < 0)
        {
            return (findNearestColumn ? 0 : -1, 0, null);
        }

        var hit = (DisplayIndex: -1, X: 0.0, Header: (DataGridColumnHeader?)null);
        var endX = 0.0;
        for (var index = 0; index < Items.Count; index++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(index) is not DataGridColumnHeader current)
            {
                continue;
            }

            var startX = current.TranslatePoint(default, this).X;
            endX = startX + current.RenderSize.Width;
            hit = (current.Column?.DisplayIndex ?? (hit.DisplayIndex + 1), startX, null);
            if (position.X <= startX + PositionTolerance)
            {
                return hit;
            }

            if (position.X <= endX + PositionTolerance)
            {
                return ResolveInsideHeader(position.X, findNearestColumn, current, hit, endX);
            }
        }

        return (LastDisplayIndex(), endX, null);
    }

    /// <summary>Resolves a position that is inside a header.</summary>
    /// <param name="x">The position.</param>
    /// <param name="findNearestColumn">True to find the nearest border between headers, false to find the header.</param>
    /// <param name="current">The header.</param>
    /// <param name="hit">The display index and the left edge of the header.</param>
    /// <param name="endX">The right edge of the header.</param>
    /// <returns>The hit.</returns>
    private (int DisplayIndex, double X, DataGridColumnHeader? Header) ResolveInsideHeader(
        double x,
        bool findNearestColumn,
        DataGridColumnHeader current,
        (int DisplayIndex, double X, DataGridColumnHeader? Header) hit,
        double endX)
    {
        if (!findNearestColumn)
        {
            return (hit.DisplayIndex, hit.X, current);
        }

        var behindMiddle = x >= ((hit.X + endX) * Middle) - PositionTolerance;
        var displayIndex = AdjustForDraggedColumn(behindMiddle ? hit.DisplayIndex + 1 : hit.DisplayIndex);
        return (displayIndex, behindMiddle ? endX : hit.X, null);
    }

    /// <summary>Gets the display index of the last column.</summary>
    /// <returns>The display index.</returns>
    private int LastDisplayIndex() => (ParentDataGrid?.Columns.Count ?? 0) - 1;

    /// <summary>Lowers a display index by one when the dragged column is in front of it, because the column leaves its place.</summary>
    /// <param name="displayIndex">The display index of the drop position.</param>
    /// <returns>The display index that the dragged column gets.</returns>
    private int AdjustForDraggedColumn(int displayIndex) =>
        _draggingSrcColumnHeader?.Column is { } dragged && dragged.DisplayIndex < displayIndex ? displayIndex - 1 : displayIndex;
}
