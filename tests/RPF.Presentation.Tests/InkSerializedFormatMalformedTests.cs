// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Ink;

namespace RPF.Presentation.Tests;

/// <summary>Checks how the reader of the Ink Serialized Format treats data that is cut off, wrong, or holds blocks that it does not know.</summary>
public sealed class InkSerializedFormatMalformedTests
{
    /// <summary>The tag of a block that the reader does not know, which lies between the tags that the format reserves.</summary>
    private const byte UnknownTag = 0x28;

    /// <summary>The tag of a block that the reader does not know, which lies between the reserved tags and the custom tags.</summary>
    private const byte UnknownGuidRangeTag = 0x5A;

    /// <summary>The text that starts a stream that holds the format as base 64 text.</summary>
    private const string Base64Header = "base64:";

    /// <summary>The number of values that a byte can take.</summary>
    private const int ByteValues = 256;

    /// <summary>The largest length that the header of a short stream can hold in one byte.</summary>
    private const int ShortHeader = 127;

    /// <summary>A valid stream of one stroke of two points.</summary>
    private static readonly byte[] OneStroke =
    [
        0x00, 0x22,
        0x03, 0x06, 0x48, 0x10, 0x45, 0x35, 0x46, 0x35,
        0x11, 0x00, 0x00, 0x80, 0x3F,
        0x1F, 0x09, 0x11, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xF0, 0x3F,
        0x0A, 0x08, 0x02, 0x08, 0x00, 0x64, 0x09, 0x00, 0x32, 0x00,
    ];

    /// <summary>The body of the valid stream, which holds its blocks.</summary>
    private static readonly byte[] Body = OneStroke[2..];

    /// <summary>A stream whose first number is not the zero that the format starts with.</summary>
    private static readonly byte[] WrongHeader = [0x01, 0x00];

    /// <summary>A stream that claims to hold far more bytes than it does.</summary>
    private static readonly byte[] SizeTooLarge = [0x00, ShortHeader, 0x03, 0x06];

    /// <summary>A block of an unknown tag with two bytes of data.</summary>
    private static readonly byte[] UnknownBlock = [UnknownTag, 0x02, 0xAA, 0xBB];

    /// <summary>A block of an unknown tag in the range of the reserved identifiers.</summary>
    private static readonly byte[] UnknownGuidRangeBlock = [UnknownGuidRangeTag, 0x01, 0xCC];

    /// <summary>The ink space rectangle block: tag zero and four signed numbers.</summary>
    private static readonly byte[] InkSpaceRectangleBlock = [0x00, 0x00, 0x00, 0x64, 0x64];

    /// <summary>The persistence format block that says the stream was stored in a GIF image.</summary>
    private static readonly byte[] PersistenceFormatBlock = [0x1C, 0x01, 0x01];

    /// <summary>The size block of a fortified image.</summary>
    private static readonly byte[] HimetricSizeBlock = [0x1D, 0x02, 0x14, 0x28];

    /// <summary>A compression header, which the reader skips.</summary>
    private static readonly byte[] CompressionHeaderBlock = [0x0E, 0x02, 0x01, 0x02];

    /// <summary>The identifiers of the strokes, which the reader does not keep.</summary>
    private static readonly byte[] StrokeIdsBlock = [0x1E, 0x03, 0x01, 0xAA, 0xBB];

    /// <summary>A stroke block that claims a size that does not fit in 32 bits.</summary>
    private static readonly byte[] HugeStrokeSize = [0x00, 0x07, 0x0A, 0xFF, 0xFF, 0xFF, 0xFF, 0x0F];

    /// <summary>A stroke block whose point count is the largest number.</summary>
    private static readonly byte[] HugePointCount = [0x00, 0x08, 0x0A, 0x06, 0xFF, 0xFF, 0xFF, 0xFF, 0x0F, 0x00];

    /// <summary>The blocks that the reader reads and skips, which can be put before the blocks of the strokes.</summary>
    private static readonly byte[][] SkippedBlocks =
    [
        UnknownBlock,
        UnknownGuidRangeBlock,
        InkSpaceRectangleBlock,
        PersistenceFormatBlock,
        HimetricSizeBlock,
        CompressionHeaderBlock,
        StrokeIdsBlock,
    ];

    /// <summary>A stream with the wrong first number, or a size that is larger than the data, is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrongHeaderAndWrongSizeAreRejected()
    {
        await Assert.That(static () => InkSerializedFormatTestData.Load(WrongHeader)).Throws<ArgumentException>();
        await Assert.That(static () => InkSerializedFormatTestData.Load(SizeTooLarge)).Throws<ArgumentException>();
        var smaller = (byte[])OneStroke.Clone();
        smaller[1]--;
        await Assert.That(() => InkSerializedFormatTestData.Load(smaller)).Throws<ArgumentException>();
    }

    /// <summary>Every stream that ends early is rejected with an argument exception.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TruncatedStreamsAreRejected()
    {
        for (var length = 1; length < OneStroke.Length; length++)
        {
            var truncated = OneStroke[..length];
            await Assert.That(() => InkSerializedFormatTestData.Load(truncated)).Throws<ArgumentException>().Because(length.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    /// <summary>Changing any byte of a valid stream either still loads or is rejected with an argument exception, and never fails in another way.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryChangedByteLoadsOrIsRejectedAsInvalid()
    {
        for (var position = 0; position < OneStroke.Length; position++)
        {
            for (var value = 0; value < ByteValues; value++)
            {
                var changed = (byte[])OneStroke.Clone();
                changed[position] = (byte)value;
                var failure = TryLoad(changed);
                await Assert.That(failure is null || failure is ArgumentException).IsTrue().Because($"{position}:{value}:{failure}");
            }
        }
    }

    /// <summary>Blocks that the reader skips or reads without keeping do not stop the strokes from loading.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SkippedBlocksDoNotStopTheStrokesFromLoading()
    {
        foreach (var block in SkippedBlocks)
        {
            var bytes = WithPrefix(block);
            var loaded = InkSerializedFormatTestData.Load(bytes);
            await Assert.That(loaded.Count).IsEqualTo(1);
            await Assert.That(InkSerializedFormatTestData.Join(InkSerializedFormatTestData.Positions(loaded[0]))).IsEqualTo("0,0,100,200");
        }
    }

    /// <summary>A size that does not fit in 32 bits, or a point count that the data cannot hold, is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HugeSizesAreRejected()
    {
        await Assert.That(static () => InkSerializedFormatTestData.Load(HugeStrokeSize)).Throws<ArgumentException>();
        await Assert.That(static () => InkSerializedFormatTestData.Load(HugePointCount)).Throws<ArgumentException>();
    }

    /// <summary>A stream that holds the format as base 64 text after a header, with or without the terminating zero, is read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Base64TextIsRead()
    {
        var text = Encoding.ASCII.GetBytes($"{Base64Header}{Convert.ToBase64String(OneStroke)}");
        var loaded = InkSerializedFormatTestData.Load(text);
        await Assert.That(loaded.Count).IsEqualTo(1);
        var terminated = Encoding.ASCII.GetBytes($"{Base64Header}{Convert.ToBase64String(OneStroke)}\0");
        await Assert.That(InkSerializedFormatTestData.Load(terminated).Count).IsEqualTo(1);
        var invalid = "base64:!!!!"u8.ToArray();
        await Assert.That(() => InkSerializedFormatTestData.Load(invalid)).Throws<FormatException>();
        var empty = "base64:"u8.ToArray();
        await Assert.That(() => InkSerializedFormatTestData.Load(empty)).Throws<ArgumentException>();
    }

    /// <summary>A GIF image that holds the format in its comment is read, and an image without a comment is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifCommentIsRead()
    {
        var loaded = InkSerializedFormatTestData.Load(BuildGif(OneStroke, true));
        await Assert.That(loaded.Count).IsEqualTo(1);
        await Assert.That(InkSerializedFormatTestData.Join(InkSerializedFormatTestData.Positions(loaded[0]))).IsEqualTo("0,0,100,200");
        var withoutComment = BuildGif(OneStroke, false);
        await Assert.That(() => InkSerializedFormatTestData.Load(withoutComment)).Throws<ArgumentException>();
        var encoded = Encoding.ASCII.GetBytes($"{Base64Header}{Convert.ToBase64String(BuildGif(OneStroke, true))}");
        await Assert.That(InkSerializedFormatTestData.Load(encoded).Count).IsEqualTo(1);
    }

    /// <summary>Loads bytes and returns the exception that was thrown, or null.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The exception, or null when the load succeeded.</returns>
    private static Exception? TryLoad(byte[] bytes)
    {
        try
        {
            _ = InkSerializedFormatTestData.Load(bytes);
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    /// <summary>Puts a block in front of the blocks of the valid stream.</summary>
    /// <param name="block">The block.</param>
    /// <returns>The new stream.</returns>
    private static byte[] WithPrefix(byte[] block)
    {
        List<byte> bytes = [0x00, (byte)(Body.Length + block.Length)];
        bytes.AddRange(block);
        bytes.AddRange(Body);
        return bytes.ToArray();
    }

    /// <summary>Builds a GIF image that holds a stream in a comment.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="withComment">Whether the image holds the comment.</param>
    /// <returns>The image.</returns>
    private static byte[] BuildGif(byte[] stream, bool withComment)
    {
        List<byte> bytes = [.. "GIF89a"u8, 0x01, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00];
        if (withComment)
        {
            bytes.AddRange([0x21, 0xFE, (byte)stream.Length]);
            bytes.AddRange(stream);
            bytes.Add(0x00);
        }

        bytes.AddRange([0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00, 0x02, 0x02, 0x44, 0x01, 0x00, 0x3B]);
        return bytes.ToArray();
    }
}
