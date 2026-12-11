// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedFlowMap.cs.
namespace System.Windows.Documents;

/// <summary>
/// The flow order of a fixed document: the nodes that stand for the structure and text of all pages in reading order, so that the document reads as one
/// stream of symbols. A page that was not read yet is one virtual node. The first and the last node are boundary nodes.
/// <code>
/// B   PS V PE   PS S R E R PE   PS R S O O R E PE   B
/// </code>
/// </summary>
/// <remarks>
/// The mapping from the fixed order (a <see cref="FixedNode"/> and a character index) to the flow nodes that hold it, and the fixed order edges of WPF,
/// are not ported yet; the flow nodes list the places in the fixed order that they stand for in <see cref="FlowNode.FixedSomElements"/>.
/// </remarks>
internal sealed class FixedFlowMap
{
    /// <summary>The page of the fixed position that lies before all text.</summary>
    internal const int FixedOrderStartPage = int.MinValue;

    /// <summary>The page of the fixed position that lies after all text.</summary>
    internal const int FixedOrderEndPage = int.MaxValue;

    /// <summary>The element index of the fixed position that lies before all text of its page.</summary>
    internal const int FixedOrderStartVisual = int.MinValue;

    /// <summary>The element index of the fixed position that lies after all text of its page.</summary>
    internal const int FixedOrderEndVisual = int.MaxValue;

    /// <summary>The scope identifier of the boundary nodes.</summary>
    internal const int FlowOrderBoundaryScopeId = int.MinValue;

    /// <summary>The scope identifier of the virtual nodes.</summary>
    internal const int FlowOrderVirtualScopeId = -1;

    /// <summary>The nodes in reading order; the first and the last are the boundary nodes.</summary>
    private readonly List<FlowNode> _flowOrder = [];

    /// <summary>The places in the fixed order, by the node of the element on its page.</summary>
    private readonly Dictionary<FixedNode, List<FixedSomElement>> _mapping = [];

    /// <summary>The node whose places were found last.</summary>
    private FixedNode _cachedFixedNode;

    /// <summary>The places of <see cref="_cachedFixedNode"/>, or null when nothing was found yet.</summary>
    private List<FixedSomElement>? _cachedEntry;

    /// <summary>Initializes a new instance of the <see cref="FixedFlowMap"/> class with the two boundary nodes.</summary>
    internal FixedFlowMap()
    {
        FlowEndEdge = new(FlowOrderBoundaryScopeId, FlowNodeType.Boundary, 0);
        FlowStartEdge = new(FlowOrderBoundaryScopeId, FlowNodeType.Boundary, 0);
        _flowOrder.Add(FlowStartEdge);
        FlowStartEdge.SetFp(0);
        _flowOrder.Add(FlowEndEdge);
        FlowEndEdge.SetFp(1);
    }

    /// <summary>Gets the fixed node that lies before all text.</summary>
    internal static FixedNode FixedStartEdge { get; } = FixedNode.Create(FixedOrderStartPage, [FixedOrderStartVisual]);

    /// <summary>Gets the fixed node that lies after all text.</summary>
    internal static FixedNode FixedEndEdge { get; } = FixedNode.Create(FixedOrderEndPage, [FixedOrderEndVisual]);

    /// <summary>Gets the first node of the flow order.</summary>
    internal FlowNode FlowStartEdge { get; }

    /// <summary>Gets the last node of the flow order, which a node that is inserted at the end lies before.</summary>
    internal FlowNode FlowEndEdge { get; }

    /// <summary>Gets the number of nodes in the flow order.</summary>
    internal int FlowCount => _flowOrder.Count;

    /// <summary>Gets a node by its position in the flow order.</summary>
    /// <param name="fp">The position.</param>
    internal FlowNode this[int fp] => _flowOrder[fp];

    /// <summary>Inserts a node before another node, which moves the nodes from there one position later.</summary>
    /// <param name="nextFlow">The node that the new node is inserted before.</param>
    /// <param name="newFlow">The new node.</param>
    internal void FlowOrderInsertBefore(FlowNode nextFlow, FlowNode newFlow)
    {
        newFlow.SetFp(nextFlow.Fp);
        _flowOrder.Insert(newFlow.Fp, newFlow);
        for (var index = newFlow.Fp + 1; index < _flowOrder.Count; index++)
        {
            _flowOrder[index].IncreaseFp();
        }
    }

    /// <summary>Replaces a node by a set of nodes, which moves the nodes behind it.</summary>
    /// <param name="flowOld">The node that is replaced.</param>
    /// <param name="flowNew">The nodes that take its place.</param>
    internal void MappingReplace(FlowNode flowOld, List<FlowNode> flowNew)
    {
        var index = flowOld.Fp;
        _flowOrder.RemoveAt(index);
        _flowOrder.InsertRange(index, flowNew);
        Renumber(index);
    }

    /// <summary>Replaces the nodes of a page that was read by one virtual node, so that the page is read again; WPF never reads a page twice.</summary>
    /// <param name="first">The first node of the page.</param>
    /// <param name="last">The last node of the page.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <returns>The virtual node that took the place of the nodes.</returns>
    internal FlowNode MappingVirtualize(FlowNode first, FlowNode last, int pageIndex)
    {
        var virtualNode = new FlowNode(FlowOrderVirtualScopeId, FlowNodeType.Virtual, pageIndex);
        var index = first.Fp;
        for (var scan = first.Fp; scan <= last.Fp; scan++)
        {
            RemoveEntries(_flowOrder[scan]);
        }

        _flowOrder.RemoveRange(index, last.Fp - index + 1);
        _flowOrder.Insert(index, virtualNode);
        Renumber(index);
        return virtualNode;
    }

    /// <summary>Records the place in the fixed order of a text run or image, so that the flow node of a fixed position can be found.</summary>
    /// <param name="element">The place.</param>
    internal void AddFixedElement(FixedSomElement element)
    {
        ref var entry = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_mapping, element.FixedNode, out _);
        entry ??= [];
        entry.Add(element);
        _cachedEntry = null;
    }

    /// <summary>Gets the place in the fixed order of a character of an element of a page.</summary>
    /// <param name="fixedNode">The node of the element on its page.</param>
    /// <param name="offset">The index of the character in the Unicode string of the element.</param>
    /// <returns>The place whose characters include the offset (the end of a place counts); null when the page has none.</returns>
    internal FixedSomElement? MappingGetFixedSomElement(FixedNode fixedNode, int offset)
    {
        if (_cachedEntry is null || fixedNode != _cachedFixedNode)
        {
            _ = _mapping.TryGetValue(fixedNode, out _cachedEntry);
            _cachedFixedNode = fixedNode;
        }

        if (_cachedEntry is { } entry)
        {
            for (var index = 0; index < entry.Count; index++)
            {
                if (offset >= entry[index].StartIndex && offset <= entry[index].EndIndex)
                {
                    return entry[index];
                }
            }
        }

        return null;
    }

    /// <summary>Forgets the places of the text of a node that is taken out of the flow order.</summary>
    /// <param name="node">The node.</param>
    private void RemoveEntries(FlowNode node)
    {
        if (node.FixedSomElements is not { } places)
        {
            return;
        }

        for (var index = 0; index < places.Length; index++)
        {
            _ = _mapping.Remove(places[index].FixedNode);
        }

        _cachedEntry = null;
    }

    /// <summary>Gives the nodes from a position on the position they have in the flow order.</summary>
    /// <param name="from">The first position.</param>
    private void Renumber(int from)
    {
        for (var index = from; index < _flowOrder.Count; index++)
        {
            _flowOrder[index].SetFp(index);
        }
    }
}
