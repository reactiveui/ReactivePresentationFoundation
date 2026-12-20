// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;
using System.Windows.Documents;
using System.Windows.Media;
using Fixed = RPF.Presentation.Tests.AnnotationFixedTestHost;
using Host = RPF.Presentation.Tests.AnnotationTestHost;

namespace RPF.Presentation.Tests;

/// <summary>Checks that <see cref="AnnotationDocumentPaginator"/> shows the highlights and the sticky notes of a store on the pages of flow and fixed documents.</summary>
[NotInParallel]
public sealed class AnnotationPaginatorTests
{
    /// <summary>The page count that WPF reports for the pages from a page to the end.</summary>
    private const int FollowingPages = int.MaxValue / 2;

    /// <summary>The width of the pages of the flow document.</summary>
    private const double FlowPageWidth = 300;

    /// <summary>The height of the pages of the flow document.</summary>
    private const double FlowPageHeight = 200;

    /// <summary>The width of a column that gives the pages of the flow document three columns.</summary>
    private const double ColumnWidth = 100;

    /// <summary>The number of one line paragraphs that puts the last two of them in the second column of the first page.</summary>
    private const int ColumnParagraphs = 26;

    /// <summary>The name of the type of a text sticky note annotation.</summary>
    private const string StickyNoteTypeName = "TextStickyNote";

    /// <summary>The colour of highlights without a colour of their own.</summary>
    private static readonly Color DefaultHighlight = Color.FromArgb(0x33, 0xFF, 0xFF, 0);

    /// <summary>The size of the pages of the flow document.</summary>
    private static readonly Size FlowPageSize = new(FlowPageWidth, FlowPageHeight);

    /// <summary>A smaller page size, which the flow document of the tests still fills on one page.</summary>
    private static readonly Size SmallPageSize = new(FlowPageWidth / 2, FlowPageHeight / 2);

#if !NATIVE_WPF
    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics and an in-memory clipboard.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
        _ = InMemoryClipboardBackend.Install();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>A page of a fixed document shows the highlights of its page, and a page that has none shows none.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AFixedPageShowsTheHighlightsOfItsPage()
    {
        var store = Host.CreateStore();
        store.AddAnnotation(Fixed.CreateAnnotation(0, Fixed.FirstWord));
        var paginator = CreateFixed(store);

        var first = paginator.GetPage(0);
        var second = paginator.GetPage(1);

        await Assert.That(first.Visual).IsTypeOf<AdornerDecorator>();
        await Assert.That(Fixed.Highlighted(LayerOf(first), DefaultHighlight).Count).IsEqualTo(1);
        await Assert.That(Fixed.Highlighted(LayerOf(second), DefaultHighlight).Count).IsEqualTo(0);
    }

    /// <summary>A page of a flow document shows a highlight behind the characters of its text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AFlowPageShowsTheHighlightsOfItsText()
    {
        var store = Host.CreateStore();
        store.AddAnnotation(Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(0, Host.Alpha.Length)));
        var paginator = CreateFlow(store);

        var page = paginator.GetPage(0);

        await Assert.That(page.Visual).IsTypeOf<AdornerDecorator>();
        await Assert.That(Fixed.Highlighted(page.Visual, DefaultHighlight).Count).IsEqualTo(Host.Alpha.Length);
    }

    /// <summary>A page with columns shows a highlight and a sticky note of text of its second column once.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AFlowPageWithColumnsShowsTheAnnotationsOfItsSecondColumnOnce()
    {
        var document = Host.CreateDocument();
        document.ColumnWidth = ColumnWidth;
        document.ColumnGap = 0;
        document.PagePadding = new(0);
        for (var i = 0; i < ColumnParagraphs; i++)
        {
            document.Blocks.Add(new Paragraph(new Run(Host.Alpha)) { Margin = new(0) });
        }

        var last = (Paragraph)document.Blocks.LastBlock;
        var store = Host.CreateStore();
        store.AddAnnotation(Host.CreateHighlight(Host.FlowDocumentId, SegmentOf(document, last)));
        Annotation note = new(new System.Xml.XmlQualifiedName(StickyNoteTypeName, Host.BaseNamespace));
        AnnotationResource anchor = new();
        anchor.ContentLocators.Add(Host.CreateLocator(Host.FlowDocumentId, SegmentOf(document, (Paragraph)last.PreviousBlock)));
        note.Anchors.Add(anchor);
        store.AddAnnotation(note);
        var original = ((IDocumentPaginatorSource)document).DocumentPaginator;
        original.PageSize = FlowPageSize;

        var page = new AnnotationDocumentPaginator(original, store).GetPage(0);

        await Assert.That(original.PageCount).IsEqualTo(1);
        await Assert.That(Fixed.Highlighted(page.Visual, DefaultHighlight).Count).IsEqualTo(Host.Alpha.Length);
        await Assert.That(Fixed.FindAll<StickyNoteControl>(page.Visual).Count).IsEqualTo(1);
    }

#endif

    /// <summary>A sticky note on a page is hosted over the page, on a fixed and on a flow document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AStickyNoteIsShownOnThePage()
    {
        var fixedStore = Host.CreateStore();
        var flowStore = Host.CreateStore();
        fixedStore.AddAnnotation(Fixed.CreateAnnotation(0, Fixed.FirstWord, StickyNoteTypeName));
        Annotation flowNote = new(new System.Xml.XmlQualifiedName(StickyNoteTypeName, Host.BaseNamespace));
        AnnotationResource flowAnchor = new();
        flowAnchor.ContentLocators.Add(Host.CreateLocator(Host.FlowDocumentId, Host.Segment(0, Host.Alpha.Length)));
        flowNote.Anchors.Add(flowAnchor);
        flowStore.AddAnnotation(flowNote);

        var fixedPage = CreateFixed(fixedStore).GetPage(0);
        var flowPage = CreateFlow(flowStore).GetPage(0);

        await Assert.That(Fixed.FindAll<StickyNoteControl>(fixedPage.Visual).Count).IsEqualTo(1);
        await Assert.That(Fixed.FindAll<StickyNoteControl>(flowPage.Visual).Count).IsEqualTo(1);
    }

    /// <summary>
    /// A page of a flow document does not show an annotation whose anchor is a locator group: WPF resolves the locators of a page from its page view, which a
    /// group does not start with, so the group stays unresolved.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AFlowPageDoesNotShowTheAnchorOfALocatorGroup()
    {
        var store = Host.CreateStore();
        Annotation note = new(new System.Xml.XmlQualifiedName(StickyNoteTypeName, Host.BaseNamespace));
        AnnotationResource anchor = new();
        ContentLocatorGroup group = new();
        group.Locators.Add(Host.CreateLocator(Host.FlowDocumentId, Host.Segment(0, Host.Alpha.Length)));
        group.Locators.Add(Host.CreateLocator(Host.FlowDocumentId, Host.Segment(Host.AlphaSpace.Length, Host.AlphaSpace.Length + Host.Beta.Length)));
        anchor.ContentLocators.Add(group);
        note.Anchors.Add(anchor);
        store.AddAnnotation(note);

        var page = CreateFlow(store).GetPage(0);

        await Assert.That(Fixed.FindAll<StickyNoteControl>(page.Visual).Count).IsEqualTo(0);
    }

    /// <summary>
    /// The page count, the size, the source and the change of the pages of the original paginator are forwarded: as in WPF 11, a flow document paginator reports
    /// no change of pages before it has formatted a page, and one change, at once, when the page size changes after it has.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheStateAndTheEventsOfTheOriginalPaginatorAreForwarded()
    {
        var original = ((IDocumentPaginatorSource)Host.CreateDocument()).DocumentPaginator;
        AnnotationDocumentPaginator paginator = new(original, Host.CreateStore());
        var pagesChanged = 0;
        PagesChangedEventArgs? lastChange = null;
        paginator.PagesChanged += (_, e) =>
        {
            pagesChanged++;
            lastChange = e;
        };

        paginator.PageSize = FlowPageSize;

        await Assert.That(paginator.IsPageCountValid).IsFalse();

        paginator.ComputePageCount();
        Host.RunDispatcher();

        await Assert.That(paginator.PageCount).IsEqualTo(original.PageCount);
        await Assert.That(paginator.IsPageCountValid).IsTrue();
        await Assert.That(paginator.Source).IsSameReferenceAs(original.Source);
        await Assert.That(paginator.PageSize).IsEqualTo(FlowPageSize);
        await Assert.That(pagesChanged).IsEqualTo(0);

        _ = paginator.GetPage(0);
        paginator.PageSize = SmallPageSize;

        await Assert.That(pagesChanged).IsEqualTo(1);
        await Assert.That(lastChange!.Start).IsEqualTo(0);
        await Assert.That(lastChange.Count).IsEqualTo(FollowingPages);
        await Assert.That(paginator.IsPageCountValid).IsFalse();

        paginator.ComputePageCount();
        Host.RunDispatcher();

        await Assert.That(pagesChanged).IsEqualTo(1);
        await Assert.That(paginator.PageCount).IsEqualTo(1);
    }

    /// <summary>Gets the adorner layer of a composed page of a fixed document, which holds its highlights and notes and not the text of the page.</summary>
    /// <param name="page">The page.</param>
    /// <returns>The adorner layer.</returns>
    private static AdornerLayer LayerOf(DocumentPage page) => AdornerLayer.GetAdornerLayer(Fixed.FindAll<FixedPage>(page.Visual)[0])!;

    /// <summary>Creates a paginator of the fixed document of the tests, which has two pages.</summary>
    /// <param name="store">The store.</param>
    /// <returns>The paginator.</returns>
    private static AnnotationDocumentPaginator CreateFixed(AnnotationStore store) => new(Fixed.CreateDocument(Fixed.TwoPages).DocumentPaginator, store);

    /// <summary>Gets the value of the segment item that covers the first word of a paragraph that starts with the first word of the tests.</summary>
    /// <param name="document">The document.</param>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>The offsets of the start and of the end of the word.</returns>
    private static string SegmentOf(FlowDocument document, Paragraph paragraph)
    {
        var offset = document.ContentStart.DocumentStart.GetOffsetToPosition(((Run)paragraph.Inlines.FirstInline).ContentStart);
        return $"{offset},{offset + Host.Alpha.Length}";
    }

    /// <summary>Creates a paginator of the flow document of the tests.</summary>
    /// <param name="store">The store.</param>
    /// <returns>The paginator.</returns>
    private static AnnotationDocumentPaginator CreateFlow(AnnotationStore store)
    {
        var original = ((IDocumentPaginatorSource)Host.CreateDocument()).DocumentPaginator;
        original.PageSize = FlowPageSize;
        return new(original, store);
    }
}
