// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/HighlightVisual.cs.
using System.Windows.Annotations;
using System.Windows.Media;
using MS.Internal.Annotations.Anchoring;
using MS.Internal.Annotations.Component;

namespace System.Windows.Documents;

/// <summary>Draws the highlighted text of a fixed page over the page: the selection background, and the selected text in the selection colour.</summary>
internal sealed class HighlightVisual : Adorner
{
    /// <summary>The opacity of the brush that covers a selected rectangle.</summary>
    private const double ObjectMaskOpacity = 0.5;

    /// <summary>The brush that covers a rectangle of the page that a rubber band selector selected: the selection colour, half transparent.</summary>
    private static readonly Brush ObjectMaskBrush = CreateObjectMaskBrush();

    /// <summary>The document that holds the highlights of the page.</summary>
    private readonly FixedDocument _document;

    /// <summary>The page that is highlighted.</summary>
    private readonly FixedPage _page;

    /// <summary>The rubber band selector that last drew its rectangle on the page.</summary>
    private RubberbandSelector? _rubberband;

    /// <summary>The layer of annotation highlights that the page was given, which the visual draws again when it changes.</summary>
    private AnnotationHighlightLayer? _subscribedLayer;

    /// <summary>Initializes a new instance of the <see cref="HighlightVisual"/> class.</summary>
    /// <param name="document">The document that holds the highlights of the page.</param>
    /// <param name="page">The page.</param>
    internal HighlightVisual(FixedDocument document, FixedPage page)
        : base(page)
    {
        _document = document;
        _page = page;
        IsHitTestVisible = false;
    }

    /// <summary>Gets the highlight adorner of a page.</summary>
    /// <param name="page">The page.</param>
    /// <returns>The adorner, or null when the page has none.</returns>
    internal static HighlightVisual? GetHighlightVisual(FixedPage page)
    {
        if (AdornerLayer.GetAdornerLayer(page) is not { } layer || layer.GetAdorners(page) is not { } adorners)
        {
            return null;
        }

        foreach (var adorner in adorners)
        {
            if (adorner is HighlightVisual highlight)
            {
                return highlight;
            }
        }

        return null;
    }

    /// <summary>Draws the highlights again.</summary>
    internal void InvalidateHighlights() => InvalidateVisual();

    /// <summary>Draws the rectangle of a rubber band selector, or removes it when the selector has no rectangle on this page.</summary>
    /// <param name="selector">The selector.</param>
    internal void UpdateRubberbandSelection(RubberbandSelector selector)
    {
        _rubberband = selector;
        InvalidateVisual();
    }

    /// <summary>Follows the highlights of annotations while the adorner is in a layer.</summary>
    /// <param name="oldParent">The previous parent.</param>
    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
    {
        base.OnVisualParentChanged(oldParent);
        _document.AnnotationHighlightsChanged -= OnAnnotationHighlightsChanged;
        if (VisualTreeHelper.GetParent(this) is null)
        {
            return;
        }

        _document.AnnotationHighlightsChanged += OnAnnotationHighlightsChanged;
    }

    /// <summary>Draws the highlights of the page.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        DrawAnnotationHighlights(drawingContext);
        DrawHighlights(drawingContext);
        DrawRubberband(drawingContext);
    }

    /// <summary>Creates the brush of a rectangle that a rubber band selector selected.</summary>
    /// <returns>The frozen brush.</returns>
    private static SolidColorBrush CreateObjectMaskBrush()
    {
        var brush = new SolidColorBrush(SystemColors.HighlightColor) { Opacity = ObjectMaskOpacity };
        brush.Freeze();
        return brush;
    }

    /// <summary>Draws the text of the page that annotations highlight, below the selection.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    private void DrawAnnotationHighlights(DrawingContext drawingContext)
    {
        var layer = GetValue(AnnotationService.HighlightLayerProperty) as AnnotationHighlightLayer;
        var source = _document.AnnotationHighlightSource ?? (layer is null ? null : FixedAnnotationSupport.GetContainer(_page));
        if (source is null)
        {
            return;
        }

        if (layer is not null && !ReferenceEquals(layer, _subscribedLayer))
        {
            _subscribedLayer = layer;
            layer.Changed += OnAnnotationHighlightsChanged;
        }

        var highlights = source.GetAnnotationHighlights(_page, layer);
        if (highlights.Count == 0)
        {
            return;
        }

        drawingContext.PushClip(new RectangleGeometry(new(_page.RenderSize)));
        foreach (var highlight in highlights)
        {
            drawingContext.PushTransform(highlight.Highlight.Element.TransformToAncestor(_page) as Transform ?? Transform.Identity);
            drawingContext.DrawRectangle(highlight.Fill, null, highlight.Highlight.Bounds);
            drawingContext.Pop();
        }

        drawingContext.Pop();
    }

    /// <summary>Draws the page again after the highlights of annotations changed.</summary>
    /// <param name="sender">The document.</param>
    /// <param name="e">The event data.</param>
    private void OnAnnotationHighlightsChanged(object? sender, EventArgs e) => InvalidateVisual();

    /// <summary>Draws the highlighted text of the page.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    private void DrawHighlights(DrawingContext drawingContext)
    {
        if (!_document.Highlights.TryGetValue(_page, out var highlights))
        {
            return;
        }

        drawingContext.PushClip(new RectangleGeometry(new(_page.RenderSize)));
        foreach (var highlight in highlights)
        {
            DrawHighlight(drawingContext, highlight);
        }

        drawingContext.Pop();
    }

    /// <summary>Draws the rectangle of the rubber band selector when it is on this page.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    private void DrawRubberband(DrawingContext drawingContext)
    {
        if (_rubberband is not { } selector || !ReferenceEquals(selector.Page, _page) || selector.SelectionRect.IsEmpty)
        {
            return;
        }

        drawingContext.DrawRectangle(ObjectMaskBrush, null, selector.SelectionRect);
    }

    /// <summary>Draws one highlighted rectangle and the text in it.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="highlight">The highlight.</param>
    private void DrawHighlight(DrawingContext drawingContext, FixedHighlight highlight)
    {
        var transform = highlight.Element.TransformToAncestor(_page);
        var matrix = transform as Transform ?? Transform.Identity;
        drawingContext.PushTransform(matrix);
        drawingContext.DrawRectangle(SystemColors.HighlightBrush, null, highlight.Bounds);
        if (highlight.Element is Glyphs glyphs && glyphs.ToGlyphRun() is { } glyphRun)
        {
            drawingContext.PushClip(new RectangleGeometry(highlight.Bounds));
            drawingContext.DrawGlyphRun(SystemColors.HighlightTextBrush, glyphRun);
            drawingContext.Pop();
        }

        drawingContext.Pop();
    }
}
