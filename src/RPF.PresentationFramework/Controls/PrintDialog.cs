// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/PrintDialog.cs.
using System.Printing;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Printing;

namespace System.Windows.Controls;

/// <summary>Holds the printer, the print ticket and the page range of a print job, and prints visuals and documents with them.</summary>
/// <remarks>
/// On Windows the dialog is the print dialog of Windows, <c>PrintDlgEx</c>, with the settings of the printer driver. On macOS it is the
/// print panel of AppKit when the host installs a <see cref="RPF.Presentation.IPrintDialogService"/>. Everywhere else, and where the
/// platform dialog is not available, it is a dialog built from the controls of RPF: the user picks a printer, the pages and the copies,
/// and opens a page with the options the printer supports.
/// </remarks>
public class PrintDialog
{
    /// <summary>The default maximum page.</summary>
    private const uint DefaultMaxPage = 9999;

    /// <summary>The width of Letter media in device-independent units, which WPF assumes when nothing states the media size.</summary>
    private const double FallbackWidth = 816;

    /// <summary>The height of Letter media in device-independent units, which WPF assumes when nothing states the media size.</summary>
    private const double FallbackHeight = 1056;

    /// <summary>The message for a page limit that is assigned while the limit is zero.</summary>
    private const string ZeroNotAllowed = "Zero is not a valid value for this property.";

    /// <summary>Stores the print ticket; null until it is assigned or first asked for.</summary>
    private PrintTicket? _printTicket;

    /// <summary>Stores the width of the printable area.</summary>
    private double _printableAreaWidth;

    /// <summary>Stores the height of the printable area.</summary>
    private double _printableAreaHeight;

    /// <summary>Stores whether the width was read since the printable area was last computed.</summary>
    private bool _isPrintableAreaWidthUpdated;

    /// <summary>Stores whether the height was read since the printable area was last computed.</summary>
    private bool _isPrintableAreaHeightUpdated;

    /// <summary>Stores the range of pages. The dialog window stores its range unchecked, as in WPF.</summary>
    private PageRange _pageRange;

    /// <summary>Gets or sets the page range selection mode.</summary>
    public PageRangeSelection PageRangeSelection { get; set; } = PageRangeSelection.AllPages;

    /// <summary>Gets or sets the range of pages to print when <see cref="PageRangeSelection"/> is user-specified. A range given backwards is turned around.</summary>
    /// <exception cref="ArgumentException">A page is less than one.</exception>
    public PageRange PageRange
    {
        get => _pageRange;
        set
        {
            if (value.PageFrom <= 0 || value.PageTo <= 0)
            {
                throw new ArgumentException("Start and end pages of a page range must be greater than zero.", nameof(PageRange));
            }

            _pageRange = value.PageFrom > value.PageTo ? new(value.PageTo, value.PageFrom) : value;
        }
    }

    /// <summary>Gets or sets a value indicating whether the user page range option is enabled.</summary>
    public bool UserPageRangeEnabled { get; set; }

    /// <summary>Gets or sets a value indicating whether the selected pages option is enabled.</summary>
    public bool SelectedPagesEnabled { get; set; }

    /// <summary>Gets or sets a value indicating whether the current page option is enabled.</summary>
    public bool CurrentPageEnabled { get; set; }

    /// <summary>Gets or sets the lowest page number the user can select.</summary>
    /// <exception cref="ArgumentException">The limit is zero. As in WPF the check looks at the current limit, so zero can be assigned once and fails the next assignment.</exception>
    public uint MinPage
    {
        get;
        set
        {
            if (field == 0)
            {
                throw new ArgumentException(ZeroNotAllowed);
            }

            field = value;
        }
    }
    = 1;

    /// <summary>Gets or sets the highest page number the user can select.</summary>
    /// <exception cref="ArgumentException">The limit is zero. As in WPF the check looks at the current limit, so zero can be assigned once and fails the next assignment.</exception>
    public uint MaxPage
    {
        get;
        set
        {
            if (field == 0)
            {
                throw new ArgumentException(ZeroNotAllowed);
            }

            field = value;
        }
    }
    = DefaultMaxPage;

    /// <summary>Gets or sets the print queue the dialog prints to. Until one is assigned it is the default print queue of this machine; null when there is none.</summary>
    public PrintQueue? PrintQueue
    {
        get => field ??= AcquireDefaultPrintQueue();
        set;
    }

    /// <summary>Gets or sets the print ticket. Until one is assigned it is the print ticket of the user for <see cref="PrintQueue"/>, else the defaults of the queue, else an empty ticket.</summary>
    public PrintTicket PrintTicket
    {
        get => _printTicket ??= AcquireDefaultPrintTicket(PrintQueue);
        set => _printTicket = value;
    }

    /// <summary>Gets the width of the page in device-independent units, for the media size and orientation of the print ticket.</summary>
    /// <exception cref="PrintQueueException">The printer cannot be asked.</exception>
    public double PrintableAreaWidth
    {
        get
        {
            // The size is computed again on every read of the width that does not follow a read of the height.
            if (!_isPrintableAreaHeightUpdated)
            {
                _isPrintableAreaWidthUpdated = true;
                UpdatePrintableAreaSize();
            }

            return _printableAreaWidth;
        }
    }

    /// <summary>Gets the height of the page in device-independent units, for the media size and orientation of the print ticket.</summary>
    /// <exception cref="PrintQueueException">The printer cannot be asked.</exception>
    public double PrintableAreaHeight
    {
        get
        {
            // The size is computed again on every read of the height that does not follow a read of the width.
            if (!_isPrintableAreaWidthUpdated)
            {
                _isPrintableAreaHeightUpdated = true;
                UpdatePrintableAreaSize();
            }

            return _printableAreaHeight;
        }
    }

    /// <summary>Gets or sets the backend that shows the dialog instead of the one of the platform; null for the one of the platform.</summary>
    internal IPrintDialogBackend? Backend { get; set; }

    /// <summary>Shows the dialog and waits until the user ends it. When the user prints or applies, the print queue, the print ticket and the page choices become those of the user.</summary>
    /// <returns>True when the user chose to print; false when the user canceled, also after applying.</returns>
    public bool? ShowDialog()
    {
        var minPage = Math.Max(1, Math.Min(MinPage, MaxPage));
        var maxPage = Math.Max(minPage, Math.Max(MinPage, MaxPage));
        var settings = new PrintDialogSettings
        {
            PrintTicket = _printTicket,
            PrintQueue = PrintQueue,
            MinPage = minPage,
            MaxPage = maxPage,
            PageRangeEnabled = UserPageRangeEnabled,
            SelectedPagesEnabled = SelectedPagesEnabled,
            CurrentPageEnabled = CurrentPageEnabled,
            PageRange = new(Math.Max((int)minPage, _pageRange.PageFrom), Math.Min((int)maxPage, _pageRange.PageTo)),
            PageRangeSelection = PageRangeSelection,
        };
        var result = PrintDialogBackends.Show(settings, Backend);
        if (result == PrintDialogResult.Cancel)
        {
            return false;
        }

        _printTicket = settings.PrintTicket;
        PrintQueue = settings.PrintQueue;
        _pageRange = settings.PageRange;
        PageRangeSelection = settings.PageRangeSelection;
        return result == PrintDialogResult.Print;
    }

    /// <summary>Prints a visual as a one-page job on <see cref="PrintQueue"/> with <see cref="PrintTicket"/>.</summary>
    /// <param name="visual">The visual to print.</param>
    /// <param name="description">The name of the job.</param>
    /// <exception cref="ArgumentNullException">The visual is null, or there is no print queue to print to.</exception>
    /// <exception cref="NotSupportedException">Only the first-stage System.Printing assembly is loaded.</exception>
    public void PrintVisual(Visual visual, string description)
    {
        ArgumentNullException.ThrowIfNull(visual);
        PickPrintingEnvironment().PrintVisual(visual, _printTicket, description);
        ResetPrintableArea();
    }

    /// <summary>Prints the pages of a paginator as one job on <see cref="PrintQueue"/> with <see cref="PrintTicket"/>.</summary>
    /// <param name="documentPaginator">The paginator that supplies the pages.</param>
    /// <param name="description">The name of the job.</param>
    /// <exception cref="ArgumentNullException">The paginator is null, or there is no print queue to print to.</exception>
    /// <exception cref="NotSupportedException">Only the first-stage System.Printing assembly is loaded.</exception>
    public void PrintDocument(DocumentPaginator documentPaginator, string description)
    {
        ArgumentNullException.ThrowIfNull(documentPaginator);
        PickPrintingEnvironment().PrintDocument(documentPaginator, _printTicket, description);
        ResetPrintableArea();
    }

    /// <summary>Gets the default print queue of this machine.</summary>
    /// <returns>The queue; null when the machine has none or the print system refuses.</returns>
    private static PrintQueue? AcquireDefaultPrintQueue()
    {
        try
        {
            // The queue keeps using the server, so the server is not disposed here.
            return new LocalPrintServer().DefaultPrintQueue;
        }
        catch (PrintSystemException)
        {
            return null;
        }
    }

    /// <summary>Gets the print ticket a queue starts a job with.</summary>
    /// <param name="printQueue">The queue; may be null.</param>
    /// <returns>The print ticket of the user, else the defaults of the queue, else an empty ticket.</returns>
    private static PrintTicket AcquireDefaultPrintTicket(PrintQueue? printQueue)
    {
        try
        {
            return printQueue?.UserPrintTicket ?? printQueue?.DefaultPrintTicket ?? new PrintTicket();
        }
        catch (PrintSystemException)
        {
            return new();
        }
    }

    /// <summary>Makes sure the queue and the print ticket are chosen, and returns the queue to print to.</summary>
    /// <returns>The queue.</returns>
    /// <exception cref="ArgumentNullException">There is no print queue; WPF reports this with the parameter name of its writer.</exception>
    private PrintQueue PickPrintingEnvironment()
    {
        var printQueue = PrintQueue;
        _ = PrintTicket;
        return printQueue ?? throw new ArgumentNullException(nameof(printQueue));
    }

    /// <summary>Forgets the printable area, which is computed again when it is next read.</summary>
    private void ResetPrintableArea()
    {
        _printableAreaWidth = 0;
        _printableAreaHeight = 0;
        _isPrintableAreaWidthUpdated = false;
        _isPrintableAreaHeightUpdated = false;
    }

    /// <summary>Computes the size of the page: what the printer reports for the print ticket, else the media size of the ticket turned by its orientation, else Letter.</summary>
    private void UpdatePrintableAreaSize()
    {
        var printQueue = PrintQueue;
        var printTicket = PrintTicket;
        if (printQueue?.GetPrintCapabilities(printTicket) is { OrientedPageMediaWidth: { } width, OrientedPageMediaHeight: { } height })
        {
            _printableAreaWidth = width;
            _printableAreaHeight = height;
            return;
        }

        var hasSize = printTicket.PageMediaSize is { Width: not null, Height: not null };
        _printableAreaWidth = hasSize ? printTicket.PageMediaSize!.Width!.Value : FallbackWidth;
        _printableAreaHeight = hasSize ? printTicket.PageMediaSize!.Height!.Value : FallbackHeight;
        if (printTicket.PageOrientation is not (PageOrientation.Landscape or PageOrientation.ReverseLandscape))
        {
            return;
        }

        (_printableAreaWidth, _printableAreaHeight) = (_printableAreaHeight, _printableAreaWidth);
    }
}
