// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using RPF.Presentation.Native.Gdi;

namespace RPF.Presentation.Native;

/// <summary>Reads native objects with the calls of the operating system: GDI on Windows, <c>mmap</c> on Linux and macOS.</summary>
internal sealed unsafe class SystemInteropNative : IInteropNative
{
    /// <summary>The size of the header of a device-independent bitmap.</summary>
    private const uint BitmapHeaderSize = 40;

    /// <summary>The bits in a pixel that is read.</summary>
    private const ushort ReadBitCount = 32;

    /// <summary>The message of the exception that GDI objects raise outside Windows.</summary>
    private const string WindowsOnly = "Native bitmaps, icons and cursors are GDI objects and can be used only on Windows.";

    /// <summary>The bytes of a BITMAP that are read: the type, size, row width, planes and bit count.</summary>
    private const int BitmapObjectLength = 20;

    /// <summary>The size of the buffer for GetObject, which is the size of a BITMAP on a 64 bit process; GetObject writes nothing and returns zero for a smaller buffer.</summary>
    private const int BitmapObjectBuffer = 32;

    /// <summary>The offset of the width in a BITMAP.</summary>
    private const int BitmapWidthOffset = 4;

    /// <summary>The offset of the height in a BITMAP.</summary>
    private const int BitmapHeightOffset = 8;

    /// <summary>The offset of the bits per pixel in a BITMAP.</summary>
    private const int BitmapBitsOffset = 18;

    /// <summary>The size of a BITMAPINFO with room for one colour table entry.</summary>
    private const int BitmapInfoLength = 44;

    /// <summary>The offset of the width in a BITMAPINFOHEADER.</summary>
    private const int InfoWidthOffset = 4;

    /// <summary>The offset of the height in a BITMAPINFOHEADER.</summary>
    private const int InfoHeightOffset = 8;

    /// <summary>The offset of the plane count in a BITMAPINFOHEADER.</summary>
    private const int InfoPlanesOffset = 12;

    /// <summary>The offset of the bit count in a BITMAPINFOHEADER.</summary>
    private const int InfoBitCountOffset = 14;

    /// <summary>The size of an ICONINFO on a 64 bit process, which has the larger size.</summary>
    private const int IconInfoLength = 32;

    /// <summary>The offset of the horizontal hot spot in an ICONINFO.</summary>
    private const int IconHotspotXOffset = 4;

    /// <summary>The offset of the vertical hot spot in an ICONINFO.</summary>
    private const int IconHotspotYOffset = 8;

    /// <summary>The offset after the hot spot in an ICONINFO, where the aligned bitmaps start.</summary>
    private const int IconBitmapsOffset = 12;

    /// <inheritdoc />
    public bool TryGetBitmapInfo(IntPtr bitmap, out NativeBitmapInfo info)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(WindowsOnly);
        }

        return TryGetBitmapInfoWindows(bitmap, out info);
    }

    /// <inheritdoc />
    public bool TryReadBitmap(IntPtr bitmap, IntPtr palette, NativeBitmapInfo info, byte[] pixels)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(WindowsOnly);
        }

        return TryReadBitmapWindows(bitmap, palette, info, pixels);
    }

    /// <inheritdoc />
    public bool TryGetIconBitmaps(IntPtr icon, out NativeIconBitmaps bitmaps)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(WindowsOnly);
        }

        return TryGetIconBitmapsWindows(icon, out bitmaps);
    }

    /// <inheritdoc />
    public void DeleteBitmap(IntPtr bitmap)
    {
        if (OperatingSystem.IsWindows())
        {
            _ = UnsafeNativeMethods.DeleteObject(bitmap);
        }
    }

    /// <inheritdoc />
    public IntPtr MapSection(IntPtr section, long length)
    {
        if (OperatingSystem.IsWindows())
        {
            return UnsafeNativeMethods.MapViewOfFile(section, UnsafeNativeMethods.FileMapRead, 0, 0, (nuint)length);
        }

        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            return PosixSectionMapper.Map(section, length);
        }

        throw new PlatformNotSupportedException("Memory sections are not supported on this platform.");
    }

    /// <inheritdoc />
    public void UnmapSection(IntPtr view, long length)
    {
        if (OperatingSystem.IsWindows())
        {
            _ = UnsafeNativeMethods.UnmapViewOfFile(view);
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            PosixSectionMapper.Unmap(view, length);
        }
    }

    /// <inheritdoc />
    public bool TryReadCursor(SafeHandle cursor, out NativeCursorImage image)
    {
        image = default;
        if (OperatingSystem.IsWindows())
        {
            return false;
        }

        if (!OperatingSystem.IsMacOS())
        {
            throw new PlatformNotSupportedException("Wayland and X11 have no native cursor handles; create the cursor from a cursor file.");
        }

        var reader = NativeCursorHandles.Reader ?? throw new PlatformNotSupportedException("No reader for native cursor handles is registered.");
        if (!reader.TryRead(cursor, out var width, out var height, out var hotspotX, out var hotspotY, out var bgra))
        {
            return false;
        }

        image = new(width, height, hotspotX, hotspotY, bgra);
        return true;
    }

    /// <inheritdoc />
    public bool TryGetCursorBitmaps(SafeHandle cursor, out NativeIconBitmaps bitmaps)
    {
        if (!OperatingSystem.IsWindows())
        {
            bitmaps = default;
            return false;
        }

        return TryGetCursorBitmapsWindows(cursor, out bitmaps);
    }

    /// <summary>Gets the size and depth of a GDI bitmap.</summary>
    /// <param name="bitmap">The bitmap handle.</param>
    /// <param name="info">Receives the description.</param>
    /// <returns>Whether the handle is a bitmap.</returns>
    [SupportedOSPlatform("windows")]
    private static bool TryGetBitmapInfoWindows(IntPtr bitmap, out NativeBitmapInfo info)
    {
        // The start of a BITMAP: type, width, height, bytes per row, planes, bits per pixel.
        Span<byte> description = stackalloc byte[BitmapObjectBuffer];
        description.Clear();
        int written;
        fixed (byte* buffer = description)
        {
            written = UnsafeNativeMethods.GetObject(bitmap, BitmapObjectBuffer, buffer);
        }

        if (written < BitmapObjectLength)
        {
            info = default;
            return false;
        }

        info = new(
            BinaryPrimitives.ReadInt32LittleEndian(description[BitmapWidthOffset..]),
            BinaryPrimitives.ReadInt32LittleEndian(description[BitmapHeightOffset..]),
            BinaryPrimitives.ReadUInt16LittleEndian(description[BitmapBitsOffset..]));
        return true;
    }

    /// <summary>Reads a GDI bitmap as top-down 32 bit pixels.</summary>
    /// <param name="bitmap">The bitmap handle.</param>
    /// <param name="palette">The palette handle, or zero.</param>
    /// <param name="info">The description of the bitmap.</param>
    /// <param name="pixels">Receives the pixels.</param>
    /// <returns>Whether every scan line was read.</returns>
    [SupportedOSPlatform("windows")]
    private static bool TryReadBitmapWindows(IntPtr bitmap, IntPtr palette, NativeBitmapInfo info, byte[] pixels)
    {
        var device = UnsafeNativeMethods.CreateCompatibleDC(0);
        if (device == 0)
        {
            return false;
        }

        nint previous = 0;
        try
        {
            if (palette != 0)
            {
                previous = UnsafeNativeMethods.SelectPalette(device, palette, 0);
                _ = UnsafeNativeMethods.RealizePalette(device);
            }

            // A BITMAPINFO with a header for top-down 32 bit pixels and room for one colour table entry.
            Span<byte> format = stackalloc byte[BitmapInfoLength];
            format.Clear();
            BinaryPrimitives.WriteUInt32LittleEndian(format, BitmapHeaderSize);
            BinaryPrimitives.WriteInt32LittleEndian(format[InfoWidthOffset..], info.Width);
            BinaryPrimitives.WriteInt32LittleEndian(format[InfoHeightOffset..], -info.Height);
            BinaryPrimitives.WriteUInt16LittleEndian(format[InfoPlanesOffset..], 1);
            BinaryPrimitives.WriteUInt16LittleEndian(format[InfoBitCountOffset..], ReadBitCount);
            fixed (byte* destination = pixels)
            fixed (byte* header = format)
            {
                return UnsafeNativeMethods.GetDIBits(device, bitmap, 0, (uint)info.Height, destination, header, UnsafeNativeMethods.DibRgbColors) == info.Height;
            }
        }
        finally
        {
            if (previous != 0)
            {
                _ = UnsafeNativeMethods.SelectPalette(device, previous, 0);
            }

            _ = UnsafeNativeMethods.DeleteDC(device);
        }
    }

    /// <summary>Gets the bitmaps of a GDI icon or cursor.</summary>
    /// <param name="icon">The icon or cursor handle.</param>
    /// <param name="bitmaps">Receives the bitmaps.</param>
    /// <returns>Whether the handle is an icon or cursor.</returns>
    [SupportedOSPlatform("windows")]
    private static bool TryGetIconBitmapsWindows(IntPtr icon, out NativeIconBitmaps bitmaps)
    {
        Span<byte> data = stackalloc byte[IconInfoLength];
        data.Clear();
        int result;
        fixed (byte* buffer = data)
        {
            result = UnsafeNativeMethods.GetIconInfo(icon, buffer);
        }

        return ParseIconInfo(result, data, out bitmaps);
    }

    /// <summary>Gets the bitmaps of a GDI cursor, which the call holds a counted reference to while it reads.</summary>
    /// <param name="cursor">The cursor handle.</param>
    /// <param name="bitmaps">Receives the bitmaps.</param>
    /// <returns>Whether the handle is a cursor.</returns>
    [SupportedOSPlatform("windows")]
    private static bool TryGetCursorBitmapsWindows(SafeHandle cursor, out NativeIconBitmaps bitmaps)
    {
        Span<byte> data = stackalloc byte[IconInfoLength];
        data.Clear();
        int result;
        fixed (byte* buffer = data)
        {
            result = UnsafeNativeMethods.GetCursorInfo(cursor, buffer);
        }

        return ParseIconInfo(result, data, out bitmaps);
    }

    /// <summary>Reads an ICONINFO that GetIconInfo filled: fIcon, xHotspot, yHotspot, then the mask and colour bitmaps aligned to a pointer.</summary>
    /// <param name="result">The result of the call.</param>
    /// <param name="data">The ICONINFO.</param>
    /// <param name="bitmaps">Receives the bitmaps.</param>
    /// <returns>Whether the call succeeded.</returns>
    private static bool ParseIconInfo(int result, ReadOnlySpan<byte> data, out NativeIconBitmaps bitmaps)
    {
        if (result == 0)
        {
            bitmaps = default;
            return false;
        }

        var maskOffset = (IconBitmapsOffset + nint.Size - 1) / nint.Size * nint.Size;
        var mask = MemoryMarshal.Read<nint>(data[maskOffset..]);
        var color = MemoryMarshal.Read<nint>(data[(maskOffset + nint.Size)..]);
        bitmaps = new(
            color,
            mask,
            BinaryPrimitives.ReadInt32LittleEndian(data) != 0,
            BinaryPrimitives.ReadInt32LittleEndian(data[IconHotspotXOffset..]),
            BinaryPrimitives.ReadInt32LittleEndian(data[IconHotspotYOffset..]));
        return true;
    }
}
