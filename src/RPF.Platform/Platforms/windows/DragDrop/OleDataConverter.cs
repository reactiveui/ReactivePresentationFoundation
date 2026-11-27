// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Input;
using RPF.Platform.Windows.Interop;
using SkiaSharp;

namespace RPF.Platform.Windows;

/// <summary>Converts between the records of dragged data (UTF-8 text, paths separated by a line feed, encoded images) and the memory that clipboard formats carry.</summary>
internal static class OleDataConverter
{
    /// <summary>The bytes of the BMP file header that a device-independent bitmap does not have.</summary>
    private const int BitmapFileHeaderSize = ClipboardDib.FileHeaderSize;

    /// <summary>The bytes in one 32-bit pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The offset of the alpha byte in a BGRA pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The value of a fully opaque alpha byte.</summary>
    private const byte Opaque = 0xFF;

    /// <summary>The bits in one 32-bit pixel.</summary>
    private const ushort BitsPerPixel = 32;

    /// <summary>The characters that separate paths in a file drop record.</summary>
    private static readonly char[] PathSeparators = ['\n', '\0'];

    /// <summary>Gets the encoding of ANSI or OEM text.</summary>
    /// <param name="codePage">The code page.</param>
    /// <returns>The encoding, or Latin-1 when the code page is unknown.</returns>
    internal static Encoding CodePageEncoding(int codePage)
    {
        try
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(codePage);
        }
        catch (ArgumentException)
        {
            return Encoding.Latin1;
        }
        catch (NotSupportedException)
        {
            return Encoding.Latin1;
        }
    }

    /// <summary>Renders a record as the memory of a clipboard format.</summary>
    /// <param name="format">The clipboard format id.</param>
    /// <param name="record">The name of the record.</param>
    /// <param name="data">The bytes of the record.</param>
    /// <param name="services">The operating system services, which name the code pages.</param>
    /// <returns>The bytes to place in global memory, or null when the record cannot be rendered.</returns>
    internal static byte[]? ToPayload(ushort format, string record, byte[] data, IOleServices services) => format switch
    {
        OleConstants.FormatUnicodeText => WithTerminator(Encoding.Unicode.GetBytes(Encoding.UTF8.GetString(data)), sizeof(char)),
        OleConstants.FormatText => WithTerminator(CodePageEncoding(services.AnsiCodePage).GetBytes(Encoding.UTF8.GetString(data)), 1),
        OleConstants.FormatOemText => WithTerminator(CodePageEncoding(services.OemCodePage).GetBytes(Encoding.UTF8.GetString(data)), 1),
        OleConstants.FormatDrop => ClipboardFileList.ToDropFiles(SplitPaths(data)),
        OleConstants.FormatDib => BitmapToDib(data),
        _ => RegisteredPayload(record, data),
    };

    /// <summary>Converts the memory of a clipboard format to a record.</summary>
    /// <param name="name">The framework format name.</param>
    /// <param name="payload">The memory of the format.</param>
    /// <param name="services">The operating system services, which name the code pages.</param>
    /// <returns>The bytes of the record, or null when the memory does not hold a valid value.</returns>
    internal static byte[]? ToRecord(string name, ReadOnlySpan<byte> payload, IOleServices services) => name switch
    {
        OleFormatMap.UnicodeText => Encoding.UTF8.GetBytes(UnicodeString(payload)),
        OleFormatMap.Text => Encoding.UTF8.GetBytes(CodePageEncoding(services.AnsiCodePage).GetString(UntilNul(payload))),
        OleFormatMap.OemText => Encoding.UTF8.GetBytes(CodePageEncoding(services.OemCodePage).GetString(UntilNul(payload))),
        OleFormatMap.FileDrop => FileRecord(payload),
        OleFormatMap.Bitmap => ClipboardDib.ToBitmapFile(payload),
        OleFormatMap.Html => Encoding.UTF8.GetBytes(ClipboardHtml.Fragment(payload)),
        OleFormatMap.Rtf or OleFormatMap.Xaml => TrimNul(payload),
        _ => payload.ToArray(),
    };

    /// <summary>Splits a file drop record into paths.</summary>
    /// <param name="record">The UTF-8 paths, separated by line feeds or NUL characters.</param>
    /// <returns>The paths, without empty entries.</returns>
    internal static List<string> SplitPaths(ReadOnlySpan<byte> record) =>
        [.. Encoding.UTF8.GetString(record).Split(PathSeparators, StringSplitOptions.RemoveEmptyEntries)];

    /// <summary>Makes the pixels of a 32-bit bitmap opaque when no pixel has an alpha value, as GDI leaves the alpha of bitmaps that have none.</summary>
    /// <param name="pixels">The BGRA pixels.</param>
    internal static void MakeOpaqueWhenNoAlpha(Span<byte> pixels)
    {
        for (var index = AlphaOffset; index < pixels.Length; index += BytesPerPixel)
        {
            if (pixels[index] != 0)
            {
                return;
            }
        }

        for (var index = AlphaOffset; index < pixels.Length; index += BytesPerPixel)
        {
            pixels[index] = Opaque;
        }
    }

    /// <summary>Converts an encoded image to a device-independent bitmap: a BMP file loses its file header, other encodings are decoded to 32-bit pixels.</summary>
    /// <param name="encoded">The encoded image.</param>
    /// <returns>The DIB bytes, or null when the image cannot be decoded.</returns>
    internal static byte[]? BitmapToDib(byte[] encoded)
    {
        if (encoded.Length > BitmapFileHeaderSize && encoded[0] == (byte)'B' && encoded[1] == (byte)'M')
        {
            return encoded[BitmapFileHeaderSize..];
        }

        using var image = SKImage.FromEncodedData(encoded);
        using var bitmap = image is null ? null : SKBitmap.FromImage(image);
        return bitmap is null ? null : BuildDib(bitmap);
    }

    /// <summary>Renders a record of a registered format.</summary>
    /// <param name="record">The name of the record.</param>
    /// <param name="data">The bytes of the record.</param>
    /// <returns>The bytes to place in global memory.</returns>
    private static byte[] RegisteredPayload(string record, byte[] data) => record switch
    {
        OleFormatMap.Html => WithTerminator(ClipboardHtml.Envelope(Encoding.UTF8.GetString(data)), 1),
        OleFormatMap.Rtf or OleFormatMap.Xaml => WithTerminator(data, 1),
        _ => data,
    };

    /// <summary>Appends zero bytes.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="count">The number of zero bytes.</param>
    /// <returns>The bytes followed by the terminator.</returns>
    private static byte[] WithTerminator(byte[] data, int count)
    {
        var result = new byte[data.Length + count];
        data.CopyTo(result, 0);
        return result;
    }

    /// <summary>Reads UTF-16 text up to the first NUL character.</summary>
    /// <param name="payload">The memory, which may be longer than the text.</param>
    /// <returns>The text.</returns>
    private static string UnicodeString(ReadOnlySpan<byte> payload)
    {
        var text = MemoryMarshal.Cast<byte, char>(payload[..(payload.Length & ~1)]);
        var end = text.IndexOf('\0');
        return new(end < 0 ? text : text[..end]);
    }

    /// <summary>Gets the bytes before the first NUL.</summary>
    /// <param name="payload">The memory.</param>
    /// <returns>The bytes.</returns>
    private static ReadOnlySpan<byte> UntilNul(ReadOnlySpan<byte> payload)
    {
        var end = payload.IndexOf((byte)0);
        return end < 0 ? payload : payload[..end];
    }

    /// <summary>Removes trailing NUL bytes.</summary>
    /// <param name="payload">The memory.</param>
    /// <returns>A copy without the trailing NULs.</returns>
    private static byte[] TrimNul(ReadOnlySpan<byte> payload) => payload.TrimEnd((byte)0).ToArray();

    /// <summary>Converts a DROPFILES structure to a file drop record.</summary>
    /// <param name="payload">The memory.</param>
    /// <returns>The record, or null when there are no paths.</returns>
    private static byte[]? FileRecord(ReadOnlySpan<byte> payload)
    {
        var paths = ClipboardFileList.FromDropFiles(payload);
        return paths.Count == 0 ? null : Encoding.UTF8.GetBytes(string.Join('\n', paths));
    }

    /// <summary>Builds a bottom-up 32-bit device-independent bitmap.</summary>
    /// <param name="bitmap">The decoded image.</param>
    /// <returns>The DIB bytes: a header followed by pixels.</returns>
    private static byte[] BuildDib(SKBitmap bitmap)
    {
        using var converted = bitmap.Copy(SKColorType.Bgra8888);
        var width = converted.Width;
        var height = converted.Height;
        var headerSize = Unsafe.SizeOf<BitmapInfoHeader>();
        var result = new byte[headerSize + (width * height * BytesPerPixel)];
        BitmapInfoHeader header = new()
        {
            Size = (uint)headerSize,
            Width = width,
            Height = height,
            Planes = 1,
            BitCount = BitsPerPixel,
            Compression = Win32.BiRgb,
        };
        MemoryMarshal.Write(result, in header);
        var pixels = converted.GetPixelSpan();
        var stride = width * BytesPerPixel;
        for (var row = 0; row < height; row++)
        {
            pixels.Slice(row * stride, stride).CopyTo(result.AsSpan(headerSize + ((height - 1 - row) * stride), stride));
        }

        return result;
    }
}
