// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the Win32 cursor calls the window backend makes; signatures follow Microsoft Learn.</summary>
internal static partial class UnsafeNativeMethods
{
    /// <summary>Loads a cursor from a file.</summary>
    /// <param name="instance">The module instance, or zero when loading from a file.</param>
    /// <param name="name">The file path.</param>
    /// <param name="type">The image type, which is IMAGE_CURSOR for a cursor.</param>
    /// <param name="width">The desired width, or zero for the default.</param>
    /// <param name="height">The desired height, or zero for the default.</param>
    /// <param name="flags">The load flags.</param>
    /// <returns>The cursor, or zero on failure.</returns>
    [LibraryImport("user32.dll", EntryPoint = "LoadImageW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint LoadImage(nint instance, string name, uint type, int width, int height, uint flags);

    /// <summary>Destroys a cursor that was created from a file.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "DestroyCursor", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DestroyCursor(nint cursor);
}
