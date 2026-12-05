// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGridCellsPanel.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Arranges the <see cref="DataGridCell"/> children of a row horizontally, one column after another.</summary>
/// <remarks>
/// Cells are sized from <see cref="DataGridColumn.ActualWidth"/>. The frozen columns stay at the start of the visible part of the panel while the other cells follow the horizontal scroll
/// offset of the grid, and the first cell that is partly behind the frozen columns is clipped. With <see cref="DataGrid.EnableColumnVirtualization"/> the panel realizes only the cells of
/// the frozen columns and of the columns that are in view, the cell that is edited and the current cell.
/// </remarks>
public partial class DataGridCellsPanel : VirtualizingPanel
{
    /// <summary>The distance below which two positions on the horizontal axis are the same position.</summary>
    private const double Tolerance = 0.000001;

    /// <summary>The geometry that clips the cell that is partly behind the frozen columns.</summary>
    private RectangleGeometry? _childClip;

    /// <summary>The cell or header that is partly behind the frozen columns, which <see cref="_childClip"/> clips.</summary>
    private UIElement? _clippedChild;

    /// <summary>The presenter whose items panel this is.</summary>
    private ItemsControl? _presenter;

    /// <summary>Gets the grid that hosts the panel, or null when the panel is not hosted by one.</summary>
    internal DataGrid? ParentDataGrid => GeneratedItemsOwner switch
    {
        DataGridCellsPresenter cells => cells.DataGridOwner,
        DataGridColumnHeadersPresenter headers => headers.DataGridOwner,
        _ => FindDataGrid(),
    };

    /// <inheritdoc/>
    internal override bool GeneratesContainersOnDemand => ParentDataGrid is { EnableColumnVirtualization: true };

    /// <summary>Coerces the clip of a cell or header so that the part behind the frozen columns is clipped as well.</summary>
    /// <param name="d">The cell or header.</param>
    /// <param name="baseValue">The clip that was set.</param>
    /// <returns>The clip to use.</returns>
    internal static object? CoerceFrozenClip(DependencyObject d, object? baseValue)
    {
        if (d is not UIElement child || VisualTreeHelper.GetParent(child) is not DataGridCellsPanel panel || panel.GetFrozenClipForChild(child) is not { } frozen)
        {
            return baseValue;
        }

        return baseValue is Geometry geometry ? new CombinedGeometry(GeometryCombineMode.Intersect, geometry, frozen) : frozen;
    }

    /// <summary>Gets the clip of a cell or header that is partly behind the frozen columns.</summary>
    /// <param name="child">The cell or header.</param>
    /// <returns>The clip, or null when the child is not clipped for the frozen columns.</returns>
    internal Geometry? GetFrozenClipForChild(UIElement child) => ReferenceEquals(child, _clippedChild) ? _childClip : null;

    /// <summary>Brings the cell at an index into view, which makes sure it is realized.</summary>
    /// <param name="index">The position of the column among the visible columns.</param>
    internal void RealizeColumn(int index)
    {
        if (!TryGetRange(out _) || index < 0)
        {
            return;
        }

        InvalidateMeasure();
        UpdateLayout();
    }

    /// <inheritdoc/>
    protected internal override void BringIndexIntoView(int index)
    {
        if (index < 0 || index >= GetColumnCount())
        {
            return;
        }

        if (ParentDataGrid is { } grid && index < grid.VisibleColumns.Count)
        {
            grid.BringColumnIntoView(grid.VisibleColumns[index]);
            return;
        }

        (InternalChildren[index] as FrameworkElement)?.BringIntoView();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        RegisterWithPresenter();
        if (ParentDataGrid is { } grid && TryGetRange(out var containers))
        {
            return MeasureOnDemand(grid, containers, availableSize);
        }

        double width = 0;
        double height = 0;
        var children = InternalChildren;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            var column = GetColumn(child);
            MeasureCell(child, column, availableSize.Height);
            width += GetWidth(child, column);
            height = Math.Max(height, child.DesiredSize.Height);
        }

        return new(width, height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var grid = ParentDataGrid;
        var flow = new ArrangeFlow(grid, finalSize.Height);
        if (grid is not null && TryGetRange(out var containers))
        {
            ArrangeOnDemand(grid, containers, ref flow);
        }
        else
        {
            ArrangeRealized(ref flow);
        }

        FinishArrange(grid, finalSize, ref flow);
        return finalSize;
    }

    /// <inheritdoc/>
    protected override void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost)
    {
        base.OnIsItemsHostChanged(oldIsItemsHost, newIsItemsHost);
        var owner = newIsItemsHost ? ItemsControl.GetItemsOwner(this) : _presenter;
        _presenter = newIsItemsHost ? owner : null;
        SetPresenterHost(owner, newIsItemsHost);
    }

    /// <inheritdoc/>
    protected override void OnItemsChanged(object sender, ItemsChangedEventArgs args)
    {
        base.OnItemsChanged(sender, args);
        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override void OnClearChildren()
    {
        base.OnClearChildren();
        InvalidateMeasure();
    }

    /// <summary>Gets the column of a cell or of a column header.</summary>
    /// <param name="child">The child of the panel.</param>
    /// <returns>The column, or null.</returns>
    private static DataGridColumn? GetColumn(UIElement child) => child switch
    {
        DataGridCell cell => cell.Column,
        DataGridColumnHeader header => header.Column,
        _ => null,
    };

    /// <summary>Measures a cell at the width of its column, or unbounded for an automatically sized column.</summary>
    /// <param name="child">The cell.</param>
    /// <param name="column">The column of the cell, or null.</param>
    /// <param name="height">The available height.</param>
    private static void MeasureCell(UIElement child, DataGridColumn? column, double height)
    {
        if (column is null)
        {
            child.Measure(new(double.PositiveInfinity, height));
            return;
        }

        var autoWidth = !column.Width.IsAbsolute && !column.Width.IsStar;
        child.Measure(new(autoWidth ? double.PositiveInfinity : column.ActualWidth, height));
        _ = autoWidth && ReportWidth(column, child);
    }

    /// <summary>Reports the desired width of a cell to its automatically sized column.</summary>
    /// <param name="column">The column.</param>
    /// <param name="child">The measured cell.</param>
    /// <returns>Always true.</returns>
    private static bool ReportWidth(DataGridColumn column, UIElement child)
    {
        column.ReportDesiredWidth(child.DesiredSize.Width);
        return true;
    }

    /// <summary>Gets the width a cell occupies.</summary>
    /// <param name="child">The cell.</param>
    /// <param name="column">The column of the cell, or null.</param>
    /// <returns>The actual column width, or the desired width of a cell without a column.</returns>
    private static double GetWidth(UIElement child, DataGridColumn? column) => column?.ActualWidth ?? child.DesiredSize.Width;

    /// <summary>Checks whether a column is one of the frozen columns.</summary>
    /// <param name="column">The column, or null for a child without one.</param>
    /// <param name="frozenColumnCount">The number of frozen columns of the grid.</param>
    /// <returns>Whether the column is frozen.</returns>
    private static bool IsFrozen(DataGridColumn? column, int frozenColumnCount) => column is { DisplayIndex: >= 0 } && column.DisplayIndex < frozenColumnCount;

    /// <summary>Tells the presenter whose items this panel hosts that it is its panel, which the presenter needs to lay the columns out again.</summary>
    private void RegisterWithPresenter()
    {
        if (GeneratedItemsOwner is DataGridCellsPresenter cells)
        {
            cells.InternalItemsHost = this;
        }
        else if (GeneratedItemsOwner is DataGridColumnHeadersPresenter headers)
        {
            headers.InternalItemsHost = this;
        }
    }

    /// <summary>Registers this panel with the presenter that owns it, or removes it from the presenter.</summary>
    /// <param name="owner">The presenter, or null.</param>
    /// <param name="attach">True to register the panel, false to remove it.</param>
    private void SetPresenterHost(ItemsControl? owner, bool attach)
    {
        var host = attach ? this : null;
        if (owner is DataGridCellsPresenter cells)
        {
            cells.InternalItemsHost = attach || ReferenceEquals(cells.InternalItemsHost, this) ? host : cells.InternalItemsHost;
        }
        else if (owner is DataGridColumnHeadersPresenter headers)
        {
            headers.InternalItemsHost = attach || ReferenceEquals(headers.InternalItemsHost, this) ? host : headers.InternalItemsHost;
        }
    }

    /// <summary>Gets the number of columns that the panel shows, which is the number of its items when it hosts them and the number of its children otherwise.</summary>
    /// <returns>The number of columns.</returns>
    private int GetColumnCount() => GeneratedItemsOwner is { } owner ? owner.Items.Count : InternalChildren.Count;

    /// <summary>Finds the data grid that hosts the panel.</summary>
    /// <returns>The data grid, or null when the panel is not hosted by one.</returns>
    private DataGrid? FindDataGrid()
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

    /// <summary>Arranges the children that are realized, which is every child unless the columns are virtualized.</summary>
    /// <param name="flow">The state of the arrange.</param>
    private void ArrangeRealized(ref ArrangeFlow flow)
    {
        var children = InternalChildren;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            ArrangeChild(child, GetColumn(child), ref flow);
        }
    }

    /// <summary>Arranges a cell or a header: the frozen ones at the start of the visible part, the others by the scroll offset, and clips the one that is behind the frozen columns.</summary>
    /// <param name="child">The cell or header.</param>
    /// <param name="column">The column of the child, or null.</param>
    /// <param name="flow">The state of the arrange.</param>
    private void ArrangeChild(UIElement child, DataGridColumn? column, ref ArrangeFlow flow)
    {
        var width = GetWidth(child, column);
        var x = flow.Place(width, IsFrozen(column, flow.FrozenColumnCount), out var chopped);
        if (chopped > 0)
        {
            ApplyClip(child, new(chopped, 0, Math.Max(0, width - chopped), flow.Height));
            flow.Clipped = child;
        }

        child.Arrange(new(x, 0, width, flow.Height));
    }

    /// <summary>Clips the child that is partly behind the frozen columns.</summary>
    /// <param name="child">The cell or header.</param>
    /// <param name="rect">The part of the child that is shown.</param>
    private void ApplyClip(UIElement child, Rect rect)
    {
        var previous = _clippedChild;
        if (ReferenceEquals(previous, child) && _childClip is { } current && current.Rect == rect)
        {
            return;
        }

        _childClip = new(rect);
        _clippedChild = child;
        if (previous is not null && !ReferenceEquals(previous, child))
        {
            previous.CoerceValue(ClipProperty);
        }

        child.CoerceValue(ClipProperty);
    }

    /// <summary>Publishes what the arrange found: the width of the frozen columns, the width of the headers and the child that is no longer clipped.</summary>
    /// <param name="grid">The grid, or null.</param>
    /// <param name="finalSize">The size the panel was arranged at.</param>
    /// <param name="flow">The state of the arrange.</param>
    private void FinishArrange(DataGrid? grid, Size finalSize, ref ArrangeFlow flow)
    {
        if (_clippedChild is { } previous && !ReferenceEquals(previous, flow.Clipped))
        {
            _clippedChild = null;
            previous.CoerceValue(ClipProperty);
        }

        if (grid is null)
        {
            return;
        }

        grid.SetNonFrozenColumnsViewportOffset(flow.FrozenWidth);
        if (GeneratedItemsOwner is DataGridColumnHeadersPresenter)
        {
            grid.CellsPanelActualWidth = finalSize.Width;
        }
    }

    /// <summary>Tracks where the next frozen and the next non-frozen column start while the columns of the panel are arranged, in the coordinates of the panel.</summary>
    private struct ArrangeFlow
    {
        /// <summary>The start of the viewport, which is the horizontal offset less the offset of the panel in the row.</summary>
        private readonly double _viewportStart;

        /// <summary>Where the next frozen column starts.</summary>
        private double _nextFrozen;

        /// <summary>Where the next column that is not frozen starts, as if no column were frozen.</summary>
        private double _nextNonFrozen;

        /// <summary>Initializes a new instance of the <see cref="ArrangeFlow"/> struct.</summary>
        /// <param name="grid">The grid, or null for a panel that is not in one.</param>
        /// <param name="height">The height of the children.</param>
        internal ArrangeFlow(DataGrid? grid, double height)
        {
            Height = height;
            var offset = grid?.HorizontalScrollOffset ?? 0.0;
            var cellsOffset = grid?.CellsPanelHorizontalOffset ?? 0.0;
            FrozenColumnCount = grid?.FrozenColumnCount ?? 0;
            _nextFrozen = offset;
            _nextNonFrozen = -cellsOffset;
            _viewportStart = offset - cellsOffset;
            FrozenWidth = 0;
            Clipped = null;
        }

        /// <summary>Gets the height of the children.</summary>
        internal readonly double Height { get; }

        /// <summary>Gets the number of frozen columns of the grid.</summary>
        internal readonly int FrozenColumnCount { get; }

        /// <summary>Gets the sum of the widths of the frozen columns that were placed.</summary>
        internal double FrozenWidth { get; private set; }

        /// <summary>Gets or sets the child that was clipped during this arrange.</summary>
        internal UIElement? Clipped { get; set; }

        /// <summary>Gets a value indicating whether the last column that was placed is in the viewport.</summary>
        internal bool InViewport { get; private set; }

        /// <summary>Places the next column.</summary>
        /// <param name="width">The width of the column.</param>
        /// <param name="frozen">Whether the column is frozen.</param>
        /// <param name="chopped">The width of the start of the column that is behind the frozen columns, which is clipped.</param>
        /// <returns>The position of the start of the column.</returns>
        internal double Place(double width, bool frozen, out double chopped)
        {
            chopped = 0;
            InViewport = true;
            if (frozen)
            {
                var start = _nextFrozen;
                _nextFrozen += width;
                FrozenWidth += width;
                return start;
            }

            if (_nextNonFrozen > _viewportStart + Tolerance)
            {
                return Advance(width);
            }

            if (_nextNonFrozen + width <= _viewportStart + Tolerance)
            {
                InViewport = false;
                return Advance(width);
            }

            var cut = _viewportStart - _nextNonFrozen;
            var position = _nextFrozen;
            if (cut > Tolerance)
            {
                chopped = cut;
                position -= cut;
            }

            _nextNonFrozen = _nextFrozen + width - Math.Max(0, cut);
            return position;
        }

        /// <summary>Moves past a column that is not realized.</summary>
        /// <param name="width">The estimated width of the column.</param>
        internal void Skip(double width) => _nextNonFrozen += width;

        /// <summary>Places a column that is not frozen at the next position.</summary>
        /// <param name="width">The width of the column.</param>
        /// <returns>The position of the start of the column.</returns>
        private double Advance(double width)
        {
            var start = _nextNonFrozen;
            _nextNonFrozen += width;
            return start;
        }
    }
}
