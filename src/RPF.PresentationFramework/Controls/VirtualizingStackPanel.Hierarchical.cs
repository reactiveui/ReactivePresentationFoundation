// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/VirtualizingStackPanel.cs.
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <content>
/// Virtualizes hierarchical content: the groups of a grouped list and the levels of a tree. A panel passes the part of the viewport
/// that falls on a child to the child as <see cref="HierarchicalVirtualizationConstraints"/>, and the panel hosted by the child
/// realizes only the items of that part, as the WPF panel does through <see cref="IHierarchicalVirtualizationAndScrollInfo"/>.
/// </content>
public partial class VirtualizingStackPanel
{
    /// <summary>The cache before and after the viewport in pixels, which the panel passes on to the hierarchical children it measures.</summary>
    private CacheExtent _hierarchicalCache;

    /// <summary>The position of the top of the viewport in the coordinates of the positions of the realized containers.</summary>
    private double _viewportShift;

    /// <summary>Gets or sets the group whose items this panel hosts, or null when the panel hosts the items of an items control or a tree item.</summary>
    internal GroupItem? GroupOwner { get; set; }

    /// <summary>Gets whether the panel hosts the leaf items of a group, whose containers it realizes on demand.</summary>
    internal bool IsGroupLeafHost => GroupOwner is { IsLeafHost: true };

    /// <summary>Gets whether the panel hosts the groups of a grouped list, or the groups of a group, that are virtualized while grouping.</summary>
    private bool IsGroupedVirtualizing =>
        GeneratedItemsOwner is { IsGrouping: true } owner && GetIsVirtualizing(owner) && GetIsVirtualizingWhenGrouping(owner) && !IsGroupLeafHost;

    /// <summary>Gets the element that gives this panel its part of the viewport: the group or the tree item that hosts the panel.</summary>
    private IHierarchicalVirtualizationAndScrollInfo? HierarchicalParent =>
        GroupOwner is { } group ? group : GeneratedItemsOwner as TreeViewItem;

    /// <summary>Finds the run of items this panel realizes the containers of.</summary>
    /// <param name="range">The run, when the panel realizes containers on demand.</param>
    /// <returns>Whether the panel realizes containers on demand.</returns>
    internal bool TryGetRange(out ItemContainerRange range)
    {
        if (ItemContainerCoordinator.OnDemandFor(this) is not { } coordinator)
        {
            range = default;
            return false;
        }

        range = GroupOwner is { IsLeafHost: true } group ? new(coordinator, group.FirstLeaf, group.LeafCount) : new(coordinator, 0, coordinator.SourceCount);
        return true;
    }

    /// <summary>Gets where the container of an item of the run of this panel starts, and how long it is, along the stack.</summary>
    /// <param name="index">The index of the item counted from the start of the run.</param>
    /// <param name="offset">The distance from the start of the items to the start of the container.</param>
    /// <param name="length">The length of the container.</param>
    /// <returns>Whether the panel realizes containers on demand and the index is in its run.</returns>
    internal bool TryGetItemOffset(int index, out double offset, out double length)
    {
        offset = 0;
        length = 0;
        if (!TryGetRange(out var containers) || index < 0 || index >= containers.SourceCount)
        {
            return false;
        }

        _lengths = containers.Coordinator.Lengths;
        offset = _lengths.Distance(containers, 0, index);
        length = _lengths.LengthOf(containers.SourceItemAt(index));
        return true;
    }

    /// <summary>Gets how far the items host of a group or tree item lies from the start of the element, which the header takes.</summary>
    /// <param name="info">The group or tree item.</param>
    /// <param name="vertical">Whether the stack is vertical.</param>
    /// <returns>The distance along the stack.</returns>
    private static double ItemsHostInset(IHierarchicalVirtualizationAndScrollInfo info, bool vertical) => info switch
    {
        GroupItem group => group.HeaderLength(vertical),
        TreeViewItem item => item.ItemsHostInset(vertical),
        _ => vertical ? info.HeaderDesiredSizes.PixelSize.Height : info.HeaderDesiredSizes.PixelSize.Width,
    };

    /// <summary>Checks whether the host of a panel sent constraints.</summary>
    /// <param name="info">The host.</param>
    /// <returns>Whether constraints were set.</returns>
    private static bool HasConstraints(IHierarchicalVirtualizationAndScrollInfo info) => info switch
    {
        GroupItem group => group.HasVirtualizationConstraints,
        TreeViewItem item => item.HasVirtualizationConstraints,
        _ => false,
    };

    /// <summary>Reads the cache before and after the viewport of the items control in pixels.</summary>
    /// <param name="owner">The items control.</param>
    /// <param name="viewportLength">The length of the viewport along the stack.</param>
    /// <returns>The cache, counted in pixels.</returns>
    private CacheExtent ReadCachePixels(ItemsControl owner, double viewportLength)
    {
        var cache = ReadCache(owner, viewportLength);
        return cache.InItems ? new(cache.Before * _lengths.UniformOrAverage, cache.After * _lengths.UniformOrAverage, false) : cache;
    }

    /// <summary>Reads the part of the viewport that falls on this panel from the group or tree item that hosts it.</summary>
    /// <param name="vertical">Whether the stack is vertical.</param>
    /// <param name="parent">The part of the viewport, relative to the start of the items of the panel.</param>
    /// <returns>Whether the host virtualizes this panel; false when the panel is not hosted by a hierarchical element or the host sent no constraints.</returns>
    private bool TryGetParentViewport(bool vertical, out ParentViewport parent)
    {
        parent = default;
        if (HierarchicalParent is not { } info || info.MustDisableVirtualization || !HasConstraints(info))
        {
            return false;
        }

        var constraints = info.Constraints;
        var inset = ItemsHostInset(info, vertical);
        var viewport = constraints.Viewport;
        var length = vertical ? viewport.Height : viewport.Width;
        var cache = constraints.CacheLength;
        var scale = constraints.CacheLengthUnit == VirtualizationCacheLengthUnit.Item ? _lengths.UniformOrAverage : 1;
        parent = new(
            (vertical ? viewport.Y : viewport.X) - inset,
            length,
            new(cache.CacheBeforeViewport * scale, cache.CacheAfterViewport * scale, false));
        return true;
    }

    /// <summary>Passes the part of the viewport that falls on a child to the child.</summary>
    /// <param name="child">The child.</param>
    /// <param name="info">The child as a hierarchical element.</param>
    /// <param name="viewportStart">The start of the viewport relative to the start of the child, negative while the child starts below the top of the viewport.</param>
    /// <param name="viewportLength">The length of the viewport along the stack.</param>
    /// <param name="cache">The cache around the viewport, in pixels.</param>
    /// <param name="virtualizing">Whether the child may virtualize.</param>
    private void SetChildConstraints(UIElement child, IHierarchicalVirtualizationAndScrollInfo info, double viewportStart, double viewportLength, CacheExtent cache, bool virtualizing)
    {
        if (!virtualizing)
        {
            info.MustDisableVirtualization = true;
            return;
        }

        info.MustDisableVirtualization = false;
        var viewport = IsVertical ? new Rect(0, viewportStart, 0, viewportLength) : new Rect(viewportStart, 0, viewportLength, 0);
        var constraints = new HierarchicalVirtualizationConstraints(new(cache.Before, cache.After), VirtualizationCacheLengthUnit.Pixel, viewport);

        // The equality operator of the WPF constraints leaves the viewport out of the comparison, so the parts are compared one by one.
        var current = info.Constraints;
        if (HasConstraints(info) && current.Viewport == viewport && current.CacheLength == constraints.CacheLength)
        {
            return;
        }

        info.Constraints = constraints;
        InvalidateMeasureOnItemsHost(info, child);
    }

    /// <summary>Invalidates the measure of the elements between the items host of a child and this panel, so that the host reacts to new constraints.</summary>
    /// <param name="info">The child as a hierarchical element.</param>
    /// <param name="child">The child.</param>
    private void InvalidateMeasureOnItemsHost(IHierarchicalVirtualizationAndScrollInfo info, UIElement child)
    {
        child.InvalidateMeasure();
        for (UIElement? element = info.ItemsHost; element is not null && !ReferenceEquals(element, this) && !ReferenceEquals(element, child); element = element.ParentVisual as UIElement)
        {
            element.InvalidateMeasure();
        }
    }

    /// <summary>Measures the groups of a grouped list, handing each its part of the viewport.</summary>
    /// <param name="children">The groups.</param>
    /// <param name="childConstraint">The constraint to measure the groups with.</param>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <param name="vertical">Whether the stack is vertical.</param>
    private void MeasureGroups(UIElementCollection children, Size childConstraint, Size availableSize, bool vertical)
    {
        var owner = GeneratedItemsOwner!;
        var nested = TryGetParentViewport(vertical, out var parent);
        var length = nested ? parent.Length : AlongLength(availableSize, vertical);
        var virtualizing = nested || (_metrics.ScrollOwner is not null && !double.IsInfinity(length));
        var start = nested ? parent.Start : AlongOffset(vertical);
        var cache = nested ? parent.Cache : ReadCachePixels(owner, length);
        var position = 0.0;
        for (var index = 0; index < children.Count; index++)
        {
            var child = children[index];
            if (child is IHierarchicalVirtualizationAndScrollInfo info)
            {
                SetChildConstraints(child, info, start - position, length, cache, virtualizing);
            }

            child.Measure(childConstraint);
            position += AlongLength(child.DesiredSize, vertical);
        }
    }

    /// <summary>Tells the group or tree item that hosts the panel how big its items are.</summary>
    /// <param name="info">The host.</param>
    /// <param name="containers">The run of items of the panel.</param>
    /// <param name="parent">The part of the viewport that falls on the panel.</param>
    /// <param name="extent">The length of all the items.</param>
    private void ReportItemSizes(IHierarchicalVirtualizationAndScrollInfo info, ItemContainerRange containers, in ParentViewport parent, double extent)
    {
        var vertical = IsVertical;
        var viewportEnd = parent.Start + parent.Length;
        var inViewport = Math.Max(0, Math.Min(extent, viewportEnd) - Math.Max(0, parent.Start));
        var before = Math.Max(0, Math.Min(extent, parent.Start) - Math.Max(0, parent.Start - parent.Cache.Before));
        var after = Math.Max(0, Math.Min(extent, viewportEnd + parent.Cache.After) - Math.Max(0, viewportEnd));
        var count = containers.SourceCount;
        var inViewportItems = (int)Math.Round(extent <= 0 ? 0 : inViewport / extent * count);
        info.ItemDesiredSizes = new(
            Compose(count, 1, vertical),
            Compose(inViewportItems, 1, vertical),
            Compose(Math.Min(_firstInExtendedViewport, count), 1, vertical),
            Compose(Math.Max(0, count - _firstInExtendedViewport - _extendedViewportCount), 1, vertical),
            Compose(extent, _acrossTotal, vertical),
            Compose(inViewport, _acrossTotal, vertical),
            Compose(before, _acrossTotal, vertical),
            Compose(after, _acrossTotal, vertical));
    }

    /// <summary>Measures a panel that realizes the containers of a run of items on the part of the viewport the hosting group or tree item gave it.</summary>
    /// <param name="containers">The run of items.</param>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <param name="parent">The part of the viewport that falls on the panel.</param>
    /// <param name="info">The group or tree item that hosts the panel.</param>
    /// <returns>The size the panel requires, which counts the items that are not realized with their estimated lengths.</returns>
    private Size MeasureNested(ItemContainerRange containers, Size availableSize, in ParentViewport parent, IHierarchicalVirtualizationAndScrollInfo info)
    {
        var owner = GeneratedItemsOwner!;
        _lengths = containers.Coordinator.Lengths;
        VerifyMode(GetVirtualizationMode(owner));
        var vertical = IsVertical;
        var virtualizing = GetIsVirtualizing(owner);
        _childrenMayVirtualize = virtualizing;
        _viewportLength = parent.Length;
        _viewportShift = parent.Start;
        _hierarchicalCache = parent.Cache;
        _childConstraint = Compose(double.PositiveInfinity, ScrollsAcross(vertical) ? double.PositiveInfinity : AcrossLength(availableSize, vertical), vertical);
        HoldVisualChildrenLayout();
        try
        {
            EnsureChildOrder(containers);
            RealizeNested(containers, owner, parent, virtualizing);
            MeasureRemainingChildren(containers);
            FinishMeasure(containers, owner, virtualizing);
        }
        finally
        {
            ReleaseVisualChildrenLayout(false);
        }

        _alongTotal = _lengths.Distance(containers, 0, containers.SourceCount);
        ReportItemSizes(info, containers, parent, _alongTotal);
        return Compose(_alongTotal, Math.Min(_acrossTotal, AcrossLength(availableSize, vertical)), vertical);
    }

    /// <summary>Realizes the items of a run that the viewport and its cache reach.</summary>
    /// <param name="containers">The run of items.</param>
    /// <param name="owner">The items control.</param>
    /// <param name="parent">The part of the viewport that falls on the panel.</param>
    /// <param name="virtualizing">Whether the panel virtualizes.</param>
    private void RealizeNested(ItemContainerRange containers, ItemsControl owner, in ParentViewport parent, bool virtualizing)
    {
        var (first, count) = virtualizing ? FindNestedInterval(containers, parent) : (0, containers.SourceCount);
        if (virtualizing && GetVirtualizationMode(owner) == VirtualizationMode.Recycling)
        {
            CleanupContainers(containers, first, count, true);
        }

        _firstInExtendedViewport = first;
        _extendedViewportCount = count;
        _firstInViewport = first;
        _firstInViewportStart = _lengths.Distance(containers, 0, first);
        RealizeRange(containers, first, first + count);
    }

    /// <summary>Finds the items of a run that the viewport and its cache reach.</summary>
    /// <param name="containers">The run of items.</param>
    /// <param name="parent">The part of the viewport that falls on the panel.</param>
    /// <returns>The index of the first item and the number of items, which is zero when the viewport and its cache miss the run.</returns>
    private (int First, int Count) FindNestedInterval(ItemContainerRange containers, in ParentViewport parent)
    {
        var low = parent.Start - parent.Cache.Before;
        var high = parent.Start + parent.Length + parent.Cache.After;
        var extent = _lengths.Distance(containers, 0, containers.SourceCount);
        if (containers.SourceCount == 0 || high <= 0 || low >= extent)
        {
            return (0, 0);
        }

        var first = _lengths.ItemAt(containers, Math.Max(0, low), out _);
        var last = _lengths.ItemAt(containers, Math.Min(high, extent), out _);
        return (first, Math.Max(0, last - first + 1));
    }

    /// <summary>Scrolls the group that holds an item into view so that the group realizes the container of the item at the next layout pass.</summary>
    /// <param name="index">The index of the item among the items of the items control.</param>
    private void BringIndexIntoViewGrouped(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        var vertical = IsVertical;
        var children = InternalChildren;
        var start = 0.0;
        for (var position = 0; position < children.Count; position++)
        {
            if (children[position] is GroupItem group && group.TryGetLeafOffset(index, vertical, out var offset, out var length))
            {
                var target = start + offset;
                var along = RevealAlong(index, target - AlongOffset(vertical), target + length - AlongOffset(vertical));
                SetOffsets(vertical, along, vertical ? _metrics.Offset.X : _metrics.Offset.Y);
                GeneratedItemsOwner?.UpdateLayout();
                return;
            }

            start += AlongLength(children[position].DesiredSize, vertical);
        }
    }

    /// <summary>Removes the children that are not realized containers of the run, which stay behind when an item of the run is removed from the items.</summary>
    /// <param name="containers">The run of items.</param>
    private void RemoveUnrealizedChildren(ItemContainerRange containers)
    {
        var children = InternalChildren;
        for (var index = children.Count - 1; index >= 0; index--)
        {
            if (!containers.Contains(children[index]) && !containers.Coordinator.IsRecycled(children[index]))
            {
                children.RemoveAtInternal(index);
            }
        }
    }

    /// <summary>The part of the viewport that falls on a panel hosted by a hierarchical element.</summary>
    /// <param name="Start">The start of the viewport, relative to the start of the items of the panel.</param>
    /// <param name="Length">The length of the viewport along the stack.</param>
    /// <param name="Cache">The cache around the viewport, in pixels.</param>
    private readonly record struct ParentViewport(double Start, double Length, CacheExtent Cache);
}
