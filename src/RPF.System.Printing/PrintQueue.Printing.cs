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
}
