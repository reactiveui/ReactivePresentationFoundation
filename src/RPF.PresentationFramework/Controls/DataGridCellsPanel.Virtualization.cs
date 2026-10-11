// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGridCellsPanel.cs.
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <content>
/// Column virtualization: with <see cref="DataGrid.EnableColumnVirtualization"/> the panel realizes the cells of the frozen columns and of the columns in the viewport through the
/// item container generator, and recycles or removes the others unless they are being edited, have the keyboard focus or are the current cell.
/// </content>
public partial class DataGridCellsPanel
{
    /// <summary>The number of leading columns that are frozen and realized at the last measure.</summary>
    private int _frozenRealized;

    /// <summary>The index of the first column that is not frozen and in the viewport at the last measure.</summary>
    private int _firstInViewport;

    /// <summary>The index of the last column in the viewport at the last measure, or a smaller index than the first when none is.</summary>
    private int _lastInViewport = -1;

    /// <summary>Finds the run of columns this panel realizes the cells or headers of.</summary>
    /// <param name="range">The run, when the panel realizes them on demand.</param>
    /// <returns>Whether the panel realizes them on demand.</returns>
    internal bool TryGetRange(out ItemContainerRange range)
    {
        if (ItemContainerCoordinator.OnDemandFor(this) is not { } coordinator)
        {
            range = default;
            return false;
        }

        range = new(coordinator, 0, coordinator.SourceCount);
        return true;
    }

    /// <summary>Measures the panel when it realizes its children itself.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="containers">The coordinator.</param>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size the realized and estimated columns require.</returns>
    private Size MeasureOnDemand(DataGrid grid, ItemContainerRange containers, Size availableSize)
    {
        DetermineRealizedColumns(grid, containers);
        HoldVisualChildrenLayout();
        try
        {
            ReleaseUnwanted(grid, containers);
            RealizeWanted(containers);
            if (VirtualizingPanel.GetVirtualizationMode(GeneratedItemsOwner!) == VirtualizationMode.Recycling)
            {
                containers.Coordinator.DisconnectRecycled(this);
            }

            EnsureChildOrder(containers);
        }
        finally
        {
            ReleaseVisualChildrenLayout(false);
        }

        double width = 0;
        double height = 0;
        var next = 0;
        for (var i = 0; i < containers.SourceCount; i++)
        {
            var column = containers.SourceItemAt(i) as DataGridColumn;
            if (next < containers.RealizedCount && containers.RealizedIndexAt(next) == i)
            {
                var child = containers.RealizedContainerAt(next);
                next++;
                MeasureCell(child, column, availableSize.Height);
                width += GetWidth(child, column);
                height = Math.Max(height, child.DesiredSize.Height);
            }
            else if (column is not null)
            {
                width += grid.EstimateColumnWidth(column);
            }
        }

        return new(width, height);
    }

    /// <summary>Arranges the realized children in display order and moves past the columns that are not realized by their estimated width.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="containers">The coordinator.</param>
    /// <param name="flow">The state of the arrange.</param>
    private void ArrangeOnDemand(DataGrid grid, ItemContainerRange containers, ref ArrangeFlow flow)
    {
        var next = 0;
        for (var i = 0; i < containers.SourceCount; i++)
        {
            var column = containers.SourceItemAt(i) as DataGridColumn;
            if (next < containers.RealizedCount && containers.RealizedIndexAt(next) == i)
            {
                ArrangeChild(containers.RealizedContainerAt(next), column, ref flow);
                next++;
            }
            else if (column is not null && !IsFrozen(column, flow.FrozenColumnCount))
            {
                flow.Skip(grid.EstimateColumnWidth(column));
            }
        }
    }

    /// <summary>Finds the columns whose children have to be realized: the frozen ones and the ones in the viewport.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="containers">The coordinator.</param>
    private void DetermineRealizedColumns(DataGrid grid, ItemContainerRange containers)
    {
        var count = containers.SourceCount;
        _frozenRealized = 0;
        _firstInViewport = count;
        _lastInViewport = -1;
        var available = grid.GetAvailableWidthForColumns();
        if (available <= 0 || grid.AverageColumnWidth <= 0 || grid.HasVisibleStarColumns)
        {
            // Without a viewport, a known width or with columns that share the viewport, every column is needed.
            _firstInViewport = 0;
            _lastInViewport = count - 1;
            return;
        }

        var flow = new ArrangeFlow(grid, 0);
        var allocated = 0.0;
        for (var i = 0; i < count && allocated < available; i++)
        {
            if (containers.SourceItemAt(i) is not DataGridColumn column)
            {
                continue;
            }

            var width = grid.EstimateColumnWidth(column);
            var frozen = IsFrozen(column, flow.FrozenColumnCount);
            _ = flow.Place(width, frozen, out var chopped);
            if (frozen)
            {
                _frozenRealized = i + 1;
                allocated += width;
            }
            else if (flow.InViewport)
            {
                _firstInViewport = Math.Min(_firstInViewport, i);
                _lastInViewport = i;
                allocated += width - chopped;
            }
        }
    }

    /// <summary>Checks whether the child of a column is realized because the column is frozen or in the viewport.</summary>
    /// <param name="index">The index of the column.</param>
    /// <returns>Whether the column is wanted.</returns>
    private bool IsWanted(int index) => index < _frozenRealized || (index >= _firstInViewport && index <= _lastInViewport);

    /// <summary>Checks whether a child stays realized outside the viewport: a cell that is edited, has the keyboard focus or is the current cell.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="child">The cell or header.</param>
    /// <returns>Whether the child has to stay.</returns>
    private bool MustStayRealized(DataGrid grid, UIElement child)
    {
        if (child.IsKeyboardFocusWithin)
        {
            return true;
        }

        if (child is not DataGridCell cell)
        {
            return false;
        }

        if (cell.IsEditing)
        {
            return true;
        }

        var current = grid.CurrentCell;
        return ReferenceEquals(current.Column, cell.Column) && GeneratedItemsOwner is DataGridCellsPresenter presenter && Equals(current.Item, presenter.Item);
    }

    /// <summary>Recycles or removes the realized children that are not wanted, the last first.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="containers">The coordinator.</param>
    private void ReleaseUnwanted(DataGrid grid, ItemContainerRange containers)
    {
        var recycle = VirtualizingPanel.GetVirtualizationMode(GeneratedItemsOwner!) == VirtualizationMode.Recycling;
        var generator = ItemContainerGenerator;
        for (var position = containers.RealizedCount - 1; position >= 0; position--)
        {
            if (IsWanted(containers.RealizedIndexAt(position)))
            {
                continue;
            }

            var child = containers.RealizedContainerAt(position);
            if (MustStayRealized(grid, child))
            {
                continue;
            }

            var at = new GeneratorPosition(containers.FirstPosition + position, 0);
            if (recycle)
            {
                ((IRecyclingItemContainerGenerator)generator).Recycle(at, 1);
                continue;
            }

            if (ReferenceEquals(child.ParentVisual, this))
            {
                InternalChildren.RemoveInternal(child);
            }

            generator.Remove(at, 1);
        }
    }

    /// <summary>Realizes the children of the frozen columns and of the columns in the viewport.</summary>
    /// <param name="containers">The coordinator.</param>
    private void RealizeWanted(ItemContainerRange containers)
    {
        RealizeRange(containers, 0, _frozenRealized);
        RealizeRange(containers, Math.Max(_firstInViewport, _frozenRealized), _lastInViewport + 1);
    }

    /// <summary>Realizes the children of a run of columns.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="start">The first column index.</param>
    /// <param name="end">The index after the last column.</param>
    private void RealizeRange(ItemContainerRange containers, int start, int end)
    {
        if (start >= end)
        {
            return;
        }

        var generator = ItemContainerGenerator;
        using (generator.StartAt(generator.GeneratorPositionFromIndex(containers.GlobalIndex(start)), GeneratorDirection.Forward, true))
        {
            for (var index = start; index < end; index++)
            {
                RealizeNext(containers, generator, index);
            }
        }
    }

    /// <summary>Generates the next child of a pass, puts it into the children and prepares it when it is new to its column.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="generator">The generator, with an active pass at the column.</param>
    /// <param name="index">The column index the pass is at.</param>
    private void RealizeNext(ItemContainerRange containers, IItemContainerGenerator generator, int index)
    {
        var wasRealized = generator.GeneratorPositionFromIndex(containers.GlobalIndex(index)).Offset == 0;
        if (generator.GenerateNext(out _) is not UIElement child)
        {
            return;
        }

        if (!ReferenceEquals(child.ParentVisual, this))
        {
            (child.ParentVisual as Panel)?.Children.RemoveInternal(child);
            InternalChildren.InsertInternal(Math.Min(containers.RealizedBefore(index), InternalChildren.Count), child);
        }

        if (!wasRealized)
        {
            generator.PrepareItemContainer(child);
        }
    }

    /// <summary>Puts the children in the order of their columns and removes the children that are not realized.</summary>
    /// <param name="containers">The coordinator.</param>
    private void EnsureChildOrder(ItemContainerRange containers)
    {
        var children = InternalChildren;
        for (var realized = 0; realized < containers.RealizedCount; realized++)
        {
            var container = containers.RealizedContainerAt(realized);
            if (realized < children.Count && ReferenceEquals(children[realized], container))
            {
                continue;
            }

            var current = children.IndexOf(container);
            if (current >= 0)
            {
                children.MoveInternal(current, realized);
            }
            else
            {
                children.InsertInternal(Math.Min(realized, children.Count), container);
            }
        }

        while (children.Count > containers.RealizedCount)
        {
            children.RemoveInternal(children[children.Count - 1]);
        }
    }
}
