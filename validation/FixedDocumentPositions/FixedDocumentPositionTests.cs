// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies fixed-document opaque pagination positions against genuine WPF.</summary>
public sealed class FixedDocumentPositionTests
{
    /// <summary>The document page count used to test nonzero page indices.</summary>
    private const int TwoPages = 2;

    /// <summary>Verifies positions for page roots, document roots and ordinary descendants.</summary>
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
        await Assert.That(first.GetType().FullName).IsEqualTo("System.Windows.Documents.FixedTextPointer");
        await Assert.That(first.GetType().GetInterface("System.Windows.Documents.ITextPointer")).IsNotNull();
        await Assert.That(paginator.GetPageNumber(first)).IsEqualTo(1);
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
    }

    /// <summary>Verifies foreign document positions and invalid positions follow the source position's container.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignDocumentPositionsRetainTheirOwnPageNumber()
    {
        var original = (DynamicDocumentPaginator)CreateDocument(TwoPages).DocumentPaginator;
        var receiver = (DynamicDocumentPaginator)CreateDocument(1).DocumentPaginator;
        var position = original.GetPagePosition(original.GetPage(1));
        await Assert.That(receiver.GetPageNumber(position)).IsEqualTo(1);
        await Assert.That(receiver.GetPagePosition(original.GetPage(1))).IsNotNull();
        await Assert.That(receiver.GetPagePosition(DocumentPage.Missing)).IsSameReferenceAs(ContentPosition.Missing);
        await Assert.That(receiver.GetObjectPosition(new Border())).IsSameReferenceAs(ContentPosition.Missing);
        await Assert.That(() => receiver.GetPageNumber(ContentPosition.Missing)).Throws<ArgumentException>();
        await Assert.That(() => receiver.GetPageNumber(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Probes sequence page-position construction and compares object positions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SequenceObjectPositionsTranslateChildPageNumbers()
    {
        var first = CreateDocument(1);
        var second = CreateDocument(TwoPages);
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        sequence.References.Add(CreateReference(first));
        sequence.References.Add(CreateReference(second));
        sequence.EndInit();
        var paginator = (DynamicDocumentPaginator)sequence.DocumentPaginator;
        var childPosition = paginator.GetObjectPosition(second.Pages[1].Child);
        await Assert.That(childPosition.GetType().FullName).IsEqualTo("System.Windows.Documents.DocumentSequenceTextPointer");
        await Assert.That(paginator.GetPageNumber(childPosition)).IsEqualTo(TwoPages);
        await Assert.That(() => paginator.GetPageNumber(paginator.GetPagePosition(paginator.GetPage(TwoPages)))).Throws<NullReferenceException>();
    }

    /// <summary>Creates an initialized document with empty fixed pages.</summary>
    /// <param name="count">The page count.</param>
    /// <returns>The initialized document.</returns>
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
}
