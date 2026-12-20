// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ole;

namespace System.Windows;

/// <summary>Owns a collection of clipboard representations.</summary>
public sealed partial class DataObject : IDataObject
{
    /// <summary>The format name of a single file name in the system code page.</summary>
    private const string FileNameFormat = "FileName";

    /// <summary>The format name of a single file name in Unicode.</summary>
    private const string FileNameWFormat = "FileNameW";

    /// <summary>The format name that holds a bitmap source.</summary>
    private const string BitmapSourceFormat = "System.Windows.Media.Imaging.BitmapSource";

    /// <summary>The formats of the text group.</summary>
    private static readonly string[] TextGroup = [DataFormats.StringFormat, DataFormats.UnicodeText, DataFormats.Text];

    /// <summary>The formats of the file group.</summary>
    private static readonly string[] FileGroup = [DataFormats.FileDrop, FileNameWFormat, FileNameFormat];

    /// <summary>The formats of the image group.</summary>
    private static readonly string[] ImageGroup = [DataFormats.Bitmap, BitmapSourceFormat];

    /// <summary>Stores the explicit representations.</summary>
    private readonly Dictionary<string, object> _data = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Stores representations permitting text conversion.</summary>
    private readonly HashSet<string> _convertible = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Initializes a new instance of the <see cref="DataObject"/> class.</summary>
    public DataObject()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DataObject"/> class with one representation.</summary>
    /// <param name="format">The format name.</param>
    /// <param name="data">The representation.</param>
    public DataObject(string format, object data)
        : this(format, data, true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DataObject"/> class with one representation.</summary>
    /// <param name="format">The format name.</param>
    /// <param name="data">The representation.</param>
    /// <param name="autoConvert">Whether the representation permits automatic conversion.</param>
    public DataObject(string format, object data, bool autoConvert)
    {
        ArgumentNullException.ThrowIfNull(data);
        SetData(format, data, autoConvert);
    }

    /// <summary>Initializes a new instance of the <see cref="DataObject"/> class from text or a snapshot.</summary>
    /// <param name="data">Text or a data object.</param>
    public DataObject(object data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data is IDataObject source)
        {
            foreach (var format in source.GetFormats(false))
            {
                var value = source.GetData(format, false);
                if (value is not null)
                {
                    SetData(format, value, HasConvertibleAlternate(source, format));
                }
            }
        }
        else if (data is string text)
        {
            SetData(DataFormats.UnicodeText, text);
        }
        else
        {
            SetData(data);
        }
    }

    /// <inheritdoc />
    public object? GetData(Type format) => GetData(TypeFormat(format));

    /// <inheritdoc />
    public object? GetData(string format) => GetData(format, true);

    /// <inheritdoc />
    public object? GetData(string format, bool autoConvert)
    {
        ArgumentException.ThrowIfNullOrEmpty(format);
        var found = FindRaw(format, autoConvert);
        return found is null ? null : Unwrap(found);
    }

    /// <inheritdoc />
    public bool GetDataPresent(Type format) => GetDataPresent(TypeFormat(format));

    /// <inheritdoc />
    public bool GetDataPresent(string format) => GetDataPresent(format, true);

    /// <inheritdoc />
    public bool GetDataPresent(string format, bool autoConvert)
    {
        ArgumentException.ThrowIfNullOrEmpty(format);
        return FindRaw(format, autoConvert) is not null;
    }

    /// <inheritdoc />
    public string[] GetFormats() => GetFormats(true);

    /// <inheritdoc />
    public string[] GetFormats(bool autoConvert)
    {
        var formats = new HashSet<string>(_data.Keys, StringComparer.Ordinal);
        if (autoConvert)
        {
            foreach (var format in _convertible)
            {
                foreach (var alternate in MappedFormats(format))
                {
                    _ = formats.Add(alternate);
                }
            }
        }

        var result = new string[formats.Count];
        formats.CopyTo(result);
        return result;
    }

    /// <inheritdoc />
    public void SetData(Type format, object data) => SetData(TypeFormat(format), data);

    /// <inheritdoc />
    public void SetData(object data)
    {
        ArgumentNullException.ThrowIfNull(data);

        // WPF also stores a serializable object under the persistent object format, unless that format already has data.
        if (data is System.Runtime.Serialization.ISerializable && !_data.ContainsKey(DataFormats.Serializable))
        {
            SetData(DataFormats.Serializable, data);
        }

        SetData(data.GetType(), data);
    }

    /// <inheritdoc />
    public void SetData(string format, object data) => SetData(format, data, true);

    /// <inheritdoc />
    public void SetData(string format, object data, bool autoConvert)
    {
        ArgumentException.ThrowIfNullOrEmpty(format);
        ArgumentNullException.ThrowIfNull(data);
        _data[format] = Clone(data);
        if (autoConvert)
        {
            _ = _convertible.Add(format);
        }
        else
        {
            _ = _convertible.Remove(format);
        }
    }

    /// <summary>Publishes Unicode text into this data object.</summary>
    /// <param name="textData">The Unicode text.</param>
    public void SetText(string textData) => SetText(textData, TextDataFormat.UnicodeText);

    /// <summary>Publishes text in the specified format.</summary>
    /// <param name="textData">The text to publish.</param>
    /// <param name="format">The text representation.</param>
    public void SetText(string textData, TextDataFormat format)
    {
        ArgumentNullException.ThrowIfNull(textData);
        SetData(TextFormat(format), textData, false);
    }

    /// <summary>Reads Unicode text from this data object.</summary>
    /// <returns>The text or an empty string.</returns>
    public string GetText() => GetText(TextDataFormat.UnicodeText);

    /// <summary>Reads text in the specified format.</summary>
    /// <param name="format">The text representation.</param>
    /// <returns>The text or an empty string.</returns>
    public string GetText(TextDataFormat format) => (string?)GetData(TextFormat(format), false) ?? string.Empty;

    /// <summary>Checks for Unicode text.</summary>
    /// <returns>Whether Unicode text is available.</returns>
    public bool ContainsText() => ContainsText(TextDataFormat.UnicodeText);

    /// <summary>Checks for text in the specified format.</summary>
    /// <param name="format">The text representation.</param>
    /// <returns>Whether the format is available.</returns>
    public bool ContainsText(TextDataFormat format) => GetDataPresent(TextFormat(format), false);

    /// <summary>Lists the formats that hold the same content as a format and convert into each other when conversion is allowed.</summary>
    /// <param name="format">The format name.</param>
    /// <returns>The group of the format, starting with its own entry when it is in no group.</returns>
    internal static string[] MappedFormats(string format) => format switch
    {
        _ when IsTextGroup(format) => TextGroup,
        _ when IsFileGroup(format) => FileGroup,
        _ when format == DataFormats.Bitmap || format == BitmapSourceFormat => ImageGroup,
        _ => [format],
    };

    /// <summary>Gets the stored representation of a format as it is stored: a serialized object stays unread and JSON data stays JSON.</summary>
    /// <param name="format">The format name.</param>
    /// <returns>The stored representation, or null when the format is not stored.</returns>
    internal object? GetRawData(string format) => _data.TryGetValue(format, out var value) ? value : null;

    /// <summary>Tests whether a format belongs to the text group.</summary>
    /// <param name="format">The format name.</param>
    /// <returns>Whether the format is text.</returns>
    private static bool IsTextGroup(string format) => format == DataFormats.Text || format == DataFormats.UnicodeText || format == DataFormats.StringFormat;

    /// <summary>Tests whether a format belongs to the file group.</summary>
    /// <param name="format">The format name.</param>
    /// <returns>Whether the format is a file list or file name.</returns>
    private static bool IsFileGroup(string format) => format == DataFormats.FileDrop || format == FileNameWFormat || format == FileNameFormat;

    /// <summary>Converts a stored value to the shape its requested format has: a file name is the first path of a file drop list and a file drop list is the paths of a file name.</summary>
    /// <param name="requested">The requested format.</param>
    /// <param name="stored">The format the value is stored under.</param>
    /// <param name="value">The stored value.</param>
    /// <returns>The value in the shape of the requested format.</returns>
    private static object ConvertValue(string requested, string stored, object value) => value switch
    {
        string path when requested == DataFormats.FileDrop => new[] { path },
        string[] { Length: > 0 } paths when stored == DataFormats.FileDrop && (requested == FileNameWFormat || requested == FileNameFormat) => paths[0],
        _ => Clone(value),
    };

    /// <summary>Tests whether a source offers the content of a format under another format of its conversion group.</summary>
    /// <param name="source">The source data object.</param>
    /// <param name="format">The format.</param>
    /// <returns>Whether the format converts.</returns>
    private static bool HasConvertibleAlternate(IDataObject source, string format)
    {
        foreach (var alternate in MappedFormats(format))
        {
            if (alternate != format && source.GetDataPresent(alternate, true))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Maps a validated text representation to its clipboard format.</summary>
    /// <param name="format">The text representation.</param>
    /// <returns>The corresponding format name.</returns>
    private static string TextFormat(TextDataFormat format) => format switch
    {
        TextDataFormat.Text => DataFormats.Text,
        TextDataFormat.UnicodeText => DataFormats.UnicodeText,
        TextDataFormat.Rtf => DataFormats.Rtf,
        TextDataFormat.Html => DataFormats.Html,
        TextDataFormat.CommaSeparatedValue => DataFormats.CommaSeparatedValue,
        TextDataFormat.Xaml => DataFormats.Xaml,
        _ => throw new System.ComponentModel.InvalidEnumArgumentException(nameof(format), (int)format, typeof(TextDataFormat)),
    };

    /// <summary>Reads what a stored representation stands for: a serialized object is read as an untyped request, and JSON data is read as the type it was stored with.</summary>
    /// <param name="value">The stored representation.</param>
    /// <returns>The object, or null when the object is not readable.</returns>
    private static object? Unwrap(object value)
    {
        switch (value)
        {
            case SerializedData serialized:
                try
                {
                    return serialized.TryRead<object>(false, null, out var read) ? read : null;
                }
                catch (RestrictedTypeDeserializationException)
                {
                    return null;
                }

            case IJsonData json:
                return json.Deserialize();
            default:
                return value;
        }
    }

    /// <summary>Copies a mutable byte payload.</summary>
    /// <param name="value">The representation.</param>
    /// <returns>The independently owned representation.</returns>
    private static object Clone(object value) => value is byte[] bytes ? bytes.Clone() : value;

    /// <summary>Maps a managed type to its format name.</summary>
    /// <param name="format">The managed type.</param>
    /// <returns>The format name.</returns>
    private static string TypeFormat(Type format)
    {
        ArgumentNullException.ThrowIfNull(format);
        return format == typeof(string) ? DataFormats.UnicodeText : format.FullName ?? format.Name;
    }

    /// <summary>Finds the representation of a format, converted to the shape of the format, without reading a serialized object.</summary>
    /// <param name="format">The format name.</param>
    /// <param name="autoConvert">Whether another format of the conversion group may stand in.</param>
    /// <returns>The representation, or null when there is none.</returns>
    private object? FindRaw(string format, bool autoConvert)
    {
        if (_data.TryGetValue(format, out var value))
        {
            return Clone(value);
        }

        if (!autoConvert)
        {
            return null;
        }

        foreach (var alternate in MappedFormats(format))
        {
            if (alternate != format && _convertible.Contains(alternate) && _data.TryGetValue(alternate, out value))
            {
                return ConvertValue(format, alternate, value);
            }
        }

        return null;
    }
}
