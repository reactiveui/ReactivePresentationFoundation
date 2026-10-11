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

    /// <summary>Gets or sets the target type used to choose XPath's implicit scalar or collection path.</summary>
    internal Type? XmlTargetType { get; set; }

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

            return !_binding.HasExplicitPath && string.IsNullOrEmpty(_binding.Path.Path)
                ? ResolveImplicitXmlPath(selected)
                : selected;
        }
        catch (XPathException)
        {
            return DependencyProperty.UnsetValue;
        }
    }

    /// <summary>Chooses the default collection, node or text path according to the target property.</summary>
    /// <param name="selected">The selected XML nodes.</param>
    /// <returns>The value transferred through the ordinary converter pipeline.</returns>
    private object ResolveImplicitXmlPath(List<XmlNode> selected)
    {
        var targetType = XmlTargetType ?? typeof(object);
        if (targetType != typeof(string) && typeof(IEnumerable).IsAssignableFrom(targetType))
        {
            return selected;
        }

        if (selected.Count == 0)
        {
            return DependencyProperty.UnsetValue;
        }

        var node = selected[0];
        return targetType.IsInstanceOfType(node) ? node : node.InnerText;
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

        _xmlDocumentHandler = ObserveXmlDocument(document);
    }

    /// <summary>Starts observing a document through a handler that holds this observer weakly.</summary>
    /// <param name="document">The XML source document.</param>
    /// <returns>The handler that observes the document.</returns>
    private XmlNodeChangedEventHandler ObserveXmlDocument(XmlDocument document)
    {
        // The closure that the handler captures is created here and not in SetXmlDocument, which most transfers call without a document.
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
        document.NodeChanged += handler;
        document.NodeInserted += handler;
        document.NodeRemoved += handler;
        return handler;
    }
}
