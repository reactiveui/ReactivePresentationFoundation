// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Xps.Packaging;

namespace System.Printing.Spooling;

/// <summary>Writes a print job of a <see cref="MemoryPrintSpooler"/>.</summary>
internal sealed class MemoryPrintJobWriter : IPrintSpoolerJobWriter
{
    /// <summary>The jobs of the queue the job belongs to.</summary>
    private readonly MemoryPrintJobList _jobs;

    /// <summary>The job.</summary>
    private readonly MemoryPrintJob _job;

    /// <summary>Stores whether the job was ended or given up.</summary>
    private bool _isFinished;

    /// <summary>Initializes a new instance of the <see cref="MemoryPrintJobWriter"/> class.</summary>
    /// <param name="jobs">The jobs of the queue the job belongs to.</param>
    /// <param name="job">The job.</param>
    internal MemoryPrintJobWriter(MemoryPrintJobList jobs, MemoryPrintJob job)
    {
        _jobs = jobs;
        _job = job;
    }

    /// <inheritdoc/>
    public int JobIdentifier => _job.Identifier;

    /// <inheritdoc/>
    public Stream SpoolStream => _job.Data;

    /// <inheritdoc/>
    public void Commit(int count) => _jobs.Commit(_job, count);

    /// <inheritdoc/>
    public void ReportProgress(PackagingAction action, int count) => _jobs.ReportProgress(_job, action, count);

    /// <inheritdoc/>
    public void End()
    {
        _isFinished = true;
        _jobs.End(_job);
    }

    /// <inheritdoc/>
    public void Abort()
    {
        _isFinished = true;
        _jobs.Remove(_job);
    }

    /// <summary>Gives up a job that was neither ended nor given up.</summary>
    public void Dispose()
    {
        if (_isFinished)
        {
            return;
        }

        Abort();
    }
}
