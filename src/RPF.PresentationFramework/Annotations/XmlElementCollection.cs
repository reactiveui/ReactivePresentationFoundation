// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/XmlElementCollection.cs.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Xml;

namespace MS.Internal.Annotations;

/// <summary>The XML content of a resource: reports a reset when an element of the collection changes.</summary>
internal sealed class XmlElementCollection : ObservableCollection<XmlElement>
{
    /// <summary>The number of elements of the collection in each document.</summary>
    private readonly Dictionary<XmlDocument, int> _xmlDocsRefCounts = [];

    /// <summary>Removes all elements.</summary>
    protected override void ClearItems()
    {
        foreach (var item in this)
        {
            UnregisterForElement(item);
        }

        base.ClearItems();
    }

    /// <summary>Removes an element.</summary>
    /// <param name="index">The index of the element.</param>
    protected override void RemoveItem(int index)
    {
        UnregisterForElement(this[index]);
        base.RemoveItem(index);
    }

    /// <summary>Inserts an element that is not yet in the collection.</summary>
    /// <param name="index">The index to insert at.</param>
    /// <param name="item">The element.</param>
    protected override void InsertItem(int index, XmlElement item)
    {
        if (item is not null && Contains(item))
        {
            throw new ArgumentException("The XML node is already in the collection.", nameof(item));
        }

        base.InsertItem(index, item!);
        RegisterForElement(item);
    }

    /// <summary>Replaces an element with one that is not yet in the collection.</summary>
    /// <param name="index">The index of the element.</param>
    /// <param name="item">The new element.</param>
    protected override void SetItem(int index, XmlElement item)
    {
        if (item is not null && Contains(item))
        {
            throw new ArgumentException("The XML node is already in the collection.", nameof(item));
        }

        UnregisterForElement(this[index]);
        Items[index] = item!;
        OnCollectionReset();
        RegisterForElement(item);
    }

    /// <summary>Stops listening to the document of an element when no other element needs it.</summary>
    /// <param name="element">The element.</param>
    private void UnregisterForElement(XmlElement? element)
    {
        if (element is null || !_xmlDocsRefCounts.TryGetValue(element.OwnerDocument, out var count))
        {
            return;
        }

        if (count > 1)
        {
            _xmlDocsRefCounts[element.OwnerDocument] = count - 1;
            return;
        }

        element.OwnerDocument.NodeChanged -= OnNodeChanged;
        element.OwnerDocument.NodeInserted -= OnNodeChanged;
        element.OwnerDocument.NodeRemoved -= OnNodeChanged;
        _ = _xmlDocsRefCounts.Remove(element.OwnerDocument);
    }

    /// <summary>Starts listening to the document of an element.</summary>
    /// <param name="element">The element.</param>
    private void RegisterForElement(XmlElement? element)
    {
        if (element is null)
        {
            return;
        }

        if (_xmlDocsRefCounts.TryGetValue(element.OwnerDocument, out var count))
        {
            _xmlDocsRefCounts[element.OwnerDocument] = count + 1;
            return;
        }

        _xmlDocsRefCounts[element.OwnerDocument] = 1;
        element.OwnerDocument.NodeChanged += OnNodeChanged;
        element.OwnerDocument.NodeInserted += OnNodeChanged;
        element.OwnerDocument.NodeRemoved += OnNodeChanged;
    }

    /// <summary>Reports a reset when the changed node is in an element of the collection.</summary>
    /// <param name="sender">The document.</param>
    /// <param name="args">The change.</param>
    private void OnNodeChanged(object sender, XmlNodeChangedEventArgs args)
    {
        for (var current = args.Node; current is not null; current = current is XmlAttribute attribute ? attribute.OwnerElement : current.ParentNode)
        {
            if (current is XmlElement element && Contains(element))
            {
                OnCollectionReset();
                return;
            }
        }
    }

    /// <summary>Reports a reset.</summary>
    private void OnCollectionReset() => OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
}
