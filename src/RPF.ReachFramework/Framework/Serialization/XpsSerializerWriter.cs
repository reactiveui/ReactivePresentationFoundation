// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/SerializerFactory/XpsSerializerWriter.cs.
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Packaging;
using System.Printing;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Media;
using System.Windows.Xps.Packaging;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Writes one document as an XPS package into a stream. The package is closed when the write has ended, or when the writer is disposed.</summary>
[SuppressMessage("Design", "SST2304", Justification = "SerializerWriter declares these events with their own delegate types.")]
[SuppressMessage("Design", "RCS1159", Justification = "SerializerWriter declares these events with their own delegate types.")]
[SuppressMessage("Naming", "RCS1047", Justification = "SerializerWriter declares these event-based asynchronous members with the Async suffix.")]
[SuppressMessage("Naming", "SST1321", Justification = "SerializerWriter declares these event-based asynchronous members with the Async suffix.")]
internal sealed class XpsSerializerWriter : SerializerWriter, IDisposable
{
    /// <summary>Stores the subscribers of the cancellation event.</summary>
    private WritingCancelledEventHandler _writingCancelled;

    /// <summary>Stores the subscribers of the completion event.</summary>
    private WritingCompletedEventHandler _writingCompleted;

    /// <summary>Stores the subscribers of the print ticket event.</summary>
    private WritingPrintTicketRequiredEventHandler _writingPrintTicketRequired;

    /// <summary>Stores the subscribers of the progress event.</summary>
    private WritingProgressChangedEventHandler _writingProgressChanged;

    /// <summary>Stores the package; null once the writer is closed.</summary>
    private Package _package;

    /// <summary>Stores the document of the package; null once the writer is closed.</summary>
    private XpsDocument _document;

    /// <summary>Stores the writer of the document; null once the writer is closed.</summary>
    private XpsDocumentWriter _writer;

    /// <summary>Initializes a new instance of the <see cref="XpsSerializerWriter"/> class.</summary>
    /// <param name="stream">The stream that receives the package.</param>
    internal XpsSerializerWriter(Stream stream)
    {
        _package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        _document = new(_package);
        _writer = XpsDocument.CreateXpsDocumentWriter(_document);
        _writer.WritingPrintTicketRequired += (sender, e) => _writingPrintTicketRequired?.Invoke(sender, e);
        _writer.WritingProgressChanged += (sender, e) => _writingProgressChanged?.Invoke(sender, e);
        _writer.WritingCompleted += OnWritingCompleted;
        _writer.WritingCancelled += OnWritingCancelled;
    }

    /// <inheritdoc/>
    public override event WritingCancelledEventHandler WritingCancelled
    {
        add => _writingCancelled += value;
        remove => _writingCancelled -= value;
    }

    /// <inheritdoc/>
    public override event WritingCompletedEventHandler WritingCompleted
    {
        add => _writingCompleted += value;
        remove => _writingCompleted -= value;
    }

    /// <inheritdoc/>
    public override event WritingPrintTicketRequiredEventHandler WritingPrintTicketRequired
    {
        add => _writingPrintTicketRequired += value;
        remove => _writingPrintTicketRequired -= value;
    }

    /// <inheritdoc/>
    public override event WritingProgressChangedEventHandler WritingProgressChanged
    {
        add => _writingProgressChanged += value;
        remove => _writingProgressChanged -= value;
    }

    /// <summary>Gets the writer of the document.</summary>
    /// <exception cref="XpsSerializationException">The writer is closed.</exception>
    private XpsDocumentWriter Writer => _writer ?? throw new XpsSerializationException(XpsSerializationMessages.WriterIsClosed);

    /// <inheritdoc/>
    public override void CancelAsync() => Writer.CancelAsync();

    /// <inheritdoc/>
    public void Dispose() => Close();

    /// <inheritdoc/>
    public override SerializerWriterCollator CreateVisualsCollator() => CreateVisualsCollator(null, null);

    /// <inheritdoc/>
    public override SerializerWriterCollator CreateVisualsCollator(PrintTicket documentSequencePT, PrintTicket documentPT)
    {
        // The collator takes the package over and closes it when its batch ends.
        var collator = new XpsSerializerWriterCollator(Writer.CreateVisualsCollator(documentSequencePT, documentPT), _document, _package);
        _writer = null;
        _document = null;
        _package = null;
        return collator;
    }

    /// <inheritdoc/>
    public override void Write(Visual visual)
    {
        Writer.Write(visual);
        Close();
    }

    /// <inheritdoc/>
    public override void Write(Visual visual, PrintTicket printTicket)
    {
        Writer.Write(visual, printTicket);
        Close();
    }

    /// <inheritdoc/>
    public override void Write(DocumentPaginator documentPaginator)
    {
        Writer.Write(documentPaginator);
        Close();
    }

    /// <inheritdoc/>
    public override void Write(DocumentPaginator documentPaginator, PrintTicket printTicket)
    {
        Writer.Write(documentPaginator, printTicket);
        Close();
    }

    /// <inheritdoc/>
    public override void Write(FixedPage fixedPage)
    {
        Writer.Write(fixedPage);
        Close();
    }

    /// <inheritdoc/>
    public override void Write(FixedPage fixedPage, PrintTicket printTicket)
    {
        Writer.Write(fixedPage, printTicket);
        Close();
    }

    /// <inheritdoc/>
    public override void Write(FixedDocument fixedDocument)
    {
        Writer.Write(fixedDocument);
        Close();
    }

    /// <inheritdoc/>
    public override void Write(FixedDocument fixedDocument, PrintTicket printTicket)
    {
        Writer.Write(fixedDocument, printTicket);
        Close();
    }

    /// <inheritdoc/>
    public override void Write(FixedDocumentSequence fixedDocumentSequence)
    {
        Writer.Write(fixedDocumentSequence);
        Close();
    }

    /// <inheritdoc/>
    public override void Write(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket)
    {
        Writer.Write(fixedDocumentSequence, printTicket);
        Close();
    }

    /// <inheritdoc/>
    public override void WriteAsync(Visual visual) => Writer.WriteAsync(visual);

    /// <inheritdoc/>
    public override void WriteAsync(Visual visual, object userState) => Writer.WriteAsync(visual, userState);

    /// <inheritdoc/>
    public override void WriteAsync(Visual visual, PrintTicket printTicket) => Writer.WriteAsync(visual, printTicket);

    /// <inheritdoc/>
    public override void WriteAsync(Visual visual, PrintTicket printTicket, object userState) => Writer.WriteAsync(visual, printTicket, userState);

    /// <inheritdoc/>
    public override void WriteAsync(DocumentPaginator documentPaginator) => Writer.WriteAsync(documentPaginator);

    /// <inheritdoc/>
    public override void WriteAsync(DocumentPaginator documentPaginator, object userState) => Writer.WriteAsync(documentPaginator, userState);

    /// <inheritdoc/>
    public override void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket) => Writer.WriteAsync(documentPaginator, printTicket);

    /// <inheritdoc/>
    public override void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket, object userState) =>
        Writer.WriteAsync(documentPaginator, printTicket, userState);

    /// <inheritdoc/>
    public override void WriteAsync(FixedPage fixedPage) => Writer.WriteAsync(fixedPage);

    /// <inheritdoc/>
    public override void WriteAsync(FixedPage fixedPage, object userState) => Writer.WriteAsync(fixedPage, userState);

    /// <inheritdoc/>
    public override void WriteAsync(FixedPage fixedPage, PrintTicket printTicket) => Writer.WriteAsync(fixedPage, printTicket);

    /// <inheritdoc/>
    public override void WriteAsync(FixedPage fixedPage, PrintTicket printTicket, object userState) => Writer.WriteAsync(fixedPage, printTicket, userState);

    /// <inheritdoc/>
    public override void WriteAsync(FixedDocument fixedDocument) => Writer.WriteAsync(fixedDocument);

    /// <inheritdoc/>
    public override void WriteAsync(FixedDocument fixedDocument, object userState) => Writer.WriteAsync(fixedDocument, userState);

    /// <inheritdoc/>
    public override void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket) => Writer.WriteAsync(fixedDocument, printTicket);

    /// <inheritdoc/>
    public override void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket, object userState) =>
        Writer.WriteAsync(fixedDocument, printTicket, userState);

    /// <inheritdoc/>
    public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence) => Writer.WriteAsync(fixedDocumentSequence);

    /// <inheritdoc/>
    public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, object userState) => Writer.WriteAsync(fixedDocumentSequence, userState);

    /// <inheritdoc/>
    public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket) =>
        Writer.WriteAsync(fixedDocumentSequence, printTicket);

    /// <inheritdoc/>
    public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket, object userState) =>
        Writer.WriteAsync(fixedDocumentSequence, printTicket, userState);

    /// <summary>Closes the package when a background write has ended, then reports the end.</summary>
    /// <param name="sender">The document writer.</param>
    /// <param name="e">The outcome.</param>
    private void OnWritingCompleted(object sender, WritingCompletedEventArgs e)
    {
        Close();
        _writingCompleted?.Invoke(sender, e);
    }

    /// <summary>Closes the package when a write was canceled, then reports the cancellation.</summary>
    /// <param name="sender">The document writer.</param>
    /// <param name="e">The cancellation.</param>
    private void OnWritingCancelled(object sender, WritingCancelledEventArgs e)
    {
        Close();
        _writingCancelled?.Invoke(sender, e);
    }

    /// <summary>Closes the document and the package, which completes the data in the stream.</summary>
    private void Close()
    {
        _document?.Close();
        _package?.Close();
        _document = null;
        _package = null;
        _writer = null;
    }
}
