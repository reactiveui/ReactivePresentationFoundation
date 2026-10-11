// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows.Controls;
using RPF.Platform.MacOS;
using RPF.Presentation;

namespace RPF.Printing.Tests;

/// <summary>Tests the rules that map a print dialog request to the print settings of macOS and back, which use no AppKit type.</summary>
public sealed class MacPrintPlanTests
{
    /// <summary>The width of a letter page in device-independent units.</summary>
    private const double LetterWidth = 816;

    /// <summary>The height of a letter page in device-independent units.</summary>
    private const double LetterHeight = 1056;

    /// <summary>The width of a letter page in points.</summary>
    private const double LetterWidthPoints = 612;

    /// <summary>The height of a letter page in points.</summary>
    private const double LetterHeightPoints = 792;

    /// <summary>The width of an A4 page in points.</summary>
    private const double A4WidthPoints = 595;

    /// <summary>The height of an A4 page in points.</summary>
    private const double A4HeightPoints = 842;

    /// <summary>The highest page of the test document.</summary>
    private const uint LastPage = 20;

    /// <summary>A number of copies.</summary>
    private const int Copies = 3;

    /// <summary>The first page of a range.</summary>
    private const int FromPage = 2;

    /// <summary>The last page of a range.</summary>
    private const int ToPage = 5;

    /// <summary>The tolerance of the comparison of lengths.</summary>
    private const double Tolerance = 0.01;

    /// <summary>A difference in points that is too small to be a different paper size.</summary>
    private const double SmallDifference = 0.2;

    /// <summary>Verifies the panel starts with the copies, collation, orientation, size and pages of the request.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ThePanelStartsWithTheRequest()
    {
        var request = new PrintDialogRequest
        {
            MaxPage = LastPage,
            UserPageRangeEnabled = true,
            PageRangeSelection = PageRangeSelection.UserPages,
            PageRange = new(FromPage, ToPage),
            PrintTicket = new()
            {
                CopyCount = Copies,
                Collation = Collation.Collated,
                PageOrientation = PageOrientation.Landscape,
                PageMediaSize = new(LetterWidth, LetterHeight),
            },
        };

        var settings = MacPrintPlan.FromRequest(request);

        await Assert.That(settings.Copies).IsEqualTo(Copies);
        await Assert.That(settings.Collate).IsTrue();
        await Assert.That(settings.Landscape).IsTrue();
        await Assert.That(settings.PaperWidth).IsEqualTo(LetterWidthPoints).Within(Tolerance);
        await Assert.That(settings.PaperHeight).IsEqualTo(LetterHeightPoints).Within(Tolerance);
        await Assert.That(settings.AllPages).IsFalse();
        await Assert.That(settings.FirstPage).IsEqualTo(FromPage);
        await Assert.That(settings.LastPage).IsEqualTo(ToPage);
        await Assert.That(settings.SelectionOnly).IsFalse();
    }

    /// <summary>Verifies a request without a ticket gives the defaults, and a range outside the pages of the document is held inside them.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultsAndLimitsApply()
    {
        var empty = MacPrintPlan.FromRequest(new());
        var outside = MacPrintPlan.FromRequest(
            new()
            {
                MinPage = FromPage,
                MaxPage = ToPage,
                UserPageRangeEnabled = true,
                PageRangeSelection = PageRangeSelection.UserPages,
                PageRange = new(1, (int)LastPage),
            });
        var selection = MacPrintPlan.FromRequest(new() { SelectedPagesEnabled = true, PageRangeSelection = PageRangeSelection.SelectedPages });

        await Assert.That(empty.Copies).IsEqualTo(1);
        await Assert.That(empty.AllPages).IsTrue();
        await Assert.That(empty.PaperWidth).IsEqualTo(0.0);
        await Assert.That(outside.FirstPage).IsEqualTo(FromPage);
        await Assert.That(outside.LastPage).IsEqualTo(ToPage);
        await Assert.That(selection.SelectionOnly).IsTrue();
    }

    /// <summary>Verifies what the user chose is written into the request, and what the panel cannot change stays as the ticket has it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TheChoicesReachTheRequest()
    {
        var request = new PrintDialogRequest
        {
            MaxPage = LastPage,
            UserPageRangeEnabled = true,
            PrintTicket = new() { Duplexing = Duplexing.TwoSidedLongEdge, OutputColor = OutputColor.Monochrome, PageOrientation = PageOrientation.Portrait },
        };
        var before = MacPrintPlan.FromRequest(request);
        var after = MacPrintPlan.FromRequest(request);
        after.Copies = Copies;
        after.Collate = true;
        after.Landscape = true;
        after.PaperWidth = A4WidthPoints;
        after.PaperHeight = A4HeightPoints;
        after.AllPages = false;
        after.FirstPage = ToPage;
        after.LastPage = FromPage;

        MacPrintPlan.Apply(request, before, after);

        var ticket = request.PrintTicket ?? new PrintTicket();
        var size = ticket.PageMediaSize ?? new PageMediaSize(0, 0);
        await Assert.That(ticket.CopyCount).IsEqualTo(Copies);
        await Assert.That(ticket.Collation).IsEqualTo(Collation.Collated);
        await Assert.That(ticket.PageOrientation).IsEqualTo(PageOrientation.Landscape);
        await Assert.That(size.Width ?? 0).IsEqualTo(MacPrintPlan.ToUnits(A4WidthPoints)).Within(Tolerance);
        await Assert.That(size.Height ?? 0).IsEqualTo(MacPrintPlan.ToUnits(A4HeightPoints)).Within(Tolerance);
        await Assert.That(ticket.Duplexing).IsEqualTo(Duplexing.TwoSidedLongEdge);
        await Assert.That(ticket.OutputColor).IsEqualTo(OutputColor.Monochrome);
        await Assert.That(request.PageRangeSelection).IsEqualTo(PageRangeSelection.UserPages);
        await Assert.That(request.PageRange).IsEqualTo(new(FromPage, ToPage));
    }

    /// <summary>Verifies a setting the user did not change is not written, so that the ticket keeps what the printer driver needs.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UnchangedSettingsStayAsTheTicketHasThem()
    {
        var request = new PrintDialogRequest
        {
            PrintTicket = new() { PageOrientation = PageOrientation.ReverseLandscape, PageMediaSize = new(PageMediaSizeName.ISOA4) },
        };
        var before = MacPrintPlan.FromRequest(request);
        var after = MacPrintPlan.FromRequest(request);
        after.PaperWidth = before.PaperWidth + SmallDifference;

        MacPrintPlan.Apply(request, before, after);

        await Assert.That(request.PrintTicket?.PageOrientation).IsEqualTo(PageOrientation.ReverseLandscape);
        await Assert.That(request.PrintTicket?.PageMediaSize?.PageMediaSizeName).IsEqualTo(PageMediaSizeName.ISOA4);
        await Assert.That(request.PageRangeSelection).IsEqualTo(PageRangeSelection.AllPages);
    }

    /// <summary>Verifies the selection is mapped, and that points and units convert both ways.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectionAndUnitsAreMapped()
    {
        var request = new PrintDialogRequest { SelectedPagesEnabled = true };
        var before = MacPrintPlan.FromRequest(request);
        var after = MacPrintPlan.FromRequest(request);
        after.SelectionOnly = true;

        MacPrintPlan.Apply(request, before, after);

        await Assert.That(request.PageRangeSelection).IsEqualTo(PageRangeSelection.SelectedPages);
        await Assert.That(MacPrintPlan.ToUnits(MacPrintPlan.ToPoints(LetterWidth))).IsEqualTo(LetterWidth).Within(Tolerance);
    }
}
