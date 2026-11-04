// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks package-backed DocumentReference behavior against seeded-schema WPF.</summary>
[NotInParallel]
public sealed class DocumentReferencePackageSourceTests
{
    /// <summary>The XPS fixed payload namespace.</summary>
    private const string FixedNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The initial document part name.</summary>
    private const string DocumentName = "document.fdoc";

    /// <summary>The replacement document part name.</summary>
    private const string NextDocumentName = "next.fdoc";

    /// <summary>The first page source.</summary>
    private const string PageName = "page.fpage";

    /// <summary>A valid first page.</summary>
    private const string FirstPage = $"<FixedPage xmlns='{FixedNamespace}' Width='100' Height='200' xml:lang='en-US'/>";

    /// <summary>A valid second page.</summary>
    private const string SecondPage = $"<FixedPage xmlns='{FixedNamespace}' Width='300' Height='400' xml:lang='en-US'/>";

    /// <summary>The initial document with two relative page references.</summary>
    private const string DocumentMarkup = $"<FixedDocument xmlns='{FixedNamespace}'><PageContent Source='page.fpage'/><PageContent Source='next.fpage'/></FixedDocument>";

    /// <summary>The replacement document containing only the second page.</summary>
    private const string NextMarkup = $"<FixedDocument xmlns='{FixedNamespace}'><PageContent Source='next.fpage'/></FixedDocument>";

    /// <summary>A loaded document keeps identity and resolves its page references relative to the document part.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadsDocumentAndItsRelativePages()
    {
        const int expectedPages = 2;
        const double firstWidth = 100;
        const double secondWidth = 300;
        using var fixture = CreateFixture();
        var reference = CreateReference(fixture.PartPackUri, DocumentName);
        var document = reference.GetDocument(false)!;
        var documentUri = new Uri(fixture.PartPackUri, DocumentName);
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(document);
        await Assert.That(document.Pages.Count).IsEqualTo(expectedPages);
        await Assert.That(((IUriContext)document).BaseUri).IsEqualTo(documentUri);
        await Assert.That(((IUriContext)document.Pages[0]).BaseUri).IsEqualTo(documentUri);
        await Assert.That(((IUriContext)document.Pages[1]).BaseUri).IsEqualTo(documentUri);
        await Assert.That(document.Pages[0].GetPageRoot(false).Width).IsEqualTo(firstWidth);
        await Assert.That(document.Pages[1].GetPageRoot(false).Width).IsEqualTo(secondWidth);
    }

    /// <summary>The document's first page is loaded before the source-backed document returns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FirstPageLoadsEagerlyAndLaterPageRemainsDeferred()
    {
        using var fixture = CreateFixture();
        var document = CreateReference(fixture.PartPackUri, DocumentName).GetDocument(false)!;
        await Assert.That(HasLogicalChild(document.Pages[0])).IsTrue();
        await Assert.That(HasLogicalChild(document.Pages[1])).IsFalse();
    }

    /// <summary>A malformed first page prevents the document load from succeeding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidFirstPageFailsDuringDocumentLoad()
    {
        using var fixture = new XpsFixedPageMaterializerTests.Fixture($"<FixedPage xmlns='{FixedNamespace}' Width='0' Height='200' xml:lang='en-US'/>");
        fixture.AddDocument(DocumentName, $"<FixedDocument xmlns='{FixedNamespace}'><PageContent Source='page.fpage'/></FixedDocument>");
        var reference = CreateReference(fixture.PartPackUri, DocumentName);
        await Assert.That(() => reference.GetDocument(false)).Throws<XamlParseException>();
    }

    /// <summary>A forced source reload replaces the cached document identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForceReloadReplacesSourceDocumentIdentity()
    {
        using var fixture = CreateFixture();
        var reference = CreateReference(fixture.PartPackUri, DocumentName);
        var first = reference.GetDocument(false);
        var second = reference.GetDocument(true);
        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(second);
    }

    /// <summary>Changing Source preserves a previously source-loaded document until a forced reload.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceChangeRetainsLoadedIdentityUntilForced()
    {
        using var fixture = CreateFixture();
        var reference = CreateReference(fixture.PartPackUri, DocumentName);
        var first = reference.GetDocument(false);
        reference.Source = new(NextDocumentName, UriKind.Relative);
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(first);
        var second = reference.GetDocument(true)!;
        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(second.Pages.Count).IsEqualTo(1);
        await Assert.That(((IUriContext)second).BaseUri).IsEqualTo(new(fixture.PartPackUri, NextDocumentName));
    }

    /// <summary>An explicit document wins even when forcing a reload; clearing it reloads Source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitDocumentWinsUntilCleared()
    {
        using var fixture = CreateFixture();
        var reference = CreateReference(fixture.PartPackUri, DocumentName);
        var initial = reference.GetDocument(false);
        var attached = new FixedDocument();
        reference.SetDocument(attached);
        await Assert.That(reference.GetDocument(true)).IsSameReferenceAs(attached);
        reference.SetDocument(null!);
        var reloaded = reference.GetDocument(false);
        await Assert.That(reloaded).IsNotSameReferenceAs(initial);
        await Assert.That(reloaded).IsNotSameReferenceAs(attached);
    }

    /// <summary>A failed forced load and an empty Source do not discard the previously loaded identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedForcedReloadPreservesPreviousIdentity()
    {
        using var fixture = CreateFixture();
        var reference = CreateReference(fixture.PartPackUri, DocumentName);
        var loaded = reference.GetDocument(false);
        reference.Source = new("missing.fdoc", UriKind.Relative);
        await Assert.That(() => reference.GetDocument(true)).Throws<InvalidOperationException>();
        reference.Source = null!;
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(loaded);
        await Assert.That(reference.GetDocument(true)).IsNull();
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(loaded);
    }

    /// <summary>A loaded document joins the reference owner's logical tree.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadedDocumentUsesSequenceAsLogicalParent()
    {
        using var fixture = CreateFixture();
        var reference = CreateReference(fixture.PartPackUri, DocumentName);
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        sequence.References.Add(reference);
        sequence.EndInit();
        var document = reference.GetDocument(false);
        await Assert.That(LogicalTreeHelper.GetParent(reference)).IsSameReferenceAs(sequence);
        await Assert.That(LogicalTreeHelper.GetParent(document)).IsSameReferenceAs(sequence);
    }

    /// <summary>References cannot load documents from another package.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsSourceOutsideTheParentPackage()
    {
        using var fixture = CreateFixture();
        var reference = CreateReference(fixture.PartPackUri, "https://outside.test/document.fdoc");
        await Assert.That(() => reference.GetDocument(false)).Throws<FileFormatException>();
    }

    /// <summary>Missing package parts fail instead of yielding an empty document.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingDocumentPartThrows()
    {
        using var fixture = CreateFixture();
        var reference = CreateReference(fixture.PartPackUri, "missing.fdoc");
        await Assert.That(() => reference.GetDocument(false)).Throws<InvalidOperationException>();
    }

    /// <summary>A fixed-page object in a fixed-document part is not a document.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WrongDocumentRootTypeFails()
    {
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        fixture.AddDocument(DocumentName, FirstPage);
        var reference = CreateReference(fixture.PartPackUri, DocumentName);
        await Assert.That(() => reference.GetDocument(false)).Throws<NullReferenceException>();
    }

    /// <summary>Repeated references to a page in one fixed document are rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicatePageReferencesAreRejected()
    {
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        fixture.AddDocument(DocumentName, $"<FixedDocument xmlns='{FixedNamespace}'><PageContent Source='page.fpage'/><PageContent Source='page.fpage'/></FixedDocument>");
        var reference = CreateReference(fixture.PartPackUri, DocumentName);
        await Assert.That(() => reference.GetDocument(false)).Throws<XamlParseException>();
    }

    /// <summary>Constructs an XPS package with two pages and two fixed documents.</summary>
    /// <returns>The package fixture.</returns>
    private static XpsFixedPageMaterializerTests.Fixture CreateFixture()
    {
        var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        fixture.AddPage("next.fpage", SecondPage);
        fixture.AddDocument(DocumentName, DocumentMarkup);
        fixture.AddDocument(NextDocumentName, NextMarkup);
        return fixture;
    }

    /// <summary>Creates a reference whose base URI belongs to the fixture package.</summary>
    /// <param name="baseUri">The containing part URI.</param>
    /// <param name="source">The document source.</param>
    /// <returns>The reference.</returns>
    private static DocumentReference CreateReference(Uri baseUri, string source)
    {
        var reference = new DocumentReference { Source = new(source, UriKind.RelativeOrAbsolute) };
        ((IUriContext)reference).BaseUri = baseUri;
        return reference;
    }

    /// <summary>Tests whether a page content currently exposes a logical child.</summary>
    /// <param name="content">The page content.</param>
    /// <returns>Whether a child is available.</returns>
    private static bool HasLogicalChild(PageContent content)
    {
        var enumerator = LogicalTreeHelper.GetChildren(content).GetEnumerator();
        return enumerator.MoveNext();
    }
}
