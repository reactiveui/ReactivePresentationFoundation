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
        Check(_backend.GetClipboard(out var bytes));
        using var stream = new MemoryStream(bytes!, false);
        using var reader = new BinaryReader(stream, Encoding.UTF8);
        var count = reader.ReadUInt32();
        if (count > MaximumFormats)
        {
            throw new InvalidDataException("Invalid clipboard format count.");
        }

        var result = new DataObject();
        for (var index = 0U; index < count; index++)
        {
            var names = checked((int)reader.ReadUInt32());
            var size = checked((int)reader.ReadUInt32());
            var name = Encoding.UTF8.GetString(Read(reader, names));
            var data = Read(reader, size);
            result.SetData(name, IsText(name) ? Encoding.UTF8.GetString(data) : data);
        }

        if (stream.Position != stream.Length)
        {
            throw new InvalidDataException("Invalid clipboard packet length.");
        }

        return result;
    }

    /// <inheritdoc />
    public void SetDataObject(IDataObject data, bool copy)
    {
        ArgumentNullException.ThrowIfNull(data);
        var formats = data.GetFormats(false);
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        writer.Write(checked((uint)formats.Length));
        foreach (var format in formats)
        {
            var name = Encoding.UTF8.GetBytes(format);
            var value = data.GetData(format, false);
            var bytes = value switch
            {
                string text when IsText(format) => Encoding.UTF8.GetBytes(text),
                byte[] buffer => buffer,
                _ => throw new NotSupportedException($"Clipboard format '{format}' requires text or byte array data."),
            };
            writer.Write(checked((uint)name.Length));
            writer.Write(checked((uint)bytes.Length));
            writer.Write(name);
            writer.Write(bytes);
        }

        writer.Flush();
        var packet = stream.ToArray();
        Check(_backend.SetClipboard(packet, copy));
    }

    /// <inheritdoc />
    public void Clear() => Check(_backend.ClearClipboard());

    /// <summary>Identifies UTF-8 text representations.</summary>
    /// <param name="format">The format name.</param>
    /// <returns>Whether the payload is text.</returns>
    private static bool IsText(string format) => format == DataFormats.Text || format == DataFormats.UnicodeText
        || format == DataFormats.Rtf || format == DataFormats.Html || format == DataFormats.CommaSeparatedValue || format == DataFormats.Xaml;

    /// <summary>Reads a bounded payload from the native packet.</summary>
    /// <param name="reader">The packet reader.</param>
    /// <param name="length">The requested payload length.</param>
    /// <returns>The payload.</returns>
    private static byte[] Read(BinaryReader reader, int length)
    {
        if (length < 0 || length > reader.BaseStream.Length - reader.BaseStream.Position)
        {
            throw new InvalidDataException("Invalid clipboard payload length.");
        }

        return reader.ReadBytes(length);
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
