// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Printing;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Media;

namespace System.Windows.Xps;

#nullable disable annotations

/// <summary>Represents the xps document writer.</summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Naming", "RCS1047", Justification = "WPF declares these event-based asynchronous members with the Async suffix.")]
[SuppressMessage("Naming", "SST1321", Justification = "WPF declares these event-based asynchronous members with the Async suffix.")]
[SuppressMessage("Naming", "CA1725", Justification = "WPF declares these parameter names, which differ from the names in SerializerWriter.")]
[SuppressMessage("Naming", "SST1318", Justification = "WPF declares these parameter names, which differ from the names in SerializerWriter.")]
[SuppressMessage("Naming", "CA1707", Justification = "WPF declares the public raise_ members with these names.")]
public class XpsDocumentWriter : SerializerWriter
{
    /// <summary>Stores the subscribers of the writing cancelled event.</summary>
    private WritingCancelledEventHandler _writingCancelled;

    /// <summary>Stores the subscribers of the writing completed event.</summary>
    private WritingCompletedEventHandler _writingCompleted;

    /// <summary>Stores the subscribers of the writing print ticket required event.</summary>
    private WritingPrintTicketRequiredEventHandler _writingPrintTicketRequired;

    /// <summary>Stores the subscribers of the writing progress changed event.</summary>
    private WritingProgressChangedEventHandler _writingProgressChanged;

    /// <summary>Initializes a new instance of the <see cref="XpsDocumentWriter"/> class.</summary>
    internal XpsDocumentWriter()
    {
    }

    /// <summary>Occurs when the writing cancelled event is raised.</summary>
    public override event WritingCancelledEventHandler WritingCancelled
    {
        add => _writingCancelled += value;
        remove => _writingCancelled -= value;
    }

    /// <summary>Occurs when the writing completed event is raised.</summary>
    public override event WritingCompletedEventHandler WritingCompleted
    {
        add => _writingCompleted += value;
        remove => _writingCompleted -= value;
    }

    /// <summary>Occurs when the writing print ticket required event is raised.</summary>
    public override event WritingPrintTicketRequiredEventHandler WritingPrintTicketRequired
    {
        add => _writingPrintTicketRequired += value;
        remove => _writingPrintTicketRequired -= value;
    }

    /// <summary>Occurs when the writing progress changed event is raised.</summary>
    public override event WritingProgressChangedEventHandler WritingProgressChanged
    {
        add => _writingProgressChanged += value;
        remove => _writingProgressChanged -= value;
    }

    /// <summary>Performs the cancel async operation.</summary>
    public override void CancelAsync() => throw new NotSupportedException("XpsDocumentWriter.CancelAsync is not implemented by RPF yet.");

    /// <summary>Performs the create visuals collator operation.</summary>
    /// <returns>The serializer writer collator.</returns>
    public override SerializerWriterCollator CreateVisualsCollator() => throw new NotSupportedException("XpsDocumentWriter.CreateVisualsCollator() is not implemented by RPF yet.");

    /// <summary>Performs the create visuals collator operation.</summary>
    /// <param name="documentSequencePrintTicket">The document sequence print ticket.</param>
    /// <param name="documentPrintTicket">The document print ticket.</param>
    /// <returns>The serializer writer collator.</returns>
    public override SerializerWriterCollator CreateVisualsCollator(PrintTicket documentSequencePrintTicket, PrintTicket documentPrintTicket) =>
        throw new NotSupportedException("XpsDocumentWriter.CreateVisualsCollator(PrintTicket, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the raise  writing cancelled operation.</summary>
    /// <param name="sender">The sender.</param>
    /// <param name="args">The args.</param>
    public virtual void raise_WritingCancelled(object sender, WritingCancelledEventArgs args) =>
        throw new NotSupportedException("XpsDocumentWriter.raise_WritingCancelled is not implemented by RPF yet.");

    /// <summary>Performs the raise  writing completed operation.</summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The e.</param>
    public virtual void raise_WritingCompleted(object sender, WritingCompletedEventArgs e) =>
        throw new NotSupportedException("XpsDocumentWriter.raise_WritingCompleted is not implemented by RPF yet.");

    /// <summary>Performs the raise  writing print ticket required operation.</summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The e.</param>
    public virtual void raise_WritingPrintTicketRequired(object sender, WritingPrintTicketRequiredEventArgs e) =>
        throw new NotSupportedException("XpsDocumentWriter.raise_WritingPrintTicketRequired is not implemented by RPF yet.");

    /// <summary>Performs the raise  writing progress changed operation.</summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The e.</param>
    public virtual void raise_WritingProgressChanged(object sender, WritingProgressChangedEventArgs e) =>
        throw new NotSupportedException("XpsDocumentWriter.raise_WritingProgressChanged is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="documentPath">The document path.</param>
    public void Write(string documentPath) => throw new NotSupportedException("XpsDocumentWriter.Write(String) is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="documentPath">The document path.</param>
    /// <param name="notificationLevel">The notification level.</param>
    public void Write(string documentPath, XpsDocumentNotificationLevel notificationLevel) =>
        throw new NotSupportedException("XpsDocumentWriter.Write(String, XpsDocumentNotificationLevel) is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="documentPaginator">The document paginator.</param>
    public override void Write(DocumentPaginator documentPaginator) => throw new NotSupportedException("XpsDocumentWriter.Write(DocumentPaginator) is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="documentPaginator">The document paginator.</param>
    /// <param name="printTicket">The print ticket.</param>
    public override void Write(DocumentPaginator documentPaginator, PrintTicket printTicket) =>
        throw new NotSupportedException("XpsDocumentWriter.Write(DocumentPaginator, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="fixedDocument">The fixed document.</param>
    public override void Write(FixedDocument fixedDocument) => throw new NotSupportedException("XpsDocumentWriter.Write(FixedDocument) is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="fixedDocument">The fixed document.</param>
    /// <param name="printTicket">The print ticket.</param>
    public override void Write(FixedDocument fixedDocument, PrintTicket printTicket) =>
        throw new NotSupportedException("XpsDocumentWriter.Write(FixedDocument, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="fixedDocumentSequence">The fixed document sequence.</param>
    public override void Write(FixedDocumentSequence fixedDocumentSequence) =>
        throw new NotSupportedException("XpsDocumentWriter.Write(FixedDocumentSequence) is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="fixedDocumentSequence">The fixed document sequence.</param>
    /// <param name="printTicket">The print ticket.</param>
    public override void Write(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket) =>
        throw new NotSupportedException("XpsDocumentWriter.Write(FixedDocumentSequence, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="fixedPage">The fixed page.</param>
    public override void Write(FixedPage fixedPage) => throw new NotSupportedException("XpsDocumentWriter.Write(FixedPage) is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="fixedPage">The fixed page.</param>
    /// <param name="printTicket">The print ticket.</param>
    public override void Write(FixedPage fixedPage, PrintTicket printTicket) =>
        throw new NotSupportedException("XpsDocumentWriter.Write(FixedPage, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="visual">The visual.</param>
    public override void Write(Visual visual) => throw new NotSupportedException("XpsDocumentWriter.Write(Visual) is not implemented by RPF yet.");

    /// <summary>Performs the write operation.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket.</param>
    public override void Write(Visual visual, PrintTicket printTicket) =>
        throw new NotSupportedException("XpsDocumentWriter.Write(Visual, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="documentPath">The document path.</param>
    public void WriteAsync(string documentPath) => throw new NotSupportedException("XpsDocumentWriter.WriteAsync(String) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="documentPath">The document path.</param>
    /// <param name="notificationLevel">The notification level.</param>
    public void WriteAsync(string documentPath, XpsDocumentNotificationLevel notificationLevel) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(String, XpsDocumentNotificationLevel) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="documentPaginator">The document paginator.</param>
    public override void WriteAsync(DocumentPaginator documentPaginator) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(DocumentPaginator) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="documentPaginator">The document paginator.</param>
    /// <param name="userSuppliedState">The user supplied state.</param>
    public override void WriteAsync(DocumentPaginator documentPaginator, object userSuppliedState) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(DocumentPaginator, Object) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="documentPaginator">The document paginator.</param>
    /// <param name="printTicket">The print ticket.</param>
    public override void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(DocumentPaginator, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="documentPaginator">The document paginator.</param>
    /// <param name="printTicket">The print ticket.</param>
    /// <param name="userSuppliedState">The user supplied state.</param>
    public override void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket, object userSuppliedState) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(DocumentPaginator, PrintTicket, Object) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="fixedDocument">The fixed document.</param>
    public override void WriteAsync(FixedDocument fixedDocument) => throw new NotSupportedException("XpsDocumentWriter.WriteAsync(FixedDocument) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="fixedDocument">The fixed document.</param>
    /// <param name="userSuppliedState">The user supplied state.</param>
    public override void WriteAsync(FixedDocument fixedDocument, object userSuppliedState) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(FixedDocument, Object) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="fixedDocument">The fixed document.</param>
    /// <param name="printTicket">The print ticket.</param>
    public override void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(FixedDocument, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="fixedDocument">The fixed document.</param>
    /// <param name="printTicket">The print ticket.</param>
    /// <param name="userSuppliedState">The user supplied state.</param>
    public override void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket, object userSuppliedState) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(FixedDocument, PrintTicket, Object) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="fixedDocumentSequence">The fixed document sequence.</param>
    public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(FixedDocumentSequence) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="fixedDocumentSequence">The fixed document sequence.</param>
    /// <param name="userSuppliedState">The user supplied state.</param>
    public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, object userSuppliedState) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(FixedDocumentSequence, Object) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="fixedDocumentSequence">The fixed document sequence.</param>
    /// <param name="printTicket">The print ticket.</param>
    public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(FixedDocumentSequence, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="fixedDocumentSequence">The fixed document sequence.</param>
    /// <param name="printTicket">The print ticket.</param>
    /// <param name="userSuppliedState">The user supplied state.</param>
    public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket, object userSuppliedState) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(FixedDocumentSequence, PrintTicket, Object) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="fixedPage">The fixed page.</param>
    public override void WriteAsync(FixedPage fixedPage) => throw new NotSupportedException("XpsDocumentWriter.WriteAsync(FixedPage) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="fixedPage">The fixed page.</param>
    /// <param name="userSuppliedState">The user supplied state.</param>
    public override void WriteAsync(FixedPage fixedPage, object userSuppliedState) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(FixedPage, Object) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="fixedPage">The fixed page.</param>
    /// <param name="printTicket">The print ticket.</param>
    public override void WriteAsync(FixedPage fixedPage, PrintTicket printTicket) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(FixedPage, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="fixedPage">The fixed page.</param>
    /// <param name="printTicket">The print ticket.</param>
    /// <param name="userSuppliedState">The user supplied state.</param>
    public override void WriteAsync(FixedPage fixedPage, PrintTicket printTicket, object userSuppliedState) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(FixedPage, PrintTicket, Object) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="visual">The visual.</param>
    public override void WriteAsync(Visual visual) => throw new NotSupportedException("XpsDocumentWriter.WriteAsync(Visual) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="userSuppliedState">The user supplied state.</param>
    public override void WriteAsync(Visual visual, object userSuppliedState) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(Visual, Object) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket.</param>
    public override void WriteAsync(Visual visual, PrintTicket printTicket) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(Visual, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the write async operation.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket.</param>
    /// <param name="userSuppliedState">The user supplied state.</param>
    public override void WriteAsync(Visual visual, PrintTicket printTicket, object userSuppliedState) =>
        throw new NotSupportedException("XpsDocumentWriter.WriteAsync(Visual, PrintTicket, Object) is not implemented by RPF yet.");
}
