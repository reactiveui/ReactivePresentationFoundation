// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Platform;

/// <summary>The data of a drag of the operating system as an <see cref="IDataObject"/>: a format is read from the drag the first time it is asked for.</summary>
internal sealed class NativeDropDataObject : IDataObject
{
    /// <summary>The data of the drag.</summary>
    private readonly INativeDropData _data;

    /// <summary>The values that were read, by format.</summary>
    private readonly Dictionary<string, object?> _values = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Initializes a new instance of the <see cref="NativeDropDataObject"/> class.</summary>
    /// <param name="data">The data of the drag.</param>
    internal NativeDropDataObject(INativeDropData data) => _data = data;

    /// <inheritdoc/>
    public object? GetData(Type format) => GetData(format.FullName ?? string.Empty);

    /// <inheritdoc/>
    public object? GetData(string format) => GetData(format, true);

    /// <inheritdoc/>
    public object? GetData(string format, bool autoConvert)
    {
        var name = Resolve(format, autoConvert);
        if (name is null)
        {
            return null;
        }

        ref var value = ref CollectionsMarshal.GetValueRefOrAddDefault(_values, name, out var exists);
        if (!exists)
        {
            value = Convert(name, _data.Read(name));
        }

        return value;
    }

    /// <inheritdoc/>
    public bool GetDataPresent(Type format) => GetDataPresent(format.FullName ?? string.Empty);

    /// <inheritdoc/>
    public bool GetDataPresent(string format) => GetDataPresent(format, true);

    /// <inheritdoc/>
    public bool GetDataPresent(string format, bool autoConvert) => Resolve(format, autoConvert) is not null;

    /// <inheritdoc/>
    public string[] GetFormats() => GetFormats(true);

    /// <inheritdoc/>
    public string[] GetFormats(bool autoConvert)
    {
        List<string> formats = [.. _data.Formats];
        if (autoConvert && Has(DataFormats.UnicodeText) && !Has(DataFormats.Text))
        {
            formats.Add(DataFormats.Text);
        }

        return [.. formats];
    }

    /// <inheritdoc/>
    public void SetData(Type format, object data) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void SetData(object data) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void SetData(string format, object data) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void SetData(string format, object data, bool autoConvert) => throw new NotSupportedException();

    /// <summary>Converts the bytes of a format to the value that an application reads.</summary>
    /// <param name="format">The name of the data format.</param>
    /// <param name="bytes">The bytes, or null when they could not be read.</param>
    /// <returns>The value: text for text formats, the paths for dropped files, and the bytes otherwise.</returns>
    private static object? Convert(string format, byte[]? bytes)
    {
        if (bytes is null)
        {
            return null;
        }

        if (format == DataFormats.FileDrop)
        {
            return Encoding.UTF8.GetString(bytes).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        }

        if (format == DataFormats.Bitmap)
        {
            return DecodeBitmap(bytes);
        }

        if (IsStreamFormat(format))
        {
            return new MemoryStream(bytes, writable: false);
        }

        return IsText(format) ? Encoding.UTF8.GetString(bytes) : bytes;
    }

    /// <summary>Decodes a dropped image.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>The image, or the bytes when they do not decode.</returns>
    private static object DecodeBitmap(byte[] bytes)
    {
        try
        {
            return System.Windows.Media.Imaging.BitmapSource.Decode(bytes);
        }
        catch (Exception exception) when (exception is NotSupportedException or InvalidOperationException or ArgumentException or FormatException or IOException)
        {
            return bytes;
        }
    }

    /// <summary>Gets whether a format is read as a stream, as the formats of the shell and of metafiles are by WPF.</summary>
    /// <param name="format">The name of the data format.</param>
    /// <returns><see langword="true"/> for the file group descriptor, the contents of files, item id lists and metafiles.</returns>
    private static bool IsStreamFormat(string format) =>
        format is Windows.OleFormatMap.FileGroupDescriptor or "FileGroupDescriptor" or Windows.OleFormatMap.ShellIdListArray or Windows.OleFormatMap.EnhancedMetafile
            or Windows.OleFormatMap.MetafilePicture or Windows.OleFormatMap.FileContents
        || format.StartsWith(Windows.OleFormatMap.FileContentsPrefix, StringComparison.Ordinal);

    /// <summary>Gets whether a format holds text.</summary>
    /// <param name="format">The name of the data format.</param>
    /// <returns><see langword="true"/> for the text formats.</returns>
    private static bool IsText(string format) => format == DataFormats.Text || format == DataFormats.UnicodeText
        || format == DataFormats.Rtf || format == DataFormats.Html || format == DataFormats.CommaSeparatedValue || format == DataFormats.Xaml;

    /// <summary>Gets whether the drag holds a format.</summary>
    /// <param name="format">The name of the data format.</param>
    /// <returns><see langword="true"/> when the format is held.</returns>
    private bool Has(string format)
    {
        foreach (var name in _data.Formats)
        {
            if (name == format)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the format of the drag that answers a request.</summary>
    /// <param name="format">The requested format.</param>
    /// <param name="autoConvert">Whether text may be answered by the other text format.</param>
    /// <returns>The name of the format that holds the data, or null.</returns>
    private string? Resolve(string format, bool autoConvert)
    {
        foreach (var name in _data.Formats)
        {
            if (name == format)
            {
                return name;
            }
        }

        return autoConvert && format == DataFormats.Text && Has(DataFormats.UnicodeText) ? DataFormats.UnicodeText : null;
    }
}
