// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing;

#nullable disable annotations

/// <content>The first-stage part, which builds without PresentationFramework and so cannot load the pages of an XPS document.</content>
public partial class PrintSystemJobInfo
{
    /// <summary>Not available in the first-stage assembly.</summary>
    /// <param name="documentPath">The path of the XPS document; not used.</param>
    /// <param name="printTicket">The print ticket of the job; not used.</param>
    /// <exception cref="NotSupportedException">Always.</exception>
    private partial void PrintDocumentFile(string documentPath, PrintTicket printTicket) =>
        throw new NotSupportedException("Printing the pages of an XPS document file needs the complete System.Printing assembly.");
}
