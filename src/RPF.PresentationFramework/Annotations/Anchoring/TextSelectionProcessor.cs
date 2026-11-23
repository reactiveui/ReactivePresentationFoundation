// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/TextSelectionProcessor.cs.
using System.Globalization;
using System.Windows.Annotations;
using System.Windows.Documents;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>Generates and resolves the locator parts of text selections: the symbol offsets of the selected segments inside a container.</summary>
internal sealed class TextSelectionProcessor : SelectionProcessor
{
    /// <summary>The name prefix of the segment items of a character range part.</summary>
    internal const string SegmentAttribute = "Segment";

    /// <summary>The name of the item that holds the number of segments.</summary>
    internal const string CountAttribute = "Count";

    /// <summary>The name of the item that asks a query part to match overlapping parts.</summary>
    internal const string IncludeOverlaps = "IncludeOverlaps";

    /// <summary>The separator between the start and the end offset of a segment.</summary>
    internal const char Separator = ',';

    /// <summary>The type of the locator parts that describe a text selection.</summary>
    internal static readonly XmlQualifiedName CharacterRangeElementName = new("CharacterRange", AnnotationXml.BaseNamespace);

    /// <summary>The types of the locator parts that the processor resolves.</summary>
    private static readonly XmlQualifiedName[] LocatorPartTypeNames = [CharacterRangeElementName];

    /// <summary>The range of document offsets that a printed page shows, which anchors are clamped to instead of the pages of the viewer, or null.</summary>
    private (int Start, int End)? _targetRange;

    /// <summary>Gets or sets a value indicating whether anchors are clamped to the text that the viewer shows, which turns the attachment levels into partial ones.</summary>
    internal bool Clamping { get; set; } = true;

    /// <summary>Reads the smallest start offset and the largest end offset of the segments of a character range part.</summary>
    /// <param name="locatorPart">The part.</param>
    /// <param name="startOffset">The smallest start offset.</param>
    /// <param name="endOffset">The largest end offset.</param>
    internal static void GetMaxMinLocatorPartValues(ContentLocatorPart locatorPart, out int startOffset, out int endOffset)
    {
        ArgumentNullException.ThrowIfNull(locatorPart);
        var count = ReadSegmentCount(locatorPart);
        startOffset = int.MaxValue;
        endOffset = 0;
        for (var i = 0; i < count; i++)
        {
            GetLocatorPartSegmentValues(locatorPart, i, out var segStart, out var segEnd);
            if (segStart < startOffset)
            {
                startOffset = segStart;
            }

            if (segEnd > endOffset)
            {
                endOffset = segEnd;
            }
        }
    }

    /// <summary>Merges two text anchors.</summary>
    /// <param name="selection1">The first anchor.</param>
    /// <param name="selection2">The second anchor.</param>
    /// <param name="newSelection">The merged anchor.</param>
    /// <returns>True when there is a merged anchor.</returns>
    internal override bool MergeSelections(object? selection1, object? selection2, out object? newSelection) =>
        TextSelectionHelper.MergeSelections(selection1, selection2, out newSelection);

    /// <summary>Gets the elements that a text selection covers.</summary>
    /// <param name="selection">The selection.</param>
    /// <returns>The elements.</returns>
    internal override IList<DependencyObject> GetSelectedNodes(object selection) => TextSelectionHelper.GetSelectedNodes(selection);

    /// <summary>Gets the element that the annotations of a text selection are attached to.</summary>
    /// <param name="selection">The selection.</param>
    /// <returns>The element, or null.</returns>
    internal override UIElement? GetParent(object selection) => TextSelectionHelper.GetParent(selection);

    /// <summary>Gets the point that the components of an annotation of a text selection are placed at.</summary>
    /// <param name="selection">The selection.</param>
    /// <returns>The point.</returns>
    internal override Point GetAnchorPoint(object selection) => TextSelectionHelper.GetAnchorPoint(selection);

    /// <summary>Generates the character range part of a text selection below a node.</summary>
    /// <param name="selection">The selection, a text range or a text anchor.</param>
    /// <param name="startNode">The node whose text the offsets are relative to.</param>
    /// <returns>The part, or null when the node has no text.</returns>
    internal override IList<ContentLocatorPart>? GenerateLocatorParts(object selection, DependencyObject startNode)
    {
        ArgumentNullException.ThrowIfNull(startNode);
        ArgumentNullException.ThrowIfNull(selection);
        TextSelectionHelper.CheckSelection(selection, out var start, out var end, out var textSegments);
        if (!GetNodesStartAndEnd(startNode, out var elementStart, out var elementEnd))
        {
            return null;
        }

        if (elementStart.CompareTo(end) > 0 || elementEnd.CompareTo(start) < 0)
        {
            throw new ArgumentException("The start node is not valid for the text selection.", nameof(startNode));
        }

        ContentLocatorPart part = new(CharacterRangeElementName);
        for (var i = 0; i < textSegments.Count; i++)
        {
            GetTextSegmentValues(textSegments[i], elementStart, elementEnd, out var startOffset, out var endOffset);
            part.NameValuePairs.Add(
                SegmentAttribute + i.ToString(NumberFormatInfo.InvariantInfo),
                startOffset.ToString(NumberFormatInfo.InvariantInfo) + Separator + endOffset.ToString(NumberFormatInfo.InvariantInfo));
        }

        part.NameValuePairs.Add(CountAttribute, textSegments.Count.ToString(NumberFormatInfo.InvariantInfo));
        return [part];
    }

    /// <summary>Resolves a character range part to a text anchor below a node.</summary>
    /// <param name="locatorPart">The part.</param>
    /// <param name="startNode">The node whose text the offsets are relative to.</param>
    /// <param name="attachmentLevel">Full when the anchor resolved.</param>
    /// <returns>The anchor, or null.</returns>
    internal override object? ResolveLocatorPart(ContentLocatorPart locatorPart, DependencyObject startNode, out AttachmentLevel attachmentLevel)
    {
        ArgumentNullException.ThrowIfNull(startNode);
        ArgumentNullException.ThrowIfNull(locatorPart);
        if (CharacterRangeElementName != locatorPart.PartType)
        {
            throw new ArgumentException($"The locator part type '{locatorPart.PartType.Namespace}:{locatorPart.PartType.Name}' is not the one that the processor handles.", nameof(locatorPart));
        }

        attachmentLevel = AttachmentLevel.Unresolved;
        if (!TryResolveSegments(locatorPart, startNode, out var anchor))
        {
            return null;
        }

        if (anchor.IsEmpty)
        {
            throw new ArgumentException("The locator part describes an anchor of no length.", nameof(locatorPart));
        }

        attachmentLevel = AttachmentLevel.Full;
        return Clamping ? ClampToShownText(anchor, startNode, ref attachmentLevel) : anchor;
    }

    /// <summary>Gets the types of the locator parts of the processor.</summary>
    /// <returns>A copy of the types.</returns>
    internal override XmlQualifiedName[] GetLocatorPartTypes() => (XmlQualifiedName[])LocatorPartTypeNames.Clone();

    /// <summary>Clamps the anchors that are resolved to the document offsets that a printed page shows, instead of to the pages of the viewer.</summary>
    /// <param name="start">The document offset of the start of the page text.</param>
    /// <param name="end">The document offset of the end of the page text.</param>
    internal void SetTargetRange(int start, int end) => _targetRange = (start, end);

    /// <summary>Clamps the anchors that are resolved to the pages of the viewer again.</summary>
    internal void ClearTargetRange() => _targetRange = null;

    /// <summary>Resolves the segments of a character range part to text segments of an anchor.</summary>
    /// <param name="locatorPart">The part.</param>
    /// <param name="startNode">The node whose text the offsets are relative to.</param>
    /// <param name="anchor">The anchor with a segment for each segment of the part.</param>
    /// <returns>False when a segment is beyond the text or of no length.</returns>
    private static bool TryResolveSegments(ContentLocatorPart locatorPart, DependencyObject startNode, out TextAnchor anchor)
    {
        var count = ReadSegmentCount(locatorPart);
        anchor = new();
        for (var i = 0; i < count; i++)
        {
            GetLocatorPartSegmentValues(locatorPart, i, out var startOffset, out var endOffset);
            if (!GetNodesStartAndEnd(startNode, out var elementStart, out var elementEnd))
            {
                return false;
            }

            var textRangeLength = elementStart.GetOffsetToPosition(elementEnd);
            if (startOffset > textRangeLength)
            {
                return false;
            }

            var start = elementStart.GetPositionAtOffset(startOffset);
            var end = textRangeLength <= endOffset ? elementEnd : elementStart.GetPositionAtOffset(endOffset);
            if (start is null || end is null || start.CompareTo(end) >= 0)
            {
                return false;
            }

            anchor.AddTextSegment(start, end);
        }

        return true;
    }

    /// <summary>Reads the number of segments of a character range part.</summary>
    /// <param name="locatorPart">The part.</param>
    /// <returns>The number of segments.</returns>
    private static int ReadSegmentCount(ContentLocatorPart locatorPart)
    {
        var stringCount = locatorPart.NameValuePairs[CountAttribute]
            ?? throw new ArgumentException($"The locator part has no '{CountAttribute}' item.", nameof(locatorPart));
        return int.Parse(stringCount, NumberFormatInfo.InvariantInfo);
    }

    /// <summary>Reads the start and end offset of one segment of a character range part.</summary>
    /// <param name="locatorPart">The part.</param>
    /// <param name="segmentNumber">The number of the segment.</param>
    /// <param name="startOffset">The start offset.</param>
    /// <param name="endOffset">The end offset.</param>
    private static void GetLocatorPartSegmentValues(ContentLocatorPart locatorPart, int segmentNumber, out int startOffset, out int endOffset)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(segmentNumber);
        var name = SegmentAttribute + segmentNumber.ToString(NumberFormatInfo.InvariantInfo);
        var segmentString = locatorPart.NameValuePairs[name] ?? throw new ArgumentException($"The locator part has no '{name}' item.", nameof(locatorPart));
        var separator = segmentString.IndexOf(Separator, StringComparison.Ordinal);
        if (separator < 0 || segmentString.IndexOf(Separator, separator + 1) >= 0)
        {
            throw new ArgumentException($"The locator part item '{name}' is not valid.", nameof(locatorPart));
        }

        startOffset = int.Parse(segmentString.AsSpan(0, separator), NumberFormatInfo.InvariantInfo);
        endOffset = int.Parse(segmentString.AsSpan(separator + 1), NumberFormatInfo.InvariantInfo);
    }

    /// <summary>Gets the start and end of the text of a node.</summary>
    /// <param name="startNode">The node: a viewer, a flow document or a text element.</param>
    /// <param name="start">The start of the text.</param>
    /// <param name="end">The end of the text.</param>
    /// <returns>True when the node has text.</returns>
    private static bool GetNodesStartAndEnd(DependencyObject startNode, out TextPointer start, out TextPointer end)
    {
        var containerStart = TextSelectionHelper.GetContainerStart(startNode);
        if (containerStart is not null)
        {
            start = containerStart;
            end = containerStart.DocumentEnd;
            return true;
        }

        if (startNode is TextElement textElement)
        {
            start = textElement.ContentStart;
            end = textElement.ContentEnd;
            return true;
        }

        start = null!;
        end = null!;
        return false;
    }

    /// <summary>Measures a segment against the text of a node.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="elementStart">The start of the text of the node.</param>
    /// <param name="elementEnd">The end of the text of the node.</param>
    /// <param name="startOffset">The offset of the start of the segment, clamped to the node.</param>
    /// <param name="endOffset">The offset of the end of the segment, clamped to the node.</param>
    private static void GetTextSegmentValues(TextSegment segment, TextPointer elementStart, TextPointer elementEnd, out int startOffset, out int endOffset)
    {
        startOffset = elementStart.CompareTo(segment.Start) >= 0 ? 0 : elementStart.GetOffsetToPosition(segment.Start);
        endOffset = elementStart.GetOffsetToPosition(elementEnd.CompareTo(segment.End) >= 0 ? segment.End : elementEnd);
    }

    /// <summary>Keeps the part of an anchor that is in the text that is shown and lowers the attachment level for each end that was cut off.</summary>
    /// <param name="anchor">The anchor, which is changed.</param>
    /// <param name="startNode">The node that holds the text: the viewer, or the document of a printed page.</param>
    /// <param name="attachmentLevel">The level of the whole anchor, which becomes unresolved when none of the anchor is shown.</param>
    /// <returns>The anchor, or null when none of it is shown.</returns>
    private TextAnchor? ClampToShownText(TextAnchor anchor, DependencyObject startNode, ref AttachmentLevel attachmentLevel)
    {
        if (FlowPageText.GetShownSegments(startNode, anchor.Start!.Document, _targetRange) is not { } shown)
        {
            return anchor;
        }

        var currentStart = anchor.Start;
        var currentEnd = anchor.End;
        var clamped = TextAnchor.TrimToIntersectionWith(anchor, shown);
        if (clamped is null)
        {
            attachmentLevel = AttachmentLevel.Unresolved;
            return null;
        }

        if (clamped.Start!.CompareTo(currentStart!) != 0)
        {
            attachmentLevel &= ~AttachmentLevel.StartPortion;
        }

        if (clamped.End!.CompareTo(currentEnd!) != 0)
        {
            attachmentLevel &= ~AttachmentLevel.EndPortion;
        }

        return clamped;
    }
}
