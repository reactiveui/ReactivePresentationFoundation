// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace RPF.Printing.Tests;

/// <summary>Tests that the document viewers print their document through the print dialog and the print queue the user chose.</summary>
[NotInParallel(nameof(LocalPrintServerTests))]
public sealed class DocumentViewerPrintingTests
{
    /// <summary>The name of the printer of the test print system.</summary>
    private const string Office = "Office";

    /// <summary>The size of the test pages.</summary>
    private const double Size = 100;

    /// <summary>The number of pages of the fixed test document.</summary>
    private const int TwoPages = 2;

    /// <summary>The page width of the flow document.</summary>
    private const double FlowWidth = 400;

    /// <summary>The page height of the flow document.</summary>
    private const double FlowHeight = 300;

    /// <summary>The page padding of the flow document.</summary>
    private const double Padding = 12;

    /// <summary>The font size of the flow document.</summary>
    private const double FontSize = 20;

    /// <summary>The largest number of dispatcher rounds a test waits for a print job.</summary>
    private const int MaxRounds = 200;

    /// <summary>The page padding the flow document has before printing.</summary>
    private static readonly Thickness ExpectedPadding = new(Padding);

    /// <summary>Verifies Print shows the dialog, writes the document to the chosen queue in the background, and enables the commands as WPF does.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PrintWritesTheDocumentToTheChosenQueue()
    {
        var observed = Run();

        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.Before).IsEquivalentTo([true, false]);
        await Assert.That(observed.During).IsEquivalentTo([false, true]);
        await Assert.That(observed.After).IsEquivalentTo([true, false]);
        await Assert.That(observed.JobCount).IsEqualTo(1);
        await Assert.That(observed.PageCounts).IsEquivalentTo([TwoPages]);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (Exception? Failure, bool[] Before, bool[] During, bool[] After, int JobCount, List<int> PageCounts) Run()
        {
            var (failure, result) = PrintDialogDriver.Show(
                [Office],
                static window => PrintDialogDriver.Click(window, PrintDialogDriver.PrintButton),
                static spooler =>
                {
                    var viewer = new DocumentViewer { Document = CreateFixedDocument() };
                    var before = States(viewer);
                    viewer.Print();
                    var during = States(viewer);
                    PumpUntil(() => ApplicationCommands.Print.CanExecute(null, viewer));
                    var jobs = spooler.FindQueue(Office).Jobs;
                    var pageCounts = new List<int>();
                    if (jobs.Count > 0)
                    {
                        using var stream = new MemoryStream(jobs.GetDocument(1));
                        pageCounts.AddRange(XpsSavedPackage.ReadPageCounts(stream));
                    }

                    return (Before: before, During: during, After: States(viewer), JobCount: jobs.Count, PageCounts: pageCounts);
                });
            return (failure, result.Before, result.During, result.After, result.JobCount, result.PageCounts);
        }
    }

    /// <summary>Verifies a dialog the user cancels prints nothing and leaves the viewer ready to print again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CancelledDialogPrintsNothing()
    {
        var observed = Run();

        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.States).IsEquivalentTo([true, false]);
        await Assert.That(observed.JobCount).IsEqualTo(0);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (Exception? Failure, bool[] States, int JobCount) Run()
        {
            var (failure, result) = PrintDialogDriver.Show(
                [Office],
                static window => PrintDialogDriver.Click(window, PrintDialogDriver.CancelButton),
                static spooler =>
                {
                    var viewer = new DocumentViewer { Document = CreateFixedDocument() };
                    viewer.Print();
                    PumpUntil(static () => false, 1);
                    return (States: States(viewer), JobCount: spooler.FindQueue(Office).Jobs.Count);
                });
            return (failure, result.States, result.JobCount);
        }
    }

    /// <summary>Verifies CancelPrint stops the job in progress and enables Print again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CancelPrintEndsTheJob()
    {
        var observed = Run();

        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.During).IsEquivalentTo([false, true]);
        await Assert.That(observed.After).IsEquivalentTo([true, false]);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (Exception? Failure, bool[] During, bool[] After) Run()
        {
            var (failure, result) = PrintDialogDriver.Show(
                [Office],
                static window => PrintDialogDriver.Click(window, PrintDialogDriver.PrintButton),
                static _ =>
                {
                    var viewer = new DocumentViewer { Document = CreateFixedDocument() };
                    viewer.Print();
                    var during = States(viewer);
                    viewer.CancelPrint();
                    PumpUntil(() => ApplicationCommands.Print.CanExecute(null, viewer));
                    return (During: during, After: States(viewer));
                });
            return (failure, result.During, result.After);
        }
    }

    /// <summary>Verifies a viewer without a document cannot print.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PrintIsDisabledWithoutADocument()
    {
        var viewer = new DocumentViewer();

        await Assert.That(States(viewer)).IsEquivalentTo([false, false]);
    }

    /// <summary>Verifies a flow document scroll viewer prints with the page metrics of the printer and restores its own afterwards.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FlowDocumentScrollViewerPrintsAndRestoresTheDocument()
    {
        var observed = Run();

        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.Before).IsEquivalentTo([true, false]);
        await Assert.That(observed.During).IsEquivalentTo([false, true]);
        await Assert.That(observed.After).IsEquivalentTo([true, false]);
        await Assert.That(observed.JobCount).IsEqualTo(1);
        await Assert.That(observed.PagePadding).IsEqualTo(ExpectedPadding);
        await Assert.That(observed.PageSize).IsEqualTo(observed.SizeBefore);
        await Assert.That(observed.SizeDuring).IsNotEqualTo(observed.SizeBefore);
        await Assert.That(observed.IsSelectionEnabled).IsTrue();

        // The print objects belong to one thread, so the print work runs without awaits.
        static (Exception? Failure, bool[] Before, bool[] During, bool[] After, int JobCount, Thickness PagePadding, Size PageSize, bool IsSelectionEnabled, Size SizeBefore, Size SizeDuring) Run()
        {
            using var fixture = new XpsTextFixture(true);
            var (failure, result) = PrintDialogDriver.Show(
                [Office],
                static window => PrintDialogDriver.Click(window, PrintDialogDriver.PrintButton),
                spooler =>
                {
                    var document = CreateFlowDocument();
                    var viewer = new FlowDocumentScrollViewer { Document = document, IsSelectionEnabled = true };
                    var paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
                    var sizeBefore = paginator.PageSize;
                    var before = States(viewer);
                    viewer.Print();
                    var sizeDuring = paginator.PageSize;
                    var during = States(viewer);
                    PumpUntil(() => ApplicationCommands.Print.CanExecute(null, viewer));
                    return (
                        Before: before,
                        During: during,
                        After: States(viewer),
                        JobCount: spooler.FindQueue(Office).Jobs.Count,
                        document.PagePadding,
                        ((IDocumentPaginatorSource)document).DocumentPaginator.PageSize,
                        viewer.IsSelectionEnabled,
                        SizeBefore: sizeBefore,
                        SizeDuring: sizeDuring);
                });
            return (failure, result.Before, result.During, result.After, result.JobCount, result.PagePadding, result.PageSize, result.IsSelectionEnabled, result.SizeBefore, result.SizeDuring);
        }
    }

    /// <summary>Verifies a flow document page viewer prints the document and restores the page metrics.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FlowDocumentPageViewerPrintsAndRestoresTheDocument()
    {
        var observed = Run();

        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.During).IsEquivalentTo([false, true]);
        await Assert.That(observed.After).IsEquivalentTo([true, false]);
        await Assert.That(observed.JobCount).IsEqualTo(1);
        await Assert.That(observed.PagePadding).IsEqualTo(ExpectedPadding);
        await Assert.That(observed.PageSize).IsEqualTo(observed.SizeBefore);
        await Assert.That(observed.SizeDuring).IsNotEqualTo(observed.SizeBefore);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (Exception? Failure, bool[] During, bool[] After, int JobCount, Thickness PagePadding, Size PageSize, Size SizeBefore, Size SizeDuring) Run()
        {
            using var fixture = new XpsTextFixture(true);
            var (failure, result) = PrintDialogDriver.Show(
                [Office],
                static window => PrintDialogDriver.Click(window, PrintDialogDriver.PrintButton),
                spooler =>
                {
                    var document = CreateFlowDocument();
                    var viewer = new FlowDocumentPageViewer { Document = document };
                    var paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
                    var sizeBefore = paginator.PageSize;
                    viewer.Print();
                    var sizeDuring = paginator.PageSize;
                    var during = States(viewer);
                    PumpUntil(() => ApplicationCommands.Print.CanExecute(null, viewer));
                    return (
                        During: during,
                        After: States(viewer),
                        JobCount: spooler.FindQueue(Office).Jobs.Count,
                        document.PagePadding,
                        ((IDocumentPaginatorSource)document).DocumentPaginator.PageSize,
                        SizeBefore: sizeBefore,
                        SizeDuring: sizeDuring);
                });
            return (failure, result.During, result.After, result.JobCount, result.PagePadding, result.PageSize, result.SizeBefore, result.SizeDuring);
        }
    }

    /// <summary>Verifies a flow document reader prints through its current viewer, and reports the completion through OnPrintCompleted.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FlowDocumentReaderPrintsThroughItsViewer()
    {
        var observed = Run();

        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.Before).IsEquivalentTo([true, false]);
        await Assert.That(observed.JobCount).IsEqualTo(1);
        await Assert.That(observed.After).IsEquivalentTo([true, false]);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (Exception? Failure, bool[] Before, bool[] After, int JobCount) Run()
        {
            using var fixture = new XpsTextFixture(true);
            var (failure, result) = PrintDialogDriver.Show(
                [Office],
                static window => PrintDialogDriver.Click(window, PrintDialogDriver.PrintButton),
                spooler =>
                {
                    var reader = new FlowDocumentReader { Document = CreateFlowDocument(), IsPrintEnabled = true };
                    var before = States(reader);
                    reader.Print();
                    PumpUntil(() => spooler.FindQueue(Office).Jobs.Count > 0);
                    PumpUntil(() => ApplicationCommands.Print.CanExecute(null, reader));
                    return (Before: before, After: States(reader), JobCount: spooler.FindQueue(Office).Jobs.Count);
                });
            return (failure, result.Before, result.After, result.JobCount);
        }
    }

    /// <summary>Verifies a flow document reader whose printing is disabled cannot print.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FlowDocumentReaderHonoursIsPrintEnabled()
    {
        var reader = new FlowDocumentReader { Document = new(), IsPrintEnabled = false };

        await Assert.That(States(reader)).IsEquivalentTo([false, false]);
    }

    /// <summary>Reads whether the Print and the CancelPrint commands can execute on a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>Whether Print can execute, and whether CancelPrint can.</returns>
    private static bool[] States(UIElement viewer) =>
        [ApplicationCommands.Print.CanExecute(null, viewer), ApplicationCommands.CancelPrint.CanExecute(null, viewer)];

    /// <summary>Runs the dispatcher of the calling thread until a condition holds, or a number of rounds passed.</summary>
    /// <param name="condition">The condition.</param>
    /// <param name="maxRounds">The largest number of rounds.</param>
    private static void PumpUntil(Func<bool> condition, int maxRounds = MaxRounds)
    {
        for (var round = 0; round < maxRounds && !condition(); round++)
        {
            var frame = new DispatcherFrame();
            _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new DispatcherOperationCallback(ExitFrame), frame);
            Dispatcher.PushFrame(frame);
        }
    }

    /// <summary>Ends a dispatcher frame.</summary>
    /// <param name="state">The frame.</param>
    /// <returns>Nothing.</returns>
    private static object? ExitFrame(object state)
    {
        ((DispatcherFrame)state).Continue = false;
        return null;
    }

    /// <summary>Creates a fixed document of pages that each hold one square.</summary>
    /// <returns>The document.</returns>
    private static FixedDocument CreateFixedDocument()
    {
        var document = new FixedDocument();
        for (var index = 0; index < TwoPages; index++)
        {
            var page = new FixedPage { Width = Size, Height = Size };
            _ = page.Children.Add(new Rectangle { Width = Size, Height = Size, Fill = Brushes.Red });
            _ = document.Pages.Add(new() { Child = page });
        }

        return document;
    }

    /// <summary>Creates a flow document with one paragraph.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument CreateFlowDocument() =>
        new(new Paragraph(new Run("Hello"))) { PageWidth = FlowWidth, PageHeight = FlowHeight, PagePadding = new(Padding), FontSize = FontSize };
}
