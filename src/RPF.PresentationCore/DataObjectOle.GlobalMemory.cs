// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Text;

namespace System.Windows;

/// <summary>Converts data object representations to and from unmanaged global memory blocks.</summary>
internal static partial class DataObjectOle
{
    /// <summary>The size of the DROPFILES header that precedes a file drop list.</summary>
    private const int DropFilesHeaderSize = 20;

    /// <summary>The offset of the wide character flag in the DROPFILES header.</summary>
    private const int DropFilesWideOffset = 16;

    /// <summary>The size of one UTF-16 code unit in bytes.</summary>
    private const int CharSize = 2;

    /// <summary>Gets whether a representation can be rendered into a global memory block.</summary>
    /// <param name="value">The representation.</param>
    /// <returns>Whether it is text, a path list, or bytes.</returns>
    internal static bool IsTransferable(object value) => value is string or string[] or byte[] or MemoryStream;

    /// <summary>Copies a representation into a newly allocated global memory block.</summary>
    /// <param name="format">The format name that selects the text encoding.</param>
    /// <param name="value">The representation.</param>
    /// <returns>The block, or zero when the representation cannot be rendered.</returns>
    internal static IntPtr ToHGlobal(string format, object value) => value switch
    {
        string text => TextToHGlobal(format, text),
        string[] paths when IsName(format, DataFormats.FileDrop) => FilesToHGlobal(paths),
        byte[] bytes => BytesToHGlobal(bytes),
        MemoryStream stream => BytesToHGlobal(stream.ToArray()),
        _ => IntPtr.Zero,
    };

    /// <summary>Reads a global memory block as a representation of the format.</summary>
    /// <param name="format">The format name that selects the text encoding.</param>
    /// <param name="handle">The block.</param>
    /// <param name="value">The representation.</param>
    /// <returns>Whether the format has a text or path list representation.</returns>
    internal static bool TryReadHGlobal(string format, IntPtr handle, out object value)
    {
        if (IsName(format, DataFormats.FileDrop))
        {
            value = ReadFiles(handle);
            return true;
        }

        if (IsName(format, DataFormats.UnicodeText))
        {
            value = Marshal.PtrToStringUni(handle) ?? string.Empty;
            return true;
        }

        if (IsUtf8Text(format))
        {
            value = Marshal.PtrToStringUTF8(handle) ?? string.Empty;
            return true;
        }

        if (IsAnsiText(format))
        {
            value = Marshal.PtrToStringAnsi(handle) ?? string.Empty;
            return true;
        }

        value = string.Empty;
        return false;
    }

    /// <summary>Compares a format name with a predefined name.</summary>
    /// <param name="format">The format name.</param>
    /// <param name="expected">The predefined name.</param>
    /// <returns>Whether they name the same format.</returns>
    private static bool IsName(string format, string expected) => string.Equals(format, expected, StringComparison.OrdinalIgnoreCase);

    /// <summary>Gets whether a format carries UTF-8 text.</summary>
    /// <param name="format">The format name.</param>
    /// <returns>Whether the format is HTML or XAML.</returns>
    private static bool IsUtf8Text(string format) => IsName(format, DataFormats.Html) || IsName(format, DataFormats.Xaml);

    /// <summary>Gets whether a format carries text in the system code page.</summary>
    /// <param name="format">The format name.</param>
    /// <returns>Whether the format is a code page text format.</returns>
    private static bool IsAnsiText(string format) =>
        IsName(format, DataFormats.Text) || IsName(format, DataFormats.OemText) || IsName(format, DataFormats.Rtf) ||
        IsName(format, DataFormats.CommaSeparatedValue) || IsName(format, DataFormats.StringFormat);

    /// <summary>Renders text in the encoding its format uses.</summary>
    /// <param name="format">The format name.</param>
    /// <param name="text">The text.</param>
    /// <returns>The null-terminated block.</returns>
    private static IntPtr TextToHGlobal(string format, string text)
    {
        if (IsName(format, DataFormats.UnicodeText))
        {
            return Marshal.StringToHGlobalUni(text);
        }

        return IsUtf8Text(format) ? BytesToHGlobal([.. Encoding.UTF8.GetBytes(text), 0]) : Marshal.StringToHGlobalAnsi(text);
    }

    /// <summary>Copies bytes into a global memory block.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The block.</returns>
    private static IntPtr BytesToHGlobal(byte[] bytes)
    {
        var handle = Marshal.AllocHGlobal(Math.Max(bytes.Length, 1));
        Marshal.Copy(bytes, 0, handle, bytes.Length);
        return handle;
    }

    /// <summary>Renders a path list as a DROPFILES block of wide characters.</summary>
    /// <param name="paths">The paths.</param>
    /// <returns>The block.</returns>
    private static IntPtr FilesToHGlobal(string[] paths)
    {
        var builder = new StringBuilder();
        foreach (var path in paths)
        {
            _ = builder.Append(path).Append('\0');
        }

        _ = builder.Append('\0');
        var size = DropFilesHeaderSize + (builder.Length * CharSize);
        var buffer = new byte[size];
        _ = BitConverter.TryWriteBytes(buffer.AsSpan(0, sizeof(int)), DropFilesHeaderSize);
        _ = BitConverter.TryWriteBytes(buffer.AsSpan(DropFilesWideOffset, sizeof(int)), 1);
        _ = Encoding.Unicode.GetBytes(builder.ToString(), buffer.AsSpan(DropFilesHeaderSize));
        return BytesToHGlobal(buffer);
    }

    /// <summary>Counts the bytes before the terminating zero of a code page string.</summary>
    /// <param name="address">The first byte.</param>
    /// <returns>The number of bytes before the terminator.</returns>
    private static int AnsiLength(IntPtr address)
    {
        var length = 0;
        while (Marshal.ReadByte(address, length) != 0)
        {
            length++;
        }

        return length;
    }

    /// <summary>Reads the paths of a DROPFILES block.</summary>
    /// <param name="handle">The block.</param>
    /// <returns>The paths.</returns>
    private static string[] ReadFiles(IntPtr handle)
    {
        var start = Marshal.ReadInt32(handle);
        var wide = Marshal.ReadInt32(handle, DropFilesWideOffset) != 0;
        var paths = new List<string>();
        var offset = start;
        while (true)
        {
            var path = wide ? Marshal.PtrToStringUni(handle + offset) : Marshal.PtrToStringAnsi(handle + offset);
            if (string.IsNullOrEmpty(path))
            {
                return [.. paths];
            }

            paths.Add(path);
            offset += wide ? (path.Length + 1) * CharSize : AnsiLength(handle + offset) + 1;
        }
    }
}
