// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Printing;
using System.Windows.Xps;
using System.Windows.Xps.Packaging;
using System.Xml;

namespace RPF.Printing.Tests;

/// <summary>Tests creating, closing and reopening XPS document packages.</summary>
public sealed class XpsDocumentTests
{
    /// <summary>The namespace of fixed page markup.</summary>
    private const string XpsNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The markup compatibility namespace.</summary>
    private const string CompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    /// <summary>The root element of fixed page markup.</summary>
    private const string FixedPage = "FixedPage";

    /// <summary>The number of documents written by the multi-document test.</summary>
    private const int DocumentCount = 2;

    /// <summary>The number of pages written to the first document by the multi-document test.</summary>
    private const int PageCount = 3;

    /// <summary>Verifies a written package is read back with its sequence, document, page, markup and print ticket.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WrittenDocumentIsReadBack()
    {
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var sequence = document.AddFixedDocumentSequence();
            var fixedDocument = sequence.AddFixedDocument();
            var page = fixedDocument.AddFixedPage();
            page.PrintTicket = new() { PageOrientation = PageOrientation.Landscape };
            WritePage(page.XmlWriter, XpsNamespace);
            page.Commit();
            fixedDocument.Commit();
            sequence.Commit();
            document.Close();
        }

        using var readPackage = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var read = new XpsDocument(readPackage);
        var readSequence = read.FixedDocumentSequenceReader;
        var readDocument = readSequence.FixedDocuments[0];
        var readPage = readDocument.FixedPages[0];
        var (rootName, rootNamespace) = ReadRoot(readPage.XmlReader);

        await Assert.That(readSequence.Uri.OriginalString).IsEqualTo("/FixedDocumentSequence.fdseq");
        await Assert.That(readSequence.FixedDocuments.Count).IsEqualTo(1);
        await Assert.That(readSequence.PrintTicket).IsNull();
        await Assert.That(readDocument.Uri.OriginalString).IsEqualTo("/Documents/1/FixedDocument.fdoc");
        await Assert.That(readDocument.DocumentNumber).IsEqualTo(1);
        await Assert.That(readDocument.FixedPages.Count).IsEqualTo(1);
        await Assert.That(readPage.Uri.OriginalString).IsEqualTo("/Documents/1/Pages/1.fpage");
        await Assert.That(readPage.PageNumber).IsEqualTo(1);
        await Assert.That(readPage.PrintTicket.PageOrientation).IsEqualTo(PageOrientation.Landscape);
        await Assert.That(rootName).IsEqualTo(FixedPage);
        await Assert.That(rootNamespace).IsEqualTo(XpsNamespace);
        await Assert.That(readSequence.GetFixedDocument(readDocument.Uri)).IsSameReferenceAs(readDocument);
        await Assert.That(readDocument.GetFixedPage(readPage.Uri)).IsSameReferenceAs(readPage);
        read.Close();
    }

    /// <summary>Verifies documents and pages are numbered in the order they are added.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DocumentsAndPagesAreNumberedInOrder()
    {
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var sequence = document.AddFixedDocumentSequence();
            for (var d = 0; d < DocumentCount; d++)
            {
                var fixedDocument = sequence.AddFixedDocument();
                for (var p = 0; p < (d == 0 ? PageCount : 1); p++)
                {
                    var page = fixedDocument.AddFixedPage();
                    WritePage(page.XmlWriter, XpsNamespace);
                    page.Commit();
                }

                fixedDocument.Commit();
            }

            sequence.Commit();
            document.Close();
        }

        using var readPackage = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var read = new XpsDocument(readPackage);
        var documents = read.FixedDocumentSequenceReader.FixedDocuments;

        await Assert.That(documents.Count).IsEqualTo(DocumentCount);
        await Assert.That(documents[0].FixedPages.Count).IsEqualTo(PageCount);
        await Assert.That(documents[0].FixedPages[PageCount - 1].Uri.OriginalString).IsEqualTo("/Documents/1/Pages/3.fpage");
        await Assert.That(documents[0].FixedPages[PageCount - 1].PageNumber).IsEqualTo(PageCount);
        await Assert.That(documents[1].Uri.OriginalString).IsEqualTo("/Documents/2/FixedDocument.fdoc");
        await Assert.That(documents[1].DocumentNumber).IsEqualTo(DocumentCount);
        await Assert.That(documents[1].FixedPages[0].Uri.OriginalString).IsEqualTo("/Documents/2/Pages/1.fpage");
        read.Close();
    }

    /// <summary>Verifies the document reports how its package was opened and rejects use after it is closed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DocumentReportsAccessAndRejectsUseAfterClose()
    {
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var readerAndWriter = document.IsReader && document.IsWriter;
            var emptySequence = document.FixedDocumentSequenceReader;
            var sequence = document.AddFixedDocumentSequence();

            await Assert.That(readerAndWriter).IsTrue();
            await Assert.That(emptySequence).IsNull();
            await Assert.That(document.Uri).IsNull();
            await Assert.That(() => document.AddFixedDocumentSequence()).Throws<XpsPackagingException>();
            sequence.Commit();
            document.Close();
            document.Close();
            await Assert.That(() => document.IsReader).Throws<ObjectDisposedException>();
            await Assert.That(() => document.AddFixedDocumentSequence()).Throws<ObjectDisposedException>();
        }

        using var readPackage = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var read = new XpsDocument(readPackage, CompressionOption.Normal, "memory.xps");

        await Assert.That(read.IsReader).IsTrue();
        await Assert.That(read.IsWriter).IsFalse();
        await Assert.That(read.Uri.OriginalString).IsEqualTo("memory.xps");
        await Assert.That(read.CoreDocumentProperties).IsSameReferenceAs(readPackage.PackageProperties);
        await Assert.That(() => read.AddFixedDocumentSequence()).Throws<XpsPackagingException>();
        read.Close();
    }

    /// <summary>Verifies the package thumbnail is written once, with a supported image type, and read back.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PackageThumbnailIsWrittenAndReadBack()
    {
        byte[] image = [1, 2, 3];
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var none = document.Thumbnail;

            await Assert.That(none).IsNull();
            await Assert.That(() => document.AddThumbnail(XpsImageType.TiffImageType)).Throws<XpsPackagingException>();
            var thumbnail = document.AddThumbnail(XpsImageType.JpegImageType);
            await thumbnail.GetStream().WriteAsync(image);
            thumbnail.Commit();
            await Assert.That(document.Thumbnail).IsSameReferenceAs(thumbnail);
            await Assert.That(thumbnail.Uri.OriginalString).EndsWith(".jpg");
            await Assert.That(() => document.AddThumbnail(XpsImageType.PngImageType)).Throws<XpsPackagingException>();
            document.Close();
        }

        using var readPackage = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var read = new XpsDocument(readPackage);
        var data = new byte[image.Length];
        var count = await read.Thumbnail.GetStream().ReadAsync(data);

        await Assert.That(count).IsEqualTo(image.Length);
        await Assert.That(data).IsEquivalentTo(image);
        read.Close();
    }

    /// <summary>Verifies a document is signable unless one of its XML parts uses markup compatibility.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DocumentIsSignableWithoutMarkupCompatibility()
    {
        await Assert.That(await IsSignableAsync(XpsNamespace)).IsTrue();
        await Assert.That(await IsSignableAsync(CompatibilityNamespace)).IsFalse();
    }

    /// <summary>Verifies a package file is created, shared between readers, and refused to a writer while it is being read.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PackageFileIsSharedBetweenReaders()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xps");
        try
        {
            using var written = new XpsDocument(path, FileAccess.ReadWrite);
            var sequence = written.AddFixedDocumentSequence();
            var fixedDocument = sequence.AddFixedDocument();
            fixedDocument.Commit();
            sequence.Commit();
            var absolute = written.Uri.IsAbsoluteUri;
            written.Close();

            using var first = new XpsDocument(path, FileAccess.Read);
            using var second = new XpsDocument(path, FileAccess.Read, CompressionOption.Fast);
            var documents = second.FixedDocumentSequenceReader.FixedDocuments.Count;

            await Assert.That(absolute).IsTrue();
            await Assert.That(documents).IsEqualTo(1);
            await Assert.That(() => new XpsDocument(path, FileAccess.ReadWrite)).Throws<UnauthorizedAccessException>();
            first.Close();
            await Assert.That(second.IsReader).IsTrue();
            second.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Verifies a package created for writing only gets a print ticket for every node, as a print pipeline expects.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WriteOnlyPackageGetsPrintTickets()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xps");
        try
        {
            using var written = new XpsDocument(path, FileAccess.Write);
            var sequence = written.AddFixedDocumentSequence();
            var fixedDocument = sequence.AddFixedDocument();
            var page = fixedDocument.AddFixedPage();
            WritePage(page.XmlWriter, XpsNamespace);
            page.Commit();
            fixedDocument.Commit();
            sequence.Commit();
            written.Close();

            using var package = Package.Open(path, FileMode.Open, FileAccess.Read);

            await Assert.That(package.PartExists(new("/MetaData/Job_PT.xml", UriKind.Relative))).IsTrue();
            await Assert.That(package.PartExists(new("/Documents/1/Document_PT.xml", UriKind.Relative))).IsTrue();
            await Assert.That(package.PartExists(new("/Documents/1/Page1_PT.xml", UriKind.Relative))).IsTrue();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Reads the name and the namespace of the root element of page markup.</summary>
    /// <param name="reader">The page reader.</param>
    /// <returns>The local name and the namespace of the root element.</returns>
    private static (string LocalName, string Namespace) ReadRoot(XmlReader reader)
    {
        _ = reader.MoveToContent();
        return (reader.LocalName, reader.NamespaceURI);
    }

    /// <summary>Writes minimal fixed page markup whose root element is in a given namespace.</summary>
    /// <param name="writer">The page writer.</param>
    /// <param name="namespaceUri">The namespace of the root element.</param>
    private static void WritePage(XmlWriter writer, string namespaceUri)
    {
        writer.WriteStartElement(FixedPage, namespaceUri);
        writer.WriteAttributeString("Width", "816");
        writer.WriteAttributeString("Height", "1056");
        writer.WriteEndElement();
    }

    /// <summary>Writes a one-page document whose page markup uses a namespace and asks whether it is signable.</summary>
    /// <param name="pageNamespace">The namespace of the page root element.</param>
    /// <returns>Whether the document is signable.</returns>
    private static async Task<bool> IsSignableAsync(string pageNamespace)
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        using var document = new XpsDocument(package);
        var sequence = document.AddFixedDocumentSequence();
        var fixedDocument = sequence.AddFixedDocument();
        var page = fixedDocument.AddFixedPage();
        WritePage(page.XmlWriter, pageNamespace);
        page.Commit();
        fixedDocument.Commit();
        sequence.Commit();
        var signable = document.IsSignable;
        document.Close();
        return signable;
    }
}
