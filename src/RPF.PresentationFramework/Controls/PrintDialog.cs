// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Printing;
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Provides a standard print dialog and printing entry points.</summary>
/// <remarks>
/// RPF has no print spooler yet, so <see cref="ShowDialog"/> never shows UI and returns false, <see cref="PrintQueue"/> is
/// null until a queue is assigned, and <see cref="PrintVisual"/> / <see cref="PrintDocument"/> validate their arguments
/// and complete without output. All page-range settings behave as in WPF.
/// </remarks>
public class PrintDialog
{
    /// <summary>The default maximum page.</summary>
    private const uint DefaultMaxPage = 9999;

    /// <summary>Gets or sets the page range selection mode.</summary>
    public PageRangeSelection PageRangeSelection { get; set; } = PageRangeSelection.AllPages;

    /// <summary>Gets or sets the range of pages to print when <see cref="PageRangeSelection"/> is user-specified.</summary>
    /// <exception cref="ArgumentException">A page is less than one.</exception>
    public PageRange PageRange
    {
        get;
        set
        {
            if (value.PageFrom <= 0 || value.PageTo <= 0)
            {
                throw new ArgumentException("Page numbers must be greater than zero.", nameof(value));
            }

            field = value.PageFrom > value.PageTo ? new(value.PageTo, value.PageFrom) : value;
        }
    }
    = new(1, 1);

    /// <summary>Gets or sets a value indicating whether the user page range option is enabled.</summary>
    public bool UserPageRangeEnabled { get; set; }

    /// <summary>Gets or sets a value indicating whether the selected pages option is enabled.</summary>
    public bool SelectedPagesEnabled { get; set; }

    /// <summary>Gets or sets a value indicating whether the current page option is enabled.</summary>
    public bool CurrentPageEnabled { get; set; }

    /// <summary>Gets or sets the minimum page number the user can select.</summary>
    public uint MinPage { get; set; } = 1;

    /// <summary>Gets or sets the maximum page number the user can select.</summary>
    public uint MaxPage { get; set; } = DefaultMaxPage;

    /// <summary>Gets or sets the print queue the dialog prints to.</summary>
    /// <remarks>WPF acquires the default queue of the local print server on first access. RPF returns null until a queue is assigned.</remarks>
    public PrintQueue? PrintQueue { get; set; }

    /// <summary>Gets or sets the print ticket; a default ticket is created on first access.</summary>
    public PrintTicket PrintTicket
    {
        get => field ??= new();
        set;
    }

    /// <summary>Gets the printable area width in device-independent units; zero without a printer.</summary>
    public double PrintableAreaWidth => 0D;

    /// <summary>Gets the printable area height in device-independent units; zero without a printer.</summary>
    public double PrintableAreaHeight => 0D;

    /// <summary>Displays the dialog.</summary>
    /// <returns>Always false because no print UI is available.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1493", Justification = "Preserves the canonical WPF method signature; no print UI exists on this platform.")]
    public bool? ShowDialog() => false;

    /// <summary>Prints a visual.</summary>
    /// <param name="visual">The visual to print.</param>
    /// <param name="description">The job description.</param>
    public void PrintVisual(Visual visual, string description)
    {
        ArgumentNullException.ThrowIfNull(visual);
        _ = description;
    }

    /// <summary>Prints a document.</summary>
    /// <param name="documentPaginator">The paginator that supplies the pages.</param>
    /// <param name="description">The job description.</param>
    public void PrintDocument(DocumentPaginator documentPaginator, string description)
    {
        ArgumentNullException.ThrowIfNull(documentPaginator);
        _ = description;
    }
}
