// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RPF.Presentation.Native.Gdi;

namespace RPF.Presentation.Native;

/// <summary>Turns a native bitmap or icon of Windows into a bitmap with the Windows Imaging Component, which is what WPF uses.</summary>
/// <remarks>The pixel format, the clip, the scale and the rotation are then the ones of WPF.</remarks>
[SupportedOSPlatform("windows")]
internal static unsafe class WicNativeBitmap
{
    /// <summary>The <c>CLSCTX_INPROC_SERVER</c> context.</summary>
    private const uint InProcessServer = 1;

    /// <summary>The single-threaded apartment model.</summary>
    private const uint SingleThreadedApartment = 2;

    /// <summary>The slot of <c>Release</c> in every table.</summary>
    private const int ReleaseSlot = 2;

    /// <summary>The slot of <c>CreatePalette</c> in <c>IWICImagingFactory</c>.</summary>
    private const int CreatePaletteSlot = 9;

    /// <summary>The slot of <c>CreateBitmapScaler</c> in <c>IWICImagingFactory</c>.</summary>
    private const int CreateScalerSlot = 11;

    /// <summary>The slot of <c>CreateBitmapClipper</c> in <c>IWICImagingFactory</c>.</summary>
    private const int CreateClipperSlot = 12;

    /// <summary>The slot of <c>CreateBitmapFlipRotator</c> in <c>IWICImagingFactory</c>.</summary>
    private const int CreateFlipRotatorSlot = 13;

    /// <summary>The slot of <c>CreateBitmapFromHBITMAP</c> in <c>IWICImagingFactory</c>.</summary>
    private const int CreateFromBitmapSlot = 21;

    /// <summary>The slot of <c>CreateBitmapFromHICON</c> in <c>IWICImagingFactory</c>.</summary>
    private const int CreateFromIconSlot = 22;

    /// <summary>The slot of <c>GetSize</c> in <c>IWICBitmapSource</c>.</summary>
    private const int GetSizeSlot = 3;

    /// <summary>The slot of <c>GetPixelFormat</c> in <c>IWICBitmapSource</c>.</summary>
    private const int GetPixelFormatSlot = 4;

    /// <summary>The slot of <c>CopyPalette</c> in <c>IWICBitmapSource</c>.</summary>
    private const int CopyPaletteSlot = 6;

    /// <summary>The slot of <c>CopyPixels</c> in <c>IWICBitmapSource</c>.</summary>
    private const int CopyPixelsSlot = 7;

    /// <summary>The slot of <c>Initialize</c> in the scaler, the clipper and the flip rotator.</summary>
    private const int InitializeSlot = 8;

    /// <summary>The slot of <c>GetColorCount</c> in <c>IWICPalette</c>.</summary>
    private const int GetColorCountSlot = 8;

    /// <summary>The slot of <c>GetColors</c> in <c>IWICPalette</c>.</summary>
    private const int GetColorsSlot = 9;

    /// <summary>The <c>WICBitmapUseAlpha</c> option, which keeps the alpha of the bitmap as it is.</summary>
    private const uint UseAlpha = 0;

    /// <summary>The <c>WICBitmapInterpolationModeFant</c> mode.</summary>
    private const uint FantInterpolation = 3;

    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The size of a clip rectangle: four integers.</summary>
    private const int ClipInts = 4;

    /// <summary>The most steps between the native bitmap and the result: a clip and one of a scale and a rotation.</summary>
    private const int MaximumSteps = 2;

    /// <summary>The bytes to which a row of pixels is padded.</summary>
    private const int RowAlignment = 4;

    /// <summary>The mask that rounds a size down to the alignment of a row.</summary>
    private const int RowAlignmentMask = ~(RowAlignment - 1);

    /// <summary>The <c>WICBitmapTransformRotate90</c> option.</summary>
    private const uint Rotate90Option = 1;

    /// <summary>The <c>WICBitmapTransformRotate180</c> option.</summary>
    private const uint Rotate180Option = 2;

    /// <summary>The <c>WICBitmapTransformRotate270</c> option.</summary>
    private const uint Rotate270Option = 3;

    /// <summary>The bits that a channel is shifted by to reach the alpha of a palette entry.</summary>
    private const int AlphaShift = 24;

    /// <summary>The bits that a channel is shifted by to reach the red of a palette entry.</summary>
    private const int RedShift = 16;

    /// <summary>The bits that a channel is shifted by to reach the green of a palette entry.</summary>
    private const int GreenShift = 8;

    /// <summary>The <c>CLSID_WICImagingFactory</c> class.</summary>
    private static readonly Guid FactoryClass = new("CACAF262-9370-4615-A13B-9F5539DA4C0A");

    /// <summary>The <c>IID_IWICImagingFactory</c> interface.</summary>
    private static readonly Guid FactoryInterface = new("EC5EC8A9-C395-4314-9C77-54D7A935FF70");

    /// <summary>The ways in which WIC can describe the pixel formats of a native bitmap or icon.</summary>
    private static readonly (Guid Guid, PixelFormat Format)[] Formats =
    [
        (new("6fddc324-4e03-4bfe-b185-3d77768dc90f"), PixelFormats.Bgra32),
        (new("6fddc324-4e03-4bfe-b185-3d77768dc910"), PixelFormats.Pbgra32),
        (new("6fddc324-4e03-4bfe-b185-3d77768dc90e"), PixelFormats.Bgr32),
        (new("6fddc324-4e03-4bfe-b185-3d77768dc90c"), PixelFormats.Bgr24),
        (new("6fddc324-4e03-4bfe-b185-3d77768dc909"), PixelFormats.Bgr555),
        (new("6fddc324-4e03-4bfe-b185-3d77768dc90a"), PixelFormats.Bgr565),
        (new("6fddc324-4e03-4bfe-b185-3d77768dc908"), PixelFormats.Gray8),
        (new("6fddc324-4e03-4bfe-b185-3d77768dc907"), PixelFormats.Gray4),
        (new("6fddc324-4e03-4bfe-b185-3d77768dc906"), PixelFormats.Gray2),
        (new("6fddc324-4e03-4bfe-b185-3d77768dc905"), PixelFormats.BlackWhite),
        (new("6fddc324-4e03-4bfe-b185-3d77768dc904"), PixelFormats.Indexed8),
        (new("6fddc324-4e03-4bfe-b185-3d77768dc903"), PixelFormats.Indexed4),
        (new("6fddc324-4e03-4bfe-b185-3d77768dc902"), PixelFormats.Indexed2),
        (new("6fddc324-4e03-4bfe-b185-3d77768dc901"), PixelFormats.Indexed1),
    ];

    /// <summary>Reads a native bitmap or icon through WIC.</summary>
    /// <param name="handle">The bitmap or the icon handle.</param>
    /// <param name="palette">The palette handle for a bitmap, or zero.</param>
    /// <param name="isIcon">Whether the handle is an icon.</param>
    /// <param name="sourceRect">The part to use, or the empty rectangle for all of it.</param>
    /// <param name="sizeOptions">The size options, or null.</param>
    /// <returns>The pixels with their format and palette, or null when WIC is not available, so that the caller reads the handle itself.</returns>
    /// <exception cref="ArgumentException">The size options scale only one of the sides.</exception>
    /// <exception cref="COMException">WIC failed, for example because the handle is not a bitmap.</exception>
    internal static WicBitmap? TryRead(IntPtr handle, IntPtr palette, bool isIcon, Int32Rect sourceRect, BitmapSizeOptions? sizeOptions)
    {
        // The handle of an apartment that another model entered already is not a problem for an in-process object.
        _ = UnsafeNativeMethods.CoInitializeEx(0, SingleThreadedApartment);
        nint factory;
        int hr;
        fixed (Guid* clsid = &FactoryClass)
        {
            fixed (Guid* iid = &FactoryInterface)
            {
                hr = UnsafeNativeMethods.CoCreateInstance(clsid, 0, InProcessServer, iid, out factory);
            }
        }

        if (hr < 0 || factory == 0)
        {
            return null;
        }

        nint source = 0;
        try
        {
            source = isIcon
                ? Check(((delegate* unmanaged[MemberFunction]<nint, nint, nint*, int>)Method(factory, CreateFromIconSlot))(factory, handle, &source), source)
                : Check(((delegate* unmanaged[MemberFunction]<nint, nint, nint, uint, nint*, int>)Method(factory, CreateFromBitmapSlot))(factory, handle, palette, UseAlpha, &source), source);
            return Transform(factory, source, sourceRect, sizeOptions);
        }
        finally
        {
            Release(source);
            Release(factory);
        }
    }

    /// <summary>Clips, scales or rotates a WIC bitmap and copies it.</summary>
    /// <param name="factory">The imaging factory.</param>
    /// <param name="source">The bitmap from the native handle.</param>
    /// <param name="sourceRect">The part to use, or the empty rectangle for all of it.</param>
    /// <param name="sizeOptions">The size options, or null.</param>
    /// <returns>The pixels.</returns>
    private static WicBitmap Transform(nint factory, nint source, Int32Rect sourceRect, BitmapSizeOptions? sizeOptions)
    {
        var current = source;
        var made = new List<nint>(MaximumSteps);
        try
        {
            if (!sourceRect.IsEmpty)
            {
                var clipper = Create(factory, CreateClipperSlot);
                made.Add(clipper);
                var rect = stackalloc int[ClipInts];
                rect[0] = sourceRect.X;
                rect[1] = sourceRect.Y;
                rect[2] = sourceRect.Width;
                rect[3] = sourceRect.Height;
                _ = Check(((delegate* unmanaged[MemberFunction]<nint, nint, int*, int>)Method(clipper, InitializeSlot))(clipper, current, rect), 1);
                current = clipper;
            }

            if (sizeOptions is not null && sizeOptions.DoesScale)
            {
                GetSize(current, out var width, out var height);
                sizeOptions.GetScaledWidthAndHeight(width, height, out var scaledWidth, out var scaledHeight);
                if (sizeOptions.PixelWidth == 0 || sizeOptions.PixelHeight == 0)
                {
                    throw new ArgumentException("The size options must give both the width and the height.", nameof(sizeOptions));
                }

                var scaler = Create(factory, CreateScalerSlot);
                made.Add(scaler);
                var initialize = (delegate* unmanaged[MemberFunction]<nint, nint, uint, uint, uint, int>)Method(scaler, InitializeSlot);
                _ = Check(initialize(scaler, current, (uint)scaledWidth, (uint)scaledHeight, FantInterpolation), 1);
                current = scaler;
            }
            else if (sizeOptions is not null && sizeOptions.Rotation != Rotation.Rotate0)
            {
                var rotator = Create(factory, CreateFlipRotatorSlot);
                made.Add(rotator);
                var option = sizeOptions.Rotation switch
                {
                    Rotation.Rotate90 => Rotate90Option,
                    Rotation.Rotate180 => Rotate180Option,
                    _ => Rotate270Option,
                };
                _ = Check(((delegate* unmanaged[MemberFunction]<nint, nint, uint, int>)Method(rotator, InitializeSlot))(rotator, current, option), 1);
                current = rotator;
            }

            return Copy(factory, current);
        }
        finally
        {
            foreach (var item in made)
            {
                Release(item);
            }
        }
    }

    /// <summary>Copies the pixels, the format and the palette of a WIC bitmap source.</summary>
    /// <param name="factory">The imaging factory.</param>
    /// <param name="source">The source.</param>
    /// <returns>The copy.</returns>
    private static WicBitmap Copy(nint factory, nint source)
    {
        GetSize(source, out var width, out var height);
        Guid pixelFormat;
        _ = Check(((delegate* unmanaged[MemberFunction]<nint, Guid*, int>)Method(source, GetPixelFormatSlot))(source, &pixelFormat), 1);
        var format = FormatOf(pixelFormat);
        var stride = ((((width * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte) + RowAlignment - 1) & RowAlignmentMask;
        var pixels = new byte[checked(stride * height)];
        fixed (byte* first = pixels)
        {
            _ = Check(((delegate* unmanaged[MemberFunction]<nint, nint, uint, uint, byte*, int>)Method(source, CopyPixelsSlot))(source, 0, (uint)stride, (uint)pixels.Length, first), 1);
        }

        return new(width, height, format, ReadPalette(factory, source, format), pixels, stride);
    }

    /// <summary>Copies the palette of an indexed bitmap source.</summary>
    /// <param name="factory">The imaging factory.</param>
    /// <param name="source">The source.</param>
    /// <param name="format">The pixel format of the source.</param>
    /// <returns>The palette, or null for a format without one.</returns>
    private static BitmapPalette? ReadPalette(nint factory, nint source, PixelFormat format)
    {
        if (format != PixelFormats.Indexed1 && format != PixelFormats.Indexed2 && format != PixelFormats.Indexed4 && format != PixelFormats.Indexed8)
        {
            return null;
        }

        var palette = Create(factory, CreatePaletteSlot);
        try
        {
            _ = Check(((delegate* unmanaged[MemberFunction]<nint, nint, int>)Method(source, CopyPaletteSlot))(source, palette), 1);
            uint count;
            _ = Check(((delegate* unmanaged[MemberFunction]<nint, uint*, int>)Method(palette, GetColorCountSlot))(palette, &count), 1);
            var colors = new uint[count];
            uint actual;
            fixed (uint* first = colors)
            {
                _ = Check(((delegate* unmanaged[MemberFunction]<nint, uint, uint*, uint*, int>)Method(palette, GetColorsSlot))(palette, count, first, &actual), 1);
            }

            var list = new List<Color>((int)actual);
            for (var i = 0; i < actual; i++)
            {
                var argb = colors[i];
                list.Add(Color.FromArgb((byte)(argb >> AlphaShift), (byte)(argb >> RedShift), (byte)(argb >> GreenShift), (byte)argb));
            }

            return new(list);
        }
        finally
        {
            Release(palette);
        }
    }

    /// <summary>Gets the size of a WIC bitmap source.</summary>
    /// <param name="source">The source.</param>
    /// <param name="width">Receives the width.</param>
    /// <param name="height">Receives the height.</param>
    private static void GetSize(nint source, out int width, out int height)
    {
        uint w;
        uint h;
        _ = Check(((delegate* unmanaged[MemberFunction]<nint, uint*, uint*, int>)Method(source, GetSizeSlot))(source, &w, &h), 1);
        width = (int)w;
        height = (int)h;
    }

    /// <summary>Finds the pixel format of WPF for the format of WIC.</summary>
    /// <param name="pixelFormat">The WIC format.</param>
    /// <returns>The format.</returns>
    private static PixelFormat FormatOf(Guid pixelFormat)
    {
        foreach (var (guid, format) in Formats)
        {
            if (guid == pixelFormat)
            {
                return format;
            }
        }

        throw new NotSupportedException("The pixel format of the native bitmap is not supported.");
    }

    /// <summary>Creates a WIC object that the factory makes without arguments.</summary>
    /// <param name="factory">The imaging factory.</param>
    /// <param name="slot">The slot of the creating method.</param>
    /// <returns>The object.</returns>
    private static nint Create(nint factory, int slot)
    {
        nint created = 0;
        return Check(((delegate* unmanaged[MemberFunction]<nint, nint*, int>)Method(factory, slot))(factory, &created), created);
    }

    /// <summary>Throws the exception of WPF for a failed result.</summary>
    /// <param name="hr">The result.</param>
    /// <param name="value">The value to return when the result is a success.</param>
    /// <returns><paramref name="value"/>.</returns>
    private static nint Check(int hr, nint value)
    {
        if (hr < 0)
        {
            Marshal.ThrowExceptionForHR(hr);
        }

        return value;
    }

    /// <summary>Reads a slot of the function table of a COM object.</summary>
    /// <param name="instance">The interface pointer.</param>
    /// <param name="slot">The slot.</param>
    /// <returns>The address of the method.</returns>
    private static void* Method(nint instance, int slot) => (*(void***)instance)[slot];

    /// <summary>Releases a COM object, or does nothing for none.</summary>
    /// <param name="instance">The interface pointer, or zero.</param>
    private static void Release(nint instance)
    {
        if (instance != 0)
        {
            _ = ((delegate* unmanaged[MemberFunction]<nint, uint>)Method(instance, ReleaseSlot))(instance);
        }
    }

    /// <summary>The pixels of a bitmap that WIC produced.</summary>
    /// <param name="Width">The width in pixels.</param>
    /// <param name="Height">The height in pixels.</param>
    /// <param name="Format">The pixel format.</param>
    /// <param name="Palette">The palette, or null.</param>
    /// <param name="Pixels">The pixels.</param>
    /// <param name="Stride">The bytes in a row.</param>
    internal sealed record WicBitmap(int Width, int Height, PixelFormat Format, BitmapPalette? Palette, byte[] Pixels, int Stride);
}
