// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The Win32 implementation of <see cref="IOleServices"/>.</summary>
internal sealed unsafe class Win32OleServices : IOleServices
{
    /// <summary>The longest format name read, in characters.</summary>
    private const int MaximumFormatName = 256;

    /// <summary>The bytes in one 32-bit pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The bits in one 32-bit pixel.</summary>
    private const ushort BitsPerPixel = 32;

    /// <inheritdoc/>
    public int AnsiCodePage => (int)UnsafeNativeMethods.GetAnsiCodePage();

    /// <inheritdoc/>
    public int OemCodePage => (int)UnsafeNativeMethods.GetOemCodePage();

    /// <summary>Gets the shared instance.</summary>
    internal static Win32OleServices Instance { get; } = new();

    /// <inheritdoc/>
    public nint AllocateGlobal(nuint size) => UnsafeNativeMethods.GlobalAlloc(Win32.GlobalMoveable, size);

    /// <inheritdoc/>
    public nint LockGlobal(nint handle) => UnsafeNativeMethods.GlobalLock(handle);

    /// <inheritdoc/>
    public void UnlockGlobal(nint handle) => _ = UnsafeNativeMethods.GlobalUnlock(handle);

    /// <inheritdoc/>
    public nuint GlobalSize(nint handle) => UnsafeNativeMethods.GlobalSize(handle);

    /// <inheritdoc/>
    public void FreeGlobal(nint handle) => _ = UnsafeNativeMethods.GlobalFree(handle);

    /// <inheritdoc/>
    public void ReleaseMedium(StgMedium* medium) => UnsafeNativeMethods.ReleaseStgMedium(medium);

    /// <inheritdoc/>
    public ushort RegisterFormat(string name) => (ushort)UnsafeNativeMethods.RegisterClipboardFormat(name);

    /// <inheritdoc/>
    public string? FormatName(ushort format)
    {
        var buffer = stackalloc char[MaximumFormatName];
        var length = UnsafeNativeMethods.GetClipboardFormatName(format, buffer, MaximumFormatName);
        return length > 0 ? new string(buffer, 0, length) : null;
    }

    /// <inheritdoc/>
    public PointL ScreenToClient(nint window, PointL point)
    {
        NativePoint native = new() { X = point.X, Y = point.Y };
        _ = UnsafeNativeMethods.ScreenToClient(window, &native);
        return new() { X = native.X, Y = native.Y };
    }

    /// <inheritdoc/>
    public byte[]? ReadBitmap(nint bitmap)
    {
        NativeBitmap description = default;
        if (UnsafeNativeMethods.GetObject(bitmap, sizeof(NativeBitmap), &description) == 0 || description.Width <= 0 || description.Height <= 0)
        {
            return null;
        }

        var headerSize = sizeof(BitmapInfoHeader);
        var pixelBytes = description.Width * description.Height * BytesPerPixel;
        var result = new byte[headerSize + pixelBytes];
        BitmapInfoHeader header = new()
        {
            Size = (uint)headerSize,
            Width = description.Width,
            Height = description.Height,
            Planes = 1,
            BitCount = BitsPerPixel,
            Compression = Win32.BiRgb,
        };
        var device = UnsafeNativeMethods.GetDC(0);
        try
        {
            fixed (byte* pixels = &result[headerSize])
            {
                if (UnsafeNativeMethods.GetDIBits(device, bitmap, 0, (uint)description.Height, pixels, &header, Win32.DibRgbColors) == 0)
                {
                    return null;
                }
            }
        }
        finally
        {
            _ = UnsafeNativeMethods.ReleaseDC(0, device);
        }

        MemoryMarshal.Write(result, in header);
        OleDataConverter.MakeOpaqueWhenNoAlpha(result.AsSpan(headerSize));
        return result;
    }
}
