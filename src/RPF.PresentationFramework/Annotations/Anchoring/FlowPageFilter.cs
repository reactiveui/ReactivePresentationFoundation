// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Annotations;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>Decides which annotations of a flow document belong to the pages that a viewer shows, or to one page: the ones whose text is on the page.</summary>
internal static class FlowPageFilter
{
    /// <summary>Determines whether an annotation belongs to the pages that a viewer shows.</summary>
    /// <param name="viewer">The viewer of the flow document.</param>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <returns>True when the annotation is for a page that is shown, or when the pages cannot tell which text they show.</returns>
    internal static bool IsShown(DocumentViewerBase viewer, IAttachedAnnotation attachedAnnotation)
    {
        if (attachedAnnotation.AttachedAnchor is not TextAnchor anchor)
        {
            return true;
        }

        var anyPage = false;
        foreach (var view in viewer.PageViews)
        {
            if (view.DocumentPage == DocumentPage.Missing)
            {
                continue;
            }

            anyPage = true;
            if (view.DocumentPage.Visual is not RichTextBox { Document: { } } host)
            {
                return true;
            }

            var pageStart = -host.HighlightOffset;
            if (IsOnPage(attachedAnnotation.Annotation, anchor, pageStart, pageStart + host.Document.PlainText.Length))
            {
                return true;
            }
        }

        return !anyPage;
    }

    /// <summary>Determines whether the text of an annotation is on a page.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <param name="anchor">The anchor.</param>
    /// <param name="pageStart">The offset of the first character of the page in the text container.</param>
    /// <param name="pageEnd">The offset after the last character of the page.</param>
    /// <returns>True when a highlight shares text with the page, or when another annotation starts on the page.</returns>
    internal static bool IsOnPage(Annotation annotation, TextAnchor anchor, int pageStart, int pageEnd)
    {
        if (anchor.Start is not { } start)
        {
            return false;
        }

        return AnnotationTypes.HighlightTypeName.Equals(annotation.AnnotationType)
            ? Overlaps(anchor, pageStart, pageEnd)
            : start.Utf16Offset >= pageStart && start.Utf16Offset < pageEnd;
    }

    /// <summary>Determines whether the text of an anchor overlaps a range of the text container.</summary>
    /// <param name="anchor">The anchor.</param>
    /// <param name="start">The offset of the start of the range.</param>
    /// <param name="end">The offset of the end of the range.</param>
    /// <returns>True when a segment of the anchor shares text with the range.</returns>
    private static bool Overlaps(TextAnchor anchor, int start, int end)
    {
        foreach (var segment in anchor.TextSegments)
        {
            if (segment.Start.Utf16Offset < end && segment.End.Utf16Offset > start)
            {
                return true;
            }
        }

        return false;
    }
}
