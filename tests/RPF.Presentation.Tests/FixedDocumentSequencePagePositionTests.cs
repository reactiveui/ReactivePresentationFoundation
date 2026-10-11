// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies page-position behavior for fixed document sequences.</summary>
public sealed class FixedDocumentSequencePagePositionTests
{
    /// <summary>Verifies each lookup for a sequence page creates a position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SequencePageReturnsFreshPositions()
    {
        var paginator = CreateSequencePaginator();
        using var page = paginator.GetPage(0);
        var first = paginator.GetPagePosition(page);
        var second = paginator.GetPagePosition(page);
        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsNotNull();
        await Assert.That(first).IsNotSameReferenceAs(ContentPosition.Missing);
        await Assert.That(second).IsNotSameReferenceAs(ContentPosition.Missing);
        await Assert.That(first).IsNotSameReferenceAs(second);
    }

    /// <summary>Verifies a page produced by another sequence receives a position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignSequencePageReturnsPosition()
    {
        var paginator = CreateSequencePaginator();
        var foreign = CreateSequencePaginator();
        using var page = foreign.GetPage(0);
        var position = paginator.GetPagePosition(page);
        await Assert.That(position).IsNotNull();
        await Assert.That(position).IsNotSameReferenceAs(ContentPosition.Missing);
    }

    /// <summary>Verifies a null page returns the missing position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullPageReturnsMissingPosition()
    {
        var paginator = CreateSequencePaginator();
        await Assert.That(paginator.GetPagePosition(null!)).IsSameReferenceAs(ContentPosition.Missing);
    }

    /// <summary>Verifies the missing page returns the missing position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingPageReturnsMissingPosition()
    {
        var paginator = CreateSequencePaginator();
        await Assert.That(paginator.GetPagePosition(DocumentPage.Missing)).IsSameReferenceAs(ContentPosition.Missing);
    }

    /// <summary>Verifies an ordinary document page returns the missing position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FabricatedPageReturnsMissingPosition()
    {
        var paginator = CreateSequencePaginator();
        using var page = new DocumentPage(new DrawingVisual());
        await Assert.That(paginator.GetPagePosition(page)).IsSameReferenceAs(ContentPosition.Missing);
    }

    /// <summary>Verifies a fixed-document page returns the missing position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FixedDocumentPageReturnsMissingPosition()
    {
        var paginator = CreateSequencePaginator();
        var document = CreateDocument();
        using var page = document.DocumentPaginator.GetPage(0);
        await Assert.That(paginator.GetPagePosition(page)).IsSameReferenceAs(ContentPosition.Missing);
    }

    /// <summary>Verifies page-number lookup for an inline sequence page position follows WPF behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InlinePagePositionPageNumberThrows()
    {
        var paginator = CreateSequencePaginator();
        using var page = paginator.GetPage(0);
        var position = paginator.GetPagePosition(page);
        await Assert.That(() => paginator.GetPageNumber(position)).Throws<NullReferenceException>();
    }

    /// <summary>Verifies page-number lookup for a foreign inline page position follows WPF behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignInlinePagePositionPageNumberThrows()
    {
        var paginator = CreateSequencePaginator();
        var foreign = CreateSequencePaginator();
        using var page = foreign.GetPage(0);
        var position = paginator.GetPagePosition(page);
        await Assert.That(() => paginator.GetPageNumber(position)).Throws<NullReferenceException>();
        await Assert.That(() => foreign.GetPageNumber(position)).Throws<NullReferenceException>();
    }

    /// <summary>Verifies disposal does not prevent position creation for an inline sequence page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposedPageStillReturnsPosition()
    {
        var paginator = CreateSequencePaginator();
        var page = paginator.GetPage(0);
        var beforeDisposal = paginator.GetPagePosition(page);
        page.Dispose();
        var afterDisposal = paginator.GetPagePosition(page);
        await Assert.That(afterDisposal).IsNotNull();
        await Assert.That(afterDisposal).IsNotSameReferenceAs(ContentPosition.Missing);
        await Assert.That(() => paginator.GetPageNumber(beforeDisposal)).Throws<NullReferenceException>();
        await Assert.That(() => paginator.GetPageNumber(afterDisposal)).Throws<NullReferenceException>();
    }

    /// <summary>Verifies replacing the child document does not invalidate page-position creation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacedDocumentPageStillReturnsPosition()
    {
        var paginator = CreateSequencePaginator(out var reference);
        using var page = paginator.GetPage(0);
        var beforeReplacement = paginator.GetPagePosition(page);
        reference.SetDocument(CreateDocument());
        var afterReplacement = paginator.GetPagePosition(page);
        await Assert.That(afterReplacement).IsNotNull();
        await Assert.That(afterReplacement).IsNotSameReferenceAs(ContentPosition.Missing);
        await Assert.That(() => paginator.GetPageNumber(beforeReplacement)).Throws<NullReferenceException>();
        await Assert.That(() => paginator.GetPageNumber(afterReplacement)).Throws<NullReferenceException>();
    }

    /// <summary>Verifies source-loaded positions retain their reference when its document is replaced.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceLoadedPagePositionRetainsReferenceAcrossReplacement()
    {
        const string markup = "<FixedDocument xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><PageContent><FixedPage Width='120' Height='180'/></PageContent></FixedDocument>";
        var path = Path.Combine(Path.GetTempPath(), $"rpf-position-{Guid.NewGuid():N}.xaml");
        await File.WriteAllTextAsync(path, markup);
        try
        {
            var reference = new DocumentReference { Source = new(path) };
            var sequence = new FixedDocumentSequence();
            sequence.BeginInit();
            sequence.References.Add(reference);
            sequence.EndInit();
            var paginator = (DynamicDocumentPaginator)sequence.DocumentPaginator;
            using var page = paginator.GetPage(0);
            var position = paginator.GetPagePosition(page);
            await Assert.That(paginator.GetPageNumber(position)).IsEqualTo(0);
            reference.SetDocument(CreateDocument());
            var afterReplacement = paginator.GetPagePosition(page);
            await Assert.That(paginator.GetPageNumber(position)).IsEqualTo(0);
            await Assert.That(afterReplacement).IsNotSameReferenceAs(ContentPosition.Missing);
            await Assert.That(() => paginator.GetPageNumber(afterReplacement)).Throws<NullReferenceException>();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Verifies asynchronously returned sequence pages also expose their child position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AsynchronousPageReturnsPosition()
    {
        const int timeoutSeconds = 10;
        var paginator = CreateSequencePaginator();
        var completion = new TaskCompletionSource<GetPageCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        paginator.GetPageCompleted += (_, e) => completion.TrySetResult(e);
        paginator.GetPageAsync(0, new());
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(timeoutSeconds));
        using var page = result.DocumentPage;
        var position = paginator.GetPagePosition(page);
        await Assert.That(position).IsNotNull();
        await Assert.That(position).IsNotSameReferenceAs(ContentPosition.Missing);
        await Assert.That(() => paginator.GetPageNumber(position)).Throws<NullReferenceException>();
    }

    /// <summary>Creates an initialized sequence with one inline document.</summary>
    /// <returns>The sequence paginator.</returns>
    private static DynamicDocumentPaginator CreateSequencePaginator() => CreateSequencePaginator(out _);

    /// <summary>Creates an initialized sequence and exposes its inline document reference.</summary>
    /// <param name="reference">The sequence's document reference.</param>
    /// <returns>The sequence paginator.</returns>
    private static DynamicDocumentPaginator CreateSequencePaginator(out DocumentReference reference)
    {
        reference = new();
        reference.BeginInit();
        reference.SetDocument(CreateDocument());
        reference.EndInit();
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        sequence.References.Add(reference);
        sequence.EndInit();
        return (DynamicDocumentPaginator)sequence.DocumentPaginator;
    }

    /// <summary>Creates an initialized single-page document.</summary>
    /// <returns>The fixed document.</returns>
    private static FixedDocument CreateDocument()
    {
        const double pageWidth = 120;
        const double pageHeight = 180;
        var document = new FixedDocument();
        document.BeginInit();
        _ = document.Pages.Add(new PageContent { Child = new FixedPage { Width = pageWidth, Height = pageHeight } });
        document.EndInit();
        return document;
    }
}
