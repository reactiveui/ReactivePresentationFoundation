// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the implicit text path chosen for XPath bindings.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class BindingXPathDefaultPathTests
{
    /// <summary>The query used to select item nodes.</summary>
    private const string ItemXPath = "/root/item";

    /// <summary>The fallback displayed for missing nodes.</summary>
    private const string Fallback = "fallback";

    /// <summary>The number of nodes in the example document.</summary>
    private const int ItemCount = 2;

    /// <summary>An omitted CLR path reads the first selected node's text.</summary>
    /// <param name="xpath">The query selecting an element, attribute or text node.</param>
    /// <param name="expected">The text transferred to the target.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ItemXPath, "first")]
    [Arguments("/root/item/@name", "attribute")]
    [Arguments("/root/item/text()", "first")]
    [Arguments("/root", "firstsecond")]
    [Arguments("/root/missing", Fallback)]
    public async Task OmittedPathReadsSelectedText(string xpath, string expected)
    {
        var target = new TextBlock();
        _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding
        {
            Source = Load(),
            XPath = xpath,
            FallbackValue = Fallback,
        });
        await Assert.That(target.Text).IsEqualTo(expected);
    }

    /// <summary>An explicit identity path exposes the selected nodes instead of their text.</summary>
    /// <param name="path">The explicit identity path.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments(".")]
    public async Task ExplicitIdentityPathPreservesNodeCollection(string path)
    {
        var target = new ContentControl();
        _ = BindingOperations.SetBinding(target, ContentControl.ContentProperty, new Binding(path)
        {
            Source = Load(),
            XPath = ItemXPath,
        });
        var items = Nodes((IEnumerable)target.Content);
        await Assert.That(items.Count).IsEqualTo(ItemCount);
        await Assert.That(items[0].InnerText).IsEqualTo("first");
        await Assert.That(items[1].InnerText).IsEqualTo("second");
    }

    /// <summary>An object target receives the first node when no CLR path is supplied.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OmittedPathPreservesNodeForObjectTarget()
    {
        var document = Load();
        var target = new ContentControl();
        _ = BindingOperations.SetBinding(target, ContentControl.ContentProperty, new Binding { Source = document, XPath = ItemXPath });
        await Assert.That(target.Content).IsSameReferenceAs(document.DocumentElement!.FirstChild);
    }

    /// <summary>An assigned empty path preserves the query collection just like the path constructor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AssignedEmptyPathPreservesNodeCollection()
    {
        var target = new ContentControl();
        _ = BindingOperations.SetBinding(target, ContentControl.ContentProperty, new Binding
        {
            Source = Load(),
            XPath = ItemXPath,
            Path = new(string.Empty),
        });
        await Assert.That(Nodes((IEnumerable)target.Content).Count).IsEqualTo(ItemCount);
    }

    /// <summary>Omitting a path without XPath continues to expose the ordinary source object.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OmittedPathWithoutXPathPreservesSource()
    {
        var source = new object();
        var target = new ContentControl();
        _ = BindingOperations.SetBinding(target, ContentControl.ContentProperty, new Binding { Source = source });
        await Assert.That(target.Content).IsSameReferenceAs(source);
    }

    /// <summary>An enumerable target receives the complete selection, including an empty selection.</summary>
    /// <param name="xpath">The query selecting existing or missing nodes.</param>
    /// <param name="expectedCount">The selected node count.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ItemXPath, ItemCount)]
    [Arguments("/root/missing", 0)]
    public async Task OmittedPathPreservesCollectionForEnumerableTarget(string xpath, int expectedCount)
    {
        var target = new ItemsControl();
        _ = BindingOperations.SetBinding(target, ItemsControl.ItemsSourceProperty, new Binding { Source = Load(), XPath = xpath });
        await Assert.That(Nodes(target.ItemsSource).Count).IsEqualTo(expectedCount);
    }

    /// <summary>A custom converter observes the target-dependent implicit path result.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConverterReceivesImplicitTextOrNode()
    {
        var document = Load();
        var textConverter = new CaptureConverter();
        var nodeConverter = new CaptureConverter();
        var text = new TextBlock();
        var content = new ContentControl();
        _ = BindingOperations.SetBinding(text, TextBlock.TextProperty, new Binding { Source = document, XPath = ItemXPath, Converter = textConverter });
        _ = BindingOperations.SetBinding(content, ContentControl.ContentProperty, new Binding { Source = document, XPath = ItemXPath, Converter = nodeConverter });
        await Assert.That(textConverter.Value).IsEqualTo("first");
        await Assert.That(nodeConverter.Value).IsSameReferenceAs(document.DocumentElement!.FirstChild);
    }

    /// <summary>Document changes refresh implicit text paths and selection fallback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OmittedPathTracksDocumentMutations()
    {
        var document = Load();
        var target = new TextBlock();
        _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding
        {
            Source = document,
            XPath = ItemXPath,
            FallbackValue = Fallback,
        });
        document.DocumentElement!.FirstChild!.InnerText = "changed";
        await Assert.That(target.Text).IsEqualTo("changed");
        document.DocumentElement.RemoveAll();
        await Assert.That(target.Text).IsEqualTo(Fallback);
    }

    /// <summary>Materializes the XML nodes returned by an enumerable target.</summary>
    /// <param name="source">The selected nodes.</param>
    /// <returns>The materialized nodes.</returns>
    private static List<XmlNode> Nodes(IEnumerable source)
    {
        var nodes = new List<XmlNode>();
        foreach (XmlNode node in source)
        {
            nodes.Add(node);
        }

        return nodes;
    }

    /// <summary>Creates a document containing several selectable XML node types.</summary>
    /// <returns>The source document.</returns>
    private static XmlDocument Load()
    {
        var document = new XmlDocument { XmlResolver = null };
        document.LoadXml("<root><item name='attribute'>first</item><item>second</item></root>");
        return document;
    }

    /// <summary>Captures the input selected before application conversion.</summary>
    private sealed class CaptureConverter : IValueConverter
    {
        /// <summary>Gets the last source value.</summary>
        public object? Value { get; private set; }

        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            Value = value;
            return "converted";
        }

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
    }
}
