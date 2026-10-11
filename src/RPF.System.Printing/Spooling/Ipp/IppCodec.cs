// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace System.Printing.Spooling.Ipp;

/// <summary>Reads and writes IPP messages in the binary encoding of RFC 8010.</summary>
internal static class IppCodec
{
    /// <summary>The major version of the protocol the print system speaks.</summary>
    private const byte MajorVersion = 2;

    /// <summary>The number of bytes of a date and time value.</summary>
    private const int DateTimeLength = 11;

    /// <summary>The number of bytes of a resolution value.</summary>
    private const int ResolutionLength = 9;

    /// <summary>The number of bytes of a range value.</summary>
    private const int RangeLength = 8;

    /// <summary>The lowest tag that is a value type and not a group delimiter.</summary>
    private const byte FirstValueTag = 0x10;

    /// <summary>Writes a message, without document data.</summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="message">The message.</param>
    internal static void Write(Stream stream, IppMessage message)
    {
        Span<byte> header = stackalloc byte[sizeof(short) + sizeof(short) + sizeof(int)];
        header[0] = MajorVersion;
        header[1] = 0;
        BinaryPrimitives.WriteInt16BigEndian(header[sizeof(short)..], (short)message.Code);
        BinaryPrimitives.WriteInt32BigEndian(header[(sizeof(short) + sizeof(short))..], message.RequestId);
        stream.Write(header);
        foreach (var group in message.Groups)
        {
            stream.WriteByte((byte)group.Tag);
            foreach (var attribute in group.Attributes)
            {
                WriteAttribute(stream, attribute);
            }
        }

        stream.WriteByte((byte)IppTag.End);
    }

    /// <summary>Reads a message; the stream is left at the start of the document data.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <returns>The message.</returns>
    /// <exception cref="InvalidDataException">The stream holds no well-formed message.</exception>
    internal static IppMessage Read(Stream stream)
    {
        Span<byte> header = stackalloc byte[sizeof(short) + sizeof(short) + sizeof(int)];
        ReadExactly(stream, header);
        var message = new IppMessage(BinaryPrimitives.ReadUInt16BigEndian(header[sizeof(short)..]), BinaryPrimitives.ReadInt32BigEndian(header[(sizeof(short) + sizeof(short))..]));
        IppGroup? group = null;
        Stack<List<IppAttribute>> collections = new();
        string? memberName = null;
        while (true)
        {
            var tag = ReadByte(stream);
            if (tag == (byte)IppTag.End)
            {
                return message;
            }

            if (tag < FirstValueTag)
            {
                group = message.AddGroup((IppTag)tag);
                collections.Clear();
                continue;
            }

            var name = Encoding.UTF8.GetString(ReadBlock(stream));
            var value = ReadBlock(stream);
            var target = collections.Count > 0 ? collections.Peek() : (group ?? throw new InvalidDataException("An IPP attribute precedes the first group.")).Attributes;
            memberName = ReadValue((IppTag)tag, memberName ?? name, value, target, collections);
        }
    }

    /// <summary>Stores one tagged value of a message: a plain value, the start or the end of a collection, or the name of the next member of a collection.</summary>
    /// <param name="tag">The type of the value.</param>
    /// <param name="name">The name of the attribute or of the member the value belongs to; empty for another value of the last attribute.</param>
    /// <param name="value">The bytes of the value.</param>
    /// <param name="target">The attributes of the group or of the collection being read.</param>
    /// <param name="collections">The collections that are open, innermost on top.</param>
    /// <returns>The name of the member the next value belongs to; null when the next value carries its own name.</returns>
    private static string? ReadValue(IppTag tag, string name, byte[] value, List<IppAttribute> target, Stack<List<IppAttribute>> collections)
    {
        if (tag == IppTag.MemberName)
        {
            return Encoding.UTF8.GetString(value);
        }

        if (tag == IppTag.EndCollection)
        {
            _ = collections.Count > 0 ? collections.Pop() : throw new InvalidDataException("An IPP collection ends that never started.");
            return null;
        }

        if (tag != IppTag.BeginCollection)
        {
            Append(target, name, tag, Decode(tag, value));
            return null;
        }

        List<IppAttribute> members = [];
        Append(target, name, IppTag.BeginCollection, members);
        collections.Push(members);
        return null;
    }

    /// <summary>Adds a value to the attribute it belongs to: a value without a name continues the attribute before it.</summary>
    /// <param name="target">The attributes of the group or of the collection being read.</param>
    /// <param name="name">The name of the attribute; empty for another value of the last attribute.</param>
    /// <param name="tag">The type of the value.</param>
    /// <param name="value">The value.</param>
    private static void Append(List<IppAttribute> target, string name, IppTag tag, object value)
    {
        if (name.Length == 0 && target.Count > 0)
        {
            target[^1].Values.Add(value);
            return;
        }

        target.Add(new(name, tag, value));
    }

    /// <summary>Decodes a value.</summary>
    /// <param name="tag">The type of the value.</param>
    /// <param name="value">The bytes of the value.</param>
    /// <returns>The value.</returns>
    private static object Decode(IppTag tag, byte[] value) => tag switch
    {
        IppTag.Integer or IppTag.Enum when value.Length == sizeof(int) => BinaryPrimitives.ReadInt32BigEndian(value),
        IppTag.Boolean when value.Length == 1 => value[0] != 0,
        IppTag.Range when value.Length == RangeLength => (BinaryPrimitives.ReadInt32BigEndian(value), BinaryPrimitives.ReadInt32BigEndian(value.AsSpan(sizeof(int)))),
        IppTag.Resolution when value.Length == ResolutionLength =>
            (BinaryPrimitives.ReadInt32BigEndian(value), BinaryPrimitives.ReadInt32BigEndian(value.AsSpan(sizeof(int))), (int)value[RangeLength]),
        IppTag.DateTime when value.Length == DateTimeLength => DecodeDateTime(value),
        IppTag.TextWithLanguage or IppTag.NameWithLanguage => DecodeTextWithLanguage(value),
        IppTag.OctetString or IppTag.Unsupported or IppTag.Unknown or IppTag.NoValue => value,
        _ => Encoding.UTF8.GetString(value),
    };

    /// <summary>Decodes text that carries its language; the language is dropped.</summary>
    /// <param name="value">The bytes of the value.</param>
    /// <returns>The text.</returns>
    private static string DecodeTextWithLanguage(byte[] value)
    {
        if (value.Length < sizeof(short))
        {
            return string.Empty;
        }

        var languageLength = BinaryPrimitives.ReadUInt16BigEndian(value);
        var textOffset = sizeof(short) + languageLength + sizeof(short);
        return textOffset > value.Length ? string.Empty : Encoding.UTF8.GetString(value, textOffset, value.Length - textOffset);
    }

    /// <summary>Decodes a date and time: year, month, day, hour, minute, second, tenths, and the offset from coordinated universal time.</summary>
    /// <param name="value">The eleven bytes of the value.</param>
    /// <returns>The date and time.</returns>
    private static DateTimeOffset DecodeDateTime(byte[] value)
    {
        const int signIndex = 8;
        const int minutesIndex = 10;
        var offset = new TimeSpan(value[signIndex + 1], value[minutesIndex], 0);
        var fields = value.AsSpan(sizeof(short));
        var year = BinaryPrimitives.ReadUInt16BigEndian(value);
        return new(year, fields[0], fields[1], fields[sizeof(short)], fields[sizeof(short) + 1], fields[sizeof(int)], value[signIndex] == (byte)'-' ? -offset : offset);
    }

    /// <summary>Writes an attribute with all its values.</summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="attribute">The attribute.</param>
    private static void WriteAttribute(Stream stream, IppAttribute attribute)
    {
        var name = Encoding.UTF8.GetBytes(attribute.Name);
        for (var index = 0; index < attribute.Values.Count; index++)
        {
            stream.WriteByte((byte)attribute.Tag);
            WriteBlock(stream, index == 0 ? name : []);
            WriteBlock(stream, Encode(attribute.Tag, attribute.Values[index]));
        }
    }

    /// <summary>Encodes a value. The print system sends numbers, truth values, ranges and text.</summary>
    /// <param name="tag">The type of the value.</param>
    /// <param name="value">The value.</param>
    /// <returns>The bytes of the value.</returns>
    private static byte[] Encode(IppTag tag, object value)
    {
        if (value is int number)
        {
            var bytes = new byte[sizeof(int)];
            BinaryPrimitives.WriteInt32BigEndian(bytes, number);
            return bytes;
        }

        if (value is bool flag)
        {
            return [flag ? (byte)1 : (byte)0];
        }

        if (value is (int low, int high))
        {
            var bytes = new byte[RangeLength];
            BinaryPrimitives.WriteInt32BigEndian(bytes, low);
            BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(sizeof(int)), high);
            return bytes;
        }

        return value is byte[] raw ? raw : Encoding.UTF8.GetBytes(value as string ?? throw new NotSupportedException($"An IPP value of type {tag} cannot be sent."));
    }

    /// <summary>Writes a length and the bytes it counts.</summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="block">The bytes.</param>
    private static void WriteBlock(Stream stream, byte[] block)
    {
        Span<byte> length = stackalloc byte[sizeof(short)];
        BinaryPrimitives.WriteUInt16BigEndian(length, checked((ushort)block.Length));
        stream.Write(length);
        stream.Write(block);
    }

    /// <summary>Reads a length and the bytes it counts.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <returns>The bytes.</returns>
    private static byte[] ReadBlock(Stream stream)
    {
        Span<byte> length = stackalloc byte[sizeof(short)];
        ReadExactly(stream, length);
        var block = new byte[BinaryPrimitives.ReadUInt16BigEndian(length)];
        ReadExactly(stream, block);
        return block;
    }

    /// <summary>Reads one byte.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <returns>The byte.</returns>
    /// <exception cref="InvalidDataException">The stream ended.</exception>
    private static byte ReadByte(Stream stream)
    {
        var value = stream.ReadByte();
        return value < 0 ? throw new InvalidDataException("The IPP message ends before its end tag.") : (byte)value;
    }

    /// <summary>Fills a buffer from a stream.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="buffer">The buffer.</param>
    /// <exception cref="InvalidDataException">The stream ended.</exception>
    private static void ReadExactly(Stream stream, Span<byte> buffer)
    {
        try
        {
            stream.ReadExactly(buffer);
        }
        catch (EndOfStreamException failure)
        {
            throw new InvalidDataException("The IPP message ends before its end tag.", failure);
        }
    }
}
