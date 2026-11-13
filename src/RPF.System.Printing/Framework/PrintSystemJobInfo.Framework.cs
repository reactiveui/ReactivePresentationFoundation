// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintSystemJobInfo.cpp.
using System.IO;
using System.Printing.Spooling;
using System.Windows.Documents;
using System.Windows.Xps;
using System.Windows.Xps.Packaging;

namespace System.Printing;

#nullable disable annotations

/// <content>The part that needs PresentationFramework to load the pages of an XPS document.</content>
public partial class PrintSystemJobInfo
{
    /// <summary>Prints an XPS document file page by page through an <see cref="XpsDocumentWriter"/> for the queue, as a job named after this job.</summary>
    /// <param name="documentPath">The path of the XPS document.</param>
    /// <param name="printTicket">The print ticket of the job; may be null.</param>
    /// <exception cref="InvalidOperationException">The file has no fixed document sequence.</exception>
    private partial void PrintDocumentFile(string documentPath, PrintTicket printTicket)
    {
        _hostingPrintQueue.CurrentJobSettings.Description = _jobName;
        using var document = new XpsDocument(documentPath, FileAccess.Read);
        if (document.LoadFixedDocumentSequence() is not FixedDocumentSequence sequence)
        {
            throw new InvalidOperationException("The XPS document has no fixed document sequence.");
        }

        var writer = new XpsDocumentWriter(_hostingPrintQueue);
        writer.Write(sequence, printTicket);
        LoadNumber(PrintJobValueNames.JobIdentifier, writer.JobIdentifier);
    }
}
