// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FlowNode.cs.
namespace System.Windows.Documents;

/// <summary>
/// A structural node in the flow order of a fixed document. The nodes lie in the flow order of the document, and their order is the reading order.
/// A scope is read from the nodes: <c>Start Run Start Run End End</c> is an element that holds a run and another element that holds a run.
/// WPF keeps the element of a Start, End or Object node, the length of a Run node and the page index of a Virtual or Noop node in one object, the cookie.
/// RPF keeps the length and the page index in <see cref="Value"/> so that no node boxes an integer, and the element in <see cref="Element"/>;
/// the element is the flow element of the flow view of the page, because RPF has no <c>FixedElement</c> yet.
/// </summary>
/// <param name="scopeId">The identifier of the scope of the node.</param>
/// <param name="type">The kind of the node.</param>
/// <param name="value">The number of characters of a Run node, or the page index of the other nodes.</param>
/// <param name="element">The flow element of a Start, End or Object node.</param>
/// <param name="places">The places in the fixed order that a Run or Object node stands for.</param>
internal sealed class FlowNode(int scopeId, FlowNodeType type, int value, FixedFlowNode? element = null, FixedSomElement[]? places = null)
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

    /// <summary>Gets the places in the fixed order that the node stands for; null for a node that has no text.</summary>
    internal FixedSomElement[]? FixedSomElements { get; } = places;

    /// <summary>Sets the position of the node in the flow order; only the flow map does it.</summary>
    /// <param name="fp">The position.</param>
    internal void SetFp(int fp) => Fp = fp;

    /// <summary>Moves the node one position later in the flow order; only the flow map does it.</summary>
    internal void IncreaseFp() => Fp++;
}
