// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FlowNode.cs.
namespace System.Windows.Documents;

/// <summary>
/// A structural node in the flow order of a fixed document. The nodes lie in the flow order of the document, and their order is the reading order.
/// A scope is read from the nodes: <c>Start Run Start Run End End</c> is an element that holds a run and another element that holds a run.
/// WPF keeps the element of a Start, End or Object node, the length of a Run node and the page index of a Virtual or Noop node in one object, the cookie.
/// RPF keeps the length and the page index in <see cref="Value"/> so that no node boxes an integer, the element of the text object model in
/// <see cref="FixedElement"/>, and the flow element of the flow view of the page in <see cref="Element"/>.
/// </summary>
/// <param name="scopeId">The identifier of the scope of the node.</param>
/// <param name="type">The kind of the node.</param>
/// <param name="value">The number of characters of a Run node, or the page index of the other nodes.</param>
/// <param name="element">The flow element of a Start, End or Object node.</param>
/// <param name="places">The places in the fixed order that the node stands for.</param>
internal sealed class FlowNode(int scopeId, FlowNodeType type, int value, FixedFlowNode? element = null, FixedSomElement[]? places = null) : IComparable<FlowNode>
{
    /// <summary>Gets the position of the node in the flow order.</summary>
    internal int Fp { get; private set; }

    /// <summary>Gets the identifier of the scope that the node belongs to.</summary>
    internal int ScopeId { get; } = scopeId;

    /// <summary>Gets the kind of the node.</summary>
    internal FlowNodeType Type { get; } = type;

    /// <summary>Gets the number of characters of a Run node, or the page index of the other nodes.</summary>
    internal int Value { get; } = value;

    /// <summary>Gets the flow element of a Start, End or Object node; null for the other nodes.</summary>
    internal FixedFlowNode? Element { get; } = element;

    /// <summary>Gets the element of the text object model that the node starts, ends or is; null for the other nodes.</summary>
    internal FixedElement? FixedElement { get; private set; }

    /// <summary>Gets or sets the text of a Run node, which is as long as <see cref="Value"/>.</summary>
    internal string? Text { get; set; }

    /// <summary>Gets the places in the fixed order that the node stands for; null for a node that has no text.</summary>
    internal FixedSomElement[]? FixedSomElements { get; } = places;

    /// <summary>Compares two nodes by their position in the flow order.</summary>
    /// <param name="other">The other node; no node is after a missing one.</param>
    /// <returns>A negative number, zero or a positive number as this node is before, at or after the other.</returns>
    public int CompareTo(FlowNode? other)
    {
        if (other is null)
        {
            return 1;
        }

        return ReferenceEquals(this, other) ? 0 : Math.Sign(Fp - other.Fp);
    }

    /// <summary>Sets the position of the node in the flow order; only the flow map does it.</summary>
    /// <param name="fp">The position.</param>
    internal void SetFp(int fp) => Fp = fp;

    /// <summary>Moves the node one position later in the flow order; only the flow map does it.</summary>
    internal void IncreaseFp() => Fp++;

    /// <summary>Attaches the element of the text object model that the node starts, ends or is.</summary>
    /// <param name="element">The element.</param>
    internal void AttachElement(FixedElement element) => FixedElement = element;
}
