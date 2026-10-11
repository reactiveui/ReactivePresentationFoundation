// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Xps;
using System.Windows.Xps.Packaging;
using System.Xml;

namespace RPF.Printing.Tests;

/// <summary>Tests loading the fixed document sequence of an XPS package into document objects.</summary>
public sealed class XpsFixedDocumentSequenceLoadTests
{
    /// <summary>The namespace of fixed page markup.</summary>
    private const string XpsNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>Verifies a package opened by path loads its sequence, whose document reference loads the fixed document.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PackageFileLoadsItsSequenceAndDocument()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xps");
        try
        {
            using (var written = new XpsDocument(path, FileAccess.ReadWrite))
            {
                var sequence = written.AddFixedDocumentSequence();
                var fixedDocument = sequence.AddFixedDocument();
                var page = fixedDocument.AddFixedPage();
                WritePage(page.XmlWriter);
                page.Commit();
                fixedDocument.Commit();
                sequence.Commit();
            }

            using var read = new XpsDocument(path, FileAccess.Read);
            var loaded = read.GetFixedDocumentSequence();
            var document = loaded.References[0].GetDocument(false);

            await Assert.That(loaded.References.Count).IsEqualTo(1);
            await Assert.That(document).IsNotNull();
            await Assert.That(document.Pages.Count).IsEqualTo(1);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Verifies the paginator of a loaded sequence pages across the documents of the package.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LoadedSequencePaginatesAcrossItsDocuments()
    {
        const int documentCount = 2;
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xps");
        try
        {
            using (var written = new XpsDocument(path, FileAccess.ReadWrite))
            {
                var sequence = written.AddFixedDocumentSequence();
                for (var index = 0; index < documentCount; index++)
                {
                    var fixedDocument = sequence.AddFixedDocument();
                    var page = fixedDocument.AddFixedPage();
                    WritePage(page.XmlWriter);
                    page.Commit();
                    fixedDocument.Commit();
                }

                sequence.Commit();
            }

            using var read = new XpsDocument(path, FileAccess.Read);
            var loaded = read.GetFixedDocumentSequence();
            var paginator = loaded.DocumentPaginator;
            var secondPage = paginator.GetPage(1);

            await Assert.That(paginator.Source).IsSameReferenceAs(loaded);
            await Assert.That(paginator.IsPageCountValid).IsTrue();
            await Assert.That(paginator.PageCount).IsEqualTo(documentCount);
            await Assert.That(secondPage.Visual).IsTypeOf<System.Windows.Documents.FixedPage>();
            await Assert.That(paginator.GetPage(documentCount)).IsSameReferenceAs(System.Windows.Documents.DocumentPage.Missing);
            await Assert.That(loaded.PrintTicket).IsNull();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Verifies loading needs a readable package with a URI and returns null for a package without a sequence.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LoadingNeedsReadablePackageWithUri()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        using var withoutUri = new XpsDocument(package);
        using var empty = new XpsDocument(package, CompressionOption.Normal, "pack-test.xps");

        await Assert.That(() => withoutUri.GetFixedDocumentSequence()).Throws<XpsPackagingException>();
        await Assert.That(empty.GetFixedDocumentSequence()).IsNull();
        withoutUri.Close();
        await Assert.That(() => withoutUri.GetFixedDocumentSequence()).Throws<ObjectDisposedException>();
    }

    /// <summary>Writes the smallest fixed page markup the XPS schema accepts.</summary>
    /// <param name="writer">The page writer.</param>
    private static void WritePage(XmlWriter writer)
    {
        writer.WriteStartElement("FixedPage", XpsNamespace);
        writer.WriteAttributeString("Width", "816");
        writer.WriteAttributeString("Height", "1056");
        writer.WriteAttributeString("xml", "lang", null, "en-US");
        writer.WriteEndElement();
    }
}
