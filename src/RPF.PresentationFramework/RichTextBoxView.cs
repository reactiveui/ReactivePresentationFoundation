// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>
/// Shows the document, the selection and the caret of a templated <see cref="RichTextBox"/> inside the content host of its template.
/// The view scrolls its own content for the scroll viewer of the host, and it holds the embedded visuals of the document.
/// </summary>
internal sealed class RichTextBoxView : FrameworkElement, IScrollInfo, IContentHost, RPF.Presentation.IVisualNavigateUriProvider
{
    /// <summary>The number of lines a wheel detent scrolls.</summary>
    private const double WheelLines = 3;

    /// <summary>The rich text box the view shows the document of.</summary>
    private readonly RichTextBox _owner;

    /// <summary>The scroll viewer that owns the view.</summary>
    private ScrollViewer? _scrollOwner;

    /// <summary>The size of the document.</summary>
    private Size _extent;

    /// <summary>The size of the visible region.</summary>
    private Size _viewport;

    /// <summary>Whether another view is taking an embedded visual from this one.</summary>
    private bool _releasingInline;

    /// <summary>Initializes a new instance of the <see cref="RichTextBoxView"/> class.</summary>
    /// <param name="owner">The rich text box the view shows the document of.</param>
    internal RichTextBoxView(RichTextBox owner) => _owner = owner;

    /// <inheritdoc/>
    IEnumerator<IInputElement> IContentHost.HostedElements => _owner.GetHostedContent().GetEnumerator();

    /// <inheritdoc/>
    public bool CanHorizontallyScroll { get; set; }

    /// <inheritdoc/>
    public bool CanVerticallyScroll { get; set; }

    /// <inheritdoc/>
    public double ExtentHeight => _extent.Height;

    /// <inheritdoc/>
    public double ExtentWidth => _extent.Width;

    /// <inheritdoc/>
    public double HorizontalOffset => _owner.HorizontalOffset;

    /// <inheritdoc/>
    public ScrollViewer ScrollOwner { get => _scrollOwner!; set => _scrollOwner = value; }

    /// <inheritdoc/>
    public double VerticalOffset => _owner.VerticalOffset;

    /// <inheritdoc/>
    public double ViewportHeight => _viewport.Height;

    /// <inheritdoc/>
    public double ViewportWidth => _viewport.Width;

    /// <summary>Gets the size of the document.</summary>
    internal Size Extent => _extent;

    /// <summary>Gets the text box that owns the view.</summary>
    internal RichTextBox Owner => _owner;

    /// <summary>Gets the size of the visible region.</summary>
    internal Size Viewport => _viewport;

    /// <inheritdoc/>
    Uri? RPF.Presentation.IVisualNavigateUriProvider.GetNavigateUri(Rect bounds) => _owner.GetNavigateUri(bounds);

    /// <inheritdoc/>
    public void LineDown() => SetVerticalOffset(VerticalOffset + _owner.ScrollLineHeight);

    /// <inheritdoc/>
    public void LineLeft() => SetHorizontalOffset(HorizontalOffset - ScrollMetrics.LineDelta);

    /// <inheritdoc/>
    public void LineRight() => SetHorizontalOffset(HorizontalOffset + ScrollMetrics.LineDelta);

    /// <inheritdoc/>
    public void LineUp() => SetVerticalOffset(VerticalOffset - _owner.ScrollLineHeight);

    /// <inheritdoc/>
    public Rect MakeVisible(Visual visual, Rect rectangle)
    {
        if (visual is null || rectangle.IsEmpty || !IsAncestorOf(visual))
        {
            return Rect.Empty;
        }

        var origin = ScrollMetrics.OffsetWithin(this, visual);
        var left = rectangle.X + origin.X;
        var top = rectangle.Y + origin.Y;
        SetHorizontalOffset(ScrollMetrics.ComputeMinimalOffset(HorizontalOffset, left, left + rectangle.Width, ViewportWidth));
        SetVerticalOffset(ScrollMetrics.ComputeMinimalOffset(VerticalOffset, top, top + rectangle.Height, ViewportHeight));
        return rectangle;
    }

    /// <inheritdoc/>
    public void MouseWheelDown() => SetVerticalOffset(VerticalOffset + (WheelLines * _owner.ScrollLineHeight));

    /// <inheritdoc/>
    public void MouseWheelLeft() => SetHorizontalOffset(HorizontalOffset - (WheelLines * _owner.ScrollLineHeight));

    /// <inheritdoc/>
    public void MouseWheelRight() => SetHorizontalOffset(HorizontalOffset + (WheelLines * _owner.ScrollLineHeight));

    /// <inheritdoc/>
    public void MouseWheelUp() => SetVerticalOffset(VerticalOffset - (WheelLines * _owner.ScrollLineHeight));

    /// <inheritdoc/>
    public void PageDown() => SetVerticalOffset(VerticalOffset + ViewportHeight);

    /// <inheritdoc/>
    public void PageLeft() => SetHorizontalOffset(HorizontalOffset - ViewportWidth);

    /// <inheritdoc/>
    public void PageRight() => SetHorizontalOffset(HorizontalOffset + ViewportWidth);

    /// <inheritdoc/>
    public void PageUp() => SetVerticalOffset(VerticalOffset - ViewportHeight);

    /// <inheritdoc/>
    public void SetHorizontalOffset(double offset) => _owner.ScrollToHorizontalOffset(ScrollMetrics.ValidateInputOffset(offset, nameof(offset)));

    /// <inheritdoc/>
    public void SetVerticalOffset(double offset) => _owner.ScrollToVerticalOffset(ScrollMetrics.ValidateInputOffset(offset, nameof(offset)));

    /// <summary>Records the size of the document and of the visible region, and tells the scroll viewer when one of them changed.</summary>
    /// <param name="extent">The size of the document.</param>
    /// <param name="viewport">The size of the visible region.</param>
    internal void UpdateMetrics(Size extent, Size viewport)
    {
        if (extent == _extent && viewport == _viewport)
        {
            return;
        }

        _extent = extent;
        _viewport = viewport;
        _scrollOwner?.InvalidateScrollInfo();
    }

    /// <inheritdoc/>
    IInputElement IContentHost.InputHitTest(Point point) => _owner.HitTestContent(point)!;

    /// <inheritdoc/>
    ReadOnlyCollection<Rect> IContentHost.GetRectangles(ContentElement child) => _owner.GetContentRectangles(child ?? throw new ArgumentNullException(nameof(child)));

    /// <inheritdoc/>
    void IContentHost.OnChildDesiredSizeChanged(UIElement child) => InvalidateMeasure();

    /// <summary>Tells the scroll viewer and the layout that an offset changed.</summary>
    internal void OffsetsChanged()
    {
        InvalidateArrange();
        InvalidateVisual();
        _scrollOwner?.InvalidateScrollInfo();
    }

    /// <summary>Makes an embedded visual of the document a child of the view.</summary>
    /// <param name="child">The embedded visual.</param>
    internal void AttachInline(UIElement child) => AttachVisual(child);

    /// <summary>Removes an embedded visual of the document from the children of the view.</summary>
    /// <param name="child">The embedded visual.</param>
    internal void DetachInline(UIElement child) => DetachVisual(child);

    /// <summary>Gives an embedded visual to another view. The size of this view comes from its document, so it is not measured again, which would take the visual back.</summary>
    /// <param name="child">The embedded visual.</param>
    internal void ReleaseInline(UIElement child)
    {
        var wasReleasingInline = _releasingInline;
        _releasingInline = true;
        try
        {
            DetachVisual(child);
        }
        finally
        {
            _releasingInline = wasReleasingInline;
        }
    }

    /// <inheritdoc/>
    protected override void OnVisualChildrenChanged()
    {
        if (_releasingInline)
        {
            InvalidateVisual();
            return;
        }

        base.OnVisualChildrenChanged();
    }

    /// <summary>Measures the document of the owner.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The size of the document, within the available size.</returns>
    protected override Size MeasureOverride(Size availableSize) => _owner.MeasureView(availableSize);

    /// <summary>Arranges the embedded visuals of the document of the owner.</summary>
    /// <param name="finalSize">The size the view is given.</param>
    /// <returns>The size the view was given.</returns>
    protected override Size ArrangeOverride(Size finalSize) => _owner.ArrangeView(finalSize);

    /// <summary>Draws the document of the owner.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext) => _owner.DrawView(drawingContext);
}
