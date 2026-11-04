// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies sequence page positions directly against genuine WPF.</summary>
public sealed class FixedDocumentSequencePagePositionTests
{
    /// <summary>The internal WPF sequence text position type.</summary>
    private const string SequencePositionType = "System.Windows.Documents.DocumentSequenceTextPointer";

    /// <summary>Tests the position returned for a page produced by the sequence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SequencePagePosition()
    {
        var paginator = CreateSequencePaginator();
        var page = paginator.GetPage(0);
        var position = paginator.GetPagePosition(page);
        var repeated = paginator.GetPagePosition(page);
        await Assert.That(position.GetType().FullName).IsEqualTo(SequencePositionType);
        await Assert.That(position).IsNotSameReferenceAs(ContentPosition.Missing);
        await Assert.That(position).IsNotSameReferenceAs(repeated);
    }

    /// <summary>Tests the position returned for a null page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullPagePosition()
    {
        var paginator = CreateSequencePaginator();
        var position = paginator.GetPagePosition(null!);
        await Assert.That(position).IsSameReferenceAs(ContentPosition.Missing);
    }

    /// <summary>Tests the position returned for a missing page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingPagePosition()
    {
        var paginator = CreateSequencePaginator();
        var position = paginator.GetPagePosition(DocumentPage.Missing);
        await Assert.That(position).IsSameReferenceAs(ContentPosition.Missing);
    }

    /// <summary>Tests the position returned for a page from a different sequence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignSequencePagePosition()
    {
        var paginator = CreateSequencePaginator();
        var foreign = CreateSequencePaginator();
        var position = paginator.GetPagePosition(foreign.GetPage(0));
        await Assert.That(position.GetType().FullName).IsEqualTo(SequencePositionType);
        await Assert.That(position).IsNotSameReferenceAs(ContentPosition.Missing);
    }

    /// <summary>Tests the position returned for an ordinary document page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignDocumentPagePosition()
    {
        var paginator = CreateSequencePaginator();
        var page = new DocumentPage(new DrawingVisual());
        var position = paginator.GetPagePosition(page);
        await Assert.That(position).IsSameReferenceAs(ContentPosition.Missing);
    }

    /// <summary>Tests a page produced by an unrelated fixed document.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignFixedDocumentPagePosition()
    {
        var paginator = CreateSequencePaginator();
        var foreign = CreateDocument();
        var position = paginator.GetPagePosition(foreign.DocumentPaginator.GetPage(0));
        await Assert.That(position).IsSameReferenceAs(ContentPosition.Missing);
    }

    /// <summary>Tests page-number lookup for a position obtained from a sequence page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnSequencePagePositionNumber()
    {
        var paginator = CreateSequencePaginator();
        var position = paginator.GetPagePosition(paginator.GetPage(0));
        await Assert.That(() => paginator.GetPageNumber(position)).Throws<NullReferenceException>();
    }

    /// <summary>Tests page-number lookup for a position from a foreign sequence page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignSequencePagePositionNumber()
    {
        var paginator = CreateSequencePaginator();
        var foreign = CreateSequencePaginator();
        var position = paginator.GetPagePosition(foreign.GetPage(0));
        await Assert.That(() => paginator.GetPageNumber(position)).Throws<NullReferenceException>();
        await Assert.That(() => foreign.GetPageNumber(position)).Throws<NullReferenceException>();
    }

    /// <summary>Tests position construction and page-number lookup after page disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposedSequencePagePositionNumber()
    {
        var paginator = CreateSequencePaginator();
        var page = paginator.GetPage(0);
        var beforeDisposal = paginator.GetPagePosition(page);
        page.Dispose();
        var afterDisposal = paginator.GetPagePosition(page);
        await Assert.That(afterDisposal.GetType().FullName).IsEqualTo(SequencePositionType);
        await Assert.That(() => paginator.GetPageNumber(beforeDisposal)).Throws<NullReferenceException>();
        await Assert.That(() => paginator.GetPageNumber(afterDisposal)).Throws<NullReferenceException>();
    }

    /// <summary>Tests position construction and lookup after replacing the child document.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacedDocumentSequencePagePositionNumber()
    {
        var paginator = CreateSequencePaginator(out var reference);
        var page = paginator.GetPage(0);
        var beforeReplacement = paginator.GetPagePosition(page);
        reference.SetDocument(CreateDocument());
        var afterReplacement = paginator.GetPagePosition(page);
        await Assert.That(afterReplacement.GetType().FullName).IsEqualTo(SequencePositionType);
        await Assert.That(() => paginator.GetPageNumber(beforeReplacement)).Throws<NullReferenceException>();
        await Assert.That(() => paginator.GetPageNumber(afterReplacement)).Throws<NullReferenceException>();
    }

    /// <summary>Tests a sequence whose child document is loaded from a local XAML source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceLoadedSequencePagePositionNumber()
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
            var page = paginator.GetPage(0);
            var position = paginator.GetPagePosition(page);
            await Assert.That(position.GetType().FullName).IsEqualTo(SequencePositionType);
            await Assert.That(paginator.GetPageNumber(position)).IsEqualTo(0);
            reference.SetDocument(CreateDocument());
            var afterReplacement = paginator.GetPagePosition(page);
            await Assert.That(paginator.GetPageNumber(position)).IsEqualTo(0);
            await Assert.That(afterReplacement.GetType().FullName).IsEqualTo(SequencePositionType);
            await Assert.That(() => paginator.GetPageNumber(afterReplacement)).Throws<NullReferenceException>();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Creates an initialized sequence with a single page.</summary>
    /// <returns>The sequence paginator.</returns>
    private static DynamicDocumentPaginator CreateSequencePaginator()
        => CreateSequencePaginator(out _);

    /// <summary>Creates an initialized sequence and exposes its child reference.</summary>
    /// <param name="reference">The sequence's document reference.</param>
    /// <returns>The sequence paginator.</returns>
    private static DynamicDocumentPaginator CreateSequencePaginator(out DocumentReference reference)
    {
        var document = CreateDocument();
        reference = new();
        reference.BeginInit();
        reference.SetDocument(document);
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
