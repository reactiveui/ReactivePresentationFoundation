// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Describes what a drag that starts in a window puts on the drag pasteboard: the data by type, and the files. It uses no AppKit type, so it is tested on every platform.</summary>
internal sealed class MacDragPlan
{
    /// <summary>The bytes that start every PNG image.</summary>
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>The characters that separate the paths of a file list record of a drag.</summary>
    private static readonly char[] PathSeparators = ['\n'];

    /// <summary>Initializes a new instance of the <see cref="MacDragPlan"/> class.</summary>
    /// <param name="entries">The data of the drag by pasteboard type.</param>
    /// <param name="files">The absolute paths of the dragged files.</param>
    private MacDragPlan(List<(string Type, byte[] Data)> entries, List<string> files)
    {
        Entries = entries;
        Files = files;
    }

    /// <summary>Gets the data of the drag, one entry for each pasteboard type, the private packet of the host last.</summary>
    internal List<(string Type, byte[] Data)> Entries { get; }

    /// <summary>Gets the absolute paths of the dragged files, which become file URL items so that Finder and other applications accept them.</summary>
    internal List<string> Files { get; }

    /// <summary>Plans the pasteboard of a drag.</summary>
    /// <param name="records">The dragged data as format names and bytes; a file list holds UTF-8 paths separated by line feeds.</param>
    /// <returns>The plan. A record whose format has no pasteboard type of its own is carried under its format name, and every record is also in the private packet.</returns>
    internal static MacDragPlan Build(IReadOnlyList<(string Name, byte[] Data)> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        List<(string Type, byte[] Data)> entries = [];
        List<string> files = [];
        foreach (var (name, data) in records)
        {
            if (name == MacDragFormats.FileDropFormat)
            {
                AddFiles(files, data);
                continue;
            }

            if (name == MacDragFormats.BitmapFormat && !IsPng(data))
            {
                continue;
            }

            AddOnce(entries, MacDragFormats.TypeOf(name), data);
        }

        var packet = ClipboardPacket.Encode([.. records]);
        entries.Add((MacDragFormats.PacketType, packet));
        return new(entries, files);
    }

    /// <summary>Tells whether bytes are a PNG image.</summary>
    /// <param name="data">The bytes.</param>
    /// <returns>Whether they start with the PNG signature.</returns>
    private static bool IsPng(byte[] data) => data.AsSpan().StartsWith(PngSignature);

    /// <summary>Adds the absolute paths of a file list record.</summary>
    /// <param name="files">The paths found so far.</param>
    /// <param name="data">The record data.</param>
    private static void AddFiles(List<string> files, byte[] data)
    {
        foreach (var path in Encoding.UTF8.GetString(data).Split(PathSeparators, StringSplitOptions.RemoveEmptyEntries))
        {
            if (Path.IsPathFullyQualified(path))
            {
                files.Add(path);
            }
        }
    }

    /// <summary>Adds data under a pasteboard type unless the type already has data, as Unicode text and plain text share one type.</summary>
    /// <param name="entries">The entries found so far.</param>
    /// <param name="type">The pasteboard type.</param>
    /// <param name="data">The data.</param>
    private static void AddOnce(List<(string Type, byte[] Data)> entries, string type, byte[] data)
    {
        foreach (var (existing, _) in entries)
        {
            if (existing == type)
            {
                return;
            }
        }

        entries.Add((type, data));
    }
}
