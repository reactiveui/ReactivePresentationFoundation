// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the Win32 calls for windows with per-pixel alpha; signatures follow Microsoft Learn.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Updates the content, size and alpha of a layered window.</summary>
    /// <param name="window">The layered window.</param>
    /// <param name="destinationDevice">The screen device context.</param>
    /// <param name="destination">The new screen position, or null to keep it.</param>
    /// <param name="size">The new size of the window.</param>
    /// <param name="sourceDevice">The device context that holds the pixels.</param>
    /// <param name="source">The position of the pixels in the source device.</param>
    /// <param name="key">The colour key, which is not used with ULW_ALPHA.</param>
    /// <param name="blend">The blend function.</param>
    /// <param name="flags">ULW_ALPHA.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "UpdateLayeredWindow", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int UpdateLayeredWindow(
        nint window,
        nint destinationDevice,
        NativePoint* destination,
        NativePoint* size,
        nint sourceDevice,
        NativePoint* source,
        uint key,
        BlendFunction* blend,
        uint flags);

    /// <summary>Creates a memory device context compatible with a device.</summary>
    /// <param name="device">The device, or zero for the screen.</param>
    /// <returns>The device context, or zero on failure.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "CreateCompatibleDC")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint CreateCompatibleDC(nint device);

    /// <summary>Selects a graphics object into a device context.</summary>
    /// <param name="device">The device context.</param>
    /// <param name="handle">The object.</param>
    /// <returns>The object that was selected before.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "SelectObject")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint SelectObject(nint device, nint handle);

    /// <summary>Deletes a device context.</summary>
    /// <param name="device">The device context.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "DeleteDC")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DeleteDC(nint device);
}
