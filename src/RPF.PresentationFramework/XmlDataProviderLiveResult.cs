// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xml;

namespace System.Windows.Data;

/// <summary>Maintains the observable, read-only node selection for one provider query.</summary>
internal sealed class XmlDataProviderLiveResult : ReadOnlyObservableCollection<XmlNode>
{
    /// <summary>Stores the mutable collection behind the read-only result.</summary>
    private readonly ObservableCollection<XmlNode> _nodes;

    /// <summary>Stores the document whose completed mutations are observed.</summary>
    private XmlDocument? _document;

    /// <summary>Stores the active selection expression.</summary>
    private string? _xpath;

    /// <summary>Stores the query namespace resolver.</summary>
    private XmlNamespaceManager? _namespaces;

    /// <summary>Prevents nested DOM notifications from editing a notifying collection.</summary>
    private bool _synchronizing;

    /// <summary>Initializes a new instance of the <see cref="XmlDataProviderLiveResult"/> class.</summary>
    /// <param name="nodes">The initial selection.</param>
    internal XmlDataProviderLiveResult(XmlNodeList? nodes)
        : this(new ObservableCollection<XmlNode>(Snapshot(nodes)))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XmlDataProviderLiveResult"/> class.</summary>
    /// <param name="nodes">The mutable result storage.</param>
    private XmlDataProviderLiveResult(ObservableCollection<XmlNode> nodes)
        : base(nodes) => _nodes = nodes;

    /// <summary>Copies a lazy node selection before listeners can change the document.</summary>
    /// <param name="nodes">The selected nodes.</param>
    /// <returns>The selected node identities in document order.</returns>
    internal static List<XmlNode> Snapshot(XmlNodeList? nodes)
    {
        var snapshot = new List<XmlNode>();
        if (nodes is not null)
        {
            foreach (XmlNode node in nodes)
            {
                snapshot.Add(node);
            }
        }

        return snapshot;
    }

    /// <summary>Begins observing a successfully published query's document.</summary>
    /// <param name="document">The queried document.</param>
    /// <param name="xpath">The selection expression.</param>
    /// <param name="namespaces">The namespace resolver.</param>
    internal void Start(XmlDocument document, string? xpath, XmlNamespaceManager? namespaces)
    {
        _document = document;
        _xpath = string.IsNullOrEmpty(xpath) ? "/" : xpath;
        _namespaces = namespaces;
        document.NodeInserted += OnNodeChanged;
        document.NodeRemoved += OnNodeChanged;
        document.NodeChanged += OnNodeChanged;
    }

    /// <summary>Stops observing a retired input without changing the published snapshot.</summary>
    internal void Stop()
    {
        var document = _document;
        _document = null;
        if (document is null)
        {
            return;
        }

        document.NodeInserted -= OnNodeChanged;
        document.NodeRemoved -= OnNodeChanged;
        document.NodeChanged -= OnNodeChanged;
    }

    /// <summary>Selects the current nodes of the document; an empty document or an invalid query selects nothing.</summary>
    /// <param name="document">The observed document.</param>
    /// <returns>The selected nodes, or null.</returns>
    private XmlNodeList? SelectCurrentNodes(XmlDocument document)
    {
        if (document.DocumentElement is null)
        {
            return null;
        }

        try
        {
            return _namespaces is null ? document.SelectNodes(_xpath!) : document.SelectNodes(_xpath!, _namespaces);
        }
        catch (System.Xml.XPath.XPathException)
        {
            return null;
        }
    }

    /// <summary>Determines whether the selection still observes its input.</summary>
    /// <returns>Whether an input document is active.</returns>
    private bool IsActive() => _document is not null;

    /// <summary>Synchronizes membership after a complete DOM mutation.</summary>
    /// <param name="sender">The document raising the mutation.</param>
    /// <param name="e">The DOM mutation.</param>
    private void OnNodeChanged(object? sender, XmlNodeChangedEventArgs e)
    {
        if (_synchronizing)
        {
            return;
        }

        _synchronizing = true;
        try
        {
            if (_document is not null)
            {
                Synchronize(Snapshot(SelectCurrentNodes(_document)));
            }
        }
        finally
        {
            _synchronizing = false;
        }
    }

    /// <summary>Changes only membership that differs, retaining the selected node identities.</summary>
    /// <param name="selection">The complete current selection.</param>
    private void Synchronize(List<XmlNode> selection)
    {
        for (var index = 0; index < selection.Count && IsActive(); ++index)
        {
            var node = selection[index];
            if (index < _nodes.Count && ReferenceEquals(_nodes[index], node))
            {
                continue;
            }

            var existing = _nodes.IndexOf(node);
            if (existing >= index)
            {
                while (index < existing && IsActive())
                {
                    --existing;
                    _nodes.RemoveAt(index);
                }
            }
            else
            {
                _nodes.Insert(index, node);
            }
        }

        while (_nodes.Count > selection.Count && IsActive())
        {
            _nodes.RemoveAt(selection.Count);
        }
    }
}
