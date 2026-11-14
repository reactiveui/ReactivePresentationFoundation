// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Windows.Data;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies refreshes when an XML document or its query namespaces change.</summary>
[NotInParallel]
public sealed class XmlDataProviderLifecycleTests
{
    /// <summary>The count of two selected nodes.</summary>
    private const int TwoNodes = 2;

    /// <summary>The XPath selecting item elements.</summary>
    private const string ItemXPath = "/root/item";

    /// <summary>A document containing one selected item.</summary>
    private const string SingleItemXml = "<root><item/></root>";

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

    /// <summary>DOM changes update the same read-only collection using indexed notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DomMutationsPreserveCollectionIdentity()
    {
        var document = Load("<root><item>a</item><item>b</item></root>");
        var provider = new XmlDataProvider { IsAsynchronous = false, XPath = ItemXPath, Document = document };
        var data = (IList)provider.Data;
        var changes = new List<NotifyCollectionChangedEventArgs>();
        ((INotifyCollectionChanged)data).CollectionChanged += (_, e) => changes.Add(e);
        var node = document.CreateElement("item");
        _ = document.DocumentElement!.AppendChild(node);
        _ = document.DocumentElement.RemoveChild(node);

        await Assert.That(provider.Data).IsSameReferenceAs(data);
        await Assert.That(data.IsReadOnly).IsTrue();
        await Assert.That(data.Count).IsEqualTo(TwoNodes);
        await Assert.That(changes.Count).IsEqualTo(TwoNodes);
        await Assert.That(changes[0].Action).IsEqualTo(NotifyCollectionChangedAction.Add);
        await Assert.That(changes[0].NewStartingIndex).IsEqualTo(TwoNodes);
        await Assert.That(changes[1].Action).IsEqualTo(NotifyCollectionChangedAction.Remove);
        await Assert.That(changes[1].OldStartingIndex).IsEqualTo(TwoNodes);
    }

    /// <summary>Unchanged membership produces no collection or provider publication.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TextAndUnrelatedNodesDoNotRepublishSelection()
    {
        var document = Load("<root><item>a</item></root>");
        var provider = new XmlDataProvider { IsAsynchronous = false, XPath = ItemXPath, Document = document };
        var changes = 0;
        var publications = 0;
        ((INotifyCollectionChanged)provider.Data).CollectionChanged += (_, _) => ++changes;
        provider.DataChanged += (_, _) => ++publications;
        document.DocumentElement!.FirstChild!.InnerText = "changed";
        _ = document.DocumentElement.AppendChild(document.CreateElement("unrelated"));

        await Assert.That(changes).IsEqualTo(0);
        await Assert.That(publications).IsEqualTo(0);
    }

    /// <summary>Replacing a document retires subscriptions on the previously published selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacingDocumentDetachesOldSelection()
    {
        var document = Load(SingleItemXml);
        var provider = new XmlDataProvider { IsAsynchronous = false, XPath = ItemXPath, Document = document };
        var oldData = (IList)provider.Data;
        provider.Document = Load("<root><item/><item/></root>");
        _ = document.DocumentElement!.AppendChild(document.CreateElement("item"));

        await Assert.That(oldData.Count).IsEqualTo(1);
        await Assert.That(Count(provider)).IsEqualTo(TwoNodes);
        await Assert.That(ReferenceEquals(oldData, provider.Data)).IsFalse();
    }

    /// <summary>Nested DOM mutations do not recursively edit a notifying collection, matching WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantDomMutationDoesNotRecursivelyChangeTheCollection()
    {
        var document = Load("<root/>");
        var provider = new XmlDataProvider { IsAsynchronous = false, XPath = ItemXPath, Document = document };
        var data = (IList)provider.Data;
        var nested = false;
        ((INotifyCollectionChanged)data).CollectionChanged += (_, _) =>
        {
            if (nested)
            {
                return;
            }

            nested = true;
            _ = document.DocumentElement!.AppendChild(document.CreateElement("item"));
        };
        ((INotifyCollectionChanged)data).CollectionChanged += static (_, _) => { };
        _ = document.DocumentElement!.AppendChild(document.CreateElement("item"));

        await Assert.That(data.Count).IsEqualTo(1);
        await Assert.That(document.DocumentElement.ChildNodes.Count).IsEqualTo(TwoNodes);
        await Assert.That(provider.Data).IsSameReferenceAs(data);
    }

    /// <summary>XPath membership is recomputed for attribute predicates after DOM edits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttributePredicateChangesProduceIndexedMembershipEvents()
    {
        var document = Load("<root><item selected='yes'/><item selected='no'/></root>");
        var provider = new XmlDataProvider { IsAsynchronous = false, XPath = "/root/item[@selected='yes']", Document = document };
        var data = (IList)provider.Data;
        var changes = new List<NotifyCollectionChangedEventArgs>();
        ((INotifyCollectionChanged)data).CollectionChanged += (_, e) => changes.Add(e);
        var second = (XmlElement)document.DocumentElement!.LastChild!;
        second.SetAttribute("selected", "yes");
        ((XmlElement)document.DocumentElement.FirstChild!).SetAttribute("selected", "no");

        await Assert.That(data.Count).IsEqualTo(1);
        await Assert.That(data[0]).IsSameReferenceAs(second);
        await Assert.That(changes.Count).IsEqualTo(TwoNodes);
        await Assert.That(changes[0].NewStartingIndex).IsEqualTo(1);
        await Assert.That(changes[1].OldStartingIndex).IsEqualTo(0);
    }

    /// <summary>Refresh publishes a fresh snapshot and detaches the previous result.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RefreshReplacesAndRetiresCollection()
    {
        var document = Load(SingleItemXml);
        var provider = new XmlDataProvider { IsAsynchronous = false, XPath = ItemXPath, Document = document };
        var retired = (IList)provider.Data;
        var publications = 0;
        provider.DataChanged += (_, _) => ++publications;
        provider.Refresh();
        _ = document.DocumentElement!.AppendChild(document.CreateElement("item"));

        await Assert.That(ReferenceEquals(provider.Data, retired)).IsFalse();
        await Assert.That(retired.Count).IsEqualTo(1);
        await Assert.That(Count(provider)).IsEqualTo(TwoNodes);
        await Assert.That(publications).IsEqualTo(1);
    }

    /// <summary>A document replacement during notification immediately retires the old collection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DocumentReplacementDuringNotificationRetiresOldInput()
    {
        var document = Load("<root/>");
        var replacement = Load(SingleItemXml);
        var provider = new XmlDataProvider { IsAsynchronous = false, XPath = ItemXPath, Document = document };
        var retired = (IList)provider.Data;
        ((INotifyCollectionChanged)retired).CollectionChanged += (_, _) => provider.Document = replacement;
        _ = document.DocumentElement!.AppendChild(document.CreateElement("item"));
        _ = document.DocumentElement.AppendChild(document.CreateElement("item"));
        _ = replacement.DocumentElement!.AppendChild(replacement.CreateElement("item"));

        await Assert.That(retired.Count).IsEqualTo(1);
        await Assert.That(provider.Document).IsSameReferenceAs(replacement);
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
