// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Printing;

#nullable disable annotations

/// <content>The first-stage part, which builds without PresentationFramework and so has no XpsDocumentWriter to print with.</content>
public partial class PrintQueue
{
    /// <summary>The message of the failure to print with the first-stage assembly.</summary>
    private const string CompleteAssemblyRequired = "Printing needs the complete System.Printing assembly.";

    /// <summary>Not available in the first-stage assembly.</summary>
    /// <param name="visual">The visual; not used.</param>
    /// <param name="printTicket">The print ticket; not used.</param>
    /// <param name="description">The name of the job; not used.</param>
    /// <exception cref="NotSupportedException">Always.</exception>
    internal partial void PrintVisual(Visual visual, PrintTicket printTicket, string description) => throw new NotSupportedException(CompleteAssemblyRequired);

    /// <summary>Not available in the first-stage assembly.</summary>
    /// <param name="documentPaginator">The paginator; not used.</param>
    /// <param name="printTicket">The print ticket; not used.</param>
    /// <param name="description">The name of the job; not used.</param>
    /// <exception cref="NotSupportedException">Always.</exception>
    internal partial void PrintDocument(DocumentPaginator documentPaginator, PrintTicket printTicket, string description) =>
        throw new NotSupportedException(CompleteAssemblyRequired);

    /// <summary>Not available in the first-stage assembly.</summary>
    /// <param name="document">The document; not used.</param>
    /// <param name="printTicket">The print ticket; not used.</param>
    /// <param name="description">The name of the job; not used.</param>
    /// <param name="finished">Called when the job has ended; not used.</param>
    /// <returns>Nothing.</returns>
    /// <exception cref="NotSupportedException">Always.</exception>
    internal partial Action BeginPrintDocument(IDocumentPaginatorSource document, PrintTicket printTicket, string description, Action<bool> finished) =>
        throw new NotSupportedException(CompleteAssemblyRequired);
}
