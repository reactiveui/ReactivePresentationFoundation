// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks registered XPS sequence composition against seeded-schema WPF.</summary>
[NotInParallel]
public sealed class FixedDocumentSequencePackageTests
{
    /// <summary>The fixed-layout XML namespace.</summary>
    private const string FixedNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The sequence part name.</summary>
    private const string SequenceName = "sequence.fdseq";

    /// <summary>The first document part name.</summary>
    private const string FirstDocument = "first.fdoc";

    /// <summary>The second document part name.</summary>
    private const string SecondDocument = "second.fdoc";

    /// <summary>A fixed page used in the first document.</summary>
    private const string FirstPage = $"<FixedPage xmlns='{FixedNamespace}' Width='100' Height='200' xml:lang='en-US'/>";

    /// <summary>A fixed page used in the second document.</summary>
    private const string OtherPage = $"<FixedPage xmlns='{FixedNamespace}' Width='300' Height='400' xml:lang='en-US'/>";

    /// <summary>The first fixed document with two pages.</summary>
    private const string FirstMarkup = $"<FixedDocument xmlns='{FixedNamespace}'><PageContent Source='page.fpage'/><PageContent Source='next.fpage'/></FixedDocument>";

    /// <summary>The second fixed document with one page.</summary>
    private const string SecondMarkup = $"<FixedDocument xmlns='{FixedNamespace}'><PageContent Source='third.fpage'/></FixedDocument>";

    /// <summary>The sequence referencing both documents.</summary>
    private const string SequenceMarkup = $"<FixedDocumentSequence xmlns='{FixedNamespace}'><DocumentReference Source='first.fdoc'/><DocumentReference Source='second.fdoc'/></FixedDocumentSequence>";

    /// <summary>The sequence combines distinct documents and preserves page order and URI bases.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadsMultipleDocumentsAndPagesInOrder()
    {
        const int documentCount = 2;
        const int pageCount = 3;
        const int finalPageIndex = 2;
        const double firstWidth = 100;
        const double laterWidth = 300;
        using var fixture = CreateFixture(SequenceMarkup);
        var sequence = fixture.LoadSequence(SequenceName);
        var sequenceUri = new Uri(fixture.PartPackUri, SequenceName);
        await Assert.That(sequence.References.Count).IsEqualTo(documentCount);
        await Assert.That(((IUriContext)sequence).BaseUri).IsEqualTo(sequenceUri);
        await Assert.That(((IUriContext)sequence.References[0]).BaseUri).IsEqualTo(sequenceUri);
        await Assert.That(((IUriContext)sequence.References[1]).BaseUri).IsEqualTo(sequenceUri);
        var first = sequence.References[0].GetDocument(false)!;
        var second = sequence.References[1].GetDocument(false)!;
        await Assert.That(((IUriContext)first).BaseUri).IsEqualTo(new(sequenceUri, FirstDocument));
        await Assert.That(((IUriContext)second).BaseUri).IsEqualTo(new(sequenceUri, SecondDocument));
        await Assert.That(LogicalTreeHelper.GetParent(first)).IsSameReferenceAs(sequence);
        await Assert.That(LogicalTreeHelper.GetParent(second)).IsSameReferenceAs(sequence);
        var paginator = sequence.DocumentPaginator;
        await Assert.That(paginator.PageCount).IsEqualTo(pageCount);
        await Assert.That(((FixedPage)paginator.GetPage(0).Visual).Width).IsEqualTo(firstWidth);
        await Assert.That(((FixedPage)paginator.GetPage(1).Visual).Width).IsEqualTo(laterWidth);
        await Assert.That(((FixedPage)paginator.GetPage(finalPageIndex).Visual).Width).IsEqualTo(laterWidth);
    }

    /// <summary>Documents and their first pages expose their initialization-time loading state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReportsEagerDocumentAndPageLoading()
    {
        using var fixture = CreateFixture(SequenceMarkup);
        var sequence = fixture.LoadSequence(SequenceName);
        var first = CurrentlyLoaded(sequence.References[0]);
        var second = CurrentlyLoaded(sequence.References[1]);
        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsNotNull();

        // Source pages are weakly cached. The invalid-page tests verify eager loading
        // independently of whether a collection ran after LoadSequence.
        var firstPage = first!.Pages[0].GetPageRoot(false);
        var secondPage = second!.Pages[0].GetPageRoot(false);
        await Assert.That(HasLogicalChild(first.Pages[0])).IsTrue();
        await Assert.That(HasLogicalChild(first.Pages[1])).IsFalse();
        await Assert.That(HasLogicalChild(second.Pages[0])).IsTrue();
        GC.KeepAlive(firstPage);
        GC.KeepAlive(secondPage);
    }

    /// <summary>Repeated references to the same fixed-document part are invalid.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateDocumentSourcesAreRejected()
    {
        const string markup = $"<FixedDocumentSequence xmlns='{FixedNamespace}'><DocumentReference Source='first.fdoc'/><DocumentReference Source='first.fdoc'/></FixedDocumentSequence>";
        using var fixture = CreateFixture(markup);
        await Assert.That(() => fixture.LoadSequence(SequenceName)).Throws<XamlParseException>();
    }

    /// <summary>A missing referenced fixed document fails instead of becoming an empty sequence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingDocumentPartFailsSequenceLoad()
    {
        const string markup = $"<FixedDocumentSequence xmlns='{FixedNamespace}'><DocumentReference Source='missing.fdoc'/></FixedDocumentSequence>";
        using var fixture = CreateFixture(markup);
        await Assert.That(() => fixture.LoadSequence(SequenceName)).Throws<XamlParseException>();
    }

    /// <summary>Sequences reject a root outside the fixed-layout namespace.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WrongRootNamespaceFailsSequenceLoad()
    {
        using var fixture = CreateFixture("<FixedDocumentSequence xmlns='urn:wrong'/>");
        await Assert.That(() => fixture.LoadSequence(SequenceName)).Throws<XamlParseException>();
    }

    /// <summary>The internal loader does not impose the public XpsDocument root-type check.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InternalLoaderReturnsTheObjectProducedByValidMarkup()
    {
        using var fixture = CreateFixture(FirstMarkup);
        var result = fixture.LoadSequenceObject(SequenceName);
        await Assert.That(result).IsTypeOf<FixedDocument>();
    }

    /// <summary>An empty sequence is invalid in the validating-loader composition.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptySequenceFailsSchemaValidation()
    {
        using var fixture = CreateFixture($"<FixedDocumentSequence xmlns='{FixedNamespace}'/>");
        await Assert.That(() => fixture.LoadSequence(SequenceName)).Throws<XamlParseException>();
    }

    /// <summary>An invalid first page prevents its document and sequence from loading.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidFirstPageFailsSequenceLoad()
    {
        using var fixture = new XpsFixedPageMaterializerTests.Fixture($"<FixedPage xmlns='{FixedNamespace}' Width='0' Height='200' xml:lang='en-US'/>");
        fixture.AddDocument(FirstDocument, $"<FixedDocument xmlns='{FixedNamespace}'><PageContent Source='page.fpage'/></FixedDocument>");
        fixture.AddSequence(SequenceName, $"<FixedDocumentSequence xmlns='{FixedNamespace}'><DocumentReference Source='first.fdoc'/></FixedDocumentSequence>");
        await Assert.That(() => fixture.LoadSequence(SequenceName)).Throws<XamlParseException>();
    }

    /// <summary>The first page of the second document is also parsed during sequence loading.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidFirstPageOfSecondDocumentFailsSequenceLoad()
    {
        using var fixture = CreateFixture(SequenceMarkup, $"<FixedPage xmlns='{FixedNamespace}' Width='0' Height='200' xml:lang='en-US'/>");
        await Assert.That(() => fixture.LoadSequence(SequenceName)).Throws<XamlParseException>();
    }

    /// <summary>An invalid later page remains deferred until that page is requested.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidLaterPageRemainsDeferred()
    {
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        fixture.AddPage("next.fpage", $"<FixedPage xmlns='{FixedNamespace}' Width='0' Height='200' xml:lang='en-US'/>");
        fixture.AddDocument(FirstDocument, FirstMarkup);
        fixture.AddSequence(SequenceName, $"<FixedDocumentSequence xmlns='{FixedNamespace}'><DocumentReference Source='first.fdoc'/></FixedDocumentSequence>");
        var sequence = fixture.LoadSequence(SequenceName);
        var document = sequence.References[0].GetDocument(false)!;
        await Assert.That(HasLogicalChild(document.Pages[1])).IsFalse();
        await Assert.That(() => document.Pages[1].GetPageRoot(false)).Throws<XamlParseException>();
    }

    /// <summary>Sequence loading restores an earlier ambient package on success and failure.</summary>
    /// <param name="markup">The sequence markup.</param>
    /// <param name="fails">Whether loading should fail.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(SequenceMarkup, false)]
    [Arguments("<FixedDocumentSequence xmlns='urn:wrong'/>", true)]
    public async Task RestoresPreviousAmbientContext(string markup, bool fails)
    {
        var property = typeof(Visual).Assembly.GetType("MS.Internal.XpsLoadingContext", true)!
            .GetProperty("ActivePackageUri", BindingFlags.Static | BindingFlags.NonPublic)!;
        var previous = property.GetValue(null);
        var sentinel = new Uri("file:///prior-sequence-context.xps");
        property.SetValue(null, sentinel);
        try
        {
            using var fixture = CreateFixture(markup);
            if (fails)
            {
                await Assert.That(() => fixture.LoadSequence(SequenceName)).Throws<XamlParseException>();
            }
            else
            {
                _ = fixture.LoadSequence(SequenceName);
            }

            await Assert.That(property.GetValue(null)).IsEqualTo(sentinel);
        }
        finally
        {
            property.SetValue(null, previous);
        }
    }

    /// <summary>Package-level duplicate thumbnails are rejected before materialization.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicatePackageThumbnailsFailSequenceLoad()
    {
        using var fixture = CreateFixture(SequenceMarkup);
        fixture.AddDuplicatePackageThumbnails();
        await Assert.That(() => fixture.LoadSequence(SequenceName)).Throws<FileFormatException>();
    }

    /// <summary>Two print-ticket relationships on a sequence part are rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateSequencePrintTicketsFailBeforeLoading()
    {
        using var fixture = CreateFixture(SequenceMarkup);
        fixture.AddDuplicateSequencePrintTickets(SequenceName);
        await Assert.That(() => fixture.LoadSequence(SequenceName)).Throws<FileFormatException>();
    }

    /// <summary>A sequence part cannot be loaded on behalf of a different package.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParentFromAnotherPackageIsRejected()
    {
        using var fixture = CreateFixture(SequenceMarkup);
        var other = new Uri("pack://file:,,,other-sequence.xps/Pages/parent.fdseq");
        await Assert.That(() => fixture.LoadSequenceObject(SequenceName, other)).Throws<FileFormatException>();
    }

    /// <summary>An external document URI in a sequence cannot escape the source package.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExternalDocumentSourceFailsSequenceLoad()
    {
        const string markup = $"<FixedDocumentSequence xmlns='{FixedNamespace}'><DocumentReference Source='https://outside.test/other.fdoc'/></FixedDocumentSequence>";
        using var fixture = CreateFixture(markup);
        await Assert.That(() => fixture.LoadSequence(SequenceName)).Throws<XamlParseException>();
    }

    /// <summary>Assembles two documents and three pages in a registered package.</summary>
    /// <param name="sequenceMarkup">The sequence source.</param>
    /// <param name="thirdPage">The first page of the second document.</param>
    /// <returns>The package fixture.</returns>
    private static XpsFixedPageMaterializerTests.Fixture CreateFixture(string sequenceMarkup, string thirdPage = OtherPage)
    {
        var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        fixture.AddPage("next.fpage", OtherPage);
        fixture.AddPage("third.fpage", thirdPage);
        fixture.AddDocument(FirstDocument, FirstMarkup);
        fixture.AddDocument(SecondDocument, SecondMarkup);
        fixture.AddSequence(SequenceName, sequenceMarkup);
        return fixture;
    }

    /// <summary>Reads WPF's currently loaded document identity without triggering a load.</summary>
    /// <param name="reference">The document reference.</param>
    /// <returns>The loaded document, if any.</returns>
    private static FixedDocument? CurrentlyLoaded(DocumentReference reference) =>
        (FixedDocument?)typeof(DocumentReference).GetProperty("CurrentlyLoadedDoc", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(reference);

    /// <summary>Tests whether a page content exposes a loaded logical child.</summary>
    /// <param name="content">The page reference.</param>
    /// <returns>Whether the child is present.</returns>
    private static bool HasLogicalChild(PageContent content) => LogicalTreeHelper.GetChildren(content).GetEnumerator().MoveNext();
}
