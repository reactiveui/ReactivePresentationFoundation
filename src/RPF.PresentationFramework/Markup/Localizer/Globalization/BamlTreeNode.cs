// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeNode.cs.
namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>A node of the BAML tree.</summary>
internal abstract class BamlTreeNode
{
    /// <summary>The state flags of the node.</summary>
    private BamlTreeNodeState _state;

    /// <summary>Initializes a new instance of the <see cref="BamlTreeNode"/> class.</summary>
    /// <param name="type">The type of the node.</param>
    protected BamlTreeNode(BamlNodeType type) => NodeType = type;

    /// <summary>Gets the state flags of a node.</summary>
    [Flags]
    private enum BamlTreeNodeState
    {
        /// <summary>The default state.</summary>
        None = 0,

        /// <summary>The content of the node has been formatted inline in the content of its parent.</summary>
        ContentFormatted = 1,

        /// <summary>The node has been visited once in a traversal such as serialization.</summary>
        NodeVisited = 2,

        /// <summary>The node cannot be identified uniquely, because it or its parent has a duplicate Uid.</summary>
        Unidentifiable = 4,
    }

    /// <summary>Gets or sets the type of the node.</summary>
    internal BamlNodeType NodeType { get; set; }

    /// <summary>Gets the children of the node, or null when it has none.</summary>
    internal List<BamlTreeNode> Children { get; private set; }

    /// <summary>Gets or sets the parent of the node.</summary>
    internal BamlTreeNode Parent { get; set; }

    /// <summary>Gets or sets a value indicating whether the content of the node has been formatted as part of the content of its parent.</summary>
    internal bool Formatted
    {
        get => HasState(BamlTreeNodeState.ContentFormatted);
        set => SetState(BamlTreeNodeState.ContentFormatted, value);
    }

    /// <summary>Gets or sets a value indicating whether the node has been visited, which detects a node that the tree reaches twice.</summary>
    internal bool Visited
    {
        get => HasState(BamlTreeNodeState.NodeVisited);
        set => SetState(BamlTreeNodeState.NodeVisited, value);
    }

    /// <summary>Gets or sets a value indicating whether the node cannot be identified uniquely in the tree.</summary>
    internal bool Unidentifiable
    {
        get => HasState(BamlTreeNodeState.Unidentifiable);
        set => SetState(BamlTreeNodeState.Unidentifiable, value);
    }

    /// <summary>Adds a child to the node.</summary>
    /// <param name="child">The child to add.</param>
    internal void AddChild(BamlTreeNode child)
    {
        Children ??= [];
        Children.Add(child);
        child.Parent = this;
    }

    /// <summary>Replaces the children of the node without changing the parent of the new children.</summary>
    /// <param name="children">The new children, or null for none.</param>
    internal void ResetChildren(List<BamlTreeNode> children) => Children = children;

    /// <summary>Creates a copy of the node without its children.</summary>
    /// <returns>The copy.</returns>
    internal abstract BamlTreeNode Copy();

    /// <summary>Writes the node.</summary>
    /// <param name="writer">The writer.</param>
    internal abstract void Serialize(BamlTreeWriter writer);

    /// <summary>Determines whether a state flag is set.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>Whether the flag is set.</returns>
    private bool HasState(BamlTreeNodeState flag) => (_state & flag) != 0;

    /// <summary>Sets or clears a state flag.</summary>
    /// <param name="flag">The flag.</param>
    /// <param name="value">Whether to set the flag.</param>
    private void SetState(BamlTreeNodeState flag, bool value) => _state = value ? _state | flag : _state & ~flag;
}

#nullable restore annotations
