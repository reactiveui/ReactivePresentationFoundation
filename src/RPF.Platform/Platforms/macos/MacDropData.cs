// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;

namespace RPF.Platform.MacOS;

/// <summary>The data of a drag over a window, read from the drag pasteboard the first time a format is asked for.</summary>
internal sealed class MacDropData : INativeDropData
{
    /// <summary>The drag pasteboard.</summary>
    private readonly NSPasteboard _pasteboard;

    /// <summary>The records of the host packet the drag carries, or null when it carries none.</summary>
    private readonly List<(string Name, byte[] Data)>? _packet;

    /// <summary>Initializes a new instance of the <see cref="MacDropData"/> class.</summary>
    /// <param name="pasteboard">The drag pasteboard.</param>
    internal MacDropData(NSPasteboard pasteboard)
    {
        _pasteboard = pasteboard;
        _packet = MacPasteboardReader.ReadPacket(pasteboard);
        Formats = _packet is null ? MacDragFormats.FormatsOf(MacPasteboardReader.TypesOf(pasteboard)) : NamesOf(_packet);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Formats { get; }

    /// <inheritdoc />
    public byte[]? Read(string format)
    {
        if (_packet is null)
        {
            return MacPasteboardReader.Read(_pasteboard, format);
        }

        foreach (var (name, data) in _packet)
        {
            if (name == format)
            {
                return data;
            }
        }

        return null;
    }

    /// <summary>Lists the format names of the records of a packet.</summary>
    /// <param name="records">The records.</param>
    /// <returns>The names.</returns>
    private static List<string> NamesOf(List<(string Name, byte[] Data)> records) => records.ConvertAll(static record => record.Name);
}
