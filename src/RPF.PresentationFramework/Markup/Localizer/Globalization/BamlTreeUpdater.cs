// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeUpdater.cs.
using System.Windows.Markup.Localizer;
using System.Xml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>Applies localized resources to a BAML tree.</summary>
internal static class BamlTreeUpdater
{
    /// <summary>Applies a dictionary of localized resources to a tree.</summary>
    /// <param name="tree">The tree, which is changed.</param>
    /// <param name="treeMap">The map of the original tree.</param>
    /// <param name="dictionary">The localized resources.</param>
    internal static void UpdateTree(BamlTree tree, BamlTreeMap treeMap, BamlLocalizationDictionary dictionary)
    {
        if (dictionary.Count <= 0)
        {
            return;
        }

        BamlTreeUpdateMap updateMap = new(treeMap, tree);
        CreateMissingBamlTreeNode(dictionary, updateMap);

        // A resource that refers to an element that a later resource creates is applied once all the others are.
        List<KeyValuePair<BamlLocalizableResourceKey, BamlLocalizableResource>> deferredResources = [];
        var enumerator = dictionary.GetEnumerator();
        while (enumerator.MoveNext())
        {
            if (!ApplyChangeToBamlTree(enumerator.Key, enumerator.Value, updateMap))
            {
                deferredResources.Add(new(enumerator.Key, enumerator.Value));
            }
        }

        foreach (var entry in deferredResources)
        {
            _ = ApplyChangeToBamlTree(entry.Key, entry.Value, updateMap);
        }
    }

    /// <summary>Creates the nodes of the resources that the tree does not have.</summary>
    /// <param name="dictionary">The localized resources.</param>
    /// <param name="treeMap">The map of the tree.</param>
    private static void CreateMissingBamlTreeNode(BamlLocalizationDictionary dictionary, BamlTreeUpdateMap treeMap)
    {
        var enumerator = dictionary.GetEnumerator();
        while (enumerator.MoveNext())
        {
            var key = enumerator.Key;
            if (treeMap.MapKeyToBamlTreeNode(key) is not null)
            {
                continue;
            }

            if (key.PropertyName == BamlConst.ContentSuffix)
            {
                CreateMissingElement(key, treeMap);
            }
            else
            {
                BamlTreeNode newNode = key.PropertyName == BamlConst.LiteralContentSuffix
                    ? new BamlLiteralContentNode(enumerator.Value.Content)
                    : new BamlPropertyNode(
                        treeMap.Resolver.ResolveAssemblyFromClass(key.ClassName),
                        key.ClassName,
                        key.PropertyName,
                        enumerator.Value.Content,
                        RPF.Baml.BamlAttributeUsage.Default);
                treeMap.AddBamlTreeNode(null, key, newNode);
            }
        }
    }

    /// <summary>Creates the element of a resource that the tree does not have.</summary>
    /// <param name="key">The key of the resource.</param>
    /// <param name="treeMap">The map of the tree.</param>
    private static void CreateMissingElement(BamlLocalizableResourceKey key, BamlTreeUpdateMap treeMap)
    {
        if (treeMap.MapUidToBamlTreeElementNode(key.Uid) is not null)
        {
            return;
        }

        BamlStartElementNode newNode = new(treeMap.Resolver.ResolveAssemblyFromClass(key.ClassName), key.ClassName, false, false);
        newNode.AddChild(new BamlDefAttributeNode(BamlConst.DefinitionUid, key.Uid));
        TryAddContentPropertyToNewElement(treeMap, newNode);
        newNode.AddChild(new BamlEndElementNode());
        treeMap.AddBamlTreeNode(key.Uid, key, newNode);
    }

    /// <summary>Applies the change of one resource to the tree.</summary>
    /// <param name="key">The key of the resource.</param>
    /// <param name="resource">The resource.</param>
    /// <param name="treeMap">The map of the tree.</param>
    /// <returns>False when the change must wait until the element that it refers to exists, otherwise true.</returns>
    private static bool ApplyChangeToBamlTree(BamlLocalizableResourceKey key, BamlLocalizableResource resource, BamlTreeUpdateMap treeMap)
    {
        if (resource is null || resource.Content is null || !resource.Modifiable)
        {
            return true;
        }

        if (!treeMap.LocalizationDictionary.Contains(key) && !treeMap.IsNewBamlTreeNode(key))
        {
            return true;
        }

        var node = treeMap.MapKeyToBamlTreeNode(key);
        return node.NodeType switch
        {
            BamlNodeType.LiteralContent => ApplyLiteralContent((BamlLiteralContentNode)node, key, resource, treeMap),
            BamlNodeType.Property => ApplyProperty((BamlPropertyNode)node, key, resource, treeMap),
            BamlNodeType.StartElement => ApplyElement(node, key, resource, treeMap),
            _ => true,
        };
    }

    /// <summary>Applies a resource to the content of an element, which changes the children of the element when the content differs.</summary>
    /// <param name="node">The element.</param>
    /// <param name="key">The key of the resource.</param>
    /// <param name="resource">The resource.</param>
    /// <param name="treeMap">The map of the tree.</param>
    /// <returns>True, because an element exists when its content is applied.</returns>
    private static bool ApplyElement(BamlTreeNode node, BamlLocalizableResourceKey key, BamlLocalizableResource resource, BamlTreeUpdateMap treeMap)
    {
        if (treeMap.LocalizationDictionary.TryGetValue(key, out var value) && resource.Content == value.Content)
        {
            return true;
        }

        ReArrangeChildren(key, node, resource.Content, treeMap);
        return true;
    }

    /// <summary>Applies a resource to literal content.</summary>
    /// <param name="literalNode">The literal content.</param>
    /// <param name="key">The key of the resource.</param>
    /// <param name="resource">The resource.</param>
    /// <param name="treeMap">The map of the tree.</param>
    /// <returns>False when the element of the content does not exist yet.</returns>
    private static bool ApplyLiteralContent(
        BamlLiteralContentNode literalNode,
        BamlLocalizableResourceKey key,
        BamlLocalizableResource resource,
        BamlTreeUpdateMap treeMap)
    {
        literalNode.Content = BamlResourceContentUtil.UnescapeString(resource.Content);
        if (literalNode.Parent is not null)
        {
            return true;
        }

        var parent = treeMap.MapUidToBamlTreeElementNode(key.Uid);
        parent?.AddChild(literalNode);
        return parent is not null;
    }

    /// <summary>Applies a resource to a property.</summary>
    /// <param name="propertyNode">The property.</param>
    /// <param name="key">The key of the resource.</param>
    /// <param name="resource">The resource.</param>
    /// <param name="treeMap">The map of the tree.</param>
    /// <returns>False when the element of the property does not exist yet.</returns>
    private static bool ApplyProperty(BamlPropertyNode propertyNode, BamlLocalizableResourceKey key, BamlLocalizableResource resource, BamlTreeUpdateMap treeMap)
    {
        propertyNode.Value = BamlResourceContentUtil.UnescapeString(resource.Content);
        if (propertyNode.Parent is not null)
        {
            return true;
        }

        var parent = treeMap.MapUidToBamlTreeElementNode(key.Uid);
        parent?.InsertProperty(propertyNode);
        return parent is not null;
    }

    /// <summary>Replaces the children of an element with the elements and texts of a translation.</summary>
    /// <param name="key">The key of the resource.</param>
    /// <param name="node">The element.</param>
    /// <param name="translation">The translated content.</param>
    /// <param name="treeMap">The map of the tree.</param>
    private static void ReArrangeChildren(BamlLocalizableResourceKey key, BamlTreeNode node, string translation, BamlTreeUpdateMap treeMap)
    {
        if (!TrySplitXmlContent(key, translation, treeMap, out var nodes))
        {
            return;
        }

        BamlChildMerger.Merge(key, treeMap, node, nodes);
    }

    /// <summary>Splits translated content into text and element nodes.</summary>
    /// <param name="key">The key of the resource.</param>
    /// <param name="content">The translated content.</param>
    /// <param name="bamlTreeMap">The map of the tree.</param>
    /// <param name="list">The nodes.</param>
    /// <returns>Whether the content could be used.</returns>
    private static bool TrySplitXmlContent(BamlLocalizableResourceKey key, string content, BamlTreeUpdateMap bamlTreeMap, out List<BamlTreeNode> list)
    {
        list = [];
        XmlDocument doc = new();
        var succeed = true;
        try
        {
            doc.LoadXml($"<ROOT>{content}</ROOT>");
            if (doc.FirstChild is XmlElement { HasChildNodes: true } root)
            {
                for (var i = 0; i < root.ChildNodes.Count && succeed; i++)
                {
                    succeed = GetBamlTreeNodeFromXmlNode(key, root.ChildNodes[i], bamlTreeMap, list);
                }
            }
        }
        catch (XmlException)
        {
            bamlTreeMap.Resolver.RaiseErrorNotifyEvent(new(key, BamlLocalizerError.SubstitutionAsPlaintext));
            succeed = GetBamlTreeNodeFromText(key, content, bamlTreeMap, list);
        }

        return succeed;
    }

    /// <summary>Creates the nodes of an XML node of translated content.</summary>
    /// <param name="key">The key of the resource.</param>
    /// <param name="node">The XML node.</param>
    /// <param name="bamlTreeMap">The map of the tree.</param>
    /// <param name="newChildrenList">The list that receives the nodes.</param>
    /// <returns>Whether the nodes could be created.</returns>
    private static bool GetBamlTreeNodeFromXmlNode(BamlLocalizableResourceKey key, XmlNode node, BamlTreeUpdateMap bamlTreeMap, List<BamlTreeNode> newChildrenList)
    {
        if (node.NodeType == XmlNodeType.Text)
        {
            return GetBamlTreeNodeFromText(key, node.Value, bamlTreeMap, newChildrenList);
        }

        if (node is not XmlElement child)
        {
            return true;
        }

        var className = bamlTreeMap.Resolver.ResolveFormattingTagToClass(child.Name);
        var assemblyName = string.IsNullOrEmpty(className) ? null : bamlTreeMap.Resolver.ResolveAssemblyFromClass(className);
        if (string.IsNullOrEmpty(className) || string.IsNullOrEmpty(assemblyName))
        {
            bamlTreeMap.Resolver.RaiseErrorNotifyEvent(new(key, BamlLocalizerError.UnknownFormattingTag));
            return false;
        }

        if (!TryGetFormattingElement(key, child, className, assemblyName, bamlTreeMap, out var bamlNode))
        {
            return false;
        }

        newChildrenList.Add(bamlNode);
        if (!child.HasChildNodes)
        {
            return true;
        }

        List<BamlTreeNode> list = [];
        for (var i = 0; i < child.ChildNodes.Count; i++)
        {
            if (!GetBamlTreeNodeFromXmlNode(key, child.ChildNodes[i], bamlTreeMap, list))
            {
                return false;
            }
        }

        BamlChildMerger.Merge(key, bamlTreeMap, bamlNode, list);
        return true;
    }

    /// <summary>Finds or creates the element of a formatting tag.</summary>
    /// <param name="key">The key of the resource.</param>
    /// <param name="child">The XML element of the tag.</param>
    /// <param name="className">The full name of the class of the tag.</param>
    /// <param name="assemblyName">The full name of the assembly of the class.</param>
    /// <param name="bamlTreeMap">The map of the tree.</param>
    /// <param name="bamlNode">The element.</param>
    /// <returns>False when the Uid of the tag belongs to an element of another class.</returns>
    private static bool TryGetFormattingElement(
        BamlLocalizableResourceKey key,
        XmlElement child,
        string className,
        string assemblyName,
        BamlTreeUpdateMap bamlTreeMap,
        out BamlStartElementNode bamlNode)
    {
        string tagUid = null;
        if (child.HasAttributes)
        {
            tagUid = child.GetAttribute(BamlConst.DefinitionUid);
            if (!string.IsNullOrEmpty(tagUid))
            {
                tagUid = BamlResourceContentUtil.UnescapeString(tagUid);
            }
        }

        bamlNode = tagUid is null ? null : bamlTreeMap.MapUidToBamlTreeElementNode(tagUid);
        if (bamlNode is not null)
        {
            if (bamlNode.TypeFullName == className)
            {
                return true;
            }

            bamlTreeMap.Resolver.RaiseErrorNotifyEvent(new(key, BamlLocalizerError.DuplicateUid));
            return false;
        }

        bamlNode = new(assemblyName, className, false, false);
        if (tagUid is not null)
        {
            bamlTreeMap.AddBamlTreeNode(tagUid, new(tagUid, className, BamlConst.ContentSuffix, assemblyName), bamlNode);
            bamlNode.AddChild(new BamlDefAttributeNode(BamlConst.DefinitionUid, tagUid));
        }

        TryAddContentPropertyToNewElement(bamlTreeMap, bamlNode);
        bamlNode.AddChild(new BamlEndElementNode());
        return true;
    }

    /// <summary>Creates the nodes of a text of translated content, which can hold placeholders of child elements.</summary>
    /// <param name="key">The key of the resource.</param>
    /// <param name="content">The text.</param>
    /// <param name="bamlTreeMap">The map of the tree.</param>
    /// <param name="newChildrenList">The list that receives the nodes.</param>
    /// <returns>Whether the nodes could be created.</returns>
    private static bool GetBamlTreeNodeFromText(BamlLocalizableResourceKey key, string content, BamlTreeUpdateMap bamlTreeMap, List<BamlTreeNode> newChildrenList)
    {
        var tokens = BamlResourceContentUtil.ParseChildPlaceholder(content);
        if (tokens.Length == 0)
        {
            bamlTreeMap.Resolver.RaiseErrorNotifyEvent(new(key, BamlLocalizerError.IncompleteElementPlaceholder));
            return false;
        }

        var succeed = true;
        foreach (var token in tokens)
        {
            if (token.Type == BamlStringToken.TokenType.Text)
            {
                newChildrenList.Add(new BamlTextNode(token.Value));
                continue;
            }

            var node = bamlTreeMap.MapUidToBamlTreeElementNode(token.Value);
            if (node is not null)
            {
                newChildrenList.Add(node);
            }
            else
            {
                bamlTreeMap.Resolver.RaiseErrorNotifyEvent(new(new(token.Value, string.Empty, string.Empty), BamlLocalizerError.InvalidUid));
                succeed = false;
            }
        }

        return succeed;
    }

    /// <summary>Adds the node of the content property to an element that was created.</summary>
    /// <param name="bamlTreeMap">The map of the tree.</param>
    /// <param name="bamlNode">The element.</param>
    private static void TryAddContentPropertyToNewElement(BamlTreeUpdateMap bamlTreeMap, BamlStartElementNode bamlNode)
    {
        var contentProperty = bamlTreeMap.GetContentProperty(bamlNode.AssemblyName, bamlNode.TypeFullName);
        if (string.IsNullOrEmpty(contentProperty))
        {
            return;
        }

        bamlNode.AddChild(new BamlContentPropertyNode(bamlNode.AssemblyName, bamlNode.TypeFullName, contentProperty));
    }
}

#nullable restore annotations
