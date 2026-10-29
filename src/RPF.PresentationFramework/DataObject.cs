// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

/// <summary>Owns a collection of clipboard representations.</summary>
public sealed partial class DataObject : IDataObject
{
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
                    var alternate = format == DataFormats.Text ? DataFormats.UnicodeText : DataFormats.Text;
                    SetData(format, value, source.GetDataPresent(alternate, true));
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
        if (_data.TryGetValue(format, out var value))
        {
            return Clone(value);
        }

        string? alternate = null;
        if (format == DataFormats.Text)
        {
            alternate = DataFormats.UnicodeText;
        }
        else if (format == DataFormats.UnicodeText)
        {
            alternate = DataFormats.Text;
        }

        return autoConvert && alternate is not null && _convertible.Contains(alternate) && _data.TryGetValue(alternate, out value) ? Clone(value) : null;
    }

    /// <inheritdoc />
    public bool GetDataPresent(Type format) => GetDataPresent(TypeFormat(format));

    /// <inheritdoc />
    public bool GetDataPresent(string format) => GetDataPresent(format, true);

    /// <inheritdoc />
    public bool GetDataPresent(string format, bool autoConvert) => GetData(format, autoConvert) is not null;

    /// <inheritdoc />
    public string[] GetFormats() => GetFormats(true);

    /// <inheritdoc />
    public string[] GetFormats(bool autoConvert)
    {
        var formats = new HashSet<string>(_data.Keys, StringComparer.Ordinal);
        if (autoConvert)
        {
            if (_convertible.Contains(DataFormats.Text))
            {
                _ = formats.Add(DataFormats.UnicodeText);
            }

            if (_convertible.Contains(DataFormats.UnicodeText))
            {
                _ = formats.Add(DataFormats.Text);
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

    /// <summary>Maps a managed type to its format name.</summary>
    /// <param name="format">The managed type.</param>
    /// <returns>The format name.</returns>
    private static string TypeFormat(Type format)
    {
        ArgumentNullException.ThrowIfNull(format);
        return format == typeof(string) ? DataFormats.UnicodeText : format.FullName ?? format.Name;
    }

    /// <summary>Copies a mutable byte payload.</summary>
    /// <param name="value">The representation.</param>
    /// <returns>The independently owned representation.</returns>
    private static object Clone(object value) => value is byte[] bytes ? bytes.Clone() : value;
}
