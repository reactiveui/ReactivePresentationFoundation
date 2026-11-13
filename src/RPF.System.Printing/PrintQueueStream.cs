// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PremiumPrintStream.cpp.
using System.ComponentModel;
using System.IO;
using System.Printing.Spooling;
using System.Windows.Xps.Packaging;

namespace System.Printing;

#nullable disable annotations

/// <summary>A stream that spools the document of a print job: creating it starts the job and closing it ends the job.</summary>
public class PrintQueueStream : Stream
{
    /// <summary>The resource key of the failure to change a print job.</summary>
    private const string GenericFailure = "PrintSystemException.PrintSystemJobInfo.Generic";

    /// <summary>The resource key of the message for a canceled print job.</summary>
    private const string CancelledFailure = "PrintSystemException.PrintingCancelled.Generic";

    /// <summary>The Win32 error for an operation the user canceled.</summary>
    private const int UserCancelled = 1223;

    /// <summary>Guards the end of the job.</summary>
    private readonly Lock _gate = new();

    /// <summary>The queue the job belongs to.</summary>
    private readonly PrintQueue _printQueue;

    /// <summary>Whether all data is handed to the queue when the stream is closed, and not page by page.</summary>
    private readonly bool _commitDataOnClose;

    /// <summary>Stores the job that is being written; null once the job is ended.</summary>
    private IPrintSpoolerJobWriter _writer;

    /// <summary>Stores the identifier of the job; zero once the job is ended.</summary>
    private int _jobIdentifier;

    /// <summary>Stores the number of written bytes not yet handed to the queue.</summary>
    private long _bytesToCommit;

    /// <summary>Stores the number of bytes already handed to the queue.</summary>
    private long _bytesPreviouslyCommitted;

    /// <summary>Stores whether the stream is closed.</summary>
    private bool _isClosed;

    /// <summary>Stores whether the job is given up when the stream is closed.</summary>
    private bool _isAborted;

    /// <summary>Initializes a new instance of the <see cref="PrintQueueStream"/> class and starts a print job.</summary>
    /// <param name="printQueue">The queue the job is added to.</param>
    /// <param name="printJobName">The name of the job.</param>
    /// <exception cref="PrintJobException">The job cannot be started.</exception>
    public PrintQueueStream(PrintQueue printQueue, string printJobName)
        : this(printQueue, printJobName, false, null, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueueStream"/> class and starts a print job.</summary>
    /// <param name="printQueue">The queue the job is added to.</param>
    /// <param name="printJobName">The name of the job.</param>
    /// <param name="commitDataOnClose">True to hand all data to the queue when the stream is closed; false to hand it over page by page.</param>
    /// <exception cref="PrintJobException">The job cannot be started.</exception>
    public PrintQueueStream(PrintQueue printQueue, string printJobName, bool commitDataOnClose)
        : this(printQueue, printJobName, commitDataOnClose, null, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueueStream"/> class and starts a print job with a print ticket.</summary>
    /// <param name="printQueue">The queue the job is added to.</param>
    /// <param name="printJobName">The name of the job.</param>
    /// <param name="commitDataOnClose">True to hand all data to the queue when the stream is closed; false to hand it over page by page.</param>
    /// <param name="printTicket">The print ticket of the job; null for the defaults of the queue.</param>
    /// <exception cref="PrintJobException">The job cannot be started.</exception>
    public PrintQueueStream(PrintQueue printQueue, string printJobName, bool commitDataOnClose, PrintTicket printTicket)
        : this(printQueue, printJobName, commitDataOnClose, printTicket, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueueStream"/> class and starts a print job.</summary>
    /// <param name="printQueue">The queue the job is added to.</param>
    /// <param name="printJobName">The name of the job.</param>
    /// <param name="commitDataOnClose">True to hand all data to the queue when the stream is closed.</param>
    /// <param name="printTicket">The print ticket of the job; null for the defaults of the queue.</param>
    /// <param name="fastCopy">True when the document is copied to the printer as it is.</param>
    /// <exception cref="PrintJobException">The job cannot be started.</exception>
    internal PrintQueueStream(PrintQueue printQueue, string printJobName, bool commitDataOnClose, PrintTicket printTicket, bool fastCopy)
    {
        ArgumentNullException.ThrowIfNull(printQueue);
        _printQueue = printQueue;
        _commitDataOnClose = commitDataOnClose;
        try
        {
            _writer = printQueue.StartJob(printJobName, printTicket, fastCopy);
            _jobIdentifier = _writer.JobIdentifier;
        }
        catch (Win32Exception failure)
        {
            throw new PrintJobException(PrinterHResult.HResultFromWin32(failure.NativeErrorCode), PrintSystemJobInfo.CreateFailure, failure);
        }
    }

    /// <summary>Finalizes an instance of the <see cref="PrintQueueStream"/> class and gives up a job that was never ended.</summary>
    ~PrintQueueStream() => Dispose(false);

    /// <summary>Gets a value indicating whether the stream can be read; always true.</summary>
    public override bool CanRead => true;

    /// <summary>Gets a value indicating whether the stream can be positioned; always true.</summary>
    public override bool CanSeek => true;

    /// <summary>Gets a value indicating whether the stream can be written; always true.</summary>
    public override bool CanWrite => true;

    /// <summary>Gets the identifier of the job in its queue; zero once the job is ended.</summary>
    public int JobIdentifier => _jobIdentifier;

    /// <summary>Gets the number of bytes written so far.</summary>
    /// <exception cref="ObjectDisposedException">The job is ended.</exception>
    public override long Length => Writer.SpoolStream.Length;

    /// <summary>Gets or sets the position in the spooled data.</summary>
    /// <exception cref="ObjectDisposedException">The job is ended.</exception>
    public override long Position
    {
        get => Writer.SpoolStream.Position;
        set => Writer.SpoolStream.Position = value;
    }

    /// <summary>Gets the job that is being written.</summary>
    /// <exception cref="ObjectDisposedException">The job is ended.</exception>
    private IPrintSpoolerJobWriter Writer => _writer ?? throw new ObjectDisposedException(nameof(PrintQueueStream));

    /// <summary>Starts a write on another thread.</summary>
    /// <param name="buffer">The bytes to write.</param>
    /// <param name="offset">The index of the first byte to write.</param>
    /// <param name="count">The number of bytes to write.</param>
    /// <param name="callback">The method to call when the write is done.</param>
    /// <param name="state">An object for the caller.</param>
    /// <returns>The pending write.</returns>
    /// <exception cref="ArgumentNullException">The buffer is null, or the count is zero or exceeds the buffer; WPF reports all three this way.</exception>
    /// <exception cref="PrintingCanceledException">Printing on the queue was canceled.</exception>
    public override IAsyncResult BeginWrite(byte[] buffer, int offset, int count, AsyncCallback callback, object state)
    {
        if (buffer is null || count == 0 || count > buffer.Length)
        {
            throw new ArgumentNullException(nameof(buffer));
        }

        ThrowIfCancelled();
        return base.BeginWrite(buffer, offset, count, callback, state);
    }

    /// <summary>Ends the job: the data is handed to the queue, or the job is given up when nothing waits to be handed over or printing was canceled.</summary>
    /// <exception cref="PrintJobException">The print system refused.</exception>
    /// <exception cref="PrintingCanceledException">The job was canceled while its data was handed over.</exception>
    public override void Close()
    {
        Finish();
        base.Close();
    }

    /// <summary>Waits for a write started with <see cref="BeginWrite"/>.</summary>
    /// <param name="asyncResult">The pending write.</param>
    /// <exception cref="PrintingCanceledException">Printing on the queue was canceled.</exception>
    public override void EndWrite(IAsyncResult asyncResult)
    {
        ThrowIfCancelled();
        ArgumentNullException.ThrowIfNull(asyncResult);
        base.EndWrite(asyncResult);
    }

    /// <summary>Flushes the spooled data, unless the job is given up.</summary>
    /// <exception cref="ObjectDisposedException">The job is ended.</exception>
    public override void Flush()
    {
        if (_isAborted)
        {
            return;
        }

        Writer.SpoolStream.Flush();
    }

    /// <summary>Hands the data of a finished page to the queue and reports the progress of the job.</summary>
    /// <param name="sender">The object that reports the progress; not used.</param>
    /// <param name="e">The part of the document that was written.</param>
    /// <exception cref="PrintJobException">The print system refused.</exception>
    /// <exception cref="PrintingCanceledException">The job was canceled.</exception>
    public void HandlePackagingProgressEvent(object sender, PackagingProgressEventArgs e)
    {
        _ = sender;
        ArgumentNullException.ThrowIfNull(e);
        if (e.Action == PackagingAction.FixedPageCompleted && !_commitDataOnClose)
        {
            CommitDataToPrinter();
        }

        try
        {
            Writer.ReportProgress(e.Action, e.NumberCompleted);
        }
        catch (Win32Exception failure)
        {
            throw new PrintJobException(PrinterHResult.HResultFromWin32(failure.NativeErrorCode), "PrintSystemException.PrintSystemJobInfo.ReportJobProgress", failure);
        }
    }

    /// <summary>Reads spooled data at the current position.</summary>
    /// <param name="buffer">The buffer to read into.</param>
    /// <param name="offset">The index in the buffer of the first byte read.</param>
    /// <param name="count">The largest number of bytes to read.</param>
    /// <returns>The number of bytes read.</returns>
    /// <exception cref="ObjectDisposedException">The job is ended.</exception>
    public override int Read(byte[] buffer, int offset, int count) => Writer.SpoolStream.Read(buffer, offset, count);

    /// <summary>Moves the position in the spooled data.</summary>
    /// <param name="offset">The distance from the origin.</param>
    /// <param name="origin">The point the distance is measured from.</param>
    /// <returns>The new position.</returns>
    /// <exception cref="ObjectDisposedException">The job is ended.</exception>
    public override long Seek(long offset, SeekOrigin origin) => Writer.SpoolStream.Seek(offset, origin);

    /// <summary>Not supported.</summary>
    /// <param name="value">The length; not used.</param>
    /// <exception cref="NotSupportedException">Always.</exception>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <summary>Writes data of the document. Nothing is written once the job is ended or given up.</summary>
    /// <param name="buffer">The bytes to write.</param>
    /// <param name="offset">The index of the first byte to write.</param>
    /// <param name="count">The number of bytes to write.</param>
    /// <exception cref="PrintingCanceledException">Printing on the queue was canceled; the job is given up.</exception>
    public override void Write(byte[] buffer, int offset, int count)
    {
        if (_writer is not { } writer)
        {
            return;
        }

        if (_printQueue.IsPrintingCancelled)
        {
            // The job is gone, so closing the stream later has nothing to hand over.
            writer.Abort();
            _isAborted = true;
            _printQueue.IsPrintingCancelled = false;
            throw new PrintingCanceledException(PrinterHResult.HResultFromWin32(PrintSpoolerError.PrintCancelled), CancelledFailure);
        }

        if (_isAborted)
        {
            return;
        }

        writer.SpoolStream.Write(buffer, offset, count);
        if (_commitDataOnClose)
        {
            return;
        }

        _bytesToCommit += count;
    }

    /// <summary>Marks the job to be given up when the stream is closed.</summary>
    internal void Abort() => _isAborted = true;

    /// <summary>Ends the job when called from <see cref="Stream.Dispose()"/>; gives up a job that was never ended when called by the finalizer.</summary>
    /// <param name="disposing">True when called from <see cref="Stream.Dispose()"/>.</param>
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
            {
                Finish();
            }
            else if (!_isClosed)
            {
                _writer?.Abort();
            }
        }
        finally
        {
            if (disposing)
            {
                // Ending the job releases the writer; this covers an end that failed part way.
                _writer?.Dispose();
                _writer = null;
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>Ends the job once.</summary>
    private void Finish()
    {
        lock (_gate)
        {
            if (_isClosed)
            {
                return;
            }

            try
            {
                EndJob();
            }
            finally
            {
                _isClosed = true;
            }
        }
    }

    /// <summary>Hands the remaining data to the queue and ends the job, or gives the job up.</summary>
    private void EndJob()
    {
        if (_writer is not { } writer)
        {
            return;
        }

        if (_commitDataOnClose)
        {
            _bytesToCommit = writer.SpoolStream.Length;
        }

        try
        {
            // As in WPF a job with nothing left to hand over is given up, also when earlier pages were handed over.
            if (_printQueue.IsPrintingCancelled || _bytesToCommit == 0 || _isAborted)
            {
                writer.Abort();
                _printQueue.IsPrintingCancelled = false;
                return;
            }

            CommitDataToPrinter();
            writer.End();
            _jobIdentifier = 0;
        }
        catch (Win32Exception failure)
        {
            throw new PrintJobException(PrinterHResult.HResultFromWin32(failure.NativeErrorCode), GenericFailure, failure);
        }
        finally
        {
            writer.Dispose();
            _writer = null;
            _bytesToCommit = 0;
            _bytesPreviouslyCommitted = 0;
        }
    }

    /// <summary>Hands the written data that the queue has not seen yet to the queue.</summary>
    /// <exception cref="PrintJobException">The print system refused; the job is given up.</exception>
    /// <exception cref="PrintingCanceledException">The job was canceled; the job is given up.</exception>
    private void CommitDataToPrinter()
    {
        var writer = Writer;
        var spool = writer.SpoolStream;
        try
        {
            var previousPosition = spool.Position;
            spool.Position = _bytesPreviouslyCommitted;
            while (_bytesToCommit > 0)
            {
                var committed = (int)Math.Min(_bytesToCommit, int.MaxValue);
                writer.Commit(committed);
                _bytesPreviouslyCommitted += committed;
                _bytesToCommit -= committed;
            }

            spool.Position = previousPosition;
        }
        catch (Win32Exception failure)
        {
            // The job is gone, so closing the stream later has nothing to hand over.
            writer.Abort();
            _isAborted = true;
            var result = PrinterHResult.HResultFromWin32(failure.NativeErrorCode);
            if (failure.NativeErrorCode is UserCancelled or PrintSpoolerError.PrintCancelled)
            {
                throw new PrintingCanceledException(result, CancelledFailure, failure);
            }

            throw new PrintJobException(result, GenericFailure, failure);
        }
    }

    /// <summary>Fails when printing on the queue was canceled.</summary>
    /// <exception cref="PrintingCanceledException">Printing on the queue was canceled.</exception>
    private void ThrowIfCancelled()
    {
        if (!_printQueue.IsPrintingCancelled)
        {
            return;
        }

        throw new PrintingCanceledException(PrinterHResult.HResultFromWin32(PrintSpoolerError.PrintCancelled), CancelledFailure);
    }
}
