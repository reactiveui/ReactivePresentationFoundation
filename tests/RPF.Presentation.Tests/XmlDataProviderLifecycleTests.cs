// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Data;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies refreshes when an XML document or its query namespaces change.</summary>
[NotInParallel]
public sealed class XmlDataProviderLifecycleTests
{
    /// <summary>The count of two selected nodes.</summary>
    private const int TwoNodes = 2;

    /// <summary>Replacing query namespaces refreshes the selected nodes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamespaceManagerReplacementRefreshesSelection()
    {
        var document = Load("<root xmlns:a='urn:a' xmlns:b='urn:b'><a:item/><b:item/><b:item/></root>");
        var first = new XmlNamespaceManager(document.NameTable);
        first.AddNamespace("p", "urn:a");
        var second = new XmlNamespaceManager(document.NameTable);
        second.AddNamespace("p", "urn:b");
        var provider = new XmlDataProvider { IsAsynchronous = false, XmlNamespaceManager = first, XPath = "/root/p:item", Document = document };
        await Assert.That(Count(provider)).IsEqualTo(1);

        provider.XmlNamespaceManager = second;

        await Assert.That(Count(provider)).IsEqualTo(TwoNodes);
    }

    /// <summary>Counts the query result without depending on a concrete collection type.</summary>
    /// <param name="provider">The query provider.</param>
    /// <returns>The selected node count.</returns>
    private static int Count(XmlDataProvider provider)
    {
        var count = 0;
        foreach (var node in (IEnumerable)provider.Data)
        {
            ++count;
        }

        return count;
    }

    /// <summary>Creates a document.</summary>
    /// <param name="xml">The document text.</param>
    /// <returns>The loaded document.</returns>
    private static XmlDocument Load(string xml)
    {
        var document = new XmlDocument();
        document.LoadXml(xml);
        return document;
    }
}
