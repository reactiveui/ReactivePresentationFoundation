// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.MacOS;

/// <summary>The values of an <c>NSPrintInfo</c> the print dialog of RPF reads and writes, as plain data so that the rules that map them are tested on every platform.</summary>
internal sealed class MacPrintSettings
{
    /// <summary>Gets or sets the name of the printer; null selects the default printer of the user.</summary>
    internal string? PrinterName { get; set; }

    /// <summary>Gets or sets the number of copies.</summary>
    internal int Copies { get; set; } = 1;

    /// <summary>Gets or sets a value indicating whether the copies are collated.</summary>
    internal bool Collate { get; set; }

    /// <summary>Gets or sets a value indicating whether all pages are printed.</summary>
    internal bool AllPages { get; set; } = true;

    /// <summary>Gets or sets the first page of the range, when not all pages are printed.</summary>
    internal int FirstPage { get; set; } = 1;

    /// <summary>Gets or sets the last page of the range, when not all pages are printed.</summary>
    internal int LastPage { get; set; } = 1;

    /// <summary>Gets or sets a value indicating whether only the selection is printed.</summary>
    internal bool SelectionOnly { get; set; }

    /// <summary>Gets or sets a value indicating whether the pages are printed in landscape.</summary>
    internal bool Landscape { get; set; }

    /// <summary>Gets or sets the width of the paper in points, which are 1/72 inch; zero when it is not stated.</summary>
    internal double PaperWidth { get; set; }

    /// <summary>Gets or sets the height of the paper in points, which are 1/72 inch; zero when it is not stated.</summary>
    internal double PaperHeight { get; set; }
}
