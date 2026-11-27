// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace RPF.Platform.Input;

/// <summary>Converts file drop lists between the host record form and the forms the operating systems use: a URI list (Wayland, X11), DROPFILES (Windows CF_HDROP) and file URLs (macOS).</summary>
internal static class ClipboardFileList
{
    /// <summary>The host record name of a file drop list.</summary>
    internal const string RecordName = "FileDrop";

    /// <summary>The size of the DROPFILES header: the offset of the names, the drop point, the non-client flag and the wide flag.</summary>
    internal const int DropFilesHeaderSize = 20;

    /// <summary>The scheme of file URIs.</summary>
    private const string FileScheme = "file://";

    /// <summary>The offset of the wide flag in the DROPFILES header.</summary>
    private const int WideFlagOffset = 16;

    /// <summary>The first byte value that is not ASCII.</summary>
    private const int AsciiLimit = 0x80;

    /// <summary>The characters that end a line of a URI list.</summary>
    private static readonly char[] LineBreaks = ['\r', '\n'];

    /// <summary>Encodes paths as the host record: UTF-8, each path followed by a NUL.</summary>
    /// <param name="paths">The absolute paths.</param>
    /// <returns>The record data.</returns>
    internal static byte[] EncodeRecord(IReadOnlyList<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        using MemoryStream stream = new();
        foreach (var path in paths)
        {
            stream.Write(Encoding.UTF8.GetBytes(path));
            stream.WriteByte(0);
        }

        return stream.ToArray();
    }

    /// <summary>Decodes the host record.</summary>
    /// <param name="data">The record data.</param>
    /// <returns>The paths; entries that are empty are dropped.</returns>
    internal static List<string> DecodeRecord(ReadOnlySpan<byte> data)
    {
        List<string> paths = [];
        while (!data.IsEmpty)
        {
            var end = data.IndexOf((byte)0);
            var length = end < 0 ? data.Length : end;
            if (length > 0)
            {
                paths.Add(Encoding.UTF8.GetString(data[..length]));
            }

            data = end < 0 ? default : data[(end + 1)..];
        }

        return paths;
    }

    /// <summary>Converts paths to the <c>text/uri-list</c> form of RFC 2483: one percent-encoded <c>file://</c> URI per CRLF terminated line.</summary>
    /// <param name="paths">The absolute paths.</param>
    /// <returns>The UTF-8 URI list.</returns>
    internal static byte[] ToUriList(IReadOnlyList<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        StringBuilder list = new();
        foreach (var path in paths)
        {
            _ = list.Append(ToFileUri(path)).Append("\r\n");
        }

        return Encoding.UTF8.GetBytes(list.ToString());
    }

    /// <summary>Reads a <c>text/uri-list</c>, keeping the local file entries and skipping comments and other schemes.</summary>
    /// <param name="data">The UTF-8 URI list.</param>
    /// <returns>The local paths.</returns>
    internal static List<string> FromUriList(ReadOnlySpan<byte> data)
    {
        List<string> paths = [];
        foreach (var line in Encoding.UTF8.GetString(data).Split(LineBreaks, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (line[0] != '#' && TryFromFileUri(line, out var path))
            {
                paths.Add(path);
            }
        }

        return paths;
    }

    /// <summary>Builds a DROPFILES structure: the header followed by the UTF-16 paths, each NUL terminated, and a final NUL.</summary>
    /// <param name="paths">The absolute paths.</param>
    /// <returns>The CF_HDROP bytes.</returns>
    internal static byte[] ToDropFiles(IReadOnlyList<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        using MemoryStream stream = new();
        Span<byte> header = stackalloc byte[DropFilesHeaderSize];
        header.Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(header, DropFilesHeaderSize);
        BinaryPrimitives.WriteUInt32LittleEndian(header[WideFlagOffset..], 1);
        stream.Write(header);
        Span<byte> terminator = stackalloc byte[sizeof(char)];
        terminator.Clear();
        foreach (var path in paths)
        {
            stream.Write(Encoding.Unicode.GetBytes(path));
            stream.Write(terminator);
        }

        stream.Write(terminator);
        return stream.ToArray();
    }

    /// <summary>Reads a DROPFILES structure with wide or ANSI names, rejecting inconsistent offsets.</summary>
    /// <param name="data">The CF_HDROP bytes.</param>
    /// <returns>The paths, or an empty list when the structure is invalid.</returns>
    internal static List<string> FromDropFiles(ReadOnlySpan<byte> data)
    {
        List<string> paths = [];
        if (data.Length < DropFilesHeaderSize)
        {
            return paths;
        }

        var offset = BinaryPrimitives.ReadUInt32LittleEndian(data);
        var wide = BinaryPrimitives.ReadUInt32LittleEndian(data[WideFlagOffset..]) != 0;
        if (offset < DropFilesHeaderSize || offset > data.Length)
        {
            return paths;
        }

        var names = data[(int)offset..];
        return wide ? WideNames(names) : AnsiNames(names);
    }

    /// <summary>Converts a path to a percent-encoded <c>file://</c> URI.</summary>
    /// <param name="path">The absolute path.</param>
    /// <returns>The URI.</returns>
    internal static string ToFileUri(string path)
    {
        StringBuilder uri = new(FileScheme);
        var normalized = path.Replace('\\', '/');
        if (normalized.Length > 1 && normalized[1] == ':')
        {
            _ = uri.Append('/');
        }

        foreach (var value in Encoding.UTF8.GetBytes(normalized))
        {
            if (IsUnreserved(value) || value == '/' || value == ':')
            {
                _ = uri.Append((char)value);
            }
            else
            {
                _ = uri.Append('%').Append(value.ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        return uri.ToString();
    }

    /// <summary>Reads a local path from a <c>file:</c> URI.</summary>
    /// <param name="uri">The URI line.</param>
    /// <param name="path">The decoded path.</param>
    /// <returns>Whether the URI names a local file.</returns>
    internal static bool TryFromFileUri(string uri, out string path)
    {
        path = string.Empty;
        if (!uri.StartsWith(FileScheme, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var rest = uri[FileScheme.Length..];
        var slash = rest.IndexOf('/');
        if (slash < 0 || (slash > 0 && !rest[..slash].Equals("localhost", StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        var decoded = Uri.UnescapeDataString(rest[slash..]);
        path = decoded.Length > 2 && decoded[0] == '/' && decoded[2] == ':' && char.IsAsciiLetter(decoded[1]) ? decoded[1..] : decoded;
        return path.Length != 0 && !path.Contains('\0');
    }

    /// <summary>Tests whether a UTF-8 byte is an unreserved URI character.</summary>
    /// <param name="value">The byte.</param>
    /// <returns>Whether the byte is a letter, digit or one of the marks that need no encoding.</returns>
    private static bool IsUnreserved(byte value) => value < AsciiLimit && (char.IsAsciiLetterOrDigit((char)value) || value is (byte)'-' or (byte)'.' or (byte)'_' or (byte)'~');

    /// <summary>Reads NUL separated UTF-16 names that end with an empty name.</summary>
    /// <param name="names">The bytes after the header.</param>
    /// <returns>The names.</returns>
    private static List<string> WideNames(ReadOnlySpan<byte> names)
    {
        List<string> paths = [];
        var start = 0;
        for (var index = 0; index + 1 < names.Length; index += sizeof(char))
        {
            if (names[index] != 0 || names[index + 1] != 0)
            {
                continue;
            }

            if (index == start)
            {
                break;
            }

            paths.Add(Encoding.Unicode.GetString(names[start..index]));
            start = index + sizeof(char);
        }

        return paths;
    }

    /// <summary>Reads NUL separated single byte names that end with an empty name.</summary>
    /// <param name="names">The bytes after the header.</param>
    /// <returns>The names.</returns>
    private static List<string> AnsiNames(ReadOnlySpan<byte> names)
    {
        List<string> paths = [];
        var start = 0;
        for (var index = 0; index < names.Length; index++)
        {
            if (names[index] != 0)
            {
                continue;
            }

            if (index == start)
            {
                break;
            }

            paths.Add(Encoding.Default.GetString(names[start..index]));
            start = index + 1;
        }

        return paths;
    }
}
