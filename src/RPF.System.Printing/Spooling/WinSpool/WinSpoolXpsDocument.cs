// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace System.Printing.Spooling.WinSpool;

/// <summary>
/// An XPS document that is being sent to a Windows printer through the XPS print API, which converts the document for a printer
/// whose driver takes none. The interfaces of the API are called through their method tables, which needs no COM support of the runtime.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe class WinSpoolXpsDocument : IWinSpoolDocument
{
    /// <summary>The slot of IXpsPrintJob.Cancel.</summary>
    private const int CancelSlot = 3;

    /// <summary>The slot of IXpsPrintJob.GetJobStatus, and of ISequentialStream.Write.</summary>
    private const int StatusOrWriteSlot = 4;

    /// <summary>The slot of IXpsPrintJobStream.Close.</summary>
    private const int CloseSlot = 5;

    /// <summary>The completion state of a job that was cancelled; a failed job has the next state.</summary>
    private const int Cancelled = 2;

    /// <summary>The number of times the job is asked for its identifier before the document goes on without one.</summary>
    private const int IdentifierAttempts = 40;

    /// <summary>The time between two questions for the identifier, in milliseconds.</summary>
    private const int IdentifierPause = 50;

    /// <summary>The bits of an HRESULT that hold the facility and the severity.</summary>
    private const int FacilityMask = unchecked((int)0xFFFF0000);

    /// <summary>The facility and the severity of an HRESULT that wraps an error code of Windows.</summary>
    private const int Win32Failure = unchecked((int)0x80070000);

    /// <summary>The bits of an HRESULT that hold the error code.</summary>
    private const int CodeMask = 0xFFFF;

    /// <summary>Stores the print job.</summary>
    private readonly ComReference _job;

    /// <summary>Stores the stream that takes the document.</summary>
    private readonly ComReference _stream;

    /// <summary>Stores the identifier of the job; zero until the spooler has named one.</summary>
    private int _jobIdentifier;

    /// <summary>Stores whether the document was completed or given up.</summary>
    private bool _isFinished;

    /// <summary>Initializes a new instance of the <see cref="WinSpoolXpsDocument"/> class: starts the print job.</summary>
    /// <param name="printerName">The name of the printer.</param>
    /// <param name="jobName">The name of the job.</param>
    /// <param name="printTicket">The print ticket of the job as XML; empty for none.</param>
    /// <exception cref="Win32Exception">The job could not be started.</exception>
    internal WinSpoolXpsDocument(string printerName, string jobName, ReadOnlySpan<byte> printTicket)
    {
        // The API needs COM on the calling thread. A thread that already has it, in either model, keeps what it has.
        _ = NativeMethods.InitializeCom(0, 0);
        nint job = 0;
        nint stream = 0;
        nint ticket = 0;
        Check(NativeMethods.StartXpsPrintJob(printerName, jobName, null, 0, 0, null, 0, &job, &stream, printTicket.IsEmpty ? null : &ticket));
        _job = new(job);
        _stream = new(stream);
        using (var ticketStream = new ComReference(ticket))
        {
            if (!ticketStream.IsInvalid)
            {
                WriteAll(ticket, printTicket);
                Check(Close(ticket));
            }
        }

        _jobIdentifier = WaitForJobIdentifier();
    }

    /// <inheritdoc/>
    public int JobIdentifier => _jobIdentifier != 0 ? _jobIdentifier : _jobIdentifier = ReadJobIdentifier();

    /// <inheritdoc/>
    public void Write(ReadOnlySpan<byte> data)
    {
        ObjectDisposedException.ThrowIf(_isFinished, this);
        var stream = _stream.Enter();
        try
        {
            WriteAll(stream, data);
        }
        finally
        {
            _stream.DangerousRelease();
        }
    }

    /// <inheritdoc/>
    public void End()
    {
        if (_isFinished)
        {
            return;
        }

        _isFinished = true;
        var stream = _stream.Enter();
        try
        {
            Check(Close(stream));
        }
        finally
        {
            _stream.DangerousRelease();
        }
    }

    /// <inheritdoc/>
    public void Abort()
    {
        if (_isFinished)
        {
            return;
        }

        _isFinished = true;
        var job = _job.Enter();
        try
        {
            // A job that already ended has nothing left to cancel.
            _ = ((delegate* unmanaged[Stdcall]<nint, int>)(*(void***)job)[CancelSlot])(job);
        }
        finally
        {
            _job.DangerousRelease();
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        try
        {
            Abort();
        }
        finally
        {
            _stream.Dispose();
            _job.Dispose();
        }
    }

    /// <summary>Throws for an HRESULT that reports a failure.</summary>
    /// <param name="result">The HRESULT.</param>
    /// <exception cref="Win32Exception">The HRESULT reports a failure.</exception>
    private static void Check(int result)
    {
        if (result >= 0)
        {
            return;
        }

        throw new Win32Exception((result & FacilityMask) == Win32Failure ? result & CodeMask : result);
    }

    /// <summary>Closes a stream of the print job, which tells the job that the stream is complete.</summary>
    /// <param name="stream">The stream.</param>
    /// <returns>An HRESULT.</returns>
    private static int Close(nint stream) => ((delegate* unmanaged[Stdcall]<nint, int>)(*(void***)stream)[CloseSlot])(stream);

    /// <summary>Writes bytes to a stream of the print job until all of them are taken.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="data">The bytes.</param>
    /// <exception cref="Win32Exception">The stream refused.</exception>
    private static void WriteAll(nint stream, ReadOnlySpan<byte> data)
    {
        fixed (byte* start = data)
        {
            for (var offset = 0; offset < data.Length; offset += WriteSome(stream, start + offset, data.Length - offset))
            {
                // The step writes; the stream may take the bytes in parts.
            }
        }
    }

    /// <summary>Writes bytes to a stream of the print job, which may take only some of them.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="count">The number of bytes.</param>
    /// <returns>The number of bytes the stream took, which is at least one.</returns>
    /// <exception cref="Win32Exception">The stream refused, or took nothing.</exception>
    private static int WriteSome(nint stream, byte* data, int count)
    {
        uint written;
        Check(((delegate* unmanaged[Stdcall]<nint, byte*, uint, uint*, int>)(*(void***)stream)[StatusOrWriteSlot])(stream, data, (uint)count, &written));
        return written != 0 ? (int)written : throw new Win32Exception(PrintSpoolerError.PrintCancelled);
    }

    /// <summary>Asks the job for its identifier until the spooler has named one, the job has ended, or the patience runs out.</summary>
    /// <returns>The identifier; zero when the spooler has named none in time.</returns>
    private int WaitForJobIdentifier()
    {
        for (var attempt = 0; attempt < IdentifierAttempts; attempt++)
        {
            var status = ReadStatus();
            if (status.JobIdentifier != 0 || status.Completion >= Cancelled)
            {
                return (int)status.JobIdentifier;
            }

            Thread.Sleep(IdentifierPause);
        }

        return 0;
    }

    /// <summary>Asks the job for its identifier once.</summary>
    /// <returns>The identifier; zero when the spooler has named none.</returns>
    private int ReadJobIdentifier() => _job.IsInvalid || _job.IsClosed ? 0 : (int)ReadStatus().JobIdentifier;

    /// <summary>Reads the status of the job.</summary>
    /// <returns>The status; an empty one when the job does not answer.</returns>
    private XpsJobStatus ReadStatus()
    {
        var job = _job.Enter();
        try
        {
            XpsJobStatus status;
            var result = ((delegate* unmanaged[Stdcall]<nint, XpsJobStatus*, int>)(*(void***)job)[StatusOrWriteSlot])(job, &status);
            return result >= 0 ? status : default;
        }
        finally
        {
            _job.DangerousRelease();
        }
    }

    /// <summary>The XPS_JOB_STATUS structure.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private record struct XpsJobStatus
    {
        /// <summary>Gets or sets the identifier of the job; zero until the spooler has named one.</summary>
        internal uint JobIdentifier { get; set; }

        /// <summary>Gets or sets the index of the document that is being processed.</summary>
        internal int CurrentDocument { get; set; }

        /// <summary>Gets or sets the index of the page that is being processed.</summary>
        internal int CurrentPage { get; set; }

        /// <summary>Gets or sets the number of pages processed.</summary>
        internal int CurrentPageTotal { get; set; }

        /// <summary>Gets or sets the completion state: in progress, completed, cancelled or failed.</summary>
        internal int Completion { get; set; }

        /// <summary>Gets or sets the error of a failed job.</summary>
        internal int JobStatus { get; set; }
    }

    /// <summary>A reference to a COM object, which is released with the handle.</summary>
    private sealed class ComReference : SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>The slot of IUnknown.Release in a method table.</summary>
        private const int ReleaseSlot = 2;

        /// <summary>Initializes a new instance of the <see cref="ComReference"/> class.</summary>
        /// <param name="unknown">The interface pointer; zero for no object.</param>
        internal ComReference(nint unknown)
            : base(true) => SetHandle(unknown);

        /// <summary>Keeps the object alive for the length of a call. The caller gives the reference back with DangerousRelease.</summary>
        /// <returns>The interface pointer.</returns>
        internal nint Enter()
        {
            var added = false;
            DangerousAddRef(ref added);
            return handle;
        }

        /// <inheritdoc/>
        protected override bool ReleaseHandle()
        {
            _ = ((delegate* unmanaged[Stdcall]<nint, uint>)(*(void***)handle)[ReleaseSlot])(handle);
            return true;
        }
    }
}
