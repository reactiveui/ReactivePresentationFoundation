// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The operating system services that OLE drag and drop uses: global memory, clipboard format names, code pages and window coordinates. Tests replace them.</summary>
internal unsafe interface IOleServices
{
    /// <summary>Gets the ANSI code page of the system.</summary>
    int AnsiCodePage { get; }

    /// <summary>Gets the OEM code page of the system.</summary>
    int OemCodePage { get; }

    /// <summary>Allocates moveable global memory.</summary>
    /// <param name="size">The size in bytes.</param>
    /// <returns>The handle, or zero.</returns>
    nint AllocateGlobal(nuint size);

    /// <summary>Locks global memory.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The address, or zero.</returns>
    nint LockGlobal(nint handle);

    /// <summary>Unlocks global memory.</summary>
    /// <param name="handle">The handle.</param>
    void UnlockGlobal(nint handle);

    /// <summary>Gets the size of global memory.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The size in bytes.</returns>
    nuint GlobalSize(nint handle);

    /// <summary>Frees global memory.</summary>
    /// <param name="handle">The handle.</param>
    void FreeGlobal(nint handle);

    /// <summary>Frees the storage of a medium received from <c>IDataObject::GetData</c>.</summary>
    /// <param name="medium">The medium.</param>
    void ReleaseMedium(StgMedium* medium);

    /// <summary>Registers a clipboard format by name.</summary>
    /// <param name="name">The format name.</param>
    /// <returns>The format id, or zero.</returns>
    ushort RegisterFormat(string name);

    /// <summary>Gets the name of a registered clipboard format.</summary>
    /// <param name="format">The format id.</param>
    /// <returns>The name, or null for a standard or unknown format.</returns>
    string? FormatName(ushort format);

    /// <summary>Converts a screen point to the client area of a window.</summary>
    /// <param name="window">The window handle.</param>
    /// <param name="point">The screen point.</param>
    /// <returns>The point in device pixels of the client area.</returns>
    PointL ScreenToClient(nint window, PointL point);

    /// <summary>Reads the pixels of a GDI bitmap as the bytes of a device-independent bitmap.</summary>
    /// <param name="bitmap">The <c>HBITMAP</c>.</param>
    /// <returns>The header followed by the pixels, or null.</returns>
    byte[]? ReadBitmap(nint bitmap);
}
