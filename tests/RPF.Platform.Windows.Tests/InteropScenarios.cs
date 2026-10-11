// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static System.FormattableString;

namespace RPF.Platform.Windows.Tests;

/// <summary>Runs native bitmaps, icons and memory sections through <see cref="Imaging"/> and describes the result as text.</summary>
/// <remarks>The same source runs against genuine WPF and against RPF, so that the lines can be compared.</remarks>
internal static unsafe partial class InteropScenarios
{
    /// <summary>The width of the test bitmap.</summary>
    private const int Width = 4;

    /// <summary>The height of the test bitmap.</summary>
    private const int Height = 3;

    /// <summary>The bytes in a 32 bit pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The number of palette entries that are written to the description.</summary>
    private const int PaletteSample = 3;

    /// <summary>The bits in a pixel of a bitmap without alpha.</summary>
    private const int Depth24 = 24;

    /// <summary>The bytes in a pixel of a bitmap without alpha.</summary>
    private const int Bytes24 = 3;

    /// <summary>The number of entries in the color table of the indexed bitmap.</summary>
    private const int TableSize = 16;

    /// <summary>The bits in a pixel of an indexed bitmap.</summary>
    private const int Depth8 = 8;

    /// <summary>The largest value of a channel.</summary>
    private const int ChannelMax = 255;

    /// <summary>The step of the color table.</summary>
    private const int TableStep = 10;

    /// <summary>The side of a part of the bitmap and of a scaled bitmap.</summary>
    private const int Part = 2;

    /// <summary>The size of <c>BITMAPINFOHEADER</c>.</summary>
    private const int HeaderSize = 40;

    /// <summary>The blue step of a pixel.</summary>
    private const int BlueStep = 40;

    /// <summary>The green step of a pixel.</summary>
    private const int GreenStep = 60;

    /// <summary>The red value of a pixel.</summary>
    private const byte Red = 200;

    /// <summary>The alpha value of a pixel.</summary>
    private const byte Alpha = 0x80;

    /// <summary>The <c>PAGE_READWRITE</c> protection.</summary>
    private const uint ReadWrite = 4;

    /// <summary>The <c>FILE_MAP_ALL_ACCESS</c> access.</summary>
    private const uint MapAllAccess = 0xF001F;

    /// <summary>The <c>INVALID_HANDLE_VALUE</c> handle, which asks for a section backed by the paging file.</summary>
    private static readonly nint PagingFile = -1;

    /// <summary>Runs the scenarios of native bitmaps, icons and sections.</summary>
    /// <returns>One line for each observation.</returns>
    internal static List<string> RunImaging()
    {
        List<string> lines = [];
        RunHBitmap(lines);
        RunVariants(lines);
        RunHIcon(lines);
        RunSection(lines);
        RunArguments(lines);
        return lines;
    }

    /// <summary>Creates a bitmap source and describes it, or records the type of the exception that the creation throws.</summary>
    /// <param name="name">The name of the observation.</param>
    /// <param name="create">Creates the source.</param>
    /// <param name="lines">Receives the line.</param>
    internal static void Describe(string name, Func<BitmapSource> create, List<string> lines)
    {
        BitmapSource source;
        try
        {
            source = create();
        }
        catch (Exception exception)
        {
            lines.Add($"{name}: {exception.GetType().Name} {exception.HResult:X8}");
            return;
        }

        Describe(name, source, lines);
    }

    /// <summary>Describes a bitmap source: type, format, size, resolution and the bytes of its pixels.</summary>
    /// <param name="name">The name of the observation.</param>
    /// <param name="source">The source.</param>
    /// <param name="lines">Receives the line.</param>
    internal static void Describe(string name, BitmapSource source, List<string> lines)
    {
        var bytesPerPixel = (source.Format.BitsPerPixel + BitsPerByte - 1) / BitsPerByte;
        var stride = source.PixelWidth * bytesPerPixel;
        var pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);
        StringBuilder text = new();
        _ = text.Append(name).Append(": ").Append(source.Format).Append(' ').Append(source.PixelWidth).Append('x').Append(source.PixelHeight)
            .Append(" dpi ").Append(source.DpiX.ToString("0.##", CultureInfo.InvariantCulture)).Append('/').Append(source.DpiY.ToString("0.##", CultureInfo.InvariantCulture))
            .Append(" frozen=").Append(source.IsFrozen).Append(" bytes=");
        for (var i = 0; i < pixels.Length; i++)
        {
            _ = text.Append(pixels[i].ToString("X2", CultureInfo.InvariantCulture));
        }

        if (source.Palette is { } palette)
        {
            _ = text.Append(" palette=").Append(palette.Colors.Count);
            for (var i = 0; i < Math.Min(palette.Colors.Count, PaletteSample); i++)
            {
                _ = text.Append(Invariant($" {palette.Colors[i]}"));
            }
        }

        lines.Add(text.ToString());
    }

    /// <summary>Makes a device independent bitmap with a known pattern.</summary>
    /// <returns>The bitmap handle.</returns>
    private static nint CreatePatternBitmap()
    {
        var header = stackalloc int[HeaderSize / sizeof(int)];
        header[0] = HeaderSize;
        header[1] = Width;
        header[2] = Height;
        header[3] = 1 | ((PixelBytes * BitsPerByte) << 16);
        nint bits;
        var bitmap = NativeMethods.CreateDIBSection(0, header, 0, &bits, 0, 0);
        FillPattern((byte*)bits);
        return bitmap;
    }

    /// <summary>Writes the pixel pattern.</summary>
    /// <param name="bits">The first byte of the pixels.</param>
    private static void FillPattern(byte* bits)
    {
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var pixel = bits + (((y * Width) + x) * PixelBytes);
                pixel[0] = (byte)(x * BlueStep);
                pixel[1] = (byte)(y * GreenStep);
                pixel[2] = Red;
                pixel[3] = Alpha;
            }
        }
    }

    /// <summary>Runs a native bitmap through the creation call with several rectangles and size options.</summary>
    /// <param name="lines">Receives the observations.</param>
    private static void RunHBitmap(List<string> lines)
    {
        var bitmap = CreatePatternBitmap();
        try
        {
            Describe("hbitmap all", () => Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()), lines);
            Describe("hbitmap part", () => Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, new(1, 1, Part, Part), BitmapSizeOptions.FromEmptyOptions()), lines);
            Describe("hbitmap scaled", () => Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight(Part, Part)), lines);
            Describe("hbitmap rotated", () => Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromRotation(Rotation.Rotate90)), lines);
            Describe("hbitmap width", () => Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromWidth(Part)), lines);
            Describe("hbitmap height", () => Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromHeight(Part)), lines);
            Describe("hbitmap rotated 180", () => Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromRotation(Rotation.Rotate180)), lines);
            Describe("hbitmap rotated 270", () => Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromRotation(Rotation.Rotate270)), lines);
            Describe("hbitmap outside", () => Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, new(Width, 0, Part, Part), BitmapSizeOptions.FromEmptyOptions()), lines);
        }
        finally
        {
            _ = NativeMethods.DeleteObject(bitmap);
        }
    }

    /// <summary>Runs bitmaps of other depths and kinds: 24 bit, indexed, and a device dependent bitmap.</summary>
    /// <param name="lines">Receives the observations.</param>
    private static void RunVariants(List<string> lines)
    {
        var deep = CreateDeepBitmap();
        var indexed = CreateIndexedBitmap();
        var pixels = new byte[Width * Height * PixelBytes];
        nint device;
        fixed (byte* first = pixels)
        {
            FillPattern(first);
            device = NativeMethods.CreateBitmap(Width, Height, 1, PixelBytes * BitsPerByte, first);
        }

        try
        {
            Describe("hbitmap24 all", () => Imaging.CreateBitmapSourceFromHBitmap(deep, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()), lines);
            Describe("hbitmap24 scaled", () => Imaging.CreateBitmapSourceFromHBitmap(deep, 0, Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight(Part, Part)), lines);
            Describe("hbitmap8 all", () => Imaging.CreateBitmapSourceFromHBitmap(indexed, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()), lines);
            Describe("hbitmap8 part", () => Imaging.CreateBitmapSourceFromHBitmap(indexed, 0, new(1, 1, Part, Part), BitmapSizeOptions.FromEmptyOptions()), lines);
            Describe("ddb all", () => Imaging.CreateBitmapSourceFromHBitmap(device, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()), lines);
        }
        finally
        {
            _ = NativeMethods.DeleteObject(deep);
            _ = NativeMethods.DeleteObject(indexed);
            _ = NativeMethods.DeleteObject(device);
        }
    }

    /// <summary>Makes a 24 bit device independent bitmap with a known pattern.</summary>
    /// <returns>The bitmap handle.</returns>
    private static nint CreateDeepBitmap()
    {
        var header = stackalloc int[HeaderSize / sizeof(int)];
        header[0] = HeaderSize;
        header[1] = Width;
        header[2] = Height;
        header[3] = 1 | (Depth24 << 16);
        nint bits;
        var bitmap = NativeMethods.CreateDIBSection(0, header, 0, &bits, 0, 0);
        var bytes = (byte*)bits;
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var pixel = bytes + (((y * Width) + x) * Bytes24);
                pixel[0] = (byte)(x * BlueStep);
                pixel[1] = (byte)(y * GreenStep);
                pixel[2] = Red;
            }
        }

        return bitmap;
    }

    /// <summary>Makes an 8 bit device independent bitmap with a color table.</summary>
    /// <returns>The bitmap handle.</returns>
    private static nint CreateIndexedBitmap()
    {
        var header = stackalloc int[(HeaderSize / sizeof(int)) + TableSize];
        header[0] = HeaderSize;
        header[1] = Width;
        header[2] = Height;
        header[3] = 1 | (Depth8 << 16);
        header[8] = TableSize;
        for (var i = 0; i < TableSize; i++)
        {
            header[(HeaderSize / sizeof(int)) + i] = ((i * TableStep) << 16) | ((ChannelMax - (i * TableStep)) << 8) | i;
        }

        nint bits;
        var bitmap = NativeMethods.CreateDIBSection(0, header, 0, &bits, 0, 0);
        var bytes = (byte*)bits;
        for (var i = 0; i < Width * Height; i++)
        {
            bytes[i] = (byte)i;
        }

        return bitmap;
    }

    /// <summary>Runs a native icon through the creation call.</summary>
    /// <param name="lines">Receives the observations.</param>
    private static void RunHIcon(List<string> lines)
    {
        var color = CreatePatternBitmap();
        var maskBits = new byte[Height * PixelBytes];
        nint icon;
        fixed (byte* mask = maskBits)
        {
            var monochrome = NativeMethods.CreateBitmap(Width, Height, 1, 1, mask);
            var info = new IconInfo { IsIcon = 1, Mask = monochrome, Color = color };
            icon = NativeMethods.CreateIconIndirect(&info);
            _ = NativeMethods.DeleteObject(monochrome);
        }

        _ = NativeMethods.DeleteObject(color);
        try
        {
            Describe("hicon all", () => Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()), lines);
            Describe("hicon part", () => Imaging.CreateBitmapSourceFromHIcon(icon, new(1, 0, Part, Part), BitmapSizeOptions.FromEmptyOptions()), lines);
        }
        finally
        {
            _ = NativeMethods.DestroyIcon(icon);
        }
    }

    /// <summary>Runs a memory section through the creation call and watches it change.</summary>
    /// <param name="lines">Receives the observations.</param>
    private static void RunSection(List<string> lines)
    {
        var size = Width * Height * PixelBytes;
        var section = NativeMethods.CreateFileMapping(PagingFile, 0, ReadWrite, 0, (uint)size, null);
        var view = (byte*)NativeMethods.MapViewOfFile(section, MapAllAccess, 0, 0, (nuint)size);
        try
        {
            FillPattern(view);
            var source = Imaging.CreateBitmapSourceFromMemorySection(section, Width, Height, PixelFormats.Bgr32, Width * PixelBytes, 0);
            lines.Add($"section type: {source.GetType().Name}");
            Describe("section bgr32", source, lines);
            view[0] = 0xAB;
            Describe("section after write", source, lines);
            if (source is InteropBitmap interop)
            {
                interop.Invalidate();
                Describe("section after invalidate", interop, lines);
            }

            const int offset = PixelBytes * Width;
            Describe("section offset", () => Imaging.CreateBitmapSourceFromMemorySection(section, Width, Part, PixelFormats.Pbgra32, Width * PixelBytes, offset), lines);
        }
        finally
        {
            _ = NativeMethods.UnmapViewOfFile((nint)view);
            _ = NativeMethods.CloseHandle(section);
        }
    }

    /// <summary>Runs the arguments that WPF rejects.</summary>
    /// <param name="lines">Receives the observations.</param>
    private static void RunArguments(List<string> lines)
    {
        Observe("hbitmap zero", static () => Imaging.CreateBitmapSourceFromHBitmap(0, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()), lines);
        Observe("hicon zero", static () => Imaging.CreateBitmapSourceFromHIcon(0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()), lines);
        Observe("section zero", static () => Imaging.CreateBitmapSourceFromMemorySection(0, Width, Height, PixelFormats.Bgr32, Width * PixelBytes, 0), lines);
        Observe("hbitmap invalid", static () => Imaging.CreateBitmapSourceFromHBitmap(1, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()), lines);
    }

    /// <summary>Runs one call and records its exception type, or that it succeeded.</summary>
    /// <param name="name">The name of the observation.</param>
    /// <param name="call">The call.</param>
    /// <param name="lines">Receives the line.</param>
    private static void Observe(string name, Func<object> call, List<string> lines)
    {
        try
        {
            _ = call();
            lines.Add($"{name}: ok");
        }
        catch (Exception exception)
        {
            lines.Add($"{name}: {exception.GetType().Name} {exception.HResult:X8}");
        }
    }

    /// <summary>The <c>ICONINFO</c> structure.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct IconInfo
    {
        /// <summary>Gets or sets whether this is an icon rather than a cursor.</summary>
        internal int IsIcon { get; set; }

        /// <summary>Gets or sets the x position of the hot spot.</summary>
        internal int HotspotX { get; set; }

        /// <summary>Gets or sets the y position of the hot spot.</summary>
        internal int HotspotY { get; set; }

        /// <summary>Gets or sets the mask bitmap.</summary>
        internal nint Mask { get; set; }

        /// <summary>Gets or sets the color bitmap.</summary>
        internal nint Color { get; set; }
    }

    /// <summary>The functions of Windows that the scenarios call.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates a device independent bitmap.</summary>
        /// <param name="device">The device context, or 0.</param>
        /// <param name="header">The bitmap information.</param>
        /// <param name="usage">The color usage.</param>
        /// <param name="bits">Receives the pixels.</param>
        /// <param name="section">The section, or 0.</param>
        /// <param name="offset">The offset in the section.</param>
        /// <returns>The bitmap.</returns>
        [LibraryImport("gdi32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint CreateDIBSection(nint device, int* header, uint usage, nint* bits, nint section, uint offset);

        /// <summary>Creates a bitmap.</summary>
        /// <param name="width">The width.</param>
        /// <param name="height">The height.</param>
        /// <param name="planes">The planes.</param>
        /// <param name="bitsPerPixel">The bits of a pixel.</param>
        /// <param name="bits">The pixels.</param>
        /// <returns>The bitmap.</returns>
        [LibraryImport("gdi32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint CreateBitmap(int width, int height, uint planes, uint bitsPerPixel, byte* bits);

        /// <summary>Deletes a GDI object.</summary>
        /// <param name="handle">The handle.</param>
        /// <returns>Whether it was deleted.</returns>
        [LibraryImport("gdi32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int DeleteObject(nint handle);

        /// <summary>Creates an icon.</summary>
        /// <param name="info">The icon information.</param>
        /// <returns>The icon.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint CreateIconIndirect(IconInfo* info);

        /// <summary>Destroys an icon.</summary>
        /// <param name="icon">The icon.</param>
        /// <returns>Whether it was destroyed.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int DestroyIcon(nint icon);

        /// <summary>Creates a file mapping.</summary>
        /// <param name="file">The file, or the paging file.</param>
        /// <param name="attributes">The security attributes.</param>
        /// <param name="protection">The protection.</param>
        /// <param name="high">The high size.</param>
        /// <param name="low">The low size.</param>
        /// <param name="name">The name.</param>
        /// <returns>The mapping.</returns>
        [LibraryImport("kernel32.dll", EntryPoint = "CreateFileMappingW", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint CreateFileMapping(nint file, nint attributes, uint protection, uint high, uint low, string? name);

        /// <summary>Maps a view of a file mapping.</summary>
        /// <param name="mapping">The mapping.</param>
        /// <param name="access">The access.</param>
        /// <param name="high">The high offset.</param>
        /// <param name="low">The low offset.</param>
        /// <param name="bytes">The size.</param>
        /// <returns>The view.</returns>
        [LibraryImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint MapViewOfFile(nint mapping, uint access, uint high, uint low, nuint bytes);

        /// <summary>Unmaps a view.</summary>
        /// <param name="view">The view.</param>
        /// <returns>Whether it was unmapped.</returns>
        [LibraryImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int UnmapViewOfFile(nint view);

        /// <summary>Closes a handle.</summary>
        /// <param name="handle">The handle.</param>
        /// <returns>Whether it was closed.</returns>
        [LibraryImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int CloseHandle(nint handle);
    }
}
