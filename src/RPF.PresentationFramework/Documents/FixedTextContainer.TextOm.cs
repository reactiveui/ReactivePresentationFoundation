// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextContainer.cs.
namespace System.Windows.Documents;

/// <content>The text object model of the container: the start and end positions, the element tree and the conversion between flow positions and text positions.</content>
internal sealed partial class FixedTextContainer
{
    /// <summary>The element that holds all elements of the document.</summary>
    private FixedElement? _containerElement;

    /// <summary>The position at the start of the container.</summary>
    private FixedTextPointer? _start;

    /// <summary>The position at the end of the container.</summary>
    private FixedTextPointer? _end;

    /// <summary>The view of the container.</summary>
    private ITextView? _textView;

    /// <summary>Gets the flow order of the pages and the structure of each page; it is made when it is first asked for, and again after <see cref="Invalidate"/>.</summary>
    internal FixedTextBuilder FixedTextBuilder => _builder ?? CreateBuilder();

    /// <summary>Gets the element that holds all elements of the document.</summary>
    internal FixedElement ContainerElement
    {
        get
        {
            _ = FixedTextBuilder;
            return _containerElement!;
        }
    }

    /// <inheritdoc/>
    bool ITextContainer.IsReadOnly => true;

    /// <inheritdoc/>
    ITextPointer ITextContainer.Start
    {
        get
        {
            if (source is FixedDocumentSequence sequence)
            {
                return ((ITextContainer)sequence.TextContainer).Start;
            }

            SyncVirtualPages();
            return _start!;
        }
    }

    /// <inheritdoc/>
    ITextPointer ITextContainer.End
    {
        get
        {
            if (source is FixedDocumentSequence sequence)
            {
                return ((ITextContainer)sequence.TextContainer).End;
            }

            SyncVirtualPages();
            return _end!;
        }
    }

    /// <inheritdoc/>
    DependencyObject? ITextContainer.Parent => source as DependencyObject;

    /// <inheritdoc/>
    uint ITextContainer.Generation => 0;

    /// <inheritdoc/>
    int ITextContainer.SymbolCount
    {
        get
        {
            var container = (ITextContainer)this;
            return container.Start.GetOffsetToPosition(container.End);
        }
    }

    /// <summary>
    /// Gets or sets the view of the container; the container makes a view over all its pages when none was set. The container of a sequence has the view of the
    /// container of the sequence.
    /// </summary>
    ITextView? ITextContainer.TextView
    {
        get => source is FixedDocumentSequence sequence ? ((ITextContainer)sequence.TextContainer).TextView : _textView ??= new FixedTextContainerView(this);
        set
        {
            if (source is FixedDocumentSequence sequence)
            {
                ((ITextContainer)sequence.TextContainer).TextView = value;
            }
            else
            {
                _textView = value;
            }
        }
    }

    /// <summary>Gets the view of the container.</summary>
    internal ITextView TextView => ((ITextContainer)this).TextView!;

    /// <inheritdoc/>
    void ITextContainer.BeginChange()
    {
    }

    /// <inheritdoc/>
    void ITextContainer.EndChange()
    {
    }

    /// <inheritdoc/>
    ITextPointer ITextContainer.CreatePointerAtOffset(int offset, LogicalDirection direction) => ((ITextContainer)this).Start.CreatePointer(offset, direction);

    /// <summary>Makes an element for a pair of positions and adds it to the element that holds it.</summary>
    /// <param name="parentElement">The element that holds the new element.</param>
    /// <param name="elementType">The logical type of the new element.</param>
    /// <param name="start">The position behind the start of the element.</param>
    /// <param name="end">The position before the end of the element.</param>
    /// <param name="embeddedObject">The embedded object, such as the address of an image.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <returns>The new element.</returns>
    internal static FixedElement OnNewFlowElement(
        FixedElement parentElement,
        FixedElement.ElementType elementType,
        FlowPosition start,
        FlowPosition end,
        object? embeddedObject,
        int pageIndex)
    {
        var element = new FixedElement(elementType, new(false, LogicalDirection.Backward, start), new(false, LogicalDirection.Forward, end), pageIndex);
        if (embeddedObject is not null)
        {
            element.SetObject(embeddedObject);
        }

        parentElement.Append(element);
        start.AttachElement(element);
        end.AttachElement(element);
        return element;
    }

    /// <summary>Gets the text position of a position that lies in a text run or next to an image.</summary>
    /// <param name="pointer">The position.</param>
    /// <param name="direction">The direction of the symbol to look at.</param>
    /// <returns>The page, the run and the offset in the run; null when the symbol is no text and no image.</returns>
    internal static FixedTextPosition? GetTextPosition(FixedTextPointer pointer, LogicalDirection direction) => GetPlaceOfFlow(pointer.FlowPosition, direction);

    /// <summary>Checks that a position belongs to this container.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The position as a fixed text pointer.</returns>
    internal FixedTextPointer VerifyPosition(ITextPointer position)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (source is FixedDocumentSequence)
        {
            throw new InvalidOperationException("The positions of a sequence belong to the container of the sequence.");
        }

        if (!ReferenceEquals(position.TextContainer, this))
        {
            throw new ArgumentException("'position' is not in the TextContainer associated with this object.", nameof(position));
        }

        return position as FixedTextPointer ?? throw new ArgumentException("'position' is not a TextPosition supplied by this TextContainer.", nameof(position));
    }

    /// <summary>Gets the index of the page that holds a position.</summary>
    /// <param name="textPointer">The position.</param>
    /// <returns>The page index; <see cref="int.MaxValue"/> for a position that is not a fixed text pointer.</returns>
    internal int GetPageNumber(ITextPointer textPointer) =>
        source is FixedDocumentSequence sequence ? GetSequencePageNumber(sequence, textPointer) : GetDocumentPageNumber(textPointer);

    /// <summary>Reads a page whose flow node is virtual, so that its nodes replace the virtual node.</summary>
    /// <param name="pageIndex">The page index.</param>
    /// <returns>True when the page was read now.</returns>
    internal bool EnsureTextOMForPage(int pageIndex)
    {
        var builder = FixedTextBuilder;
        if (pageIndex < 0 || pageIndex >= builder.PageCount || builder.GetPageStructure(pageIndex).Loaded)
        {
            return false;
        }

        return GetPageText(pageIndex) is not null;
    }

    /// <summary>Creates a position for a text position.</summary>
    /// <param name="position">The position as a page, a run and an offset.</param>
    /// <param name="gravity">The direction in which the new position clings.</param>
    /// <returns>The position; null when the page or the run does not exist.</returns>
    internal FixedTextPointer? CreatePointer(FixedTextPosition position, LogicalDirection gravity)
    {
        SyncVirtualPages();
        if (GetStructure(position.Page) is not { } structure || position.Run < 0 || position.Run >= structure.RunNodes.Length)
        {
            return null;
        }

        var node = structure.RunNodes[position.Run];
        GetRunSpan(node, position.Run, out var first, out var limit);
        return new(true, gravity, new(this, node, first + Math.Clamp(position.Offset, 0, limit - first)));
    }

    /// <summary>Finds the place of a run node that holds an offset of the node.</summary>
    /// <param name="places">The places of the node, by offset.</param>
    /// <param name="offset">The offset in the node.</param>
    /// <param name="direction">The direction in which the position clings; at the edge of two places it clings to the place that it looks at.</param>
    /// <returns>The index of the place.</returns>
    private static int FindPlace(FixedSomElement[] places, int offset, LogicalDirection direction)
    {
        var low = 0;
        var high = places.Length - 1;
        while (high > low)
        {
            var index = (high + low + 1) >> 1;
            if (places[index].OffsetInFlowNode > offset)
            {
                high = index - 1;
            }
            else
            {
                low = index;
            }
        }

        return direction == LogicalDirection.Backward && low > 0 && places[low].OffsetInFlowNode == offset ? low - 1 : low;
    }

    /// <summary>Gets the range of offsets of a flow node that one text run of a page covers.</summary>
    /// <param name="node">The flow node of the run.</param>
    /// <param name="run">The index of the text run on its page.</param>
    /// <param name="first">Receives the offset of the first character of the text run.</param>
    /// <param name="limit">Receives the offset behind the last character of the text run.</param>
    private static void GetRunSpan(FlowNode node, int run, out int first, out int limit)
    {
        first = 0;
        limit = node.Type == FlowNodeType.Run ? node.Value : 1;
        if (node.FixedSomElements is not { Length: > 1 } places)
        {
            return;
        }

        for (var index = 0; index < places.Length; index++)
        {
            if (places[index].RunIndex == run)
            {
                first = places[index].OffsetInFlowNode;
                limit = index + 1 < places.Length ? places[index + 1].OffsetInFlowNode : limit;
                return;
            }
        }
    }

    /// <summary>Gets the index of the page of a document that holds a position.</summary>
    /// <param name="textPointer">The position.</param>
    /// <returns>The page index; <see cref="int.MaxValue"/> for a position that is not a fixed text pointer.</returns>
    private int GetDocumentPageNumber(ITextPointer textPointer)
    {
        if (textPointer is not FixedTextPointer pointer)
        {
            return int.MaxValue;
        }

        if (pointer.CompareTo(((ITextContainer)this).Start) == 0)
        {
            return 0;
        }

        if (pointer.CompareTo(((ITextContainer)this).End) == 0)
        {
            return PageCount - 1;
        }

        pointer.FlowPosition.GetFlowNode(pointer.LogicalDirection, out var flowNode, out _);
        if (flowNode.Type == FlowNodeType.Boundary)
        {
            return flowNode.Fp > 0 ? PageCount - 1 : 0;
        }

        if (flowNode.Type is FlowNodeType.Virtual or FlowNodeType.Noop)
        {
            return flowNode.Value;
        }

        if (flowNode.FixedElement is { } element)
        {
            return element.PageIndex;
        }

        return FixedTextBuilder.GetFixedPosition(pointer.FlowPosition, pointer.LogicalDirection, out var fixedPosition) ? fixedPosition.Page : int.MaxValue;
    }

    /// <summary>Adds a virtual page to the flow order for each page that the document has and the flow order does not.</summary>
    private void SyncVirtualPages()
    {
        var builder = FixedTextBuilder;
        var count = PageCount;
        while (builder.PageCount < count)
        {
            builder.AddVirtualPage();
        }
    }

    /// <summary>Makes the flow order, the container element and the start and end positions.</summary>
    /// <returns>The builder of the flow order.</returns>
    private FixedTextBuilder CreateBuilder()
    {
        if (source is FixedDocumentSequence)
        {
            throw new InvalidOperationException("The text of a sequence is read from the containers of its documents and has no flow order of its own.");
        }

        var builder = new FixedTextBuilder(this);
        _builder = builder;
        _start = new(false, LogicalDirection.Backward, new(this, builder.FixedFlowMap.FlowStartEdge, 1));
        _end = new(false, LogicalDirection.Forward, new(this, builder.FixedFlowMap.FlowEndEdge, 0));
        _containerElement = new(FixedElement.ElementType.Container, _start, _end, int.MaxValue);
        _start.FlowPosition.AttachElement(_containerElement);
        _end.FlowPosition.AttachElement(_containerElement);
        return builder;
    }
}
