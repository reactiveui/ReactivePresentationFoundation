// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using RPF.Presentation.Native;

namespace RPF.Media.Tests;

/// <summary>Stands in for the GDI and memory section calls: bitmaps, icons and sections that tests build in memory.</summary>
internal sealed class InteropNativeFake : IInteropNative, IDisposable
{
    /// <summary>The bitmaps by handle.</summary>
    private readonly Dictionary<IntPtr, (NativeBitmapInfo Info, byte[] Bgra)> _bitmaps = [];

    /// <summary>The icons by handle.</summary>
    private readonly Dictionary<IntPtr, NativeIconBitmaps> _icons = [];

    /// <summary>The cursors by handle object.</summary>
    private readonly Dictionary<SafeHandle, NativeIconBitmaps> _cursors = [];

    /// <summary>The pinned section memory by handle.</summary>
    private readonly Dictionary<IntPtr, GCHandle> _sections = [];

    /// <summary>Gets the bitmaps that were released.</summary>
    internal List<IntPtr> Deleted { get; } = [];

    /// <summary>Gets the number of views that were released.</summary>
    internal int Unmapped { get; private set; }

    /// <summary>Gets the palette handle of the last bitmap read.</summary>
    internal IntPtr LastPalette { get; private set; }

    /// <inheritdoc />
    public bool TryGetBitmapInfo(IntPtr bitmap, out NativeBitmapInfo info)
    {
        var found = _bitmaps.TryGetValue(bitmap, out var entry);
        info = entry.Info;
        return found;
    }

    /// <inheritdoc />
    public bool TryReadBitmap(IntPtr bitmap, IntPtr palette, NativeBitmapInfo info, byte[] pixels)
    {
        LastPalette = palette;
        if (!_bitmaps.TryGetValue(bitmap, out var entry))
        {
            return false;
        }

        entry.Bgra.CopyTo(pixels, 0);
        return true;
    }

    /// <inheritdoc />
    public bool TryGetIconBitmaps(IntPtr icon, out NativeIconBitmaps bitmaps) => _icons.TryGetValue(icon, out bitmaps);

    /// <inheritdoc />
    public void DeleteBitmap(IntPtr bitmap) => Deleted.Add(bitmap);

    /// <inheritdoc />
    public IntPtr MapSection(IntPtr section, long length) => _sections.TryGetValue(section, out var pinned) ? pinned.AddrOfPinnedObject() : IntPtr.Zero;

    /// <inheritdoc />
    public void UnmapSection(IntPtr view, long length) => Unmapped++;

    /// <inheritdoc />
    public bool TryReadCursor(SafeHandle cursor, out NativeCursorImage image)
    {
        image = default;
        return false;
    }

    /// <inheritdoc />
    public bool TryGetCursorBitmaps(SafeHandle cursor, out NativeIconBitmaps bitmaps) => _cursors.TryGetValue(cursor, out bitmaps);

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var pinned in _sections.Values)
        {
            pinned.Free();
        }

        _sections.Clear();
    }

    /// <summary>Adds a bitmap.</summary>
    /// <param name="handle">The handle.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="bitsPerPixel">The depth that the bitmap reports.</param>
    /// <param name="bgra">The pixels as GetDIBits returns them, top-down, four bytes each.</param>
    internal void AddBitmap(IntPtr handle, int width, int height, int bitsPerPixel, byte[] bgra) =>
        _bitmaps[handle] = (new NativeBitmapInfo(width, height, bitsPerPixel), bgra);

    /// <summary>Adds an icon.</summary>
    /// <param name="handle">The handle.</param>
    /// <param name="bitmaps">The bitmaps of the icon.</param>
    internal void AddIcon(IntPtr handle, in NativeIconBitmaps bitmaps) => _icons[handle] = bitmaps;

    /// <summary>Adds a cursor.</summary>
    /// <param name="handle">The handle object.</param>
    /// <param name="bitmaps">The bitmaps of the cursor.</param>
    internal void AddCursor(SafeHandle handle, in NativeIconBitmaps bitmaps) => _cursors[handle] = bitmaps;

    /// <summary>Adds a section and returns its address.</summary>
    /// <param name="handle">The section handle.</param>
    /// <param name="memory">The bytes of the section.</param>
    /// <returns>The address of the bytes.</returns>
    internal IntPtr AddSection(IntPtr handle, byte[] memory)
    {
        var pinned = GCHandle.Alloc(memory, GCHandleType.Pinned);
        _sections[handle] = pinned;
        return pinned.AddrOfPinnedObject();
    }
}
