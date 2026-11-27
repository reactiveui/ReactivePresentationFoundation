// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;
using Foundation;
using SkiaSharp;

namespace RPF.Platform.MacOS;

/// <summary>Copies and pastes through the general NSPasteboard, mapping the host's formats to pasteboard types.</summary>
internal static class MacClipboard
{
    /// <summary>The pasteboard type that carries the complete host data object so copies between host windows lose nothing.</summary>
    private const string PrivatePacketType = "application/x-rpf-data-object;version=1";

    /// <summary>The pasteboard type that carries the host's original encoded bitmap.</summary>
    private const string EncodedBitmapType = "application/x-rpf-bitmap-encoded";

    /// <summary>The host format name for Unicode text.</summary>
    private const string UnicodeTextName = "UnicodeText";

    /// <summary>The host format name for plain text.</summary>
    private const string TextName = "Text";

    /// <summary>The host format name for rich text.</summary>
    private const string RichTextName = "Rich Text Format";

    /// <summary>The host format name for HTML.</summary>
    private const string HtmlName = "HTML Format";

    /// <summary>The host format name for bitmaps.</summary>
    private const string BitmapName = "Bitmap";

    /// <summary>The pasteboard reading option that restricts URL objects to file URLs.</summary>
    private const string FileUrlsOnlyKey = "NSPasteboardURLReadingFileURLsOnlyKey";

    /// <summary>The quality passed to the PNG encoder; PNG is lossless, so the value only has to be valid.</summary>
    private const int PngQuality = 100;

    /// <summary>Publishes records, replacing the pasteboard contents.</summary>
    /// <param name="records">The format names and data.</param>
    /// <returns>Whether every type was published.</returns>
    internal static bool Set(List<(string Name, byte[] Data)> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        var pasteboard = NSPasteboard.GeneralPasteboard;
        _ = pasteboard.ClearContents();
        var published = pasteboard.SetDataForType(NSData.FromArray(ClipboardPacket.Encode(records)), PrivatePacketType);
        foreach (var (name, data) in records)
        {
            published &= Publish(pasteboard, name, data);
        }

        foreach (var (name, data) in records)
        {
            if (name == ClipboardFileList.RecordName)
            {
                published &= PublishFiles(pasteboard, data);
            }
        }

        return published;
    }

    /// <summary>Empties the pasteboard.</summary>
    /// <returns>Always <see langword="true"/>.</returns>
    internal static bool Clear()
    {
        _ = NSPasteboard.GeneralPasteboard.ClearContents();
        return true;
    }

    /// <summary>Reads the pasteboard into host records, preferring this application's lossless packet.</summary>
    /// <returns>The records, or null when the pasteboard holds nothing readable.</returns>
    internal static List<(string Name, byte[] Data)>? Get()
    {
        var pasteboard = NSPasteboard.GeneralPasteboard;
        var packet = pasteboard.GetDataForType(PrivatePacketType)?.ToArray();
        var restored = packet is null ? null : ClipboardPacket.Decode(packet);
        if (restored is not null)
        {
            return restored;
        }

        List<(string Name, byte[] Data)> records = [];
        AddText(records, pasteboard, UnicodeTextName, TypeName(NSPasteboardType.String));
        AddText(records, pasteboard, RichTextName, TypeName(NSPasteboardType.Rtf));
        AddText(records, pasteboard, HtmlName, TypeName(NSPasteboardType.Html));
        AddBytes(records, pasteboard, BitmapName, EncodedBitmapType);
        if (!records.Exists(static record => record.Name == BitmapName))
        {
            AddBytes(records, pasteboard, BitmapName, TypeName(NSPasteboardType.Png));
        }

        if (!records.Exists(static record => record.Name == BitmapName))
        {
            AddTiff(records, pasteboard);
        }

        AddFiles(records, pasteboard);

        return records.Count == 0 ? null : records;
    }

    /// <summary>Publishes the files of a file list as file URL items, which Finder and other applications read as dropped files.</summary>
    /// <param name="pasteboard">The pasteboard.</param>
    /// <param name="data">The file list record.</param>
    /// <returns>Whether the files were published.</returns>
    private static bool PublishFiles(NSPasteboard pasteboard, byte[] data)
    {
        var paths = ClipboardFileList.DecodeRecord(data);
        var urls = new INSPasteboardWriting[paths.Count];
        for (var index = 0; index < urls.Length; index++)
        {
            urls[index] = NSUrl.FromFilename(paths[index]);
        }

        return urls.Length == 0 || pasteboard.WriteObjects(urls);
    }

    /// <summary>Adds the file URLs on the pasteboard as a file list record.</summary>
    /// <param name="records">The records.</param>
    /// <param name="pasteboard">The pasteboard.</param>
    private static void AddFiles(List<(string Name, byte[] Data)> records, NSPasteboard pasteboard)
    {
        var options = NSDictionary.FromObjectAndKey(NSNumber.FromBoolean(true), new NSString(FileUrlsOnlyKey));
        var objects = pasteboard.ReadObjectsForClasses([new ObjCRuntime.Class(typeof(NSUrl))], options);
        if (objects is null)
        {
            return;
        }

        List<string> paths = [];
        foreach (var item in objects)
        {
            if (item is NSUrl { Path: { Length: > 0 } path })
            {
                paths.Add(path);
            }
        }

        if (paths.Count == 0)
        {
            return;
        }

        records.Add((ClipboardFileList.RecordName, ClipboardFileList.EncodeRecord(paths)));
    }

    /// <summary>Adds a TIFF image of the pasteboard as a PNG bitmap record, because the image decoders of the host read PNG but not every TIFF.</summary>
    /// <param name="records">The records.</param>
    /// <param name="pasteboard">The pasteboard.</param>
    private static void AddTiff(List<(string Name, byte[] Data)> records, NSPasteboard pasteboard)
    {
        var tiff = pasteboard.GetDataForType(TypeName(NSPasteboardType.Tiff));
        if (tiff is null)
        {
            return;
        }

        using var representation = new NSBitmapImageRep(tiff);
        var png = representation.RepresentationUsingTypeProperties(NSBitmapImageFileType.Png, new());
        if (png is null)
        {
            return;
        }

        records.Add((BitmapName, png.ToArray()));
    }

    /// <summary>Gets the string value of a standard pasteboard type.</summary>
    /// <param name="type">The standard type.</param>
    /// <returns>The type identifier AppKit defines for it.</returns>
    private static string TypeName(NSPasteboardType type) => type.GetConstant()!.ToString();

    /// <summary>Publishes one record under its pasteboard types.</summary>
    /// <param name="pasteboard">The pasteboard.</param>
    /// <param name="name">The host format name.</param>
    /// <param name="data">The data.</param>
    /// <returns>Whether it was published.</returns>
    private static bool Publish(NSPasteboard pasteboard, string name, byte[] data) => name switch
    {
        ClipboardFileList.RecordName => true,
        UnicodeTextName or TextName => pasteboard.SetStringForType(Encoding.UTF8.GetString(data), TypeName(NSPasteboardType.String)),
        RichTextName => pasteboard.SetDataForType(NSData.FromArray(data), TypeName(NSPasteboardType.Rtf)),
        HtmlName => pasteboard.SetDataForType(NSData.FromArray(data), TypeName(NSPasteboardType.Html)),
        BitmapName => PublishBitmap(pasteboard, data),
        _ => pasteboard.SetDataForType(NSData.FromArray(data), name),
    };

    /// <summary>Publishes an encoded image as PNG and as the original bytes.</summary>
    /// <param name="pasteboard">The pasteboard.</param>
    /// <param name="encoded">The encoded image.</param>
    /// <returns>Whether it was published.</returns>
    private static bool PublishBitmap(NSPasteboard pasteboard, byte[] encoded)
    {
        using var bitmap = SKBitmap.Decode(encoded);
        if (bitmap is null)
        {
            return false;
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, PngQuality);
        return pasteboard.SetDataForType(NSData.FromArray(png.ToArray()), TypeName(NSPasteboardType.Png))
            && pasteboard.SetDataForType(NSData.FromArray(encoded), EncodedBitmapType);
    }

    /// <summary>Adds a text-valued type to the records as UTF-8.</summary>
    /// <param name="records">The records.</param>
    /// <param name="pasteboard">The pasteboard.</param>
    /// <param name="name">The host format name.</param>
    /// <param name="type">The pasteboard type.</param>
    private static void AddText(List<(string Name, byte[] Data)> records, NSPasteboard pasteboard, string name, string type)
    {
        var data = pasteboard.GetDataForType(type)?.ToArray();
        if (data is null)
        {
            return;
        }

        records.Add((name, data));
    }

    /// <summary>Adds a data-valued type to the records unchanged.</summary>
    /// <param name="records">The records.</param>
    /// <param name="pasteboard">The pasteboard.</param>
    /// <param name="name">The host format name.</param>
    /// <param name="type">The pasteboard type.</param>
    private static void AddBytes(List<(string Name, byte[] Data)> records, NSPasteboard pasteboard, string name, string type) =>
        AddText(records, pasteboard, name, type);
}
