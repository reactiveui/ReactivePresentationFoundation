// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>Reads the host data formats from any pasteboard, such as the drag pasteboard, with the same encodings the clipboard of the host uses.</summary>
internal static class MacPasteboardReader
{
    /// <summary>The pasteboard reading option that restricts URL objects to file URLs.</summary>
    private const string FileUrlsOnlyKey = "NSPasteboardURLReadingFileURLsOnlyKey";

    /// <summary>The character that separates the paths of a file list in the records of a drag.</summary>
    private const char PathSeparator = '\n';

    /// <summary>Lists the types a pasteboard holds.</summary>
    /// <param name="pasteboard">The pasteboard.</param>
    /// <returns>The type identifiers.</returns>
    internal static IReadOnlyList<string> TypesOf(NSPasteboard pasteboard) => pasteboard.Types ?? [];

    /// <summary>Reads the records of the host packet when the pasteboard holds one.</summary>
    /// <param name="pasteboard">The pasteboard.</param>
    /// <returns>The records, or null when the pasteboard holds no packet.</returns>
    internal static List<(string Name, byte[] Data)>? ReadPacket(NSPasteboard pasteboard)
    {
        var packet = pasteboard.GetDataForType(MacDragFormats.PacketType)?.ToArray();
        return packet is null ? null : ClipboardPacket.Decode(packet);
    }

    /// <summary>Reads one format from a pasteboard.</summary>
    /// <param name="pasteboard">The pasteboard.</param>
    /// <param name="format">The host format name.</param>
    /// <returns>The bytes: UTF-8 for text and for a file list whose paths are separated by line feeds, the encoded image for a bitmap; null when the pasteboard has no such data.</returns>
    internal static byte[]? Read(NSPasteboard pasteboard, string format) => format switch
    {
        MacDragFormats.FileDropFormat => ReadFiles(pasteboard),
        MacDragFormats.BitmapFormat => ReadBitmap(pasteboard),
        _ => pasteboard.GetDataForType(MacDragFormats.TypeOf(format))?.ToArray(),
    };

    /// <summary>Reads the file URLs of a pasteboard as paths separated by line feeds.</summary>
    /// <param name="pasteboard">The pasteboard.</param>
    /// <returns>The UTF-8 paths, or null when the pasteboard holds no file URL.</returns>
    private static byte[]? ReadFiles(NSPasteboard pasteboard)
    {
        var options = NSDictionary.FromObjectAndKey(NSNumber.FromBoolean(true), new NSString(FileUrlsOnlyKey));
        var objects = pasteboard.ReadObjectsForClasses([new ObjCRuntime.Class(typeof(NSUrl))], options);
        if (objects is null)
        {
            return null;
        }

        List<string> paths = [];
        foreach (var item in objects)
        {
            if (item is NSUrl { Path: { Length: > 0 } path })
            {
                paths.Add(path);
            }
        }

        return paths.Count == 0 ? null : Encoding.UTF8.GetBytes(string.Join(PathSeparator, paths));
    }

    /// <summary>Reads an image of a pasteboard as PNG, converting a TIFF image.</summary>
    /// <param name="pasteboard">The pasteboard.</param>
    /// <returns>The PNG bytes, or null when the pasteboard holds no image.</returns>
    private static byte[]? ReadBitmap(NSPasteboard pasteboard)
    {
        if (pasteboard.GetDataForType(MacDragFormats.PngType)?.ToArray() is { } png)
        {
            return png;
        }

        var tiff = pasteboard.GetDataForType(MacDragFormats.TiffType);
        if (tiff is null)
        {
            return null;
        }

        using var representation = new NSBitmapImageRep(tiff);
        return representation.RepresentationUsingTypeProperties(NSBitmapImageFileType.Png, new())?.ToArray();
    }
}
