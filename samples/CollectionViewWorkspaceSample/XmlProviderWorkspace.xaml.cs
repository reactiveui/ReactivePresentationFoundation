// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using System.Xml;

namespace CollectionViewWorkspaceSample;

/// <summary>Demonstrates a live XPath-backed collection and document mutations.</summary>
public partial class XmlProviderWorkspace : UserControl
{
    /// <summary>The number of initial items.</summary>
    private const int InitialCount = 2;

    /// <summary>The number of items after insertion.</summary>
    private const int AddedCount = 3;

    /// <summary>The item added by the workspace.</summary>
    private const string AddedItem = "Gamma";

    /// <summary>The XPath provider supplying the list.</summary>
    private readonly XmlDataProvider _provider;

    /// <summary>The document currently edited by the workspace.</summary>
    private XmlDocument _document;

    /// <summary>Initializes a new instance of the <see cref="XmlProviderWorkspace"/> class.</summary>
    public XmlProviderWorkspace()
    {
        InitializeComponent();
        _document = CreateDocument();
        _provider = new XmlDataProvider { IsAsynchronous = false, Document = _document, XPath = "/root/item" };
        _ = BindingOperations.SetBinding(XmlItems, ItemsControl.ItemsSourceProperty, new Binding { Source = _provider });
    }

    /// <summary>Gets the most recent deterministic scenario receipt.</summary>
    public string LastReceipt { get; private set; } = "xml-provider-not-run";

    /// <summary>Checks initial selection, live insertion, removal and result identity.</summary>
    /// <returns>Whether the live collection passed the checks.</returns>
    public async Task<bool> RunScenarioAsync()
    {
        _document = CreateDocument();
        _provider.Document = _document;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var result = _provider.Data;
        var initial = XmlItems.Items.Count == InitialCount && ItemText(0) == "Alpha" && ItemText(1) == "Beta";
        AddItem();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var added = XmlItems.Items.Count == AddedCount && ItemText(AddedCount - 1) == AddedItem && ReferenceEquals(result, _provider.Data);
        RemoveFirst();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var removed = XmlItems.Items.Count == InitialCount && ItemText(0) == "Beta" && ItemText(1) == AddedItem && ReferenceEquals(result, _provider.Data);
        var passed = initial && added && removed;
        LastReceipt = $"xml-provider[{passed}] initial={initial},added={added},removed={removed}";
        XmlStatus.Text = LastReceipt;
        return passed;
    }

    /// <summary>Creates the initial document.</summary>
    /// <returns>The editable document.</returns>
    private static XmlDocument CreateDocument()
    {
        var document = new XmlDocument { XmlResolver = null };
        document.LoadXml("<root><item>Alpha</item><item>Beta</item></root>");
        return document;
    }

    /// <summary>Gets the displayed node's text.</summary>
    /// <param name="index">The item index.</param>
    /// <returns>The node text, or null.</returns>
    private string? ItemText(int index) => XmlItems.Items[index] is XmlNode node ? node.InnerText : null;

    /// <summary>Adds a node to the document.</summary>
    private void AddItem()
    {
        var item = _document.CreateElement("item");
        item.InnerText = AddedItem;
        _ = _document.DocumentElement!.AppendChild(item);
    }

    /// <summary>Removes the first node when one exists.</summary>
    private void RemoveFirst()
    {
        if (_document.DocumentElement?.FirstChild is not { } item)
        {
            return;
        }

        _ = _document.DocumentElement.RemoveChild(item);
    }

    /// <summary>Adds an item from the visible command.</summary>
    /// <param name="sender">The command source.</param>
    /// <param name="args">The routed event.</param>
    private void OnAdd(object sender, RoutedEventArgs args) => AddItem();

    /// <summary>Removes the first item from the visible command.</summary>
    /// <param name="sender">The command source.</param>
    /// <param name="args">The routed event.</param>
    private void OnRemove(object sender, RoutedEventArgs args) => RemoveFirst();
}
