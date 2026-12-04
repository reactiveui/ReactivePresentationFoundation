// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace MS.Internal.Printing;

/// <summary>The <c>PRINTDLGEX</c> structure, laid out as the compiler of Windows lays it out for the width of the process.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct PrintDlgExNative
{
    /// <summary>Gets or sets the size of the structure.</summary>
    internal uint StructSize { get; set; }

    /// <summary>Gets or sets the owner window.</summary>
    internal nint Owner { get; set; }

    /// <summary>Gets or sets the DEVMODE in global memory.</summary>
    internal nint DevMode { get; set; }

    /// <summary>Gets or sets the DEVNAMES in global memory.</summary>
    internal nint DevNames { get; set; }

    /// <summary>Gets or sets the device context of the printer, which the dialog does not return here.</summary>
    internal nint DeviceContext { get; set; }

    /// <summary>Gets or sets the flags.</summary>
    internal uint Flags { get; set; }

    /// <summary>Gets or sets the flags that apply to the dialog as a whole.</summary>
    internal uint Flags2 { get; set; }

    /// <summary>Gets or sets the flags of the property pages to leave out.</summary>
    internal uint ExclusionFlags { get; set; }

    /// <summary>Gets or sets the number of page ranges.</summary>
    internal uint PageRangeCount { get; set; }

    /// <summary>Gets or sets the number of page ranges the buffer holds.</summary>
    internal uint MaxPageRanges { get; set; }

    /// <summary>Gets or sets the page ranges.</summary>
    internal nint PageRanges { get; set; }

    /// <summary>Gets or sets the lowest page.</summary>
    internal uint MinPage { get; set; }

    /// <summary>Gets or sets the highest page.</summary>
    internal uint MaxPage { get; set; }

    /// <summary>Gets or sets the number of copies.</summary>
    internal uint Copies { get; set; }

    /// <summary>Gets or sets the module instance of a template.</summary>
    internal nint Instance { get; set; }

    /// <summary>Gets or sets the name of a template.</summary>
    internal nint TemplateName { get; set; }

    /// <summary>Gets or sets the callback object.</summary>
    internal nint Callback { get; set; }

    /// <summary>Gets or sets the number of extra property pages.</summary>
    internal uint PropertyPageCount { get; set; }

    /// <summary>Gets or sets the extra property pages.</summary>
    internal nint PropertyPages { get; set; }

    /// <summary>Gets or sets the page the dialog starts on.</summary>
    internal uint StartPage { get; set; }

    /// <summary>Gets or sets how the dialog ended.</summary>
    internal uint ResultAction { get; set; }
}
