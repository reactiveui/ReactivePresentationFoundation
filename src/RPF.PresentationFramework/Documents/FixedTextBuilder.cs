// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextBuilder.cs.
using System.Windows.Automation;
using System.Windows.Markup;
using System.Windows.Media;

namespace System.Windows.Documents;

/// <summary>
/// Builds the flow order of a fixed document. It keeps the <see cref="FixedFlowMap"/> and the <see cref="FixedPageStructure"/> of each page, adds a virtual
/// node for each page, and replaces it by the flow nodes of the page when the page is read. The reading order itself, the spaces and the hyperlinks of
/// the text come from <see cref="FixedTextFlow"/>, which RPF keeps apart; this class turns its result into flow nodes and the <see cref="FixedElement"/> tree.
/// </summary>
/// <remarks>
/// Consecutive text runs of a flow element that have the same rich text properties (size, language, font, direction and solid foreground) and the same
/// destination are one flow node in one <c>Run</c> scope, with one place in the fixed order for each text run, as <c>FlowModelBuilder</c> of WPF joins them.
/// An image is in an <c>InlineUIContainer</c> scope whose paragraph is its flow element, and consecutive runs that have the same destination are in one
/// <c>Hyperlink</c> scope.
/// </remarks>
/// <param name="container">The container that owns the flow order.</param>
internal sealed class FixedTextBuilder(FixedTextContainer container)
{
    /// <summary>The structure of each page, by page index.</summary>
    private readonly List<FixedPageStructure> _pageStructures = [];

    /// <summary>The identifier of the next scope; the first scope has identifier zero.</summary>
    private int _nextScopeId;

    /// <summary>Gets the flow order of the document.</summary>
    internal FixedFlowMap FixedFlowMap { get; } = new();

    /// <summary>Gets the number of pages that have a structure.</summary>
    internal int PageCount => _pageStructures.Count;

    /// <summary>Gets the text of a run node.</summary>
    /// <param name="flowNode">The node.</param>
    /// <returns>The text.</returns>
    internal static string GetFlowText(FlowNode flowNode) => flowNode.Text ?? string.Empty;

    /// <summary>Gets the position in the fixed layout of a flow position.</summary>
    /// <param name="position">The flow position.</param>
    /// <param name="textdir">The direction in which the position clings.</param>
    /// <param name="fixedp">Receives the position.</param>
    /// <returns>True when the node of the position has text.</returns>
    internal static bool GetFixedPosition(FlowPosition position, LogicalDirection textdir, out FixedPosition fixedp) => GetFixedPosition(position, textdir, out fixedp, out _);

    /// <summary>Gets the position in the fixed layout of a flow position, with the place that holds it.</summary>
    /// <param name="position">The flow position.</param>
    /// <param name="textdir">The direction in which the position clings.</param>
    /// <param name="fixedp">Receives the position.</param>
    /// <param name="place">Receives the place in the fixed order that holds the position.</param>
    /// <returns>True when the node of the position has text.</returns>
    internal static bool GetFixedPosition(FlowPosition position, LogicalDirection textdir, out FixedPosition fixedp, out FixedSomElement? place)
    {
        fixedp = new(FixedFlowMap.FixedStartEdge, 0);
        place = null;
        position.GetFlowNode(textdir, out var flow, out var flowOffset);
        if (flow.FixedSomElements is not { Length: > 0 } fixes)
        {
            return false;
        }

        var low = 0;
        var high = fixes.Length - 1;
        while (high > low)
        {
            var index = (high + low + 1) >> 1;
            if (fixes[index].OffsetInFlowNode > flowOffset)
            {
                high = index - 1;
            }
            else
            {
                low = index;
            }
        }

        var element = fixes[low];
        if (low > 0 && textdir == LogicalDirection.Backward && element.OffsetInFlowNode == flowOffset)
        {
            var last = fixes[low - 1];
            var offsetInLast = flowOffset - last.OffsetInFlowNode + last.StartIndex;
            if (offsetInLast == last.EndIndex)
            {
                fixedp = new(last.FixedNode, offsetInLast);
                place = last;
                return true;
            }
        }

        fixedp = new(element.FixedNode, flowOffset - element.OffsetInFlowNode + element.StartIndex);
        place = element;
        return true;
    }

    /// <summary>Gets the places in the fixed order that the text between two flow positions covers.</summary>
    /// <param name="start">The first position.</param>
    /// <param name="end">The second position, which is after the first.</param>
    /// <param name="somElements">Receives the places in order.</param>
    /// <param name="firstElementStart">Receives the offset in the first place where the range starts.</param>
    /// <param name="lastElementEnd">Receives the offset in the last place where the range ends.</param>
    /// <returns>True when the range covers a place.</returns>
    internal static bool GetFixedNodesForFlowRange(FlowPosition start, FlowPosition end, out FixedSomElement[]? somElements, out int firstElementStart, out int lastElementEnd)
    {
        somElements = null;
        firstElementStart = 0;
        lastElementEnd = 0;
        var charStart = 0;
        var charEnd = -1;
        start.GetFlowNodes(end, out var flowNodes, out var offsetStart, out var offsetEnd);
        if (flowNodes.Count <= 0)
        {
            return false;
        }

        List<FixedSomElement> places = [];
        var flowStart = flowNodes[0];
        var flowEnd = flowNodes[^1];
        for (var scan = 0; scan < flowNodes.Count; scan++)
        {
            var node = flowNodes[scan];
            var isFirst = ReferenceEquals(node, flowStart);
            var isLast = ReferenceEquals(node, flowEnd);
            var range = new RunRange(isFirst ? offsetStart : 0, isLast ? offsetEnd : int.MaxValue, isFirst, isLast);
            AddNodePlaces(node, range, places, ref charStart, ref charEnd);
        }

        if (places.Count == 0)
        {
            return false;
        }

        somElements = places.ToArray();
        firstElementStart = flowStart.Type == FlowNodeType.Object ? offsetStart : charStart;
        lastElementEnd = flowEnd.Type == FlowNodeType.Object ? offsetEnd : charEnd;
        return true;
    }

    /// <summary>Gets the structure of a page.</summary>
    /// <param name="pageIndex">The page index, which must be below <see cref="PageCount"/>.</param>
    /// <returns>The structure.</returns>
    internal FixedPageStructure GetPageStructure(int pageIndex) => _pageStructures[pageIndex];

    /// <summary>Adds a page that was not read yet at the end of the flow order.</summary>
    internal void AddVirtualPage()
    {
        var structure = new FixedPageStructure(_pageStructures.Count);
        _pageStructures.Add(structure);
        FixedFlowMap.FlowOrderInsertBefore(FixedFlowMap.FlowEndEdge, structure.FlowStart);
    }

    /// <summary>Puts the text of a page in the flow order in place of its virtual node, and makes its lines; a page that was read before is replaced.</summary>
    /// <param name="pageIndex">The page index, which must be below <see cref="PageCount"/>.</param>
    /// <param name="flow">The text runs of the page in reading order and the flow elements that divide them.</param>
    /// <returns>The structure of the page.</returns>
    internal FixedPageStructure LoadPage(int pageIndex, FixedFlowPage flow)
    {
        var structure = _pageStructures[pageIndex];
        if (structure.Loaded)
        {
            structure.Unload(FixedFlowMap.MappingVirtualize(structure.FlowStart, structure.FlowEnd, pageIndex));
        }

        var page = new PageNodes(flow.Runs.Count, container.ContainerElement);
        AddNodes(flow, flow.Root, pageIndex, page);
        FixedFlowMap.MappingReplace(structure.FlowStart, page.Nodes);
        structure.SetFlowBoundary(page.Nodes[0], page.Nodes[^1]);
        structure.SetupLineResults(GetLines(flow.Runs, structure), page.RunNodes);
        return structure;
    }

    /// <summary>Gets the page of a fixed node.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The page, or null when it cannot be read.</returns>
    internal FixedPage? GetFixedPage(FixedNode node) => container.GetPage(node.Page);

    /// <summary>Gets the glyph run element of a fixed node.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The element, or null when the node is not a glyph run or the page cannot be read.</returns>
    internal Glyphs? GetGlyphsElement(FixedNode node) => GetFixedPage(node)?.GetGlyphsElement(node);

    /// <summary>Gets the nodes of the line that lies some lines away from the line of a node.</summary>
    /// <param name="currentNode">The node to start from.</param>
    /// <param name="forward">Whether to go to the lines behind the line.</param>
    /// <param name="count">The number of lines to go; receives the number that the page has no line for.</param>
    /// <returns>The nodes of the line; null when the page has not enough lines.</returns>
    internal FixedNode[]? GetNextLine(FixedNode currentNode, bool forward, ref int count)
    {
        if (currentNode.Page < 0 || currentNode.Page >= PageCount || container.GetStructure(currentNode.Page) is not { } structure)
        {
            return null;
        }

        if (!TryStepIntoPage(structure, ref currentNode, ref count))
        {
            return null;
        }

        return FixedFlowMap.MappingGetFixedSomElement(currentNode, 0) is { } element && container.GetRuns(currentNode.Page) is { Count: > 0 } runs
            ? structure.GetNextLine(runs[element.RunIndex].Line, forward, ref count)
            : null;
    }

    /// <summary>Gets the nodes of the line of a page that is nearest to a point.</summary>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="point">The point in the coordinates of the page.</param>
    /// <returns>The nodes; null when the page has no text.</returns>
    internal FixedNode[]? GetLine(int pageIndex, Point point) => container.GetStructure(pageIndex)?.FindSnapToLine(point);

    /// <summary>Gets the nodes of the first line of a page.</summary>
    /// <param name="pageIndex">The page index.</param>
    /// <returns>The nodes; null when the page has no text.</returns>
    internal FixedNode[]? GetFirstLine(int pageIndex) => container.GetStructure(pageIndex)?.FirstLine;

    /// <summary>Gets the flow position of a position in the fixed layout.</summary>
    /// <param name="fixedPosition">The position.</param>
    /// <returns>The position in the flow order; null when no text run covers it.</returns>
    internal FlowPosition? CreateFlowPosition(FixedPosition fixedPosition)
    {
        _ = container.GetStructure(fixedPosition.Page);
        return FixedFlowMap.MappingGetFixedSomElement(fixedPosition.Node, fixedPosition.Offset) is { FlowNode: { } flow } element
            ? new(container, flow, element.OffsetInFlowNode + fixedPosition.Offset - element.StartIndex)
            : null;
    }

    /// <summary>Gets the position before the first symbol of a page.</summary>
    /// <param name="pageIndex">The page index.</param>
    /// <returns>The position.</returns>
    internal FlowPosition GetPageStartFlowPosition(int pageIndex)
    {
        var structure = container.GetStructure(pageIndex) ?? _pageStructures[pageIndex];
        return new(container, structure.FlowStart, 0);
    }

    /// <summary>Gets the position behind the last symbol of a page.</summary>
    /// <param name="pageIndex">The page index.</param>
    /// <returns>The position.</returns>
    internal FlowPosition GetPageEndFlowPosition(int pageIndex)
    {
        var structure = container.GetStructure(pageIndex) ?? _pageStructures[pageIndex];
        return new(container, structure.FlowEnd, 1);
    }

    /// <summary>Moves a node that is the start or end edge of a page to the first or last line of the page.</summary>
    /// <param name="structure">The structure of the page.</param>
    /// <param name="node">The node; receives the first node of the first or last line when it was an edge of the page.</param>
    /// <param name="count">The number of lines to go; it is one less when the node was an edge of the page.</param>
    /// <returns>False when the node is an edge of a page that has no text.</returns>
    private static bool TryStepIntoPage(FixedPageStructure structure, ref FixedNode node, ref int count)
    {
        FixedNode[]? line;
        if (node[1] == FixedFlowMap.FixedOrderStartVisual)
        {
            line = structure.FirstLine;
        }
        else if (node[1] == FixedFlowMap.FixedOrderEndVisual)
        {
            line = structure.LastLine;
        }
        else
        {
            return true;
        }

        if (line is null)
        {
            return false;
        }

        node = line[0];
        count--;
        return true;
    }

    /// <summary>Adds the places of the fixed elements of one flow node that a range covers.</summary>
    /// <param name="node">The flow node.</param>
    /// <param name="range">Where the range starts and stops in the node.</param>
    /// <param name="places">Receives the places.</param>
    /// <param name="charStart">Receives the offset in the first place where the range starts.</param>
    /// <param name="charEnd">Receives the offset in the last place where the range ends.</param>
    private static void AddNodePlaces(FlowNode node, RunRange range, List<FixedSomElement> places, ref int charStart, ref int charEnd)
    {
        if (node.Type == FlowNodeType.Object && node.FixedSomElements is { Length: > 0 } objects)
        {
            places.Add(objects[0]);
        }
        else if (node.Type == FlowNodeType.Run && node.FixedSomElements is { } fixes)
        {
            AddRunPlaces(fixes, range, places, ref charStart, ref charEnd);
        }
    }

    /// <summary>Adds the places of the fixed elements of one run node that a range covers.</summary>
    /// <param name="fixes">The places of the run node.</param>
    /// <param name="range">Where the range starts and stops in the run node.</param>
    /// <param name="places">Receives the places.</param>
    /// <param name="charStart">Receives the offset in the first place where the range starts.</param>
    /// <param name="charEnd">Receives the offset in the last place where the range ends.</param>
    private static void AddRunPlaces(FixedSomElement[] fixes, RunRange range, List<FixedSomElement> places, ref int charStart, ref int charEnd)
    {
        for (var index = 0; index < fixes.Length; index++)
        {
            var element = fixes[index];
            var startIndex = element.OffsetInFlowNode;
            if (startIndex >= range.StopAt)
            {
                break;
            }

            var endIndex = startIndex + element.EndIndex - element.StartIndex;
            if (endIndex <= range.SkipBefore)
            {
                continue;
            }

            places.Add(element);
            if (range.SkipBefore >= startIndex && range.IsFirst)
            {
                charStart = element.StartIndex + range.SkipBefore - startIndex;
            }

            if (range.StopAt <= endIndex && range.IsLast)
            {
                charEnd = element.StartIndex + range.StopAt - startIndex;
                break;
            }

            if (range.StopAt == endIndex + 1)
            {
                charEnd = element.EndIndex;
            }
        }
    }

    /// <summary>Gets the lines of the runs of a page.</summary>
    /// <param name="runs">The runs in reading order.</param>
    /// <param name="structure">The structure of the page, which measures the lines.</param>
    /// <returns>One line for each group of consecutive runs that have the same line index.</returns>
    private static FixedLineResult[] GetLines(List<FixedTextRun> runs, FixedPageStructure structure)
    {
        List<FixedLineResult> lines = [];
        List<FixedNode> nodes = [];
        var firstRun = 0;
        for (var index = 0; index < runs.Count; index++)
        {
            if (index > 0 && runs[index].Line != runs[index - 1].Line)
            {
                lines.Add(new(nodes.ToArray(), firstRun, index - 1, structure));
                nodes.Clear();
                firstRun = index;
            }

            if (nodes.Count == 0 || nodes[^1] != runs[index].Node)
            {
                nodes.Add(runs[index].Node);
            }
        }

        if (nodes.Count > 0)
        {
            lines.Add(new(nodes.ToArray(), firstRun, runs.Count - 1, structure));
        }

        return lines.ToArray();
    }

    /// <summary>Gets the logical type of the element that a flow element makes.</summary>
    /// <param name="kind">The kind of the flow element.</param>
    /// <returns>The type of the element.</returns>
    private static FixedElement.ElementType GetElementType(FixedFlowKind kind) => kind switch
    {
        FixedFlowKind.Section => FixedElement.ElementType.Section,
        FixedFlowKind.List => FixedElement.ElementType.List,
        FixedFlowKind.ListItem => FixedElement.ElementType.ListItem,
        FixedFlowKind.Table => FixedElement.ElementType.Table,
        FixedFlowKind.TableRowGroup => FixedElement.ElementType.TableRowGroup,
        FixedFlowKind.TableRow => FixedElement.ElementType.TableRow,
        FixedFlowKind.TableCell => FixedElement.ElementType.TableCell,
        FixedFlowKind.Figure => FixedElement.ElementType.Figure,
        _ => FixedElement.ElementType.Paragraph,
    };

    /// <summary>Tells whether two destinations are the same.</summary>
    /// <param name="first">The first destination.</param>
    /// <param name="second">The second destination.</param>
    /// <returns>True when they are.</returns>
    private static bool IsSameUri(Uri? first, Uri? second) => ReferenceEquals(first, second) || (first is not null && second is not null && first.Equals(second));

    /// <summary>Copies the text of consecutive runs one after the other.</summary>
    /// <param name="destination">The buffer, which is as long as the text of the runs.</param>
    /// <param name="runs">The text runs of the page.</param>
    /// <param name="first">The index of the first run.</param>
    /// <param name="end">The index of the run behind the last run.</param>
    private static void CopyTexts(Span<char> destination, List<FixedTextRun> runs, int first, int end)
    {
        for (var index = first; index < end; index++)
        {
            var text = runs[index].Text;
            text.CopyTo(destination);
            destination = destination[text.Length..];
        }
    }

    /// <summary>Ends the innermost scope that was started.</summary>
    /// <param name="page">The nodes of the page so far.</param>
    private static void EndScope(PageNodes page)
    {
        page.Nodes.Add(page.EndNodes.Pop());
        page.Current = page.Parents.Pop();
    }

    /// <summary>Takes the identifier of a new scope.</summary>
    /// <returns>The identifier.</returns>
    private int NewScopeId()
    {
        var id = _nextScopeId;
        _nextScopeId++;
        return id;
    }

    /// <summary>Adds the nodes of a flow element: a start node, the nodes of its text runs, the nodes of its children and an end node.</summary>
    /// <param name="flow">The text runs of the page and the flow elements that divide them.</param>
    /// <param name="element">The flow element.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="page">The nodes of the page so far.</param>
    private void AddNodes(FixedFlowPage flow, FixedFlowNode element, int pageIndex, PageNodes page)
    {
        var current = StartScope(page, GetElementType(element.Kind), pageIndex, element);
        if (element.Kind == FixedFlowKind.TableCell)
        {
            current.SetValue(FixedElement.BorderThicknessProperty, new Thickness(1));
            current.SetValue(FixedElement.BorderBrushProperty, Brushes.Black);
            current.SetValue(FixedElement.ColumnSpanProperty, element.ColumnSpan);
        }
        else if (element.Kind == FixedFlowKind.Table)
        {
            current.SetValue(FixedElement.CellSpacingProperty, 0.0);
        }

        // The language of the page on the section of a page read from its layout and on each element of a page structure, and the direction of a paragraph
        // whose runs are mostly written from right to left, as FixedSOMPage, FixedDSBuilder and FixedSOMFixedBlock set them.
        // A language that the element already has is not stored again; the languages are the cached instances of XmlLanguage, so the same tag is the same
        // instance.
        if (element.TakesPageLanguage && flow.Language is { } language && !ReferenceEquals(current.GetValue(FixedElement.LanguageProperty), language))
        {
            current.SetValue(FixedElement.LanguageProperty, language);
        }

        if (element.IsRightToLeft)
        {
            current.SetValue(FixedElement.FlowDirectionProperty, FlowDirection.RightToLeft);
        }

        if (element.Kind == FixedFlowKind.Link)
        {
            StartHyperlink(page, pageIndex, element.NavigateUri, element.Name, element.HelpText);
            EndScope(page);
        }

        AddRuns(flow, element, pageIndex, page);
        for (var index = 0; index < element.Children.Count; index++)
        {
            AddNodes(flow, element.Children[index], pageIndex, page);
        }

        EndScope(page);
    }

    /// <summary>
    /// Adds the nodes of the text runs of a flow element: consecutive runs that have the same rich text properties are one run scope with one run node,
    /// an image is in a scope of its own, and runs that have a destination are in a hyperlink scope.
    /// </summary>
    /// <param name="flow">The text runs of the page and the flow elements that divide them.</param>
    /// <param name="element">The flow element.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="page">The nodes of the page so far.</param>
    private void AddRuns(FixedFlowPage flow, FixedFlowNode element, int pageIndex, PageNodes page)
    {
        Uri? linkUri = null;
        var inLink = false;
        var group = RunGroup.None;
        var end = element.FirstRun + element.RunCount;
        for (var index = element.FirstRun; index < end; index++)
        {
            var run = flow.Runs[index];
            if (inLink && !IsSameUri(linkUri, run.NavigateUri))
            {
                AddRunGroup(flow, ref group, index, pageIndex, page);
                EndScope(page);
                inLink = false;
            }

            if (!inLink && run.NavigateUri is { } uri)
            {
                AddRunGroup(flow, ref group, index, pageIndex, page);
                StartHyperlink(
                    page,
                    pageIndex,
                    uri,
                    AutomationProperties.GetName(run.Element),
                    AutomationProperties.GetHelpText(run.Element));
                linkUri = uri;
                inLink = true;
            }

            if (run.Glyphs is { } glyphs)
            {
                ContinueRunGroup(flow, ref group, glyphs, index, pageIndex, page);
            }
            else
            {
                AddRunGroup(flow, ref group, index, pageIndex, page);
                AddImage(run, index, element, pageIndex, page);
            }
        }

        AddRunGroup(flow, ref group, end, pageIndex, page);
        if (inLink)
        {
            EndScope(page);
        }
    }

    /// <summary>Adds a text run to the open group of runs, or closes the group first when the run has other rich text properties.</summary>
    /// <param name="flow">The text runs of the page and the flow elements that divide them.</param>
    /// <param name="group">The open group; it is the group that holds the run afterwards.</param>
    /// <param name="glyphs">The glyph run of the text run.</param>
    /// <param name="index">The index of the text run on its page.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="page">The nodes of the page so far.</param>
    private void ContinueRunGroup(FixedFlowPage flow, ref RunGroup group, Glyphs glyphs, int index, int pageIndex, PageNodes page)
    {
        var properties = RunProperties.Read(glyphs);
        if (group.IsOpen && !group.Properties.IsSameAs(properties))
        {
            AddRunGroup(flow, ref group, index, pageIndex, page);
        }

        if (!group.IsOpen)
        {
            group = new(index, properties);
        }
    }

    /// <summary>Adds the scope and the run node of the open group of runs, and closes the group.</summary>
    /// <param name="flow">The text runs of the page and the flow elements that divide them.</param>
    /// <param name="group">The group; nothing is added when it is not open.</param>
    /// <param name="end">The index of the run behind the last run of the group.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="page">The nodes of the page so far.</param>
    private void AddRunGroup(FixedFlowPage flow, ref RunGroup group, int end, int pageIndex, PageNodes page)
    {
        if (!group.IsOpen)
        {
            return;
        }

        var current = StartScope(page, FixedElement.ElementType.Run, pageIndex, null);
        group.Properties.ApplyTo(current);
        AddTextNode(flow.Runs, group.Start, end, page);
        EndScope(page);
        group = RunGroup.None;
    }

    /// <summary>Adds the scopes and the object node of an image: an inline container that holds the object.</summary>
    /// <param name="run">The text run that stands for the image.</param>
    /// <param name="runIndex">The index of the run on its page.</param>
    /// <param name="element">The flow element that holds the image.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="page">The nodes of the page so far.</param>
    private void AddImage(FixedTextRun run, int runIndex, FixedFlowNode element, int pageIndex, PageNodes page)
    {
        _ = StartScope(page, FixedElement.ElementType.InlineUIContainer, pageIndex, null);
        var node = AddObjectNode(run, runIndex, element, page);
        var objectElement = FixedTextContainer.OnNewFlowElement(
            page.Current,
            FixedElement.ElementType.Object,
            new(container, node, 0),
            new(container, node, 1),
            FixedSomImage.GetUri(run.Element),
            pageIndex);
        objectElement.SetValue(FixedElement.NameProperty, AutomationProperties.GetName(run.Element));
        objectElement.SetValue(FixedElement.HelpTextProperty, AutomationProperties.GetHelpText(run.Element));
        EndScope(page);
    }

    /// <summary>Adds a hyperlink scope.</summary>
    /// <param name="page">The nodes of the page so far.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="uri">The destination.</param>
    /// <param name="name">The automation name.</param>
    /// <param name="helpText">The automation help text.</param>
    private void StartHyperlink(PageNodes page, int pageIndex, Uri? uri, string? name, string? helpText)
    {
        var current = StartScope(page, FixedElement.ElementType.Hyperlink, pageIndex, null);
        current.SetValue(FixedElement.NavigateUriProperty, uri);
        current.SetValue(FixedElement.HelpTextProperty, helpText);
        current.SetValue(FixedElement.NameProperty, name);
    }

    /// <summary>Starts a scope: a start node and its end node, and the element that they are the edges of.</summary>
    /// <param name="page">The nodes of the page so far.</param>
    /// <param name="type">The logical type of the element.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="flowElement">The flow element of the scope, if it stands for one.</param>
    /// <returns>The element of the scope.</returns>
    private FixedElement StartScope(PageNodes page, FixedElement.ElementType type, int pageIndex, FixedFlowNode? flowElement)
    {
        var start = new FlowNode(NewScopeId(), FlowNodeType.Start, pageIndex, flowElement);
        var end = new FlowNode(NewScopeId(), FlowNodeType.End, pageIndex, flowElement);
        var element = FixedTextContainer.OnNewFlowElement(page.Current, type, new(container, start, 1), new(container, end, 0), null, pageIndex);
        page.Parents.Push(page.Current);
        page.Current = element;
        page.Nodes.Add(start);
        page.EndNodes.Push(end);
        return element;
    }

    /// <summary>Adds the object node of an image.</summary>
    /// <param name="run">The text run that stands for the image.</param>
    /// <param name="runIndex">The index of the run on its page.</param>
    /// <param name="element">The flow element that holds the image.</param>
    /// <param name="page">The nodes of the page so far.</param>
    /// <returns>The node, which lists the place of the image in the fixed order.</returns>
    private FlowNode AddObjectNode(FixedTextRun run, int runIndex, FixedFlowNode element, PageNodes page)
    {
        var place = new FixedSomElement(run.Node, run.StartIndex, run.StartIndex + run.GlyphLength, runIndex);
        var node = new FlowNode(NewScopeId(), FlowNodeType.Object, run.Text.Length, element, [place]) { Text = run.Text };
        place.FlowNode = node;
        FixedFlowMap.AddFixedElement(place);
        page.Nodes.Add(node);
        page.RunNodes[runIndex] = node;
        return node;
    }

    /// <summary>Adds the run node of a group of text runs: one node that holds the text of all runs, with one place in the fixed order for each run.</summary>
    /// <param name="runs">The text runs of the page.</param>
    /// <param name="first">The index of the first run of the group.</param>
    /// <param name="end">The index of the run behind the last run of the group.</param>
    /// <param name="page">The nodes of the page so far.</param>
    private void AddTextNode(List<FixedTextRun> runs, int first, int end, PageNodes page)
    {
        var places = new FixedSomElement[end - first];
        var length = 0;
        for (var index = first; index < end; index++)
        {
            var run = runs[index];
            places[index - first] = new(run.Node, run.StartIndex, run.StartIndex + run.GlyphLength, index) { OffsetInFlowNode = length };
            length += run.Text.Length;
        }

        var text = places.Length == 1 ? runs[first].Text : string.Create(length, (runs, first, end), static (span, state) => CopyTexts(span, state.runs, state.first, state.end));
        var node = new FlowNode(NewScopeId(), FlowNodeType.Run, length, null, places) { Text = text };
        for (var index = 0; index < places.Length; index++)
        {
            places[index].FlowNode = node;
            FixedFlowMap.AddFixedElement(places[index]);
            page.RunNodes[first + index] = node;
        }

        page.Nodes.Add(node);
    }

    /// <summary>Where a range starts and stops inside one run node.</summary>
    /// <param name="SkipBefore">The offset in the run node where the range starts; zero when it starts before the node.</param>
    /// <param name="StopAt">The offset in the run node where the range stops; the largest integer when it stops after the node.</param>
    /// <param name="IsFirst">Whether the range starts in the node.</param>
    /// <param name="IsLast">Whether the range stops in the node.</param>
    private readonly record struct RunRange(int SkipBefore, int StopAt, bool IsFirst, bool IsLast);

    /// <summary>A group of consecutive text runs of a flow element that have the same rich text properties and make one run node.</summary>
    /// <param name="Start">The index of the first run of the group on its page; negative when no group is open.</param>
    /// <param name="Properties">The rich text properties of the runs.</param>
    private readonly record struct RunGroup(int Start, RunProperties Properties)
    {
        /// <summary>Gets the state when no group is open.</summary>
        internal static RunGroup None => new(-1, default);

        /// <summary>Gets a value indicating whether a group is open.</summary>
        internal bool IsOpen => Start >= 0;
    }

    /// <summary>The rich text properties of a glyph run that decide whether two text runs may be one run: size, language, font, direction and foreground.</summary>
    private readonly struct RunProperties
    {
        /// <summary>The em size of the font.</summary>
        private readonly double _size;

        /// <summary>The language.</summary>
        private readonly XmlLanguage? _language;

        /// <summary>Whether the text flows from right to left.</summary>
        private readonly bool _isRightToLeft;

        /// <summary>The foreground brush.</summary>
        private readonly Brush? _foreground;

        /// <summary>The weight of the typeface; null when the glyph run has no typeface.</summary>
        private readonly FontWeight? _weight;

        /// <summary>The style of the typeface; null when the glyph run has no typeface.</summary>
        private readonly FontStyle? _style;

        /// <summary>The stretch of the typeface; null when the glyph run has no typeface.</summary>
        private readonly FontStretch? _stretch;

        /// <summary>The name of the font family in the language; null when the typeface has none.</summary>
        private readonly string? _family;

        /// <summary>Initializes a new instance of the <see cref="RunProperties"/> struct.</summary>
        /// <param name="glyphs">The glyph run.</param>
        private RunProperties(Glyphs glyphs)
        {
            _size = glyphs.FontRenderingEmSize;
            _language = glyphs.Language;
            _isRightToLeft = (glyphs.BidiLevel & 1) != 0;
            _foreground = glyphs.Fill;
            if (glyphs.ToGlyphRun()?.GlyphTypeface is { } typeface)
            {
                _weight = typeface.Weight;
                _style = typeface.Style;
                _stretch = typeface.Stretch;
                _family = typeface.FamilyNames is { } names && names.TryGetValue(glyphs.Language.GetEquivalentCulture(), out var family) ? family : null;
            }
        }

        /// <summary>Reads the properties of a glyph run.</summary>
        /// <param name="glyphs">The glyph run.</param>
        /// <returns>The properties.</returns>
        internal static RunProperties Read(Glyphs glyphs) => new(glyphs);

        /// <summary>Tells whether two runs have the same rich text properties; a foreground that is not a solid color is never the same as another one.</summary>
        /// <param name="other">The properties of the other run.</param>
        /// <returns>True when the runs have the same properties.</returns>
        internal bool IsSameAs(in RunProperties other) =>
            BitConverter.DoubleToInt64Bits(_size) == BitConverter.DoubleToInt64Bits(other._size)
            && Equals(_language, other._language)
            && _isRightToLeft == other._isRightToLeft
            && Nullable.Equals(_weight, other._weight)
            && Nullable.Equals(_style, other._style)
            && Nullable.Equals(_stretch, other._stretch)
            && string.Equals(_family, other._family, StringComparison.Ordinal)
            && HasSameForeground(_foreground, other._foreground);

        /// <summary>Gives a run element the properties.</summary>
        /// <param name="element">The element.</param>
        internal void ApplyTo(FixedElement element)
        {
            element.SetValue(FixedElement.LanguageProperty, _language);
            element.SetValue(FixedElement.FontSizeProperty, _size);
            element.SetValue(FixedElement.FlowDirectionProperty, _isRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
            element.SetValue(FixedElement.ForegroundProperty, _foreground);
            if (_weight is { } weight)
            {
                element.SetValue(FixedElement.FontWeightProperty, weight);
            }

            if (_style is { } style)
            {
                element.SetValue(FixedElement.FontStyleProperty, style);
            }

            if (_stretch is { } stretch)
            {
                element.SetValue(FixedElement.FontStretchProperty, stretch);
            }

            if (_family is not null)
            {
                element.SetValue(FixedElement.FontFamilyProperty, new FontFamily(_family));
            }
        }

        /// <summary>Tells whether two foregrounds are both missing or both solid colors with the same color and opacity.</summary>
        /// <param name="first">The first foreground.</param>
        /// <param name="second">The second foreground.</param>
        /// <returns>True when they are.</returns>
        private static bool HasSameForeground(Brush? first, Brush? second)
        {
            return first is null
                ? second is null
                : first is SolidColorBrush firstBrush
                    && second is SolidColorBrush secondBrush
                    && firstBrush.Color == secondBrush.Color
                    && BitConverter.DoubleToInt64Bits(firstBrush.Opacity) == BitConverter.DoubleToInt64Bits(secondBrush.Opacity);
        }
    }

    /// <summary>The nodes of a page while they are made.</summary>
    private sealed class PageNodes
    {
        /// <summary>The number of flow nodes that a text run adds: the start and end of its run scope and the run node.</summary>
        private const int NodesPerRun = 3;

        /// <summary>The number of flow nodes that the scopes around the runs of a page add, as an estimate for the capacity of the list of nodes.</summary>
        private const int ScopeNodeSlack = 8;

        /// <summary>Initializes a new instance of the <see cref="PageNodes"/> class.</summary>
        /// <param name="runCount">The number of text runs of the page.</param>
        /// <param name="root">The element that holds the elements of the page.</param>
        internal PageNodes(int runCount, FixedElement root)
        {
            Nodes = [with((runCount * NodesPerRun) + ScopeNodeSlack)];
            RunNodes = new FlowNode[runCount];
            Current = root;
        }

        /// <summary>Gets the nodes in flow order.</summary>
        internal List<FlowNode> Nodes { get; }

        /// <summary>Gets the node of each text run, by run index.</summary>
        internal FlowNode[] RunNodes { get; }

        /// <summary>Gets the end nodes of the scopes that are open.</summary>
        internal Stack<FlowNode> EndNodes { get; } = new();

        /// <summary>Gets the elements that hold the open scopes.</summary>
        internal Stack<FixedElement> Parents { get; } = new();

        /// <summary>Gets or sets the element of the innermost open scope.</summary>
        internal FixedElement Current { get; set; }
    }
}
