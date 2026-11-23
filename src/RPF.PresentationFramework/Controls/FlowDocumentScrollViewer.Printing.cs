// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/FlowDocumentScrollViewer.cs.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Printing of <see cref="FlowDocumentScrollViewer"/>.</summary>
public partial class FlowDocumentScrollViewer
{
    /// <summary>Stores the state of the document that is changed while it is printed, or null when no job is under way.</summary>
    private FlowDocumentPrintingState? _printingState;

    /// <summary>Gets a value indicating whether a print job is under way.</summary>
    internal bool IsPrinting => _printingState is not null;

    /// <summary>Called when a print job completed.</summary>
    protected virtual void OnPrintCompleted() => ClearPrintingState();

    /// <summary>
    /// Handles the Print command: shows the print dialog and prints the document on the page of the printer. The page size, the page padding and
    /// the column width of the document are changed for the job and restored when it ends, and selection is disabled meanwhile.
    /// </summary>
    protected virtual void OnPrintCommand()
    {
        // Only one print job is allowed.
        if (_printingState is not null || Document is not { } document)
        {
            return;
        }

        if (DocumentPrintJob.ShowDialog(document) is not { } job)
        {
            return;
        }

        var wasSelectionEnabled = IsSelectionEnabled;
        _printingState = new(job, document, wasSelectionEnabled);
        CommandManager.InvalidateRequerySuggested();
        CommandManager.AddPreviewCanExecuteHandler(_host, HandlePreviewCanExecute);
        if (wasSelectionEnabled)
        {
            SetCurrentValue(IsSelectionEnabledProperty, false);
        }

        try
        {
            _printingState.ApplyPrinterPage(document, true);
            job.Start(HandlePrintFinished);
        }
        catch
        {
            ClearPrintingState();
            throw;
        }
    }

    /// <summary>Handles the CancelPrint command: cancels the print job that is under way.</summary>
    protected virtual void OnCancelPrintCommand() => _printingState?.Job.Cancel();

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

    /// <summary>Gives the document its own page again, enables selection if it was enabled, and makes the commands available again.</summary>
    private void ClearPrintingState()
    {
        if (_printingState is not { } state)
        {
            return;
        }

        _printingState = null;
        CommandManager.RemovePreviewCanExecuteHandler(_host, HandlePreviewCanExecute);
        if (state.IsSelectionEnabled)
        {
            SetCurrentValue(IsSelectionEnabledProperty, true);
        }

        if (Document is { } document)
        {
            state.Restore(document, true);
        }

        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Disables the commands of the text host while a job is printing.</summary>
    /// <param name="target">The text host.</param>
    /// <param name="args">The event data.</param>
    private void HandlePreviewCanExecute(object target, CanExecuteRoutedEventArgs args)
    {
        if (_printingState is null)
        {
            return;
        }

        args.CanExecute = false;
        args.Handled = true;
    }
}
