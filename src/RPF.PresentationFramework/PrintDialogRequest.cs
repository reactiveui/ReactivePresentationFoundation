// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows.Controls;

namespace RPF.Presentation;

/// <summary>
/// The values a <see cref="PrintDialog"/> hands to the print dialog of a platform host, and the choices the host hands back when the user
/// prints or applies. This RPF extension belongs to <see cref="IPrintDialogService"/>.
/// </summary>
public sealed class PrintDialogRequest
{
    /// <summary>Gets or sets the print queue: the one to select first, then the one the user chose; null selects the default printer.</summary>
    public PrintQueue? PrintQueue { get; set; }

    /// <summary>Gets or sets the print ticket: the one the dialog starts with, then the one with the choices of the user.</summary>
    public PrintTicket? PrintTicket { get; set; }

    /// <summary>Gets the lowest page number the user can enter.</summary>
    public uint MinPage { get; init; } = 1;

    /// <summary>Gets the highest page number the user can enter.</summary>
    public uint MaxPage { get; init; } = 1;

    /// <summary>Gets a value indicating whether the user can enter a range of pages.</summary>
    public bool UserPageRangeEnabled { get; init; }

    /// <summary>Gets a value indicating whether the user can choose the selected pages.</summary>
    public bool SelectedPagesEnabled { get; init; }

    /// <summary>Gets a value indicating whether the user can choose the current page.</summary>
    public bool CurrentPageEnabled { get; init; }

    /// <summary>Gets or sets the range of pages: the one shown first, then the one the user entered.</summary>
    public PageRange PageRange { get; set; }

    /// <summary>Gets or sets which pages are printed: the choice shown first, then the choice of the user.</summary>
    public PageRangeSelection PageRangeSelection { get; set; }
}
