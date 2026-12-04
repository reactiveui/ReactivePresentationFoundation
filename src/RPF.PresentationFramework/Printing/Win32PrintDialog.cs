// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Printing/Win32PrintDialog.cs.
using System.Printing;
using System.Printing.Interop;
using System.Windows.Controls;

namespace MS.Internal.Printing;

/// <summary>
/// Shows the print dialog of Windows, <c>PrintDlgEx</c>, for a <see cref="PrintDialog"/>: the printer and the print ticket become a DEVNAMES
/// and a DEVMODE, and what the user chose comes back as a print queue, a print ticket and the pages.
/// </summary>
/// <param name="native">The print dialog of the operating system.</param>
/// <param name="getOwner">Gets the handle of the window the dialog belongs to; zero for the desktop.</param>
internal sealed class Win32PrintDialog(IPrintDlgEx native, Func<nint> getOwner) : IPrintDialogBackend
{
    /// <summary>The kinds of print queue the dialog selects from.</summary>
    private static readonly EnumeratedPrintQueueTypes[] ListedQueues = [EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Connections];

    /// <inheritdoc/>
    public PrintDialogResult? Show(PrintDialogSettings settings)
    {
        PrintDlgExResponse? response;
        try
        {
            response = native.Show(CreateRequest(settings, getOwner()));
        }
        catch (PrintingNotSupportedException)
        {
            // Without the printing components of Windows the dialog of RPF takes over.
            return null;
        }

        var result = response is null ? PrintDialogResult.Cancel : ToResult(response.ResultAction);
        if (response is not null && result != PrintDialogResult.Cancel)
        {
            Apply(settings, response);
        }

        return result;
    }

    /// <summary>Builds what the dialog starts with.</summary>
    /// <param name="settings">The values of the print dialog.</param>
    /// <param name="owner">The handle of the owner window.</param>
    /// <returns>The request.</returns>
    internal static PrintDlgExRequest CreateRequest(PrintDialogSettings settings, nint owner)
    {
        var request = new PrintDlgExRequest
        {
            Owner = owner,
            Flags = PrintDlgExFlags.DefaultFlags,
            MinPage = settings.MinPage,
            MaxPage = settings.MaxPage,
            RangeFrom = (uint)settings.PageRange.PageFrom,
            RangeTo = (uint)settings.PageRange.PageTo,
            DeviceName = settings.PrintQueue?.FullName,
            DevMode = ConvertTicket(settings.PrintQueue, settings.PrintTicket),
        };
        var selection = settings.PageRangeSelection;
        request.Flags |= ChoiceFlag(settings.SelectedPagesEnabled, selection == PageRangeSelection.SelectedPages, PrintDlgExFlags.Selection, PrintDlgExFlags.NoSelection);
        request.Flags |= ChoiceFlag(settings.CurrentPageEnabled, selection == PageRangeSelection.CurrentPage, PrintDlgExFlags.CurrentPage, PrintDlgExFlags.NoCurrentPage);
        if (settings.PageRangeEnabled)
        {
            request.OffersPageRange = true;
            request.HasPageRange = selection == PageRangeSelection.UserPages;
            request.Flags |= request.HasPageRange ? PrintDlgExFlags.PageNumbers : 0;
        }
        else
        {
            request.Flags |= PrintDlgExFlags.NoPageNumbers;
        }

        return request;
    }

    /// <summary>Gets the flag of an option the dialog offers or disables.</summary>
    /// <param name="isEnabled">Whether the option is offered.</param>
    /// <param name="isChosen">Whether the option starts chosen.</param>
    /// <param name="chosenFlag">The flag that chooses the option.</param>
    /// <param name="disabledFlag">The flag that disables the option.</param>
    /// <returns>The flag; zero for an option that is offered and not chosen.</returns>
    private static uint ChoiceFlag(bool isEnabled, bool isChosen, uint chosenFlag, uint disabledFlag)
    {
        if (!isEnabled)
        {
            return disabledFlag;
        }

        return isChosen ? chosenFlag : 0;
    }

    /// <summary>Maps the result of the dialog.</summary>
    /// <param name="resultAction">The result of the operating system.</param>
    /// <returns>The result.</returns>
    private static PrintDialogResult ToResult(uint resultAction) => resultAction switch
    {
        PrintDlgExFlags.ResultPrint => PrintDialogResult.Print,
        PrintDlgExFlags.ResultApply => PrintDialogResult.Apply,
        _ => PrintDialogResult.Cancel,
    };

    /// <summary>Converts a print ticket to the DEVMODE of a printer, starting from the defaults of the user.</summary>
    /// <param name="queue">The print queue of the printer; null when there is none.</param>
    /// <param name="ticket">The print ticket; null when there is none.</param>
    /// <returns>The DEVMODE; null when there is no queue or no print ticket.</returns>
    private static byte[]? ConvertTicket(PrintQueue? queue, PrintTicket? ticket)
    {
        if (queue is null || ticket is null)
        {
            return null;
        }

        using var converter = new PrintTicketConverter(queue.FullName, PrintTicketConverter.MaxPrintSchemaVersion);
        return converter.ConvertPrintTicketToDevMode(ticket, BaseDevModeType.UserDefault);
    }

    /// <summary>Finds the print queue of a printer among the local queues and the connections.</summary>
    /// <param name="deviceName">The full name of the printer.</param>
    /// <returns>The queue; null when there is none with this name.</returns>
    private static PrintQueue? FindQueue(string deviceName)
    {
        // The queue keeps using the server, so the server is not disposed here.
        var server = new LocalPrintServer();
        PrintQueue? found = null;
        using var queues = server.GetPrintQueues(ListedQueues);
        foreach (var queue in queues)
        {
            if (found is null && string.Equals(deviceName, queue.FullName, StringComparison.OrdinalIgnoreCase))
            {
                found = queue;
                continue;
            }

            queue.Dispose();
        }

        return found;
    }

    /// <summary>Takes the choices of the user into the values of the print dialog.</summary>
    /// <param name="settings">The values of the print dialog.</param>
    /// <param name="response">What the dialog returned.</param>
    private static void Apply(PrintDialogSettings settings, PrintDlgExResponse response)
    {
        settings.PrintQueue = FindQueue(response.DeviceName);
        using (var converter = new PrintTicketConverter(response.DeviceName, PrintTicketConverter.MaxPrintSchemaVersion))
        {
            settings.PrintTicket = converter.ConvertDevModeToPrintTicket(response.DevMode);
        }

        var flags = response.Flags;
        if ((flags & PrintDlgExFlags.PageNumbers) != 0)
        {
            var from = (int)Math.Min(response.RangeFrom, response.RangeTo);
            var to = (int)Math.Max(response.RangeFrom, response.RangeTo);
            settings.PageRangeSelection = PageRangeSelection.UserPages;
            settings.PageRange = new(from, to);
        }
        else if ((flags & PrintDlgExFlags.Selection) != 0)
        {
            settings.PageRangeSelection = PageRangeSelection.SelectedPages;
        }
        else
        {
            settings.PageRangeSelection = (flags & PrintDlgExFlags.CurrentPage) != 0 ? PageRangeSelection.CurrentPage : PageRangeSelection.AllPages;
        }
    }
}
