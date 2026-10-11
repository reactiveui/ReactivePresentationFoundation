// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows.Controls;
using RPF.Presentation;

namespace RPF.Platform.MacOS;

/// <summary>
/// Maps the values of a print dialog request to the values of an <c>NSPrintInfo</c> and back. It uses no AppKit type, so it is tested on
/// every platform. NSPrintPanel shows no current page option and keeps duplex, color and quality in private settings of the print
/// system, so these stay as the print ticket has them.
/// </summary>
internal static class MacPrintPlan
{
    /// <summary>The number of device-independent units in an inch.</summary>
    private const double UnitsPerInch = 96;

    /// <summary>The number of points in an inch.</summary>
    private const double PointsPerInch = 72;

    /// <summary>The difference in points below which two paper sizes are the same size.</summary>
    private const double SizeTolerance = 0.5;

    /// <summary>Creates the values the print panel starts with.</summary>
    /// <param name="request">The request of the print dialog.</param>
    /// <returns>The values.</returns>
    internal static MacPrintSettings FromRequest(PrintDialogRequest request)
    {
        var settings = new MacPrintSettings
        {
            PrinterName = request.PrintQueue?.Name,
            Copies = Math.Max(1, request.PrintTicket?.CopyCount ?? 1),
            Collate = request.PrintTicket?.Collation == Collation.Collated,
            Landscape = request.PrintTicket?.PageOrientation is PageOrientation.Landscape or PageOrientation.ReverseLandscape,
            FirstPage = Lowest(request),
            LastPage = Highest(request),
        };
        FillPaper(settings, request.PrintTicket?.PageMediaSize);
        FillPages(settings, request);
        return settings;
    }

    /// <summary>Writes the choices of the user into the request.</summary>
    /// <param name="request">The request of the print dialog, which receives the choices.</param>
    /// <param name="before">The values the print panel started with.</param>
    /// <param name="after">The values the print panel returned.</param>
    internal static void Apply(PrintDialogRequest request, MacPrintSettings before, MacPrintSettings after)
    {
        var ticket = request.PrintTicket?.Clone() ?? new PrintTicket();
        ticket.CopyCount = Math.Max(1, after.Copies);
        ticket.Collation = after.Collate ? Collation.Collated : Collation.Uncollated;
        if (after.Landscape != before.Landscape)
        {
            ticket.PageOrientation = after.Landscape ? PageOrientation.Landscape : PageOrientation.Portrait;
        }

        if (HasChangedSize(before, after))
        {
            ticket.PageMediaSize = new(ToUnits(after.PaperWidth), ToUnits(after.PaperHeight));
        }

        request.PrintTicket = ticket;
        ApplyPages(request, after);
    }

    /// <summary>Converts a length from device-independent units to points.</summary>
    /// <param name="units">The length in device-independent units.</param>
    /// <returns>The length in points.</returns>
    internal static double ToPoints(double units) => units * PointsPerInch / UnitsPerInch;

    /// <summary>Converts a length from points to device-independent units.</summary>
    /// <param name="points">The length in points.</param>
    /// <returns>The length in device-independent units.</returns>
    internal static double ToUnits(double points) => points * UnitsPerInch / PointsPerInch;

    /// <summary>Writes the size of the paper of a print ticket into the values the print panel starts with.</summary>
    /// <param name="settings">The values.</param>
    /// <param name="size">The size of the paper; null when the print ticket has none.</param>
    private static void FillPaper(MacPrintSettings settings, PageMediaSize? size)
    {
        if (size is { Width: { } width, Height: { } height })
        {
            settings.PaperWidth = ToPoints(width);
            settings.PaperHeight = ToPoints(height);
        }
    }

    /// <summary>Writes the pages of a request into the values the print panel starts with.</summary>
    /// <param name="settings">The values.</param>
    /// <param name="request">The request of the print dialog.</param>
    private static void FillPages(MacPrintSettings settings, PrintDialogRequest request)
    {
        if (request.PageRangeSelection == PageRangeSelection.UserPages && request.UserPageRangeEnabled)
        {
            settings.AllPages = false;
            settings.FirstPage = Math.Clamp(request.PageRange.PageFrom, Lowest(request), Highest(request));
            settings.LastPage = Math.Clamp(request.PageRange.PageTo, settings.FirstPage, Highest(request));
        }

        settings.SelectionOnly = request.PageRangeSelection == PageRangeSelection.SelectedPages && request.SelectedPagesEnabled;
    }

    /// <summary>Gets the lowest page the user can choose.</summary>
    /// <param name="request">The request of the print dialog.</param>
    /// <returns>The lowest page, at least one.</returns>
    private static int Lowest(PrintDialogRequest request) => (int)Math.Max(1, Math.Min(request.MinPage, request.MaxPage));

    /// <summary>Gets the highest page the user can choose.</summary>
    /// <param name="request">The request of the print dialog.</param>
    /// <returns>The highest page, not below the lowest.</returns>
    private static int Highest(PrintDialogRequest request) => (int)Math.Max(Lowest(request), Math.Max(request.MinPage, request.MaxPage));

    /// <summary>Tells whether the user changed the size of the paper.</summary>
    /// <param name="before">The values the print panel started with.</param>
    /// <param name="after">The values the print panel returned.</param>
    /// <returns>True when the panel returned a size that differs from the one it started with.</returns>
    private static bool HasChangedSize(MacPrintSettings before, MacPrintSettings after) =>
        after.PaperWidth > 0
        && after.PaperHeight > 0
        && (Math.Abs(after.PaperWidth - before.PaperWidth) > SizeTolerance || Math.Abs(after.PaperHeight - before.PaperHeight) > SizeTolerance);

    /// <summary>Writes the pages the user chose into the request.</summary>
    /// <param name="request">The request of the print dialog.</param>
    /// <param name="after">The values the print panel returned.</param>
    private static void ApplyPages(PrintDialogRequest request, MacPrintSettings after)
    {
        if (after.SelectionOnly)
        {
            request.PageRangeSelection = PageRangeSelection.SelectedPages;
            return;
        }

        if (after.AllPages)
        {
            request.PageRangeSelection = PageRangeSelection.AllPages;
            return;
        }

        var first = Math.Clamp(Math.Min(after.FirstPage, after.LastPage), Lowest(request), Highest(request));
        var last = Math.Clamp(Math.Max(after.FirstPage, after.LastPage), first, Highest(request));
        request.PageRangeSelection = PageRangeSelection.UserPages;
        request.PageRange = new(first, last);
    }
}
