// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Shell;

/// <summary>Creates the icons that the taskbar overlay and the thumbnail buttons show.</summary>
internal static unsafe class ShellIcon
{
    /// <summary>The bits in one pixel.</summary>
    private const uint BitsPerPixel = 32;

    /// <summary>The bytes in one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>Creates an icon from an image.</summary>
    /// <param name="source">The image.</param>
    /// <returns>The icon, which the caller destroys, or 0 when the image cannot be turned into an icon.</returns>
    internal static nint FromImage(ImageSource source)
    {
        if (!WindowIconPixels.TryRead(source, out var width, out var height, out var bgra))
        {
            return 0;
        }

        BitmapInfoHeader header = new()
        {
            Size = (uint)sizeof(BitmapInfoHeader),
            Width = width,
            Height = -height,
            Planes = 1,
            BitCount = (ushort)BitsPerPixel,
            Compression = Win32.BiRgb,
        };
        var color = UnsafeNativeMethods.CreateDIBSection(0, &header, Win32.DibRgbColors, out var bits, 0, 0);
        if (color == 0 || bits == 0)
        {
            return 0;
        }

        var size = checked(width * height * BytesPerPixel);
        bgra.AsSpan(0, Math.Min(bgra.Length, size)).CopyTo(new(bits.ToPointer(), size));
        var mask = UnsafeNativeMethods.CreateBitmap(width, height, 1, 1, null);
        IconInfo info = new() { IsIcon = 1, Mask = mask, Color = color };
        var icon = mask == 0 ? 0 : UnsafeNativeMethods.CreateIconIndirect(&info);
        _ = UnsafeNativeMethods.DeleteObject(color);
        if (mask != 0)
        {
            _ = UnsafeNativeMethods.DeleteObject(mask);
        }

        return icon;
    }
}
