// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGrid.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace System.Windows.Controls;

/// <summary>The horizontal scroll model of the <see cref="DataGrid"/>: the shared scroll offset, frozen columns and widths of unrealized columns.</summary>
public partial class DataGrid
{
    /// <summary>Identifies the offset of the horizontal scroll bar of the scroll viewer of the grid, which the cells and the column headers follow.</summary>
    internal static readonly DependencyProperty HorizontalScrollOffsetProperty = DependencyProperty.Register(
        nameof(HorizontalScrollOffset),
        typeof(double),
        typeof(DataGrid),
        new FrameworkPropertyMetadata(0.0, OnHorizontalScrollOffsetChanged));

    /// <summary>Stores the name of the scroll viewer in the template of the grid, as WPF names it.</summary>
    private const string ScrollViewerPartName = "DG_ScrollViewer";

    /// <summary>Stores the number of times a column is scrolled into view before the grid gives up, because a column that was not realized changes its width when it is.</summary>
    private const int MaxRevealPasses = 4;

    /// <summary>Stores the scroll viewer of the template.</summary>
    private ScrollViewer? _scrollHost;

    /// <summary>Stores the panel that hosts the rows, once it is the items host of the grid.</summary>
    private DataGridRowsPresenter? _rowsHost;

    /// <summary>Stores the average width of the columns whose width is known, or a negative number when it has to be computed.</summary>
    private double _averageColumnWidth = -1;

    /// <summary>Stores the width of the cells panel of the column headers.</summary>
    private double _cellsPanelActualWidth;

    /// <summary>Gets the scroll viewer of the template of the grid, or null before the template is applied.</summary>
    internal ScrollViewer? InternalScrollHost => _scrollHost;

    /// <summary>Gets the offset of the horizontal scroll bar of the scroll viewer.</summary>
    internal double HorizontalScrollOffset => (double)GetValue(HorizontalScrollOffsetProperty)!;

    /// <summary>Gets the panel that hosts the rows, or null when the grid has none.</summary>
    internal DataGridRowsPresenter? RowsHost => _rowsHost;

    /// <summary>Gets or sets the width of the cells panel of the column headers, which is the width the headers need at least.</summary>
    internal double CellsPanelActualWidth
    {
        get => _cellsPanelActualWidth;
        set
        {
            if (Math.Abs(_cellsPanelActualWidth - value) <= double.Epsilon)
            {
                return;
            }

            _cellsPanelActualWidth = value;
            _headers?.InvalidateArrange();
        }
    }

    /// <summary>Gets a value indicating whether a visible column is sized as a share of the viewport.</summary>
    internal bool HasVisibleStarColumns
    {
        get
        {
            for (var i = 0; i < _visibleColumns.Count; i++)
            {
                if (_visibleColumns[i].Width.IsStar)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Gets the average width of the visible columns whose width is known, which stands in for the width of a column that was never measured.</summary>
    internal double AverageColumnWidth
    {
        get
        {
            if (_averageColumnWidth < 0)
            {
                _averageColumnWidth = ComputeAverageColumnWidth();
            }

            return _averageColumnWidth;
        }
    }

    /// <summary>Gets the width of a column when it is known without realizing a cell of it.</summary>
    /// <param name="column">The column.</param>
    /// <returns>The width, or zero when it is not known.</returns>
    internal static double KnownColumnWidth(DataGridColumn column)
    {
        if (column.Visibility != Visibility.Visible)
        {
            return 0.0;
        }

        return column.Width.IsAbsolute ? Math.Min(column.MaxWidth, Math.Max(column.MinWidth, column.Width.Value)) : column.ActualWidth;
    }

    /// <summary>Gets the width of the viewport that the columns use: the viewport of the scroll viewer without the row headers.</summary>
    /// <returns>The width, or zero when the scroll viewer is not known yet.</returns>
    internal double GetViewportWidthForColumns() => _scrollHost is { } host ? host.ViewportWidth - CellsPanelHorizontalOffset : 0.0;

    /// <summary>Gets the width a cells panel can use for the columns: the viewport of the scroll viewer, or the width the rows were offered before it is known.</summary>
    /// <returns>The width without the row headers, or zero when no width is known.</returns>
    internal double GetAvailableWidthForColumns()
    {
        var viewport = _scrollHost?.ViewportWidth ?? 0.0;
        if (viewport <= 0 && _rowsHost is { } rows)
        {
            var offered = rows.AvailableSize.Width;
            viewport = double.IsNaN(offered) || double.IsInfinity(offered) ? 0.0 : offered;
        }

        return viewport <= 0 ? 0.0 : viewport - CellsPanelHorizontalOffset;
    }

    /// <summary>Estimates the width of a column that is not realized: its width when known, otherwise the average width.</summary>
    /// <param name="column">The column.</param>
    /// <returns>The estimated width.</returns>
    internal double EstimateColumnWidth(DataGridColumn column)
    {
        if (column.Visibility != Visibility.Visible)
        {
            return 0.0;
        }

        var known = KnownColumnWidth(column);
        return known > 0 ? known : Math.Min(column.MaxWidth, Math.Max(AverageColumnWidth, column.MinWidth));
    }

    /// <summary>Makes the panel that the rows are in known to the grid, which asks it how wide the rows are offered.</summary>
    /// <param name="host">The panel, or null when the panel is no longer the items host.</param>
    internal void SetRowsHost(DataGridRowsPresenter? host) => _rowsHost = host;

    /// <summary>Gives the grid the width of the frozen columns, which the horizontal scroll bar leaves free.</summary>
    /// <param name="width">The width of the frozen columns.</param>
    internal void SetNonFrozenColumnsViewportOffset(double width) => NonFrozenColumnsViewportHorizontalOffset = width;

    /// <summary>Makes the cells and the headers lay out again after the widths of the columns, or what the horizontal scroll bar shows, changed.</summary>
    /// <param name="measure">Whether the realized columns can change, so that the cells panels measure again.</param>
    internal void InvalidateColumnLayout(bool measure)
    {
        _headers?.NotifyColumnLayoutChanged(measure);
        if (_rowsHost is not { } host)
        {
            for (var i = 0; i < Items.Count; i++)
            {
                RowAt(i)?.CellsPresenter?.NotifyColumnLayoutChanged(measure);
            }

            return;
        }

        var children = host.Children;
        for (var i = 0; i < children.Count; i++)
        {
            if (children[i] is DataGridRow { CellsPresenter: { } cells })
            {
                cells.NotifyColumnLayoutChanged(measure);
            }
        }
    }

    /// <summary>Lays the columns out again when the viewport of the rows changes its width, because the columns that are in it change.</summary>
    /// <param name="oldSize">The previous viewport size.</param>
    /// <param name="newSize">The new viewport size.</param>
    internal void NotifyViewportSizeChanged(Size oldSize, Size newSize)
    {
        if (Math.Abs(newSize.Width - oldSize.Width) <= double.Epsilon)
        {
            return;
        }

        InvalidateColumnLayout(true);
    }

    /// <summary>Forgets the average width after a width of a column changed.</summary>
    internal void InvalidateAverageColumnWidth() => _averageColumnWidth = -1;

    /// <summary>Scrolls horizontally until a column is in view, realizing its cells when columns are virtualized.</summary>
    /// <param name="column">The column.</param>
    internal void BringColumnIntoView(DataGridColumn column)
    {
        if (_scrollHost is not { } host || column.Visibility != Visibility.Visible)
        {
            return;
        }

        var index = _visibleColumns.IndexOf(column);
        if (index < 0)
        {
            return;
        }

        for (var passes = 0; passes < MaxRevealPasses && TryGetRevealOffset(index, out var offset); passes++)
        {
            host.ScrollToHorizontalOffset(offset);
            UpdateLayout();
        }
    }

    /// <summary>Finds the horizontal offset at which a column is in view, as the cells panel lays the columns out.</summary>
    /// <param name="index">The position of the column among the visible columns.</param>
    /// <param name="newOffset">The offset at which the column is in view.</param>
    /// <returns>True when the offset has to change to bring the column into view.</returns>
    internal bool TryGetRevealOffset(int index, out double newOffset)
    {
        var offset = HorizontalScrollOffset;
        newOffset = offset;
        var cellsOffset = CellsPanelHorizontalOffset;
        var viewport = GetAvailableWidthForColumns();
        if (viewport <= 0 || _scrollHost is null)
        {
            return false;
        }

        var frozen = FrozenColumnCount;
        var nextFrozen = offset;
        var nextNonFrozen = -cellsOffset;
        var viewportStart = offset - cellsOffset;
        var start = 0.0;
        var end = 0.0;
        for (var i = 0; i <= index; i++)
        {
            var column = _visibleColumns[i];
            var width = EstimateColumnWidth(column);
            if (column.DisplayIndex < frozen)
            {
                start = nextFrozen;
                end = start + width;
                nextFrozen += width;
            }
            else if (nextNonFrozen <= viewportStart)
            {
                if (nextNonFrozen + width <= viewportStart)
                {
                    start = nextNonFrozen;
                    end = start + width;
                    nextNonFrozen += width;
                    continue;
                }

                start = nextFrozen;
                var chopped = viewportStart - nextNonFrozen;
                end = start + width - chopped;
                nextNonFrozen = nextFrozen + width - chopped;
                if (i == index && chopped > double.Epsilon)
                {
                    newOffset = offset - chopped;
                    return true;
                }
            }
            else
            {
                start = nextNonFrozen;
                end = start + width;
                nextNonFrozen += width;
            }
        }

        return CompareToViewport(index, start, end, viewportStart, viewportStart + viewport, nextFrozen, ref newOffset);
    }

    /// <summary>Lays the cells and the headers out at the new offset.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnHorizontalScrollOffsetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((DataGrid)d).InvalidateColumnLayout(((DataGrid)d).EnableColumnVirtualization);

    /// <summary>Computes the average width of the visible columns whose width is known.</summary>
    /// <returns>The average, or zero when no width is known.</returns>
    private double ComputeAverageColumnWidth()
    {
        var sum = 0.0;
        var known = 0;
        for (var i = 0; i < _visibleColumns.Count; i++)
        {
            var width = KnownColumnWidth(_visibleColumns[i]);
            if (width > 0)
            {
                sum += width;
                known++;
            }
        }

        return known == 0 ? 0 : sum / known;
    }

    /// <summary>Finds the offset that moves a column that is partly outside the viewport into it.</summary>
    /// <param name="index">The position of the column among the visible columns.</param>
    /// <param name="start">The start of the column in the coordinates of the cells panel.</param>
    /// <param name="end">The end of the column.</param>
    /// <param name="viewportStart">The start of the viewport.</param>
    /// <param name="viewportEnd">The end of the viewport.</param>
    /// <param name="nextFrozen">The position after the frozen columns up to this one.</param>
    /// <param name="newOffset">The offset, which holds the current one on entry.</param>
    /// <returns>True when the offset has to change.</returns>
    private bool CompareToViewport(int index, double start, double end, double viewportStart, double viewportEnd, double nextFrozen, ref double newOffset)
    {
        if (start < viewportStart)
        {
            newOffset = start + CellsPanelHorizontalOffset;
            return true;
        }

        if (end <= viewportEnd)
        {
            return false;
        }

        var change = end - viewportEnd;
        var frozenEnd = _visibleColumns[index].DisplayIndex < FrozenColumnCount ? nextFrozen - (end - start) : nextFrozen;
        if (start - change < frozenEnd)
        {
            change = start - frozenEnd;
        }

        if (Math.Abs(change) <= double.Epsilon)
        {
            return false;
        }

        newOffset += change;
        return true;
    }

    /// <summary>Finds the scroll viewer of the template and follows its horizontal offset and viewport.</summary>
    private void AttachScrollHost()
    {
        if (GetTemplateChild(ScrollViewerPartName) is not ScrollViewer host || ReferenceEquals(host, _scrollHost))
        {
            return;
        }

        DetachScrollHost();
        _scrollHost = host;
        host.ScrollChanged += OnScrollHostChanged;
        _ = SetBinding(HorizontalScrollOffsetProperty, new Binding { Source = host, Path = new(ScrollViewer.ContentHorizontalOffsetProperty), Mode = BindingMode.OneWay });
    }

    /// <summary>Stops following the scroll viewer of the template.</summary>
    private void DetachScrollHost()
    {
        if (_scrollHost is not { } host)
        {
            return;
        }

        host.ScrollChanged -= OnScrollHostChanged;
        BindingOperations.ClearBinding(this, HorizontalScrollOffsetProperty);
        _scrollHost = null;
    }

    /// <summary>Lays the columns out again when the viewport changes its width, because the columns that are in it change.</summary>
    /// <param name="sender">The scroll viewer.</param>
    /// <param name="e">The change.</param>
    private void OnScrollHostChanged(object sender, ScrollChangedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, sender) || Math.Abs(e.ViewportWidthChange) <= double.Epsilon)
        {
            return;
        }

        InvalidateColumnLayout(true);
    }
}
