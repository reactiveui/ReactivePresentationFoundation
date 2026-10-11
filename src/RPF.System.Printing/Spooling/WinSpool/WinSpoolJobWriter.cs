// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Xps.Packaging;

namespace System.Printing.Spooling.WinSpool;

/// <summary>
/// Collects the XPS document of a print job and hands it to the Windows spooler when the job ends. The spooler has the job from the
/// start, so the job has its identifier at once; the document is collected in a file first because an XPS package is not written
/// front to back.
/// </summary>
internal sealed class WinSpoolJobWriter : IPrintSpoolerJobWriter
{
    /// <summary>The number of bytes handed to the spooler at a time.</summary>
    private const int BufferSize = 81_920;

    /// <summary>Stores the document at the spooler.</summary>
    private readonly IWinSpoolDocument _document;

    /// <summary>Stores the file the document is collected in.</summary>
    private readonly FileStream _spool = new(
        Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()),
        FileMode.CreateNew,
        FileAccess.ReadWrite,
        FileShare.None,
        BufferSize,
        FileOptions.DeleteOnClose);

    /// <summary>Stores whether the job was ended or given up.</summary>
    private bool _isFinished;

    /// <summary>Initializes a new instance of the <see cref="WinSpoolJobWriter"/> class.</summary>
    /// <param name="document">The document at the spooler.</param>
    internal WinSpoolJobWriter(IWinSpoolDocument document) => _document = document;

    /// <inheritdoc/>
    public int JobIdentifier => _document.JobIdentifier;

    /// <inheritdoc/>
    public Stream SpoolStream => _spool;

    /// <inheritdoc/>
    public void Commit(int count)
    {
        // The whole document is handed over by End.
    }

    /// <inheritdoc/>
    public void ReportProgress(PackagingAction action, int count)
    {
        // The spooler counts the pages itself while it prints the document.
    }

    /// <inheritdoc/>
    public void End()
    {
        _isFinished = true;
        _spool.Flush();
        _spool.Position = 0;
        var buffer = new byte[BufferSize];
        int read;
        while ((read = _spool.Read(buffer, 0, buffer.Length)) > 0)
        {
            _document.Write(buffer.AsSpan(0, read));
        }

        _document.End();
    }

    /// <inheritdoc/>
    public void Abort()
    {
        _isFinished = true;
        _document.Abort();
    }

    /// <inheritdoc/>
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
            try
            {
                _document.Dispose();
            }
            finally
            {
                _spool.Dispose();
            }
        }
    }
}
