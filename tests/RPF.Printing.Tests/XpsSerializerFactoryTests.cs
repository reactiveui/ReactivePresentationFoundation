// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Xps;
using System.Windows.Xps.Serialization;

namespace RPF.Printing.Tests;

/// <summary>Tests the serializer factory that writes documents as XPS packages into streams.</summary>
public sealed class XpsSerializerFactoryTests
{
    /// <summary>The size of the test pages and of the square they hold.</summary>
    private const double Size = 100;

    /// <summary>The number of pages of the test document and of the batch.</summary>
    private const int TwoPages = 2;

    /// <summary>The page counts of a package with one two-page document.</summary>
    private static readonly int[] TwoPagesInOneDocument = [TwoPages];

    /// <summary>Verifies the factory describes the serializer and can be listed in the serializer catalog.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FactoryDescribesTheSerializer()
    {
        var factory = new XpsSerializerFactory();
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(factory);

        await Assert.That(factory.DefaultFileExtension).IsEqualTo(".xps");
        await Assert.That(factory.DisplayName).IsEqualTo("XPS Serializer");
        await Assert.That(factory.ManufacturerName).IsNotEmpty();
        await Assert.That(factory.ManufacturerWebsite.IsAbsoluteUri).IsTrue();
        await Assert.That(descriptor.DisplayName).IsEqualTo(factory.DisplayName);
        await Assert.That(descriptor.DefaultFileExtension).IsEqualTo(factory.DefaultFileExtension);
    }

    /// <summary>Verifies a writer writes one document into its stream, forwards the events and is closed afterwards.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WriterWritesOnePackageIntoItsStream()
    {
        await using var stream = new MemoryStream();
        var writer = new XpsSerializerFactory().CreateSerializerWriter(stream);
        var pages = 0;
        var requests = 0;
        writer.WritingProgressChanged += (_, e) => pages += e.WritingLevel == WritingProgressChangeLevel.FixedPageWritingProgress ? 1 : 0;
        writer.WritingPrintTicketRequired += (_, _) => requests++;
        writer.Write(CreateDocument(TwoPages));

        await Assert.That(stream.CanWrite).IsTrue();
        await Assert.That(pages).IsEqualTo(TwoPages);
        await Assert.That(requests).IsGreaterThan(0);
        await Assert.That(XpsSavedPackage.ReadPageCounts(stream)).IsEquivalentTo(TwoPagesInOneDocument);
        await Assert.That(() => writer.Write(CreateDocument(1))).Throws<XpsSerializationException>();
        await Assert.That(writer.CancelAsync).Throws<XpsSerializationException>();
    }

    /// <summary>Verifies a collator of a writer writes a batch of visuals and closes the package when the batch ends.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CollatorClosesThePackageWhenTheBatchEnds()
    {
        await using var stream = new MemoryStream();
        var writer = new XpsSerializerFactory().CreateSerializerWriter(stream);
        var collator = writer.CreateVisualsCollator();
        collator.BeginBatchWrite();
        collator.Write(CreateVisual());
        collator.Write(CreateVisual(), null!);
        collator.EndBatchWrite();

        await Assert.That(XpsSavedPackage.ReadPageCounts(stream)).IsEquivalentTo(TwoPagesInOneDocument);
        await Assert.That(() => collator.Write(CreateVisual())).Throws<XpsSerializationException>();
        await Assert.That(collator.EndBatchWrite).Throws<XpsSerializationException>();
        await Assert.That(() => writer.Write(CreateVisual())).Throws<XpsSerializationException>();
    }

    /// <summary>Verifies a background write closes the package before it reports its completion, and disposing closes an unused writer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BackgroundWriteClosesThePackageOnCompletion()
    {
        await using var stream = new MemoryStream();
        await using var unused = new MemoryStream();
        var pagesAtCompletion = RunBackground(stream);
        var unusedWriter = new XpsSerializerFactory().CreateSerializerWriter(unused);
        (unusedWriter as IDisposable)?.Dispose();

        await Assert.That(pagesAtCompletion).IsEquivalentTo(TwoPagesInOneDocument);
        await Assert.That(() => unusedWriter.Write(CreateVisual())).Throws<XpsSerializationException>();
    }

    /// <summary>Writes a document in the background and reads the package back from the completion handler.</summary>
    /// <param name="stream">The stream that receives the package.</param>
    /// <returns>The page counts of the package when the completion was reported.</returns>
    private static List<int> RunBackground(MemoryStream stream)
    {
        List<int> pageCounts = [];
        var writer = new XpsSerializerFactory().CreateSerializerWriter(stream);
        writer.WritingCompleted += (_, _) => pageCounts = XpsSavedPackage.ReadPageCounts(stream);
        writer.WriteAsync(CreateDocument(TwoPages));
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new DispatcherOperationCallback(ExitFrame), frame);
        Dispatcher.PushFrame(frame);
        return pageCounts;
    }

    /// <summary>Ends a dispatcher frame.</summary>
    /// <param name="state">The frame.</param>
    /// <returns>Nothing.</returns>
    private static object? ExitFrame(object state)
    {
        ((DispatcherFrame)state).Continue = false;
        return null;
    }

    /// <summary>Creates a document whose pages each hold one square.</summary>
    /// <param name="pageCount">The number of pages.</param>
    /// <returns>The document.</returns>
    private static FixedDocument CreateDocument(int pageCount)
    {
        var document = new FixedDocument();
        for (var index = 0; index < pageCount; index++)
        {
            var page = new FixedPage { Width = Size, Height = Size };
            _ = page.Children.Add(new Rectangle { Width = Size, Height = Size, Fill = Brushes.Red });
            _ = document.Pages.Add(new() { Child = page });
        }

        return document;
    }

    /// <summary>Creates a visual that draws one square.</summary>
    /// <returns>The visual.</returns>
    private static DrawingVisual CreateVisual()
    {
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Blue, null, new(0, 0, Size, Size));
        return visual;
    }
}
