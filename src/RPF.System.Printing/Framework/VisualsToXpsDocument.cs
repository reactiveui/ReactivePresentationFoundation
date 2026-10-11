// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/XPSDocumentWriter.cpp.
using System.Diagnostics.CodeAnalysis;
using System.Printing;
using System.Windows.Documents.Serialization;
using System.Windows.Media;
using System.Windows.Xps.Serialization;

namespace System.Windows.Xps;

#nullable disable annotations

/// <summary>Writes a batch of visuals as the pages of one document. Every write must be of one kind: at once, or in the background.</summary>
[SuppressMessage("Naming", "RCS1047", Justification = "WPF declares these event-based asynchronous members with the Async suffix.")]
[SuppressMessage("Naming", "SST1321", Justification = "WPF declares these event-based asynchronous members with the Async suffix.")]
[SuppressMessage("Naming", "CA1725", Justification = "WPF declares these parameter names, which differ from the names in SerializerWriterCollator.")]
[SuppressMessage("Naming", "SST1318", Justification = "WPF declares these parameter names, which differ from the names in SerializerWriterCollator.")]
public class VisualsToXpsDocument : SerializerWriterCollator
{
    /// <summary>The writer that created the collator, whose events report the batch.</summary>
    private readonly XpsDocumentWriter _writer;

    /// <summary>The print ticket of the sequence, or null.</summary>
    private readonly PrintTicket _documentSequencePrintTicket;

    /// <summary>The print ticket of the document, or null.</summary>
    private readonly PrintTicket _documentPrintTicket;

    /// <summary>The print tickets of the pages, by the position of the visual in the batch.</summary>
    private readonly Dictionary<int, PrintTicket> _pagePrintTickets = [];

    /// <summary>Stores the manager that serializes the batch.</summary>
    private XpsSerializationManager _manager;

    /// <summary>Stores how the batch is written.</summary>
    private CollatorState _state;

    /// <summary>Stores the state the caller passed to a background write.</summary>
    private object _userState;

    /// <summary>Stores the number of visuals written so far.</summary>
    private int _visualCount;

    /// <summary>Stores the position of the next page a print ticket is asked for.</summary>
    private int _pageSequence = 1;

    /// <summary>Initializes a new instance of the <see cref="VisualsToXpsDocument"/> class.</summary>
    /// <param name="writer">The writer that created the collator.</param>
    /// <param name="documentSequencePrintTicket">The print ticket of the sequence, or null.</param>
    /// <param name="documentPrintTicket">The print ticket of the document, or null.</param>
    internal VisualsToXpsDocument(XpsDocumentWriter writer, PrintTicket documentSequencePrintTicket, PrintTicket documentPrintTicket)
    {
        _writer = writer;
        _documentSequencePrintTicket = documentSequencePrintTicket;
        _documentPrintTicket = documentPrintTicket;
    }

    /// <summary>How a batch is written.</summary>
    private enum CollatorState
    {
        /// <summary>Nothing was written yet.</summary>
        Uninitialized,

        /// <summary>The visuals are written at once.</summary>
        Sync,

        /// <summary>The visuals are written in the background.</summary>
        Async,

        /// <summary>The batch has ended.</summary>
        Done,

        /// <summary>The batch was canceled.</summary>
        Cancelled,
    }

    /// <summary>Starts the batch. Nothing needs to be done.</summary>
    public override void BeginBatchWrite() => _writer.VerifyAccess();

    /// <summary>Cancels a batch that is written at once.</summary>
    /// <exception cref="XpsWriterException">The batch has ended, or it is written in the background.</exception>
    public override void Cancel()
    {
        _writer.VerifyAccess();
        ThrowIfDone();
        if (_state == CollatorState.Async)
        {
            throw new XpsWriterException(XpsWriterMessages.BatchSync);
        }

        if (_state != CollatorState.Sync)
        {
            return;
        }

        _state = CollatorState.Cancelled;
    }

    /// <summary>Cancels a batch that is written in the background.</summary>
    /// <exception cref="XpsWriterException">The batch has ended, or it is written at once.</exception>
    public override void CancelAsync()
    {
        _writer.VerifyAccess();
        ThrowIfDone();
        if (_state == CollatorState.Sync)
        {
            throw new XpsWriterException(XpsWriterMessages.BatchSync);
        }

        if (_state != CollatorState.Async)
        {
            return;
        }

        (_manager as XpsSerializationManagerAsync)?.CancelAsync();
        _state = CollatorState.Cancelled;
    }

    /// <summary>Completes the document and the sequence of the batch.</summary>
    /// <exception cref="XpsWriterException">Nothing was written.</exception>
    public override void EndBatchWrite()
    {
        _writer.VerifyAccess();
        var manager = _manager;
        _state = CollatorState.Done;
        _manager = null;
        try
        {
            if (manager is null)
            {
                throw new XpsWriterException(XpsWriterMessages.WriteNotCalledEndBatchWrite);
            }

            manager.Commit();
        }
        finally
        {
            _writer.EndBatch(manager);
        }
    }

    /// <summary>Writes a visual as the next page.</summary>
    /// <param name="visual">The visual.</param>
    /// <exception cref="XpsWriterException">The batch has ended, or it is written in the background.</exception>
    public override void Write(Visual visual) => WriteVisual(visual, false, null, false);

    /// <summary>Writes a visual as the next page with a print ticket.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket of the page, or null.</param>
    /// <exception cref="XpsWriterException">The batch has ended, or it is written in the background.</exception>
    public override void Write(Visual visual, PrintTicket printTicket) => WriteVisual(visual, false, printTicket, true);

    /// <summary>Writes a visual as the next page in the background.</summary>
    /// <param name="visual">The visual.</param>
    /// <exception cref="XpsWriterException">The batch has ended, or it is written at once.</exception>
    public override void WriteAsync(Visual visual) => WriteVisual(visual, true, null, false);

    /// <summary>Writes a visual as the next page in the background.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="userSuppliedState">The state the events report.</param>
    /// <exception cref="XpsWriterException">The batch has ended, or it is written at once.</exception>
    public override void WriteAsync(Visual visual, object userSuppliedState)
    {
        _userState = userSuppliedState;
        WriteAsync(visual);
    }

    /// <summary>Writes a visual as the next page with a print ticket in the background.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket of the page, or null.</param>
    /// <exception cref="XpsWriterException">The batch has ended, or it is written at once.</exception>
    public override void WriteAsync(Visual visual, PrintTicket printTicket) => WriteVisual(visual, true, printTicket, true);

    /// <summary>Writes a visual as the next page with a print ticket in the background.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket of the page, or null.</param>
    /// <param name="userSuppliedState">The state the events report.</param>
    /// <exception cref="XpsWriterException">The batch has ended, or it is written at once.</exception>
    public override void WriteAsync(Visual visual, PrintTicket printTicket, object userSuppliedState)
    {
        _userState = userSuppliedState;
        WriteAsync(visual, printTicket);
    }

    /// <summary>Fails when the batch has ended or was canceled.</summary>
    /// <exception cref="XpsWriterException">The batch accepts nothing more.</exception>
    private void ThrowIfDone()
    {
        if (_state is not (CollatorState.Done or CollatorState.Cancelled))
        {
            return;
        }

        throw new XpsWriterException(XpsWriterMessages.BatchDoneWriting);
    }

    /// <summary>Writes a visual as the next page.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="isAsync">Whether the visual is written in the background.</param>
    /// <param name="printTicket">The print ticket of the page, or null.</param>
    /// <param name="hasPrintTicket">Whether the caller passed a print ticket, which then also answers the request for the page.</param>
    private void WriteVisual(Visual visual, bool isAsync, PrintTicket printTicket, bool hasPrintTicket)
    {
        _writer.VerifyAccess();
        _visualCount++;
        if (_state == CollatorState.Uninitialized)
        {
            _manager = _writer.CreateBatchManager(isAsync, _userState, _documentSequencePrintTicket);
            _manager.XpsSerializationPrintTicketRequired += ForwardUserPrintTicket;
            _state = isAsync ? CollatorState.Async : CollatorState.Sync;
        }

        if (hasPrintTicket)
        {
            _pagePrintTickets[_visualCount] = printTicket;
        }

        ThrowIfDone();
        if (isAsync != (_state == CollatorState.Async))
        {
            throw new XpsWriterException(isAsync ? XpsWriterMessages.BatchSync : XpsWriterMessages.BatchAsync);
        }

        try
        {
            _manager.SaveAsXaml(visual);
        }
        catch (PrintingCanceledException canceled) when (!isAsync)
        {
            _writer.OnWritingCanceled(this, canceled);
        }
    }

    /// <summary>Supplies the print ticket of a part: the one the collator holds for it, else what the print ticket event of the writer gives.</summary>
    /// <param name="sender">The manager.</param>
    /// <param name="e">The request.</param>
    private void ForwardUserPrintTicket(object sender, XpsSerializationPrintTicketRequiredEventArgs e)
    {
        var isPage = e.PrintTicketLevel == PrintTicketLevel.FixedPagePrintTicket;
        var forward = new WritingPrintTicketRequiredEventArgs(e.PrintTicketLevel, isPage ? _pageSequence : 1)
        {
            CurrentPrintTicket = e.PrintTicketLevel switch
            {
                PrintTicketLevel.FixedDocumentSequencePrintTicket => _documentSequencePrintTicket,
                PrintTicketLevel.FixedDocumentPrintTicket => _documentPrintTicket,
                PrintTicketLevel.FixedPagePrintTicket => _pagePrintTickets.GetValueOrDefault(_pageSequence),
                _ => null,
            },
        };
        if (forward.CurrentPrintTicket is null)
        {
            _writer.raise_WritingPrintTicketRequired(this, forward);
        }

        e.PrintTicket = forward.CurrentPrintTicket;
        _pageSequence += isPage ? 1 : 0;
    }
}
