// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;
using RPF.Platform.Windows.Interop;
using SkiaSharp;

namespace RPF.Platform.Windows;

/// <summary>Copies and pastes through the Win32 clipboard, mapping the host's formats to Windows formats.</summary>
internal sealed unsafe class WindowsClipboard
{
    /// <summary>The number of attempts to open a clipboard another process holds.</summary>
    private const int OpenAttempts = 10;

    /// <summary>The milliseconds between open attempts.</summary>
    private const int OpenRetryMilliseconds = 10;

    /// <summary>The longest format name read, in characters.</summary>
    private const int MaximumFormatName = 256;

    /// <summary>The registered format name for PNG.</summary>
    private const string PngFormat = "PNG";

    /// <summary>The registered format name for HTML.</summary>
    private const string HtmlFormat = "HTML Format";

    /// <summary>The registered format name for rich text.</summary>
    private const string RichTextFormat = "Rich Text Format";

    /// <summary>The format that carries the host's original encoded bitmap.</summary>
    private const string EncodedBitmap = "application/x-rpf-bitmap-encoded";

    /// <summary>The host format name for Unicode text.</summary>
    private const string UnicodeTextName = "UnicodeText";

    /// <summary>The host format name for plain text.</summary>
    private const string TextName = "Text";

    /// <summary>The host format name for bitmaps.</summary>
    private const string BitmapName = "Bitmap";

    /// <summary>The marker that starts the HTML fragment.</summary>
    private const string StartFragment = "<!--StartFragment-->";

    /// <summary>The marker that ends the HTML fragment.</summary>
    private const string EndFragment = "<!--EndFragment-->";

    /// <summary>The markup written before an HTML fragment.</summary>
    private const string FragmentPrefix = $"<html><body>{StartFragment}";

    /// <summary>The markup written after an HTML fragment.</summary>
    private const string FragmentSuffix = $"{EndFragment}</body></html>";

    /// <summary>The quality passed to the PNG encoder; PNG is lossless, so the value only has to be valid.</summary>
    private const int PngQuality = 100;

    /// <summary>The bytes in one 32-bit pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The bits in one 32-bit pixel.</summary>
    private const ushort BitsPerPixel = 32;

    /// <summary>The size of a BITMAPFILEHEADER, which a device-independent bitmap lacks.</summary>
    private const int BitmapFileHeaderSize = 14;

    /// <summary>The "BM" signature as a little-endian word.</summary>
    private const ushort BitmapSignature = 0x4D42;

    /// <summary>The CF_HTML header with fixed-width offsets, so the header length does not depend on the offsets.</summary>
    private static readonly CompositeFormat HtmlHeader = CompositeFormat.Parse(
        "Version:0.9\r\nStartHTML:{0:D10}\r\nEndHTML:{1:D10}\r\nStartFragment:{2:D10}\r\nEndFragment:{3:D10}\r\n");

    /// <summary>The window that owns clipboard contents this process publishes.</summary>
    private nint _owner;

    /// <summary>Wraps an HTML fragment in the CF_HTML header with byte offsets.</summary>
    /// <param name="fragment">The HTML fragment.</param>
    /// <returns>The CF_HTML bytes, UTF-8 encoded.</returns>
    internal static byte[] HtmlEnvelope(string fragment)
    {
        var body = FragmentPrefix + fragment + FragmentSuffix;
        var headerLength = string.Format(CultureInfo.InvariantCulture, HtmlHeader, 0, 0, 0, 0).Length;
        var bodyLength = Encoding.UTF8.GetByteCount(body);
        var startFragment = headerLength + Encoding.UTF8.GetByteCount(FragmentPrefix);
        var endFragment = startFragment + Encoding.UTF8.GetByteCount(fragment);
        var header = string.Format(CultureInfo.InvariantCulture, HtmlHeader, headerLength, headerLength + bodyLength, startFragment, endFragment);
        return Encoding.UTF8.GetBytes(header + body);
    }

    /// <summary>Extracts the fragment from CF_HTML data.</summary>
    /// <param name="data">The CF_HTML bytes.</param>
    /// <returns>The fragment text, or the whole document when no markers are found.</returns>
    internal static string HtmlFragment(ReadOnlySpan<byte> data)
    {
        var text = Encoding.UTF8.GetString(data);
        var start = text.IndexOf(StartFragment, StringComparison.Ordinal);
        var end = text.IndexOf(EndFragment, StringComparison.Ordinal);
        return start < 0 || end < start ? text : text[(start + StartFragment.Length)..end];
    }

    /// <summary>Publishes records, replacing the clipboard.</summary>
    /// <param name="records">The format names and data.</param>
    /// <returns>Whether every format was published.</returns>
    internal bool Set(List<(string Name, byte[] Data)> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        if (!Open())
        {
            return false;
        }

        try
        {
            return UnsafeNativeMethods.EmptyClipboard() != 0 && PublishAll(records);
        }
        finally
        {
            _ = UnsafeNativeMethods.CloseClipboard();
        }
    }

    /// <summary>Empties the clipboard.</summary>
    /// <returns>Whether it was emptied.</returns>
    internal bool Clear()
    {
        if (!Open())
        {
            return false;
        }

        try
        {
            return UnsafeNativeMethods.EmptyClipboard() != 0;
        }
        finally
        {
            _ = UnsafeNativeMethods.CloseClipboard();
        }
    }

    /// <summary>Reads the clipboard into host records.</summary>
    /// <returns>The records, or null when the clipboard cannot be read.</returns>
    internal List<(string Name, byte[] Data)>? Get()
    {
        if (!Open())
        {
            return null;
        }

        try
        {
            return ReadAll();
        }
        finally
        {
            _ = UnsafeNativeMethods.CloseClipboard();
        }
    }

    /// <summary>Builds a bottom-up 32-bit device-independent bitmap.</summary>
    /// <param name="bitmap">The decoded image.</param>
    /// <returns>The DIB bytes: a header followed by pixels.</returns>
    private static byte[] BuildDib(SKBitmap bitmap)
    {
        using var converted = bitmap.Copy(SKColorType.Bgra8888);
        var width = converted.Width;
        var height = converted.Height;
        var headerSize = sizeof(BitmapInfoHeader);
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

    /// <summary>Registers a clipboard format by name.</summary>
    /// <param name="name">The format name.</param>
    /// <returns>The format id.</returns>
    private static uint Register(string name) => UnsafeNativeMethods.RegisterClipboardFormat(name);

    /// <summary>Publishes text as CF_UNICODETEXT.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Whether it was published.</returns>
    private static bool PutText(string text) =>
        PutBytes(Win32.ClipboardUnicodeText, Encoding.Unicode.GetBytes(text), sizeof(char));

    /// <summary>Copies bytes into global memory and hands it to the clipboard.</summary>
    /// <param name="format">The clipboard format.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="terminatorBytes">The number of zero bytes to append.</param>
    /// <returns>Whether the clipboard accepted the data.</returns>
    private static bool PutBytes(uint format, byte[] data, int terminatorBytes)
    {
        if (format == 0)
        {
            return false;
        }

        var memory = UnsafeNativeMethods.GlobalAlloc(Win32.GlobalMoveable, (nuint)(data.Length + terminatorBytes));
        if (memory == 0)
        {
            return false;
        }

        var address = UnsafeNativeMethods.GlobalLock(memory);
        if (address == 0)
        {
            _ = UnsafeNativeMethods.GlobalFree(memory);
            return false;
        }

        var destination = new Span<byte>((void*)address, data.Length + terminatorBytes);
        destination.Clear();
        data.CopyTo(destination);
        _ = UnsafeNativeMethods.GlobalUnlock(memory);
        if (UnsafeNativeMethods.SetClipboardData(format, memory) != 0)
        {
            return true;
        }

        _ = UnsafeNativeMethods.GlobalFree(memory);
        return false;
    }

    /// <summary>Reads global memory from the clipboard.</summary>
    /// <param name="format">The clipboard format.</param>
    /// <returns>A copy of the bytes, or null.</returns>
    private static byte[]? GetBytes(uint format)
    {
        var memory = UnsafeNativeMethods.GetClipboardData(format);
        if (memory == 0)
        {
            return null;
        }

        var size = (int)UnsafeNativeMethods.GlobalSize(memory);
        var address = UnsafeNativeMethods.GlobalLock(memory);
        if (address == 0)
        {
            return null;
        }

        try
        {
            return new ReadOnlySpan<byte>((void*)address, size).ToArray();
        }
        finally
        {
            _ = UnsafeNativeMethods.GlobalUnlock(memory);
        }
    }

    /// <summary>Gets the name of a clipboard format.</summary>
    /// <param name="format">The format id.</param>
    /// <returns>The registered name, or null for standard formats.</returns>
    private static string? FormatName(uint format)
    {
        var buffer = stackalloc char[MaximumFormatName];
        var length = UnsafeNativeMethods.GetClipboardFormatName(format, buffer, MaximumFormatName);
        return length > 0 ? new string(buffer, 0, length) : null;
    }

    /// <summary>Trims a trailing NUL, as clipboard text and markup formats are NUL terminated.</summary>
    /// <param name="data">The bytes.</param>
    /// <returns>The bytes without a trailing NUL.</returns>
    private static byte[] TrimTerminator(byte[] data) => data.Length > 0 && data[^1] == 0 ? data[..^1] : data;

    /// <summary>Reads every available format into host records.</summary>
    /// <returns>The records, or null when the clipboard is empty.</returns>
    private static List<(string Name, byte[] Data)>? ReadAll()
    {
        List<(string Name, byte[] Data)> records = [];
        var text = UnsafeNativeMethods.IsClipboardFormatAvailable(Win32.ClipboardUnicodeText) != 0
            ? GetBytes(Win32.ClipboardUnicodeText)
            : null;
        if (text is not null)
        {
            records.Add((UnicodeTextName, Encoding.UTF8.GetBytes(Encoding.Unicode.GetString(text).TrimEnd('\0'))));
        }

        for (var format = UnsafeNativeMethods.EnumClipboardFormats(0); format != 0; format = UnsafeNativeMethods.EnumClipboardFormats(format))
        {
            AddRegistered(records, format);
        }

        AddBitmap(records);
        return records.Count == 0 ? null : records;
    }

    /// <summary>Adds a registered format to the records.</summary>
    /// <param name="records">The records.</param>
    /// <param name="format">The format id.</param>
    private static void AddRegistered(List<(string Name, byte[] Data)> records, uint format)
    {
        var name = FormatName(format);
        if (name is null or PngFormat or EncodedBitmap)
        {
            return;
        }

        var data = GetBytes(format);
        if (data is null)
        {
            return;
        }

        var value = name switch
        {
            HtmlFormat => Encoding.UTF8.GetBytes(HtmlFragment(data)),
            RichTextFormat => TrimTerminator(data),
            _ => data,
        };
        records.Add((name, value));
    }

    /// <summary>Adds the clipboard image, preferring the host's original encoding, then PNG, then a device-independent bitmap.</summary>
    /// <param name="records">The records.</param>
    private static void AddBitmap(List<(string Name, byte[] Data)> records)
    {
        var data = ReadFormat(Register(EncodedBitmap)) ?? ReadFormat(Register(PngFormat)) ?? ReadDib();
        if (data is null)
        {
            return;
        }

        records.Add((BitmapName, data));
    }

    /// <summary>Reads a format if it is available.</summary>
    /// <param name="format">The format id.</param>
    /// <returns>The bytes, or null.</returns>
    private static byte[]? ReadFormat(uint format) =>
        UnsafeNativeMethods.IsClipboardFormatAvailable(format) != 0 ? GetBytes(format) : null;

    /// <summary>Converts a clipboard device-independent bitmap to PNG.</summary>
    /// <returns>The PNG bytes, or null when no bitmap is available or it cannot be decoded.</returns>
    private static byte[]? ReadDib()
    {
        var dib = ReadFormat(Win32.ClipboardDib);
        if (dib is null || dib.Length < sizeof(BitmapInfoHeader))
        {
            return null;
        }

        var file = new byte[BitmapFileHeaderSize + dib.Length];
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(0, sizeof(ushort)), BitmapSignature);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(sizeof(ushort) + sizeof(uint)), BitmapFileHeaderSize + MemoryMarshal.Read<BitmapInfoHeader>(dib).Size);
        dib.CopyTo(file, BitmapFileHeaderSize);
        using var bitmap = SKBitmap.Decode(file);
        if (bitmap is null)
        {
            return null;
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, PngQuality);
        return png.ToArray();
    }

    /// <summary>Publishes each record in the order that keeps images from clearing other formats.</summary>
    /// <param name="records">The records.</param>
    /// <returns>Whether every record was published.</returns>
    private static bool PublishAll(List<(string Name, byte[] Data)> records)
    {
        foreach (var (name, data) in records)
        {
            if (name == BitmapName && !PublishBitmap(data))
            {
                return false;
            }
        }

        foreach (var (name, data) in records)
        {
            if (name != BitmapName && !PublishRecord(name, data))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Publishes one non-image record.</summary>
    /// <param name="name">The host format name.</param>
    /// <param name="data">The data.</param>
    /// <returns>Whether it was published.</returns>
    private static bool PublishRecord(string name, byte[] data) => name switch
    {
        UnicodeTextName or TextName => PutText(Encoding.UTF8.GetString(data)),
        HtmlFormat => PutBytes(Register(HtmlFormat), HtmlEnvelope(Encoding.UTF8.GetString(data)), 1),
        RichTextFormat => PutBytes(Register(name), data, 1),
        _ => PutBytes(Register(name), data, 0),
    };

    /// <summary>Publishes an encoded image as PNG, a device-independent bitmap and the original bytes.</summary>
    /// <param name="encoded">The encoded image.</param>
    /// <returns>Whether it was published.</returns>
    private static bool PublishBitmap(byte[] encoded)
    {
        using var bitmap = SKBitmap.Decode(encoded);
        if (bitmap is null)
        {
            return false;
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, PngQuality);
        return PutBytes(Register(PngFormat), png.ToArray(), 0)
            && PutBytes(Win32.ClipboardDib, BuildDib(bitmap), 0)
            && PutBytes(Register(EncodedBitmap), encoded, 0);
    }

    /// <summary>Opens the clipboard, retrying while another process holds it.</summary>
    /// <returns>Whether it opened.</returns>
    private bool Open()
    {
        _owner = _owner == 0 ? WindowsWindow.CreateHiddenOwner() : _owner;
        for (var attempt = 0; attempt < OpenAttempts; attempt++)
        {
            if (UnsafeNativeMethods.OpenClipboard(_owner) != 0)
            {
                return true;
            }

            Thread.Sleep(OpenRetryMilliseconds);
        }

        return false;
    }
}
