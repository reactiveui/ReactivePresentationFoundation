// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Ole;

namespace RPF.Presentation;

/// <summary>
/// Converts the .NET objects of a data object to and from the bytes that the clipboard and drag and drop carry.
/// The format is the one WPF uses: the persistent object identifier followed by binary records.
/// This is an RPF addition for the platform backends; WPF does it inside its OLE layer.
/// </summary>
public static class DataObjectSerialization
{
    /// <summary>Tries to serialize the data of a format that is a .NET object other than text, bytes, a stream, a file list or an image.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="format">The format name.</param>
    /// <param name="bytes">The data of the format.</param>
    /// <returns>
    /// <see langword="true"/> when the data is a serialized object, JSON data, or a serializable object.
    /// A serializable object that only <c>BinaryFormatter</c> writes is written as the exception that says why it was not written, as WPF does.
    /// </returns>
    public static bool TryEncode(IDataObject data, string format, out byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrEmpty(format);
        var raw = ReadRaw(data, format);
        var serialized = IsPlainData(raw)
            ? null
            : raw as SerializedData ?? SerializedData.TrySerialize(raw, format);
        bytes = serialized?.Wire ?? [];
        return serialized is not null;
    }

    /// <summary>
    /// Gets whether the data of a format is a .NET object that is not written for another process:
    /// not plain data, and not serializable or a type that a predefined format must not hold.
    /// </summary>
    /// <param name="data">The data object.</param>
    /// <param name="format">The format name.</param>
    /// <returns><see langword="true"/> when <see cref="Encode"/> raises <see cref="NotSupportedException"/> for the format.</returns>
    public static bool IsUnsupported(IDataObject data, string format)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrEmpty(format);
        var raw = ReadRaw(data, format);
        return !IsPlainData(raw) && raw is not SerializedData && SerializedData.TrySerialize(raw, format) is null;
    }

    /// <summary>Serializes the data of a format that is a .NET object, as it is rendered for another process.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="format">The format name.</param>
    /// <returns>The data of the format: the persistent object identifier followed by the records.</returns>
    /// <exception cref="NotSupportedException">The object is not serializable, or a predefined format holds an object of a type that only <c>BinaryFormatter</c> writes.</exception>
    /// <exception cref="InvalidOperationException">The data of the format is plain data (text, bytes, a stream, a file list or an image) or missing.</exception>
    public static byte[] Encode(IDataObject data, string format)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrEmpty(format);
        var raw = ReadRaw(data, format);
        if (IsPlainData(raw))
        {
            throw new InvalidOperationException("The data of the format is not a .NET object that is serialized.");
        }

        return (raw as SerializedData ?? SerializedData.Serialize(raw, format)).Wire;
    }

    /// <summary>Tries to take the data of a format as a serialized object that is read when a consumer asks for a type.</summary>
    /// <param name="format">The format name.</param>
    /// <param name="bytes">The data of the format.</param>
    /// <param name="value">The object to store in a data object under the format.</param>
    /// <returns><see langword="true"/> when the data starts with the persistent object identifier.</returns>
    public static bool TryDecode(string format, byte[] bytes, out object? value)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        var parsed = SerializedData.TryParse(bytes, format, out var data);
        value = data;
        return parsed;
    }

    /// <summary>Reads the stored value of a format without converting it.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="format">The format name.</param>
    /// <returns>The value, or null.</returns>
    private static object? ReadRaw(IDataObject data, string format) => data is DataObject owned ? owned.GetRawData(format) : data.GetData(format, false);

    /// <summary>Gets whether the data is missing or has a shape that the backends carry without serializing it.</summary>
    /// <param name="raw">The stored data.</param>
    /// <returns><see langword="true"/> for nothing, text, bytes, a stream, a file list or an image.</returns>
    private static bool IsPlainData([NotNullWhen(false)] object? raw) => raw is null or string or byte[] or Stream or string[] or System.Windows.Media.Imaging.BitmapSource;
}
