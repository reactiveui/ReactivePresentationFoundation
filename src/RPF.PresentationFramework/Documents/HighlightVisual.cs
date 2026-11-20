// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/HighlightVisual.cs.
using System.Windows.Media;

namespace System.Windows.Documents;

/// <summary>Draws the highlighted text of a fixed page over the page: the selection background, and the selected text in the selection colour.</summary>
internal sealed class HighlightVisual : Adorner
{
    /// <summary>The document that holds the highlights of the page.</summary>
    private readonly FixedDocument _document;

    /// <summary>The page that is highlighted.</summary>
    private readonly FixedPage _page;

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

    /// <summary>Draws the highlights of the page.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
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

    /// <summary>Draws one highlighted rectangle and the text in it.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="highlight">The highlight.</param>
    private void DrawHighlight(DrawingContext drawingContext, FixedHighlight highlight)
    {
        var transform = highlight.Glyphs.TransformToAncestor(_page);
        var matrix = transform as Transform ?? Transform.Identity;
        drawingContext.PushTransform(matrix);
        drawingContext.DrawRectangle(SystemColors.HighlightBrush, null, highlight.Bounds);
        if (highlight.Glyphs.ToGlyphRun() is { } glyphRun)
        {
            drawingContext.PushClip(new RectangleGeometry(highlight.Bounds));
            drawingContext.DrawGlyphRun(SystemColors.HighlightTextBrush, glyphRun);
            drawingContext.Pop();
        }

        drawingContext.Pop();
    }
}
