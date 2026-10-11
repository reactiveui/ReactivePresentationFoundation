// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeUpdater.cs.
using System.Text;
using System.Windows.Markup.Localizer;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>Replaces the elements and texts among the children of an element with new children, keeping every other child.</summary>
internal sealed class BamlChildMerger
{
    /// <summary>The key of the resource that is applied.</summary>
    private readonly BamlLocalizableResourceKey _key;

    /// <summary>The map of the tree.</summary>
    private readonly BamlTreeUpdateMap _treeMap;

    /// <summary>The element whose children are merged.</summary>
    private readonly BamlTreeNode _parent;

    /// <summary>The new children.</summary>
    private readonly List<BamlTreeNode> _newChildren;

    /// <summary>The text that has not been added to the element yet.</summary>
    private readonly StringBuilder _textBuffer = new();

    /// <summary>The Uids of the new child elements that no old child has taken yet.</summary>
    private HashSet<string> _uidSubstitutions;

    /// <summary>The index of the next new child.</summary>
    private int _nodeIndex;

    /// <summary>Initializes a new instance of the <see cref="BamlChildMerger"/> class.</summary>
    /// <param name="key">The key of the resource that is applied.</param>
    /// <param name="treeMap">The map of the tree.</param>
    /// <param name="parent">The element whose children are merged.</param>
    /// <param name="newChildren">The new children.</param>
    private BamlChildMerger(BamlLocalizableResourceKey key, BamlTreeUpdateMap treeMap, BamlTreeNode parent, List<BamlTreeNode> newChildren)
    {
        _key = key;
        _treeMap = treeMap;
        _parent = parent;
        _newChildren = newChildren;
    }

    /// <summary>Replaces the elements and texts among the children of an element with new children.</summary>
    /// <param name="key">The key of the resource that is applied.</param>
    /// <param name="treeMap">The map of the tree.</param>
    /// <param name="parent">The element.</param>
    /// <param name="newChildren">The new children.</param>
    internal static void Merge(BamlLocalizableResourceKey key, BamlTreeUpdateMap treeMap, BamlTreeNode parent, List<BamlTreeNode> newChildren) =>
        new BamlChildMerger(key, treeMap, parent, newChildren).Run();

    /// <summary>Merges the children.</summary>
    private void Run()
    {
        var oldChildren = _parent.Children;
        BamlTreeNode endNode = null;
        if (oldChildren is not null)
        {
            if (!TryCollectSubstitutions())
            {
                return;
            }

            _parent.ResetChildren(null);
            for (var i = 0; i < oldChildren.Count - 1; i++)
            {
                if (!TryMergeOldChild(oldChildren, i))
                {
                    return;
                }
            }

            endNode = oldChildren[^1];
        }

        while (_nodeIndex < _newChildren.Count)
        {
            AddNewChild(_newChildren[_nodeIndex]);
            _nodeIndex++;
        }

        FlushText();
        _parent.AddChild(endNode is BamlEndElementNode ? endNode : new BamlEndElementNode());
    }

    /// <summary>Collects the Uids of the elements among the new children.</summary>
    /// <returns>False when an element occurs twice.</returns>
    private bool TryCollectSubstitutions()
    {
        _uidSubstitutions = [];
        foreach (var node in _newChildren)
        {
            if (node is BamlStartElementNode { Uid: not null } element && !_uidSubstitutions.Add(element.Uid))
            {
                _treeMap.Resolver.RaiseErrorNotifyEvent(new(_key, BamlLocalizerError.DuplicateElement));
                return false;
            }
        }

        return true;
    }

    /// <summary>Merges one old child: a child element takes the new children up to the next element, a text is dropped, and anything else stays.</summary>
    /// <param name="oldChildren">The old children.</param>
    /// <param name="index">The index of the old child.</param>
    /// <returns>False when the old children and the new children do not have the same elements, in which case the old children are restored.</returns>
    private bool TryMergeOldChild(List<BamlTreeNode> oldChildren, int index)
    {
        var child = oldChildren[index];
        if (child is BamlTextNode)
        {
            return true;
        }

        if (child is not BamlStartElementNode element)
        {
            _parent.AddChild(child);
            return true;
        }

        if (element.Uid is not null && !_uidSubstitutions.Remove(element.Uid))
        {
            _parent.ResetChildren(oldChildren);
            _treeMap.Resolver.RaiseErrorNotifyEvent(new(_key, BamlLocalizerError.MismatchedElements));
            return false;
        }

        while (_nodeIndex < _newChildren.Count)
        {
            var newNode = _newChildren[_nodeIndex];
            _nodeIndex++;
            AddNewChild(newNode);
            if (newNode.NodeType == BamlNodeType.StartElement)
            {
                break;
            }
        }

        return true;
    }

    /// <summary>Adds a new child, which collects a text until the next node that is not a text.</summary>
    /// <param name="newNode">The new child.</param>
    private void AddNewChild(BamlTreeNode newNode)
    {
        if (newNode is BamlTextNode textNode)
        {
            _ = _textBuffer.Append(textNode.Content);
            return;
        }

        FlushText();
        _parent.AddChild(newNode);
    }

    /// <summary>Adds the collected text as a text node.</summary>
    private void FlushText()
    {
        if (_textBuffer.Length == 0)
        {
            return;
        }

        _parent.AddChild(new BamlTextNode(_textBuffer.ToString()));
        _ = _textBuffer.Clear();
    }
}

#nullable restore annotations
