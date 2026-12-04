// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Collections.Specialized;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Arranges and scrolls child elements in a single line that is oriented horizontally or vertically.</summary>
/// <remarks>
/// When the panel hosts the items of an items control it realizes the containers of the items in the viewport and its cache through
/// the item container generator, and removes or recycles the others as it scrolls; without a scroll owner, or with
/// <see cref="VirtualizingPanel.IsVirtualizingProperty"/> false, it realizes every item. A panel used directly lays out and scrolls
/// the children it holds. <see cref="VirtualizingPanel.ScrollUnitProperty"/> selects item or pixel offsets.
/// </remarks>
public partial class VirtualizingStackPanel : VirtualizingPanel, IScrollInfo
{
    /// <summary>Identifies the IsVirtualizing attached property.</summary>
    public static new readonly DependencyProperty IsVirtualizingProperty = VirtualizingPanel.IsVirtualizingProperty.AddOwner(typeof(VirtualizingStackPanel));

    /// <summary>Identifies the VirtualizationMode attached property.</summary>
    public static new readonly DependencyProperty VirtualizationModeProperty = VirtualizingPanel.VirtualizationModeProperty.AddOwner(typeof(VirtualizingStackPanel));

    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty = StackPanel.OrientationProperty.AddOwner(
        typeof(VirtualizingStackPanel),
        new FrameworkPropertyMetadata(Orientation.Vertical, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the CleanUpVirtualizedItem routed event.</summary>
    public static readonly RoutedEvent CleanUpVirtualizedItemEvent = EventManager.RegisterRoutedEvent(
        nameof(CleanUpVirtualizedItemEvent),
        RoutingStrategy.Direct,
        typeof(CleanUpVirtualizedItemEventHandler),
        typeof(VirtualizingStackPanel));

    /// <summary>Holds the scrolling state.</summary>
    private readonly ScrollMetrics _metrics = new();

    /// <summary>The total stacking length of the children measured by the last layout pass.</summary>
    private double _alongTotal;

    /// <summary>The largest cross-axis length of the children measured by the last layout pass.</summary>
    private double _acrossTotal;

    /// <summary>Gets or sets the dimension in which child content is arranged.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty)!;
        set => SetValue(OrientationProperty, value);
    }

    /// <inheritdoc/>
    public bool CanHorizontallyScroll
    {
        get => _metrics.CanHorizontallyScroll;
        set
        {
            var changed = _metrics.CanHorizontallyScroll != value;
            _metrics.CanHorizontallyScroll = value;
            InvalidateIf(changed);
        }
    }

    /// <inheritdoc/>
    public bool CanVerticallyScroll
    {
        get => _metrics.CanVerticallyScroll;
        set
        {
            var changed = _metrics.CanVerticallyScroll != value;
            _metrics.CanVerticallyScroll = value;
            InvalidateIf(changed);
        }
    }

    /// <inheritdoc/>
    public double ExtentWidth => GetLayoutRounder().RoundX(_metrics.Extent.Width);

    /// <inheritdoc/>
    public double ExtentHeight => GetLayoutRounder().RoundY(_metrics.Extent.Height);

    /// <inheritdoc/>
    public double ViewportWidth => _metrics.Viewport.Width;

    /// <inheritdoc/>
    public double ViewportHeight => _metrics.Viewport.Height;

    /// <inheritdoc/>
    public double HorizontalOffset => _metrics.Offset.X;

    /// <inheritdoc/>
    public double VerticalOffset => _metrics.Offset.Y;

    /// <inheritdoc/>
    public ScrollViewer ScrollOwner
    {
        get => _metrics.ScrollOwner!;
        set => _metrics.ScrollOwner = value;
    }

    /// <inheritdoc/>
    protected internal override bool HasLogicalOrientation => true;

    /// <inheritdoc/>
    protected internal override Orientation LogicalOrientation => Orientation;

    /// <summary>Gets that the panel scrolls and virtualizes hierarchical content.</summary>
    protected override bool CanHierarchicallyScrollAndVirtualizeCore => true;

    /// <summary>Gets whether offsets along the stacking axis count pixels rather than items.</summary>
    private bool IsPixelBased => IsGroupedVirtualizing || GetScrollUnit(ItemsControl.GetItemsOwner(this) ?? (DependencyObject)this) == ScrollUnit.Pixel;

    /// <summary>Gets whether children stack vertically.</summary>
    private bool IsVertical => Orientation == Orientation.Vertical;

    /// <summary>Adds a handler for the clean-up of a virtualized item.</summary>
    /// <param name="element">The element that listens for the event.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddCleanUpVirtualizedItemHandler(DependencyObject element, CleanUpVirtualizedItemEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);
        (element as UIElement)?.AddHandler(CleanUpVirtualizedItemEvent, handler);
    }

    /// <summary>Removes a handler for the clean-up of a virtualized item.</summary>
    /// <param name="element">The element that listens for the event.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveCleanUpVirtualizedItemHandler(DependencyObject element, CleanUpVirtualizedItemEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);
        (element as UIElement)?.RemoveHandler(CleanUpVirtualizedItemEvent, handler);
    }

    /// <inheritdoc/>
    public virtual void LineUp() => Scroll(true, -1, ScrollStep.Line);

    /// <inheritdoc/>
    public virtual void LineDown() => Scroll(true, 1, ScrollStep.Line);

    /// <inheritdoc/>
    public virtual void LineLeft() => Scroll(false, -1, ScrollStep.Line);

    /// <inheritdoc/>
    public virtual void LineRight() => Scroll(false, 1, ScrollStep.Line);

    /// <inheritdoc/>
    public virtual void PageUp() => Scroll(true, -1, ScrollStep.Page);

    /// <inheritdoc/>
    public virtual void PageDown() => Scroll(true, 1, ScrollStep.Page);

    /// <inheritdoc/>
    public virtual void PageLeft() => Scroll(false, -1, ScrollStep.Page);

    /// <inheritdoc/>
    public virtual void PageRight() => Scroll(false, 1, ScrollStep.Page);

    /// <inheritdoc/>
    public virtual void MouseWheelUp() => Scroll(true, -1, ScrollStep.Wheel);

    /// <inheritdoc/>
    public virtual void MouseWheelDown() => Scroll(true, 1, ScrollStep.Wheel);

    /// <inheritdoc/>
    public virtual void MouseWheelLeft() => Scroll(false, -1, ScrollStep.Wheel);

    /// <inheritdoc/>
    public virtual void MouseWheelRight() => Scroll(false, 1, ScrollStep.Wheel);

    /// <inheritdoc/>
    public void SetHorizontalOffset(double offset) =>
        OnOffsetChanged(_metrics.SetHorizontal(NormalizeOffset(BoundInfinity(ScrollMetrics.ValidateInputOffset(offset, nameof(offset)), false), !IsVertical)));

    /// <inheritdoc/>
    public void SetVerticalOffset(double offset) =>
        OnOffsetChanged(_metrics.SetVertical(NormalizeOffset(BoundInfinity(ScrollMetrics.ValidateInputOffset(offset, nameof(offset)), true), IsVertical)));

    /// <inheritdoc/>
    public Rect MakeVisible(Visual visual, Rect rectangle)
    {
        var child = visual is null || rectangle.IsEmpty ? null : FindChild(visual);
        if (child is null)
        {
            return Rect.Empty;
        }

        var vertical = IsVertical;
        var origin = ScrollMetrics.OffsetWithin(child, visual!);
        var target = new Rect(rectangle.X + origin.X, rectangle.Y + origin.Y, rectangle.Width, rectangle.Height);
        var (index, start) = LocateChild(child, vertical);
        if (index < 0)
        {
            return Rect.Empty;
        }

        var along = RevealAlong(index, start + (vertical ? target.Top : target.Left), start + (vertical ? target.Bottom : target.Right));
        SetOffsets(vertical, along, RevealAcross(target, vertical));

        return Rect.Intersect(rectangle, new(0, 0, visual!.Bounds.Width, visual.Bounds.Height));
    }

    /// <summary>Brings the child at an index into view.</summary>
    /// <param name="index">The index of the item to reveal.</param>
    protected internal override void BringIndexIntoView(int index)
    {
        if (TryGetRange(out var containers))
        {
            BringIndexIntoViewOnDemand(containers, index);
            return;
        }

        if (IsGroupedVirtualizing)
        {
            BringIndexIntoViewGrouped(index);
            return;
        }

        var children = InternalChildren;
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Math.Max(children.Count, ItemsControl.GetItemsOwner(this)?.Items.Count ?? 0));
        if (index >= children.Count)
        {
            return;
        }

        var vertical = IsVertical;
        var start = LengthBefore(children, index, vertical);
        var along = RevealAlong(index, start - AlongOffset(vertical), start + AlongLength(children[index].DesiredSize, vertical) - AlongOffset(vertical));
        SetOffsets(vertical, along, vertical ? _metrics.Offset.X : _metrics.Offset.Y);
    }

    /// <summary>Gets the logical offset of a child from the start of the stack.</summary>
    /// <param name="child">The child to locate.</param>
    /// <returns>The index of the child in item units, or the pixel offset of its start in pixel units.</returns>
    protected override double GetItemOffsetCore(UIElement child)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (TryGetRange(out var containers))
        {
            var itemIndex = containers.IndexFromContainer(child);
            ArgumentOutOfRangeException.ThrowIfNegative(itemIndex, nameof(child));
            return IsPixelBased ? _lengths.Distance(containers, 0, itemIndex) : itemIndex;
        }

        var children = InternalChildren;
        var index = children.IndexOf(child);
        ArgumentOutOfRangeException.ThrowIfNegative(index, nameof(child));
        return IsPixelBased ? LengthBefore(children, index, IsVertical) : index;
    }

    /// <summary>Raises the event that reports a virtualized item has been cleaned up.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnCleanUpVirtualizedItem(CleanUpVirtualizedItemEventArgs e) => ItemsControl.GetItemsOwner(this)?.RaiseEvent(e);

    /// <summary>Responds to a change in the size of the viewport.</summary>
    /// <param name="oldViewportSize">The previous viewport size.</param>
    /// <param name="newViewportSize">The new viewport size.</param>
    protected virtual void OnViewportSizeChanged(Size oldViewportSize, Size newViewportSize)
    {
    }

    /// <summary>Responds to a change in the offset of the viewport.</summary>
    /// <param name="oldViewportOffset">The previous viewport offset.</param>
    /// <param name="newViewportOffset">The new viewport offset.</param>
    protected virtual void OnViewportOffsetChanged(Vector oldViewportOffset, Vector newViewportOffset)
    {
    }

    /// <summary>Measures the children without bounding the stacking axis and publishes the scroll metrics.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size required by the children, bounded by the availableSize when the panel scrolls.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (TryGetRange(out var containers))
        {
            return MeasureOnDemand(containers, availableSize);
        }

        var vertical = IsVertical;
        var children = InternalChildren;
        var childConstraint = Compose(
            double.PositiveInfinity,
            ScrollsAcross(vertical) ? double.PositiveInfinity : AcrossLength(availableSize, vertical),
            vertical);
        if (IsGroupedVirtualizing)
        {
            MeasureGroups(children, childConstraint, availableSize, vertical);
        }
        else
        {
            for (var index = 0; index < children.Count; index++)
            {
                children[index].Measure(childConstraint);
            }
        }

        Refresh(availableSize, vertical);
        var along = ScrollsAlong(vertical) ? Math.Min(_alongTotal, AlongLength(availableSize, vertical)) : _alongTotal;
        return Compose(along, Math.Min(_acrossTotal, AcrossLength(availableSize, vertical)), vertical);
    }

    /// <summary>Arranges the children in a line, shifted by the scroll offsets.</summary>
    /// <param name="finalSize">The space assigned to the panel.</param>
    /// <returns>The size used by the panel.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (TryGetRange(out var containers))
        {
            ArrangeOnDemand(containers, finalSize);
            return finalSize;
        }

        var vertical = IsVertical;
        var children = InternalChildren;
        Refresh(finalSize, vertical);
        var acrossOffset = vertical ? _metrics.Offset.X : _metrics.Offset.Y;
        var acrossLength = Math.Max(AcrossLength(finalSize, vertical), _acrossTotal);
        var position = -(IsPixelBased ? AlongOffset(vertical) : LengthBefore(children, (int)AlongOffset(vertical), vertical));
        for (var index = 0; index < children.Count; index++)
        {
            var length = AlongLength(children[index].DesiredSize, vertical);
            children[index].Arrange(vertical
                ? new(-acrossOffset, position, acrossLength, length)
                : new(position, -acrossOffset, length, acrossLength));
            position += length;
        }

        return finalSize;
    }

    /// <summary>Responds to a change in the items of the hosting items control.</summary>
    /// <param name="sender">The generator that raised the change.</param>
    /// <param name="args">The change description.</param>
    protected override void OnItemsChanged(object sender, ItemsChangedEventArgs args)
    {
        base.OnItemsChanged(sender, args);
        if (args.Action == NotifyCollectionChangedAction.Reset)
        {
            _lengths.Clear();
        }

        InvalidateMeasure();
    }

    /// <summary>Gets whether a change to the items collection affects layout.</summary>
    /// <param name="areItemChangesLocal">Whether the change is a direct change to this panel's children.</param>
    /// <param name="args">The change description.</param>
    /// <returns>False when a virtualizing panel replaces only items that have no realized container.</returns>
    protected override bool ShouldItemsChangeAffectLayoutCore(bool areItemChangesLocal, ItemsChangedEventArgs args) =>
        !(GetIsVirtualizing(this) && areItemChangesLocal && args.Action == NotifyCollectionChangedAction.Replace && args.ItemUICount == 0);

    /// <summary>Responds to the base panel clearing its children.</summary>
    protected override void OnClearChildren()
    {
        base.OnClearChildren();
        _alongTotal = 0;
        _acrossTotal = 0;
        InvalidateMeasure();
    }

    /// <summary>Selects the span of a stack axis from a size.</summary>
    /// <param name="size">The size to read.</param>
    /// <param name="vertical">Whether the stacking axis is vertical.</param>
    /// <returns>The length along the stacking axis.</returns>
    private static double AlongLength(Size size, bool vertical) => vertical ? size.Height : size.Width;

    /// <summary>Selects the span across the stack axis from a size.</summary>
    /// <param name="size">The size to read.</param>
    /// <param name="vertical">Whether the stacking axis is vertical.</param>
    /// <returns>The length across the stacking axis.</returns>
    private static double AcrossLength(Size size, bool vertical) => vertical ? size.Width : size.Height;

    /// <summary>Builds a size from stack-axis lengths.</summary>
    /// <param name="along">The length along the stacking axis.</param>
    /// <param name="across">The length across the stacking axis.</param>
    /// <param name="vertical">Whether the stacking axis is vertical.</param>
    /// <returns>The composed size.</returns>
    private static Size Compose(double along, double across, bool vertical) => vertical ? new(across, along) : new(along, across);

    /// <summary>Sums the stacking lengths of the children before an index.</summary>
    /// <param name="children">The children.</param>
    /// <param name="count">The number of leading children to sum.</param>
    /// <param name="vertical">Whether the stacking axis is vertical.</param>
    /// <returns>The accumulated length.</returns>
    private static double LengthBefore(UIElementCollection children, int count, bool vertical)
    {
        var total = 0.0;
        var limit = Math.Min(count, children.Count);
        for (var index = 0; index < limit; index++)
        {
            total += AlongLength(children[index].DesiredSize, vertical);
        }

        return total;
    }

    /// <summary>Counts the children that fit in a span starting at an index.</summary>
    /// <param name="children">The children.</param>
    /// <param name="first">The index of the first visible child.</param>
    /// <param name="available">The available stacking length.</param>
    /// <param name="vertical">Whether the stacking axis is vertical.</param>
    /// <returns>The number of fully visible children, at least one when any exist.</returns>
    private static double ItemsInViewport(UIElementCollection children, int first, double available, bool vertical)
    {
        var used = 0.0;
        var count = 0;
        for (var index = first; index < children.Count; index++)
        {
            var length = AlongLength(children[index].DesiredSize, vertical);
            if (count > 0 && used + length > available)
            {
                break;
            }

            used += length;
            count++;
        }

        return Math.Max(count, children.Count > 0 ? 1 : 0);
    }

    /// <summary>Counts the children that fit in a span ending at the last child.</summary>
    /// <param name="children">The children.</param>
    /// <param name="available">The available stacking length.</param>
    /// <param name="vertical">Whether the stacking axis is vertical.</param>
    /// <returns>The number of trailing children that fit, at least one when any exist.</returns>
    private static int TailItems(UIElementCollection children, double available, bool vertical)
    {
        var used = 0.0;
        var count = 0;
        for (var index = children.Count - 1; index >= 0; index--)
        {
            used += AlongLength(children[index].DesiredSize, vertical);
            if (count > 0 && used > available)
            {
                break;
            }

            count++;
        }

        return count;
    }

    /// <summary>Finds the direct child that contains a visual.</summary>
    /// <param name="visual">The descendant visual.</param>
    /// <returns>The child, or null when the visual is not a descendant.</returns>
    private UIElement? FindChild(Visual visual)
    {
        for (var current = visual; current is not null; current = current.ParentVisual)
        {
            if (ReferenceEquals(current.ParentVisual, this))
            {
                return current as UIElement;
            }
        }

        return null;
    }

    /// <summary>Gets whether the stacking axis scrolls.</summary>
    /// <param name="vertical">Whether the stacking axis is vertical.</param>
    /// <returns>True when scrolling along the stacking axis is enabled.</returns>
    private bool ScrollsAlong(bool vertical) => vertical ? _metrics.CanVerticallyScroll : _metrics.CanHorizontallyScroll;

    /// <summary>Gets whether the axis across the stack scrolls.</summary>
    /// <param name="vertical">Whether the stacking axis is vertical.</param>
    /// <returns>True when scrolling across the stacking axis is enabled.</returns>
    private bool ScrollsAcross(bool vertical) => vertical ? _metrics.CanHorizontallyScroll : _metrics.CanVerticallyScroll;

    /// <summary>Gets the offset along the stacking axis.</summary>
    /// <param name="vertical">Whether the stacking axis is vertical.</param>
    /// <returns>The offset in the units of the scroll unit.</returns>
    private double AlongOffset(bool vertical) => vertical ? _metrics.Offset.Y : _metrics.Offset.X;

    /// <summary>Replaces an infinite offset, which scrolls to the end, by the last offset that the extent and the viewport allow, or by the largest finite offset before the first measure.</summary>
    /// <param name="offset">The validated offset.</param>
    /// <param name="vertical">Whether the offset is on the vertical axis.</param>
    /// <returns>The offset, finite when it was infinite.</returns>
    private double BoundInfinity(double offset, bool vertical)
    {
        if (!double.IsPositiveInfinity(offset))
        {
            return offset;
        }

        var extent = vertical ? _metrics.Extent.Height : _metrics.Extent.Width;
        var viewport = vertical ? _metrics.Viewport.Height : _metrics.Viewport.Width;
        return extent > 0 ? ScrollMetrics.CoerceOffset(offset, extent, viewport) : double.MaxValue;
    }

    /// <summary>Rounds an offset down to an item boundary on the stacking axis in item units.</summary>
    /// <param name="offset">The validated offset.</param>
    /// <param name="alongAxis">Whether the offset is on the stacking axis.</param>
    /// <returns>The normalized offset.</returns>
    private double NormalizeOffset(double offset, bool alongAxis) => alongAxis && !IsPixelBased ? Math.Floor(offset) : offset;

    /// <summary>Computes the stacking offset that reveals a child or an interval inside it.</summary>
    /// <param name="index">The index of the child.</param>
    /// <param name="start">The interval start along the stack relative to the viewport start, used in pixel units.</param>
    /// <param name="end">The interval end along the stack relative to the viewport start, used in pixel units.</param>
    /// <returns>The new offset along the stacking axis.</returns>
    private double RevealAlong(int index, double start, double end)
    {
        var vertical = IsVertical;
        var offset = AlongOffset(vertical);
        var viewport = AlongLength(_metrics.Viewport, vertical);
        if (IsPixelBased)
        {
            return ScrollMetrics.ComputeMinimalOffset(offset, start, end, viewport);
        }

        return index < offset ? index : Math.Max(offset, index - viewport + 1);
    }

    /// <summary>Applies new offsets in stacking and cross-axis terms.</summary>
    /// <param name="vertical">Whether the stacking axis is vertical.</param>
    /// <param name="along">The offset along the stacking axis.</param>
    /// <param name="across">The offset across the stacking axis.</param>
    private void SetOffsets(bool vertical, double along, double across)
    {
        SetHorizontalOffset(vertical ? across : along);
        SetVerticalOffset(vertical ? along : across);
    }

    /// <summary>Invalidates measure when a value changed.</summary>
    /// <param name="changed">Whether a value changed.</param>
    private void InvalidateIf(bool changed)
    {
        if (!changed)
        {
            return;
        }

        InvalidateMeasure();
    }

    /// <summary>Measures again and tells the scroll owner after an offset changed, as WPF does.</summary>
    /// <param name="changed">Whether the offset changed.</param>
    private void OnOffsetChanged(bool changed)
    {
        InvalidateIf(changed);
        if (!changed)
        {
            return;
        }

        _metrics.ScrollOwner?.InvalidateScrollInfo();
    }

    /// <summary>Gets the size of one scroll step.</summary>
    /// <param name="verticalAxis">Whether the step scrolls the vertical axis.</param>
    /// <param name="kind">The kind of step.</param>
    /// <returns>The step in the units of that axis.</returns>
    private double StepSize(bool verticalAxis, ScrollStep kind)
    {
        if (kind == ScrollStep.Page)
        {
            return verticalAxis ? _metrics.Viewport.Height : _metrics.Viewport.Width;
        }

        var itemAxis = !IsPixelBased && verticalAxis == IsVertical;
        if (kind == ScrollStep.Line)
        {
            return itemAxis ? 1 : ScrollMetrics.LineDelta;
        }

        return itemAxis ? ScrollMetrics.WheelItems : ScrollMetrics.WheelDelta;
    }

    /// <summary>Scrolls one step in a direction.</summary>
    /// <param name="verticalAxis">Whether to scroll the vertical axis.</param>
    /// <param name="sign">The direction, negative toward the start.</param>
    /// <param name="kind">The kind of step.</param>
    private void Scroll(bool verticalAxis, double sign, ScrollStep kind)
    {
        var delta = sign * StepSize(verticalAxis, kind);
        if (verticalAxis)
        {
            SetVerticalOffset(_metrics.Offset.Y + delta);
        }
        else
        {
            SetHorizontalOffset(_metrics.Offset.X + delta);
        }
    }

    /// <summary>Recomputes extent, viewport and offsets from the measured children and reports changes.</summary>
    /// <param name="available">The space available to the panel.</param>
    /// <param name="vertical">Whether the stacking axis is vertical.</param>
    private void Refresh(Size available, bool vertical)
    {
        var children = InternalChildren;
        _alongTotal = LengthBefore(children, children.Count, vertical);
        _acrossTotal = 0;
        for (var index = 0; index < children.Count; index++)
        {
            _acrossTotal = Math.Max(_acrossTotal, AcrossLength(children[index].DesiredSize, vertical));
        }

        var availableAlong = AlongLength(available, vertical);
        var extentAlong = IsPixelBased ? _alongTotal : children.Count;
        var viewportAlong = ViewportAlong(children, extentAlong, availableAlong, vertical);
        var availableAcross = AcrossLength(available, vertical);
        var viewportAcross = ScrollsAcross(vertical) && !double.IsInfinity(availableAcross) ? availableAcross : _acrossTotal;
        PublishMetrics(Compose(extentAlong, _acrossTotal, vertical), Compose(viewportAlong, viewportAcross, vertical));
    }

    /// <summary>Computes the offset across the stacking axis that reveals a rectangle.</summary>
    /// <param name="target">The rectangle in the coordinates of the child.</param>
    /// <param name="vertical">Whether the stacking axis is vertical.</param>
    /// <returns>The new cross-axis offset.</returns>
    private double RevealAcross(Rect target, bool vertical)
    {
        var offset = vertical ? _metrics.Offset.X : _metrics.Offset.Y;
        return ScrollMetrics.ComputeMinimalOffset(
            offset,
            (vertical ? target.Left : target.Top) - offset,
            (vertical ? target.Right : target.Bottom) - offset,
            vertical ? _metrics.Viewport.Width : _metrics.Viewport.Height);
    }

    /// <summary>Computes the viewport length along the stacking axis.</summary>
    /// <param name="children">The children.</param>
    /// <param name="extentAlong">The extent along the stacking axis.</param>
    /// <param name="availableAlong">The available length along the stacking axis.</param>
    /// <param name="vertical">Whether the stacking axis is vertical.</param>
    /// <returns>The viewport length.</returns>
    private double ViewportAlong(UIElementCollection children, double extentAlong, double availableAlong, bool vertical)
    {
        if (!ScrollsAlong(vertical) || double.IsInfinity(availableAlong))
        {
            return extentAlong;
        }

        if (IsPixelBased)
        {
            return availableAlong;
        }

        var first = (int)Math.Min(Math.Floor(AlongOffset(vertical)), Math.Max(0, children.Count - 1));
        var tailFirst = Math.Max(0, children.Count - TailItems(children, availableAlong, vertical));
        return Math.Max(ItemsInViewport(children, first, availableAlong, vertical), ItemsInViewport(children, tailFirst, availableAlong, vertical));
    }

    /// <summary>Publishes new extent and viewport sizes, keeping the offsets in range, and reports the changes.</summary>
    /// <param name="extent">The extent.</param>
    /// <param name="viewport">The viewport.</param>
    /// <param name="previousOffset">The offset before the layout pass that moved it, or null to compare with the current offset.</param>
    private void PublishMetrics(Size extent, Size viewport, Vector? previousOffset = null)
    {
        var oldViewport = _metrics.Viewport;
        var oldOffset = previousOffset ?? _metrics.Offset;
        var changed = _metrics.Update(extent, viewport);
        NotifyChanges(changed || oldOffset != _metrics.Offset, oldViewport, oldOffset);
    }

    /// <summary>Raises the viewport change notifications.</summary>
    /// <param name="changed">Whether the metrics changed.</param>
    /// <param name="oldViewport">The previous viewport.</param>
    /// <param name="oldOffset">The previous offset.</param>
    private void NotifyChanges(bool changed, Size oldViewport, Vector oldOffset)
    {
        if (!changed)
        {
            return;
        }

        OnViewportSizeChanged(oldViewport, _metrics.Viewport);
        OnViewportOffsetChanged(oldOffset, _metrics.Offset);
        _metrics.ScrollOwner?.InvalidateScrollInfo();
    }
}
