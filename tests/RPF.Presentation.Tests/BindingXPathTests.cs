// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Data;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Checks XML selection before ordinary CLR property-path evaluation.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class BindingXPathTests
{
    /// <summary>The edited node content.</summary>
    private const string Changed = "changed";

    /// <summary>The unavailable query fallback.</summary>
    private const string Fallback = "fallback";

    /// <summary>XPath selects nodes before the CLR path reads the first result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QuerySelectsNodesBeforeClrPath()
    {
        var document = Load("<root><item>first</item><item>second</item></root>");
        var target = Bind(document, "/root/item[2]");
        await Assert.That(target.Text).IsEqualTo("second");
    }

    /// <summary>The target's attached manager resolves XPath prefixes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueryUsesAttachedNamespaceManager()
    {
        var document = Load("<root xmlns='urn:items'><item>selected</item></root>");
        var manager = new XmlNamespaceManager(document.NameTable);
        manager.AddNamespace("p", "urn:items");
        var target = new TextBlock();
        Binding.SetXmlNamespaceManager(target, manager);
        var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(XmlNode.InnerText)) { Source = document, XPath = "/p:root/p:item" });
        expression.UpdateTarget();
#if NATIVE_WPF
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(static () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
#endif
        await Assert.That(target.Text).IsEqualTo("selected");
    }

    /// <summary>Document edits refresh both selection and the selected node's value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DocumentMutationRefreshesQuery()
    {
        var document = Load("<root><item>first</item></root>");
        var target = Bind(document, "/root/item");
        document.DocumentElement!.FirstChild!.InnerText = Changed;
        await Assert.That(target.Text).IsEqualTo(Changed);
        document.DocumentElement.RemoveAll();
        await Assert.That(target.Text).IsEqualTo(Fallback);
        var item = document.CreateElement("item");
        item.InnerText = "replacement";
        _ = document.DocumentElement.AppendChild(item);
        await Assert.That(target.Text).IsEqualTo("replacement");
    }

    /// <summary>Malformed XPath uses the binding fallback instead of escaping attachment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidQueryUsesFallback()
    {
        var target = Bind(Load("<root/>"), "[");
        await Assert.That(target.Text).IsEqualTo(Fallback);
    }

    /// <summary>One-time queries retain their first value when the document changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OneTimeDoesNotObserveDocumentMutations()
    {
        var document = Load("<root><item>first</item></root>");
        var target = new TextBlock();
        _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(XmlNode.InnerText)) { Source = document, XPath = "/root/item", Mode = BindingMode.OneTime });
        document.DocumentElement!.FirstChild!.InnerText = Changed;
        await Assert.That(target.Text).IsEqualTo("first");
    }

    /// <summary>Creates a target with an explicit CLR path.</summary>
    /// <param name="document">The source document.</param>
    /// <param name="xpath">The selection query.</param>
    /// <returns>The bound target.</returns>
    private static TextBlock Bind(XmlDocument document, string xpath)
    {
        var target = new TextBlock();
        _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(XmlNode.InnerText)) { Source = document, XPath = xpath, FallbackValue = Fallback });
        return target;
    }

    /// <summary>Loads an in-memory XML source.</summary>
    /// <param name="xml">The document markup.</param>
    /// <returns>The source document.</returns>
    private static XmlDocument Load(string xml)
    {
        var document = new XmlDocument { XmlResolver = null };
        document.LoadXml(xml);
        return document;
    }
}
