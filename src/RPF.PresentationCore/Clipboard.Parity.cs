// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.Reflection.Metadata;

#nullable disable annotations

namespace System.Windows;

/// <summary>Audio, file-drop, typed and JSON members of <see cref="Clipboard"/>.</summary>
public static partial class Clipboard
{
    /// <summary>Stores the last data object published by this process.</summary>
    private static IDataObject _lastPublished;

    /// <summary>Checks for wave audio.</summary>
    /// <returns>Whether audio is available.</returns>
    public static bool ContainsAudio() => ContainsData(DataFormats.WaveAudio);

    /// <summary>Checks for a file drop list.</summary>
    /// <returns>Whether a list is available.</returns>
    public static bool ContainsFileDropList() => ContainsData(DataFormats.FileDrop);

    /// <summary>Commits published data to the operating system clipboard.</summary>
    public static void Flush()
    {
        if (_lastPublished is null)
        {
            return;
        }

        Backend.SetDataObject(_lastPublished, true);
    }

    /// <summary>Reads wave audio.</summary>
    /// <returns>A stream over the audio, or null.</returns>
    public static Stream GetAudioStream() => GetData(DataFormats.WaveAudio) is byte[] bytes ? new MemoryStream(bytes, false) : null;

    /// <summary>Reads the file drop list.</summary>
    /// <returns>The paths; empty when none.</returns>
    public static StringCollection GetFileDropList()
    {
        var result = new StringCollection();
        if (GetData(DataFormats.FileDrop) is string[] paths)
        {
            result.AddRange(paths);
        }

        return result;
    }

    /// <summary>Determines whether a data object is the one last published by this process.</summary>
    /// <param name="data">The data object.</param>
    /// <returns>Whether it is the current clipboard content.</returns>
    public static bool IsCurrent(IDataObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (!ReferenceEquals(data, _lastPublished))
        {
            return false;
        }

        var current = Backend.GetDataObject();
        return ReferenceEquals(current, data) || SameFormats(current, data);
    }

    /// <summary>Publishes wave audio bytes.</summary>
    /// <param name="audioBytes">The audio.</param>
    public static void SetAudio(byte[] audioBytes)
    {
        ArgumentNullException.ThrowIfNull(audioBytes);
        var data = new DataObject();
        data.SetAudio(audioBytes);
        Publish(data);
    }

    /// <summary>Publishes wave audio from a stream.</summary>
    /// <param name="audioStream">The audio stream.</param>
    public static void SetAudio(Stream audioStream)
    {
        ArgumentNullException.ThrowIfNull(audioStream);
        var data = new DataObject();
        data.SetAudio(audioStream);
        Publish(data);
    }

    /// <summary>Publishes a file drop list.</summary>
    /// <param name="fileDropList">The paths.</param>
    public static void SetFileDropList(StringCollection fileDropList)
    {
        var data = new DataObject();
        data.SetFileDropList(fileDropList);
        Publish(data);
    }

    /// <summary>Publishes a value as JSON under a format.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="format">The format name.</param>
    /// <param name="data">The value.</param>
    public static void SetDataAsJson<T>(string format, T data)
    {
        var item = new DataObject();
        item.SetDataAsJson(format, data);
        Publish(item);
    }

    /// <summary>Tries to read clipboard data in a format as a type.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="format">The format name.</param>
    /// <param name="data">The data, when it is of the type.</param>
    /// <returns>Whether the data was read.</returns>
    public static bool TryGetData<T>(string format, out T data)
    {
        data = default;
        return !string.IsNullOrWhiteSpace(format) && GetDataObject().TryGetData(format, false, out data);
    }

    /// <summary>Tries to read clipboard data in a format as a type, resolving stored type names.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="format">The format name.</param>
    /// <param name="resolver">Resolves stored type names.</param>
    /// <param name="data">The data, when it is of the type.</param>
    /// <returns>Whether the data was read.</returns>
    public static bool TryGetData<T>(string format, Func<TypeName, Type> resolver, out T data)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        data = default;
        return !string.IsNullOrWhiteSpace(format) && GetDataObject().TryGetData(format, resolver, false, out data);
    }

    /// <summary>Compares the formats of two data objects.</summary>
    /// <param name="first">The first data object.</param>
    /// <param name="second">The second data object.</param>
    /// <returns>Whether both hold the same set of formats.</returns>
    private static bool SameFormats(IDataObject first, IDataObject second)
    {
        var left = new HashSet<string>(first.GetFormats(false), StringComparer.Ordinal);
        return left.SetEquals(second.GetFormats(false));
    }

    /// <summary>Publishes a data object and remembers it as current.</summary>
    /// <param name="data">The data object.</param>
    private static void Publish(DataObject data)
    {
        Backend.SetDataObject(data, false);
        _lastPublished = data;
    }
}
