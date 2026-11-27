// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the <c>MARGINS</c> structure: the widths of the four sides in the order the system reads them (left, right, top, bottom).</summary>
/// <param name="Left">The width of the left side.</param>
/// <param name="Right">The width of the right side.</param>
/// <param name="Top">The height of the top side.</param>
/// <param name="Bottom">The height of the bottom side.</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct DwmMargins(int Left, int Right, int Top, int Bottom)
{
    /// <summary>The value of a side that asks for glass over the whole window.</summary>
    internal const int Sheet = -1;

    /// <summary>Gets margins that extend the glass over the whole window.</summary>
    internal static DwmMargins SheetOfGlass => new(Sheet, Sheet, Sheet, Sheet);
}
