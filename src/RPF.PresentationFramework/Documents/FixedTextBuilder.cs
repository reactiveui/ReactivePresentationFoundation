// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextBuilder.cs.
namespace System.Windows.Documents;

/// <summary>
/// Builds the flow order of a fixed document. It keeps the <see cref="FixedFlowMap"/> and the <see cref="FixedPageStructure"/> of each page, adds a virtual
/// node for each page, and replaces it by the flow nodes of the page when the page is read. The reading order itself, the spaces and the hyperlinks of
/// the text come from <see cref="FixedTextFlow"/>, which RPF keeps apart; this class turns its result into flow nodes.
/// </summary>
/// <remarks>
/// A flow node of a text run is one node for each text run of the flow view; WPF joins the runs that have the same rich text properties into one node.
/// The inline scopes of a run and of a hyperlink are not flow nodes yet: they need the <c>FixedElement</c> tree.
/// </remarks>
internal sealed class FixedTextBuilder
{
    /// <summary>The number of nodes that the scope of the root element of a page has besides the nodes of the runs.</summary>
    private const int BoundaryNodes = 2;

    /// <summary>The structure of each page, by page index.</summary>
    private readonly List<FixedPageStructure> _pageStructures = [];

    /// <summary>The identifier of the next scope; the first scope has identifier zero.</summary>
    private int _nextScopeId;

    /// <summary>Gets the flow order of the document.</summary>
    internal FixedFlowMap FixedFlowMap { get; } = new();

    /// <summary>Gets the number of pages that have a structure.</summary>
    internal int PageCount => _pageStructures.Count;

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

        List<FlowNode> nodes = [with(flow.Runs.Count + BoundaryNodes)];
        AddNodes(flow, flow.Root, pageIndex, nodes);
        FixedFlowMap.MappingReplace(structure.FlowStart, nodes);
        structure.SetFlowBoundary(nodes[0], nodes[^1]);
        structure.SetupLineResults(GetLines(flow.Runs));
        return structure;
    }

    /// <summary>Gets the lines of the runs of a page.</summary>
    /// <param name="runs">The runs in reading order.</param>
    /// <returns>One line for each group of consecutive runs that have the same line index.</returns>
    private static FixedLineResult[] GetLines(List<FixedTextRun> runs)
    {
        List<FixedLineResult> lines = [];
        List<FixedNode> nodes = [];
        for (var index = 0; index < runs.Count; index++)
        {
            if (index > 0 && runs[index].Line != runs[index - 1].Line)
            {
                lines.Add(new(nodes.ToArray()));
                nodes.Clear();
            }

            if (nodes.Count == 0 || nodes[^1] != runs[index].Node)
            {
                nodes.Add(runs[index].Node);
            }
        }

        if (nodes.Count > 0)
        {
            lines.Add(new(nodes.ToArray()));
        }

        return lines.ToArray();
    }

    /// <summary>Adds the nodes of a flow element: a start node, the nodes of its text runs, the nodes of its children and an end node.</summary>
    /// <param name="flow">The text runs of the page and the flow elements that divide them.</param>
    /// <param name="element">The flow element.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="nodes">The nodes of the page so far.</param>
    private void AddNodes(FixedFlowPage flow, FixedFlowNode element, int pageIndex, List<FlowNode> nodes)
    {
        var start = new FlowNode(NewScopeId(), FlowNodeType.Start, pageIndex, element);
        var end = new FlowNode(NewScopeId(), FlowNodeType.End, pageIndex, element);
        nodes.Add(start);
        for (var index = element.FirstRun; index < element.FirstRun + element.RunCount; index++)
        {
            nodes.Add(CreateRunNode(flow.Runs[index], index, element));
        }

        for (var index = 0; index < element.Children.Count; index++)
        {
            AddNodes(flow, element.Children[index], pageIndex, nodes);
        }

        nodes.Add(end);
    }

    /// <summary>Takes the identifier of a new scope.</summary>
    /// <returns>The identifier.</returns>
    private int NewScopeId()
    {
        var id = _nextScopeId;
        _nextScopeId++;
        return id;
    }

    /// <summary>Creates the node of a text run: a run node for text, an object node for an image.</summary>
    /// <param name="run">The text run.</param>
    /// <param name="runIndex">The index of the run on its page.</param>
    /// <param name="element">The flow element that holds the run.</param>
    /// <returns>The node, which lists the place of the run in the fixed order.</returns>
    private FlowNode CreateRunNode(FixedTextRun run, int runIndex, FixedFlowNode element)
    {
        var place = new FixedSomElement(run.Node, run.StartIndex, run.StartIndex + run.GlyphLength, runIndex);
        var node = new FlowNode(
            NewScopeId(),
            run.Glyphs is null ? FlowNodeType.Object : FlowNodeType.Run,
            run.Text.Length,
            run.Glyphs is null ? element : null,
            [place]);
        place.FlowNode = node;
        return node;
    }
}
