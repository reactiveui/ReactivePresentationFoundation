// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland;

/// <summary>Maps the MIME types of a drag and drop to the names of the data formats of the application, and back.</summary>
internal static class DragMimeMap
{
    /// <summary>The name of the data format that holds the paths of dropped files.</summary>
    internal const string FileDropFormat = "FileDrop";

    /// <summary>The MIME type of a list of URIs.</summary>
    internal const string UriListMime = "text/uri-list";

    /// <summary>The scheme of the URI of a local file.</summary>
    private const string FileScheme = "file";

    /// <summary>The line separator of a URI list.</summary>
    private const string LineBreak = "\r\n";

    /// <summary>The character that starts a comment line of a URI list.</summary>
    private const char CommentMark = '#';

    /// <summary>Gets the name of the data format that a MIME type is read as.</summary>
    /// <param name="mime">The MIME type.</param>
    /// <returns>The name of the data format, or null for the private packet of this framework.</returns>
    internal static string? CanonicalName(string mime) =>
        mime.Equals(UriListMime, StringComparison.OrdinalIgnoreCase) ? FileDropFormat : ClipboardMimeMap.CanonicalName(mime);

    /// <summary>Gets the MIME types a data format is offered as.</summary>
    /// <param name="name">The name of the data format.</param>
    /// <param name="data">The data, which tells the image type of a bitmap.</param>
    /// <returns>The MIME types, empty when the format is not offered to other applications.</returns>
    internal static List<string> ExternalMimes(string name, ReadOnlySpan<byte> data) =>
        name == FileDropFormat ? [UriListMime] : ClipboardMimeMap.ExternalMimes(name, data);

    /// <summary>Gets the names of the data formats that a list of offered MIME types holds, without repeats.</summary>
    /// <param name="mimes">The offered MIME types.</param>
    /// <returns>The names of the data formats, the best representation first.</returns>
    internal static List<string> Formats(IReadOnlyList<string> mimes)
    {
        List<string> names = [];
        foreach (var mime in ClipboardMimeMap.Ordered(mimes))
        {
            var name = CanonicalName(mime);
            if (name is not null && !names.Contains(name))
            {
                names.Add(name);
            }
        }

        return names;
    }

    /// <summary>Finds the MIME type to read a data format in.</summary>
    /// <param name="name">The name of the data format.</param>
    /// <param name="mimes">The offered MIME types.</param>
    /// <returns>The best MIME type for the format, or null when none is offered.</returns>
    internal static string? MimeFor(string name, IReadOnlyList<string> mimes)
    {
        foreach (var mime in ClipboardMimeMap.Ordered(mimes))
        {
            if (CanonicalName(mime) == name)
            {
                return mime;
            }
        }

        return null;
    }

    /// <summary>Writes the paths of files as a URI list.</summary>
    /// <param name="paths">The absolute paths.</param>
    /// <returns>The UTF-8 bytes of the list, one URI per line.</returns>
    internal static byte[] EncodeUriList(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var text = new StringBuilder();
        foreach (var path in paths)
        {
            _ = text.Append(new Uri(path).AbsoluteUri).Append(LineBreak);
        }

        return Encoding.UTF8.GetBytes(text.ToString());
    }

    /// <summary>Reads the paths of the local files of a URI list.</summary>
    /// <param name="list">The UTF-8 bytes of the list.</param>
    /// <returns>The paths of the entries that are file URIs; other entries and comments are skipped.</returns>
    internal static string[] DecodeUriList(ReadOnlySpan<byte> list)
    {
        List<string> paths = [];
        foreach (var line in Encoding.UTF8.GetString(list).Split('\n'))
        {
            var entry = line.Trim();
            if (entry.Length > 0 && entry[0] != CommentMark && Uri.TryCreate(entry, UriKind.Absolute, out var uri) && uri.Scheme == FileScheme)
            {
                paths.Add(uri.LocalPath);
            }
        }

        return [.. paths];
    }
}
