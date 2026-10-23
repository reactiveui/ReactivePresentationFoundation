// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace RPF.Wayland.Wire;

/// <summary>Reads the arguments of one Wayland message body in host byte order.</summary>
/// <remarks>Each read advances past the argument and its four-byte padding.</remarks>
internal ref struct WireReader
{
    /// <summary>The wire padding and word size in bytes.</summary>
    private const int Word = 4;

    /// <summary>The scale between a 24.8 fixed-point value and a whole number.</summary>
    private const double FixedScale = 256.0;

    /// <summary>The unread bytes of the message body.</summary>
    private ReadOnlySpan<byte> _body;

    /// <summary>Initializes a new instance of the <see cref="WireReader"/> struct.</summary>
    /// <param name="body">The message body, excluding the eight-byte header.</param>
    internal WireReader(ReadOnlySpan<byte> body) => _body = body;

    /// <summary>Gets the number of unread bytes.</summary>
    internal readonly int Remaining => _body.Length;

    /// <summary>Reads an unsigned 32-bit integer, object id or new id.</summary>
    /// <returns>The value.</returns>
    internal uint ReadUInt()
    {
        var value = BinaryPrimitives.ReadUInt32LittleEndian(_body);
        _body = _body[Word..];
        return value;
    }

    /// <summary>Reads a signed 32-bit integer.</summary>
    /// <returns>The value.</returns>
    internal int ReadInt() => unchecked((int)ReadUInt());

    /// <summary>Reads a signed 24.8 fixed-point number.</summary>
    /// <returns>The value as a double.</returns>
    internal double ReadFixed() => ReadInt() / FixedScale;

    /// <summary>Reads a length-prefixed string without its terminating NUL.</summary>
    /// <returns>The UTF-8 bytes, empty for a null string.</returns>
    internal ReadOnlySpan<byte> ReadString()
    {
        var bytes = ReadArray();
        return bytes.IsEmpty ? bytes : bytes[..^1];
    }

    /// <summary>Reads a length-prefixed byte array.</summary>
    /// <returns>The array bytes without padding.</returns>
    internal ReadOnlySpan<byte> ReadArray()
    {
        var length = checked((int)ReadUInt());
        if (length > _body.Length)
        {
            throw new InvalidDataException("A Wayland array or string extends past its message.");
        }

        var padded = Math.Min((length + Word - 1) & ~(Word - 1), _body.Length);
        var bytes = _body[..length];
        _body = _body[padded..];
        return bytes;
    }
}
