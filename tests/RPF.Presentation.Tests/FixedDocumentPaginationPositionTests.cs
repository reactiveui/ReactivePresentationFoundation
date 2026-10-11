// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the opaque page-position behavior shared with WPF fixed documents.</summary>
public sealed class FixedDocumentPaginationPositionTests
{
    /// <summary>The page count used to exercise a nonzero page index.</summary>
    private const int TwoPages = 2;

    /// <summary>Verifies page roots, document roots and ordinary descendants map to their containing pages.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DocumentPositionsMapToContainingPages()
    {
        var document = CreateDocument(TwoPages);
        var paginator = (DynamicDocumentPaginator)document.DocumentPaginator;
        var child = new Border();
        _ = document.Pages[1].Child.Children.Add(child);
        await Assert.That(paginator.GetPageNumber(paginator.GetObjectPosition(document))).IsEqualTo(0);
        await Assert.That(paginator.GetPageNumber(paginator.GetObjectPosition(document.Pages[0].Child))).IsEqualTo(0);
        await Assert.That(paginator.GetPageNumber(paginator.GetObjectPosition(child))).IsEqualTo(1);
        var page = paginator.GetPage(1);
        var first = paginator.GetPagePosition(page);
        var second = paginator.GetPagePosition(page);
        await Assert.That(paginator.GetPageNumber(first)).IsEqualTo(1);
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        page.Dispose();
        await Assert.That(paginator.GetPageNumber(paginator.GetPagePosition(page))).IsEqualTo(1);
    }

    /// <summary>Verifies foreign document positions retain their own page index and foreign pages are accepted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignDocumentPositionsRetainTheirOwnPageNumber()
    {
        var original = (DynamicDocumentPaginator)CreateDocument(TwoPages).DocumentPaginator;
        var receiver = (DynamicDocumentPaginator)CreateDocument(1).DocumentPaginator;
        var page = original.GetPage(1);
        var position = original.GetPagePosition(page);
        await Assert.That(receiver.GetPageNumber(position)).IsEqualTo(1);
        await Assert.That(receiver.GetPageNumber(receiver.GetPagePosition(page))).IsEqualTo(1);
        await Assert.That(receiver.GetPagePosition(DocumentPage.Missing)).IsSameReferenceAs(ContentPosition.Missing);
        await Assert.That(receiver.GetPagePosition(null!)).IsSameReferenceAs(ContentPosition.Missing);
        await Assert.That(receiver.GetObjectPosition(new Border())).IsSameReferenceAs(ContentPosition.Missing);
        await Assert.That(() => receiver.GetPageNumber(ContentPosition.Missing)).Throws<ArgumentException>();
        await Assert.That(() => receiver.GetPageNumber(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => receiver.GetObjectPosition(new())).Throws<ArgumentException>();
        await Assert.That(() => receiver.GetObjectPosition(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies an empty document has no position and appended page boundaries remain usable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyDocumentsAndPageAppendsPreservePageBoundarySemantics()
    {
        var document = CreateDocument(0);
        var paginator = (DynamicDocumentPaginator)document.DocumentPaginator;
        await Assert.That(paginator.GetObjectPosition(document)).IsSameReferenceAs(ContentPosition.Missing);
        _ = document.Pages.Add(new PageContent { Child = new() });
        var firstPosition = paginator.GetObjectPosition(document);
        _ = document.Pages.Add(new PageContent { Child = new() });
        await Assert.That(paginator.GetPageNumber(firstPosition)).IsEqualTo(0);
        await Assert.That(paginator.GetPageNumber(paginator.GetObjectPosition(document.Pages[1].Child))).IsEqualTo(1);
    }

    /// <summary>Verifies sequence object positions translate child pages and retain reference identity on replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SequenceObjectPositionsRetainTheirChildReference()
    {
        var first = CreateDocument(1);
        var second = CreateDocument(TwoPages);
        var secondReference = CreateReference(second);
        var sequence = CreateSequence(CreateReference(first), secondReference);
        var paginator = (DynamicDocumentPaginator)sequence.DocumentPaginator;
        var position = paginator.GetObjectPosition(second.Pages[1].Child);
        await Assert.That(paginator.GetPageNumber(position)).IsEqualTo(TwoPages);
        secondReference.SetDocument(CreateDocument(1));
        await Assert.That(paginator.GetPageNumber(position)).IsEqualTo(TwoPages);
        await Assert.That(paginator.GetObjectPosition(second.Pages[1].Child)).IsSameReferenceAs(ContentPosition.Missing);
        await Assert.That(() => paginator.GetPageNumber(((DynamicDocumentPaginator)first.DocumentPaginator).GetObjectPosition(first))).Throws<ArgumentException>();
        await Assert.That(() => ((DynamicDocumentPaginator)first.DocumentPaginator).GetPageNumber(position)).Throws<ArgumentException>();
    }

    /// <summary>Verifies a foreign sequence position resolves to the receiver's total when its child is absent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignSequencePositionUsesReceiverTotalWhenChildIsAbsent()
    {
        var originalDocument = CreateDocument(1);
        var original = (DynamicDocumentPaginator)CreateSequence(CreateReference(originalDocument)).DocumentPaginator;
        var position = original.GetObjectPosition(originalDocument);
        var receiver = (DynamicDocumentPaginator)CreateSequence(CreateReference(CreateDocument(TwoPages))).DocumentPaginator;
        await Assert.That(receiver.GetPageNumber(position)).IsEqualTo(TwoPages);
        await Assert.That(receiver.GetObjectPosition(new Border())).IsSameReferenceAs(ContentPosition.Missing);
        await Assert.That(() => receiver.GetPageNumber(ContentPosition.Missing)).Throws<ArgumentException>();
        await Assert.That(() => receiver.GetPageNumber(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Creates an initialized document.</summary>
    /// <param name="count">The page count.</param>
    /// <returns>The document.</returns>
    private static FixedDocument CreateDocument(int count)
    {
        const double pageWidth = 120;
        const double pageHeight = 180;
        var document = new FixedDocument();
        document.BeginInit();
        for (var i = 0; i < count; i++)
        {
            _ = document.Pages.Add(new PageContent { Child = new FixedPage { Width = pageWidth, Height = pageHeight } });
        }

        document.EndInit();
        return document;
    }

    /// <summary>Creates an initialized inline reference.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The reference.</returns>
    private static DocumentReference CreateReference(FixedDocument document)
    {
        var reference = new DocumentReference();
        reference.BeginInit();
        reference.SetDocument(document);
        reference.EndInit();
        return reference;
    }

    /// <summary>Creates an initialized sequence.</summary>
    /// <param name="references">The inline references.</param>
    /// <returns>The sequence.</returns>
    private static FixedDocumentSequence CreateSequence(params DocumentReference[] references)
    {
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        foreach (var reference in references)
        {
            sequence.References.Add(reference);
        }

        sequence.EndInit();
        return sequence;
    }
}
