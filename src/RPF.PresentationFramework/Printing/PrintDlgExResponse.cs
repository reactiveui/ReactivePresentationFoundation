// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Printing;

/// <summary>What the Windows print dialog returned.</summary>
internal sealed class PrintDlgExResponse
{
    /// <summary>Gets or sets how the dialog ended, one of the results of <see cref="PrintDlgExFlags"/>.</summary>
    internal uint ResultAction { get; set; }

    /// <summary>Gets or sets the flags the user left.</summary>
    internal uint Flags { get; set; }

    /// <summary>Gets or sets the first page of the range the user entered.</summary>
    internal uint RangeFrom { get; set; }

    /// <summary>Gets or sets the last page of the range the user entered.</summary>
    internal uint RangeTo { get; set; }

    /// <summary>Gets or sets the full name of the printer the user chose; empty when the dialog returned none.</summary>
    internal string DeviceName { get; set; } = string.Empty;

    /// <summary>Gets or sets the DEVMODE with the settings of the user, including the private data of the driver; empty when there is none.</summary>
    internal byte[] DevMode { get; init; } = [];
}
