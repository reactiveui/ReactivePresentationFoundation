// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintQueue.cpp.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Xps;
using System.Windows.Xps.Serialization;

namespace System.Printing;

#nullable disable annotations

/// <summary>Adds the members that depend on PresentationFramework types.</summary>
public partial class PrintQueue
{
    /// <summary>Shows a print dialog and creates a writer that prints to the print queue the user chose.</summary>
    /// <param name="width">Receives the width of the page for the print ticket of the user; unchanged when the user cancels.</param>
    /// <param name="height">Receives the height of the page for the print ticket of the user; unchanged when the user cancels.</param>
    /// <returns>The writer; null when the user cancels.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(ref double width, ref double height)
    {
        var dialog = new PrintDialog();
        var writer = CreateWriterFromDialog(dialog, null);
        if (writer is null)
        {
            return null;
        }

        width = dialog.PrintableAreaWidth;
        height = dialog.PrintableAreaHeight;
        return writer;
    }

    /// <summary>Shows a print dialog and creates a writer that prints to the print queue the user chose.</summary>
    /// <param name="documentImageableArea">Receives the size of the page and the area the printer can print on; unchanged when the user cancels.</param>
    /// <returns>The writer; null when the user cancels.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(ref PrintDocumentImageableArea documentImageableArea) =>
        CreateXpsDocumentWriter(null, ref documentImageableArea);

    /// <summary>Shows a print dialog that lets the user enter a range of pages, and creates a writer that prints to the print queue the user chose.</summary>
    /// <param name="documentImageableArea">Receives the size of the page and the area the printer can print on; unchanged when the user cancels.</param>
    /// <param name="pageRangeSelection">Receives which pages the user chose; unchanged when the user cancels.</param>
    /// <param name="pageRange">Receives the range of pages the user entered; unchanged when the user cancels.</param>
    /// <returns>The writer; null when the user cancels.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(
        ref PrintDocumentImageableArea documentImageableArea,
        ref PageRangeSelection pageRangeSelection,
        ref PageRange pageRange) =>
        CreateXpsDocumentWriter(null, ref documentImageableArea, ref pageRangeSelection, ref pageRange);

    /// <summary>Creates a writer that prints to a print queue.</summary>
    /// <param name="printQueue">The print queue.</param>
    /// <returns>The writer.</returns>
    /// <exception cref="ArgumentNullException">The print queue is null.</exception>
    public static XpsDocumentWriter CreateXpsDocumentWriter(PrintQueue printQueue) => new(printQueue);

    /// <summary>Shows a print dialog and creates a writer that prints a job with a description to the print queue the user chose.</summary>
    /// <param name="jobDescription">The name of the job; null keeps the description of the print queue.</param>
    /// <param name="documentImageableArea">Receives the size of the page and the area the printer can print on; unchanged when the user cancels.</param>
    /// <returns>The writer; null when the user cancels.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(string jobDescription, ref PrintDocumentImageableArea documentImageableArea)
    {
        var dialog = new PrintDialog();
        var writer = CreateWriterFromDialog(dialog, jobDescription);
        if (writer is null)
        {
            return null;
        }

        documentImageableArea = CalculateImageableArea(dialog);
        return writer;
    }

    /// <summary>
    /// Shows a print dialog that lets the user enter a range of pages, and creates a writer that prints a job with a description to the
    /// print queue the user chose.
    /// </summary>
    /// <param name="jobDescription">The name of the job; null keeps the description of the print queue.</param>
    /// <param name="documentImageableArea">Receives the size of the page and the area the printer can print on; unchanged when the user cancels.</param>
    /// <param name="pageRangeSelection">Receives which pages the user chose; unchanged when the user cancels.</param>
    /// <param name="pageRange">Receives the range of pages the user entered; unchanged when the user cancels.</param>
    /// <returns>The writer; null when the user cancels.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(
        string jobDescription,
        ref PrintDocumentImageableArea documentImageableArea,
        ref PageRangeSelection pageRangeSelection,
        ref PageRange pageRange)
    {
        var dialog = new PrintDialog { UserPageRangeEnabled = true };
        var writer = CreateWriterFromDialog(dialog, jobDescription);
        if (writer is null)
        {
            return null;
        }

        pageRangeSelection = dialog.PageRangeSelection;
        pageRange = dialog.PageRange;
        documentImageableArea = CalculateImageableArea(dialog);
        return writer;
    }

    /// <summary>Prints a visual as a one-page job, as the print dialog of WPF does.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket of the page and of the job; may be null.</param>
    /// <param name="description">The name of the job.</param>
    internal partial void PrintVisual(Visual visual, PrintTicket printTicket, string description) => CreateDialogWriter(printTicket, description).Write(visual, printTicket);

    /// <summary>Prints the pages of a paginator as one job, as the print dialog of WPF does.</summary>
    /// <param name="documentPaginator">The paginator.</param>
    /// <param name="printTicket">The print ticket of the document and of the job; may be null.</param>
    /// <param name="description">The name of the job.</param>
    internal partial void PrintDocument(DocumentPaginator documentPaginator, PrintTicket printTicket, string description) =>
        CreateDialogWriter(printTicket, description).Write(documentPaginator, printTicket);

    /// <summary>Starts printing a document as one job in the background, as a document viewer does.</summary>
    /// <param name="document">The document; a fixed document or sequence is written as it is, any other document through its paginator.</param>
    /// <param name="printTicket">The print ticket of the document and of the job; may be null.</param>
    /// <param name="description">The name of the job, or null to keep the description of the queue.</param>
    /// <param name="finished">Called when the job has ended, on the dispatcher that started it: true when it was canceled.</param>
    /// <returns>The action that cancels the job.</returns>
    internal partial Action BeginPrintDocument(IDocumentPaginatorSource document, PrintTicket printTicket, string description, Action<bool> finished)
    {
        var writer = CreateDialogWriter(printTicket, description);
        writer.WritingCompleted += (_, e) => finished(e.Cancelled);
        if (document is FixedDocumentSequence sequence)
        {
            writer.WriteAsync(sequence);
        }
        else if (document is FixedDocument fixedDocument)
        {
            writer.WriteAsync(fixedDocument);
        }
        else
        {
            writer.WriteAsync(document.DocumentPaginator);
        }

        return writer.CancelAsync;
    }

    /// <summary>Shows a print dialog and creates the writer for the print queue the user chose.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="jobDescription">The name of the job, or null.</param>
    /// <returns>The writer, which supplies the print ticket of the user once, for the sequence or the first document; null when the user cancels.</returns>
    private static XpsDocumentWriter CreateWriterFromDialog(PrintDialog dialog, string jobDescription)
    {
        // A dialog the user ended with print always has the print queue the user chose.
        if (dialog.ShowDialog() != true || dialog.PrintQueue is not { } printQueue)
        {
            return null;
        }

        var printTicket = dialog.PrintTicket;
        if (jobDescription is not null)
        {
            printQueue.CurrentJobSettings.Description = jobDescription;
        }

        printQueue.InPartialTrust = true;
        var writer = new XpsDocumentWriter(printQueue);
        var isHandedOver = false;
        writer.WritingPrintTicketRequired += (_, e) =>
        {
            if (isHandedOver || e.CurrentPrintTicketLevel is not (PrintTicketLevel.FixedDocumentSequencePrintTicket or PrintTicketLevel.FixedDocumentPrintTicket))
            {
                return;
            }

            // The dialog gives one print ticket for the whole job, so it is handed over only once.
            e.CurrentPrintTicket = printTicket;
            isHandedOver = true;
        };
        return writer;
    }

    /// <summary>Describes the page of a dialog the user ended with print: its size, and the area the chosen printer can print on.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <returns>The area. A printer that reports no printable area is taken to print on the whole page.</returns>
    private static PrintDocumentImageableArea CalculateImageableArea(PrintDialog dialog)
    {
        var area = new PrintDocumentImageableArea { MediaSizeWidth = dialog.PrintableAreaWidth, MediaSizeHeight = dialog.PrintableAreaHeight };
        if (dialog.PrintQueue?.GetPrintCapabilities(dialog.PrintTicket).PageImageableArea is { } imageable)
        {
            area.OriginWidth = imageable.OriginWidth;
            area.OriginHeight = imageable.OriginHeight;
            area.ExtentWidth = imageable.ExtentWidth;
            area.ExtentHeight = imageable.ExtentHeight;
            return area;
        }

        area.ExtentWidth = area.MediaSizeWidth;
        area.ExtentHeight = area.MediaSizeHeight;
        return area;
    }

    /// <summary>Creates the writer of a print dialog job: the job gets the description, and the print ticket also answers the request for the ticket of the sequence.</summary>
    /// <param name="printTicket">The print ticket; may be null.</param>
    /// <param name="description">The name of the job.</param>
    /// <returns>The writer.</returns>
    private XpsDocumentWriter CreateDialogWriter(PrintTicket printTicket, string description)
    {
        if (description is not null)
        {
            CurrentJobSettings.Description = description;
        }

        var writer = CreateXpsDocumentWriter(this);
        writer.WritingPrintTicketRequired += (_, e) =>
            e.CurrentPrintTicket = e.CurrentPrintTicketLevel == PrintTicketLevel.FixedDocumentSequencePrintTicket ? printTicket : e.CurrentPrintTicket;
        return writer;
    }
}
