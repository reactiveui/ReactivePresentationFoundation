// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/DocumentGrid.cs.
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace MS.Internal.Documents;

/// <summary>
/// The content of the scroll viewer of a document viewer: it lays out the pages of the viewer in rows with the spacing the viewer asks for and scrolls them.
/// This is a reduced port of WPF's <c>DocumentGrid</c>: it holds one page, and has no text editor, no thumbnail view and no page cache.
/// </summary>
internal sealed class DocumentGrid : FrameworkElement, IScrollInfo
{
    /// <summary>The pages that the grid shows.</summary>
    private readonly List<DocumentGridPage> _pages = [];

    /// <summary>The views of the pages.</summary>
    private readonly ReadOnlyCollection<DocumentPageView> _pageViews;

    /// <summary>The viewer that owns the grid.</summary>
    private readonly DocumentViewer _owner;

    /// <summary>The scroll viewer that owns the grid.</summary>
    private ScrollViewer? _scrollOwner;

    /// <summary>The size of the content, with the spacing.</summary>
    private Size _extent;

    /// <summary>The size of the visible region.</summary>
    private Size _viewport;

    /// <summary>The offset of the visible region.</summary>
    private Vector _offset;

    /// <summary>Whether the pages show a border.</summary>
    private bool _showPageBorders = true;

    /// <summary>Initializes a new instance of the <see cref="DocumentGrid"/> class.</summary>
    /// <param name="owner">The viewer that owns the grid.</param>
    internal DocumentGrid(DocumentViewer owner)
    {
        _owner = owner;
        var page = new DocumentGridPage { ShowPageBorders = _showPageBorders };
        _pages.Add(page);
        AddVisualChild(page);
        _pageViews = new([page.DocumentPageView]);
    }

    /// <inheritdoc/>
    public bool CanHorizontallyScroll { get; set; }

    /// <inheritdoc/>
    public bool CanVerticallyScroll { get; set; }

    /// <inheritdoc/>
    public double ExtentHeight => _extent.Height;

    /// <inheritdoc/>
    public double ExtentWidth => _extent.Width;

    /// <inheritdoc/>
    public double HorizontalOffset => _offset.X;

    /// <inheritdoc/>
    public ScrollViewer ScrollOwner { get => _scrollOwner!; set => _scrollOwner = value; }

    /// <inheritdoc/>
    public double VerticalOffset => _offset.Y;

    /// <inheritdoc/>
    public double ViewportHeight => _viewport.Height;

    /// <inheritdoc/>
    public double ViewportWidth => _viewport.Width;

    /// <summary>Gets the views of the pages.</summary>
    internal ReadOnlyCollection<DocumentPageView> PageViews => _pageViews;

    /// <summary>Gets or sets a value indicating whether the pages show a border and a shadow.</summary>
    internal bool ShowPageBorders
    {
        get => _showPageBorders;
        set
        {
            _showPageBorders = value;
            for (var i = 0; i < _pages.Count; i++)
            {
                _pages[i].ShowPageBorders = value;
            }
        }
    }

    /// <inheritdoc/>
    protected override int VisualChildrenCount => _pages.Count;

    /// <inheritdoc/>
    public void LineDown() => SetVerticalOffset(VerticalOffset + ScrollMetrics.LineDelta);

    /// <inheritdoc/>
    public void LineLeft() => SetHorizontalOffset(HorizontalOffset - ScrollMetrics.LineDelta);

    /// <inheritdoc/>
    public void LineRight() => SetHorizontalOffset(HorizontalOffset + ScrollMetrics.LineDelta);

    /// <inheritdoc/>
    public void LineUp() => SetVerticalOffset(VerticalOffset - ScrollMetrics.LineDelta);

    /// <inheritdoc/>
    public Rect MakeVisible(Visual visual, Rect rectangle)
    {
        if (visual is null || rectangle.IsEmpty || !IsAncestorOf(visual))
        {
            return Rect.Empty;
        }

        var origin = ScrollMetrics.OffsetWithin(this, visual);
        var target = new Rect(rectangle.X + origin.X + HorizontalOffset, rectangle.Y + origin.Y + VerticalOffset, rectangle.Width, rectangle.Height);
        SetHorizontalOffset(Reveal(HorizontalOffset, ViewportWidth, target.Left, target.Right));
        SetVerticalOffset(Reveal(VerticalOffset, ViewportHeight, target.Top, target.Bottom));
        return rectangle;
    }

    /// <inheritdoc/>
    public void MouseWheelDown() => SetVerticalOffset(VerticalOffset + ScrollMetrics.WheelDelta);

    /// <inheritdoc/>
    public void MouseWheelLeft() => SetHorizontalOffset(HorizontalOffset - ScrollMetrics.WheelDelta);

    /// <inheritdoc/>
    public void MouseWheelRight() => SetHorizontalOffset(HorizontalOffset + ScrollMetrics.WheelDelta);

    /// <inheritdoc/>
    public void MouseWheelUp() => SetVerticalOffset(VerticalOffset - ScrollMetrics.WheelDelta);

    /// <inheritdoc/>
    public void PageDown() => SetVerticalOffset(VerticalOffset + ViewportHeight);

    /// <inheritdoc/>
    public void PageLeft() => SetHorizontalOffset(HorizontalOffset - ViewportWidth);

    /// <inheritdoc/>
    public void PageRight() => SetHorizontalOffset(HorizontalOffset + ViewportWidth);

    /// <inheritdoc/>
    public void PageUp() => SetVerticalOffset(VerticalOffset - ViewportHeight);

    /// <inheritdoc/>
    public void SetHorizontalOffset(double offset)
    {
        if (!ApplyOffset(offset, _offset.Y))
        {
            return;
        }

        _owner.OnGridScrolled(_offset);
    }

    /// <inheritdoc/>
    public void SetVerticalOffset(double offset)
    {
        if (!ApplyOffset(_offset.X, offset))
        {
            return;
        }

        _owner.OnGridScrolled(_offset);
    }

    /// <summary>Moves the visible region to offsets that the viewer coerced, without telling the viewer.</summary>
    /// <param name="horizontal">The horizontal offset.</param>
    /// <param name="vertical">The vertical offset.</param>
    internal void SetOffsets(double horizontal, double vertical) => ApplyOffset(horizontal, vertical);

    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _pages.Count);
        return _pages[index];
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var infinite = new Size(double.PositiveInfinity, double.PositiveInfinity);
        for (var i = 0; i < _pages.Count; i++)
        {
            _pages[i].Measure(infinite);
        }

        var extent = ComputeExtent();
        var desired = new Size(
            double.IsInfinity(availableSize.Width) ? extent.Width : Math.Min(extent.Width, availableSize.Width),
            double.IsInfinity(availableSize.Height) ? extent.Height : Math.Min(extent.Height, availableSize.Height));
        UpdateMetrics(extent, desired);
        return desired;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        UpdateMetrics(ComputeExtent(), finalSize);
        ArrangePages();
        return finalSize;
    }

    /// <summary>Computes the offset that brings a range into view.</summary>
    /// <param name="offset">The current offset.</param>
    /// <param name="viewport">The viewport length.</param>
    /// <param name="start">The range start in content coordinates.</param>
    /// <param name="end">The range end in content coordinates.</param>
    /// <returns>The new offset.</returns>
    private static double Reveal(double offset, double viewport, double start, double end)
    {
        if (start >= offset && end <= offset + viewport)
        {
            return offset;
        }

        return start < offset || end - start > viewport ? start : end - viewport;
    }

    /// <summary>Clamps an offset to the scrollable range.</summary>
    /// <param name="offset">The requested offset.</param>
    /// <param name="extent">The content length.</param>
    /// <param name="viewport">The viewport length.</param>
    /// <returns>The clamped offset.</returns>
    private static double ClampOffset(double offset, double extent, double viewport)
    {
        if (double.IsNaN(offset))
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        return Math.Clamp(offset, 0, Math.Max(0, extent - viewport));
    }

    /// <summary>Takes new offsets, clamped to the scrollable range.</summary>
    /// <param name="horizontal">The horizontal offset.</param>
    /// <param name="vertical">The vertical offset.</param>
    /// <returns>True when an offset changed.</returns>
    private bool ApplyOffset(double horizontal, double vertical)
    {
        var offset = new Vector(ClampOffset(horizontal, _extent.Width, _viewport.Width), ClampOffset(vertical, _extent.Height, _viewport.Height));
        if (Math.Abs(offset.X - _offset.X) < ScrollMetrics.Tolerance && Math.Abs(offset.Y - _offset.Y) < ScrollMetrics.Tolerance)
        {
            return false;
        }

        _offset = offset;
        InvalidateArrange();
        _scrollOwner?.InvalidateScrollInfo();
        return true;
    }

    /// <summary>Takes the extent and the viewport, clamps the offsets to them and tells the viewer and the scroll viewer.</summary>
    /// <param name="extent">The size of the content.</param>
    /// <param name="viewport">The size of the visible region.</param>
    private void UpdateMetrics(Size extent, Size viewport)
    {
        var changed = extent != _extent || viewport != _viewport;
        _extent = extent;
        _viewport = viewport;
        var offset = new Vector(ClampOffset(_offset.X, extent.Width, viewport.Width), ClampOffset(_offset.Y, extent.Height, viewport.Height));
        var moved = offset != _offset;
        _offset = offset;
        if (!changed && !moved)
        {
            return;
        }

        _owner.OnGridMetricsChanged(extent, viewport, _offset);
        _scrollOwner?.InvalidateScrollInfo();
    }

    /// <summary>Computes the size of all laid out pages including the spacing.</summary>
    /// <returns>The extent.</returns>
    private Size ComputeExtent()
    {
        if (_pages.Count == 0)
        {
            return default;
        }

        var across = Math.Min(_owner.MaxPagesAcross, _pages.Count);
        var rows = (_pages.Count + across - 1) / across;
        var cell = CellSize();
        return new(
            (across * cell.Width) + ((across + 1) * _owner.HorizontalPageSpacing),
            (rows * cell.Height) + ((rows + 1) * _owner.VerticalPageSpacing));
    }

    /// <summary>Gets the size of the largest page.</summary>
    /// <returns>The size of a cell of the grid.</returns>
    private Size CellSize()
    {
        var width = 0.0;
        var height = 0.0;
        for (var i = 0; i < _pages.Count; i++)
        {
            width = Math.Max(width, _pages[i].DesiredSize.Width);
            height = Math.Max(height, _pages[i].DesiredSize.Height);
        }

        return new(width, height);
    }

    /// <summary>Arranges the pages in rows, shifted by the offsets.</summary>
    private void ArrangePages()
    {
        if (_pages.Count == 0)
        {
            return;
        }

        var across = Math.Min(_owner.MaxPagesAcross, _pages.Count);
        var cell = CellSize();
        var horizontalSpacing = _owner.HorizontalPageSpacing;
        var verticalSpacing = _owner.VerticalPageSpacing;
        for (var i = 0; i < _pages.Count; i++)
        {
            var row = Math.DivRem(i, across, out var column);
            var x = horizontalSpacing + (column * (cell.Width + horizontalSpacing)) - _offset.X;
            var y = verticalSpacing + (row * (cell.Height + verticalSpacing)) - _offset.Y;
            _pages[i].Arrange(new(x, y, _pages[i].DesiredSize.Width, _pages[i].DesiredSize.Height));
        }
    }
}
