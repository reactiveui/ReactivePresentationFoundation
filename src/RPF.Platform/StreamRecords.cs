// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows;

namespace RPF.Platform;

/// <summary>Turns the streams of a data object into the records that a drag or the clipboard carries; the contents of virtual files are one record for each file.</summary>
internal static class StreamRecords
{
    /// <summary>
    /// Reads a stream from its start, as WPF does when it saves a stream to global memory.
    /// A seekable stream gets its position back; a stream that cannot seek is read from where it is.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] ReadAll(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var position = stream.CanSeek ? stream.Position : 0;
        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        using MemoryStream buffer = new();
        stream.CopyTo(buffer);
        if (stream.CanSeek)
        {
            stream.Position = position;
        }

        return buffer.ToArray();
    }

    /// <summary>Adds the contents of virtual files as records: the first file under <c>FileContents</c>, the others under <c>FileContents#index</c>.</summary>
    /// <param name="records">The records to add to.</param>
    /// <param name="value">One readable stream, or an array of streams in the order of the file group descriptor.</param>
    /// <returns><see langword="true"/> when the value was streams and was added.</returns>
    internal static bool TryAddFileContents(List<(string Name, byte[] Data)> records, object? value)
    {
        ArgumentNullException.ThrowIfNull(records);
        if (value is Stream { CanRead: true } single)
        {
            records.Add((OleFormatMap.FileContentsRecord(0), ReadAll(single)));
            return true;
        }

        if (value is not Stream[] streams)
        {
            return false;
        }

        for (var index = 0; index < streams.Length; index++)
        {
            if (streams[index] is { CanRead: true } stream)
            {
                records.Add((OleFormatMap.FileContentsRecord(index), ReadAll(stream)));
            }
        }

        return true;
    }
}
