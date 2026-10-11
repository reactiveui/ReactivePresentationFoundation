// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/DocumentViewerBase.cs.
using System.Printing;
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>
/// A print job of a document viewer: the user chose a print queue and a print ticket in the print dialog, and the document is written to the
/// queue in the background.
/// </summary>
internal sealed class DocumentPrintJob
{
    /// <summary>Stores the document.</summary>
    private readonly IDocumentPaginatorSource _document;

    /// <summary>Stores the print queue the user chose.</summary>
    private readonly PrintQueue _queue;

    /// <summary>Stores the print ticket the user chose.</summary>
    private readonly PrintTicket _ticket;

    /// <summary>Stores the action that cancels the job, once it is started.</summary>
    private Action? _cancel;

    /// <summary>Stores whether the job has ended.</summary>
    private bool _ended;

    /// <summary>Initializes a new instance of the <see cref="DocumentPrintJob"/> class.</summary>
    /// <param name="document">The document.</param>
    /// <param name="queue">The print queue.</param>
    /// <param name="ticket">The print ticket.</param>
    /// <param name="imageableArea">The size of the page and the area of it the printer can print on.</param>
    private DocumentPrintJob(IDocumentPaginatorSource document, PrintQueue queue, PrintTicket ticket, PrintDocumentImageableArea imageableArea)
    {
        _document = document;
        _queue = queue;
        _ticket = ticket;
        ImageableArea = imageableArea;
    }

    /// <summary>Gets the size of the page and the area of it the printer can print on.</summary>
    internal PrintDocumentImageableArea ImageableArea { get; }

    /// <summary>Shows the print dialog.</summary>
    /// <param name="document">The document to print.</param>
    /// <returns>The job, which is not started; null when the user canceled the dialog.</returns>
    internal static DocumentPrintJob? ShowDialog(IDocumentPaginatorSource document)
    {
        var dialog = new PrintDialog();
        return dialog.ShowDialog() == true && dialog.PrintQueue is { } queue
            ? new(document, queue, dialog.PrintTicket, CalculateImageableArea(dialog, queue))
            : null;
    }

    /// <summary>Starts writing the document to the print queue.</summary>
    /// <param name="finished">Called once when the job has ended: true when it was canceled.</param>
    internal void Start(Action<bool> finished) =>
        _cancel = _queue.BeginPrintDocument(
            _document,
            _ticket,
            null!,
            canceled =>
            {
                if (_ended)
                {
                    return;
                }

                _ended = true;
                finished(canceled);
            });

    /// <summary>Cancels the job if it is under way.</summary>
    internal void Cancel()
    {
        if (_ended || _cancel is not { } cancel)
        {
            return;
        }

        _cancel = null;
        cancel();
    }

    /// <summary>Describes the page of a dialog the user ended with print: its size, and the area the chosen printer can print on.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="queue">The print queue the user chose.</param>
    /// <returns>The area. A printer that reports no printable area is taken to print on the whole page.</returns>
    private static PrintDocumentImageableArea CalculateImageableArea(PrintDialog dialog, PrintQueue queue)
    {
        var area = new PrintDocumentImageableArea { MediaSizeWidth = dialog.PrintableAreaWidth, MediaSizeHeight = dialog.PrintableAreaHeight };
        if (queue.GetPrintCapabilities(dialog.PrintTicket).PageImageableArea is { } imageable)
        {
            area.OriginWidth = imageable.OriginWidth;
            area.OriginHeight = imageable.OriginHeight;
            area.ExtentWidth = imageable.ExtentWidth;
            area.ExtentHeight = imageable.ExtentHeight;
            return area;
        }

        area.ExtentWidth = area.MediaSizeWidth;
        area.ExtentHeight = area.MediaSizeHeight;
        return area;
    }
}
