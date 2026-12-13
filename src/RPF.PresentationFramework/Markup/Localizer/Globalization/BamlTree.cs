// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeNode.cs.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// A tree of the records of a BAML stream. It keeps the structure of the stream for serialization and a flat list of the nodes
/// in depth first order, which the localization uses to find the nodes of a resource.
/// </summary>
internal sealed class BamlTree
{
    /// <summary>The nodes in depth first order.</summary>
    private List<BamlTreeNode> _nodeList;

    /// <summary>Initializes a new instance of the <see cref="BamlTree"/> class without nodes.</summary>
    internal BamlTree()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BamlTree"/> class on a root node.</summary>
    /// <param name="root">The root node.</param>
    /// <param name="size">The number of nodes of the tree.</param>
    /// <param name="version">The version header fields of the stream.</param>
    /// <param name="tables">The map table records of the stream.</param>
    /// <param name="mapTable">The definitions of the map table records.</param>
    /// <param name="namespaces">The namespace declarations of the stream.</param>
    internal BamlTree(BamlTreeNode root, int size, ushort[] version, List<BamlRecord> tables, BamlMapTable mapTable, BamlNamespaceContext namespaces)
    {
        Root = root;
        Version = version;
        Tables = tables;
        MapTable = mapTable;
        Namespaces = namespaces;
        _nodeList = [with(capacity: size)];
        _ = CreateInternalIndex(root, _nodeList, false);
    }

    /// <summary>Gets the root node.</summary>
    internal BamlTreeNode Root { get; private set; }

    /// <summary>Gets the version header fields of the stream.</summary>
    internal ushort[] Version { get; private set; }

    /// <summary>Gets the map table records of the stream, which are written before all other records.</summary>
    internal List<BamlRecord> Tables { get; private set; }

    /// <summary>Gets the definitions of the map table records.</summary>
    internal BamlMapTable MapTable { get; private set; }

    /// <summary>Gets the namespace declarations of the stream.</summary>
    internal BamlNamespaceContext Namespaces { get; private set; }

    /// <summary>Gets the number of nodes in the flat list.</summary>
    internal int Size => _nodeList.Count;

    /// <summary>Gets a node of the flat list.</summary>
    /// <param name="i">The index of the node.</param>
    /// <returns>The node.</returns>
    internal BamlTreeNode this[int i] => _nodeList[i];

    /// <summary>Creates a deep copy of the tree.</summary>
    /// <returns>The copy.</returns>
    internal BamlTree Copy()
    {
        BamlTree copy = new()
        {
            Version = Version,
            Tables = Tables,
            MapTable = MapTable.Clone(),
            Namespaces = Namespaces,
            _nodeList = [with(capacity: Size)],
        };
        copy.Root = CreateInternalIndex(Root, copy._nodeList, true);
        return copy;
    }

    /// <summary>
    /// Finds a type, defining it with new map table records when the stream does not know it. The type is loaded only when it is defined,
    /// so that a template type is defined with its serializer and a type that is not public with its flag, as WPF defines them.
    /// </summary>
    /// <param name="assemblyName">The full name of the assembly that defines the type.</param>
    /// <param name="typeFullName">The full name of the type.</param>
    /// <param name="output">The records that receive the definitions.</param>
    /// <returns>The type identifier.</returns>
    internal short EnsureType(string assemblyName, string typeFullName, List<BamlRecord> output) =>
        MapTable.TryGetTypeId(assemblyName, typeFullName, out var id)
            ? id
            : MapTable.EnsureType(assemblyName, typeFullName, BamlNamespaceContext.FindType(assemblyName, typeFullName), output);

    /// <summary>Finds an attribute, defining its owner type and the attribute with new map table records when the stream does not know them.</summary>
    /// <param name="assemblyName">The full name of the assembly that defines the owner type.</param>
    /// <param name="ownerTypeFullName">The full name of the type that owns the attribute.</param>
    /// <param name="name">The name of the attribute.</param>
    /// <param name="output">The records that receive the definitions.</param>
    /// <returns>The attribute identifier.</returns>
    internal short EnsureAttribute(string assemblyName, string ownerTypeFullName, string name, List<BamlRecord> output)
    {
        _ = EnsureType(assemblyName, ownerTypeFullName, output);
        return MapTable.EnsureAttribute(assemblyName, ownerTypeFullName, name, output);
    }

    /// <summary>Adds a node to the flat list.</summary>
    /// <param name="node">The node.</param>
    internal void AddTreeNode(BamlTreeNode node) => _nodeList.Add(node);

    /// <summary>Appends a node and its descendants to a flat list, optionally copying them.</summary>
    /// <param name="node">The node.</param>
    /// <param name="nodeList">The list that receives the nodes.</param>
    /// <param name="copy">Whether to create copies of the nodes.</param>
    /// <returns>The node, or its copy.</returns>
    private static BamlTreeNode CreateInternalIndex(BamlTreeNode node, List<BamlTreeNode> nodeList, bool copy)
    {
        var children = node.Children;
        var current = node;
        if (copy)
        {
            current = node.Copy();
            if (children is not null)
            {
                current.ResetChildren([with(capacity: children.Count)]);
            }
        }

        nodeList.Add(current);
        if (children is null)
        {
            return current;
        }

        foreach (var original in children)
        {
            var child = CreateInternalIndex(original, nodeList, copy);
            if (copy)
            {
                child.Parent = current;
                current.Children.Add(child);
            }
        }

        return current;
    }
}

#nullable restore annotations
