// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace RPF.Wayland.Wire;

/// <summary>Builds outgoing Wayland messages into a reusable buffer in host byte order.</summary>
internal sealed class WireWriter
{
    /// <summary>The wire padding and word size in bytes.</summary>
    private const int Word = 4;

    /// <summary>The size of the object id and size/opcode header in bytes.</summary>
    private const int HeaderSize = 8;

    /// <summary>The bit position of the message size within the second header word.</summary>
    private const int SizeShift = 16;

    /// <summary>The largest message size the size field can carry.</summary>
    private const int MaximumMessage = ushort.MaxValue;

    /// <summary>The scale between a whole number and a 24.8 fixed-point value.</summary>
    private const double FixedScale = 256.0;

    /// <summary>The factor the buffer grows by when full.</summary>
    private const int GrowthFactor = 2;

    /// <summary>The initial buffer capacity in bytes.</summary>
    private const int InitialCapacity = 4096;

    /// <summary>The bytes written so far.</summary>
    private byte[] _buffer = new byte[InitialCapacity];

    /// <summary>The offset of the message being built.</summary>
    private int _messageStart;

    /// <summary>Gets the number of bytes ready to send.</summary>
    internal int Length { get; private set; }

    /// <summary>Gets the written bytes.</summary>
    internal ReadOnlySpan<byte> Written => _buffer.AsSpan(0, Length);

    /// <summary>Starts a message.</summary>
    /// <param name="objectId">The target object id.</param>
    /// <param name="opcode">The request opcode.</param>
    internal void Begin(uint objectId, int opcode)
    {
        _messageStart = Length;
        Reserve(HeaderSize);
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer.AsSpan(Length), objectId);
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer.AsSpan(Length + Word), (uint)opcode);
        Length += HeaderSize;
    }

    /// <summary>Completes the current message by writing its size.</summary>
    internal void End()
    {
        var size = Length - _messageStart;
        if (size > MaximumMessage)
        {
            throw new InvalidOperationException("A Wayland message exceeds the 65535 byte limit.");
        }

        var span = _buffer.AsSpan(_messageStart + Word);
        var opcode = BinaryPrimitives.ReadUInt32LittleEndian(span);
        BinaryPrimitives.WriteUInt32LittleEndian(span, ((uint)size << SizeShift) | opcode);
    }

    /// <summary>Writes an unsigned 32-bit integer, object id or new id.</summary>
    /// <param name="value">The value.</param>
    internal void WriteUInt(uint value)
    {
        Reserve(Word);
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer.AsSpan(Length), value);
        Length += Word;
    }

    /// <summary>Writes a signed 32-bit integer.</summary>
    /// <param name="value">The value.</param>
    internal void WriteInt(int value) => WriteUInt(unchecked((uint)value));

    /// <summary>Writes a signed 24.8 fixed-point number.</summary>
    /// <param name="value">The value.</param>
    internal void WriteFixed(double value) => WriteInt((int)Math.Round(value * FixedScale));

    /// <summary>Writes a NUL-terminated, length-prefixed string.</summary>
    /// <param name="utf8">The UTF-8 bytes without a terminator.</param>
    internal void WriteString(ReadOnlySpan<byte> utf8)
    {
        var length = utf8.Length + 1;
        var padded = (length + Word - 1) & ~(Word - 1);
        Reserve(Word + padded);
        WriteUInt((uint)length);
        var destination = _buffer.AsSpan(Length, padded);
        destination.Clear();
        utf8.CopyTo(destination);
        Length += padded;
    }

    /// <summary>Writes a string from managed text.</summary>
    /// <param name="value">The text.</param>
    internal void WriteString(string value) => WriteString(Encoding.UTF8.GetBytes(value));

    /// <summary>Writes a null string, which is a length of zero without any bytes.</summary>
    internal void WriteNullString() => WriteUInt(0);

    /// <summary>Discards the bytes sent and moves any unsent remainder to the start.</summary>
    /// <param name="sent">The number of bytes the socket accepted.</param>
    internal void Consume(int sent)
    {
        var remaining = Length - sent;
        if (remaining > 0)
        {
            Buffer.BlockCopy(_buffer, sent, _buffer, 0, remaining);
        }

        Length = remaining;
    }

    /// <summary>Ensures room for more bytes.</summary>
    /// <param name="count">The number of bytes about to be written.</param>
    private void Reserve(int count)
    {
        if (Length + count <= _buffer.Length)
        {
            return;
        }

        Array.Resize(ref _buffer, Math.Max(_buffer.Length * GrowthFactor, Length + count));
    }
}
