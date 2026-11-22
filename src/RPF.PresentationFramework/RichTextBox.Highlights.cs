// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Annotations;
using MS.Internal.Annotations.Component;

namespace System.Windows.Controls;

/// <content>Draws the highlights of annotations behind the text, without changing the document.</content>
public partial class RichTextBox
{
    /// <summary>Gets or sets the text container whose highlights are drawn, or null to draw those of the document of the text box.</summary>
    internal Documents.TextContainer? HighlightContainer { get; set; }

    /// <summary>Gets or sets the number that is added to an offset of the highlighted text container to get the offset in the document of the text box.</summary>
    internal int HighlightOffset { get; set; }

    /// <summary>Draws the highlights again, wherever the control shows its document.</summary>
    internal void InvalidateHighlights() => InvalidateContent();

    /// <summary>Draws the highlight behind a cluster.</summary>
    /// <param name="drawingContext">The recording target.</param>
    /// <param name="spans">The spans of the highlights.</param>
    /// <param name="glyph">The shaped cluster.</param>
    /// <param name="rectangle">The bounds of the cluster.</param>
    /// <param name="isCurrent">The source authority check.</param>
    /// <returns>Whether the captured source remains current.</returns>
    private static bool DrawHighlight(DrawingContext drawingContext, HighlightSpan[] spans, RichGlyph glyph, Rect rectangle, Func<bool> isCurrent)
    {
        if (spans.Length == 0 || glyph.Text is "\r\n" or "\r" or "\n")
        {
            return true;
        }

        if (AnnotationHighlightLayer.FindBrush(spans, glyph.Start, glyph.Start + glyph.Length) is not { } brush)
        {
            return true;
        }

        drawingContext.DrawRectangle(brush, null, rectangle);
        return isCurrent();
    }

    /// <summary>Resolves the highlights of the text container to the characters of the document of the text box.</summary>
    /// <returns>The spans, empty when there are no highlights.</returns>
    private HighlightSpan[] ResolveHighlights()
    {
        var layer = GetValue(AnnotationService.HighlightLayerProperty) as AnnotationHighlightLayer ?? (HighlightContainer ?? Document.TextContainer).HighlightLayer;
        return layer is { IsEmpty: false } ? layer.CreateSpans(HighlightOffset) : [];
    }
}
