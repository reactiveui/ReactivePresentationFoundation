// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks the Wayland wire encoding against the byte layout the protocol specifies.</summary>
public class WireTests
{
    /// <summary>The size of the object id and size/opcode header in bytes.</summary>
    private const int HeaderBytes = 8;

    /// <summary>The size of one wire word in bytes.</summary>
    private const int WordBytes = 4;

    /// <summary>The id given to the second message in tests that send two.</summary>
    private const uint SecondObject = 2;

    /// <summary>The bit position of the message size within the second header word.</summary>
    private const int SizeShift = 16;

    /// <summary>The header of a message is the object id followed by size in the high half and opcode in the low half.</summary>
    /// <param name="objectId">The target object id.</param>
    /// <param name="opcode">The request opcode.</param>
    /// <param name="argument">The single argument written.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(5U, 3, 7U)]
    [Arguments(0xFF000001U, 0, 0U)]
    public async Task HeaderCarriesObjectIdSizeAndOpcode(uint objectId, int opcode, uint argument)
    {
        var writer = new WireWriter();
        writer.Begin(objectId, opcode);
        writer.WriteUInt(argument);
        writer.End();

        var bytes = writer.Written.ToArray();
        var size = (uint)(HeaderBytes + WordBytes);
        await Assert.That(bytes.Length).IsEqualTo((int)size);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(bytes)).IsEqualTo(objectId);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(WordBytes))).IsEqualTo((size << SizeShift) | (uint)opcode);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(HeaderBytes))).IsEqualTo(argument);
    }

    /// <summary>A string is sent with its length including the NUL and padded to four bytes.</summary>
    /// <param name="text">The text to send.</param>
    /// <param name="bodyBytes">The expected argument size: the length word plus the padded string.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments("hi", 8)]
    [Arguments("abc", 8)]
    [Arguments("abcd", 12)]
    [Arguments("", 8)]
    public async Task StringIsNulTerminatedAndPadded(string text, int bodyBytes)
    {
        var writer = new WireWriter();
        writer.Begin(1, 0);
        writer.WriteString(text);
        writer.End();

        var body = writer.Written[HeaderBytes..].ToArray();
        await Assert.That(body.Length).IsEqualTo(bodyBytes);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(body)).IsEqualTo((uint)(Encoding.UTF8.GetByteCount(text) + 1));
        await Assert.That(body[^1]).IsEqualTo((byte)0);
    }

    /// <summary>Values written by the writer are read back unchanged.</summary>
    /// <param name="word">An unsigned value.</param>
    /// <param name="negative">A signed value.</param>
    /// <param name="fixedPoint">A fixed-point value representable in 24.8.</param>
    /// <param name="text">A string value.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(0xDEADBEEFU, -42, 1.5, "wl_compositor")]
    [Arguments(0U, int.MinValue, -0.25, "")]
    public async Task ReaderReturnsWhatWriterWrote(uint word, int negative, double fixedPoint, string text)
    {
        var writer = new WireWriter();
        writer.Begin(SecondObject, 1);
        writer.WriteUInt(word);
        writer.WriteInt(negative);
        writer.WriteFixed(fixedPoint);
        writer.WriteString(text);
        writer.End();

        var (readWord, readNegative, readFixed, readText, remaining) = ReadAll(writer.Written[HeaderBytes..]);
        await Assert.That(readWord).IsEqualTo(word);
        await Assert.That(readNegative).IsEqualTo(negative);
        await Assert.That(readFixed).IsEqualTo(fixedPoint);
        await Assert.That(readText).IsEqualTo(text);
        await Assert.That(remaining).IsEqualTo(0);
    }

    /// <summary>A 24.8 fixed-point number multiplies by 256.</summary>
    /// <param name="value">The number to write.</param>
    /// <param name="encoded">The expected wire integer.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(1.5, 384)]
    [Arguments(-1.0, -256)]
    [Arguments(0.0, 0)]
    public async Task FixedPointUsesEightFractionBits(double value, int encoded)
    {
        var writer = new WireWriter();
        writer.Begin(1, 0);
        writer.WriteFixed(value);
        writer.End();

        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(writer.Written[HeaderBytes..])).IsEqualTo(encoded);
    }

    /// <summary>Several messages can share one buffer and each keeps its own size.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ConsecutiveMessagesKeepTheirOwnSizes()
    {
        var writer = new WireWriter();
        writer.Begin(1, 0);
        writer.WriteUInt(1);
        writer.End();
        var firstSize = writer.Length;
        writer.Begin(SecondObject, 1);
        writer.End();

        await Assert.That(writer.Length).IsEqualTo(firstSize + HeaderBytes);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(writer.Written[(firstSize + WordBytes)..]) >> SizeShift).IsEqualTo((uint)HeaderBytes);
    }

    /// <summary>Sent bytes leave the buffer and the unsent remainder moves to the front.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ConsumeKeepsTheUnsentRemainder()
    {
        var writer = new WireWriter();
        writer.Begin(1, 0);
        writer.End();
        writer.Begin(SecondObject, 0);
        writer.End();

        writer.Consume(HeaderBytes);

        await Assert.That(writer.Length).IsEqualTo(HeaderBytes);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(writer.Written)).IsEqualTo(SecondObject);
    }

    /// <summary>A string that claims more bytes than the message holds is rejected.</summary>
    /// <param name="claimedLength">The length the string claims.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(100U)]
    [Arguments(uint.MaxValue)]
    public async Task OverlongStringIsRejected(uint claimedLength)
    {
        var body = new byte[HeaderBytes];
        BinaryPrimitives.WriteUInt32LittleEndian(body, claimedLength);

        var failed = false;
        try
        {
            var reader = new WireReader(body);
            _ = reader.ReadString();
        }
        catch (Exception error) when (error is InvalidDataException or OverflowException)
        {
            failed = true;
        }

        await Assert.That(failed).IsTrue();
    }

    /// <summary>Reads one word, one signed value, one fixed-point value and one string, which keeps the reader out of async methods.</summary>
    /// <param name="body">The message body.</param>
    /// <returns>The values read and the bytes left over.</returns>
    private static (uint Word, int Negative, double Fixed, string Text, int Remaining) ReadAll(ReadOnlySpan<byte> body)
    {
        var reader = new WireReader(body);
        var word = reader.ReadUInt();
        var negative = reader.ReadInt();
        var fixedPoint = reader.ReadFixed();
        var text = Encoding.UTF8.GetString(reader.ReadString());
        return (word, negative, fixedPoint, text, reader.Remaining);
    }
}
