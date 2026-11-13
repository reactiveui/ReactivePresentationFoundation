// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Printing;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;

namespace System.Windows.Xps;

#nullable disable annotations

/// <summary>Writes into a print queue: every write is a print job whose document is an XPS package.</summary>
internal sealed class PrintQueueDestination : IXpsWriterDestination
{
    /// <summary>The name WPF gives a job whose settings have no description.</summary>
    private const string DefaultJobName = "Xps Document";

    /// <summary>The number of pages after which WPF writes the font subsets of a print job.</summary>
    private const int FontSubsetPageCount = 4;

    /// <summary>The queue.</summary>
    private readonly PrintQueue _queue;

    /// <summary>Stores what ends the write in progress; null when no write is in progress.</summary>
    private Action<bool> _endWrite;

    /// <summary>Initializes a new instance of the <see cref="PrintQueueDestination"/> class.</summary>
    /// <param name="queue">The queue.</param>
    internal PrintQueueDestination(PrintQueue queue) => _queue = queue;

    /// <inheritdoc/>
    public int JobIdentifier { get; private set; }

    /// <inheritdoc/>
    public XpsSerializationManager CreateManager(bool isBatch, bool isAsync, PrintTicket jobPrintTicket)
    {
        _queue.IsPrintingCancelled = false;
        var stream = new PrintQueueStream(_queue, _queue.CurrentJobSettings.Description ?? DefaultJobName, false, jobPrintTicket);
        JobIdentifier = stream.JobIdentifier;
        var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var document = new XpsDocument(package);
        _endWrite = abort => End(stream, package, document, abort);
        var policy = new XpsPackagingPolicy(document, PackageInterleavingOrder.ResourceFirst);
        policy.PackagingProgressEvent += stream.HandlePackagingProgressEvent;
        var manager = isAsync ? new XpsSerializationManagerAsync(policy, isBatch) : new XpsSerializationManager(policy, isBatch);
        manager.SetFontSubsettingPolicy(FontSubsetterCommitPolicies.CommitPerPage);
        manager.SetFontSubsettingCountPolicy(FontSubsetPageCount);
        return manager;
    }

    /// <inheritdoc/>
    public void EndWrite(bool abort)
    {
        var end = _endWrite;
        _endWrite = null;
        end?.Invoke(abort);
    }

    /// <summary>Adds the file to the queue as a job that is copied to the printer as it is.</summary>
    /// <param name="documentPath">The path of the XPS file.</param>
    public void PassOn(string documentPath)
    {
        using var job = _queue.AddJob(_queue.CurrentJobSettings.Description, documentPath, true);
        JobIdentifier = job.JobIdentifier;
    }

    /// <summary>Closes the package of a write and ends or cancels its print job.</summary>
    /// <param name="stream">The stream of the job.</param>
    /// <param name="package">The package written to the stream.</param>
    /// <param name="document">The XPS document in the package.</param>
    /// <param name="abort">True to cancel the job.</param>
    private static void End(PrintQueueStream stream, Package package, XpsDocument document, bool abort)
    {
        if (abort)
        {
            stream.Abort();
        }

        try
        {
            document.Close();
        }
        finally
        {
            try
            {
                package.Close();
            }
            finally
            {
                stream.Close();
            }
        }
    }
}
