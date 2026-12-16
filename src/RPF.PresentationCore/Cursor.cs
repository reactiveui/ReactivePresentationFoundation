// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes a pointer image, either a predefined system cursor or a cursor loaded from data.</summary>
public sealed class Cursor : IDisposable
{
    /// <summary>The smallest header that can describe a cursor directory with one entry.</summary>
    private const int MinimumCursorLength = 22;

    /// <summary>The offset of the directory type field in a cursor file header.</summary>
    private const int DirectoryTypeOffset = 2;

    /// <summary>The offset of the directory entry count field in a cursor file header.</summary>
    private const int DirectoryCountOffset = 4;

    /// <summary>The directory type value that identifies a cursor.</summary>
    private const ushort CursorDirectoryType = 2;

    /// <summary>The offset of the form type in an animated cursor RIFF container.</summary>
    private const int AnimatedFormOffset = 8;

    /// <summary>The length of a four-character RIFF code.</summary>
    private const int FourCharacterCodeLength = 4;

    /// <summary>Stores the system cursor name, the file path, or the stream label.</summary>
    private readonly string _name;

    /// <summary>Stores whether the cursor scales with the display DPI.</summary>
    private readonly bool _scaleWithDpi;

    /// <summary>Stores the predefined cursor kind, which is <see cref="CursorType.None"/> for a cursor loaded from data.</summary>
    private readonly CursorType _type;

    /// <summary>Stores the cursor bytes, which are empty for a predefined system cursor.</summary>
    private byte[] _data;

    /// <summary>Stores the native handle that the cursor was created from, so that it stays alive as long as the cursor.</summary>
    private SafeHandle _handle;

    /// <summary>Initializes a new instance of the <see cref="Cursor"/> class from a cursor stream.</summary>
    /// <param name="cursorStream">The stream that contains cursor data.</param>
    public Cursor(Stream cursorStream)
        : this(cursorStream, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Cursor"/> class from a cursor stream.</summary>
    /// <param name="cursorStream">The stream that contains cursor data.</param>
    /// <param name="scaleWithDpi">Whether the cursor scales with the display DPI.</param>
    public Cursor(Stream cursorStream, bool scaleWithDpi)
        : this(ValidateCursorData(ReadAll(cursorStream)), nameof(Stream), scaleWithDpi)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Cursor"/> class from a cursor file.</summary>
    /// <param name="cursorFile">The path of a cursor file.</param>
    public Cursor(string cursorFile)
        : this(cursorFile, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Cursor"/> class from a cursor file.</summary>
    /// <param name="cursorFile">The path of a cursor file.</param>
    /// <param name="scaleWithDpi">Whether the cursor scales with the display DPI.</param>
    public Cursor(string cursorFile, bool scaleWithDpi)
        : this(ValidateCursorData(ReadFile(cursorFile)), cursorFile, scaleWithDpi)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Cursor"/> class from validated data.</summary>
    /// <param name="data">The cursor bytes.</param>
    /// <param name="name">The label that identifies the cursor source.</param>
    /// <param name="scaleWithDpi">Whether the cursor scales with the display DPI.</param>
    /// <param name="type">The predefined cursor kind, or None for a cursor loaded from data.</param>
    private Cursor(byte[] data, string name, bool scaleWithDpi, CursorType type = CursorType.None)
    {
        _type = type;
        _data = data;
        _name = name;
        _scaleWithDpi = scaleWithDpi;
    }

    /// <summary>Releases the cursor data.</summary>
    public void Dispose()
    {
        _data = null;
        _handle?.Dispose();
        _handle = null;
    }

    /// <summary>Returns the name that identifies this cursor.</summary>
    /// <returns>The system cursor name, the file path, or the stream label.</returns>
    public override string ToString() => _name;

    /// <summary>Gets a predefined system cursor.</summary>
    /// <param name="type">The cursor kind.</param>
    /// <returns>The system cursor.</returns>
    internal static Cursor CreateSystem(CursorType type) => new([], type.ToString(), false, type);

    /// <summary>Creates a cursor from the data of a cursor file that the application generated, which names what it shows.</summary>
    /// <param name="data">The data of the cursor file.</param>
    /// <param name="name">The name of the cursor.</param>
    /// <returns>The cursor.</returns>
    internal static Cursor CreateCustom(byte[] data, string name) => new(data, name, false);

    /// <summary>Creates a cursor from a native cursor handle that was read into the data of a cursor file.</summary>
    /// <param name="data">The data of the cursor file.</param>
    /// <param name="handle">The native handle, which the cursor keeps alive.</param>
    /// <returns>The cursor.</returns>
    internal static Cursor CreateFromHandle(byte[] data, SafeHandle handle) => new(data, nameof(CursorType.None), false) { _handle = handle };

    /// <summary>Gets the cursor bytes, which are empty for a predefined system cursor.</summary>
    /// <returns>The cursor bytes.</returns>
    internal byte[] GetData() => _data;

    /// <summary>Gets the predefined cursor kind.</summary>
    /// <returns>The kind, which is None for the none cursor and for cursors loaded from data.</returns>
    internal CursorType GetCursorType() => _type;

    /// <summary>Gets whether the cursor scales with the display DPI.</summary>
    /// <returns>Whether the cursor scales with the display DPI.</returns>
    internal bool GetScaleWithDpi() => _scaleWithDpi;

    /// <summary>Reads a cursor stream to its end.</summary>
    /// <param name="cursorStream">The stream to read.</param>
    /// <returns>The bytes read.</returns>
    private static byte[] ReadAll(Stream cursorStream)
    {
        ArgumentNullException.ThrowIfNull(cursorStream);
        using var buffer = new MemoryStream();
        cursorStream.CopyTo(buffer);
        return buffer.ToArray();
    }

    /// <summary>Reads a cursor file.</summary>
    /// <param name="cursorFile">The path to read.</param>
    /// <returns>The bytes read.</returns>
    private static byte[] ReadFile(string cursorFile)
    {
        ArgumentNullException.ThrowIfNull(cursorFile);
        return File.ReadAllBytes(cursorFile);
    }

    /// <summary>Checks that the bytes start with a cursor directory or an animated cursor container.</summary>
    /// <param name="data">The bytes to check.</param>
    /// <returns>The validated bytes.</returns>
    private static byte[] ValidateCursorData(byte[] data)
    {
        if (IsStaticCursor(data) || IsAnimatedCursor(data))
        {
            return data;
        }

        throw new ArgumentException("The data is not a valid cursor.", "cursorStream");
    }

    /// <summary>Reports whether the bytes start with a single-cursor directory header.</summary>
    /// <param name="data">The bytes to check.</param>
    /// <returns>Whether the header describes a cursor.</returns>
    private static bool IsStaticCursor(byte[] data) =>
        data.Length >= MinimumCursorLength
        && data[0] == 0
        && data[1] == 0
        && BitConverter.ToUInt16(data, DirectoryTypeOffset) == CursorDirectoryType
        && BitConverter.ToUInt16(data, DirectoryCountOffset) >= 1;

    /// <summary>Reports whether the bytes start with an animated cursor RIFF container.</summary>
    /// <param name="data">The bytes to check.</param>
    /// <returns>Whether the container is an animated cursor.</returns>
    private static bool IsAnimatedCursor(byte[] data) =>
        data.Length >= AnimatedFormOffset + FourCharacterCodeLength
        && data.AsSpan(0, FourCharacterCodeLength).SequenceEqual("RIFF"u8)
        && data.AsSpan(AnimatedFormOffset, FourCharacterCodeLength).SequenceEqual("ACON"u8);
}

#nullable restore annotations
