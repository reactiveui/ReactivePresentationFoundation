// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.WinSpool;

/// <summary>What a Windows printer driver says its device can do, and the area of a sheet it can print on.</summary>
/// <param name="Papers">The paper sizes: the DMPAPER code, the name the driver shows, and the width and height in tenths of a millimeter.</param>
/// <param name="Resolutions">The resolutions in dots per inch, across and down the page.</param>
/// <param name="SupportsDuplex">Whether the device prints on both sides.</param>
/// <param name="SupportsColor">Whether the device prints in color.</param>
/// <param name="SupportsCollation">Whether the device collates copies.</param>
/// <param name="SupportsLandscape">Whether the driver turns pages to landscape.</param>
/// <param name="MaxCopies">The largest number of copies the device makes of a job.</param>
/// <param name="Margins">The unprintable margins at the left, top, right and bottom edge of the default paper, in microns.</param>
internal sealed record WinDeviceCapabilities(
    IReadOnlyList<(short Code, string Name, int Width, int Height)> Papers,
    IReadOnlyList<(int X, int Y)> Resolutions,
    bool SupportsDuplex,
    bool SupportsColor,
    bool SupportsCollation,
    bool SupportsLandscape,
    int MaxCopies,
    (int Left, int Top, int Right, int Bottom) Margins);
