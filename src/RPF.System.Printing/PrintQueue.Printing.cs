// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Printing;

#nullable disable annotations

/// <content>The print entry points PresentationFramework uses for the print dialog. The complete assembly implements them with an XpsDocumentWriter.</content>
public partial class PrintQueue
{
    /// <summary>Prints a visual as a one-page job.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket of the page and of the job; may be null.</param>
    /// <param name="description">The name of the job.</param>
    internal partial void PrintVisual(Visual visual, PrintTicket printTicket, string description);

    /// <summary>Prints the pages of a paginator as one job.</summary>
    /// <param name="documentPaginator">The paginator.</param>
    /// <param name="printTicket">The print ticket of the document and of the job; may be null.</param>
    /// <param name="description">The name of the job.</param>
    internal partial void PrintDocument(DocumentPaginator documentPaginator, PrintTicket printTicket, string description);

    /// <summary>Starts printing a document as one job in the background, as a document viewer does.</summary>
    /// <param name="document">The document; a fixed document or sequence is written as it is, any other document through its paginator.</param>
    /// <param name="printTicket">The print ticket of the document and of the job; may be null.</param>
    /// <param name="description">The name of the job, or null to keep the description of the queue.</param>
    /// <param name="finished">Called when the job has ended, on the dispatcher that started it: true when it was canceled.</param>
    /// <returns>The action that cancels the job.</returns>
    internal partial Action BeginPrintDocument(IDocumentPaginatorSource document, PrintTicket printTicket, string description, Action<bool> finished);
}
