// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the bytes that the writer produces for small collections, which were worked out by hand from the rules of the format, and how the reader and writer treat streams.</summary>
public sealed class InkSerializedFormatBytesTests
{
    /// <summary>The number of values that describe a position.</summary>
    private const int ValuesPerPoint = 2;

    /// <summary>The number of points of the many point stroke.</summary>
    private const int ManyPoints = 3000;

    /// <summary>The distance between the points of the many point stroke in HIMETRIC units.</summary>
    private const int PointStep = 7;

    /// <summary>The largest chunk that a stream of the trickle checks returns.</summary>
    private const int TrickleChunk = 1;

    /// <summary>The X position of the second point of the fixture strokes in HIMETRIC units.</summary>
    private const int SecondX = 100;

    /// <summary>The Y position of the second point of the fixture strokes in HIMETRIC units.</summary>
    private const int SecondY = 200;

    /// <summary>The red channel of the color of the second fixture.</summary>
    private const byte FullChannel = 255;

    /// <summary>An empty collection: the header, an empty table of drawing attributes, and the empty tables of transforms.</summary>
    private static readonly byte[] EmptyCollection = [0x00, 0x06, 0x02, 0x00, 0x0F, 0x00, 0x1F, 0x00];

    /// <summary>One stroke with two points and the default attributes: the drawing attributes block, the identity transform as single and double precision values, and the stroke.</summary>
    private static readonly byte[] OneStroke =
    [
        0x00, 0x22,
        0x03, 0x06, 0x48, 0x10, 0x45, 0x35, 0x46, 0x35,
        0x11, 0x00, 0x00, 0x80, 0x3F,
        0x1F, 0x09, 0x11, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xF0, 0x3F,
        0x0A, 0x08, 0x02, 0x08, 0x00, 0x64, 0x09, 0x00, 0x32, 0x00,
    ];

    /// <summary>The same stroke with a red color, which adds the color to the drawing attributes block.</summary>
    private static readonly byte[] RedStroke =
    [
        0x00, 0x25,
        0x03, 0x09, 0x48, 0x10, 0x44, 0xFF, 0x01, 0x45, 0x35, 0x46, 0x35,
        0x11, 0x00, 0x00, 0x80, 0x3F,
        0x1F, 0x09, 0x11, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xF0, 0x3F,
        0x0A, 0x08, 0x02, 0x08, 0x00, 0x64, 0x09, 0x00, 0x32, 0x00,
    ];

    /// <summary>An empty collection is written as eight bytes, and reads back as an empty collection.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task EmptyCollectionIsWrittenAsEightBytes(bool compress)
    {
        var strokes = new StrokeCollection();
        await Assert.That(InkSerializedFormatTestData.Hex(InkSerializedFormatTestData.Save(strokes, compress))).IsEqualTo(InkSerializedFormatTestData.Hex(EmptyCollection));
        await Assert.That(InkSerializedFormatTestData.Load(EmptyCollection).Count).IsEqualTo(0);
    }

    /// <summary>A stroke with two points and the default attributes is written as the bytes that the rules give, and these read back.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task StrokeWithDefaultsIsWrittenAsTheDocumentedBytes(bool compress)
    {
        var strokes = new StrokeCollection { InkSerializedFormatTestData.HimetricStroke(0, 0, SecondX, SecondY) };
        await Assert.That(InkSerializedFormatTestData.Hex(InkSerializedFormatTestData.Save(strokes, compress))).IsEqualTo(InkSerializedFormatTestData.Hex(OneStroke));
        var loaded = InkSerializedFormatTestData.Load(OneStroke);
        await Assert.That(loaded.Count).IsEqualTo(1);
        await Assert.That(InkSerializedFormatTestData.Join(InkSerializedFormatTestData.Positions(loaded[0]))).IsEqualTo("0,0,100,200");
        await Assert.That(loaded[0].DrawingAttributes.Color).IsEqualTo(Colors.Black);
        await Assert.That(loaded[0].DrawingAttributes.Width).IsEqualTo(new DrawingAttributes().Width);
        await Assert.That(loaded[0].DrawingAttributes.Height).IsEqualTo(new DrawingAttributes().Height);
    }

    /// <summary>A color other than black adds the color to the drawing attributes, and it reads back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColorIsWrittenAsOneNumber()
    {
        var stroke = InkSerializedFormatTestData.HimetricStroke(0, 0, SecondX, SecondY);
        stroke.DrawingAttributes.Color = Color.FromRgb(FullChannel, 0, 0);
        var strokes = new StrokeCollection { stroke };
        await Assert.That(InkSerializedFormatTestData.Hex(InkSerializedFormatTestData.Save(strokes, false))).IsEqualTo(InkSerializedFormatTestData.Hex(RedStroke));
        await Assert.That(InkSerializedFormatTestData.Load(RedStroke)[0].DrawingAttributes.Color).IsEqualTo(Color.FromRgb(FullChannel, 0, 0));
    }

    /// <summary>Saving without a compress flag compresses, and compressing makes a stroke with many points smaller.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SaveCompressesByDefault()
    {
        var positions = new int[ManyPoints * ValuesPerPoint];
        for (var index = 0; index < ManyPoints; index++)
        {
            positions[index * ValuesPerPoint] = index * PointStep;
            positions[(index * ValuesPerPoint) + 1] = index;
        }

        var strokes = new StrokeCollection { InkSerializedFormatTestData.HimetricStroke(positions) };
        await using var stream = new MemoryStream();
        strokes.Save(stream);
        var compressed = InkSerializedFormatTestData.Save(strokes, true);
        var plain = InkSerializedFormatTestData.Save(strokes, false);
        var viaDefault = stream.ToArray();
        await Assert.That(InkSerializedFormatTestData.Hex(viaDefault)).IsEqualTo(InkSerializedFormatTestData.Hex(compressed));
        await Assert.That(compressed.Length).IsLessThan(plain.Length);
        var loaded = InkSerializedFormatTestData.Load(compressed);
        await Assert.That(InkSerializedFormatTestData.Join(InkSerializedFormatTestData.Positions(loaded[0]))).IsEqualTo(InkSerializedFormatTestData.Join(positions));
    }

    /// <summary>The save methods reject a missing stream and a stream that cannot be written.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SaveValidatesTheStream()
    {
        var strokes = new StrokeCollection();
        await Assert.That(() => strokes.Save(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => strokes.Save(null!, false)).Throws<ArgumentNullException>();
        await using var readOnly = new InkSerializedFormatLimitedStream([], true, false, true);
        await Assert.That(() => strokes.Save(readOnly)).Throws<ArgumentException>();
        await Assert.That(() => strokes.Save(readOnly, false)).Throws<ArgumentException>();
    }

    /// <summary>The constructor rejects a missing stream, a stream that cannot be read, and a stream that holds nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorValidatesTheStream()
    {
        await Assert.That(static () => new StrokeCollection((Stream)null!)).Throws<ArgumentNullException>();
        await using var writeOnly = new InkSerializedFormatLimitedStream(EmptyCollection, false, true, true);
        await Assert.That(() => new StrokeCollection(writeOnly)).Throws<ArgumentException>();
        await using var empty = new MemoryStream();
        await Assert.That(() => new StrokeCollection(empty)).Throws<ArgumentException>();
        await using var atEnd = new MemoryStream(EmptyCollection) { Position = EmptyCollection.Length };
        await Assert.That(() => new StrokeCollection(atEnd)).Throws<ArgumentException>();
    }

    /// <summary>A stream that cannot seek is copied first, and the copy stops after the first read that returns less than a whole buffer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StreamsThatCannotSeekAreCopiedFirst()
    {
        await using var whole = new InkSerializedFormatLimitedStream(OneStroke, true, false, false);
        await Assert.That(new StrokeCollection(whole).Count).IsEqualTo(1);
        await using var trickle = new InkSerializedFormatLimitedStream(OneStroke, true, false, false, TrickleChunk);
        await Assert.That(() => new StrokeCollection(trickle)).Throws<ArgumentException>();
    }

    /// <summary>The reader starts at the position of the stream, so data that follows other data is read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReaderStartsAtThePositionOfTheStream()
    {
        await using var stream = new MemoryStream();
        stream.Write(RedStroke);
        stream.Position = 0;
        var strokes = new StrokeCollection(stream);
        await Assert.That(strokes.Count).IsEqualTo(1);
        await Assert.That(stream.Position).IsEqualTo(stream.Length);
    }
}
