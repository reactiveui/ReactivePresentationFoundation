// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;

namespace System.Windows.Controls;

/// <summary>The values a print dialog window starts with, and the choices of the user once the window ended with print or apply.</summary>
internal sealed class PrintDialogSettings
{
    /// <summary>Gets or sets the print queue: the one to select first, then the one the user chose; null selects the first printer.</summary>
    internal PrintQueue? PrintQueue { get; set; }

    /// <summary>Gets or sets the print ticket: the one the copies start from, then the one for the chosen printer with the choices of the user.</summary>
    internal PrintTicket? PrintTicket { get; set; }

    /// <summary>Gets the lowest page number the user can enter.</summary>
    internal uint MinPage { get; init; } = 1;

    /// <summary>Gets the highest page number the user can enter.</summary>
    internal uint MaxPage { get; init; } = 1;

    /// <summary>Gets a value indicating whether the user can enter a range of pages.</summary>
    internal bool PageRangeEnabled { get; init; }

    /// <summary>Gets a value indicating whether the user can choose the selected pages.</summary>
    internal bool SelectedPagesEnabled { get; init; }

    /// <summary>Gets a value indicating whether the user can choose the current page.</summary>
    internal bool CurrentPageEnabled { get; init; }

    /// <summary>Gets or sets the range of pages: the one shown first, then the one the user entered.</summary>
    internal PageRange PageRange { get; set; }

    /// <summary>Gets or sets which pages are printed: the choice shown first, then the choice of the user.</summary>
    internal PageRangeSelection PageRangeSelection { get; set; }
}
