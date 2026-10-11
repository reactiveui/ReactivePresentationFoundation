// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/ScrollContentPresenter.cs.
using System.ComponentModel;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>
/// Presents the content of a scroll viewer in its template and scrolls it. The presenter is the scrolling component of its viewer, unless
/// <see cref="CanContentScroll"/> is set and the content, or the panel that hosts the items of an items presenter, scrolls itself.
/// </summary>
public sealed class ScrollContentPresenter : ContentPresenter, IScrollInfo
{
    /// <summary>Identifies the <see cref="CanContentScroll"/> dependency property.</summary>
    public static readonly DependencyProperty CanContentScrollProperty = ScrollViewer.CanContentScrollProperty.AddOwner(
        typeof(ScrollContentPresenter),
        new FrameworkPropertyMetadata(false));

    /// <summary>The layer that adorners of the presented content use, which the presenter clips with the content.</summary>
    private readonly System.Windows.Documents.AdornerLayer _adornerLayer = new();

    /// <summary>The scrolling component of the viewer: this presenter, the content, or the items host; null outside a scroll viewer.</summary>
    private IScrollInfo? _scrollInfo;

    /// <summary>The scrolling state, while this presenter is the scrolling component.</summary>
    private ScrollData? _scrollData;

    /// <summary>Initializes a new instance of the <see cref="ScrollContentPresenter"/> class.</summary>
    public ScrollContentPresenter() => ClipToBounds = true;

    /// <summary>Gets the adorner layer of the presenter, on which the adorners of the presented content are drawn under the clip of the presenter.</summary>
    public System.Windows.Documents.AdornerLayer AdornerLayer => _adornerLayer;

    /// <summary>Gets or sets a value indicating whether the content scrolls itself, when it implements <see cref="IScrollInfo"/>.</summary>
    public bool CanContentScroll
    {
        get => (bool)GetValue(CanContentScrollProperty)!;
        set => SetValue(CanContentScrollProperty, value);
    }

    /// <inheritdoc/>
    public bool CanHorizontallyScroll
    {
        get => IsScrollClient && EnsureScrollData().CanHorizontallyScroll;
        set
        {
            if (!IsScrollClient || EnsureScrollData().CanHorizontallyScroll == value)
            {
                return;
            }

            EnsureScrollData().CanHorizontallyScroll = value;
            InvalidateMeasure();
        }
    }

    /// <inheritdoc/>
    public bool CanVerticallyScroll
    {
        get => IsScrollClient && EnsureScrollData().CanVerticallyScroll;
        set
        {
            if (!IsScrollClient || EnsureScrollData().CanVerticallyScroll == value)
            {
                return;
            }

            EnsureScrollData().CanVerticallyScroll = value;
            InvalidateMeasure();
        }
    }

    /// <inheritdoc/>
    public double ExtentWidth => IsScrollClient ? EnsureScrollData().Extent.Width : 0;

    /// <inheritdoc/>
    public double ExtentHeight => IsScrollClient ? EnsureScrollData().Extent.Height : 0;

    /// <inheritdoc/>
    public double ViewportWidth => IsScrollClient ? EnsureScrollData().Viewport.Width : 0;

    /// <inheritdoc/>
    public double ViewportHeight => IsScrollClient ? EnsureScrollData().Viewport.Height : 0;

    /// <inheritdoc/>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double HorizontalOffset => IsScrollClient ? EnsureScrollData().ComputedOffset.X : 0;

    /// <inheritdoc/>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double VerticalOffset => IsScrollClient ? EnsureScrollData().ComputedOffset.Y : 0;

    /// <inheritdoc/>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ScrollViewer ScrollOwner
    {
        get => IsScrollClient ? EnsureScrollData().ScrollOwner! : null!;
        set
        {
            if (!IsScrollClient)
            {
                return;
            }

            EnsureScrollData().ScrollOwner = value;
        }
    }

    /// <summary>Gets a value indicating whether this presenter is the scrolling component of its viewer.</summary>
    private bool IsScrollClient => ReferenceEquals(_scrollInfo, this);

    /// <inheritdoc/>
    public void LineUp() => ScrollVertically(VerticalOffset - ScrollViewer.ScrollLineDelta);

    /// <inheritdoc/>
    public void LineDown() => ScrollVertically(VerticalOffset + ScrollViewer.ScrollLineDelta);

    /// <inheritdoc/>
    public void LineLeft() => ScrollHorizontally(HorizontalOffset - ScrollViewer.ScrollLineDelta);

    /// <inheritdoc/>
    public void LineRight() => ScrollHorizontally(HorizontalOffset + ScrollViewer.ScrollLineDelta);

    /// <inheritdoc/>
    public void PageUp() => ScrollVertically(VerticalOffset - ViewportHeight);

    /// <inheritdoc/>
    public void PageDown() => ScrollVertically(VerticalOffset + ViewportHeight);

    /// <inheritdoc/>
    public void PageLeft() => ScrollHorizontally(HorizontalOffset - ViewportWidth);

    /// <inheritdoc/>
    public void PageRight() => ScrollHorizontally(HorizontalOffset + ViewportWidth);

    /// <inheritdoc/>
    public void MouseWheelUp() => ScrollVertically(VerticalOffset - ScrollViewer.MouseWheelDelta);

    /// <inheritdoc/>
    public void MouseWheelDown() => ScrollVertically(VerticalOffset + ScrollViewer.MouseWheelDelta);

    /// <inheritdoc/>
    public void MouseWheelLeft() => ScrollHorizontally(HorizontalOffset - ScrollViewer.MouseWheelDelta);

    /// <inheritdoc/>
    public void MouseWheelRight() => ScrollHorizontally(HorizontalOffset + ScrollViewer.MouseWheelDelta);

    /// <inheritdoc/>
    public void SetHorizontalOffset(double offset)
    {
        if (!IsScrollClient)
        {
            return;
        }

        var newValue = ValidateInputOffset(offset, nameof(HorizontalOffset));
        var data = EnsureScrollData();
        if (ScrollDoubleUtil.AreClose(data.Offset.X, newValue))
        {
            return;
        }

        data.Offset = new(newValue, data.Offset.Y);
        InvalidateArrange();
    }

    /// <inheritdoc/>
    public void SetVerticalOffset(double offset)
    {
        if (!IsScrollClient)
        {
            return;
        }

        var newValue = ValidateInputOffset(offset, nameof(VerticalOffset));
        var data = EnsureScrollData();
        if (ScrollDoubleUtil.AreClose(data.Offset.Y, newValue))
        {
            return;
        }

        data.Offset = new(data.Offset.X, newValue);
        InvalidateArrange();
    }

    /// <inheritdoc/>
    public Rect MakeVisible(Visual visual, Rect rectangle) => MakeVisible(visual, rectangle, true);

    /// <summary>Checks an offset passed to a scrolling method: NaN is refused and a negative offset becomes zero.</summary>
    /// <param name="offset">The offset.</param>
    /// <param name="parameterName">The name of the parameter, for the exception.</param>
    /// <returns>The offset, not below zero.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The offset is NaN.</exception>
    internal static double ValidateInputOffset(double offset, string parameterName)
    {
        if (double.IsNaN(offset))
        {
            throw new ArgumentOutOfRangeException(parameterName, $"'{parameterName}' parameter value cannot be NaN.");
        }

        return Math.Max(0, offset);
    }

    /// <summary>Computes the offset of a viewport that shows a child with the least scrolling.</summary>
    /// <param name="topView">The start of the viewport.</param>
    /// <param name="bottomView">The end of the viewport.</param>
    /// <param name="topChild">The start of the child.</param>
    /// <param name="bottomChild">The end of the child.</param>
    /// <returns>The new start of the viewport.</returns>
    internal static double ComputeScrollOffsetWithMinimalScroll(double topView, double bottomView, double topChild, double bottomChild)
    {
        var alignTop = false;
        var alignBottom = false;
        return ComputeScrollOffsetWithMinimalScroll(topView, bottomView, topChild, bottomChild, ref alignTop, ref alignBottom);
    }

    /// <summary>
    /// Computes the offset of a viewport that shows a child with the least scrolling: a child above the viewport, or below it and larger
    /// than it, is aligned to the start; a child otherwise outside it is aligned to the end.
    /// </summary>
    /// <param name="topView">The start of the viewport.</param>
    /// <param name="bottomView">The end of the viewport.</param>
    /// <param name="topChild">The start of the child.</param>
    /// <param name="bottomChild">The end of the child.</param>
    /// <param name="alignTop">Whether to align to the start; set when the start was chosen.</param>
    /// <param name="alignBottom">Whether to align to the end; set when the end was chosen.</param>
    /// <returns>The new start of the viewport.</returns>
    internal static double ComputeScrollOffsetWithMinimalScroll(double topView, double bottomView, double topChild, double bottomChild, ref bool alignTop, ref bool alignBottom)
    {
        var (above, below) = LiesOutside(topView, bottomView, topChild, bottomChild);
        var larger = bottomChild - topChild > bottomView - topView;
        if (alignTop || (larger ? below : above))
        {
            alignTop = true;
            return topChild;
        }

        if (above || below || alignBottom)
        {
            alignBottom = true;
            return bottomChild - (bottomView - topView);
        }

        return topView;
    }

    /// <summary>Limits an offset to the range the extent and the viewport leave.</summary>
    /// <param name="offset">The offset.</param>
    /// <param name="extent">The extent.</param>
    /// <param name="viewport">The viewport.</param>
    /// <returns>The offset, from zero to the extent less the viewport.</returns>
    internal static double CoerceOffset(double offset, double extent, double viewport)
    {
        if (offset > extent - viewport)
        {
            offset = extent - viewport;
        }

        return offset < 0 ? 0 : offset;
    }

    /// <summary>
    /// Scrolls so that a rectangle of a descendant is visible, with the least scrolling, and returns the part of it that is visible, in the
    /// coordinates of this presenter.
    /// </summary>
    /// <param name="visual">The descendant.</param>
    /// <param name="rectangle">The rectangle, in the coordinates of the descendant.</param>
    /// <param name="throwOnError">Whether an empty visible part is returned as an empty rectangle as it is.</param>
    /// <returns>The visible part of the rectangle; empty when the visual is not a descendant.</returns>
    internal Rect MakeVisible(Visual? visual, Rect rectangle, bool throwOnError)
    {
        if (rectangle.IsEmpty || visual is null || ReferenceEquals(visual, this) || !IsAncestorOf(visual))
        {
            return Rect.Empty;
        }

        var origin = ScrollMetrics.OffsetWithin(this, visual);
        rectangle = new(rectangle.X + origin.X, rectangle.Y + origin.Y, rectangle.Width, rectangle.Height);
        if (!IsScrollClient || (!throwOnError && rectangle.IsEmpty))
        {
            return rectangle;
        }

        var viewport = new Rect(HorizontalOffset, VerticalOffset, ViewportWidth, ViewportHeight);
        rectangle.X += viewport.X;
        rectangle.Y += viewport.Y;
        var minX = ComputeScrollOffsetWithMinimalScroll(viewport.Left, viewport.Right, rectangle.Left, rectangle.Right);
        var minY = ComputeScrollOffsetWithMinimalScroll(viewport.Top, viewport.Bottom, rectangle.Top, rectangle.Bottom);
        SetHorizontalOffset(minX);
        SetVerticalOffset(minY);
        viewport.X = minX;
        viewport.Y = minY;
        rectangle.Intersect(viewport);
        if (throwOnError || !rectangle.IsEmpty)
        {
            rectangle.X -= viewport.X;
            rectangle.Y -= viewport.Y;
        }

        return rectangle;
    }

    /// <summary>Measures the content, without a limit along each axis the presenter scrolls, and records its extent and viewport.</summary>
    /// <param name="availableSize">The space available to the presenter.</param>
    /// <returns>The size of the content, within the available space.</returns>
    internal override Size MeasureControlContent(Size availableSize)
    {
        HookupScrollingComponents();
        Size desiredSize;
        if (_scrollData is { } data && IsScrollClient)
        {
            desiredSize = base.MeasureControlContent(new(
                data.CanHorizontallyScroll ? double.PositiveInfinity : availableSize.Width,
                data.CanVerticallyScroll ? double.PositiveInfinity : availableSize.Height));
            VerifyScrollData(availableSize, desiredSize);
        }
        else
        {
            desiredSize = base.MeasureControlContent(availableSize);
        }

        EnsureAdornerLayer();
        if (_adornerLayer.ParentVisual is not null)
        {
            // The layer is as large as the surface of the presenter and does not add to its size.
            _adornerLayer.Measure(availableSize);
        }

        return new(Math.Min(availableSize.Width, desiredSize.Width), Math.Min(availableSize.Height, desiredSize.Height));
    }

    /// <summary>Arranges the content at least as large as the presenter, moved by the offsets while the presenter scrolls it.</summary>
    /// <param name="finalSize">The space assigned to the presenter.</param>
    /// <returns>The same size.</returns>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        var arranged = ArrangeScrolledContent(finalSize);
        EnsureAdornerLayer();
        if (_adornerLayer.ParentVisual is not null)
        {
            _adornerLayer.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
        }

        return arranged;
    }

    /// <summary>
    /// Finds the scrolling component in the template of a scroll viewer and hands it to the viewer, as WPF does when the template of the
    /// presenter is applied: the content or the items host when <see cref="CanContentScroll"/> is set and it scrolls itself, otherwise
    /// this presenter. Outside a scroll viewer the presenter scrolls nothing. RPF looks again at each measure, because the items host of
    /// an items presenter appears after its first measure.
    /// </summary>
    internal void HookupScrollingComponents()
    {
        if (TemplatedParent is ScrollViewer scrollContainer)
        {
            HookupScrollingComponents(scrollContainer, FindContentScrollInfo(scrollContainer) ?? this);
            return;
        }

        if (_scrollInfo is null)
        {
            return;
        }

        if (_scrollInfo.ScrollOwner is { } owner)
        {
            owner.ScrollInfo = null;
        }

        _scrollInfo.ScrollOwner = null!;
        _scrollInfo = null;
        _scrollData = null;
    }

    /// <summary>Hooks the scrolling component up again when the content scrolling preference changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != CanContentScrollProperty || _scrollInfo is null)
        {
            return;
        }

        HookupScrollingComponents();
        InvalidateMeasure();
    }

    /// <summary>Tells whether a child lies partly above the viewport, or partly below it.</summary>
    /// <param name="topView">The start of the viewport.</param>
    /// <param name="bottomView">The end of the viewport.</param>
    /// <param name="topChild">The start of the child.</param>
    /// <param name="bottomChild">The end of the child.</param>
    /// <returns>Whether the child starts and ends above the viewport, and whether it starts and ends below it.</returns>
    private static (bool Above, bool Below) LiesOutside(double topView, double bottomView, double topChild, double bottomChild) =>
        (ScrollDoubleUtil.LessThan(topChild, topView) && ScrollDoubleUtil.LessThan(bottomChild, bottomView),
            ScrollDoubleUtil.GreaterThan(bottomChild, bottomView) && ScrollDoubleUtil.GreaterThan(topChild, topView));

    /// <summary>Finds the panel that hosts the items of an items presenter, when that panel scrolls itself.</summary>
    /// <param name="presenter">The items presenter, or null.</param>
    /// <returns>The panel, or null.</returns>
    private static IScrollInfo? FindItemsHost(ItemsPresenter? presenter)
    {
        if (presenter is null)
        {
            return null;
        }

        _ = presenter.ApplyTemplate();
        return VisualTreeHelper.GetChildrenCount(presenter) > 0 ? VisualTreeHelper.GetChild(presenter, 0) as IScrollInfo : null;
    }

    /// <summary>Computes the offsets the content is shown at, inside the scrollable range.</summary>
    /// <param name="data">The scrolling state.</param>
    /// <returns>Whether the computed offsets did not change.</returns>
    private static bool CoerceOffsets(ScrollData data)
    {
        var computedOffset = new Vector(
            CoerceOffset(data.Offset.X, data.Extent.Width, data.Viewport.Width),
            CoerceOffset(data.Offset.Y, data.Extent.Height, data.Viewport.Height));
        var valid = ScrollDoubleUtil.AreClose(data.ComputedOffset, computedOffset);
        data.ComputedOffset = computedOffset;
        return valid;
    }

    /// <summary>Makes a scrolling component the one of a scroll viewer, releasing the previous one.</summary>
    /// <param name="scrollContainer">The scroll viewer.</param>
    /// <param name="scrollInfo">The scrolling component.</param>
    private void HookupScrollingComponents(ScrollViewer scrollContainer, IScrollInfo scrollInfo)
    {
        if (ReferenceEquals(scrollInfo, _scrollInfo) && ReferenceEquals(scrollContainer.ScrollInfo, scrollInfo))
        {
            return;
        }

        if (!ReferenceEquals(scrollInfo, _scrollInfo) && _scrollInfo is not null)
        {
            if (IsScrollClient)
            {
                _scrollData = null;
            }
            else
            {
                _scrollInfo.ScrollOwner = null!;
            }
        }

        _scrollInfo = scrollInfo;
        if (IsScrollClient)
        {
            _ = EnsureScrollData();
        }

        scrollInfo.ScrollOwner = scrollContainer;
        scrollContainer.ScrollInfo = scrollInfo;
    }

    /// <summary>
    /// Finds content that scrolls itself: with <see cref="CanContentScroll"/> set, the content when it implements <see cref="IScrollInfo"/>,
    /// or the items host of the items presenter that is the content or the ItemsPresenter part of the template of the viewer's templated parent.
    /// </summary>
    /// <param name="scrollContainer">The scroll viewer.</param>
    /// <returns>The scrolling content, or null.</returns>
    private IScrollInfo? FindContentScrollInfo(ScrollViewer scrollContainer)
    {
        if (!CanContentScroll)
        {
            return null;
        }

        if (Content is IScrollInfo scrollInfo)
        {
            return scrollInfo;
        }

        if (Content is not Visual child)
        {
            return null;
        }

        var itemsPresenter = child as ItemsPresenter;
        if (itemsPresenter is null && scrollContainer.TemplatedParent is FrameworkElement templatedParent)
        {
            itemsPresenter = templatedParent.GetTemplateChild(nameof(ItemsPresenter)) as ItemsPresenter;
        }

        return FindItemsHost(itemsPresenter);
    }

    /// <summary>Gets the scrolling state, creating it the first time.</summary>
    /// <returns>The scrolling state.</returns>
    private ScrollData EnsureScrollData() => _scrollData ??= new();

    /// <summary>Records a new viewport and extent and keeps the offsets inside them; tells the viewer when anything changed.</summary>
    /// <param name="viewport">The viewport; an infinite dimension takes the extent.</param>
    /// <param name="extent">The extent.</param>
    private void VerifyScrollData(Size viewport, Size extent)
    {
        var data = EnsureScrollData();
        if (double.IsInfinity(viewport.Width))
        {
            viewport.Width = extent.Width;
        }

        if (double.IsInfinity(viewport.Height))
        {
            viewport.Height = extent.Height;
        }

        var valid = ScrollDoubleUtil.AreClose(viewport, data.Viewport) && ScrollDoubleUtil.AreClose(extent, data.Extent);
        data.Viewport = viewport;
        data.Extent = extent;
        valid &= CoerceOffsets(data);
        if (valid)
        {
            return;
        }

        data.ScrollOwner?.InvalidateScrollInfo();
    }

    /// <summary>Moves the vertical offset, while this presenter is the scrolling component.</summary>
    /// <param name="offset">The new offset.</param>
    private void ScrollVertically(double offset)
    {
        if (!IsScrollClient)
        {
            return;
        }

        SetVerticalOffset(offset);
    }

    /// <summary>Moves the horizontal offset, while this presenter is the scrolling component.</summary>
    /// <param name="offset">The new offset.</param>
    private void ScrollHorizontally(double offset)
    {
        if (!IsScrollClient)
        {
            return;
        }

        SetHorizontalOffset(offset);
    }

    /// <summary>Arranges the content of the presenter, moved by the offsets while the presenter scrolls it.</summary>
    /// <param name="finalSize">The space assigned to the presenter.</param>
    /// <returns>The same size.</returns>
    private Size ArrangeScrolledContent(Size finalSize)
    {
        if (_scrollData is not { } data || !IsScrollClient)
        {
            return base.ArrangeControlContent(finalSize);
        }

        VerifyScrollData(finalSize, data.Extent);
        _ = base.ArrangeControlContent(new(Math.Max(finalSize.Width, data.Extent.Width), Math.Max(finalSize.Height, data.Extent.Height)));
        var offset = data.ComputedOffset;
        var children = VisualChildren;
        for (var index = 0; index < children.Count; index++)
        {
            if (children[index] is UIElement child && !ReferenceEquals(child, _adornerLayer))
            {
                var slot = child.LayoutSlot;
                child.Arrange(new(slot.X - offset.X, slot.Y - offset.Y, slot.Width, slot.Height));
            }
        }

        return finalSize;
    }

    /// <summary>Keeps the adorner layer as the topmost visual child while the presenter has content, and takes it out of the tree when it has none.</summary>
    private void EnsureAdornerLayer()
    {
        var children = VisualChildren;
        var attached = ReferenceEquals(_adornerLayer.ParentVisual, this);
        var hasContent = children.Count > (attached ? 1 : 0);
        if (!hasContent)
        {
            if (attached)
            {
                RemoveVisualChild(_adornerLayer);
            }

            return;
        }

        if (attached && ReferenceEquals(children[^1], _adornerLayer))
        {
            return;
        }

        if (attached)
        {
            RemoveVisualChild(_adornerLayer);
        }

        AddVisualChild(_adornerLayer);
    }

    /// <summary>The scrolling state of a presenter that scrolls its content.</summary>
    private sealed class ScrollData
    {
        /// <summary>Gets or sets the scroll viewer that owns the presenter.</summary>
        internal ScrollViewer? ScrollOwner { get; set; }

        /// <summary>Gets or sets a value indicating whether the content may scroll horizontally.</summary>
        internal bool CanHorizontallyScroll { get; set; }

        /// <summary>Gets or sets a value indicating whether the content may scroll vertically.</summary>
        internal bool CanVerticallyScroll { get; set; }

        /// <summary>Gets or sets the requested offset.</summary>
        internal Vector Offset { get; set; }

        /// <summary>Gets or sets the offset the content is shown at, inside the scrollable range.</summary>
        internal Vector ComputedOffset { get; set; }

        /// <summary>Gets or sets the size of the viewport.</summary>
        internal Size Viewport { get; set; }

        /// <summary>Gets or sets the size of the content.</summary>
        internal Size Extent { get; set; }
    }
}
