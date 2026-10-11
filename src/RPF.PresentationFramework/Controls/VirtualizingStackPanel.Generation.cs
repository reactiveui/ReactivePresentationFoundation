// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/VirtualizingStackPanel.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace System.Windows.Controls;

/// <content>
/// Realizes the containers of the items in the viewport and its cache through the item container generator, and removes or
/// recycles the others, when the panel hosts the items of an items control.
/// </content>
public partial class VirtualizingStackPanel
{
    /// <summary>The number of pages of extra containers standard virtualization keeps before its background clean-up removes them.</summary>
    private const int CleanupPageFactor = 2;

    /// <summary>The measured and estimated lengths of the containers.</summary>
    private ItemContainerLengths _lengths = new();

    /// <summary>The index of the first item in the viewport and its cache at the last measure.</summary>
    private int _firstInExtendedViewport;

    /// <summary>The number of items in the viewport and its cache at the last measure.</summary>
    private int _extendedViewportCount;

    /// <summary>The index of the first item in the viewport at the last measure.</summary>
    private int _firstInViewport;

    /// <summary>The position of the start of the first item in the viewport, relative to the start of the viewport.</summary>
    private double _firstInViewportStart;

    /// <summary>The length of the viewport along the stack at the last measure.</summary>
    private double _viewportLength;

    /// <summary>The constraint the containers were measured with at the last measure.</summary>
    private Size _childConstraint;

    /// <summary>The pending background clean-up of standard virtualization.</summary>
    private DispatcherOperation? _cleanupOperation;

    /// <summary>The container being brought into view, kept realized until the layout passes have settled.</summary>
    private UIElement? _bringIntoViewContainer;

    /// <summary>Whether the hierarchical children of the panel may virtualize at the last measure.</summary>
    private bool _childrenMayVirtualize;

    /// <summary>The virtualization mode of the first measure, which cannot change afterwards.</summary>
    private VirtualizationMode? _measuredMode;

    /// <inheritdoc/>
    internal override bool GeneratesContainersOnDemand => true;

    /// <summary>Gets the first and the last item whose containers are wholly in the viewport at the last measure.</summary>
    /// <returns>The range, or null when the panel does not realize containers itself or has no items.</returns>
    internal (int First, int Last)? VisibleItemRange()
    {
        if (!TryGetRange(out var containers) || containers.SourceCount == 0 || double.IsInfinity(_viewportLength))
        {
            return null;
        }

        var first = _firstInViewportStart < 0 ? Math.Min(_firstInViewport + 1, containers.SourceCount - 1) : _firstInViewport;
        return (first, Math.Clamp(_firstInViewport + VisibleCount(containers, _viewportLength) - 1, first, containers.SourceCount - 1));
    }

    /// <summary>Checks whether a position is past the end of the cache after the viewport.</summary>
    /// <param name="cache">The cache.</param>
    /// <param name="position">The position of the next item, relative to the start of the viewport.</param>
    /// <param name="viewportLength">The length of the viewport along the stack.</param>
    /// <param name="afterItems">The number of items already realized after the viewport.</param>
    /// <returns>Whether no further item is realized.</returns>
    private static bool IsAfterCacheEnd(CacheExtent cache, double position, double viewportLength, int afterItems)
    {
        if (position < viewportLength)
        {
            return false;
        }

        return cache.InItems ? afterItems >= cache.After : position >= viewportLength + cache.After;
    }

    /// <summary>Gets the effective cache unit: the item unit for a flat list whose unit was not set, as the WPF items control coerces it.</summary>
    /// <param name="owner">The items control.</param>
    /// <returns>The cache unit.</returns>
    private static VirtualizationCacheLengthUnit EffectiveCacheUnit(ItemsControl owner) =>
        DependencyPropertyHelper.GetValueSource(owner, CacheLengthUnitProperty).BaseValueSource == BaseValueSource.Default && owner is not TreeView
            ? VirtualizationCacheLengthUnit.Item
            : GetCacheLengthUnit(owner);

    /// <summary>Reads the cache before and after the viewport, in pixels or in items, from the items control as WPF does.</summary>
    /// <param name="owner">The items control.</param>
    /// <param name="viewportLength">The length of the viewport along the stack.</param>
    /// <returns>The cache.</returns>
    private static CacheExtent ReadCache(ItemsControl owner, double viewportLength)
    {
        var length = GetCacheLength(owner);
        return viewportLength <= 0 ? new(0, 0, false) : EffectiveCacheUnit(owner) switch
        {
            VirtualizationCacheLengthUnit.Item => new(length.CacheBeforeViewport, length.CacheAfterViewport, true),
            VirtualizationCacheLengthUnit.Page => new(length.CacheBeforeViewport * viewportLength, length.CacheAfterViewport * viewportLength, false),
            _ => new(length.CacheBeforeViewport, length.CacheAfterViewport, false),
        };
    }

    /// <summary>Checks whether a realized container may be cleaned up, raising the clean-up event for it.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="position">The generator position of the container.</param>
    /// <param name="first">The first item index of the range to keep.</param>
    /// <param name="count">The number of items in the range to keep.</param>
    /// <returns>Whether the container is outside the range, not focused, not being brought into view, and the event was not canceled.</returns>
    private bool CanCleanUp(ItemContainerRange containers, int position, int first, int count)
    {
        var index = containers.RealizedIndexAt(position);
        var child = containers.RealizedContainerAt(position);
        var item = containers.SourceItemAt(index);
        return (index < first || index >= first + count) &&
            !ReferenceEquals(item, child) &&
            !child.IsKeyboardFocusWithin &&
            !ReferenceEquals(child, _bringIntoViewContainer) &&
            NotifyCleanupItem(child, item) &&
            GetIsContainerVirtualizable(child);
    }

    /// <summary>Raises the clean-up event for a container.</summary>
    /// <param name="child">The container.</param>
    /// <param name="item">The item it represents.</param>
    /// <returns>Whether the clean-up may go ahead.</returns>
    private bool NotifyCleanupItem(UIElement child, object? item)
    {
        // The WPF event data accepts the item of the container, which can be null at runtime.
        var e = new CleanUpVirtualizedItemEventArgs(item!, child) { Source = this };
        OnCleanUpVirtualizedItem(e);
        return !e.Cancel;
    }

    /// <summary>Measures the panel when it realizes the containers of its items itself.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size the panel requires.</returns>
    private Size MeasureOnDemand(ItemContainerRange containers, Size availableSize)
    {
        var owner = GeneratedItemsOwner!;
        _lengths = containers.Coordinator.Lengths;
        var vertical = IsVertical;
        if (TryGetParentViewport(vertical, out var parent) && HierarchicalParent is { } info)
        {
            return MeasureNested(containers, availableSize, parent, info);
        }

        var previousOffset = _metrics.Offset;
        VerifyMode(GetVirtualizationMode(owner));
        var viewportLength = AlongLength(availableSize, vertical);
        _viewportLength = viewportLength;
        var virtualizing = GetIsVirtualizing(owner) && _metrics.ScrollOwner is not null && !double.IsInfinity(viewportLength);
        _childrenMayVirtualize = virtualizing;
        _viewportShift = 0;
        _hierarchicalCache = ReadCachePixels(owner, viewportLength);
        _childConstraint = Compose(double.PositiveInfinity, ScrollsAcross(vertical) ? double.PositiveInfinity : AcrossLength(availableSize, vertical), vertical);
        HoldVisualChildrenLayout();
        try
        {
            EnsureChildOrder(containers);
            LocateViewport(containers, viewportLength, vertical);
            if (virtualizing)
            {
                RealizeExtendedViewport(containers, owner, viewportLength);
            }
            else
            {
                RealizeRange(containers, 0, containers.SourceCount);
                _firstInExtendedViewport = 0;
                _extendedViewportCount = containers.SourceCount;
            }

            MeasureRemainingChildren(containers);
            FinishMeasure(containers, owner, virtualizing);
        }
        finally
        {
            ReleaseVisualChildrenLayout(false);
        }

        PublishOnDemandMetrics(containers, availableSize, vertical, previousOffset);
        var stack = _lengths.Distance(containers, 0, containers.SourceCount);
        var along = ScrollsAlong(vertical) ? Math.Min(stack, viewportLength) : stack;
        return Compose(along, Math.Min(_acrossTotal, AcrossLength(availableSize, vertical)), vertical);
    }

    /// <summary>Arranges the realized containers relative to the first item in the viewport.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="finalSize">The space assigned to the panel.</param>
    private void ArrangeOnDemand(ItemContainerRange containers, Size finalSize)
    {
        var vertical = IsVertical;
        var acrossOffset = vertical ? _metrics.Offset.X : _metrics.Offset.Y;
        var acrossLength = Math.Max(AcrossLength(finalSize, vertical), _acrossTotal);
        var previous = Math.Min(_firstInViewport, containers.SourceCount);
        var position = _firstInViewportStart;
        for (var realized = 0; realized < containers.RealizedCount; realized++)
        {
            var index = containers.RealizedIndexAt(realized);
            var child = containers.RealizedContainerAt(realized);
            position += _lengths.Distance(containers, previous, index);
            previous = index;
            var length = AlongLength(child.DesiredSize, vertical);
            child.Arrange(vertical ? new(-acrossOffset, position, acrossLength, length) : new(position, -acrossOffset, length, acrossLength));
        }
    }

    /// <summary>Rejects a change of the virtualization mode after the first measure, as WPF does.</summary>
    /// <param name="mode">The current mode.</param>
    private void VerifyMode(VirtualizationMode mode)
    {
        if (_measuredMode is { } measured && measured != mode)
        {
            throw new InvalidOperationException("Cannot change the VirtualizationMode of a VirtualizingStackPanel after it has been measured.");
        }

        _measuredMode = mode;
    }

    /// <summary>Finds the first item in the viewport and where its container starts, from the scroll offset.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="viewportLength">The length of the viewport along the stack.</param>
    /// <param name="vertical">Whether the stack is vertical.</param>
    private void LocateViewport(ItemContainerRange containers, double viewportLength, bool vertical)
    {
        var count = containers.SourceCount;
        var offset = double.IsInfinity(viewportLength) ? 0 : AlongOffset(vertical);
        if (count == 0)
        {
            _firstInViewport = 0;
            _firstInViewportStart = 0;
            return;
        }

        if (IsPixelBased)
        {
            var extent = _lengths.Distance(containers, 0, count);
            offset = Math.Max(0, Math.Min(offset, extent - viewportLength));
            _firstInViewport = _lengths.ItemAt(containers, offset, out var start);
            _firstInViewportStart = start - offset;
            return;
        }

        var last = double.IsInfinity(viewportLength) ? count - 1 : count - _lengths.TailCount(containers, viewportLength);
        _firstInViewport = Math.Clamp((int)Math.Floor(offset), 0, Math.Max(0, last));
        _firstInViewportStart = 0;
    }

    /// <summary>Realizes and measures the items of the viewport and its cache, recycling the others first in recycling mode.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="owner">The items control.</param>
    /// <param name="viewportLength">The length of the viewport along the stack.</param>
    private void RealizeExtendedViewport(ItemContainerRange containers, ItemsControl owner, double viewportLength)
    {
        var cache = ReadCache(owner, viewportLength);
        if (GetVirtualizationMode(owner) == VirtualizationMode.Recycling)
        {
            var (start, end) = EstimateExtendedViewport(containers, cache, viewportLength);
            CleanupContainers(containers, start, end - start, true);
        }

        var after = RealizeForward(containers, cache, viewportLength);
        var before = RealizeBackward(containers, cache);
        _firstInExtendedViewport = before;
        _extendedViewportCount = after - before;
    }

    /// <summary>Estimates the range of items in the viewport and its cache from the known and average container lengths.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="cache">The cache.</param>
    /// <param name="viewportLength">The length of the viewport along the stack.</param>
    /// <returns>The first item index and the index after the last.</returns>
    private (int Start, int End) EstimateExtendedViewport(ItemContainerRange containers, CacheExtent cache, double viewportLength)
    {
        var count = containers.SourceCount;
        var end = _firstInViewport;
        var position = _firstInViewportStart;
        var afterItems = 0;
        while (end < count && !IsAfterCacheEnd(cache, position, viewportLength, afterItems))
        {
            afterItems += position >= viewportLength ? 1 : 0;
            position += _lengths.LengthOf(containers.SourceItemAt(end));
            end++;
        }

        var start = _firstInViewport;
        for (var before = 0.0; start > 0 && (cache.InItems ? _firstInViewport - start < cache.Before : before < cache.Before); before += _lengths.LengthOf(containers.SourceItemAt(start)))
        {
            start--;
        }

        return (start, end);
    }

    /// <summary>Realizes and measures the items from the first in the viewport to the end of the cache after it.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="cache">The cache.</param>
    /// <param name="viewportLength">The length of the viewport along the stack.</param>
    /// <returns>The index after the last realized item.</returns>
    private int RealizeForward(ItemContainerRange containers, CacheExtent cache, double viewportLength)
    {
        var generator = ItemContainerGenerator;
        var count = containers.SourceCount;
        var index = _firstInViewport;
        var position = _firstInViewportStart;
        var afterItems = 0;
        using (generator.StartAt(generator.GeneratorPositionFromIndex(containers.GlobalIndex(index)), GeneratorDirection.Forward, true))
        {
            while (index < count && !IsAfterCacheEnd(cache, position, viewportLength, afterItems))
            {
                afterItems += position >= viewportLength ? 1 : 0;
                position += RealizeNext(containers, generator, index);
                index++;
            }
        }

        return index;
    }

    /// <summary>Realizes and measures the items of the cache before the first item in the viewport.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="cache">The cache.</param>
    /// <returns>The index of the first realized item.</returns>
    private int RealizeBackward(ItemContainerRange containers, CacheExtent cache)
    {
        var generator = ItemContainerGenerator;
        var index = _firstInViewport;
        if (index <= 0 || cache.Before <= 0)
        {
            return index;
        }

        var before = 0.0;
        using (generator.StartAt(generator.GeneratorPositionFromIndex(containers.GlobalIndex(index - 1)), GeneratorDirection.Backward, true))
        {
            while (index > 0 && (cache.InItems ? _firstInViewport - index < cache.Before : before < cache.Before))
            {
                index--;
                before += RealizeNext(containers, generator, index);
            }
        }

        return index;
    }

    /// <summary>Realizes all the items of a range and measures them.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="start">The first item index.</param>
    /// <param name="end">The index after the last item.</param>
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
                _ = RealizeNext(containers, generator, index);
            }
        }
    }

    /// <summary>Generates the next container of a pass, puts it into the children, prepares it if it is new to its item and measures it.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="generator">The generator, with an active pass at the item.</param>
    /// <param name="index">The item index the pass is at.</param>
    /// <returns>The length of the container along the stack.</returns>
    private double RealizeNext(ItemContainerRange containers, IItemContainerGenerator generator, int index)
    {
        var wasRealized = generator.GeneratorPositionFromIndex(containers.GlobalIndex(index)).Offset == 0;
        if (generator.GenerateNext(out _) is not UIElement child)
        {
            return 0;
        }

        if (!ReferenceEquals(child.ParentVisual, this))
        {
            // A container recycled from another panel of the items control, such as the panel of another group, leaves that panel first.
            (child.ParentVisual as Panel)?.Children.RemoveInternal(child);
            InternalChildren.InsertInternal(Math.Min(containers.RealizedBefore(index), InternalChildren.Count), child);
        }

        if (!wasRealized)
        {
            generator.PrepareItemContainer(child);
        }

        return MeasureContainer(containers, child, index);
    }

    /// <summary>Measures a realized container and remembers its length.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="child">The container.</param>
    /// <param name="index">The item index.</param>
    /// <returns>The length of the container along the stack.</returns>
    private double MeasureContainer(ItemContainerRange containers, UIElement child, int index)
    {
        if (child is IHierarchicalVirtualizationAndScrollInfo info)
        {
            SetChildConstraints(child, info, _viewportShift - PixelStartOf(containers, index), _viewportLength, _hierarchicalCache, _childrenMayVirtualize);
        }

        child.Measure(_childConstraint);
        var length = AlongLength(child.DesiredSize, IsVertical);
        _lengths.Store(containers.SourceItemAt(index), length);
        return length;
    }

    /// <summary>Measures the realized containers outside the viewport and its cache, which keep their place in the stack.</summary>
    /// <param name="containers">The coordinator.</param>
    private void MeasureRemainingChildren(ItemContainerRange containers)
    {
        var end = _firstInExtendedViewport + _extendedViewportCount;
        for (var realized = 0; realized < containers.RealizedCount; realized++)
        {
            var index = containers.RealizedIndexAt(realized);
            if (index < _firstInExtendedViewport || index >= end)
            {
                _ = MeasureContainer(containers, containers.RealizedContainerAt(realized), index);
            }
        }
    }

    /// <summary>Disconnects recycled containers or schedules the clean-up, orders the children, and anchors a pixel offset to the first item in view.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="owner">The items control.</param>
    /// <param name="virtualizing">Whether the panel virtualizes.</param>
    private void FinishMeasure(ItemContainerRange containers, ItemsControl owner, bool virtualizing)
    {
        if (virtualizing)
        {
            if (GetVirtualizationMode(owner) == VirtualizationMode.Recycling)
            {
                containers.Coordinator.DisconnectRecycled(this);
            }
            else
            {
                EnsureCleanupOperation();
            }
        }

        EnsureChildOrder(containers);
        _acrossTotal = 0;
        var children = InternalChildren;
        for (var index = 0; index < children.Count; index++)
        {
            _acrossTotal = Math.Max(_acrossTotal, AcrossLength(children[index].DesiredSize, IsVertical));
        }

        if (!IsPixelBased || containers.SourceCount == 0 || _metrics.ScrollOwner is null)
        {
            return;
        }

        // The containers measured now can change the distance to the first item in view; the offset follows it, so it does not jump.
        var anchored = _lengths.Distance(containers, 0, _firstInViewport) - _firstInViewportStart;
        _ = IsVertical ? _metrics.SetVertical(anchored) : _metrics.SetHorizontal(anchored);
    }

    /// <summary>Puts the children in the order of their items.</summary>
    /// <param name="containers">The coordinator.</param>
    private void EnsureChildOrder(ItemContainerRange containers)
    {
        if (IsGroupLeafHost)
        {
            RemoveUnrealizedChildren(containers);
        }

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
    }

    /// <summary>Publishes the extent, the viewport and the offsets after an on-demand measure.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="available">The space available to the panel.</param>
    /// <param name="vertical">Whether the stack is vertical.</param>
    /// <param name="previousOffset">The offset before the measure, which the anchoring may have moved.</param>
    private void PublishOnDemandMetrics(ItemContainerRange containers, Size available, bool vertical, Vector previousOffset)
    {
        var count = containers.SourceCount;
        _alongTotal = _lengths.Distance(containers, 0, count);
        var extentAlong = IsPixelBased ? _alongTotal : count;
        var availableAlong = AlongLength(available, vertical);
        var viewportAlong = extentAlong;
        if (ScrollsAlong(vertical) && !double.IsInfinity(availableAlong))
        {
            viewportAlong = IsPixelBased || count == 0
                ? availableAlong
                : Math.Max(VisibleCount(containers, availableAlong), _lengths.TailCount(containers, availableAlong));
        }

        var availableAcross = AcrossLength(available, vertical);
        var viewportAcross = ScrollsAcross(vertical) && !double.IsInfinity(availableAcross) ? availableAcross : _acrossTotal;
        PublishMetrics(Compose(extentAlong, _acrossTotal, vertical), Compose(viewportAlong, viewportAcross, vertical), previousOffset);
    }

    /// <summary>Counts the items whose containers are wholly in the viewport, starting at the first item in view.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="available">The length of the viewport along the stack.</param>
    /// <returns>The number of whole items, at least one.</returns>
    private int VisibleCount(ItemContainerRange containers, double available)
    {
        var used = 0.0;
        var visible = 0;
        for (var index = _firstInViewport; index < containers.SourceCount; index++)
        {
            used += _lengths.LengthOf(containers.SourceItemAt(index));
            if (visible > 0 && used > available)
            {
                break;
            }

            visible++;
        }

        return Math.Max(1, visible);
    }

    /// <summary>Removes or recycles the realized containers outside a range of items that may be cleaned up.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="first">The first item index of the range to keep.</param>
    /// <param name="count">The number of items in the range to keep.</param>
    /// <param name="recycle">Whether the containers are recycled rather than removed.</param>
    private void CleanupContainers(ItemContainerRange containers, int first, int count, bool recycle)
    {
        var runStart = -1;
        var position = 0;
        while (position < containers.RealizedCount)
        {
            if (CanCleanUp(containers, position, first, count))
            {
                runStart = runStart < 0 ? position : runStart;
                position++;
                continue;
            }

            if (runStart >= 0)
            {
                CleanupRange(containers, runStart, position - runStart, recycle);
                position = runStart;
                runStart = -1;
            }

            position++;
        }

        if (runStart < 0)
        {
            return;
        }

        CleanupRange(containers, runStart, position - runStart, recycle);
    }

    /// <summary>Removes or recycles a run of realized containers.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="start">The generator position of the first container.</param>
    /// <param name="count">The number of containers.</param>
    /// <param name="recycle">Whether the containers are recycled rather than removed.</param>
    private void CleanupRange(ItemContainerRange containers, int start, int count, bool recycle)
    {
        var generator = ItemContainerGenerator;
        if (recycle)
        {
            ((IRecyclingItemContainerGenerator)generator).Recycle(new(containers.FirstPosition + start, 0), count);
            return;
        }

        for (var offset = 0; offset < count; offset++)
        {
            var child = containers.RealizedContainerAt(start + offset);
            if (ReferenceEquals(child.ParentVisual, this))
            {
                InternalChildren.RemoveInternal(child);
            }
        }

        generator.Remove(new(containers.FirstPosition + start, 0), count);
    }

    /// <summary>Schedules the background clean-up of standard virtualization, as WPF does.</summary>
    private void EnsureCleanupOperation()
    {
        if (_cleanupOperation is not null)
        {
            return;
        }

        _cleanupOperation = Dispatcher.BeginInvoke(OnCleanUp, DispatcherPriority.Background);
    }

    /// <summary>Removes the containers outside the viewport and its cache once more than two pages of them are realized.</summary>
    private void OnCleanUp()
    {
        _cleanupOperation = null;
        if (!TryGetRange(out var containers) || GeneratedItemsOwner is not { } owner || !GetIsVirtualizing(owner))
        {
            return;
        }

        var page = _extendedViewportCount;
        if (InternalChildren.Count - page <= page * CleanupPageFactor)
        {
            return;
        }

        CleanupContainers(containers, _firstInExtendedViewport, page, false);
    }

    /// <summary>Realizes the container of an item and scrolls it into view.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="index">The item index.</param>
    private void BringIndexIntoViewOnDemand(ItemContainerRange containers, int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, containers.SourceCount);
        var generator = ItemContainerGenerator;
        UIElement? child = null;
        using (generator.StartAt(generator.GeneratorPositionFromIndex(containers.GlobalIndex(index)), GeneratorDirection.Forward, true))
        {
            _ = RealizeNext(containers, generator, index);
            child = containers.ContainerFromIndex(index);
        }

        _bringIntoViewContainer = child;
        _ = Dispatcher.BeginInvoke(() => _bringIntoViewContainer = null, DispatcherPriority.Loaded);
        var vertical = IsVertical;
        var start = PixelStartOf(containers, index);
        var along = RevealAlong(index, start, start + _lengths.LengthOf(containers.SourceItemAt(index)));
        SetOffsets(vertical, along, vertical ? _metrics.Offset.X : _metrics.Offset.Y);
    }

    /// <summary>Finds the item index of a child and where it starts along the stack, relative to the start of the viewport.</summary>
    /// <param name="child">The child.</param>
    /// <param name="vertical">Whether the stack is vertical.</param>
    /// <returns>The index, or -1 for a child that represents no item, and the start.</returns>
    private (int Index, double Start) LocateChild(UIElement child, bool vertical)
    {
        if (TryGetRange(out var containers))
        {
            var itemIndex = containers.IndexFromContainer(child);
            return (itemIndex, itemIndex < 0 ? 0 : PixelStartOf(containers, itemIndex));
        }

        var children = InternalChildren;
        var index = children.IndexOf(child);
        var first = IsPixelBased ? AlongOffset(vertical) : LengthBefore(children, (int)AlongOffset(vertical), vertical);
        return (index, LengthBefore(children, index, vertical) - first);
    }

    /// <summary>Gets where the container of an item starts, relative to the start of the viewport.</summary>
    /// <param name="containers">The coordinator.</param>
    /// <param name="index">The item index.</param>
    /// <returns>The position along the stack.</returns>
    private double PixelStartOf(ItemContainerRange containers, int index) =>
        _firstInViewportStart + _lengths.Distance(containers, Math.Min(_firstInViewport, containers.SourceCount), index);

    /// <summary>The cache before and after the viewport.</summary>
    /// <param name="Before">The cache before the viewport.</param>
    /// <param name="After">The cache after the viewport.</param>
    /// <param name="InItems">Whether the cache counts items rather than pixels.</param>
    private readonly record struct CacheExtent(double Before, double After, bool InItems);
}
