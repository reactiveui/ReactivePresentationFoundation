// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using RPF.Presentation;

namespace MS.Internal.Printing;

/// <summary>Shows the print dialog a platform host supplies through <see cref="IPrintDialogService"/>.</summary>
/// <param name="service">The service of the host.</param>
internal sealed class ServicePrintDialogBackend(IPrintDialogService service) : IPrintDialogBackend
{
    /// <inheritdoc/>
    public PrintDialogResult? Show(PrintDialogSettings settings)
    {
        var request = new PrintDialogRequest
        {
            PrintQueue = settings.PrintQueue,
            PrintTicket = settings.PrintTicket,
            MinPage = settings.MinPage,
            MaxPage = settings.MaxPage,
            UserPageRangeEnabled = settings.PageRangeEnabled,
            SelectedPagesEnabled = settings.SelectedPagesEnabled,
            CurrentPageEnabled = settings.CurrentPageEnabled,
            PageRange = settings.PageRange,
            PageRangeSelection = settings.PageRangeSelection,
        };
        var owner = Application.CurrentOrNull?.MainWindow is { IsVisible: true } main ? main : null;
        if (service.Show(owner, request) is not { } outcome)
        {
            return null;
        }

        if (outcome == PrintDialogOutcome.Cancel)
        {
            return PrintDialogResult.Cancel;
        }

        settings.PrintQueue = request.PrintQueue;
        settings.PrintTicket = request.PrintTicket;
        settings.PageRange = request.PageRange;
        settings.PageRangeSelection = request.PageRangeSelection;
        return outcome == PrintDialogOutcome.Print ? PrintDialogResult.Print : PrintDialogResult.Apply;
    }
}
