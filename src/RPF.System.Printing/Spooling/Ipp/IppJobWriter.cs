// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Xps.Packaging;

namespace System.Printing.Spooling.Ipp;

/// <summary>Writes a print job of a CUPS printer: the document is collected in a temporary file and sent when the job ends.</summary>
internal sealed class IppJobWriter : IPrintSpoolerJobWriter
{
    /// <summary>The size of the buffer of the temporary file.</summary>
    private const int BufferSize = 81_920;

    /// <summary>The queue the job belongs to.</summary>
    private readonly IppPrintQueue _queue;

    /// <summary>The temporary file, which is removed when it is closed.</summary>
    private readonly FileStream _spool = new(
        Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()),
        FileMode.CreateNew,
        FileAccess.ReadWrite,
        FileShare.None,
        BufferSize,
        FileOptions.DeleteOnClose);

    /// <summary>Stores whether the job was ended or given up.</summary>
    private bool _isFinished;

    /// <summary>Initializes a new instance of the <see cref="IppJobWriter"/> class.</summary>
    /// <param name="queue">The queue the job belongs to.</param>
    /// <param name="jobIdentifier">The identifier CUPS gave the job.</param>
    internal IppJobWriter(IppPrintQueue queue, int jobIdentifier)
    {
        _queue = queue;
        JobIdentifier = jobIdentifier;
    }

    /// <inheritdoc/>
    public int JobIdentifier { get; }

    /// <inheritdoc/>
    public Stream SpoolStream => _spool;

    /// <summary>Does nothing: CUPS takes the document as a whole when the job ends.</summary>
    /// <param name="count">The number of bytes; not used.</param>
    public void Commit(int count)
    {
        // The whole document is sent by End.
    }

    /// <summary>Does nothing: CUPS counts the pages itself.</summary>
    /// <param name="action">The kind of part that was written; not used.</param>
    /// <param name="count">The number of parts; not used.</param>
    public void ReportProgress(PackagingAction action, int count)
    {
        // CUPS reports the pages of a job once it has processed the document.
    }

    /// <inheritdoc/>
    public void End()
    {
        _isFinished = true;
        _spool.Flush();
        _spool.Position = 0;
        _queue.SendDocument(JobIdentifier, _spool);
    }

    /// <inheritdoc/>
    public void Abort()
    {
        _isFinished = true;
        _queue.CancelIncomingJob(JobIdentifier);
    }

    /// <summary>Gives up a job that was neither ended nor given up, and removes the temporary file.</summary>
    public void Dispose()
    {
        try
        {
            if (!_isFinished)
            {
                Abort();
            }
        }
        finally
        {
            _spool.Dispose();
        }
    }
}
