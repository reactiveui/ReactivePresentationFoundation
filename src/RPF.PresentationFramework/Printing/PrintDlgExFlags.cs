// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Printing/NativeMethods.cs.
namespace MS.Internal.Printing;

/// <summary>The flags and results of the Windows print dialog, <c>PrintDlgEx</c>.</summary>
internal static class PrintDlgExFlags
{
    /// <summary>The flag that selects all pages.</summary>
    internal const uint AllPages = 0x00000000;

    /// <summary>The flag that selects the selected pages.</summary>
    internal const uint Selection = 0x00000001;

    /// <summary>The flag that selects a range of pages.</summary>
    internal const uint PageNumbers = 0x00000002;

    /// <summary>The flag that disables the selection option.</summary>
    internal const uint NoSelection = 0x00000004;

    /// <summary>The flag that disables the page range option.</summary>
    internal const uint NoPageNumbers = 0x00000008;

    /// <summary>The flag that leaves the copies and the collation to the DEVMODE.</summary>
    internal const uint UseDevModeCopiesAndCollate = 0x00040000;

    /// <summary>The flag that disables printing to a file.</summary>
    internal const uint DisablePrintToFile = 0x00080000;

    /// <summary>The flag that hides printing to a file.</summary>
    internal const uint HidePrintToFile = 0x00100000;

    /// <summary>The flag that selects the current page.</summary>
    internal const uint CurrentPage = 0x00400000;

    /// <summary>The flag that disables the current page option.</summary>
    internal const uint NoCurrentPage = 0x00800000;

    /// <summary>The result of a dialog that was canceled.</summary>
    internal const uint ResultCancel = 0;

    /// <summary>The result of a dialog that ended with the Print button.</summary>
    internal const uint ResultPrint = 1;

    /// <summary>The result of a dialog that ended with the Apply button.</summary>
    internal const uint ResultApply = 2;

    /// <summary>The flags every dialog starts with.</summary>
    internal const uint DefaultFlags = UseDevModeCopiesAndCollate | DisablePrintToFile | HidePrintToFile;
}
