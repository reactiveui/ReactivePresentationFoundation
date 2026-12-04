// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Printing;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Xps;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;

namespace RPF.Printing.Tests;

/// <summary>Tests the serialization manager that writes documents, pages and visuals as XPS parts.</summary>
public sealed class XpsSerializationManagerTests
{
    /// <summary>The width of the test pages.</summary>
    private const double PageWidth = 400;

    /// <summary>The height of the test pages.</summary>
    private const double PageHeight = 300;

    /// <summary>The width of a page whose size is not known.</summary>
    private const double LetterWidth = 816;

    /// <summary>The height of a page whose size is not known.</summary>
    private const double LetterHeight = 1056;

    /// <summary>The rounding a media size goes through when a print ticket stores it in microns.</summary>
    private const double MediaTolerance = 0.01;

    /// <summary>The number of pages of the second test document and of the batch.</summary>
    private const int TwoPages = 2;

    /// <summary>The number of pages of the test paginator.</summary>
    private const int ThreePages = 3;

    /// <summary>The copy count of the print ticket the handler supplies for a sequence.</summary>
    private const int SequenceCopies = 2;

    /// <summary>The copy count of the print ticket set on a document.</summary>
    private const int DocumentCopies = 5;

    /// <summary>The copy count of the print ticket the handler supplies for a page.</summary>
    private const int PageCopies = 4;

    /// <summary>The size of the square the test visuals draw.</summary>
    private const double SquareSize = 50;

    /// <summary>The attribute that holds the width of a page.</summary>
    private const string WidthAttribute = "Width";

    /// <summary>The attribute that holds the height of a page.</summary>
    private const string HeightAttribute = "Height";

    /// <summary>The progress a sequence of two documents with one and two pages reports.</summary>
    private static readonly XpsWritingProgressChangeLevel[] SequenceProgress =
    [
        XpsWritingProgressChangeLevel.FixedPageWritingProgress,
        XpsWritingProgressChangeLevel.FixedDocumentWritingProgress,
        XpsWritingProgressChangeLevel.FixedPageWritingProgress,
        XpsWritingProgressChangeLevel.FixedPageWritingProgress,
        XpsWritingProgressChangeLevel.FixedDocumentWritingProgress,
        XpsWritingProgressChangeLevel.FixedDocumentSequenceWritingProgress,
    ];

    /// <summary>The page counts of the documents of the test sequence.</summary>
    private static readonly int[] OneAndTwoPages = [1, TwoPages];

    /// <summary>The page counts of a package with one single-page document.</summary>
    private static readonly int[] OnePage = [1];

    /// <summary>The page counts of a package with one two-page document.</summary>
    private static readonly int[] TwoPagesInOneDocument = [TwoPages];

    /// <summary>The page counts of a package with one three-page document.</summary>
    private static readonly int[] ThreePagesInOneDocument = [ThreePages];

    /// <summary>The levels a print ticket is requested for when a document is saved.</summary>
    private static readonly PrintTicketLevel[] TicketLevels =
        [PrintTicketLevel.FixedDocumentSequencePrintTicket, PrintTicketLevel.FixedDocumentPrintTicket, PrintTicketLevel.FixedPagePrintTicket];

    /// <summary>The parts an interleaving policy reports complete for one document with two pages.</summary>
    private static readonly (PackagingAction Action, int Count)[] InterleavedCompletions =
    [
        (PackagingAction.FixedPageCompleted, TwoPages),
        (PackagingAction.FixedDocumentCompleted, 1),
        (PackagingAction.DocumentSequenceCompleted, 1),
    ];

    /// <summary>Verifies a sequence is written with its documents and pages, and reports each part it completes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SequenceIsWrittenWithItsDocumentsAndPages()
    {
        var sequence = new FixedDocumentSequence();
        AddDocument(sequence, 1);
        AddDocument(sequence, TwoPages);
        var progress = new List<XpsWritingProgressChangeLevel>();
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, sequence, manager => manager.XpsSerializationProgressChanged += (_, e) => progress.Add(e.WritingLevel));

        var pages = XpsSavedPackage.ReadPageCounts(stream);
        var page = XpsSavedPackage.ReadPage(stream, 1, 1);

        await Assert.That(progress).IsEquivalentTo(SequenceProgress);
        await Assert.That(pages).IsEquivalentTo(OneAndTwoPages);
        await Assert.That(page.Name).IsEqualTo(XpsSavedPackage.Xps + "FixedPage");
        await Assert.That((double)page.Attribute(WidthAttribute)!).IsEqualTo(PageWidth);
        await Assert.That((double)page.Attribute(HeightAttribute)!).IsEqualTo(PageHeight);
        await Assert.That(XpsSavedPackage.CountElements(page, nameof(System.Windows.Shapes.Path))).IsEqualTo(1);
    }

    /// <summary>Verifies a document and a page are wrapped in the parts they need, and a page keeps its name and boxes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DocumentAndPageAreWrappedInTheirParents()
    {
        var document = new FixedDocument();
        _ = document.Pages.Add(new() { Child = CreatePage() });
        var single = CreatePage();
        single.Name = "Cover";
        single.ContentBox = new(1, TwoPages, ThreePages, PageCopies);
        await using var documentStream = new MemoryStream();
        await using var pageStream = new MemoryStream();
        XpsSavedPackage.Save(documentStream, document);
        XpsSavedPackage.Save(pageStream, single);

        var page = XpsSavedPackage.ReadPage(pageStream, 0, 0);

        await Assert.That(XpsSavedPackage.ReadPageCounts(documentStream)).IsEquivalentTo(OnePage);
        await Assert.That(XpsSavedPackage.ReadPageCounts(pageStream)).IsEquivalentTo(OnePage);
        await Assert.That((string?)page.Attribute("Name")).IsEqualTo("Cover");
        await Assert.That((string?)page.Attribute("ContentBox")).IsEqualTo("1,2,3,4");
        await Assert.That(page.Attribute("BleedBox")).IsNull();
    }

    /// <summary>Verifies a saved package loads back into pages whose content is paths.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SavedPackageLoadsBackAsDocumentObjects()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{Guid.NewGuid():N}.xps");
        try
        {
            var document = new FixedDocument();
            _ = document.Pages.Add(new() { Child = CreatePage() });
            using (var written = new XpsDocument(path, FileAccess.ReadWrite))
            {
                new XpsSerializationManager(new XpsPackagingPolicy(written), false).SaveAsXaml(document);
            }

            using var read = new XpsDocument(path, FileAccess.Read);
            var page = read.GetFixedDocumentSequence().References[0].GetDocument(false)!.Pages[0].GetPageRoot(false);

            await Assert.That(page.Width).IsEqualTo(PageWidth);
            await Assert.That(page.Children.Count).IsEqualTo(1);
            await Assert.That(page.Children[0]).IsTypeOf<System.Windows.Shapes.Path>();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Verifies a visual becomes a page of its own, sized by the media of the print ticket when the visual has no size.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task VisualBecomesAPageSizedByThePrintTicket()
    {
        await using var plain = new MemoryStream();
        await using var ticketed = new MemoryStream();
        XpsSavedPackage.Save(plain, CreateVisual());
        XpsSavedPackage.Save(ticketed, CreateVisual(), static manager => manager.XpsSerializationPrintTicketRequired += static (_, e) =>
        {
            if (e.PrintTicketLevel != PrintTicketLevel.FixedPagePrintTicket)
            {
                return;
            }

            e.PrintTicket = new() { PageMediaSize = new(PageWidth, PageHeight), PageOrientation = PageOrientation.Landscape };
        });

        var letter = XpsSavedPackage.ReadPage(plain, 0, 0);
        var landscape = XpsSavedPackage.ReadPage(ticketed, 0, 0);

        await Assert.That((double)letter.Attribute(WidthAttribute)!).IsEqualTo(LetterWidth);
        await Assert.That((double)letter.Attribute(HeightAttribute)!).IsEqualTo(LetterHeight);
        await Assert.That((double)landscape.Attribute(WidthAttribute)!).IsEqualTo(PageHeight).Within(MediaTolerance);
        await Assert.That((double)landscape.Attribute(HeightAttribute)!).IsEqualTo(PageWidth).Within(MediaTolerance);
        await Assert.That(XpsSavedPackage.CountElements(letter, nameof(System.Windows.Shapes.Path))).IsEqualTo(1);
    }

    /// <summary>Verifies batch mode writes every visual as a page of one document, which a commit completes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BatchModeWritesOnePagePerVisual()
    {
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var manager = new XpsSerializationManager(new XpsPackagingPolicy(document), true);
            manager.Commit();
            manager.SaveAsXaml(CreateVisual());
            manager.SaveAsXaml(CreateVisual());

            await Assert.That(manager.IsBatchMode).IsTrue();
            await Assert.That(() => manager.SaveAsXaml(CreatePage())).Throws<XpsSerializationException>();
            await Assert.That(() => manager.SaveAsXaml(new FixedDocument())).Throws<XpsSerializationException>();
            manager.Commit();
            manager.Commit();
        }

        await Assert.That(XpsSavedPackage.ReadPageCounts(stream)).IsEquivalentTo(TwoPagesInOneDocument);
    }

    /// <summary>Verifies the pages of a paginator become one document, each page with its own size.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PaginatorPagesBecomeOneDocument()
    {
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, new SquarePaginator(ThreePages));

        var last = XpsSavedPackage.ReadPage(stream, 0, ThreePages - 1);

        await Assert.That(XpsSavedPackage.ReadPageCounts(stream)).IsEquivalentTo(ThreePagesInOneDocument);
        await Assert.That((double)last.Attribute(WidthAttribute)!).IsEqualTo(PageWidth);
        await Assert.That(XpsSavedPackage.CountElements(last, nameof(System.Windows.Shapes.Path))).IsEqualTo(1);
    }

    /// <summary>Verifies print tickets come from the event and from the document objects, and the object's own ticket wins.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PrintTicketsComeFromTheEventAndTheObjects()
    {
        var document = new FixedDocument { PrintTicket = new PrintTicket { CopyCount = DocumentCopies } };
        _ = document.Pages.Add(new() { Child = CreatePage() });
        var levels = new List<PrintTicketLevel>();
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, document, manager => manager.XpsSerializationPrintTicketRequired += (_, e) =>
        {
            levels.Add(e.PrintTicketLevel);
            e.PrintTicket = new() { CopyCount = e.PrintTicketLevel == PrintTicketLevel.FixedPagePrintTicket ? PageCopies : SequenceCopies };
        });

        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var read = new XpsDocument(package);
        var sequence = read.FixedDocumentSequenceReader;

        await Assert.That(levels).IsEquivalentTo(TicketLevels);
        await Assert.That(sequence.PrintTicket.CopyCount).IsEqualTo(SequenceCopies);
        await Assert.That(sequence.FixedDocuments[0].PrintTicket.CopyCount).IsEqualTo(DocumentCopies);
        await Assert.That(sequence.FixedDocuments[0].FixedPages[0].PrintTicket.CopyCount).IsEqualTo(PageCopies);
    }

    /// <summary>Verifies objects that cannot be serialized and documents without pages are refused.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UnsupportedObjectsAndEmptyDocumentsAreRefused()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        using var document = new XpsDocument(package);
        var manager = new XpsSerializationManager(new XpsPackagingPolicy(document), false);

        await Assert.That(static () => new XpsSerializationManager((BasePackagingPolicy)null!, false)).Throws<ArgumentNullException>();
        await Assert.That(manager.IsBatchMode).IsFalse();
        await Assert.That(() => manager.SaveAsXaml(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => manager.SaveAsXaml("text")).Throws<XpsSerializationException>();
        await Assert.That(() => manager.SaveAsXaml(new FixedDocument())).Throws<XpsSerializationException>();
    }

    /// <summary>Verifies the font subsetting count must be one for the whole sequence and at least one otherwise.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FontSubsettingPoliciesAreValidated()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        using var document = new XpsDocument(package);
        var manager = new XpsSerializationManager(new XpsPackagingPolicy(document), false);

        await Assert.That(() => manager.SetFontSubsettingCountPolicy(TwoPages)).Throws<ArgumentOutOfRangeException>();
        manager.SetFontSubsettingPolicy(FontSubsetterCommitPolicies.CommitPerPage);
        manager.SetFontSubsettingCountPolicy(TwoPages);
        await Assert.That(() => manager.SetFontSubsettingCountPolicy(0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => manager.SetFontSubsettingPolicy(FontSubsetterCommitPolicies.CommitEntireSequence)).Throws<ArgumentOutOfRangeException>();
        manager.SetFontSubsettingCountPolicy(1);
        manager.SetFontSubsettingPolicy(FontSubsetterCommitPolicies.CommitEntireSequence);
    }

    /// <summary>Verifies an interleaving packaging policy writes the held parts when the manager reports the font subsets complete.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InterleavedPartsAreWrittenWhenTheSequenceEnds()
    {
        var sequence = new FixedDocumentSequence();
        AddDocument(sequence, TwoPages);
        var completed = new List<(PackagingAction Action, int Count)>();
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var policy = new XpsPackagingPolicy(document, PackageInterleavingOrder.ResourceFirst);
            policy.PackagingProgressEvent += (_, e) =>
            {
                if (e.Action is not (PackagingAction.FixedPageCompleted or PackagingAction.FixedDocumentCompleted or PackagingAction.DocumentSequenceCompleted))
                {
                    return;
                }

                completed.Add((e.Action, e.NumberCompleted));
            };
            new XpsSerializationManager(policy, false).SaveAsXaml(sequence);
        }

        await Assert.That(completed).IsEquivalentTo(InterleavedCompletions);
        await Assert.That(XpsSavedPackage.ReadPageCounts(stream)).IsEquivalentTo(TwoPagesInOneDocument);
    }

    /// <summary>Adds a document with a number of pages to a sequence.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <param name="pageCount">The number of pages.</param>
    private static void AddDocument(FixedDocumentSequence sequence, int pageCount)
    {
        var document = new FixedDocument();
        for (var index = 0; index < pageCount; index++)
        {
            _ = document.Pages.Add(new() { Child = CreatePage() });
        }

        var reference = new DocumentReference();
        reference.SetDocument(document);
        sequence.References.Add(reference);
    }

    /// <summary>Creates a page that holds one square.</summary>
    /// <returns>The page.</returns>
    private static FixedPage CreatePage()
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        _ = page.Children.Add(new Rectangle { Width = SquareSize, Height = SquareSize, Fill = Brushes.Red });
        return page;
    }

    /// <summary>Creates a visual that draws one square.</summary>
    /// <returns>The visual.</returns>
    private static DrawingVisual CreateVisual()
    {
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Blue, null, new(0, 0, SquareSize, SquareSize));
        return visual;
    }

    /// <summary>A paginator with a fixed number of pages that each draw one square.</summary>
    /// <param name="pageCount">The number of pages.</param>
    private sealed class SquarePaginator(int pageCount) : DocumentPaginator
    {
        /// <inheritdoc/>
        public override bool IsPageCountValid => true;

        /// <inheritdoc/>
        public override int PageCount => pageCount;

        /// <inheritdoc/>
        public override Size PageSize { get; set; } = new(PageWidth, PageHeight);

        /// <inheritdoc/>
        public override IDocumentPaginatorSource Source => null!;

        /// <inheritdoc/>
        public override DocumentPage GetPage(int pageNumber) => new(CreateVisual(), PageSize, new(PageSize), new(PageSize));
    }
}
