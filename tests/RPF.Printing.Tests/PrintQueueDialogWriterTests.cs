// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Xps;
using System.Windows.Xps.Packaging;

namespace RPF.Printing.Tests;

/// <summary>Tests the overloads of <see cref="PrintQueue.CreateXpsDocumentWriter(PrintQueue)"/> that first show a print dialog.</summary>
[NotInParallel(nameof(LocalPrintServerTests))]
public sealed class PrintQueueDialogWriterTests
{
    /// <summary>The name of the first printer.</summary>
    private const string Office = "Office";

    /// <summary>The name of the second printer.</summary>
    private const string Lab = "Lab";

    /// <summary>A job description.</summary>
    private const string Description = "Quarterly report";

    /// <summary>A number of copies.</summary>
    private const int Copies = 3;

    /// <summary>The first page of a range.</summary>
    private const int FromPage = 2;

    /// <summary>The last page of a range.</summary>
    private const int ToPage = 5;

    /// <summary>The size of the square the test visual draws.</summary>
    private const double Square = 100;

    /// <summary>The width of A4 media in device-independent units, the default media of the test printers.</summary>
    private const double A4Width = 210_000 / 25_400.0 * 96;

    /// <summary>The height of A4 media in device-independent units.</summary>
    private const double A4Height = 297_000 / 25_400.0 * 96;

    /// <summary>The largest difference between two sizes that count as equal.</summary>
    private const double Tolerance = 0.01;

    /// <summary>Verifies the writer prints a job with the description to the printer the user chose, with the print ticket of the user for the sequence.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WriterPrintsToTheChosenPrinter()
    {
        var observed = Run();

        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.JobNames).IsEquivalentTo([Description]);
        await Assert.That(observed.SequenceCopies).IsEqualTo(Copies);
        await Assert.That(observed.TicketRequestsAnswered).IsEqualTo(1);
        await Assert.That(observed.JobsOnTheOtherPrinter).IsEqualTo(0);
        await Assert.That(observed.Media.Width).IsEqualTo(A4Width).Within(Tolerance);
        await Assert.That(observed.Media.Height).IsEqualTo(A4Height).Within(Tolerance);
        await Assert.That(observed.ExtentFitsMedia).IsTrue();

        // The print objects belong to one thread, so the print work runs without awaits.
        static (
            Exception? Failure,
            List<string> JobNames,
            int? SequenceCopies,
            int TicketRequestsAnswered,
            int JobsOnTheOtherPrinter,
            Size Media,
            bool ExtentFitsMedia) Run()
        {
            var (failure, result) = PrintDialogDriver.Show(
                [Office, Lab],
                static window =>
                {
                    PrintDialogDriver.Find<ComboBox>(window, PrintDialogDriver.PrinterList).SelectedItem = Lab;
                    PrintDialogDriver.Find<TextBox>(window, PrintDialogDriver.CopyCount).Text = "3";
                    PrintDialogDriver.Click(window, PrintDialogDriver.PrintButton);
                },
                static spooler =>
                {
                    PrintDocumentImageableArea? area = null;
                    var writer = PrintQueue.CreateXpsDocumentWriter(Description, ref area);
                    var answered = 0;
                    writer.WritingPrintTicketRequired += (_, e) => answered += e.CurrentPrintTicket is null ? 0 : 1;
                    writer.Write(CreateVisual());
                    var jobs = spooler.FindQueue(Lab).Jobs;
                    using var server = PrintSystemProbe.OpenServer(spooler);
                    using var queue = server.GetPrintQueue(Lab);
                    using var listed = queue.GetPrintJobInfoCollection();
                    List<string> names = [];
                    foreach (var job in listed)
                    {
                        names.Add(job.JobName);
                    }

                    var fits = area!.OriginWidth >= 0 && area.OriginHeight >= 0 && area.ExtentWidth > 0 && area.ExtentHeight > 0
                        && area.OriginWidth + area.ExtentWidth <= area.MediaSizeWidth + Tolerance
                        && area.OriginHeight + area.ExtentHeight <= area.MediaSizeHeight + Tolerance;
                    using var stream = new MemoryStream(jobs.GetDocument(1));
                    Size media = new(area.MediaSizeWidth, area.MediaSizeHeight);
                    return (Names: names, Copies: ReadSequenceCopies(stream), Answered: answered, Others: spooler.FindQueue(Office).Jobs.Count, Media: media, Fits: fits);
                });
            return (failure, result.Names, result.Copies, result.Answered, result.Others, result.Media, result.Fits);
        }
    }

    /// <summary>Verifies the overloads hand back the page size and the page choices of the user.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OverloadsReturnTheChoices()
    {
        var observed = Run();

        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.HasWriters).IsEquivalentTo([true, true, true]);
        await Assert.That(observed.Width).IsEqualTo(A4Width).Within(Tolerance);
        await Assert.That(observed.Height).IsEqualTo(A4Height).Within(Tolerance);
        await Assert.That(observed.Selection).IsEqualTo(PageRangeSelection.UserPages);
        await Assert.That(observed.Range).IsEqualTo(new(FromPage, ToPage));
        await Assert.That(observed.AreaWidth).IsEqualTo(A4Width).Within(Tolerance);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (
            Exception? Failure,
            List<bool> HasWriters,
            double Width,
            double Height,
            PageRangeSelection Selection,
            PageRange Range,
            double AreaWidth) Run()
        {
            var (failure, result) = PrintDialogDriver.Show(
                [Office],
                static window =>
                {
                    var range = PrintDialogDriver.Find<TextBox>(window, PrintDialogDriver.PageRangeText);
                    if (range.IsEnabled)
                    {
                        range.Text = "2-5";
                    }

                    PrintDialogDriver.Click(window, PrintDialogDriver.PrintButton);
                },
                static _ =>
                {
                    var (width, height) = (0.0, 0.0);
                    PrintDocumentImageableArea? plain = null;
                    PrintDocumentImageableArea? ranged = null;
                    var selection = PageRangeSelection.AllPages;
                    var range = default(PageRange);
                    List<bool> writers =
                    [
                        PrintQueue.CreateXpsDocumentWriter(ref width, ref height) is not null,
                        PrintQueue.CreateXpsDocumentWriter(ref plain) is not null,
                        PrintQueue.CreateXpsDocumentWriter(ref ranged, ref selection, ref range) is not null,
                    ];
                    return (Writers: writers, Width: width, Height: height, Selection: selection, Range: range, AreaWidth: Math.Min(plain!.MediaSizeWidth, ranged!.MediaSizeWidth));
                });
            return (failure, result.Writers, result.Width, result.Height, result.Selection, result.Range, result.AreaWidth);
        }
    }

    /// <summary>Verifies a canceled dialog gives no writer and leaves what the caller passed as it was.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CanceledDialogGivesNoWriter()
    {
        var observed = Run();

        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.IsUnchanged).IsTrue();

        // The print objects belong to one thread, so the print work runs without awaits.
        static (Exception? Failure, bool IsUnchanged) Run() =>
            PrintDialogDriver.Show(
                [Office],
                static window => PrintDialogDriver.Click(window, PrintDialogDriver.CancelButton),
                static _ =>
                {
                    var (width, height) = (1.0, 1.0);
                    PrintDocumentImageableArea? area = null;
                    var selection = PageRangeSelection.CurrentPage;
                    var range = new PageRange(FromPage);
                    var none = PrintQueue.CreateXpsDocumentWriter(ref width, ref height) is null
                        && PrintQueue.CreateXpsDocumentWriter(Description, ref area, ref selection, ref range) is null;
                    var isSizeKept = Math.Abs(width - 1) < Tolerance && Math.Abs(height - 1) < Tolerance;
                    return none && isSizeKept && area is null && selection == PageRangeSelection.CurrentPage && range == new PageRange(FromPage);
                });
    }

    /// <summary>Reads the copy count of the print ticket of the sequence of a package.</summary>
    /// <param name="stream">The package data.</param>
    /// <returns>The copy count; null when the sequence has no print ticket or the ticket has no copy count.</returns>
    private static int? ReadSequenceCopies(MemoryStream stream)
    {
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var document = new XpsDocument(package);
        return document.FixedDocumentSequenceReader.PrintTicket?.CopyCount;
    }

    /// <summary>Creates a visual that draws a square.</summary>
    /// <returns>The visual.</returns>
    private static DrawingVisual CreateVisual()
    {
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Blue, null, new(0, 0, Square, Square));
        return visual;
    }
}
