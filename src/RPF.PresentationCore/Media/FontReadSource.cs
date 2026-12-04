// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Win32.SafeHandles;

namespace System.Windows.Media;

/// <summary>Gives positional reads over an open font file or over the bytes of a font that is not a file.</summary>
internal readonly struct FontReadSource : IEquatable<FontReadSource>
{
    /// <summary>The open file, or null when the bytes are used.</summary>
    private readonly SafeFileHandle? _handle;

    /// <summary>The bytes of the font, or null when the file is used.</summary>
    private readonly byte[]? _bytes;

    /// <summary>Initializes a new instance of the <see cref="FontReadSource"/> struct over an open file.</summary>
    /// <param name="handle">The open file.</param>
    internal FontReadSource(SafeFileHandle handle)
    {
        _handle = handle;
        _bytes = null;
        Length = RandomAccess.GetLength(handle);
    }

    /// <summary>Initializes a new instance of the <see cref="FontReadSource"/> struct over bytes.</summary>
    /// <param name="bytes">The bytes of the font.</param>
    internal FontReadSource(byte[] bytes)
    {
        _handle = null;
        _bytes = bytes;
        Length = bytes.Length;
    }

    /// <summary>Gets the length of the font in bytes.</summary>
    internal long Length { get; }

    /// <summary>Checks whether two sources read the same file or bytes.</summary>
    /// <param name="left">The first source.</param>
    /// <param name="right">The second source.</param>
    /// <returns>Whether they are equal.</returns>
    public static bool operator ==(FontReadSource left, FontReadSource right) => left.Equals(right);

    /// <summary>Checks whether two sources differ.</summary>
    /// <param name="left">The first source.</param>
    /// <param name="right">The second source.</param>
    /// <returns>Whether they differ.</returns>
    public static bool operator !=(FontReadSource left, FontReadSource right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(FontReadSource other) => ReferenceEquals(_handle, other._handle) && ReferenceEquals(_bytes, other._bytes);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is FontReadSource other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(_handle, _bytes);

    /// <summary>Reads exactly the length of the destination at an offset.</summary>
    /// <param name="offset">The offset in the font.</param>
    /// <param name="destination">The destination, which is filled completely when the call succeeds.</param>
    /// <returns>Whether the font has that many bytes at the offset.</returns>
    internal bool TryRead(long offset, Span<byte> destination)
    {
        if (_bytes is null)
        {
            return RandomAccess.Read(_handle!, destination, offset) == destination.Length;
        }

        if (offset < 0 || offset > _bytes.Length - destination.Length)
        {
            return false;
        }

        _bytes.AsSpan((int)offset, destination.Length).CopyTo(destination);
        return true;
    }
}
