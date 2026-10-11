// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/SinglePageViewer.cs.
using System.Windows.Documents;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Printing of <see cref="FlowDocumentPageViewer"/>.</summary>
public partial class FlowDocumentPageViewer
{
    /// <summary>Stores the state of the flow document that is changed while it is printed, or null when no job is under way.</summary>
    private FlowDocumentPrintingState? _printingState;

    /// <inheritdoc/>
    internal override bool IsPrintInProgress => _printingState is not null || base.IsPrintInProgress;

    /// <summary>Called when a print job completed.</summary>
    protected virtual void OnPrintCompleted() => ClearPrintingState();

    /// <summary>
    /// Handles the Print command. A flow document is printed on the page of the printer: its page size and padding are changed for the job and
    /// restored when it ends. Other documents are printed as they are.
    /// </summary>
    protected override void OnPrintCommand()
    {
        // Only one print job is allowed.
        if (_printingState is not null)
        {
            return;
        }

        if (Document is not FlowDocument document)
        {
            base.OnPrintCommand();
            return;
        }

        if (DocumentPrintJob.ShowDialog(document) is not { } job)
        {
            return;
        }

        _printingState = new(job, document, false);
        SelectionController.SetPrinting(true);
        CommandManager.InvalidateRequerySuggested();
        CommandManager.AddPreviewCanExecuteHandler(this, HandlePreviewCanExecute);
        try
        {
            _printingState.ApplyPrinterPage(document, false);
            job.Start(HandlePrintFinished);
        }
        catch
        {
            ClearPrintingState();
            throw;
        }
    }

    /// <summary>Handles the CancelPrint command.</summary>
    protected override void OnCancelPrintCommand()
    {
        if (_printingState is null)
        {
            base.OnCancelPrintCommand();
            return;
        }

        _printingState.Job.Cancel();
    }

    /// <summary>Ends the print operation when its job has ended.</summary>
    /// <param name="canceled">Whether the job was canceled.</param>
    private void HandlePrintFinished(bool canceled)
    {
        if (canceled)
        {
            ClearPrintingState();
            return;
        }

        OnPrintCompleted();
    }

    /// <summary>Gives the document its own page again and makes the commands available again.</summary>
    private void ClearPrintingState()
    {
        if (_printingState is not { } state)
        {
            return;
        }

        _printingState = null;
        SelectionController.SetPrinting(false);
        CommandManager.RemovePreviewCanExecuteHandler(this, HandlePreviewCanExecute);
        if (Document is FlowDocument document)
        {
            state.Restore(document, false);
        }

        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Disables every command but CancelPrint while a job is printing.</summary>
    /// <param name="target">The viewer.</param>
    /// <param name="args">The event data.</param>
    private void HandlePreviewCanExecute(object target, CanExecuteRoutedEventArgs args)
    {
        if (_printingState is null || args.Command == ApplicationCommands.CancelPrint)
        {
            return;
        }

        args.CanExecute = false;
        args.Handled = true;
    }
}
