// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Printing;

/// <summary>What the Windows print dialog starts with.</summary>
internal sealed class PrintDlgExRequest
{
    /// <summary>Gets or sets the owner window handle; zero for the desktop.</summary>
    internal nint Owner { get; set; }

    /// <summary>Gets or sets the flags, from <see cref="PrintDlgExFlags"/>.</summary>
    internal uint Flags { get; set; }

    /// <summary>Gets or sets the lowest page the user can choose.</summary>
    internal uint MinPage { get; set; }

    /// <summary>Gets or sets the highest page the user can choose.</summary>
    internal uint MaxPage { get; set; }

    /// <summary>Gets or sets a value indicating whether the dialog offers a range of pages.</summary>
    internal bool OffersPageRange { get; set; }

    /// <summary>Gets or sets a value indicating whether the dialog starts with the range chosen.</summary>
    internal bool HasPageRange { get; set; }

    /// <summary>Gets or sets the first page of the range.</summary>
    internal uint RangeFrom { get; set; }

    /// <summary>Gets or sets the last page of the range.</summary>
    internal uint RangeTo { get; set; }

    /// <summary>Gets or sets the full name of the printer to select; null selects the default.</summary>
    internal string? DeviceName { get; set; }

    /// <summary>Gets or sets the DEVMODE the dialog starts with; null when there is none.</summary>
    internal byte[]? DevMode { get; init; }
}
