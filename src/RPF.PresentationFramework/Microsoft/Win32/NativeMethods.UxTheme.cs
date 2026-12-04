// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares the APIs that read the visual style of Windows.</summary>
internal static partial class NativeMethods
{
    /// <summary>The library with the visual styles of Windows.</summary>
    private const string UxTheme = "uxtheme.dll";

    /// <summary>Tells whether a visual style is in use.</summary>
    /// <returns>Nonzero when a visual style is active; zero for the classic look.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(UxTheme, EntryPoint = "IsThemeActive")]
    internal static partial int IsThemeActive();

    /// <summary>Reads the names of the visual style in use.</summary>
    /// <param name="themeFileName">Receives the path of the file of the style, as UTF-16 text.</param>
    /// <param name="themeFileLength">The number of characters the first buffer has.</param>
    /// <param name="colorName">Receives the name of the color scheme, as UTF-16 text.</param>
    /// <param name="colorLength">The number of characters the second buffer has.</param>
    /// <param name="sizeName">Receives the name of the size, as UTF-16 text.</param>
    /// <param name="sizeLength">The number of characters the third buffer has.</param>
    /// <returns>An HRESULT; negative for a failure.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(UxTheme, EntryPoint = "GetCurrentThemeName")]
    internal static partial int GetCurrentThemeName(ref ushort themeFileName, int themeFileLength, ref ushort colorName, int colorLength, ref ushort sizeName, int sizeLength);
}
