// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Xps;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;
using System.Xml;

namespace RPF.Printing.Tests;

/// <summary>Tests the packaging policy that writes serialized parts into an XPS document.</summary>
public sealed class XpsPackagingPolicyTests
{
    /// <summary>The namespace of XPS markup.</summary>
    private const string XpsNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The namespace of the resource dictionary keys.</summary>
    private const string KeyNamespace = "http://schemas.microsoft.com/xps/2005/06/resourcedictionary-key";

    /// <summary>The relationship type of a resource a page needs.</summary>
    private const string RequiredResource = "http://schemas.microsoft.com/xps/2005/06/required-resource";

    /// <summary>The content type of the images the tests add.</summary>
    private const string Png = "image/png";

    /// <summary>The name of a link target on the test page.</summary>
    private const string LinkTarget = "Chapter1";

    /// <summary>The name of a font the tests acquire.</summary>
    private const string Arial = "Arial";

    /// <summary>The root element of a sequence.</summary>
    private const string SequenceElement = "FixedDocumentSequence";

    /// <summary>The root element of a document.</summary>
    private const string DocumentElement = "FixedDocument";

    /// <summary>The element the test page holds.</summary>
    private const string ContentElement = "Canvas";

    /// <summary>The copy count of the sequence print ticket.</summary>
    private const int SequenceCopies = 2;

    /// <summary>The copy count of the document print ticket.</summary>
    private const int DocumentCopies = 3;

    /// <summary>The copy count of the page print ticket.</summary>
    private const int PageCopies = 4;

    /// <summary>The progress reported while the structure of a package is written.</summary>
    private static readonly PackagingAction[] StructureActions =
        [PackagingAction.AddingDocumentSequence, PackagingAction.AddingFixedDocument, PackagingAction.AddingFixedPage];

    /// <summary>The progress reported while an image, a color profile and a resource dictionary are added.</summary>
    private static readonly PackagingAction[] ResourceActions = [PackagingAction.ImageAdded, PackagingAction.ResourceAdded, PackagingAction.ResourceAdded];

    /// <summary>The elements of the test page, in document order.</summary>
    private static readonly string[] PageElementNames = ["FixedPage", "FixedPage.Resources", "ResourceDictionary", "SolidColorBrush", ContentElement];

    /// <summary>The namespaces of the elements of the test page.</summary>
    private static readonly string[] PageNamespaceNames = [XpsNamespace];

    /// <summary>Verifies a sequence, a document and a page written through the policy form a readable package.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PolicyWritesSequenceDocumentAndPage()
    {
        await using var stream = new MemoryStream();
        var actions = new List<PackagingAction>();
        Uri? documentUri;
        Uri? pageUri;
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var policy = new XpsPackagingPolicy(document);
            policy.PackagingProgressEvent += (_, e) => actions.Add(e.Action);
            var before = policy.CurrentFixedDocumentUri;
            (documentUri, pageUri) = WriteOnePage(policy);

            await Assert.That(before).IsNull();
            await Assert.That(policy.CurrentFixedDocumentUri).IsNull();
            await Assert.That(policy.CurrentFixedPageUri).IsNull();
        }

        var written = ReadBack(stream);

        await Assert.That(documentUri).IsNotNull();
        await Assert.That(pageUri).IsNotNull();
        await Assert.That(actions).IsEquivalentTo(StructureActions);
        await Assert.That(written.Documents).IsEqualTo(1);
        await Assert.That(written.Pages).IsEqualTo(1);
        await Assert.That(written.PageUri).IsEqualTo(pageUri);
        await Assert.That(written.PageElements).IsEquivalentTo(PageElementNames);
        await Assert.That(written.PageNamespaces).IsEquivalentTo(PageNamespaceNames);
        await Assert.That(written.DocumentMarkup).Contains($"<LinkTarget Name=\"{LinkTarget}\"");
    }

    /// <summary>Verifies a resource stream is shared by its users and its part is committed after the last release.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ResourceStreamsAreSharedUntilReleased()
    {
        await using var stream = new MemoryStream();
        var actions = new List<PackagingAction>();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var policy = new XpsPackagingPolicy(document);
            StartPage(policy);
            policy.PackagingProgressEvent += (_, e) => actions.Add(e.Action);

            var image = policy.AcquireResourceStreamForXpsImage(Png);
            var sameImage = policy.AcquireResourceStreamForXpsImage(Png);
            var imageUri = image.Uri;
            image.Stream.WriteByte(1);
            policy.RelateResourceToCurrentPage(imageUri, RequiredResource);
            policy.ReleaseResourceStreamForXpsImage();
            var streamAfterFirstRelease = image.Stream;
            policy.ReleaseResourceStreamForXpsImage();
            var color = policy.AcquireResourceStreamForXpsColorContext("profile");
            policy.ReleaseResourceStreamForXpsColorContext();
            var dictionary = policy.AcquireResourceStreamForXpsResourceDictionary("dictionary");
            policy.ReleaseResourceStreamForXpsResourceDictionary();

            await Assert.That(sameImage).IsSameReferenceAs(image);
            await Assert.That(streamAfterFirstRelease).IsNotNull();
            await Assert.That(image.Stream).IsNull();
            await Assert.That(image.Uri).IsNull();
            await Assert.That(imageUri.OriginalString).EndsWith(".png");
            await Assert.That(color).IsNotNull();
            await Assert.That(dictionary).IsNotNull();
            await Assert.That(policy.ReleaseResourceStreamForXpsImage).Throws<XpsSerializationException>();
            await Assert.That(policy.ReleaseResourceStreamForXpsColorContext).Throws<XpsSerializationException>();
            await Assert.That(policy.ReleaseResourceStreamForXpsResourceDictionary).Throws<XpsSerializationException>();
            FinishPage(policy);
        }

        using var readPackage = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var read = new XpsDocument(readPackage);
        var page = read.FixedDocumentSequenceReader.FixedDocuments[0].FixedPages[0];

        await Assert.That(actions).IsEquivalentTo(ResourceActions);
        await Assert.That(page.Images.Count).IsEqualTo(1);
        await Assert.That(page.ColorContexts.Count).IsEqualTo(1);
        await Assert.That(page.ResourceDictionaries.Count).IsEqualTo(1);
    }

    /// <summary>Verifies fonts are acquired either as the one font of the page or by name, and never both at once.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FontsAreAcquiredSinglyOrByName()
    {
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var policy = new XpsPackagingPolicy(document);
            StartPage(policy);

            var single = policy.AcquireResourceStreamForXpsFont();
            var namedWhileSingle = policy.AcquireResourceStreamForXpsFont(Arial);
            policy.ReleaseResourceStreamForXpsFont(Arial);
            policy.ReleaseResourceStreamForXpsFont();
            var arial = policy.AcquireResourceStreamForXpsFont(Arial);
            var arialAgain = policy.AcquireResourceStreamForXpsFont(Arial);
            var times = policy.AcquireResourceStreamForXpsFont("Times");
            var singleWhileNamed = policy.AcquireResourceStreamForXpsFont();
            var arialUri = arial.Uri;
            var timesUri = times.Uri;
            policy.ReleaseResourceStreamForXpsFont();
            policy.ReleaseResourceStreamForXpsFont(Arial);
            policy.ReleaseResourceStreamForXpsFont(Arial);

            await Assert.That(single).IsNotNull();
            await Assert.That(namedWhileSingle).IsNull();
            await Assert.That(arialAgain).IsSameReferenceAs(arial);
            await Assert.That(times).IsNotSameReferenceAs(arial);
            await Assert.That(timesUri).IsNotEqualTo(arialUri);
            await Assert.That(arialUri.OriginalString).EndsWith(".ODTTF");
            await Assert.That(singleWhileNamed).IsNull();
            await Assert.That(() => policy.ReleaseResourceStreamForXpsFont("Courier")).Throws<XpsSerializationException>();
            policy.ReleaseResourceStreamForXpsFont("Times");
            policy.RelateRestrictedFontToCurrentDocument(timesUri);

            // Once every named font is released the page takes a single font again.
            await Assert.That(policy.AcquireResourceStreamForXpsFont()).IsNotNull();
            policy.ReleaseResourceStreamForXpsFont();
            FinishPage(policy);
        }

        using var readPackage = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var read = new XpsDocument(readPackage);
        var page = read.FixedDocumentSequenceReader.FixedDocuments[0].FixedPages[0];
        var restricted = 0;
        foreach (var font in page.Fonts)
        {
            restricted += font.IsRestricted ? 1 : 0;
        }

        await Assert.That(page.Fonts.Count).IsEqualTo(PageCopies);
        await Assert.That(restricted).IsEqualTo(1);
    }

    /// <summary>Verifies the page members fail, and the document members do nothing, while no such part is being written.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MembersNeedTheirPart()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        using var document = new XpsDocument(package);
        var policy = new XpsPackagingPolicy(document, PackageInterleavingOrder.None);
        var resource = new Uri("/Resources/a.png", UriKind.Relative);

        await Assert.That(static () => new XpsPackagingPolicy(null!)).Throws<ArgumentNullException>();
        await Assert.That(policy.AcquireXmlWriterForFixedDocument()).IsNull();
        await Assert.That(policy.AcquireXmlWriterForFixedPage()).IsNull();
        await Assert.That(policy.CurrentFixedPageUri).IsNull();
        await Assert.That(() => policy.AcquireResourceStreamForXpsImage(Png)).Throws<XpsSerializationException>();
        await Assert.That(() => policy.AcquireResourceStreamForXpsFont()).Throws<XpsSerializationException>();
        await Assert.That(() => policy.AcquireResourceStreamForXpsColorContext("c")).Throws<XpsSerializationException>();
        await Assert.That(() => policy.AcquireResourceStreamForXpsResourceDictionary("d")).Throws<XpsSerializationException>();
        await Assert.That(policy.AcquireXmlWriterForPage).Throws<InvalidOperationException>();
        await Assert.That(policy.AcquireXmlWriterForResourceDictionary).Throws<InvalidOperationException>();
        await Assert.That(policy.PreCommitCurrentPage).Throws<InvalidOperationException>();
        await Assert.That(policy.AcquireStreamForLinkTargets).Throws<ArgumentNullException>();
        await Assert.That(policy.ReleaseXmlWriterForFixedPage).Throws<XpsSerializationException>();
        await Assert.That(policy.ReleaseXmlWriterForFixedDocument).Throws<XpsSerializationException>();
        await Assert.That(policy.ReleaseXmlWriterForFixedDocumentSequence).Throws<XpsSerializationException>();
        await Assert.That(() => policy.PersistPrintTicket(null!)).Throws<ArgumentNullException>();

        // Without a page or a document these do nothing.
        policy.RelateResourceToCurrentPage(resource, RequiredResource);
        policy.RelateRestrictedFontToCurrentDocument(resource);
        policy.PersistPrintTicket(new());
    }

    /// <summary>Verifies a print ticket goes to the innermost part that is being written.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PrintTicketGoesToTheInnermostPart()
    {
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var policy = new XpsPackagingPolicy(document);
            policy.AcquireXmlWriterForFixedDocumentSequence().WriteStartElement(SequenceElement, XpsNamespace);
            policy.PersistPrintTicket(new() { CopyCount = SequenceCopies });
            policy.AcquireXmlWriterForFixedDocument().WriteStartElement(DocumentElement, XpsNamespace);
            policy.PersistPrintTicket(new() { CopyCount = DocumentCopies });
            WritePageRoot(policy.AcquireXmlWriterForFixedPage());
            policy.PersistPrintTicket(new() { CopyCount = PageCopies });
            FinishPage(policy);
        }

        using var readPackage = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var read = new XpsDocument(readPackage);
        var sequence = read.FixedDocumentSequenceReader;
        var fixedDocument = sequence.FixedDocuments[0];

        await Assert.That(sequence.PrintTicket.CopyCount).IsEqualTo(SequenceCopies);
        await Assert.That(fixedDocument.PrintTicket.CopyCount).IsEqualTo(DocumentCopies);
        await Assert.That(fixedDocument.FixedPages[0].PrintTicket.CopyCount).IsEqualTo(PageCopies);
    }

    /// <summary>Verifies a writer acquired twice stays open until it is released twice.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WritersAreCountedByTheirUsers()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        using var document = new XpsDocument(package);
        var policy = new XpsPackagingPolicy(document);
        var sequenceWriter = policy.AcquireXmlWriterForFixedDocumentSequence();
        var sameSequenceWriter = policy.AcquireXmlWriterForFixedDocumentSequence();
        sequenceWriter.WriteStartElement(SequenceElement, XpsNamespace);
        var documentWriter = policy.AcquireXmlWriterForFixedDocument();
        var sameDocumentWriter = policy.AcquireXmlWriterForFixedDocument();
        documentWriter.WriteStartElement(DocumentElement, XpsNamespace);
        var pageWriter = policy.AcquireXmlWriterForFixedPage();
        var samePageWriter = policy.AcquireXmlWriterForFixedPage();
        WritePageRoot(pageWriter);
        var firstPage = policy.CurrentFixedPageUri;
        policy.ReleaseXmlWriterForFixedPage();
        var pageAfterOneRelease = policy.CurrentFixedPageUri;
        policy.ReleaseXmlWriterForFixedPage();
        var pageAfterTwoReleases = policy.CurrentFixedPageUri;
        WritePageRoot(policy.AcquireXmlWriterForFixedPage());
        var secondPage = policy.CurrentFixedPageUri;
        policy.ReleaseXmlWriterForFixedPage();
        policy.ReleaseXmlWriterForFixedDocument();
        var documentAfterOneRelease = policy.CurrentFixedDocumentUri;
        policy.ReleaseXmlWriterForFixedDocument();
        policy.ReleaseXmlWriterForFixedDocumentSequence();
        policy.ReleaseXmlWriterForFixedDocumentSequence();

        await Assert.That(sameSequenceWriter).IsSameReferenceAs(sequenceWriter);
        await Assert.That(sameDocumentWriter).IsSameReferenceAs(documentWriter);
        await Assert.That(samePageWriter).IsSameReferenceAs(pageWriter);
        await Assert.That(pageAfterOneRelease).IsEqualTo(firstPage);
        await Assert.That(pageAfterTwoReleases).IsNull();
        await Assert.That(secondPage).IsNotEqualTo(firstPage);
        await Assert.That(documentAfterOneRelease).IsNotNull();
        await Assert.That(policy.CurrentFixedDocumentUri).IsNull();
        await Assert.That(policy.ReleaseXmlWriterForFixedDocumentSequence).Throws<XpsSerializationException>();
        await Assert.That(document.FixedDocumentSequenceReader.FixedDocuments[0].FixedPages.Count).IsEqualTo(SequenceCopies);
    }

    /// <summary>Writes a sequence with one document and one page that has a resource, content and a link target.</summary>
    /// <param name="policy">The policy to write through.</param>
    /// <returns>The part names of the document and the page while they were being written.</returns>
    private static (Uri? Document, Uri? Page) WriteOnePage(XpsPackagingPolicy policy)
    {
        StartPage(policy);
        var names = (policy.CurrentFixedDocumentUri, policy.CurrentFixedPageUri);
        var resources = policy.AcquireXmlWriterForResourceDictionary();
        resources.WriteStartElement("SolidColorBrush");
        resources.WriteAttributeString("x", "Key", KeyNamespace, "Ink");
        resources.WriteAttributeString("Color", "#FF000000");
        resources.WriteEndElement();
        var content = policy.AcquireXmlWriterForPage();
        content.WriteStartElement(ContentElement);
        content.WriteAttributeString("Background", "{StaticResource Ink}");
        content.WriteEndElement();
        policy.AcquireStreamForLinkTargets().Add(LinkTarget);
        FinishPage(policy);
        return names;
    }

    /// <summary>Starts a sequence, a document and a page.</summary>
    /// <param name="policy">The policy to write through.</param>
    private static void StartPage(XpsPackagingPolicy policy)
    {
        policy.AcquireXmlWriterForFixedDocumentSequence().WriteStartElement(SequenceElement, XpsNamespace);
        policy.AcquireXmlWriterForFixedDocument().WriteStartElement(DocumentElement, XpsNamespace);
        WritePageRoot(policy.AcquireXmlWriterForFixedPage());
    }

    /// <summary>Starts the root element of a page.</summary>
    /// <param name="writer">The page writer.</param>
    private static void WritePageRoot(XmlWriter writer)
    {
        writer.WriteStartElement("FixedPage", XpsNamespace);
        writer.WriteAttributeString("Width", "816");
        writer.WriteAttributeString("Height", "1056");
        writer.WriteAttributeString("xml", "lang", null, "en-US");
    }

    /// <summary>Puts the current page together and releases the page, the document and the sequence.</summary>
    /// <param name="policy">The policy to write through.</param>
    private static void FinishPage(XpsPackagingPolicy policy)
    {
        policy.PreCommitCurrentPage();
        policy.ReleaseXmlWriterForFixedPage();
        policy.ReleaseXmlWriterForFixedDocument();
        policy.ReleaseXmlWriterForFixedDocumentSequence();
    }

    /// <summary>Reads a written package back.</summary>
    /// <param name="stream">The package data.</param>
    /// <returns>What the package holds.</returns>
    private static WrittenPackage ReadBack(MemoryStream stream)
    {
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var document = new XpsDocument(package);
        var sequence = document.FixedDocumentSequenceReader;
        var fixedDocument = sequence.FixedDocuments[0];
        var page = fixedDocument.FixedPages[0];
        var elements = new List<string>();
        var namespaces = new HashSet<string>(StringComparer.Ordinal);
        var reader = page.XmlReader;
        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element)
            {
                continue;
            }

            elements.Add(reader.LocalName);
            _ = namespaces.Add(reader.NamespaceURI);
        }

        using var documentText = new StreamReader(package.GetPart(fixedDocument.Uri).GetStream(FileMode.Open, FileAccess.Read));
        return new(sequence.FixedDocuments.Count, fixedDocument.FixedPages.Count, page.Uri, elements, namespaces, documentText.ReadToEnd());
    }

    /// <summary>Describes what a written package holds.</summary>
    /// <param name="Documents">The number of documents in the sequence.</param>
    /// <param name="Pages">The number of pages in the first document.</param>
    /// <param name="PageUri">The part name of the first page.</param>
    /// <param name="PageElements">The element names of the page markup, in document order.</param>
    /// <param name="PageNamespaces">The namespaces the page elements are in.</param>
    /// <param name="DocumentMarkup">The markup of the first document.</param>
    private sealed record WrittenPackage(int Documents, int Pages, Uri PageUri, List<string> PageElements, HashSet<string> PageNamespaces, string DocumentMarkup);
}
