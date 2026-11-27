// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.Reflection.Metadata;
using System.Text.Json;
using System.Windows.Media.Imaging;

#nullable disable annotations

namespace System.Windows;

/// <summary>Typed, audio, image, file-drop and JSON members of <see cref="DataObject"/>.</summary>
public sealed partial class DataObject : ITypedDataObject
{
    /// <summary>Initializes a new instance of the <see cref="DataObject"/> class with one representation stored under a type's name.</summary>
    /// <param name="format">The type naming the format.</param>
    /// <param name="data">The representation.</param>
    public DataObject(Type format, object data)
        : this(FormatName(format), data)
    {
    }

    /// <summary>Tries to read the data stored under the type's full name.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="data">The data, when it is of the type.</param>
    /// <returns>Whether the data was read.</returns>
    public bool TryGetData<T>(out T data) => TryGetData(FormatName(typeof(T)), true, out data);

    /// <summary>Tries to read the data in a format.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="format">The format name.</param>
    /// <param name="data">The data, when it is of the type.</param>
    /// <returns>Whether the data was read.</returns>
    public bool TryGetData<T>(string format, out T data) => TryGetData(format, true, out data);

    /// <summary>Tries to read the data in a format, optionally converting text formats.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="format">The format name.</param>
    /// <param name="autoConvert">Whether conversion is permitted.</param>
    /// <param name="data">The data, when it is of the type.</param>
    /// <returns>Whether the data was read.</returns>
    public bool TryGetData<T>(string format, bool autoConvert, out T data)
    {
        ArgumentException.ThrowIfNullOrEmpty(format);
        var value = GetData(format, autoConvert);
        if (value is JsonPayload payload)
        {
            try
            {
                data = JsonSerializer.Deserialize<T>(payload.Json);
                return true;
            }
            catch (JsonException)
            {
                data = default;
                return false;
            }
        }

        if (value is T typed)
        {
            data = typed;
            return true;
        }

        data = default;
        return false;
    }

    /// <summary>Tries to read the data in a format, resolving stored type names with the resolver.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="format">The format name.</param>
    /// <param name="resolver">Resolves stored type names; in-memory data needs no resolution.</param>
    /// <param name="autoConvert">Whether conversion is permitted.</param>
    /// <param name="data">The data, when it is of the type.</param>
    /// <returns>Whether the data was read.</returns>
    public bool TryGetData<T>(string format, Func<TypeName, Type> resolver, bool autoConvert, out T data)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        return TryGetData(format, autoConvert, out data);
    }

    /// <summary>Stores a value as JSON under the type's full name.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="data">The value.</param>
    public void SetDataAsJson<T>(T data) => SetDataAsJson(FormatName(typeof(T)), data);

    /// <summary>Stores a value as JSON under a format.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="format">The format name.</param>
    /// <param name="data">The value.</param>
    public void SetDataAsJson<T>(string format, T data)
    {
        ArgumentException.ThrowIfNullOrEmpty(format);
        SetData(format, new JsonPayload(JsonSerializer.Serialize(data)), false);
    }

    /// <summary>Stores wave audio bytes.</summary>
    /// <param name="audioBytes">The audio.</param>
    public void SetAudio(byte[] audioBytes)
    {
        ArgumentNullException.ThrowIfNull(audioBytes);
        SetData(DataFormats.WaveAudio, audioBytes, false);
    }

    /// <summary>Stores wave audio from a stream.</summary>
    /// <param name="audioStream">The audio stream.</param>
    public void SetAudio(Stream audioStream)
    {
        ArgumentNullException.ThrowIfNull(audioStream);
        using var buffer = new MemoryStream();
        audioStream.CopyTo(buffer);
        SetAudio(buffer.ToArray());
    }

    /// <summary>Checks for wave audio.</summary>
    /// <returns>Whether audio is available.</returns>
    public bool ContainsAudio() => GetDataPresent(DataFormats.WaveAudio, false);

    /// <summary>Reads wave audio.</summary>
    /// <returns>A stream over the audio, or null.</returns>
    public Stream GetAudioStream() => GetData(DataFormats.WaveAudio, false) is byte[] bytes ? new MemoryStream(bytes, false) : null;

    /// <summary>Stores a file drop list.</summary>
    /// <param name="fileDropList">The paths.</param>
    public void SetFileDropList(StringCollection fileDropList)
    {
        ArgumentNullException.ThrowIfNull(fileDropList);
        if (fileDropList.Count == 0)
        {
            throw new ArgumentException("The file drop list cannot be empty.", nameof(fileDropList));
        }

        var paths = new string[fileDropList.Count];
        fileDropList.CopyTo(paths, 0);
        SetData(DataFormats.FileDrop, paths, true);
    }

    /// <summary>Checks for a file drop list.</summary>
    /// <returns>Whether a list is available.</returns>
    public bool ContainsFileDropList() => GetDataPresent(DataFormats.FileDrop, false);

    /// <summary>Reads the file drop list.</summary>
    /// <returns>The paths; empty when none.</returns>
    public StringCollection GetFileDropList()
    {
        var result = new StringCollection();
        if (GetData(DataFormats.FileDrop, true) is string[] paths)
        {
            result.AddRange(paths);
        }
        else if (GetData(DataFormats.FileDrop, true) is string path)
        {
            _ = result.Add(path);
        }

        return result;
    }

    /// <summary>Stores an image as encoded bytes.</summary>
    /// <param name="image">The image.</param>
    public void SetImage(BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(image);
        SetData(DataFormats.Bitmap, image, true);
    }

    /// <summary>Checks for an image.</summary>
    /// <returns>Whether an image is available.</returns>
    public bool ContainsImage() => GetDataPresent(DataFormats.Bitmap, false);

    /// <summary>Reads and decodes the image.</summary>
    /// <returns>The image, or null.</returns>
    public BitmapSource GetImage() => GetData(DataFormats.Bitmap, true) switch
    {
        BitmapSource image => image,
        byte[] bytes => BitmapSource.Decode(bytes),
        Stream stream => BitmapSource.Decode(ReadAll(stream)),
        _ => null,
    };

    /// <summary>Reads a stream to its end.</summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The bytes.</returns>
    private static byte[] ReadAll(Stream stream)
    {
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    /// <summary>Gets the format name of a type.</summary>
    /// <param name="format">The type.</param>
    /// <returns>The format name.</returns>
    private static string FormatName(Type format) => TypeFormat(format);

    /// <summary>Carries a JSON serialized value.</summary>
    /// <param name="Json">The JSON text.</param>
    private sealed record JsonPayload(string Json);
}
