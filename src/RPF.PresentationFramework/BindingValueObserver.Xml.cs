// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xml;
using System.Xml.XPath;

namespace System.Windows.Data;

/// <summary>Composes XPath selection with ordinary CLR property-path observation.</summary>
internal sealed partial class BindingValueObserver
{
    /// <summary>Retains the document whose changes invalidate the selected nodes.</summary>
    private XmlDocument? _xmlDocument;

    /// <summary>Retains the weak document callback without retaining the binding target.</summary>
    private XmlNodeChangedEventHandler? _xmlDocumentHandler;

    /// <summary>Selects the XML nodes on which the CLR path is evaluated.</summary>
    /// <param name="source">The resolved binding source.</param>
    /// <returns>The query result or the original source when no query is configured.</returns>
    private object? ResolveXmlQuery(object source)
    {
        if (string.IsNullOrEmpty(_binding.XPath))
        {
            SetXmlDocument(null);
            return source;
        }

        var node = source as XmlNode;
        SetXmlDocument(node?.OwnerDocument ?? node as XmlDocument);
        if (node is null)
        {
            return null;
        }

        try
        {
            var manager = Binding.GetXmlNamespaceManager(_target);
            var nodes = manager is null ? node.SelectNodes(_binding.XPath) : node.SelectNodes(_binding.XPath, manager);
            List<XmlNode> selected = [];
            if (nodes is not null)
            {
                foreach (XmlNode selectedNode in nodes)
                {
                    selected.Add(selectedNode);
                }
            }

            return selected;
        }
        catch (XPathException)
        {
            return DependencyProperty.UnsetValue;
        }
    }

    /// <summary>Replaces document observation when the XML source changes or is detached.</summary>
    /// <param name="document">The next XML source document.</param>
    private void SetXmlDocument(XmlDocument? document)
    {
        if ((_target is FrameworkElement && !_observeVisualSource) || (_target is not FrameworkElement && !_observeNonvisualSource))
        {
            document = null;
        }

        if (ReferenceEquals(document, _xmlDocument))
        {
            return;
        }

        if (_xmlDocument is { } previous)
        {
            previous.NodeChanged -= _xmlDocumentHandler;
            previous.NodeInserted -= _xmlDocumentHandler;
            previous.NodeRemoved -= _xmlDocumentHandler;
        }

        _xmlDocument = document;
        _xmlDocumentHandler = null;
        if (document is null)
        {
            return;
        }

        var weakObserver = new WeakReference<BindingValueObserver>(this);
        XmlNodeChangedEventHandler? handler = null;
        handler = (sender, args) =>
        {
            if (weakObserver.TryGetTarget(out var observer))
            {
                observer.RequestChange();
            }
            else
            {
                document.NodeChanged -= handler;
                document.NodeInserted -= handler;
                document.NodeRemoved -= handler;
            }
        };
        _xmlDocumentHandler = handler;
        document.NodeChanged += handler;
        document.NodeInserted += handler;
        document.NodeRemoved += handler;
    }
}
