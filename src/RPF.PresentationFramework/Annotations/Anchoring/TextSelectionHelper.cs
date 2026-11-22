// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/TextSelectionHelper.cs.
using System.Windows.Annotations;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using MS.Internal.Annotations.Component;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>Shared operations of the processors of text selections.</summary>
internal static class TextSelectionHelper
{
    /// <summary>The message of the exception for a selection that is not a text range or a text anchor.</summary>
    private const string WrongSelectionType = "The selection is not of the type that the processor handles.";

    /// <summary>Merges two text anchors by adding the segments of the second to the first.</summary>
    /// <param name="anchor1">The first anchor, which is changed.</param>
    /// <param name="anchor2">The second anchor.</param>
    /// <param name="newAnchor">The merged anchor.</param>
    /// <returns>True when there is a merged anchor.</returns>
    internal static bool MergeSelections(object? anchor1, object? anchor2, out object? newAnchor)
    {
        var firstAnchor = anchor1 as TextAnchor;
        var secondAnchor = anchor2 as TextAnchor;
        if (anchor1 is not null && firstAnchor is null)
        {
            throw new ArgumentException(WrongSelectionType, nameof(anchor1));
        }

        if (anchor2 is not null && secondAnchor is null)
        {
            throw new ArgumentException(WrongSelectionType, nameof(anchor2));
        }

        newAnchor = firstAnchor is null || secondAnchor is null ? firstAnchor ?? secondAnchor : TextAnchor.ExclusiveUnion(firstAnchor, secondAnchor);
        return newAnchor is not null;
    }

    /// <summary>Gets the elements that a text selection covers, in document order.</summary>
    /// <param name="selection">The text range or text anchor.</param>
    /// <returns>The elements.</returns>
    internal static IList<DependencyObject> GetSelectedNodes(object selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        CheckSelection(selection, out var start, out var end, out _);
        List<DependencyObject> list = [];
        if (start.CompareTo(end) == 0)
        {
            list.Add(start.Parent);
            return list;
        }

        for (var current = start; current?.CompareTo(end) < 0; current = current.GetNextContextPosition(LogicalDirection.Forward))
        {
            var node = current.Parent;
            if (!list.Contains(node))
            {
                list.Add(node);
            }
        }

        return list;
    }

    /// <summary>Gets the element that the annotations of a text selection are attached to.</summary>
    /// <param name="selection">The text range or text anchor.</param>
    /// <returns>The element that holds the document of the selection, or null.</returns>
    internal static UIElement? GetParent(object selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        CheckSelection(selection, out var start, out _, out _);
        var document = start.Container.Document;
        return document is null ? null : PathNode.GetParent(document) as UIElement;
    }

    /// <summary>Gets the point below the start of a text anchor.</summary>
    /// <param name="selection">The text anchor.</param>
    /// <returns>The point, or the origin when the text has no layout.</returns>
    internal static Point GetAnchorPoint(object selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        if (selection is not TextAnchor anchor)
        {
            throw new ArgumentException(WrongSelectionType, nameof(selection));
        }

        var pointer = anchor.Start!;
        var rect = GetParent(anchor) is { } parent ? HighlightSurfaces.GetAnchorRectangle(parent, pointer, false) : Rect.Empty;
        if (rect.IsEmpty && pointer.HasValidLayout)
        {
            rect = pointer.GetCharacterRect(LogicalDirection.Forward);
        }

        return rect == Rect.Empty ? new(0, 0) : new(rect.Left, rect.Top + rect.Height);
    }

    /// <summary>Reads the ends and segments of a text range or text anchor.</summary>
    /// <param name="selection">The selection.</param>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    /// <param name="segments">The segments.</param>
    internal static void CheckSelection(object selection, out TextPointer start, out TextPointer end, out IList<TextSegment> segments)
    {
        if (selection is TextRange textRange)
        {
            start = textRange.Start;
            end = textRange.End;
            segments = [new(start, end)];
            return;
        }

        if (selection is not TextAnchor { Start: { } anchorStart, End: { } anchorEnd } textAnchor)
        {
            throw new ArgumentException(WrongSelectionType, nameof(selection));
        }

        start = anchorStart;
        end = anchorEnd;
        segments = textAnchor.TextSegments;
    }

    /// <summary>Gets the start of the text container that a viewer, document or text host displays.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The start of the container, or null when the element displays no text container.</returns>
    internal static TextPointer? GetContainerStart(DependencyObject node) => node switch
    {
        FlowDocument document => document.ContentStart.DocumentStart,
        FlowDocumentScrollViewer { Document: not null } viewer => viewer.Host.Document.ContentStart.DocumentStart,
        FlowDocumentReader { ActiveViewer: { } active } => GetContainerStart(active),
        DocumentViewerBase { Document: FlowDocument document } => document.ContentStart.DocumentStart,
        RichTextBox box => box.Document.ContentStart.DocumentStart,
        _ => null,
    };
}
