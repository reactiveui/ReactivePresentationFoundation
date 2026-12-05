// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Transfers clipboard representations through the native OS bridge.</summary>
public sealed class PlatformClipboardBackend : IClipboardBackend
{
    /// <summary>Limits the number of clipboard representations.</summary>
    private const int MaximumFormats = 1024;

    /// <summary>The native status when clipboard persistence is unavailable.</summary>
    private const int PersistenceUnavailable = -3;

    /// <summary>Supplies the platform clipboard services.</summary>
    private readonly INativeWindowBackend _backend;

    /// <summary>Guards the published data object and its packet.</summary>
    private readonly Lock _gate = new();

    /// <summary>The data object this backend last published, with its custom objects, until the clipboard changes.</summary>
    private IDataObject? _published;

    /// <summary>The packet of the last publication, to tell whether the clipboard still holds it.</summary>
    private byte[] _publishedPacket = [];

    /// <summary>Initializes a new instance of the <see cref="PlatformClipboardBackend"/> class over a specific platform backend.</summary>
    /// <param name="backend">The native clipboard services.</param>
    internal PlatformClipboardBackend(INativeWindowBackend backend)
    {
        ArgumentNullException.ThrowIfNull(backend);
        _backend = backend;
    }

    /// <inheritdoc />
    public IDataObject GetDataObject()
    {
        if (_backend is INativeClipboardOwnership owner && owner.IsClipboardCurrent())
        {
            lock (_gate)
            {
                if (_published is not null)
                {
                    return _published;
                }
            }
        }

        Check(_backend.GetClipboard(out var bytes));
        var packet = bytes!;
        lock (_gate)
        {
            if (_published is not null && packet.AsSpan().SequenceEqual(_publishedPacket))
            {
                return _published;
            }
        }

        var records = ClipboardPacket.Decode(packet) ?? throw new InvalidDataException("Invalid clipboard packet.");
        var result = new DataObject();
        foreach (var (name, data) in records)
        {
            result.SetData(name, Decode(name, data), true);
        }

        return result;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Formats whose value is text, bytes, a stream, a file list or an image cross the process boundary. Any other object is kept in this process
    /// and returned to it as long as the clipboard is unchanged. On Windows the formats are rendered when another process asks for them, and
    /// <paramref name="copy"/> renders them at once so the content stays after exit; elsewhere the formats are rendered when this is called and
    /// <paramref name="copy"/> only matters for platforms that need a clipboard manager to keep the content after exit.
    /// </remarks>
    public void SetDataObject(IDataObject data, bool copy)
    {
        ArgumentNullException.ThrowIfNull(data);
        List<(string Name, byte[] Data)> records = [];
        foreach (var format in data.GetFormats(false))
        {
            var value = data.GetData(format, false);
            if (format == Windows.OleFormatMap.FileContents && StreamRecords.TryAddFileContents(records, value))
            {
                continue;
            }

            if (TryEncode(data, format, value, out var name, out var bytes) && records.Count < MaximumFormats)
            {
                records.Add((name, bytes));
            }
        }

        var packet = ClipboardPacket.Encode(records);
        Check(_backend.SetClipboard(packet, copy));
        lock (_gate)
        {
            _published = data;
            _publishedPacket = packet;
        }
    }

    /// <inheritdoc />
    public void Clear()
    {
        Check(_backend.ClearClipboard());
        lock (_gate)
        {
            _published = null;
            _publishedPacket = [];
        }
    }

    /// <summary>Identifies UTF-8 text representations.</summary>
    /// <param name="format">The format name.</param>
    /// <returns>Whether the payload is text.</returns>
    private static bool IsText(string format) => format == DataFormats.Text || format == DataFormats.UnicodeText
        || format == DataFormats.Rtf || format == DataFormats.Html || format == DataFormats.CommaSeparatedValue || format == DataFormats.Xaml;

    /// <summary>Encodes one value as a packet record.</summary>
    /// <param name="data">The data object that holds the value.</param>
    /// <param name="format">The format name.</param>
    /// <param name="value">The value.</param>
    /// <param name="name">The record name.</param>
    /// <param name="bytes">The record data.</param>
    /// <returns>Whether the value has a form another process can read.</returns>
    private static bool TryEncode(IDataObject data, string format, object? value, out string name, out byte[] bytes)
    {
        name = format;
        bytes = [];
        if (value is System.Windows.Media.Imaging.BitmapSource image)
        {
            name = DataFormats.Bitmap;
            bytes = image.GetEncodedBytes();
            return true;
        }

        var encoded = EncodeKnown(format, value);
        if (encoded is null)
        {
            return RPF.Presentation.DataObjectSerialization.TryEncode(data, format, out bytes);
        }

        bytes = encoded;
        return true;
    }

    /// <summary>Encodes a value that has a plain form: text, bytes, a stream or a file list.</summary>
    /// <param name="format">The format name.</param>
    /// <param name="value">The value.</param>
    /// <returns>The record data, or null when the value has no plain form.</returns>
    private static byte[]? EncodeKnown(string format, object? value)
    {
        var files = format == DataFormats.FileDrop;
        return value switch
        {
            string[] paths when files => ClipboardFileList.EncodeRecord(paths),
            string path when files => ClipboardFileList.EncodeRecord([path]),
            string text => Encoding.UTF8.GetBytes(text),
            byte[] buffer => buffer,
            Stream { CanRead: true } stream => StreamRecords.ReadAll(stream),
            _ => null,
        };
    }

    /// <summary>Decodes the data of a bitmap record.</summary>
    /// <param name="data">The record data.</param>
    /// <returns>The image, or the bytes when they do not decode.</returns>
    private static object DecodeBitmap(byte[] data)
    {
        try
        {
            return System.Windows.Media.Imaging.BitmapSource.Decode(data);
        }
        catch (Exception exception) when (exception is NotSupportedException or InvalidOperationException or ArgumentException or FormatException or IOException)
        {
            return data;
        }
    }

    /// <summary>Decodes one packet record into the value its format stands for.</summary>
    /// <param name="name">The record name.</param>
    /// <param name="data">The record data.</param>
    /// <returns>Text for text formats, a path array for file lists, an image for bitmaps that decode, otherwise the bytes.</returns>
    private static object Decode(string name, byte[] data)
    {
        if (!IsText(name) && name != DataFormats.FileDrop && name != DataFormats.Bitmap
            && RPF.Presentation.DataObjectSerialization.TryDecode(name, data, out var serialized) && serialized is not null)
        {
            return serialized;
        }

        if (IsText(name))
        {
            return Encoding.UTF8.GetString(data);
        }

        if (name == DataFormats.FileDrop)
        {
            return ClipboardFileList.DecodeRecord(data).ToArray();
        }

        return name == DataFormats.Bitmap ? DecodeBitmap(data) : data;
    }

    /// <summary>Converts a native status into the managed clipboard error.</summary>
    /// <param name="status">The native status.</param>
    private static void Check(int status)
    {
        if (status == PersistenceUnavailable)
        {
            throw new PlatformNotSupportedException("Persistent clipboard copies on Linux require a clipboard manager; this backend cannot guarantee persistence after process exit.");
        }

        if (status == 0)
        {
            return;
        }

        throw new InvalidOperationException($"The operating system clipboard operation failed with native status {status}.");
    }
}
