// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonGalleryCategoriesPanel.cs.
using System.ComponentModel;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using MS.Internal;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Stacks the categories of a gallery and scrolls them, taking part in the star layout of the menu the gallery is in.</summary>
public class RibbonGalleryCategoriesPanel : Panel, IProvideStarLayoutInfoBase, IContainsStarLayoutManager, IScrollInfo
{
    /// <summary>The distance a line of scrolling moves by, until the average height of the items is known.</summary>
    internal const double ScrollLineDelta = 16.0;

    /// <summary>The number of lines a horizontal mouse wheel step scrolls.</summary>
    private const double HorizontalWheelLines = 3.0;

    /// <summary>The gallery this panel hosts the categories of when it became the host, which the panel withdraws from when it stops being the host.</summary>
    private RibbonGallery _owner;

    /// <summary>The data of the scrolling; null while nothing scrolls.</summary>
    private ScrollData _scrollData;

    /// <summary>Initializes a new instance of the <see cref="RibbonGalleryCategoriesPanel"/> class.</summary>
    public RibbonGalleryCategoriesPanel()
    {
        Unloaded += OnRibbonGalleryCategoriesPanelUnloaded;
        Loaded += OnRibbonGalleryCategoriesPanelLoaded;
    }

    /// <inheritdoc/>
    public UIElement TargetElement => Gallery;

    /// <inheritdoc/>
    [DefaultValue(false)]
    public bool CanHorizontallyScroll
    {
        get => false;
        set
        {
            EnsureScrollData();
            if (_scrollData.AllowHorizontal == value)
            {
                return;
            }

            _scrollData.AllowHorizontal = false;
            InvalidateMeasure();
        }
    }

    /// <inheritdoc/>
    [DefaultValue(true)]
    public bool CanVerticallyScroll
    {
        get => true;
        set
        {
            EnsureScrollData();
            if (_scrollData.AllowVertical == value)
            {
                return;
            }

            _scrollData.AllowVertical = true;
            InvalidateMeasure();
        }
    }

    /// <inheritdoc/>
    public double ExtentWidth => _scrollData?.Extent.Width ?? 0.0;

    /// <inheritdoc/>
    public double ExtentHeight => _scrollData?.Extent.Height ?? 0.0;

    /// <inheritdoc/>
    public double ViewportWidth => _scrollData?.Viewport.Width ?? 0.0;

    /// <inheritdoc/>
    public double ViewportHeight => _scrollData?.Viewport.Height ?? 0.0;

    /// <inheritdoc/>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double HorizontalOffset => _scrollData?.Offset.X ?? 0.0;

    /// <inheritdoc/>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double VerticalOffset => _scrollData?.Offset.Y ?? 0.0;

    /// <inheritdoc/>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ScrollViewer ScrollOwner
    {
        get
        {
            EnsureScrollData();
            return _scrollData.ScrollOwner;
        }

        set
        {
            EnsureScrollData();
            if (ReferenceEquals(value, _scrollData.ScrollOwner))
            {
                return;
            }

            ResetScrolling();
            _scrollData.ScrollOwner = value;
        }
    }

    /// <summary>Gets the distance a line of scrolling moves by: the average height of the items, or the default one until it is known.</summary>
    internal double InternalScrollDelta { get; private set; } = ScrollLineDelta;

    /// <summary>Gets a value indicating whether the mouse wheel scrolls by lines.</summary>
    private static bool CanMouseWheelVerticallyScroll => SystemParameters.WheelScrollLines > 0;

    /// <summary>Gets the gallery the panel is the items panel of.</summary>
    private RibbonGallery Gallery => ItemsControl.GetItemsOwner(this) as RibbonGallery;

    /// <summary>Gets a value indicating whether a scroll viewer scrolls the panel.</summary>
    private bool IsScrolling => _scrollData is { ScrollOwner: not null };

    /// <summary>Gets or sets the star layout manager the panel is registered with.</summary>
    ISupportStarLayout IContainsStarLayoutManager.StarLayoutManager { get; set; }

    /// <summary>Lays the gallery out again, with the menu that holds it measuring the galleries without the space left over first.</summary>
    public void OnInitializeLayout()
    {
        if (((IContainsStarLayoutManager)this).StarLayoutManager is null)
        {
            return;
        }

        TreeHelper.InvalidateMeasureForVisualAncestorPath(this, RibbonHelper.IsISupportStarLayout);
        Gallery?.InvalidateMeasureOnAllCategoriesPanel();
    }

    /// <inheritdoc/>
    public void LineUp() => SetVerticalOffset(VerticalOffset - InternalScrollDelta);

    /// <inheritdoc/>
    public void LineDown() => SetVerticalOffset(VerticalOffset + InternalScrollDelta);

    /// <inheritdoc/>
    public void LineLeft() => SetHorizontalOffset(HorizontalOffset - ScrollLineDelta);

    /// <inheritdoc/>
    public void LineRight() => SetHorizontalOffset(HorizontalOffset + ScrollLineDelta);

    /// <inheritdoc/>
    public void PageUp() => SetVerticalOffset(VerticalOffset - ViewportHeight);

    /// <inheritdoc/>
    public void PageDown() => SetVerticalOffset(VerticalOffset + ViewportHeight);

    /// <inheritdoc/>
    public void PageLeft() => SetHorizontalOffset(HorizontalOffset - ViewportWidth);

    /// <inheritdoc/>
    public void PageRight() => SetHorizontalOffset(HorizontalOffset + ViewportWidth);

    /// <inheritdoc/>
    public void MouseWheelUp()
    {
        if (CanMouseWheelVerticallyScroll)
        {
            SetVerticalOffset(VerticalOffset - (SystemParameters.WheelScrollLines * InternalScrollDelta));
            return;
        }

        PageUp();
    }

    /// <inheritdoc/>
    public void MouseWheelDown()
    {
        if (CanMouseWheelVerticallyScroll)
        {
            SetVerticalOffset(VerticalOffset + (SystemParameters.WheelScrollLines * InternalScrollDelta));
            return;
        }

        PageDown();
    }

    /// <inheritdoc/>
    public void MouseWheelLeft() => SetHorizontalOffset(HorizontalOffset - (HorizontalWheelLines * ScrollLineDelta));

    /// <inheritdoc/>
    public void MouseWheelRight() => SetHorizontalOffset(HorizontalOffset + (HorizontalWheelLines * ScrollLineDelta));

    /// <inheritdoc/>
    public void SetHorizontalOffset(double offset)
    {
        EnsureScrollData();
        var scrollX = CoerceOffset(offset, _scrollData.Extent.Width, _scrollData.Viewport.Width);
        if (DoubleUtil.AreClose(scrollX, _scrollData.Offset.X))
        {
            return;
        }

        _scrollData.Offset = new(scrollX, _scrollData.Offset.Y);
        InvalidateMeasure();
    }

    /// <inheritdoc/>
    public void SetVerticalOffset(double offset)
    {
        EnsureScrollData();
        var scrollY = CoerceOffset(offset, _scrollData.Extent.Height, _scrollData.Viewport.Height);
        if (DoubleUtil.AreClose(scrollY, _scrollData.Offset.Y))
        {
            return;
        }

        _scrollData.Offset = new(_scrollData.Offset.X, scrollY);
        InvalidateMeasure();
    }

    /// <summary>Scrolls as little as possible to bring a visual into view.</summary>
    /// <param name="visual">The visual that should become visible.</param>
    /// <param name="rectangle">The rectangle to make visible, in the coordinate space of the visual.</param>
    /// <returns>The rectangle that was made visible, in the coordinate space of the panel; empty when the visual is not a child.</returns>
    public Rect MakeVisible(Visual visual, Rect rectangle)
    {
        // The visual must be a child, and the rectangle must have a size and a position.
        if (rectangle.IsEmpty || visual is null || ReferenceEquals(visual, this) || !IsAncestorOf(visual))
        {
            return Rect.Empty;
        }

        rectangle = visual.TransformToAncestor(this).TransformBounds(rectangle);

        // Without scrolling there is nothing to do.
        if (!IsScrolling)
        {
            return rectangle;
        }

        var viewport = new Rect(HorizontalOffset, VerticalOffset, ViewportWidth, ViewportHeight);
        rectangle.X += viewport.X;
        rectangle.Y += viewport.Y;

        // The offsets that scroll the rectangle into view with the least movement.
        var minX = ComputeScrollOffsetWithMinimalScroll(viewport.Left, viewport.Right, rectangle.Left, rectangle.Right);
        var minY = ComputeScrollOffsetWithMinimalScroll(viewport.Top, viewport.Bottom, rectangle.Top, rectangle.Bottom);
        SetHorizontalOffset(minX);
        SetVerticalOffset(minY);

        // The part of the rectangle that is visible, relative to the viewport.
        viewport.X = minX;
        viewport.Y = minY;
        rectangle.Intersect(viewport);
        if (!rectangle.IsEmpty)
        {
            rectangle.X -= viewport.X;
            rectangle.Y -= viewport.Y;
        }

        return rectangle;
    }

    /// <summary>Tells the gallery that owns the categories which panel hosts them.</summary>
    /// <param name="oldIsItemsHost">Whether the panel was the host.</param>
    /// <param name="newIsItemsHost">Whether the panel is the host.</param>
    protected override void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost)
    {
        base.OnIsItemsHostChanged(oldIsItemsHost, newIsItemsHost);
        if (newIsItemsHost)
        {
            _owner = ItemsControl.GetItemsOwner(this) as RibbonGallery;
            _owner?.ItemsHostSite = this;
            return;
        }

        if (_owner is not null && ReferenceEquals(_owner.ItemsHostSite, this))
        {
            _owner.ItemsHostSite = null;
        }

        _owner = null;
    }

    /// <summary>
    /// Stacks the categories while the star layout manager above gives the gallery its share of the space; in the pass before, which
    /// finds what the gallery needs at least, the gallery asks for the largest category.
    /// </summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size the panel needs.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        RibbonHelper.InitializeStarLayoutManager(this);
        var isStarLayoutPass = ((IContainsStarLayoutManager)this).StarLayoutManager?.IsStarLayoutPass ?? true;
        return isStarLayoutPass ? RealMeasureOverride(availableSize) : AutoPassMeasureOverride();
    }

    /// <summary>Stacks the categories, each at its offset and as wide as the panel or its category.</summary>
    /// <param name="finalSize">The space assigned to the panel.</param>
    /// <returns>The size the panel uses.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var children = Children;
        var childRect = new Rect(finalSize);
        var previousChildSize = 0.0;

        // The scrolled categories start above and to the left of the panel.
        if (IsScrolling)
        {
            childRect.X = -1.0 * _scrollData.Offset.X;
            childRect.Y = -1.0 * _scrollData.Offset.Y;
        }

        for (var index = 0; index < children.Count; index++)
        {
            var child = children[index];
            if (child is null)
            {
                continue;
            }

            childRect.Y += previousChildSize;
            previousChildSize = child.DesiredSize.Height;
            childRect.Height = previousChildSize;
            childRect.Width = Math.Max(finalSize.Width, child.DesiredSize.Width);
            child.Arrange(childRect);
        }

        return finalSize;
    }

    /// <summary>
    /// Works out where a rectangle scrolls the viewport to, along one axis, as follows. A rectangle above the viewport that fits it,
    /// or below one that does not, scrolls to the top edge of the rectangle. A rectangle above that does not fit, or below that does,
    /// scrolls to its bottom edge. A rectangle inside the viewport, or spanning it, does not scroll.
    /// </summary>
    /// <param name="topView">The top of the viewport.</param>
    /// <param name="bottomView">The bottom of the viewport.</param>
    /// <param name="topChild">The top of the rectangle.</param>
    /// <param name="bottomChild">The bottom of the rectangle.</param>
    /// <returns>The new top of the viewport.</returns>
    private static double ComputeScrollOffsetWithMinimalScroll(double topView, double bottomView, double topChild, double bottomChild)
    {
        var isAbove = DoubleUtil.LessThan(topChild, topView) && DoubleUtil.LessThan(bottomChild, bottomView);
        var isBelow = DoubleUtil.GreaterThan(bottomChild, bottomView) && DoubleUtil.GreaterThan(topChild, topView);
        var isLarger = (bottomChild - topChild) > (bottomView - topView);
        if ((isAbove && !isLarger) || (isBelow && isLarger))
        {
            return topChild;
        }

        return isAbove || isBelow ? bottomChild - (bottomView - topView) : topView;
    }

    /// <summary>Keeps an offset between zero and the part of the extent that is beyond the viewport.</summary>
    /// <param name="offset">The offset.</param>
    /// <param name="extent">The extent.</param>
    /// <param name="viewport">The viewport.</param>
    /// <returns>The offset, or the limit it is beyond.</returns>
    private static double CoerceOffset(double offset, double extent, double viewport)
    {
        if (offset > extent - viewport)
        {
            offset = extent - viewport;
        }

        return offset < 0 ? 0 : offset;
    }

    /// <summary>Tells whether two sizes are the same, within the tolerance of layout.</summary>
    /// <param name="first">The first size.</param>
    /// <param name="second">The second size.</param>
    /// <returns>True when the sizes are close.</returns>
    private static bool AreClose(Size first, Size second) => DoubleUtil.AreClose(first.Width, second.Width) && DoubleUtil.AreClose(first.Height, second.Height);

    /// <summary>Tells whether two vectors are the same, within the tolerance of layout.</summary>
    /// <param name="first">The first vector.</param>
    /// <param name="second">The second vector.</param>
    /// <returns>True when the vectors are close.</returns>
    private static bool AreClose(Vector first, Vector second) => DoubleUtil.AreClose(first.X, second.X) && DoubleUtil.AreClose(first.Y, second.Y);

    /// <summary>Withdraws the panel from the star layout manager when it is unloaded.</summary>
    /// <param name="sender">The panel.</param>
    /// <param name="e">The event data.</param>
    private void OnRibbonGalleryCategoriesPanelUnloaded(object sender, RoutedEventArgs e)
    {
        var container = (IContainsStarLayoutManager)this;
        container.StarLayoutManager?.UnregisterStarLayoutProvider(this);
        container.StarLayoutManager = null;
    }

    /// <summary>Registers the panel with the star layout manager above when it is loaded.</summary>
    /// <param name="sender">The panel.</param>
    /// <param name="e">The event data.</param>
    private void OnRibbonGalleryCategoriesPanelLoaded(object sender, RoutedEventArgs e)
    {
        if (Gallery is null)
        {
            return;
        }

        RibbonHelper.InitializeStarLayoutManager(this);
    }

    /// <summary>Makes sure there is data for scrolling.</summary>
    private void EnsureScrollData() => _scrollData ??= new();

    /// <summary>Lays the panel out again and forgets what was laid out, when the scroll viewer changes.</summary>
    private void ResetScrolling()
    {
        InvalidateMeasure();

        // The data is also cleared for a panel that is attached and detached again.
        _scrollData?.ClearLayout();
    }

    /// <summary>Tells the scroll viewer that the scrolling changed.</summary>
    private void OnScrollChange() => ScrollOwner?.InvalidateScrollInfo();

    /// <summary>Takes up the viewport, the extent and the offset of the layout and tells the scroll viewer.</summary>
    /// <param name="viewport">The viewport.</param>
    /// <param name="extent">The extent.</param>
    /// <param name="offset">The offset.</param>
    private void VerifyScrollingData(Size viewport, Size extent, Vector offset)
    {
        var isValid = AreClose(viewport, _scrollData.Viewport) && AreClose(extent, _scrollData.Extent) && AreClose(offset, _scrollData.Offset);
        _scrollData.Offset = offset;
        if (!isValid)
        {
            _scrollData.Viewport = viewport;
            _scrollData.Extent = extent;
        }

        OnScrollChange();
    }

    /// <summary>
    /// Measures what the gallery needs at least: the categories without limit, repeatedly until the categories that share the width of the
    /// columns have measured with the widest column, and from them the delta of a line of scrolling.
    /// </summary>
    /// <returns>The width of the widest category and the height of the highest.</returns>
    private Size AutoPassMeasureOverride()
    {
        var children = InternalChildren;
        var totals = new AutoPassTotals();
        var endCountForUpdate = children.Count;

        // The categories share the width of the columns, so a category measured before a wider column was found needs another measure.
        // The loop measures the categories that need it again, until there are none.
        while (endCountForUpdate > 0)
        {
            var childrenCount = endCountForUpdate;
            endCountForUpdate = 0;
            for (var index = 0; index < childrenCount; index++)
            {
                if (MeasureForAutoPass(children[index], totals))
                {
                    endCountForUpdate = index;
                }
            }
        }

        InternalScrollDelta = totals.ItemCount == 0 || totals.ItemsHeight == 0.0 ? ScrollLineDelta : totals.ItemsHeight / totals.ItemCount;
        return new(totals.MaxChildWidth, totals.MaxChildHeight);
    }

    /// <summary>Measures a category without limit and adds what it measured to the totals.</summary>
    /// <param name="child">The category.</param>
    /// <param name="totals">The totals.</param>
    /// <returns>True when the category made the columns wider, so that the categories before it need to measure again.</returns>
    private bool MeasureForAutoPass(UIElement child, AutoPassTotals totals)
    {
        child.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var childSize = child.DesiredSize;
        totals.MaxChildWidth = Math.Max(totals.MaxChildWidth, childSize.Width);
        totals.MaxChildHeight = Math.Max(totals.MaxChildHeight, childSize.Height);
        if (child is not RibbonGalleryCategory category)
        {
            return false;
        }

        totals.ItemCount += category.AverageItemHeightInfo.Count;
        totals.ItemsHeight += category.AverageItemHeightInfo.CumulativeHeight;

        // A category that is a scope of its own does not share the width of the columns.
        if (category.IsSharedColumnSizeScope || !DoubleUtil.GreaterThan(category.MaxColumnWidth, totals.MaxColumnWidth))
        {
            return false;
        }

        totals.MaxColumnWidth = category.MaxColumnWidth;
        return true;
    }

    /// <summary>
    /// Stacks the categories: each is measured as wide as the panel and as high as it needs. The panel is never larger than the space it
    /// is given, as it scrolls what does not fit.
    /// </summary>
    /// <param name="constraint">The space available to the panel.</param>
    /// <returns>The size the panel needs.</returns>
    private Size RealMeasureOverride(Size constraint)
    {
        var children = InternalChildren;
        var stackDesiredSize = default(Size);
        var layoutSlotSize = new Size(constraint.Width, double.PositiveInfinity);
        for (var index = 0; index < children.Count; index++)
        {
            var child = children[index];
            if (child is null)
            {
                continue;
            }

            child.Measure(layoutSlotSize);
            var childDesiredSize = child.DesiredSize;
            stackDesiredSize.Width = Math.Max(stackDesiredSize.Width, childDesiredSize.Width);
            stackDesiredSize.Height += childDesiredSize.Height;
        }

        if (IsScrolling)
        {
            UpdateScrollingData(constraint, stackDesiredSize);
        }

        stackDesiredSize.Width = Math.Min(stackDesiredSize.Width, constraint.Width);
        stackDesiredSize.Height = Math.Min(stackDesiredSize.Height, constraint.Height);
        return stackDesiredSize;
    }

    /// <summary>Works out the viewport, the extent and the offset of the layout.</summary>
    /// <param name="constraint">The space available to the panel.</param>
    /// <param name="stackDesiredSize">The size of the categories.</param>
    private void UpdateScrollingData(Size constraint, Size stackDesiredSize)
    {
        var viewportOffsetY = _scrollData.Offset.Y;

        // When the categories or the panel got smaller, more can show than before, and the offset moves back by the space that is left.
        var spaceLeft = (viewportOffsetY + constraint.Height) - stackDesiredSize.Height;
        var logicalVisibleSpace = DoubleUtil.LessThanOrClose(spaceLeft, 0.0) ? 0.0 : Math.Min(spaceLeft, constraint.Height);
        viewportOffsetY = Math.Max(viewportOffsetY - logicalVisibleSpace, 0.0);
        var offsetX = Math.Max(0, Math.Min(_scrollData.Offset.X, stackDesiredSize.Width - constraint.Width));
        VerifyScrollingData(constraint, stackDesiredSize, new(offsetX, viewportOffsetY));
    }

    /// <summary>The numbers the categories add to while they are measured for the star layout pass that finds what the gallery needs at least.</summary>
    private sealed class AutoPassTotals
    {
        /// <summary>Gets or sets the number of items of the categories.</summary>
        public int ItemCount { get; set; }

        /// <summary>Gets or sets the cumulated height of the items.</summary>
        public double ItemsHeight { get; set; }

        /// <summary>Gets or sets the width of the widest category.</summary>
        public double MaxChildWidth { get; set; }

        /// <summary>Gets or sets the height of the highest category.</summary>
        public double MaxChildHeight { get; set; }

        /// <summary>Gets or sets the width of the widest column of the categories that share the width of the columns.</summary>
        public double MaxColumnWidth { get; set; }
    }

    /// <summary>The data of the scrolling: it exists while a scroll viewer scrolls the panel, so that a panel that is not scrolled carries only a reference.</summary>
    private sealed class ScrollData
    {
        /// <summary>Gets or sets a value indicating whether the content scrolls horizontally.</summary>
        public bool AllowHorizontal { get; set; }

        /// <summary>Gets or sets a value indicating whether the content scrolls vertically.</summary>
        public bool AllowVertical { get; set; } = true;

        /// <summary>Gets or sets the offset of the content; positive moves the content up and to the left.</summary>
        public Vector Offset { get; set; }

        /// <summary>Gets or sets the size of the visible part of the content.</summary>
        public Size Viewport { get; set; }

        /// <summary>Gets or sets the size of the whole content.</summary>
        public Size Extent { get; set; }

        /// <summary>Gets or sets the scroll viewer the panel is attached to.</summary>
        public ScrollViewer ScrollOwner { get; set; }

        /// <summary>Clears what the layout produced. The scroll viewer stays, as a panel that is not attached to another one would not get attached again.</summary>
        public void ClearLayout()
        {
            Offset = default;
            Viewport = default;
            Extent = default;
            AllowHorizontal = false;
            AllowVertical = true;
        }
    }
}
