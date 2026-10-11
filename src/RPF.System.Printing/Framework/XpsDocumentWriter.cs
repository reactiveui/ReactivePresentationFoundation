// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/XPSDocumentWriter.cpp.
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Printing;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Media;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;

namespace System.Windows.Xps;

#nullable disable annotations

/// <summary>
/// Writes documents, pages and visuals into an XPS document. A writer writes once: one object, at once or in the background, or a batch
/// of visuals through the collator <see cref="CreateVisualsCollator()"/> returns.
/// </summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Naming", "RCS1047", Justification = "WPF declares these event-based asynchronous members with the Async suffix.")]
[SuppressMessage("Naming", "SST1321", Justification = "WPF declares these event-based asynchronous members with the Async suffix.")]
[SuppressMessage("Naming", "CA1725", Justification = "WPF declares these parameter names, which differ from the names in SerializerWriter.")]
[SuppressMessage("Naming", "SST1318", Justification = "WPF declares these parameter names, which differ from the names in SerializerWriter.")]
[SuppressMessage("Naming", "CA1707", Justification = "WPF declares the public raise_ members with these names.")]
public class XpsDocumentWriter : SerializerWriter
{
    /// <summary>The number of print ticket levels and of progress levels, including the level of nothing.</summary>
    private const int LevelCount = 4;

    /// <summary>The place the writer writes to: an XPS document or a print queue.</summary>
    private readonly IXpsWriterDestination _destination;

    /// <summary>For each print ticket level the position of the next part a print ticket is asked for.</summary>
    private readonly int[] _printTicketSequences = NewSequences();

    /// <summary>For each progress level the position of the next part that is reported.</summary>
    private readonly int[] _progressSequences = NewSequences();

    /// <summary>Stores the subscribers of the cancellation event.</summary>
    private WritingCancelledEventHandler _writingCancelled;

    /// <summary>Stores the subscribers of the completion event.</summary>
    private WritingCompletedEventHandler _writingCompleted;

    /// <summary>Stores the subscribers of the print ticket event.</summary>
    private WritingPrintTicketRequiredEventHandler _writingPrintTicketRequired;

    /// <summary>Stores the subscribers of the progress event.</summary>
    private WritingProgressChangedEventHandler _writingProgressChanged;

    /// <summary>Stores the manager that serializes the object that is written.</summary>
    private XpsSerializationManager _manager;

    /// <summary>Stores what the writer has been used for.</summary>
    private WriterState _state;

    /// <summary>Stores the state the caller passed to a background write.</summary>
    private object _userState;

    /// <summary>Stores the print ticket the caller passed to a write.</summary>
    private PrintTicket _userPrintTicket;

    /// <summary>Stores the level the print ticket of the caller applies to.</summary>
    private PrintTicketLevel _writeLevel;

    /// <summary>Stores the sequence of the package that is being copied, whose print tickets are copied with its content.</summary>
    private IXpsFixedDocumentSequenceReader _sourceSequence;

    /// <summary>Stores what closes the package that is being copied.</summary>
    private Action _closeSource;

    /// <summary>Stores the thread that first used the writer; zero until then.</summary>
    private int _ownerThreadId;

    /// <summary>Initializes a new instance of the <see cref="XpsDocumentWriter"/> class that writes into an XPS document.</summary>
    /// <param name="document">The document.</param>
    internal XpsDocumentWriter(XpsDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        _destination = new XpsDocumentDestination(document);
    }

    /// <summary>Initializes a new instance of the <see cref="XpsDocumentWriter"/> class that prints to a print queue: every write is a print job.</summary>
    /// <param name="printQueue">The print queue.</param>
    internal XpsDocumentWriter(PrintQueue printQueue)
    {
        ArgumentNullException.ThrowIfNull(printQueue);
        _destination = new PrintQueueDestination(printQueue);
    }

    /// <summary>Occurs when a write is canceled because printing was canceled.</summary>
    public override event WritingCancelledEventHandler WritingCancelled
    {
        add => _writingCancelled += value;
        remove => _writingCancelled -= value;
    }

    /// <summary>Occurs when a background write has ended.</summary>
    public override event WritingCompletedEventHandler WritingCompleted
    {
        add => _writingCompleted += value;
        remove => _writingCompleted -= value;
    }

    /// <summary>Occurs before a sequence, a document or a page is written, so a handler can supply its print ticket.</summary>
    public override event WritingPrintTicketRequiredEventHandler WritingPrintTicketRequired
    {
        add => _writingPrintTicketRequired += value;
        remove => _writingPrintTicketRequired -= value;
    }

    /// <summary>Occurs when a page, a document or the sequence has been written.</summary>
    public override event WritingProgressChangedEventHandler WritingProgressChanged
    {
        add => _writingProgressChanged += value;
        remove => _writingProgressChanged -= value;
    }

    /// <summary>What a writer has been used for.</summary>
    private enum WriterState
    {
        /// <summary>Nothing was written yet.</summary>
        Regular,

        /// <summary>A collator writes a batch of visuals.</summary>
        Batch,

        /// <summary>The write has been started or has ended.</summary>
        Done,

        /// <summary>The background write was canceled.</summary>
        Cancelled,
    }

    /// <summary>Gets the identifier of the print job of the last write; zero for a writer that writes into a document.</summary>
    internal int JobIdentifier => _destination.JobIdentifier;

    /// <summary>Cancels the background write.</summary>
    /// <exception cref="XpsWriterException">A batch is open, nothing was written, or the write was already canceled.</exception>
    public override void CancelAsync()
    {
        VerifyAccess();
        if (_state != WriterState.Done)
        {
            throw new XpsWriterException(
                _state switch
                {
                    WriterState.Batch => XpsWriterMessages.BatchMode,
                    WriterState.Regular => XpsWriterMessages.WriteNotCalled,
                    _ => XpsWriterMessages.Cancelled,
                });
        }

        (_manager as XpsSerializationManagerAsync)?.CancelAsync();
        _state = WriterState.Cancelled;
    }

    /// <summary>Creates a collator that writes visuals as the pages of one document.</summary>
    /// <returns>The collator.</returns>
    /// <exception cref="XpsWriterException">The writer has already been used.</exception>
    public override SerializerWriterCollator CreateVisualsCollator() => CreateVisualsCollator(null, null);

    /// <summary>Creates a collator that writes visuals as the pages of one document, with print tickets for the sequence and the document.</summary>
    /// <param name="documentSequencePrintTicket">The print ticket of the sequence, or null.</param>
    /// <param name="documentPrintTicket">The print ticket of the document, or null.</param>
    /// <returns>The collator.</returns>
    /// <exception cref="XpsWriterException">The writer has already been used.</exception>
    public override SerializerWriterCollator CreateVisualsCollator(PrintTicket documentSequencePrintTicket, PrintTicket documentPrintTicket)
    {
        VerifyAccess();
        if (_state != WriterState.Regular)
        {
            throw new XpsWriterException(_state == WriterState.Batch ? XpsWriterMessages.BatchMode : XpsWriterMessages.DoneWriting);
        }

        _state = WriterState.Batch;
        return new VisualsToXpsDocument(this, documentSequencePrintTicket, documentPrintTicket);
    }

    /// <summary>Raises <see cref="WritingCancelled"/>.</summary>
    /// <param name="sender">The sender to report.</param>
    /// <param name="args">The event data.</param>
    public virtual void raise_WritingCancelled(object sender, WritingCancelledEventArgs args) => _writingCancelled?.Invoke(sender, args);

    /// <summary>Raises <see cref="WritingCompleted"/>.</summary>
    /// <param name="sender">The sender to report.</param>
    /// <param name="e">The event data.</param>
    public virtual void raise_WritingCompleted(object sender, WritingCompletedEventArgs e) => _writingCompleted?.Invoke(sender, e);

    /// <summary>Raises <see cref="WritingPrintTicketRequired"/>.</summary>
    /// <param name="sender">The sender to report.</param>
    /// <param name="e">The event data.</param>
    public virtual void raise_WritingPrintTicketRequired(object sender, WritingPrintTicketRequiredEventArgs e) => _writingPrintTicketRequired?.Invoke(sender, e);

    /// <summary>Raises <see cref="WritingProgressChanged"/>.</summary>
    /// <param name="sender">The sender to report.</param>
    /// <param name="e">The event data.</param>
    public virtual void raise_WritingProgressChanged(object sender, WritingProgressChangedEventArgs e) => _writingProgressChanged?.Invoke(sender, e);

    /// <summary>Copies the content of an XPS file, with its print tickets, into the document.</summary>
    /// <param name="documentPath">The path of the XPS file.</param>
    /// <exception cref="XpsWriterException">The file has no fixed document sequence.</exception>
    public void Write(string documentPath) => Write(documentPath, XpsDocumentNotificationLevel.ReceiveNotificationEnabled);

    /// <summary>Copies the content of an XPS file into the document.</summary>
    /// <param name="documentPath">The path of the XPS file.</param>
    /// <param name="notificationLevel">
    /// <see cref="XpsDocumentNotificationLevel.ReceiveNotificationEnabled"/> to copy the content page by page with progress events. The
    /// other levels pass the file on unchanged, which only a print queue can do.
    /// </param>
    /// <exception cref="XpsWriterException">The file has no fixed document sequence.</exception>
    /// <exception cref="NotSupportedException">The file is to be passed on unchanged.</exception>
    public void Write(string documentPath, XpsDocumentNotificationLevel notificationLevel)
    {
        VerifyAccess();
        if (notificationLevel != XpsDocumentNotificationLevel.ReceiveNotificationEnabled)
        {
            PassOn(documentPath);
            return;
        }

        try
        {
            Write(OpenSource(documentPath));
        }
        finally
        {
            CloseSource();
        }
    }

    /// <summary>Writes the pages of a paginator as one document.</summary>
    /// <param name="documentPaginator">The paginator.</param>
    public override void Write(DocumentPaginator documentPaginator) => WriteObject(documentPaginator, false);

    /// <summary>Writes the pages of a paginator as one document with a print ticket.</summary>
    /// <param name="documentPaginator">The paginator.</param>
    /// <param name="printTicket">The print ticket of the document, or null.</param>
    public override void Write(DocumentPaginator documentPaginator, PrintTicket printTicket) =>
        WriteObject(documentPaginator, false, printTicket, PrintTicketLevel.FixedDocumentPrintTicket);

    /// <summary>Writes a fixed document.</summary>
    /// <param name="fixedDocument">The document.</param>
    public override void Write(FixedDocument fixedDocument) => WriteObject(fixedDocument, false);

    /// <summary>Writes a fixed document with a print ticket.</summary>
    /// <param name="fixedDocument">The document.</param>
    /// <param name="printTicket">The print ticket of the document, or null.</param>
    public override void Write(FixedDocument fixedDocument, PrintTicket printTicket) =>
        WriteObject(fixedDocument, false, printTicket, PrintTicketLevel.FixedDocumentPrintTicket);

    /// <summary>Writes a fixed document sequence.</summary>
    /// <param name="fixedDocumentSequence">The sequence.</param>
    public override void Write(FixedDocumentSequence fixedDocumentSequence) => WriteObject(fixedDocumentSequence, false);

    /// <summary>Writes a fixed document sequence with a print ticket.</summary>
    /// <param name="fixedDocumentSequence">The sequence.</param>
    /// <param name="printTicket">The print ticket of the sequence, or null.</param>
    public override void Write(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket) =>
        WriteObject(fixedDocumentSequence, false, printTicket, PrintTicketLevel.FixedDocumentSequencePrintTicket);

    /// <summary>Writes a fixed page.</summary>
    /// <param name="fixedPage">The page.</param>
    public override void Write(FixedPage fixedPage) => WriteObject(fixedPage, false);

    /// <summary>Writes a fixed page with a print ticket.</summary>
    /// <param name="fixedPage">The page.</param>
    /// <param name="printTicket">The print ticket of the page, or null.</param>
    public override void Write(FixedPage fixedPage, PrintTicket printTicket) => WriteObject(fixedPage, false, printTicket, PrintTicketLevel.FixedPagePrintTicket);

    /// <summary>Writes a visual as a page.</summary>
    /// <param name="visual">The visual.</param>
    public override void Write(Visual visual) => WriteObject(visual, false);

    /// <summary>Writes a visual as a page with a print ticket.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket of the page, or null.</param>
    public override void Write(Visual visual, PrintTicket printTicket) => WriteObject(visual, false, printTicket, PrintTicketLevel.FixedPagePrintTicket);

    /// <summary>Copies the content of an XPS file, with its print tickets, into the document in the background.</summary>
    /// <param name="documentPath">The path of the XPS file.</param>
    /// <exception cref="XpsWriterException">The file has no fixed document sequence.</exception>
    public void WriteAsync(string documentPath) => WriteAsync(documentPath, XpsDocumentNotificationLevel.ReceiveNotificationEnabled);

    /// <summary>Copies the content of an XPS file into the document in the background.</summary>
    /// <param name="documentPath">The path of the XPS file.</param>
    /// <param name="notificationLevel">
    /// <see cref="XpsDocumentNotificationLevel.ReceiveNotificationEnabled"/> to copy the content page by page with progress events. The
    /// other levels pass the file on unchanged, which only a print queue can do.
    /// </param>
    /// <exception cref="XpsWriterException">The file has no fixed document sequence.</exception>
    /// <exception cref="NotSupportedException">The file is to be passed on unchanged.</exception>
    public void WriteAsync(string documentPath, XpsDocumentNotificationLevel notificationLevel)
    {
        VerifyAccess();
        if (notificationLevel != XpsDocumentNotificationLevel.ReceiveNotificationEnabled)
        {
            PassOn(documentPath);
            return;
        }

        // The file stays open until the completion of the background write closes it.
        WriteAsync(OpenSource(documentPath));
    }

    /// <summary>Writes the pages of a paginator as one document in the background.</summary>
    /// <param name="documentPaginator">The paginator.</param>
    public override void WriteAsync(DocumentPaginator documentPaginator) => WriteObject(documentPaginator, true);

    /// <summary>Writes the pages of a paginator as one document in the background.</summary>
    /// <param name="documentPaginator">The paginator.</param>
    /// <param name="userSuppliedState">The state the events report.</param>
    public override void WriteAsync(DocumentPaginator documentPaginator, object userSuppliedState)
    {
        _userState = userSuppliedState;
        WriteAsync(documentPaginator);
    }

    /// <summary>Writes the pages of a paginator as one document with a print ticket in the background.</summary>
    /// <param name="documentPaginator">The paginator.</param>
    /// <param name="printTicket">The print ticket of the document, or null.</param>
    public override void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket) =>
        WriteObject(documentPaginator, true, printTicket, PrintTicketLevel.FixedDocumentPrintTicket);

    /// <summary>Writes the pages of a paginator as one document with a print ticket in the background.</summary>
    /// <param name="documentPaginator">The paginator.</param>
    /// <param name="printTicket">The print ticket of the document, or null.</param>
    /// <param name="userSuppliedState">The state the events report.</param>
    public override void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket, object userSuppliedState)
    {
        _userState = userSuppliedState;
        WriteAsync(documentPaginator, printTicket);
    }

    /// <summary>Writes a fixed document in the background.</summary>
    /// <param name="fixedDocument">The document.</param>
    public override void WriteAsync(FixedDocument fixedDocument) => WriteObject(fixedDocument, true);

    /// <summary>Writes a fixed document in the background.</summary>
    /// <param name="fixedDocument">The document.</param>
    /// <param name="userSuppliedState">The state the events report.</param>
    public override void WriteAsync(FixedDocument fixedDocument, object userSuppliedState)
    {
        _userState = userSuppliedState;
        WriteAsync(fixedDocument);
    }

    /// <summary>Writes a fixed document with a print ticket in the background.</summary>
    /// <param name="fixedDocument">The document.</param>
    /// <param name="printTicket">The print ticket of the document, or null.</param>
    public override void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket) =>
        WriteObject(fixedDocument, true, printTicket, PrintTicketLevel.FixedDocumentPrintTicket);

    /// <summary>Writes a fixed document with a print ticket in the background.</summary>
    /// <param name="fixedDocument">The document.</param>
    /// <param name="printTicket">The print ticket of the document, or null.</param>
    /// <param name="userSuppliedState">The state the events report.</param>
    public override void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket, object userSuppliedState)
    {
        _userState = userSuppliedState;
        WriteAsync(fixedDocument, printTicket);
    }

    /// <summary>Writes a fixed document sequence in the background.</summary>
    /// <param name="fixedDocumentSequence">The sequence.</param>
    public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence) => WriteObject(fixedDocumentSequence, true);

    /// <summary>Writes a fixed document sequence in the background.</summary>
    /// <param name="fixedDocumentSequence">The sequence.</param>
    /// <param name="userSuppliedState">The state the events report.</param>
    public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, object userSuppliedState)
    {
        _userState = userSuppliedState;
        WriteAsync(fixedDocumentSequence);
    }

    /// <summary>Writes a fixed document sequence with a print ticket in the background.</summary>
    /// <param name="fixedDocumentSequence">The sequence.</param>
    /// <param name="printTicket">The print ticket of the sequence, or null.</param>
    public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket) =>
        WriteObject(fixedDocumentSequence, true, printTicket, PrintTicketLevel.FixedDocumentSequencePrintTicket);

    /// <summary>Writes a fixed document sequence with a print ticket in the background.</summary>
    /// <param name="fixedDocumentSequence">The sequence.</param>
    /// <param name="printTicket">The print ticket of the sequence, or null.</param>
    /// <param name="userSuppliedState">The state the events report.</param>
    public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket, object userSuppliedState)
    {
        _userState = userSuppliedState;
        WriteAsync(fixedDocumentSequence, printTicket);
    }

    /// <summary>Writes a fixed page in the background.</summary>
    /// <param name="fixedPage">The page.</param>
    public override void WriteAsync(FixedPage fixedPage) => WriteObject(fixedPage, true);

    /// <summary>Writes a fixed page in the background.</summary>
    /// <param name="fixedPage">The page.</param>
    /// <param name="userSuppliedState">The state the events report.</param>
    public override void WriteAsync(FixedPage fixedPage, object userSuppliedState)
    {
        _userState = userSuppliedState;
        WriteAsync(fixedPage);
    }

    /// <summary>Writes a fixed page with a print ticket in the background.</summary>
    /// <param name="fixedPage">The page.</param>
    /// <param name="printTicket">The print ticket of the page, or null.</param>
    public override void WriteAsync(FixedPage fixedPage, PrintTicket printTicket) => WriteObject(fixedPage, true, printTicket, PrintTicketLevel.FixedPagePrintTicket);

    /// <summary>Writes a fixed page with a print ticket in the background.</summary>
    /// <param name="fixedPage">The page.</param>
    /// <param name="printTicket">The print ticket of the page, or null.</param>
    /// <param name="userSuppliedState">The state the events report.</param>
    public override void WriteAsync(FixedPage fixedPage, PrintTicket printTicket, object userSuppliedState)
    {
        _userState = userSuppliedState;
        WriteAsync(fixedPage, printTicket);
    }

    /// <summary>Writes a visual as a page in the background.</summary>
    /// <param name="visual">The visual.</param>
    public override void WriteAsync(Visual visual) => WriteObject(visual, true);

    /// <summary>Writes a visual as a page in the background.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="userSuppliedState">The state the events report.</param>
    public override void WriteAsync(Visual visual, object userSuppliedState)
    {
        _userState = userSuppliedState;
        WriteAsync(visual);
    }

    /// <summary>Writes a visual as a page with a print ticket in the background.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket of the page, or null.</param>
    public override void WriteAsync(Visual visual, PrintTicket printTicket) => WriteObject(visual, true, printTicket, PrintTicketLevel.FixedPagePrintTicket);

    /// <summary>Writes a visual as a page with a print ticket in the background.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket of the page, or null.</param>
    /// <param name="userSuppliedState">The state the events report.</param>
    public override void WriteAsync(Visual visual, PrintTicket printTicket, object userSuppliedState)
    {
        _userState = userSuppliedState;
        WriteAsync(visual, printTicket);
    }

    /// <summary>Fails when the calling thread is not the thread that first used the writer.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the writer.</exception>
    internal void VerifyAccess()
    {
        if (_ownerThreadId == 0)
        {
            _ownerThreadId = Environment.CurrentManagedThreadId;
        }

        if (_ownerThreadId == Environment.CurrentManagedThreadId)
        {
            return;
        }

        throw new InvalidOperationException(PrintSystemThreadAffinity.WrongThread);
    }

    /// <summary>Creates the manager that serializes a batch of visuals for a collator and connects it to the events of the writer.</summary>
    /// <param name="isAsync">Whether the batch is written in the background.</param>
    /// <param name="userState">The state the events report, or null to keep the current one.</param>
    /// <param name="jobPrintTicket">The print ticket of the whole batch, which a print queue starts its job with; may be null.</param>
    /// <returns>The manager.</returns>
    internal XpsSerializationManager CreateBatchManager(bool isAsync, object userState, PrintTicket jobPrintTicket)
    {
        _userState = userState ?? _userState;
        return CreateManager(true, isAsync, jobPrintTicket);
    }

    /// <summary>Ends the batch of a collator, after which the writer accepts nothing more.</summary>
    /// <param name="manager">The manager of the batch, or null when nothing was written.</param>
    internal void EndBatch(XpsSerializationManager manager)
    {
        _state = WriterState.Done;
        try
        {
            (manager as IDisposable)?.Dispose();
        }
        finally
        {
            _destination.EndWrite(false);
        }
    }

    /// <summary>Reports that printing was canceled, when a handler listens.</summary>
    /// <param name="sender">The sender to report.</param>
    /// <param name="exception">The cancellation.</param>
    internal void OnWritingCanceled(object sender, Exception exception) => _writingCancelled?.Invoke(sender, new(exception));

    /// <summary>Creates the starting values of the part positions.</summary>
    /// <returns>One for each level.</returns>
    private static int[] NewSequences()
    {
        var sequences = new int[LevelCount];
        Array.Fill(sequences, 1);
        return sequences;
    }

    /// <summary>Counts a part of a level and starts the levels below it again.</summary>
    /// <param name="sequences">The positions for each level.</param>
    /// <param name="level">The level of the part.</param>
    /// <returns>The position of the part.</returns>
    private static int NextSequence(int[] sequences, int level)
    {
        for (var lower = level + 1; lower < sequences.Length; lower++)
        {
            sequences[lower] = 1;
        }

        return sequences[level]++;
    }

    /// <summary>Tells whether an XPS file has a fixed document sequence.</summary>
    /// <param name="documentPath">The path of the XPS file.</param>
    /// <returns>True when the file can be printed.</returns>
    private static bool HasSequence(string documentPath)
    {
        using var source = new XpsDocument(documentPath, FileAccess.Read);
        return source.LoadFixedDocumentSequence() is not null;
    }

    /// <summary>Opens an XPS file for reading. The caller owns the document and closes it when the copy has ended.</summary>
    /// <param name="documentPath">The path of the XPS file.</param>
    /// <returns>The document.</returns>
    private static XpsDocument OpenForCopy(string documentPath) => new(documentPath, FileAccess.Read);

    /// <summary>Writes an object without a print ticket of the caller. The print ticket event supplies the print tickets.</summary>
    /// <param name="serializedObject">The object.</param>
    /// <param name="isAsync">Whether the object is written in the background.</param>
    private void WriteObject(object serializedObject, bool isAsync) => WriteObject(serializedObject, isAsync, true, null, PrintTicketLevel.None);

    /// <summary>Writes an object with a print ticket of the caller for its own level.</summary>
    /// <param name="serializedObject">The object.</param>
    /// <param name="isAsync">Whether the object is written in the background.</param>
    /// <param name="printTicket">The print ticket, or null, which also turns the print ticket event off, as in WPF.</param>
    /// <param name="level">The level of the object.</param>
    private void WriteObject(object serializedObject, bool isAsync, PrintTicket printTicket, PrintTicketLevel level) =>
        WriteObject(serializedObject, isAsync, printTicket is not null, printTicket, level);

    /// <summary>Writes an object.</summary>
    /// <param name="serializedObject">The object.</param>
    /// <param name="isAsync">Whether the object is written in the background.</param>
    /// <param name="requestsPrintTickets">Whether print tickets are asked for.</param>
    /// <param name="printTicket">The print ticket of the caller, or null.</param>
    /// <param name="level">The level the print ticket of the caller applies to.</param>
    /// <exception cref="XpsWriterException">The writer has already been used.</exception>
    private void WriteObject(object serializedObject, bool isAsync, bool requestsPrintTickets, PrintTicket printTicket, PrintTicketLevel level)
    {
        VerifyAccess();
        if (_state != WriterState.Regular)
        {
            throw new XpsWriterException(_state == WriterState.Batch ? XpsWriterMessages.BatchMode : XpsWriterMessages.DoneWriting);
        }

        _manager = CreateManager(false, isAsync, printTicket);
        _writeLevel = level;
        _userPrintTicket = printTicket;
        if (requestsPrintTickets)
        {
            _manager.XpsSerializationPrintTicketRequired += _sourceSequence is null ? ForwardUserPrintTicket : CloneSourcePrintTicket;
        }

        var isWritten = false;
        try
        {
            _manager.SaveAsXaml(serializedObject);
            isWritten = true;
        }
        catch (PrintingCanceledException canceled)
        {
            OnWritingCanceled(this, canceled);
        }
        finally
        {
            _state = WriterState.Done;
            if (!isAsync || !isWritten)
            {
                // A background write that started ends when its completion is reported.
                EndWrite(!isWritten);
            }
        }
    }

    /// <summary>Releases the manager of a write that has ended and ends the write at the destination.</summary>
    /// <param name="abort">True when the write failed or was canceled; a print queue then cancels the job.</param>
    private void EndWrite(bool abort)
    {
        try
        {
            DisposeManager();
        }
        finally
        {
            try
            {
                _destination.EndWrite(abort);
            }
            catch (PrintingCanceledException canceled)
            {
                // A print queue notices the cancellation when the last data of the job reaches it.
                OnWritingCanceled(this, canceled);
            }
        }
    }

    /// <summary>Creates a manager that writes into the document and reports its progress and its completion through the writer.</summary>
    /// <param name="isBatch">Whether the manager writes a batch of visuals.</param>
    /// <param name="isAsync">Whether the manager writes in the background.</param>
    /// <param name="jobPrintTicket">The print ticket of the whole write, which a print queue starts its job with; may be null.</param>
    /// <returns>The manager.</returns>
    private XpsSerializationManager CreateManager(bool isBatch, bool isAsync, PrintTicket jobPrintTicket)
    {
        var manager = _destination.CreateManager(isBatch, isAsync, jobPrintTicket);
        manager.XpsSerializationProgressChanged += ForwardProgressChanged;
        if (manager is XpsSerializationManagerAsync background)
        {
            background.XpsSerializationCompleted += ForwardWriteCompleted;
        }

        return manager;
    }

    /// <summary>Hands an XPS file to the destination as it is, which only a print queue can take.</summary>
    /// <param name="documentPath">The path of the XPS file.</param>
    /// <exception cref="XpsWriterException">The file has no fixed document sequence.</exception>
    /// <exception cref="NotSupportedException">The writer writes into a document and cannot pass a file on.</exception>
    private void PassOn(string documentPath)
    {
        if (!HasSequence(documentPath))
        {
            throw new XpsWriterException(XpsWriterMessages.InvalidXps);
        }

        _destination.PassOn(documentPath);
        _state = WriterState.Done;
    }

    /// <summary>Releases the manager of a write that has ended.</summary>
    private void DisposeManager()
    {
        (_manager as IDisposable)?.Dispose();
        _manager = null;
    }

    /// <summary>Opens an XPS file to copy and loads its fixed document sequence.</summary>
    /// <param name="documentPath">The path of the XPS file.</param>
    /// <returns>The sequence.</returns>
    /// <exception cref="XpsWriterException">The file has no fixed document sequence.</exception>
    private FixedDocumentSequence OpenSource(string documentPath)
    {
        var source = OpenForCopy(documentPath);
        _closeSource = source.Close;
        if (source.LoadFixedDocumentSequence() is FixedDocumentSequence sequence)
        {
            _sourceSequence = source.FixedDocumentSequenceReader;
            return sequence;
        }

        CloseSource();
        throw new XpsWriterException(XpsWriterMessages.InvalidXps);
    }

    /// <summary>Closes the XPS file that was copied.</summary>
    private void CloseSource()
    {
        _closeSource?.Invoke();
        _closeSource = null;
        _sourceSequence = null;
    }

    /// <summary>Supplies the print ticket of a part: the print ticket of the caller for its level, else what the print ticket event gives.</summary>
    /// <param name="sender">The manager.</param>
    /// <param name="e">The request.</param>
    private void ForwardUserPrintTicket(object sender, XpsSerializationPrintTicketRequiredEventArgs e)
    {
        if (_writeLevel == e.PrintTicketLevel)
        {
            e.PrintTicket = _userPrintTicket;
            return;
        }

        var forward = new WritingPrintTicketRequiredEventArgs(e.PrintTicketLevel, NextSequence(_printTicketSequences, (int)e.PrintTicketLevel));
        raise_WritingPrintTicketRequired(this, forward);
        e.PrintTicket = forward.CurrentPrintTicket;
    }

    /// <summary>Supplies the print ticket the matching part of the copied file has.</summary>
    /// <param name="sender">The manager.</param>
    /// <param name="e">The request.</param>
    private void CloneSourcePrintTicket(object sender, XpsSerializationPrintTicketRequiredEventArgs e)
    {
        var source = _sourceSequence;
        var position = NextSequence(_printTicketSequences, (int)e.PrintTicketLevel);

        // The document position was counted on when the document was asked for, so the current document is the one before it.
        var document = _printTicketSequences[(int)PrintTicketLevel.FixedDocumentPrintTicket] - 1;
        e.PrintTicket = e.PrintTicketLevel switch
        {
            PrintTicketLevel.FixedDocumentSequencePrintTicket => source.PrintTicket,
            PrintTicketLevel.FixedDocumentPrintTicket => source.FixedDocuments[position - 1].PrintTicket,
            PrintTicketLevel.FixedPagePrintTicket => source.FixedDocuments[document - 1].FixedPages[position - 1].PrintTicket,
            _ => null,
        };
    }

    /// <summary>Reports a written part with its position among the parts of its level.</summary>
    /// <param name="sender">The manager.</param>
    /// <param name="e">The progress.</param>
    private void ForwardProgressChanged(object sender, XpsSerializationProgressChangedEventArgs e) =>
        raise_WritingProgressChanged(
            this,
            new((WritingProgressChangeLevel)(int)e.WritingLevel, NextSequence(_progressSequences, (int)e.WritingLevel), e.ProgressPercentage, _userState));

    /// <summary>Reports the end of a background write and releases what the write held.</summary>
    /// <param name="sender">The manager.</param>
    /// <param name="e">The outcome.</param>
    private void ForwardWriteCompleted(object sender, XpsSerializationCompletedEventArgs e)
    {
        try
        {
            EndWrite(e.Cancelled || e.Error is not null);
        }
        finally
        {
            CloseSource();
        }

        raise_WritingCompleted(this, new(e.Cancelled || e.Error is PrintingCanceledException, _userState, e.Error));
    }
}
