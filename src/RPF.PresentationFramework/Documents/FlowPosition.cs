// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FlowPosition.cs.
using System.Windows.Controls;

namespace System.Windows.Documents;

/// <summary>
/// A position in the flow order of a fixed document: a flow node and an offset in it. A Run node has one position for each character boundary,
/// any other node is one symbol with the offsets zero (before) and one (after). The end of a node and the start of the next are the same place.
/// Moving over a virtual node reads its page.
/// </summary>
internal sealed class FlowPosition : IComparable<FlowPosition>
{
    /// <summary>The container that owns the flow order.</summary>
    private readonly FixedTextContainer _container;

    /// <summary>The flow node of the position.</summary>
    private FlowNode _flowNode;

    /// <summary>The offset in the flow node.</summary>
    private int _offset;

    /// <summary>Initializes a new instance of the <see cref="FlowPosition"/> class.</summary>
    /// <param name="container">The container that owns the flow order.</param>
    /// <param name="node">The flow node.</param>
    /// <param name="offset">The offset in the node.</param>
    internal FlowPosition(FixedTextContainer container, FlowNode node, int offset)
    {
        _container = container;
        _flowNode = node;
        _offset = offset;
    }

    /// <summary>Gets the container that owns the flow order.</summary>
    internal FixedTextContainer TextContainer => _container;

    /// <summary>Gets a value indicating whether the node of the position is a boundary node.</summary>
    internal bool IsBoundary => _flowNode.Type == FlowNodeType.Boundary;

    /// <summary>Gets a value indicating whether the node of the position starts a scope.</summary>
    internal bool IsStart => _flowNode.Type == FlowNodeType.Start;

    /// <summary>Gets a value indicating whether the node of the position ends a scope.</summary>
    internal bool IsEnd => _flowNode.Type == FlowNodeType.End;

    /// <summary>Gets a value indicating whether the node of the position is one symbol: a scope start or end, or an object.</summary>
    internal bool IsSymbol => _flowNode.Type is FlowNodeType.Start or FlowNodeType.End or FlowNodeType.Object;

    /// <summary>Gets a value indicating whether the node of the position is a text run.</summary>
    internal bool IsRun => _flowNode.Type == FlowNodeType.Run;

    /// <summary>Gets a value indicating whether the node of the position is an object.</summary>
    internal bool IsObject => _flowNode.Type == FlowNodeType.Object;

    /// <summary>Gets the flow node of the position.</summary>
    internal FlowNode FlowNode => _flowNode;

    /// <summary>Gets the length of the node in positions: the characters of a run, one for any other node.</summary>
    private int NodeLength => IsRun ? _flowNode.Value : 1;

    /// <summary>Gets the flow order of the document.</summary>
    private FixedFlowMap FlowMap => _container.FixedTextBuilder.FixedFlowMap;

    /// <summary>Compares the position with another one, which counts positions at the end of a node and the start of the next as equal.</summary>
    /// <param name="other">The other position; no position is after a missing one.</param>
    /// <returns>A negative number, zero or a positive number as this position is before, at or after the other.</returns>
    public int CompareTo(FlowPosition? other) => other is null ? 1 : OverlapAwareCompare(other);

    /// <summary>Tells whether a node is the virtual node of a page that was not read.</summary>
    /// <param name="flowNode">The node.</param>
    /// <returns>True when it is.</returns>
    internal static bool IsVirtual(FlowNode flowNode) => flowNode.Type == FlowNodeType.Virtual;

    /// <summary>Creates a position at the same place.</summary>
    /// <returns>The position.</returns>
    internal FlowPosition Clone() => new(_container, _flowNode, _offset);

    /// <summary>Gets the distance in positions to another position.</summary>
    /// <param name="flow">The other position.</param>
    /// <returns>The distance, which is negative when the other position is before this one.</returns>
    internal int GetDistance(FlowPosition flow)
    {
        if (_flowNode.Fp == flow._flowNode.Fp)
        {
            return flow._offset - _offset;
        }

        var sign = OverlapAwareCompare(flow);
        FlowPosition scan;
        FlowPosition end;
        if (sign == -1)
        {
            scan = Clone();
            end = flow;
        }
        else
        {
            scan = flow.Clone();
            end = this;
        }

        var distance = 0;
        while (!scan.IsSamePosition(end))
        {
            if (scan._flowNode.Fp == end._flowNode.Fp)
            {
                distance += end._offset - scan._offset;
                break;
            }

            distance += scan.Scan(LogicalDirection.Forward, -1);
        }

        return sign * -1 * distance;
    }

    /// <summary>Gets what lies next to the position.</summary>
    /// <param name="dir">The direction.</param>
    /// <returns>The kind of symbol.</returns>
    internal TextPointerContext GetPointerContext(LogicalDirection dir)
    {
        var node = _flowNode;
        if (dir == LogicalDirection.Forward)
        {
            if (_offset == NodeLength)
            {
                node = GetNextFlowNode();
            }
        }
        else if (_offset == 0)
        {
            node = GetPreviousFlowNode();
        }

        return node is null ? TextPointerContext.None : ToContext(node.Type);
    }

    /// <summary>Gets the number of characters of the text run next to the position, up to the edge of the node.</summary>
    /// <param name="dir">The direction.</param>
    /// <returns>The number of characters.</returns>
    internal int GetTextRunLength(LogicalDirection dir)
    {
        var flow = GetClingPosition(dir);
        return dir == LogicalDirection.Forward ? flow.NodeLength - flow._offset : flow._offset;
    }

    /// <summary>Copies the text run next to the position.</summary>
    /// <param name="dir">The direction.</param>
    /// <param name="maxLength">The largest number of characters to copy.</param>
    /// <param name="chars">The buffer.</param>
    /// <param name="startIndex">The index in the buffer to start at.</param>
    /// <returns>The number of characters copied.</returns>
    internal int GetTextInRun(LogicalDirection dir, int maxLength, char[] chars, int startIndex)
    {
        var flow = GetClingPosition(dir);
        var remaining = dir == LogicalDirection.Forward ? flow.NodeLength - flow._offset : flow._offset;
        maxLength = Math.Min(maxLength, remaining);
        var text = flow._flowNode.Text.AsSpan();
        var from = dir == LogicalDirection.Forward ? flow._offset : flow._offset - maxLength;
        text.Slice(from, maxLength).CopyTo(chars.AsSpan(startIndex));
        return maxLength;
    }

    /// <summary>Gets the text run next to the position, up to the edge of the node.</summary>
    /// <param name="dir">The direction.</param>
    /// <returns>The text.</returns>
    internal string GetTextInRun(LogicalDirection dir)
    {
        var flow = GetClingPosition(dir);
        var text = flow._flowNode.Text.AsSpan(0, flow.NodeLength);
        return dir == LogicalDirection.Forward ? new(text[flow._offset..]) : new(text[..flow._offset]);
    }

    /// <summary>Gets the object of the element or embedded object next to the position; the picture of an image has the size of the rectangle of the image on the page.</summary>
    /// <param name="dir">The direction.</param>
    /// <returns>The object; an empty string for a node that holds nothing.</returns>
    internal object? GetAdjacentElement(LogicalDirection dir)
    {
        var node = GetClingPosition(dir)._flowNode;
        if (node.Type == FlowNodeType.Noop)
        {
            return string.Empty;
        }

        var obj = node.FixedElement?.GetObject();
        if (node.Type == FlowNodeType.Object && obj is Image image)
        {
            SetImageSize(image, node);
        }

        return obj;
    }

    /// <summary>Gets the element whose start or end is next to the position.</summary>
    /// <param name="dir">The direction.</param>
    /// <returns>The element.</returns>
    internal FixedElement? GetElement(LogicalDirection dir) => GetClingPosition(dir)._flowNode.FixedElement;

    /// <summary>Gets the element that holds the position: the nearest start before the position that no end closes.</summary>
    /// <returns>The element; the container element when no element holds the position.</returns>
    internal FixedElement GetScopingElement()
    {
        var scan = Clone();
        var nested = 0;
        while (scan._flowNode.Fp > 0 && !IsVirtual(FlowMap[scan._flowNode.Fp - 1]))
        {
            var context = scan.GetPointerContext(LogicalDirection.Backward);
            if (context == TextPointerContext.None)
            {
                break;
            }

            if (context == TextPointerContext.ElementStart)
            {
                if (nested == 0)
                {
                    return scan.GetClingPosition(LogicalDirection.Backward)._flowNode.FixedElement!;
                }

                nested--;
            }
            else if (context == TextPointerContext.ElementEnd)
            {
                nested++;
            }

            _ = scan.Move(LogicalDirection.Backward);
        }

        return _container.ContainerElement;
    }

    /// <summary>Moves the position by a number of positions.</summary>
    /// <param name="distance">The distance; negative to move backward.</param>
    /// <returns>True when the position moved the whole distance; otherwise it stays where it was.</returns>
    internal bool Move(int distance)
    {
        var dir = distance >= 0 ? LogicalDirection.Forward : LogicalDirection.Backward;
        distance = Math.Abs(distance);
        var startNode = _flowNode;
        var startOffset = _offset;
        while (distance > 0)
        {
            var scanned = Scan(dir, distance);
            if (scanned == 0)
            {
                _flowNode = startNode;
                _offset = startOffset;
                return false;
            }

            distance -= scanned;
        }

        return true;
    }

    /// <summary>Moves the position over the next node, or to the edge of the node that it is in.</summary>
    /// <param name="dir">The direction.</param>
    /// <returns>True when the position moved.</returns>
    internal bool Move(LogicalDirection dir) => Scan(dir, -1) > 0;

    /// <summary>Moves the position to another position.</summary>
    /// <param name="flow">The other position.</param>
    internal void MoveTo(FlowPosition flow)
    {
        _flowNode = flow._flowNode;
        _offset = flow._offset;
    }

    /// <summary>Attaches an element of the text object model to the node of the position.</summary>
    /// <param name="element">The element.</param>
    internal void AttachElement(FixedElement element) => _flowNode.AttachElement(element);

    /// <summary>Gets the node and the offset that the position clings to.</summary>
    /// <param name="direction">The direction.</param>
    /// <param name="flowNode">Receives the node.</param>
    /// <param name="offsetStart">Receives the offset in the node.</param>
    internal void GetFlowNode(LogicalDirection direction, out FlowNode flowNode, out int offsetStart)
    {
        // The node and offset of the cling position, without the copy of the position that GetClingPosition makes.
        if (direction == LogicalDirection.Forward)
        {
            if (_offset == NodeLength && GetNextFlowNode() is { } next)
            {
                flowNode = next;
                offsetStart = 0;
                return;
            }
        }
        else if (_offset == 0 && GetPreviousFlowNode() is { } previous)
        {
            flowNode = previous;
            offsetStart = previous.Type == FlowNodeType.Run ? previous.Value : 1;
            return;
        }

        flowNode = _flowNode;
        offsetStart = _offset;
    }

    /// <summary>Gets the run and object nodes between this position and a later one.</summary>
    /// <param name="end">The later position.</param>
    /// <param name="flowNodes">Receives the nodes.</param>
    /// <param name="offsetStart">Receives the offset in the first node.</param>
    /// <param name="offsetEnd">Receives the offset in the last node.</param>
    internal void GetFlowNodes(FlowPosition end, out List<FlowNode> flowNodes, out int offsetStart, out int offsetEnd)
    {
        offsetEnd = 0;
        var scan = GetClingPosition(LogicalDirection.Forward);
        offsetStart = scan._offset;
        flowNodes = [];
        var distance = GetDistance(end);
        while (distance > 0)
        {
            distance -= scan.Scan(LogicalDirection.Forward, distance);
            if (scan.IsRun || scan.IsObject)
            {
                flowNodes.Add(scan._flowNode);
                offsetEnd = scan._offset;
            }
        }
    }

    /// <summary>Gets the position at the same place that clings to the node in a direction: at a node edge, the position in the next or previous node.</summary>
    /// <param name="dir">The direction.</param>
    /// <returns>The position.</returns>
    internal FlowPosition GetClingPosition(LogicalDirection dir)
    {
        var flow = Clone();
        if (dir == LogicalDirection.Forward)
        {
            if (_offset == NodeLength && GetNextFlowNode() is { } next)
            {
                flow._flowNode = next;
                flow._offset = 0;
            }
        }
        else if (_offset == 0 && GetPreviousFlowNode() is { } previous)
        {
            flow._flowNode = previous;
            flow._offset = flow.NodeLength;
        }

        return flow;
    }

    /// <summary>Gets the kind of symbol that a node is.</summary>
    /// <param name="type">The type of the node.</param>
    /// <returns>The kind of symbol.</returns>
    private static TextPointerContext ToContext(FlowNodeType type) => type switch
    {
        FlowNodeType.Start => TextPointerContext.ElementStart,
        FlowNodeType.End => TextPointerContext.ElementEnd,
        FlowNodeType.Run => TextPointerContext.Text,
        FlowNodeType.Object or FlowNodeType.Noop => TextPointerContext.EmbeddedElement,
        _ => TextPointerContext.None,
    };

    /// <summary>Gives the picture of an image the size of the rectangle of the image on its page.</summary>
    /// <param name="image">The picture.</param>
    /// <param name="node">The object node of the image.</param>
    private void SetImageSize(Image image, FlowNode node)
    {
        if (node.FixedSomElements is not { Length: > 0 } places)
        {
            return;
        }

        var pageIndex = places[0].FixedNode.Page;
        var runs = _container.GetRuns(pageIndex);
        if (places[0].RunIndex >= runs.Count || _container.GetPage(pageIndex) is not { } page)
        {
            return;
        }

        var bounds = FixedSomImage.GetBounds(runs[places[0].RunIndex].Element, page);
        if (!bounds.IsEmpty)
        {
            image.Width = bounds.Width;
            image.Height = bounds.Height;
        }
    }

    /// <summary>Moves the position over a node or part of a node.</summary>
    /// <param name="dir">The direction.</param>
    /// <param name="limit">The largest number of positions to move; negative for no limit.</param>
    /// <returns>The number of positions moved; zero at the end of the flow order.</returns>
    private int Scan(LogicalDirection dir, int limit)
    {
        if (limit == 0)
        {
            return 0;
        }

        return dir == LogicalDirection.Forward ? ScanForward(limit) : ScanBackward(limit);
    }

    /// <summary>Moves the position forward over a node or part of a node.</summary>
    /// <param name="limit">The largest number of positions to move; negative for no limit.</param>
    /// <returns>The number of positions moved; zero at the end of the flow order.</returns>
    private int ScanForward(int limit)
    {
        int scanned;
        if (_offset == NodeLength || _flowNode.Type == FlowNodeType.Boundary)
        {
            if (GetNextFlowNode() is not { } next)
            {
                return 0;
            }

            _flowNode = next;
            scanned = NodeLength;
        }
        else
        {
            scanned = NodeLength - _offset;
        }

        _offset = NodeLength;
        if (limit > 0 && scanned > limit)
        {
            _offset -= scanned - limit;
            scanned = limit;
        }

        return scanned;
    }

    /// <summary>Moves the position backward over a node or part of a node.</summary>
    /// <param name="limit">The largest number of positions to move; negative for no limit.</param>
    /// <returns>The number of positions moved; zero at the start of the flow order.</returns>
    private int ScanBackward(int limit)
    {
        int scanned;
        if (_offset == 0 || _flowNode.Type == FlowNodeType.Boundary)
        {
            if (GetPreviousFlowNode() is not { } previous)
            {
                return 0;
            }

            _flowNode = previous;
            scanned = NodeLength;
        }
        else
        {
            scanned = _offset;
        }

        _offset = 0;
        if (limit > 0 && scanned > limit)
        {
            _offset += scanned - limit;
            scanned = limit;
        }

        return scanned;
    }

    /// <summary>Gets the node before the node of the position, reading its page when it is virtual.</summary>
    /// <returns>The node; null at the start of the flow order.</returns>
    private FlowNode? GetPreviousFlowNode()
    {
        if (_flowNode.Fp <= 1)
        {
            return null;
        }

        var flow = FlowMap[_flowNode.Fp - 1];
        if (IsVirtual(flow))
        {
            _ = _container.EnsureTextOMForPage(flow.Value);
            flow = FlowMap[_flowNode.Fp - 1];
        }

        return flow.Type != FlowNodeType.Boundary ? flow : null;
    }

    /// <summary>Gets the node after the node of the position, reading its page when it is virtual.</summary>
    /// <returns>The node; null at the end of the flow order.</returns>
    private FlowNode? GetNextFlowNode()
    {
        if (_flowNode.Fp >= FlowMap.FlowCount - 1)
        {
            return null;
        }

        var flow = FlowMap[_flowNode.Fp + 1];
        if (IsVirtual(flow))
        {
            _ = _container.EnsureTextOMForPage(flow.Value);
            flow = FlowMap[_flowNode.Fp + 1];
        }

        return flow.Type != FlowNodeType.Boundary ? flow : null;
    }

    /// <summary>Tells whether another position is at the same place.</summary>
    /// <param name="flow">The other position.</param>
    /// <returns>True when it is.</returns>
    private bool IsSamePosition(FlowPosition flow) => OverlapAwareCompare(flow) == 0;

    /// <summary>Compares two positions; the end of a node and the start of the next node are the same place.</summary>
    /// <param name="flow">The other position.</param>
    /// <returns>A negative number, zero or a positive number as this position is before, at or after the other.</returns>
    private int OverlapAwareCompare(FlowPosition flow)
    {
        if (ReferenceEquals(this, flow))
        {
            return 0;
        }

        var comparison = _flowNode.CompareTo(flow._flowNode);
        if (comparison < 0)
        {
            if (_flowNode.Fp == flow._flowNode.Fp - 1 && _offset == NodeLength && flow._offset == 0)
            {
                return 0;
            }
        }
        else if (comparison > 0)
        {
            if (flow._flowNode.Fp == _flowNode.Fp - 1 && flow._offset == flow.NodeLength && _offset == 0)
            {
                return 0;
            }
        }
        else
        {
            comparison = _offset.CompareTo(flow._offset);
        }

        return comparison;
    }
}
