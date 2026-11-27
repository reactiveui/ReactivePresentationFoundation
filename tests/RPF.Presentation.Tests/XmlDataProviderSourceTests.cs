// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Compares the source, document and inline XML handling of <see cref="XmlDataProvider"/> with PresentationFramework XmlDataProvider.cs of dotnet/wpf v11.0.0.</summary>
[NotInParallel]
public sealed class XmlDataProviderSourceTests
{
    /// <summary>A document with two items.</summary>
    private const string TwoItemsXml = "<root><item/><item/></root>";

    /// <summary>The XPath query that selects the items.</summary>
    private const string ItemXPath = "/root/item";

    /// <summary>The number of items in the test documents.</summary>
    private const int TwoItems = 2;

    /// <summary>The finite wait for a background query, in milliseconds.</summary>
    private const int WaitMilliseconds = 10_000;

    /// <summary>The pause between two checks of a background query, in milliseconds.</summary>
    private const int PauseMilliseconds = 5;

    /// <summary>The settings of a reader whose asynchronous methods can be used.</summary>
    private static readonly XmlReaderSettings AsyncSettings = new() { Async = true };

    /// <summary>The settings of a writer whose asynchronous methods can be used.</summary>
    private static readonly XmlWriterSettings AsyncWriterSettings = new() { Async = true };

    /// <summary>A relative source is resolved against the application when there is no base URI (XmlDataProvider.LoadFromSource, BindUriHelper.BaseUri).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task RelativeSourceResolvesAgainstTheApplicationContentFiles()
    {
        var name = $"xml-source-{Guid.NewGuid():N}.xml";
        var path = Path.Combine(AppContext.BaseDirectory, name);
        await File.WriteAllTextAsync(path, TwoItemsXml);
        try
        {
            var provider = new XmlDataProvider { IsAsynchronous = false, XPath = ItemXPath, Source = new(name, UriKind.Relative) };

            await Assert.That(Count(provider)).IsEqualTo(TwoItems);
            await Assert.That(provider.Source.IsAbsoluteUri).IsFalse();
            await Assert.That(provider.Error).IsNull();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A pack URI of the application authority loads a content file, and one of the site of origin loads a file beside the application.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PackSourcesLoadContentFiles()
    {
        var name = $"xml-pack-{Guid.NewGuid():N}.xml";
        var path = Path.Combine(AppContext.BaseDirectory, name);
        await File.WriteAllTextAsync(path, TwoItemsXml);
        try
        {
            var application = new XmlDataProvider { IsAsynchronous = false, XPath = ItemXPath, Source = PackTestUris.Parse($"pack://application:,,,/{name}") };
            var origin = new XmlDataProvider { IsAsynchronous = false, XPath = ItemXPath, Source = PackTestUris.Parse($"pack://siteoforigin:,,,/{name}") };

            await Assert.That(Count(application)).IsEqualTo(TwoItems);
            await Assert.That(Count(origin)).IsEqualTo(TwoItems);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A pack URI of the application authority loads an embedded resource.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PackSourceLoadsAnEmbeddedResource()
    {
        var provider = new XmlDataProvider { IsAsynchronous = false, XPath = ItemXPath, Source = PackTestUris.Parse("pack://application:,,,/PackApplicationData.xml") };

        await Assert.That(Count(provider)).IsEqualTo(TwoItems);
        await Assert.That(provider.Document.DocumentElement?.Name).IsEqualTo("root");
    }

    /// <summary>A relative source is resolved against the base URI, which may be a pack URI of the application (BindUriHelper.GetResolvedUri).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task RelativeSourceResolvesAgainstAPackBaseUri()
    {
        var directory = $"xml-sub-{Guid.NewGuid():N}";
        var folder = Path.Combine(AppContext.BaseDirectory, directory);
        _ = Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "data.xml"), TwoItemsXml);
        try
        {
            var provider = new XmlDataProvider { IsAsynchronous = false, XPath = ItemXPath };
            ((IUriContext)provider).BaseUri = PackTestUris.Parse($"pack://application:,,,/{directory}/");

            provider.Source = new("data.xml", UriKind.Relative);

            await Assert.That(Count(provider)).IsEqualTo(TwoItems);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>An asynchronous provider, the default, loads on the thread pool and publishes on the dispatcher, and the loaded document becomes Document.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AsynchronousSourceLoadsOnTheThreadPool()
    {
        var name = $"xml-async-{Guid.NewGuid():N}.xml";
        var path = Path.Combine(AppContext.BaseDirectory, name);
        await File.WriteAllTextAsync(path, TwoItemsXml);
        try
        {
            var provider = new XmlDataProvider { IsInitialLoadEnabled = false, XPath = ItemXPath, Source = PackTestUris.Parse($"pack://application:,,,/{name}") };
            var isAsynchronous = provider.IsAsynchronous;

            provider.Refresh();
            var beforePump = provider.Data;
            var completed = PumpUntil(() => provider.Data is not null);

            await Assert.That(isAsynchronous).IsTrue();
            await Assert.That(beforePump).IsNull();
            await Assert.That(completed).IsTrue();
            await Assert.That(Count(provider)).IsEqualTo(TwoItems);
            await Assert.That(provider.Document).IsNotNull();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A source that fails publishes the error and clears Document (CreateDocFromExternalSource, OnCompletedCallback).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task FailedSourceClearsTheDocument()
    {
        var provider = new XmlDataProvider { IsAsynchronous = false, Document = Load(TwoItemsXml) };
        var hadDocument = provider.Document is not null;

        provider.Source = PackTestUris.Parse($"pack://application:,,,/missing-{Guid.NewGuid():N}.xml");

        await Assert.That(hadDocument).IsTrue();
        await Assert.That(provider.Error).IsNotNull();
        await Assert.That(provider.Data).IsNull();
        await Assert.That(provider.Document).IsNull();
    }

    /// <summary>Setting Document clears Source, returns the document at once and keeps the document through refreshes (Document setter).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DocumentIsReturnedAtOnceAndClearsTheSource()
    {
        var document = Load(TwoItemsXml);
        var provider = new XmlDataProvider { IsInitialLoadEnabled = false, Source = new("file:///unused.xml") };

        provider.Document = document;

        await Assert.That(provider.Document).IsSameReferenceAs(document);
        await Assert.That(provider.Source).IsNull();
        await Assert.That(provider.ShouldSerializeSource()).IsFalse();
    }

    /// <summary>A document change after a source load updates the selection, because the loaded document is observed.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LoadedDocumentIsObservedForChanges()
    {
        var provider = new XmlDataProvider { IsAsynchronous = false, XPath = ItemXPath, Source = PackTestUris.Parse("pack://application:,,,/PackApplicationData.xml") };
        var before = Count(provider);

        _ = provider.Document.DocumentElement!.AppendChild(provider.Document.CreateElement("item"));

        await Assert.That(before).IsEqualTo(TwoItems);
        await Assert.That(Count(provider)).IsEqualTo(TwoItems + 1);
    }

    /// <summary>Inline XML read through the XML serializer is published once, is saved for refreshes and is discarded by a source (ParseInline, DiscardInline).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task InlineXmlIsPublishedSavedAndDiscarded()
    {
        var provider = new XmlDataProvider { IsAsynchronous = false, XPath = ItemXPath };
        var changes = 0;
        provider.DataChanged += (_, _) => changes++;
        using var reader = XmlReader.Create(new StringReader(TwoItemsXml), AsyncSettings);
        _ = await reader.MoveToContentAsync();

        ((ISupportInitialize)provider).BeginInit();
        provider.XmlSerializer.ReadXml(reader);
        ((ISupportInitialize)provider).EndInit();
        var afterInit = changes;
        provider.Refresh();

        await Assert.That(Count(provider)).IsEqualTo(TwoItems);
        await Assert.That(provider.Document.DocumentElement?.Name).IsEqualTo("root");
        await Assert.That(afterInit).IsEqualTo(1);
        await Assert.That(changes).IsEqualTo(TwoItems);
        await Assert.That(provider.ShouldSerializeXmlSerializer()).IsTrue();
        await Assert.That(provider.ShouldSerializeSource()).IsFalse();
    }

    /// <summary>The XML serializer writes the document and reads nothing once a document was assigned.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task XmlSerializerWritesTheDocumentAndIgnoresInlineXmlAfterAssignment()
    {
        var provider = new XmlDataProvider { IsAsynchronous = false, Document = Load(TwoItemsXml) };
        using var reader = XmlReader.Create(new StringReader("<other/>"), AsyncSettings);
        _ = await reader.MoveToContentAsync();
        var writer = new StringWriter();
        await using (var xml = XmlWriter.Create(writer, AsyncWriterSettings))
        {
            provider.XmlSerializer.WriteXml(xml);
        }

        provider.XmlSerializer.ReadXml(reader);

        await Assert.That(writer.ToString()).Contains("<root>");
        await Assert.That(provider.Document.DocumentElement?.Name).IsEqualTo("root");
    }

    /// <summary>An invalid XPath query selects nothing and is not an error (GetResultNodeList).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task InvalidXPathSelectsNothing()
    {
        var provider = new XmlDataProvider { IsAsynchronous = false, XPath = "///[", Document = Load(TwoItemsXml) };

        await Assert.That(provider.Error).IsNull();
        await Assert.That(Count(provider)).IsEqualTo(0);
    }

    /// <summary>Changes made inside a deferral publish once, when the deferral ends (DeferRefresh).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DeferredChangesPublishOnce()
    {
        var provider = new XmlDataProvider { IsAsynchronous = false };
        var changes = 0;
        provider.DataChanged += (_, _) => changes++;

        using (provider.DeferRefresh())
        {
            provider.XPath = ItemXPath;
            provider.Document = Load(TwoItemsXml);
            provider.XPath = "/root";
        }

        await Assert.That(changes).IsEqualTo(1);
        await Assert.That(Count(provider)).IsEqualTo(1);
    }

    /// <summary>Counts the nodes that the provider selected.</summary>
    /// <param name="provider">The provider.</param>
    /// <returns>The number of nodes.</returns>
    private static int Count(XmlDataProvider provider) => ((IList)provider.Data).Count;

    /// <summary>Loads an XML string into a new document.</summary>
    /// <param name="xml">The XML text.</param>
    /// <returns>The document.</returns>
    private static XmlDocument Load(string xml)
    {
        var document = new XmlDocument();
        document.LoadXml(xml);
        return document;
    }

    /// <summary>Pumps the dispatcher of the current thread until a condition holds.</summary>
    /// <param name="done">The condition.</param>
    /// <returns>Whether the condition held before the wait ended.</returns>
    private static bool PumpUntil(Func<bool> done)
    {
        var deadline = Environment.TickCount64 + WaitMilliseconds;
        while (!done() && Environment.TickCount64 < deadline)
        {
            Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Thread.Sleep(PauseMilliseconds);
        }

        return done();
    }
}
