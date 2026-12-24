// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Versioning;

namespace RPF.Presentation.Native;

/// <summary>Converts CMYK pixels with the default WIC color conversion used by WPF.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe class WicCmykConversion
{
    /// <summary>The factory method that creates a format converter.</summary>
    private const int CreateConverterSlot = 10;

    /// <summary>The factory method that creates a bitmap from memory.</summary>
    private const int CreateBitmapSlot = 20;

    /// <summary>The converter initialization method.</summary>
    private const int InitializeSlot = 8;

    /// <summary>The bitmap source pixel copy method.</summary>
    private const int CopyPixelsSlot = 7;

    /// <summary>The number of bytes per pixel in both layouts.</summary>
    private const int PixelBytes = 4;

    /// <summary>Converts between tightly packed CMYK and BGRA pixels.</summary>
    /// <param name="pixels">The source pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="toCmyk">Whether the destination is CMYK.</param>
    /// <param name="result">The converted pixels.</param>
    /// <returns>Whether WIC supplied the conversion.</returns>
    internal static bool TryConvert(byte[] pixels, int width, bool toCmyk, out byte[] result)
    {
        result = [];
        int stride = checked(width * PixelBytes);
        if (stride <= 0 || pixels.Length == 0 || pixels.Length % stride != 0)
        {
            return false;
        }

        nint factory = WicCom.CreateFactory(out bool apartmentEntered);
        nint bitmap = 0;
        nint converter = 0;
        try
        {
            if (factory == 0)
            {
                return false;
            }

            var (sourceFormat, targetFormat) = Formats(toCmyk);
            fixed (byte* source = pixels)
            {
                var createBitmap = (delegate* unmanaged[MemberFunction]<nint, uint, uint, Guid*, uint, uint, byte*, nint*, int>)WicCom.Method(factory, CreateBitmapSlot);
                if (createBitmap(factory, (uint)width, (uint)(pixels.Length / stride), &sourceFormat, (uint)stride, (uint)pixels.Length, source, &bitmap) < 0)
                {
                    return false;
                }

                var createConverter = (delegate* unmanaged[MemberFunction]<nint, nint*, int>)WicCom.Method(factory, CreateConverterSlot);
                if (createConverter(factory, &converter) < 0)
                {
                    return false;
                }

                var initialize = (delegate* unmanaged[MemberFunction]<nint, nint, Guid*, uint, nint, double, uint, int>)WicCom.Method(converter, InitializeSlot);
                if (initialize(converter, bitmap, &targetFormat, 0, 0, 0, 0) < 0)
                {
                    return false;
                }

                var converted = new byte[pixels.Length];
                fixed (byte* destination = converted)
                {
                    var copy = (delegate* unmanaged[MemberFunction]<nint, nint, uint, uint, byte*, int>)WicCom.Method(converter, CopyPixelsSlot);
                    if (copy(converter, 0, (uint)stride, (uint)converted.Length, destination) < 0)
                    {
                        return false;
                    }
                }

                result = converted;
                return true;
            }
        }
        finally
        {
            WicCom.Release(converter);
            WicCom.Release(bitmap);
            WicCom.Release(factory);
            if (apartmentEntered)
            {
                Gdi.UnsafeNativeMethods.CoUninitialize();
            }
        }
    }

    /// <summary>Gets the WIC pixel format identifiers in conversion order.</summary>
    /// <param name="toCmyk">Whether the output stores CMYK values.</param>
    /// <returns>The source and destination identifiers.</returns>
    private static (Guid Source, Guid Target) Formats(bool toCmyk)
    {
        Guid cmyk = new("6fddc324-4e03-4bfe-b185-3d77768dc91c");
        Guid bgra = new("6fddc324-4e03-4bfe-b185-3d77768dc90f");
        return toCmyk ? (bgra, cmyk) : (cmyk, bgra);
    }
}
