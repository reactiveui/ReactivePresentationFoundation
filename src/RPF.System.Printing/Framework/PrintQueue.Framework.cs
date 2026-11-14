// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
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
    /// <summary>Performs the create xps document writer operation.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The xps document writer.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(ref double width, ref double height) =>
        throw new NotSupportedException("PrintQueue.CreateXpsDocumentWriter(Double, Double) is not implemented by RPF yet.");

    /// <summary>Performs the create xps document writer operation.</summary>
    /// <param name="documentImageableArea">The document imageable area.</param>
    /// <returns>The xps document writer.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(ref PrintDocumentImageableArea documentImageableArea) =>
        throw new NotSupportedException("PrintQueue.CreateXpsDocumentWriter(PrintDocumentImageableArea) is not implemented by RPF yet.");

    /// <summary>Performs the create xps document writer operation.</summary>
    /// <param name="documentImageableArea">The document imageable area.</param>
    /// <param name="pageRangeSelection">The page range selection.</param>
    /// <param name="pageRange">The page range.</param>
    /// <returns>The xps document writer.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(
        ref PrintDocumentImageableArea documentImageableArea,
        ref PageRangeSelection pageRangeSelection,
        ref PageRange pageRange) =>
        throw new NotSupportedException("PrintQueue.CreateXpsDocumentWriter(PrintDocumentImageableArea, PageRangeSelection, PageRange) is not implemented by RPF yet.");

    /// <summary>Performs the create xps document writer operation.</summary>
    /// <param name="printQueue">The print queue.</param>
    /// <returns>The xps document writer.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(PrintQueue printQueue) => new(printQueue);

    /// <summary>Performs the create xps document writer operation.</summary>
    /// <param name="jobDescription">The job description.</param>
    /// <param name="documentImageableArea">The document imageable area.</param>
    /// <returns>The xps document writer.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(string jobDescription, ref PrintDocumentImageableArea documentImageableArea) =>
        throw new NotSupportedException("PrintQueue.CreateXpsDocumentWriter(String, PrintDocumentImageableArea) is not implemented by RPF yet.");

    /// <summary>Performs the create xps document writer operation.</summary>
    /// <param name="jobDescription">The job description.</param>
    /// <param name="documentImageableArea">The document imageable area.</param>
    /// <param name="pageRangeSelection">The page range selection.</param>
    /// <param name="pageRange">The page range.</param>
    /// <returns>The xps document writer.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(
        string jobDescription,
        ref PrintDocumentImageableArea documentImageableArea,
        ref PageRangeSelection pageRangeSelection,
        ref PageRange pageRange) =>
        throw new NotSupportedException("PrintQueue.CreateXpsDocumentWriter(String, PrintDocumentImageableArea, PageRangeSelection, PageRange) is not implemented by RPF yet.");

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

    /// <summary>Creates the writer of a print dialog job: the job gets the description, and the print ticket also answers the request for the ticket of the sequence.</summary>
    /// <param name="printTicket">The print ticket; may be null.</param>
    /// <param name="description">The name of the job.</param>
    /// <returns>The writer.</returns>
    private XpsDocumentWriter CreateDialogWriter(PrintTicket printTicket, string description)
    {
        CurrentJobSettings.Description = description;
        var writer = CreateXpsDocumentWriter(this);
        writer.WritingPrintTicketRequired += (_, e) =>
            e.CurrentPrintTicket = e.CurrentPrintTicketLevel == PrintTicketLevel.FixedDocumentSequencePrintTicket ? printTicket : e.CurrentPrintTicket;
        return writer;
    }
}
