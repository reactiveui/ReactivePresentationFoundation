// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeMap.cs.
using System.Globalization;
using System.Windows.Markup.Localizer;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>Maps the nodes of a BAML tree to the localizable resources they stand for and back.</summary>
internal sealed class BamlTreeMap
{
    /// <summary>The builder of the resources.</summary>
    private readonly LocalizableResourceBuilder _localizableResourceBuilder;

    /// <summary>The tree.</summary>
    private readonly BamlTree _tree;

    /// <summary>The index in the flat tree of the node of each resource key.</summary>
    private Dictionary<BamlLocalizableResourceKey, int> _keyToBamlNodeIndexMap;

    /// <summary>The index in the flat tree of the element node of each Uid.</summary>
    private Dictionary<string, int> _uidToBamlNodeIndexMap;

    /// <summary>The resources of the tree.</summary>
    private BamlLocalizationDictionary _localizableResources;

    /// <summary>Initializes a new instance of the <see cref="BamlTreeMap"/> class.</summary>
    /// <param name="localizer">The localizer that receives the errors.</param>
    /// <param name="tree">The tree.</param>
    /// <param name="resolver">The resolver of the caller, or null.</param>
    /// <param name="comments">The localization comment document, or null.</param>
    internal BamlTreeMap(BamlLocalizer localizer, BamlTree tree, BamlLocalizabilityResolver resolver, TextReader comments)
    {
        _tree = tree;
        Resolver = new(localizer, resolver, comments);
        _localizableResourceBuilder = new(Resolver);
    }

    /// <summary>Gets the resources of the tree.</summary>
    internal BamlLocalizationDictionary LocalizationDictionary
    {
        get
        {
            EnsureMap();
            return _localizableResources;
        }
    }

    /// <summary>Gets the resolver that the localization uses.</summary>
    internal InternalBamlLocalizabilityResolver Resolver { get; }

    /// <summary>Gets the resource key of a node.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The key, or null when the node has no key.</returns>
    internal static BamlLocalizableResourceKey GetKey(BamlTreeNode node) => node.NodeType switch
    {
        BamlNodeType.StartElement => GetElementKey((BamlStartElementNode)node),
        BamlNodeType.Property => GetPropertyKey((BamlPropertyNode)node),
        BamlNodeType.LiteralContent => GetLiteralContentKey((BamlLiteralContentNode)node),
        _ => null,
    };

    /// <summary>Finds the node of a resource key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="tree">The tree, which may be a copy of the tree of the map.</param>
    /// <returns>The node, or null.</returns>
    internal BamlTreeNode MapKeyToBamlTreeNode(BamlLocalizableResourceKey key, BamlTree tree) =>
        _keyToBamlNodeIndexMap.TryGetValue(key, out var bamlNodeIndex) ? tree[bamlNodeIndex] : null;

    /// <summary>Finds the element node of a Uid.</summary>
    /// <param name="uid">The Uid.</param>
    /// <param name="tree">The tree, which may be a copy of the tree of the map.</param>
    /// <returns>The node, or null.</returns>
    internal BamlStartElementNode MapUidToBamlTreeElementNode(string uid, BamlTree tree) =>
        _uidToBamlNodeIndexMap.TryGetValue(uid, out var bamlNodeIndex) ? tree[bamlNodeIndex] as BamlStartElementNode : null;

    /// <summary>Creates the maps and the resources if that has not happened yet.</summary>
    internal void EnsureMap()
    {
        if (_localizableResources is not null)
        {
            return;
        }

        Resolver.InitLocalizabilityCache();
        _keyToBamlNodeIndexMap = [with(capacity: _tree.Size)];
        _uidToBamlNodeIndexMap = [with(capacity: _tree.Size)];
        _localizableResources = new();
        for (var i = 0; i < _tree.Size; i++)
        {
            MapNode(i, _tree[i]);
        }

        Resolver.ReleaseLocalizabilityCache();
    }

    /// <summary>Gets the key of an element.</summary>
    /// <param name="elementNode">The element.</param>
    /// <returns>The key, or null when the element has no Uid.</returns>
    private static BamlLocalizableResourceKey GetElementKey(BamlStartElementNode elementNode) => elementNode.Uid is null
        ? null
        : new(elementNode.Uid, elementNode.TypeFullName, BamlConst.ContentSuffix, elementNode.AssemblyName);

    /// <summary>Gets the key of a property.</summary>
    /// <param name="propertyNode">The property.</param>
    /// <returns>The key, or null when the element of the property has no Uid.</returns>
    private static BamlLocalizableResourceKey GetPropertyKey(BamlPropertyNode propertyNode)
    {
        if (propertyNode.Parent is not BamlStartElementNode { Uid: not null } parent)
        {
            return null;
        }

        // The compiler may compile duplicated properties into BAML under the same element, so repeated properties are numbered.
        var uid = propertyNode.Index <= 0
            ? parent.Uid
            : string.Create(CultureInfo.InvariantCulture, $"{parent.Uid}.{propertyNode.PropertyName}_{propertyNode.Index}");
        return new(uid, propertyNode.OwnerTypeFullName, propertyNode.PropertyName, propertyNode.AssemblyName);
    }

    /// <summary>Gets the key of literal content.</summary>
    /// <param name="literalNode">The literal content.</param>
    /// <returns>The key, or null when the element of the content has no Uid.</returns>
    private static BamlLocalizableResourceKey GetLiteralContentKey(BamlLiteralContentNode literalNode) =>
        literalNode.Parent is BamlStartElementNode { Uid: not null } parent
            ? new(parent.Uid, parent.TypeFullName, BamlConst.LiteralContentSuffix, parent.AssemblyName)
            : null;

    /// <summary>Adds the resource of a node to the maps.</summary>
    /// <param name="index">The index of the node in the flat tree.</param>
    /// <param name="currentNode">The node.</param>
    private void MapNode(int index, BamlTreeNode currentNode)
    {
        if (currentNode.Unidentifiable)
        {
            return;
        }

        if (currentNode is BamlStartElementNode classNode)
        {
            Resolver.AddClassAndAssembly(classNode.TypeFullName, classNode.AssemblyName);
        }

        var key = GetKey(currentNode);
        if (key is null)
        {
            return;
        }

        if (currentNode.NodeType == BamlNodeType.StartElement && !_uidToBamlNodeIndexMap.TryAdd(key.Uid, index))
        {
            MarkDuplicate(key, currentNode);
            return;
        }

        _keyToBamlNodeIndexMap.Add(key, index);
        if (_localizableResources.RootElementKey is null && currentNode.NodeType == BamlNodeType.StartElement
            && currentNode.Parent is { NodeType: BamlNodeType.StartDocument })
        {
            _localizableResources.SetRootElementKey(key);
        }

        var resource = _localizableResourceBuilder.BuildFromNode(key, currentNode);
        if (resource is null)
        {
            return;
        }

        _localizableResources.Add(key, resource);
    }

    /// <summary>Reports an element with a Uid that another element has, and marks the element and its properties unidentifiable.</summary>
    /// <param name="key">The key of the element.</param>
    /// <param name="currentNode">The element.</param>
    private void MarkDuplicate(BamlLocalizableResourceKey key, BamlTreeNode currentNode)
    {
        Resolver.RaiseErrorNotifyEvent(new(key, BamlLocalizerError.DuplicateUid));
        currentNode.Unidentifiable = true;
        if (currentNode.Children is null)
        {
            return;
        }

        foreach (var child in currentNode.Children)
        {
            if (child.NodeType != BamlNodeType.StartElement)
            {
                child.Unidentifiable = true;
            }
        }
    }
}

#nullable restore annotations
