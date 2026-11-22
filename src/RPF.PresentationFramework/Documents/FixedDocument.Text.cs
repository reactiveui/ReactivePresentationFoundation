// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedDocument.cs.
namespace System.Windows.Documents;

/// <content>The text of the pages and the highlights that show selected text.</content>
public partial class FixedDocument
{
    /// <summary>Occurs after the highlights that annotations draw on the pages changed.</summary>
    internal event EventHandler? AnnotationHighlightsChanged;

    /// <summary>Gets or sets the text container that holds the highlights of annotations of the pages, or null when no annotation highlights text.</summary>
    internal FixedTextContainer? AnnotationHighlightSource { get; set; }

    /// <summary>Gets the access to the text of the pages, created when it is first needed.</summary>
    internal FixedTextContainer FixedContainer => field ??= new(this);

    /// <summary>Gets the selector of a rectangle of a page, created when it is first needed.</summary>
    internal RubberbandSelector Rubberband => field ??= new();

    /// <summary>Gets the highlighted parts of the text on the pages of this document.</summary>
    internal Dictionary<FixedPage, List<FixedHighlight>> Highlights { get; } = [];

    /// <summary>Replaces the highlights of a page and draws them again.</summary>
    /// <param name="page">The page.</param>
    /// <param name="highlights">The highlights; an empty list removes them.</param>
    internal void SetHighlights(FixedPage page, List<FixedHighlight> highlights)
    {
        if (highlights.Count == 0)
        {
            _ = Highlights.Remove(page);
        }
        else
        {
            Highlights[page] = highlights;
        }

        HighlightVisual.GetHighlightVisual(page)?.InvalidateHighlights();
    }

    /// <summary>Tells the pages that the highlights of annotations changed.</summary>
    internal void RaiseAnnotationHighlightsChanged() => AnnotationHighlightsChanged?.Invoke(this, EventArgs.Empty);
}
