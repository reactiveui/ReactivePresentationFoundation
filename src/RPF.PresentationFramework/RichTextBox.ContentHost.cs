// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Controls;

/// <content>Hosts the document in the template part <c>PART_ContentHost</c> when the template has one.</content>
public partial class RichTextBox
{
    /// <summary>The name of the template part that hosts the document.</summary>
    private const string ContentHostTemplatePart = "PART_ContentHost";

    /// <summary>The page padding on the left and right of the document, which leaves the caret room at the edges of the content (CaretElement.CaretPaddingWidth).</summary>
    private const double CaretPaddingWidth = 5;

    /// <summary>The element of the template that holds the view, or null while the template has no content host.</summary>
    private FrameworkElement? _contentHost;

    /// <summary>The view that shows the document inside the content host, or null while the template has no content host.</summary>
    private RichTextBoxView? _view;

    /// <inheritdoc/>
    internal override Size ExtentSize => _view is null ? base.ExtentSize : _view.Extent;

    /// <inheritdoc/>
    internal override Size ViewportSize => _view is null ? base.ViewportSize : _view.Viewport;

    /// <summary>Gets the content host of the view that shows the document, or null while the template has no content host.</summary>
    internal IContentHost? ContentHostView => _view;

    /// <summary>Gets the size of the area the document is laid out in.</summary>
    private Size LayoutSize => _view?.RenderSize ?? default;

    /// <summary>Finds the content host of the template and shows the document in it.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        AttachContentView(GetTemplateChild(ContentHostTemplatePart) as FrameworkElement);
    }

    /// <summary>Measures the document of the view.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The size of the document, within the available size.</returns>
    internal Size MeasureView(Size availableSize)
    {
        InvalidateRichLayoutForMeasure();
        SynchronizeInlineChildren();
        var layout = ResolveScrollLayout(availableSize, false);
        _cachedLayoutMeasured = true;
        if (ShowsPageElements)
        {
            SynchronizePageElements(layout);
        }

        var extent = new Size(layout.Width, layout.Height);
        var viewport = new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : extent.Width, double.IsFinite(availableSize.Height) ? availableSize.Height : extent.Height);
        _view?.UpdateMetrics(extent, viewport);
        return new(Math.Min(availableSize.Width, extent.Width), Math.Min(availableSize.Height, extent.Height));
    }

    /// <summary>Arranges the embedded visuals of the document of the view.</summary>
    /// <param name="finalSize">The size the view is given.</param>
    /// <returns>The size the view was given.</returns>
    internal Size ArrangeView(Size finalSize)
    {
        var layout = ResolveScrollLayout(finalSize);
        _view?.UpdateMetrics(new(layout.Width, layout.Height), finalSize);
        ArrangeInlineChildren(layout);
        return finalSize;
    }

    /// <summary>Draws the document of the view.</summary>
    /// <param name="drawingContext">The drawing context of the view.</param>
    internal void DrawView(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var invocation = ++_richRenderInvocation;
        _ = DrawDocument(drawingContext, invocation, LayoutSize);
    }

    /// <summary>Measures the template, and the document of its view again, so that explicitly invalidating the rich text box refreshes measurements of the document.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The size of the template.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (Template is not null)
        {
            _ = ApplyTemplate();
        }

        InvalidateRichLayoutForMeasure();
        InvalidateViewMeasure();
        var size = base.MeasureOverride(constraint);
        _cachedLayoutMeasured = true;
        return size;
    }

    /// <summary>Drops the view when the template changes.</summary>
    /// <param name="oldTemplate">The previous template.</param>
    /// <param name="newTemplate">The new template.</param>
    protected override void OnTemplateChanged(ControlTemplate? oldTemplate, ControlTemplate? newTemplate)
    {
        base.OnTemplateChanged(oldTemplate, newTemplate);
        DetachContentView();
    }

    /// <summary>Converts a point of the control to the coordinates the document is laid out in.</summary>
    /// <param name="point">The point relative to the control.</param>
    /// <returns>The point relative to the area the document is laid out in.</returns>
    private Point ToTextSpace(Point point) => _view is null ? point : TranslatePoint(point, _view);

    /// <summary>Converts a rectangle of the coordinates the document is laid out in to a rectangle of the control.</summary>
    /// <param name="rectangle">The rectangle relative to the area the document is laid out in.</param>
    /// <returns>The rectangle relative to the control.</returns>
    private Rect FromTextSpace(Rect rectangle) => _view is null ? rectangle : new(_view.TranslatePoint(rectangle.Location, this), rectangle.Size);

    /// <summary>Redraws the document, wherever the control shows it.</summary>
    private void InvalidateContent()
    {
        InvalidateVisual();
        _view?.InvalidateVisual();
    }

    /// <summary>Measures the view and everything between it and the rich text box again, since a scroll viewer does not pass on the change of the size of its content.</summary>
    private void InvalidateContentMeasure()
    {
        InvalidateViewMeasure();
        InvalidateMeasure();
    }

    /// <summary>Measures the view and the elements of the template between it and the rich text box again.</summary>
    private void InvalidateViewMeasure()
    {
        if (_view is not { } view)
        {
            return;
        }

        view.InvalidateMeasure();
        for (var visual = view.ParentVisual; visual is not null && !ReferenceEquals(visual, this); visual = visual.ParentVisual)
        {
            if (visual is UIElement element)
            {
                element.InvalidateMeasure();
            }
        }
    }

    /// <summary>Tells the layout that an offset changed.</summary>
    private void InvalidateOffsets()
    {
        if (_view is null)
        {
            InvalidateArrange();
            return;
        }

        _view.OffsetsChanged();
    }

    /// <summary>Passes a change of a property on to the view.</summary>
    /// <param name="property">The property that changed.</param>
    private void NotifyContentView(DependencyProperty property)
    {
        if (_view is null)
        {
            return;
        }

        if (property == HorizontalScrollBarVisibilityProperty || property == VerticalScrollBarVisibilityProperty)
        {
            SynchronizeScrollHost();
            _view.InvalidateArrange();
        }

        _view.InvalidateVisual();
    }

    /// <summary>Gives the document the page padding that leaves the caret room at the edges, as the render scope of WPF does when it is created.</summary>
    private void ApplyCaretPagePadding()
    {
        if (_contentHost is not ScrollViewer || _layoutSource is not null)
        {
            return;
        }

        var padding = new Thickness(CaretPaddingWidth, 0, CaretPaddingWidth, 0);
        if (Document.PagePadding != padding)
        {
            _applyingPagePadding = true;
            try
            {
                Document.PagePadding = padding;
            }
            finally
            {
                _applyingPagePadding = false;
            }
        }
    }

    /// <summary>Shows the document in the content host.</summary>
    /// <param name="host">The template part, or null when the template has none.</param>
    private void AttachContentView(FrameworkElement? host)
    {
        DetachContentView();
        if (host is not (ScrollViewer or Decorator))
        {
            return;
        }

        var view = new RichTextBoxView(this);
        if (host is ScrollViewer scrollViewer)
        {
            scrollViewer.Focusable = false;
            scrollViewer.CanContentScroll = true;
            scrollViewer.Content = view;
        }
        else
        {
            ((Decorator)host).Child = view;
        }

        _contentHost = host;
        _view = view;
        ApplyCaretPagePadding();
        SynchronizeScrollHost();
        InvalidateRichLayout();
        InvalidateContent();
    }

    /// <summary>Drops the view, since the template that held it is gone.</summary>
    private void DetachContentView()
    {
        if (_view is null)
        {
            return;
        }

        ReleaseInlineChildren();
        _view = null;
        _contentHost = null;
        InvalidateRichLayout();
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>Gives the scroll viewer that hosts the document the scroll bar visibility of the control.</summary>
    private void SynchronizeScrollHost()
    {
        if (_contentHost is not ScrollViewer host)
        {
            return;
        }

        host.SetCurrentValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, HorizontalScrollBarVisibility);
        host.SetCurrentValue(ScrollViewer.VerticalScrollBarVisibilityProperty, VerticalScrollBarVisibility);
    }

    /// <summary>Removes the embedded visuals from the view, so that the next measure attaches them to the view that replaces it.</summary>
    private void ReleaseInlineChildren()
    {
        foreach (var child in _inlineChildren)
        {
            DetachInlineVisual(child);
        }

        _inlineChildren.Clear();
    }

    /// <summary>Makes an embedded visual a child of the view.</summary>
    /// <param name="child">The embedded visual.</param>
    private void AttachInlineVisual(UIElement child) => _view?.AttachInline(child);

    /// <summary>Removes an embedded visual from its parent.</summary>
    /// <param name="child">The embedded visual.</param>
    private void DetachInlineVisual(UIElement child) => _view?.DetachInline(child);

    /// <summary>Arranges the embedded visuals at the places of their clusters.</summary>
    /// <param name="layout">The document layout.</param>
    private void ArrangeInlineChildren(RichLayout layout)
    {
        ClampVerticalOffset(layout);
        if (_layoutSource is not null)
        {
            ArrangePageElements();
            return;
        }

        foreach (var glyph in layout.Glyphs)
        {
            if (glyph.Element is Documents.InlineUIContainer { Child: { } child })
            {
                child.Arrange(GlyphRect(glyph));
            }
        }

        if (_isPageColumn)
        {
            ArrangePageElements();
            return;
        }

        ArrangeBlockContainers(layout.Root);
    }

    /// <summary>Draws the boxes, the text and the embedded visuals of the document.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="layout">The layout to draw.</param>
    /// <param name="isCurrent">The source authority check.</param>
    /// <returns>Whether the captured source remains current.</returns>
    private bool DrawContent(DrawingContext drawingContext, RichLayout layout, Func<bool> isCurrent) =>
        DrawBlockBoxes(drawingContext, layout.Root, isCurrent) && DrawGlyphBackgrounds(drawingContext, layout.Glyphs, isCurrent)
        && DrawTextChunks(drawingContext, layout.Chunks, isCurrent) && DrawEmbeddedContent(drawingContext, layout, isCurrent);

    /// <summary>Draws the user interface elements of the document; a column that shows another layout draws the elements of its band.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="layout">The layout to draw.</param>
    /// <param name="isCurrent">The source authority check.</param>
    /// <returns>Whether the captured source remains current.</returns>
    private bool DrawEmbeddedContent(DrawingContext drawingContext, RichLayout layout, Func<bool> isCurrent)
    {
        if (_layoutSource is not null)
        {
            return DrawPageElements(drawingContext, isCurrent);
        }

        return DrawEmbeddedVisuals(drawingContext, layout.Glyphs, isCurrent)
            && (_isPageColumn ? DrawPageElements(drawingContext, isCurrent) : DrawBlockContainers(drawingContext, layout.Root, isCurrent));
    }

    /// <summary>Draws the text, the selection, the embedded visuals and the carets of the document, clipped to the viewport.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="invocation">The identity of this rendering.</param>
    /// <param name="size">The size of the area the document is laid out in.</param>
    /// <returns>The layout that was drawn, or null when a newer layout or rendering superseded this one.</returns>
    private RichLayout? DrawDocument(DrawingContext drawingContext, ulong invocation, Size size)
    {
        var layout = ResolveScrollLayout(size);
        ClampVerticalOffset(layout);
        var layoutInvocation = _richLayoutInvocation;
        var viewport = _richViewport;
        var horizontalOffset = BitConverter.DoubleToInt64Bits(_horizontalOffset);
        var verticalOffset = BitConverter.DoubleToInt64Bits(_verticalOffset);
        bool IsCurrent() => invocation == _richRenderInvocation && layoutInvocation == _richLayoutInvocation && viewport == _richViewport
            && horizontalOffset == BitConverter.DoubleToInt64Bits(_horizontalOffset) && verticalOffset == BitConverter.DoubleToInt64Bits(_verticalOffset)
            && IsRichSourceCurrent(layout.Document, layout.Generation, layout.Measurer);
        var pushes = 0;
        try
        {
            TextEffectRenderSupport.PushResource(drawingContext, null, new RectangleGeometry(_richViewport), ref pushes);
            if (!IsCurrent())
            {
                return null;
            }

            if (!DrawContent(drawingContext, layout, IsCurrent))
            {
                return null;
            }

            DrawImeUnderlines(drawingContext, layout.Glyphs);
            DrawSpellingErrors(drawingContext, layout);
            DrawCaret(drawingContext, layout);
            DrawDropCaret(drawingContext);
            DrawColumnResize(drawingContext);
        }
        finally
        {
            for (var index = 0; index < pushes; index++)
            {
                drawingContext.Pop();
            }
        }

        return IsCurrent() ? layout : null;
    }
}
