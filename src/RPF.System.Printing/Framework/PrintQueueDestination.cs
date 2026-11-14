// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Printing;
using System.Printing.Spooling;
using System.Windows.Media;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;

namespace System.Windows.Xps;

#nullable disable annotations

/// <summary>
/// Writes into a print queue: every write is a print job. Its document is an XPS package for a queue that takes XPS. For any other queue
/// the pages are drawn into a PDF document when the rendering host registered a writer for one; without a writer the queue gets XPS.
/// </summary>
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
        return CreatePageWriter(stream) is { } writer
            ? CreatePageManager(stream, writer, isBatch, isAsync)
            : CreatePackageManager(stream, isBatch, isAsync);
    }

    /// <inheritdoc/>
    public void EndWrite(bool abort)
    {
        var end = _endWrite;
        _endWrite = null;
        end?.Invoke(abort);
    }

    /// <summary>Adds the file to the queue as a job. A queue that takes XPS gets the file as it is; for any other queue the pages of the file are drawn.</summary>
    /// <param name="documentPath">The path of the XPS file.</param>
    public void PassOn(string documentPath)
    {
        var isCopied = _queue.TakesXpsDocuments || ImageServices.VisualDocumentWriterFactory is null;
        using var job = _queue.AddJob(_queue.CurrentJobSettings.Description, documentPath, isCopied);
        JobIdentifier = job.JobIdentifier;
    }

    /// <summary>Ends a write of drawn pages: completes or gives up the document and ends or cancels its print job.</summary>
    /// <param name="stream">The stream of the job.</param>
    /// <param name="writer">The writer of the document.</param>
    /// <param name="abort">True to cancel the job.</param>
    private static void EndPages(PrintQueueStream stream, IVisualDocumentWriter writer, bool abort)
    {
        try
        {
            if (abort)
            {
                stream.Abort();
            }
            else
            {
                writer.Close();
            }
        }
        finally
        {
            try
            {
                writer.Dispose();
            }
            finally
            {
                stream.Close();
            }
        }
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

    /// <summary>Creates the writer of the document the queue wants its pages in.</summary>
    /// <param name="stream">The stream of the print job.</param>
    /// <returns>The writer; null when the queue takes the XPS package of the print system, or no writer for its document is available.</returns>
    private IVisualDocumentWriter CreatePageWriter(PrintQueueStream stream)
    {
        if (ImageServices.VisualDocumentWriterFactory is not { } factory)
        {
            return null;
        }

        var format = _queue.PageDocumentFormat;
        if (format == PrintPageDocumentFormat.Pdf)
        {
            return factory.CreatePdf(stream);
        }

        return format == PrintPageDocumentFormat.Xps ? factory.CreateXps(stream) : null;
    }

    /// <summary>Creates the manager that draws the pages of a write into the document of the job.</summary>
    /// <param name="stream">The stream of the job.</param>
    /// <param name="writer">The writer of the document.</param>
    /// <param name="isBatch">Whether a batch of visuals is written.</param>
    /// <param name="isAsync">Whether the write runs in the background.</param>
    /// <returns>The manager.</returns>
    private XpsSerializationManager CreatePageManager(PrintQueueStream stream, IVisualDocumentWriter writer, bool isBatch, bool isAsync)
    {
        _endWrite = abort => EndPages(stream, writer, abort);
        var sink = new PrintQueuePageSink(stream, writer);
        return isAsync ? new XpsSerializationManagerAsync(sink, isBatch) : new XpsSerializationManager(sink, isBatch);
    }

    /// <summary>Creates the manager that writes an XPS package into the stream of the job.</summary>
    /// <param name="stream">The stream of the job.</param>
    /// <param name="isBatch">Whether a batch of visuals is written.</param>
    /// <param name="isAsync">Whether the write runs in the background.</param>
    /// <returns>The manager.</returns>
    private XpsSerializationManager CreatePackageManager(PrintQueueStream stream, bool isBatch, bool isAsync)
    {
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
}
