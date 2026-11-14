// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.IO;
using System.Windows.Data;
using System.Windows.Markup;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the query lifecycle of <see cref="XmlDataProvider"/>.</summary>
[NotInParallel]
public sealed class XmlDataProviderTests
{
    /// <summary>A small document with two item elements.</summary>
    private const string Xml = "<root><item>a</item><item>b</item></root>";

    /// <summary>A namespaced document with one item element.</summary>
    private const string NamespacedXml = "<p:root xmlns:p=\"urn:rpf-test\"><p:item>a</p:item></p:root>";

    /// <summary>The number of item elements in the document.</summary>
    private const int ItemCount = 2;

    /// <summary>A document supplied directly publishes itself when no XPath is set.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DocumentIsPublishedWithoutXPath()
    {
        var document = Load(Xml);
        var provider = new XmlDataProvider { IsAsynchronous = false, Document = document };

        provider.Refresh();

        await Assert.That(((IList)provider.Data)[0]).IsSameReferenceAs(document);
        await Assert.That(provider.Error).IsNull();
    }

    /// <summary>The XPath query selects the matching nodes as the data.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task XPathSelectsTheMatchingNodes()
    {
        var provider = new XmlDataProvider { IsAsynchronous = false, Document = Load(Xml), XPath = "/root/item" };

        provider.Refresh();

        await Assert.That(provider.Data is IList).IsTrue();
        await Assert.That(((IList)provider.Data).Count).IsEqualTo(ItemCount);
    }

    /// <summary>The namespace manager resolves the prefixes that the XPath query uses.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NamespaceManagerResolvesPrefixes()
    {
        var document = Load(NamespacedXml);
        var namespaces = new XmlNamespaceManager(document.NameTable);
        namespaces.AddNamespace("p", "urn:rpf-test");
        var provider = new XmlDataProvider
        {
            IsAsynchronous = false,
            Document = document,
            XmlNamespaceManager = namespaces,
            XPath = "/p:root/p:item",
        };

        provider.Refresh();

        await Assert.That(((IList)provider.Data).Count).IsEqualTo(1);
    }

    /// <summary>A source file is loaded into the document, which the provider then holds.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task SourceFileIsLoadedIntoTheDocument()
    {
        var path = Path.Combine(Path.GetTempPath(), $"rpf-xml-{Guid.NewGuid():N}.xml");
        await File.WriteAllTextAsync(path, Xml);
        try
        {
            var provider = new XmlDataProvider { IsAsynchronous = false, Source = new(path) };

            provider.Refresh();

            await Assert.That(((IList)provider.Data).Count).IsEqualTo(1);
            await Assert.That(provider.Document).IsSameReferenceAs(((IList)provider.Data)[0]);
            await Assert.That(provider.Document.DocumentElement?.Name).IsEqualTo("root");
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A source that cannot be read publishes an error and no data.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task MissingSourcePublishesAnError()
    {
        var path = Path.Combine(Path.GetTempPath(), $"rpf-missing-{Guid.NewGuid():N}.xml");
        var provider = new XmlDataProvider { IsAsynchronous = false, Source = new(path) };

        provider.Refresh();

        await Assert.That(provider.Data).IsNull();
        await Assert.That(provider.Error).IsNotNull();
    }

    /// <summary>A relative source is resolved against the parser base URI when initialization ends.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task RelativeSourceResolvesAgainstTheBaseUri()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-xml-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        const string fileName = "data.xml";
        await File.WriteAllTextAsync(Path.Combine(directory, fileName), Xml);
        try
        {
            var provider = new XmlDataProvider { IsAsynchronous = false, Source = new(fileName, UriKind.Relative) };
            ((IUriContext)provider).BaseUri = new(directory + Path.DirectorySeparatorChar);

            ((ISupportInitialize)provider).BeginInit();
            ((ISupportInitialize)provider).EndInit();

            await Assert.That(provider.Source.IsAbsoluteUri).IsTrue();
            await Assert.That(provider.Source.LocalPath.EndsWith(fileName, StringComparison.Ordinal)).IsTrue();
            await Assert.That(((IList)provider.Data).Count).IsEqualTo(1);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>Serialization is requested only for the members that have values.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ShouldSerializeReportsOnlySetMembers()
    {
        var provider = new XmlDataProvider { IsAsynchronous = false };

        await Assert.That(provider.ShouldSerializeSource()).IsFalse();
        await Assert.That(provider.ShouldSerializeXPath()).IsFalse();
        await Assert.That(provider.ShouldSerializeXmlSerializer()).IsFalse();

        provider.XPath = "/root";
        provider.Document = Load(Xml);

        await Assert.That(provider.ShouldSerializeXPath()).IsTrue();
        await Assert.That(provider.ShouldSerializeXmlSerializer()).IsTrue();
    }

    /// <summary>Loads an XML string into a new document.</summary>
    /// <param name="xml">The XML text.</param>
    /// <returns>The document.</returns>
    private static XmlDocument Load(string xml)
    {
        var document = new XmlDocument();
        document.LoadXml(xml);
        return document;
    }
}
