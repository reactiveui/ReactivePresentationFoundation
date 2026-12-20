// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/FixedTextSelectionProcessor.cs.
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Annotations;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>Describes text of a fixed document with a locator part that holds the start and end of each segment as points of the page.</summary>
internal sealed class FixedTextSelectionProcessor : SelectionProcessor
{
    /// <summary>The message of the exception for a selection that is not a fixed text anchor.</summary>
    private const string WrongSelectionType = "The selection is not of the type that the processor handles.";

    /// <summary>The factor that takes the vertical middle of a line.</summary>
    private const double Half = 0.5;

    /// <summary>The number of values of a segment: the x and y of the start and the x and y of the end.</summary>
    private const int ValuesPerSegment = 4;

    /// <summary>The type of the locator part that holds the points.</summary>
    private static readonly XmlQualifiedName FixedTextElementName = new(nameof(FixedTextRange), AnnotationXml.BaseNamespace);

    /// <summary>The types of the locator parts that the processor handles.</summary>
    private static readonly XmlQualifiedName[] LocatorPartTypeNames = [FixedTextElementName];

    /// <summary>Merges two anchors of the same fixed document.</summary>
    /// <param name="selection1">The first anchor, or null.</param>
    /// <param name="selection2">The second anchor, or null.</param>
    /// <param name="newSelection">The merged anchor.</param>
    /// <returns>True when there is a merged anchor.</returns>
    internal override bool MergeSelections(object? selection1, object? selection2, out object? newSelection)
    {
        var first = selection1 as FixedTextAnchor;
        var second = selection2 as FixedTextAnchor;
        if ((selection1 is not null && first is null) || (selection2 is not null && second is null))
        {
            throw new ArgumentException(WrongSelectionType, nameof(selection1));
        }

        newSelection = first is null || second is null ? first ?? second : FixedTextAnchor.ExclusiveUnion(first, second);
        return newSelection is not null;
    }

    /// <summary>Gets a proxy for each page that the anchor is on, as WPF's <c>FixedTextSelectionProcessor.GetSelectedNodes</c> does.</summary>
    /// <param name="selection">The anchor.</param>
    /// <returns>The proxies, in page order, each with the points of the start and end of the segments on its page.</returns>
    /// <exception cref="ArgumentException">An end of a segment is on no page.</exception>
    internal override IList<DependencyObject> GetSelectedNodes(object selection)
    {
        var anchor = CheckAnchor(selection);
        var container = anchor.Container;
        var parent = (DependencyObject)container.Source;
        List<FixedPageProxy> pages = [];
        foreach (var segment in anchor.Segments)
        {
            // The ends look into the segment, and the text view of the page of each end gives its point, as TextSelectionHelper does.
            var startPointer = segment.Start.CreatePointer(LogicalDirection.Forward);
            var startPage = GetPage(container, startPointer, "start", selection);
            var start = GetPointForPointer(container, startPointer);
            var endPointer = segment.End.CreatePointer(LogicalDirection.Backward);
            var endPage = GetPage(container, endPointer, "end", selection);

            // A range that reaches the end of the flow ends at the end of the container, whose point WPF moves by half the line height.
            var end = GetPointForPointer(container, segment.IncludesFlowEnd ? ((ITextContainer)container).End : endPointer);
            var firstPage = pages.Count;
            var numberOfPages = endPage - startPage;
            var i = 0;
            if (pages.Count > 0 && pages[^1].Page == startPage)
            {
                firstPage--;
                i++;
            }

            for (; i <= numberOfPages; i++)
            {
                pages.Add(new(parent, startPage + i));
            }

            if (numberOfPages == 0)
            {
                pages[firstPage].Segments.Add(new(start, end));
                continue;
            }

            pages[firstPage].Segments.Add(new(start, PointSegment.NotAPoint));
            pages[firstPage + numberOfPages].Segments.Add(new(PointSegment.NotAPoint, end));
        }

        return [.. pages];
    }

    /// <summary>Gets the page view that shows the first page of an anchor.</summary>
    /// <param name="selection">The anchor.</param>
    /// <returns>The page view, or null when the page is not shown.</returns>
    internal override UIElement? GetParent(object selection)
    {
        var anchor = CheckAnchor(selection);
        if (anchor.View is { } view)
        {
            return view;
        }

        return anchor.Start is { } start && FixedAnnotationSupport.GetViewer((DependencyObject)anchor.Container.Source) is { } viewer
            ? FixedAnnotationSupport.FindView(viewer, anchor.Container.GetPageNumber(start.CreatePointer(LogicalDirection.Forward)))
            : null;
    }

    /// <summary>Gets the point at the start of the anchor, at the bottom of its first character, in the coordinates of the page view.</summary>
    /// <param name="selection">The anchor.</param>
    /// <returns>The point, or the origin when the first character is not shown.</returns>
    internal override Point GetAnchorPoint(object selection)
    {
        var anchor = CheckAnchor(selection);
        if (GetParent(selection) is not { } view || anchor.Start is not { } start)
        {
            return new(0, 0);
        }

        var rectangle = anchor.Container.GetCaretRectangle(start, view, false);
        return rectangle.IsEmpty ? new(0, 0) : new(rectangle.Left, rectangle.Top + rectangle.Height);
    }

    /// <summary>Generates the locator part of the segments of an anchor that are on a page.</summary>
    /// <param name="selection">The anchor.</param>
    /// <param name="startNode">The proxy of the page.</param>
    /// <returns>A list with the part.</returns>
    internal override IList<ContentLocatorPart> GenerateLocatorParts(object selection, DependencyObject startNode)
    {
        ArgumentNullException.ThrowIfNull(startNode);
        _ = CheckAnchor(selection);
        if (startNode is not FixedPageProxy page)
        {
            throw new ArgumentException("The start node must be the proxy of a fixed page.", nameof(startNode));
        }

        ContentLocatorPart part = new(FixedTextElementName);
        if (page.Segments.Count == 0)
        {
            part.NameValuePairs.Add(TextSelectionProcessor.CountAttribute, 1.ToString(NumberFormatInfo.InvariantInfo));
            part.NameValuePairs.Add(TextSelectionProcessor.SegmentAttribute + 0.ToString(NumberFormatInfo.InvariantInfo), ",,,");
            return [part];
        }

        part.NameValuePairs.Add(TextSelectionProcessor.CountAttribute, page.Segments.Count.ToString(NumberFormatInfo.InvariantInfo));
        for (var i = 0; i < page.Segments.Count; i++)
        {
            part.NameValuePairs.Add(TextSelectionProcessor.SegmentAttribute + i.ToString(NumberFormatInfo.InvariantInfo), FormatSegment(page.Segments[i]));
        }

        return [part];
    }

    /// <summary>Resolves a locator part to the text of a page that its points describe.</summary>
    /// <param name="locatorPart">The part.</param>
    /// <param name="startNode">The page view that shows the page, or the page.</param>
    /// <param name="attachmentLevel">Full when text resolved, otherwise unresolved.</param>
    /// <returns>The anchor, or null when no text resolved.</returns>
    internal override object? ResolveLocatorPart(ContentLocatorPart locatorPart, DependencyObject startNode, out AttachmentLevel attachmentLevel)
    {
        ArgumentNullException.ThrowIfNull(startNode);
        ArgumentNullException.ThrowIfNull(locatorPart);
        attachmentLevel = AttachmentLevel.Unresolved;
        var count = int.Parse(
            locatorPart.NameValuePairs[TextSelectionProcessor.CountAttribute] ?? throw new ArgumentException($"The locator part has no '{TextSelectionProcessor.CountAttribute}' item."),
            NumberFormatInfo.InvariantInfo);
        if (!TryGetPage(startNode, out var view, out var container, out var pageNumber))
        {
            return null;
        }

        FixedTextAnchor anchor = new(container) { View = view };
        for (var i = 0; i < count; i++)
        {
            ReadSegment(locatorPart, i, out var start, out var end);
            if (ResolveSegment(container, pageNumber, start, end) is { IsEmpty: false } range)
            {
                anchor.AddSegment(range);
            }
        }

        if (anchor.Segments.Count == 0)
        {
            return null;
        }

        attachmentLevel = AttachmentLevel.Full;
        return anchor;
    }

    /// <summary>Gets the types of the locator parts that the processor handles.</summary>
    /// <returns>A copy of the list of types.</returns>
    internal override XmlQualifiedName[] GetLocatorPartTypes() => (XmlQualifiedName[])LocatorPartTypeNames.Clone();

    /// <summary>
    /// Finds the page that a locator part is resolved on, from the page view that shows it or, for a page that no view shows, from its document as WPF
    /// does for AnnotationHelper.GetAnchorInfo.
    /// </summary>
    /// <param name="startNode">The page view or the fixed page.</param>
    /// <param name="view">The page view, or null when no view shows the page.</param>
    /// <param name="container">The text container of the document.</param>
    /// <param name="pageNumber">The index of the page.</param>
    /// <returns>True when the page and its container are found.</returns>
    private static bool TryGetPage(DependencyObject startNode, out DocumentPageView? view, [NotNullWhen(true)] out FixedTextContainer? container, out int pageNumber)
    {
        var page = startNode as FixedPage;
        view = startNode as DocumentPageView ?? (page is not null ? FixedAnnotationSupport.GetView(page) : null);
        if (view is not null)
        {
            container = FixedAnnotationSupport.GetContainer(view);
            pageNumber = view.PageNumber;
            return container is not null;
        }

        if (page is null)
        {
            throw new ArgumentException("The start node must be a page view or a fixed page.", nameof(startNode));
        }

        return FixedAnnotationSupport.TryGetLogicalPage(page, out container, out pageNumber);
    }

    /// <summary>Gets the text between two points of a page, as the text view of the page gives the positions at the points.</summary>
    /// <param name="container">The text container.</param>
    /// <param name="page">The page index.</param>
    /// <param name="start">The start point, or NaN for the first insertion position of the page.</param>
    /// <param name="end">The end point, or NaN for the last insertion position of the page.</param>
    /// <returns>The range, or null when the page has no text.</returns>
    private static FixedTextRange? ResolveSegment(FixedTextContainer container, int page, Point start, Point end)
    {
        if (container.GetDocumentPageTextView(page) is not { } textView || textView.TextSegments is not { Count: > 0 } segments)
        {
            return null;
        }

        var first = double.IsNaN(start.X) || double.IsNaN(start.Y) ? FindStartVisibleTextPointer(segments) : textView.GetTextPositionFromPoint(start, true);
        if (first is null)
        {
            return null;
        }

        var last = double.IsNaN(end.X) || double.IsNaN(end.Y) ? FindEndVisibleTextPointer(segments) : textView.GetTextPositionFromPoint(end, true);
        return last is null ? null : new FixedTextRange(first, last);
    }

    /// <summary>Gets the first insertion position of the text segments of a page, as WPF's <c>FindStartVisibleTextPointer</c> does.</summary>
    /// <param name="segments">The text segments of the view of the page, which are not empty.</param>
    /// <returns>The position, or null when the page has no insertion position.</returns>
    private static ITextPointer? FindStartVisibleTextPointer(ReadOnlyCollection<System.Windows.Documents.TextSegment> segments)
    {
        if (segments[0].Start?.CreatePointer(LogicalDirection.Forward) is not { } start || segments[^1].End?.CreatePointer(LogicalDirection.Backward) is not { } end)
        {
            return null;
        }

        return (start.IsAtInsertionPosition || start.MoveToNextInsertionPosition(LogicalDirection.Forward)) && start.CompareTo(end) <= 0 ? start : null;
    }

    /// <summary>Gets the last insertion position of the text segments of a page, as WPF's <c>FindEndVisibleTextPointer</c> does.</summary>
    /// <param name="segments">The text segments of the view of the page, which are not empty.</param>
    /// <returns>The position, or null when the page has no insertion position.</returns>
    private static ITextPointer? FindEndVisibleTextPointer(ReadOnlyCollection<System.Windows.Documents.TextSegment> segments)
    {
        if (segments[0].Start?.CreatePointer(LogicalDirection.Forward) is not { } start || segments[^1].End?.CreatePointer(LogicalDirection.Backward) is not { } end)
        {
            return null;
        }

        return (end.IsAtInsertionPosition || end.MoveToNextInsertionPosition(LogicalDirection.Backward)) && start.CompareTo(end) <= 0 ? end : null;
    }

    /// <summary>Gets the page of an end of a segment, as WPF's <c>TextSelectionHelper.GetPointerPage</c> asks the paginator.</summary>
    /// <param name="container">The text container.</param>
    /// <param name="pointer">The end.</param>
    /// <param name="end">The name of the end, for the message of the exception.</param>
    /// <param name="selection">The selection, for the exception.</param>
    /// <returns>The page index, across the documents of a sequence.</returns>
    /// <exception cref="ArgumentException">The end is on no page.</exception>
    private static int GetPage(FixedTextContainer container, ITextPointer pointer, string end, object selection)
    {
        var page = container.GetPageNumber(pointer);
        return page is < 0 or int.MaxValue ? throw new ArgumentException($"The {end} of the selection does not resolve to a page.", nameof(selection)) : page;
    }

    /// <summary>Gets the point that stands for a position, as WPF's <c>TextSelectionHelper.GetPointForPointer</c>: the left edge of its rectangle, in the middle of its line.</summary>
    /// <param name="container">The text container.</param>
    /// <param name="pointer">The position.</param>
    /// <returns>The point in the coordinates of the page; the origin when the position has no rectangle.</returns>
    private static Point GetPointForPointer(FixedTextContainer container, ITextPointer pointer)
    {
        var rect = container.GetAnchorRectangle(pointer, out _);
        return rect != Rect.Empty ? new(rect.Left, rect.Top + (rect.Height * Half)) : new(0, 0);
    }

    /// <summary>Writes the start and end point of a segment.</summary>
    /// <param name="segment">The segment.</param>
    /// <returns>The four values separated by commas; the values of a missing point are empty.</returns>
    private static string FormatSegment(PointSegment segment) => FormatPoint(segment.Start) + TextSelectionProcessor.Separator + FormatPoint(segment.End);

    /// <summary>Writes a point.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The x and y separated by a comma, or one comma for a missing point.</returns>
    private static string FormatPoint(Point point) =>
        double.IsNaN(point.X)
            ? TextSelectionProcessor.Separator.ToString()
            : point.X.ToString(NumberFormatInfo.InvariantInfo) + TextSelectionProcessor.Separator + point.Y.ToString(NumberFormatInfo.InvariantInfo);

    /// <summary>Reads the points of a segment of a locator part.</summary>
    /// <param name="locatorPart">The part.</param>
    /// <param name="segmentNumber">The index of the segment.</param>
    /// <param name="start">The start point, or NaN.</param>
    /// <param name="end">The end point, or NaN.</param>
    private static void ReadSegment(ContentLocatorPart locatorPart, int segmentNumber, out Point start, out Point end)
    {
        if (FixedTextElementName != locatorPart.PartType)
        {
            throw new ArgumentException($"The locator part type '{locatorPart.PartType.Namespace}:{locatorPart.PartType.Name}' is not the one that the processor handles.", nameof(locatorPart));
        }

        var name = TextSelectionProcessor.SegmentAttribute + segmentNumber.ToString(NumberFormatInfo.InvariantInfo);
        var value = locatorPart.NameValuePairs[name] ?? throw new ArgumentException($"The locator part has no '{name}' item.", nameof(locatorPart));
        var values = value.Split(TextSelectionProcessor.Separator);
        if (values.Length != ValuesPerSegment)
        {
            throw new ArgumentException($"The locator part item '{name}' is not valid.", nameof(locatorPart));
        }

        start = ParsePoint(values[0], values[1]);
        end = ParsePoint(values[2], values[3]);
    }

    /// <summary>Reads a point.</summary>
    /// <param name="horizontal">The x, or empty.</param>
    /// <param name="vertical">The y, or empty.</param>
    /// <returns>The point, or a point of NaN when a value is empty.</returns>
    private static Point ParsePoint(string horizontal, string vertical) =>
        string.IsNullOrWhiteSpace(horizontal) || string.IsNullOrWhiteSpace(vertical)
            ? PointSegment.NotAPoint
            : new(double.Parse(horizontal, NumberFormatInfo.InvariantInfo), double.Parse(vertical, NumberFormatInfo.InvariantInfo));

    /// <summary>Checks that a selection is an anchor of a fixed document.</summary>
    /// <param name="selection">The selection.</param>
    /// <returns>The anchor.</returns>
    private static FixedTextAnchor CheckAnchor(object selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        return selection as FixedTextAnchor ?? throw new ArgumentException(WrongSelectionType, nameof(selection));
    }

    /// <summary>Stands for a page of a fixed document in the tree that the locators are generated from, and holds the points of the segments on the page.</summary>
    internal sealed class FixedPageProxy : DependencyObject
    {
        /// <summary>Initializes a new instance of the <see cref="FixedPageProxy"/> class.</summary>
        /// <param name="parent">The document that holds the page.</param>
        /// <param name="page">The page index.</param>
        internal FixedPageProxy(DependencyObject parent, int page)
        {
            SetValue(PathNode.HiddenParentProperty, parent);
            Page = page;
        }

        /// <summary>Gets the page index.</summary>
        internal int Page { get; }

        /// <summary>Gets the start and end points of the segments that are on the page.</summary>
        internal List<PointSegment> Segments { get; } = [with(1)];
    }

    /// <summary>The start and end point of a segment on a page.</summary>
    /// <param name="Start">The start, or NaN when the segment starts on an earlier page.</param>
    /// <param name="End">The end, or NaN when the segment ends on a later page.</param>
    internal sealed record PointSegment(Point Start, Point End)
    {
        /// <summary>Gets the point that stands for an end that is not on the page.</summary>
        internal static Point NotAPoint { get; } = new(double.NaN, double.NaN);
    }
}
