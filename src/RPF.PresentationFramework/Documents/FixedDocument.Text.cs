// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedDocument.cs.
using System.Runtime.InteropServices;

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

    /// <summary>
    /// Replaces the highlights of the selection on the pages of this document, as <c>OnHighlightChanged</c> of WPF does: the pages that lose their highlights and
    /// the pages whose highlights changed are drawn again. A page whose highlights are the same as before is not drawn again, as WPF draws again only the pages
    /// of the ranges of the selection that changed.
    /// </summary>
    /// <param name="highlights">The highlights of each page that has some; the lists are taken over, the dictionary is not.</param>
    internal void SetSelectionHighlights(Dictionary<FixedPage, List<FixedHighlight>> highlights)
    {
        foreach (var page in Highlights.Keys)
        {
            if (!highlights.ContainsKey(page) && Highlights.Remove(page))
            {
                HighlightVisual.GetHighlightVisual(page)?.InvalidateHighlights();
            }
        }

        foreach (var (page, list) in highlights)
        {
            ref var current = ref CollectionsMarshal.GetValueRefOrAddDefault(Highlights, page, out var existed);
            var unchanged = existed && AreSame(current!, list);
            current = list;
            if (!unchanged)
            {
                HighlightVisual.GetHighlightVisual(page)?.InvalidateHighlights();
            }
        }
    }

    /// <summary>Tells the pages that the highlights of annotations changed.</summary>
    internal void RaiseAnnotationHighlightsChanged() => AnnotationHighlightsChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>Gets whether two lists of the highlights of a page draw the same: the same elements and bounds in the same order.</summary>
    /// <param name="left">The first list.</param>
    /// <param name="right">The second list.</param>
    /// <returns>True when the lists hold equal highlights.</returns>
    private static bool AreSame(List<FixedHighlight> left, List<FixedHighlight> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var index = 0; index < left.Count; index++)
        {
            if (!left[index].Equals(right[index]))
            {
                return false;
            }
        }

        return true;
    }
}
