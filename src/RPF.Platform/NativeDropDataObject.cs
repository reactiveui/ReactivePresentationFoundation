// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Platform;

/// <summary>The data of a drag of the operating system as an <see cref="IDataObject"/>: a format is read from the drag the first time it is asked for.</summary>
internal sealed class NativeDropDataObject : ITypedDataObject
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

        var value = Load(name);
        return value is null or string or byte[] or string[] or Stream or System.Windows.Media.Imaging.BitmapSource ? value : Holder(name, value).GetData(name, false);
    }

    /// <inheritdoc/>
    public bool TryGetData<T>(out T data) => TryGetData(typeof(T).FullName ?? string.Empty, true, out data);

    /// <inheritdoc/>
    public bool TryGetData<T>(string format, out T data) => TryGetData(format, true, out data);

    /// <inheritdoc/>
    public bool TryGetData<T>(string format, bool autoConvert, out T data) => TryGetTyped(format, null, autoConvert, out data);

    /// <inheritdoc/>
    public bool TryGetData<T>(string format, Func<System.Reflection.Metadata.TypeName, Type> resolver, bool autoConvert, out T data)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        return TryGetTyped(format, resolver, autoConvert, out data);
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
    /// <remarks>Text, bytes, streams, integers and drop effects reach the source of the drag when it takes them; other values are not forwarded.</remarks>
    public void SetData(Type format, object data)
    {
        ArgumentNullException.ThrowIfNull(format);
        Forward(format.FullName ?? string.Empty, data);
    }

    /// <inheritdoc cref="SetData(Type, object)"/>
    public void SetData(object data)
    {
        ArgumentNullException.ThrowIfNull(data);
        Forward(data.GetType().FullName ?? string.Empty, data);
    }

    /// <inheritdoc cref="SetData(Type, object)"/>
    public void SetData(string format, object data) => Forward(format, data);

    /// <inheritdoc cref="SetData(Type, object)"/>
    public void SetData(string format, object data, bool autoConvert) => Forward(format, data);

    /// <summary>Encodes a value for the source of the drag, in the encoding that the drag data uses.</summary>
    /// <param name="data">The value.</param>
    /// <returns>The bytes, or null when the value is not one that is forwarded.</returns>
    private static byte[]? Encode(object data) => data switch
    {
        string text => Encoding.UTF8.GetBytes(text),
        byte[] bytes => bytes,
        Stream stream when stream.CanRead => StreamRecords.ReadAll(stream),
        DragDropEffects effects => BitConverter.GetBytes((int)effects),
        int number => BitConverter.GetBytes(number),
        _ => null,
    };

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

        if (IsText(format))
        {
            return Encoding.UTF8.GetString(bytes);
        }

        return RPF.Presentation.DataObjectSerialization.TryDecode(format, bytes, out var serialized) && serialized is not null ? serialized : bytes;
    }

    /// <summary>Wraps a value that was read in a data object, which reads serialized objects as a request names the type.</summary>
    /// <param name="name">The name of the data format.</param>
    /// <param name="value">The value that was read.</param>
    /// <returns>The data object.</returns>
    private static DataObject Holder(string name, object value)
    {
        DataObject holder = new();
        holder.SetData(name, value, false);
        return holder;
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

    /// <summary>Reads a format from the drag the first time it is asked for.</summary>
    /// <param name="name">The name of the data format.</param>
    /// <returns>The value that was read.</returns>
    private object? Load(string name)
    {
        ref var value = ref CollectionsMarshal.GetValueRefOrAddDefault(_values, name, out var exists);
        if (!exists)
        {
            value = Convert(name, _data.Read(name));
        }

        return value;
    }

    /// <summary>Reads a format as a type.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="format">The requested format.</param>
    /// <param name="resolver">The resolver, or null.</param>
    /// <param name="autoConvert">Whether text may be answered by the other text format.</param>
    /// <param name="data">The data.</param>
    /// <returns>Whether the data was read.</returns>
    private bool TryGetTyped<T>(string format, Func<System.Reflection.Metadata.TypeName, Type>? resolver, bool autoConvert, out T data)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(format);
        data = default!;
        var name = Resolve(format, autoConvert);
        var value = name is null ? null : Load(name);
        if (name is null || value is null)
        {
            return false;
        }

        var holder = Holder(name, value);
        return resolver is null ? holder.TryGetData(name, false, out data) : holder.TryGetData(name, resolver, false, out data);
    }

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

    /// <summary>Hands a value to the source of the drag.</summary>
    /// <param name="format">The name of the data format.</param>
    /// <param name="data">The value.</param>
    private void Forward(string format, object data)
    {
        ArgumentException.ThrowIfNullOrEmpty(format);
        ArgumentNullException.ThrowIfNull(data);
        var name = DataFormats.GetDataFormat(format).Name;
        if (Encode(data) is { } bytes && _data.SetData(name, bytes))
        {
            _ = _values.Remove(name);
        }
    }
}
