// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeUpdater.cs.
using System.Reflection;
using System.Windows.Markup;
using System.Windows.Markup.Localizer;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>Finds the nodes that an update applies to, which are the nodes of the tree and the nodes that the update creates.</summary>
internal sealed class BamlTreeUpdateMap
{
    /// <summary>The initial capacity of the lookups of nodes that an update creates.</summary>
    private const int InitialCapacity = 8;

    /// <summary>The map of the original tree.</summary>
    private readonly BamlTreeMap _originalMap;

    /// <summary>The tree that is updated.</summary>
    private readonly BamlTree _tree;

    /// <summary>The index in the flat tree of the element that the update creates for each Uid.</summary>
    private readonly Dictionary<string, int> _uidToNewBamlNodeIndexMap = [with(capacity: InitialCapacity)];

    /// <summary>The index in the flat tree of the node that the update creates for each resource key.</summary>
    private readonly Dictionary<BamlLocalizableResourceKey, int> _keyToNewBamlNodeIndexMap = [with(capacity: InitialCapacity)];

    /// <summary>The content property of each type that was looked up.</summary>
    private Dictionary<string, string> _contentPropertyTable;

    /// <summary>Initializes a new instance of the <see cref="BamlTreeUpdateMap"/> class.</summary>
    /// <param name="map">The map of the original tree.</param>
    /// <param name="tree">The tree that is updated.</param>
    internal BamlTreeUpdateMap(BamlTreeMap map, BamlTree tree)
    {
        _originalMap = map;
        _tree = tree;
    }

    /// <summary>Gets the resources of the original tree.</summary>
    internal BamlLocalizationDictionary LocalizationDictionary => _originalMap.LocalizationDictionary;

    /// <summary>Gets the resolver.</summary>
    internal InternalBamlLocalizabilityResolver Resolver => _originalMap.Resolver;

    /// <summary>Finds the node of a resource key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The node, or null.</returns>
    internal BamlTreeNode MapKeyToBamlTreeNode(BamlLocalizableResourceKey key)
    {
        var node = _originalMap.MapKeyToBamlTreeNode(key, _tree);
        if (node is null && _keyToNewBamlNodeIndexMap.TryGetValue(key, out var bamlNodeIndex))
        {
            node = _tree[bamlNodeIndex];
        }

        return node;
    }

    /// <summary>Determines whether the update created the node of a resource key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the node is new.</returns>
    internal bool IsNewBamlTreeNode(BamlLocalizableResourceKey key) => _keyToNewBamlNodeIndexMap.ContainsKey(key);

    /// <summary>Finds the element node of a Uid.</summary>
    /// <param name="uid">The Uid.</param>
    /// <returns>The node, or null.</returns>
    internal BamlStartElementNode MapUidToBamlTreeElementNode(string uid)
    {
        var node = _originalMap.MapUidToBamlTreeElementNode(uid, _tree);
        if (node is null && _uidToNewBamlNodeIndexMap.TryGetValue(uid, out var bamlNodeIndex))
        {
            node = _tree[bamlNodeIndex] as BamlStartElementNode;
        }

        return node;
    }

    /// <summary>Adds a node that the update creates.</summary>
    /// <param name="uid">The Uid of the node when it is an element, otherwise null.</param>
    /// <param name="key">The resource key of the node.</param>
    /// <param name="node">The node.</param>
    internal void AddBamlTreeNode(string uid, BamlLocalizableResourceKey key, BamlTreeNode node)
    {
        _tree.AddTreeNode(node);
        if (uid is not null)
        {
            _uidToNewBamlNodeIndexMap[uid] = _tree.Size - 1;
        }

        _keyToNewBamlNodeIndexMap[key] = _tree.Size - 1;
    }

    /// <summary>Gets the name of the content property of a type.</summary>
    /// <param name="assemblyName">The full name of the assembly that defines the type.</param>
    /// <param name="fullTypeName">The full name of the type.</param>
    /// <returns>The name of the property, or null when the type has none or cannot be loaded.</returns>
    internal string GetContentProperty(string assemblyName, string fullTypeName)
    {
        if (_contentPropertyTable?.TryGetValue(fullTypeName, out var known) == true)
        {
            return known;
        }

        var type = FindType(assemblyName, fullTypeName);
        if (type is null)
        {
            return null;
        }

        var attributes = type.GetCustomAttributes(typeof(ContentPropertyAttribute), true);
        if (attributes.Length == 0)
        {
            return null;
        }

        var contentProperty = ((ContentPropertyAttribute)attributes[0]).Name;
        _contentPropertyTable ??= [with(capacity: InitialCapacity)];
        _contentPropertyTable[fullTypeName] = contentProperty;
        return contentProperty;
    }

    /// <summary>Loads a type by the full names of its assembly and of the type.</summary>
    /// <param name="assemblyName">The full name of the assembly.</param>
    /// <param name="fullTypeName">The full name of the type.</param>
    /// <returns>The type, or null when it cannot be loaded.</returns>
    private static Type FindType(string assemblyName, string fullTypeName)
    {
        if (string.IsNullOrEmpty(assemblyName))
        {
            return null;
        }

        try
        {
            return Assembly.Load(assemblyName).GetType(fullTypeName);
        }
        catch (Exception ex) when (ex is IOException or BadImageFormatException or ArgumentException)
        {
            return null;
        }
    }
}

#nullable restore annotations
