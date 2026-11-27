// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the automatic format conversion table and the typed members of <see cref="DataObject"/>.</summary>
public sealed class DataObjectConversionTests
{
    /// <summary>The format name of a bitmap source.</summary>
    private const string BitmapSourceName = "System.Windows.Media.Imaging.BitmapSource";

    /// <summary>The format name of a file name in Unicode.</summary>
    private const string FileNameWName = "FileNameW";

    /// <summary>The format name of a file name.</summary>
    private const string FileNameName = "FileName";

    /// <summary>The text stored in the text tests.</summary>
    private const string Greeting = "hello";

    /// <summary>A PNG of one pixel.</summary>
    private const string PngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIHWP4z8DwHwAFgAI/ScLbtAAAAABJRU5ErkJggg==";

    /// <summary>The first test path.</summary>
    private const string FirstPath = "/tmp/a.txt";

    /// <summary>The second test path.</summary>
    private const string SecondPath = "/tmp/b.txt";

    /// <summary>A value of <see cref="TextDataFormat"/> that is not defined.</summary>
    private const TextDataFormat UndefinedTextFormat = (TextDataFormat)99;

    /// <summary>The number of formats of the text group.</summary>
    private const int TextGroupSize = 3;

    /// <summary>The number of paths of the file list tests.</summary>
    private const int PathCount = 2;

    /// <summary>The length of the first audio payload.</summary>
    private const int FirstAudioLength = 3;

    /// <summary>The length of the second audio payload.</summary>
    private const int SecondAudioLength = 2;

    /// <summary>The first audio payload.</summary>
    private static readonly byte[] FirstAudio = "abc"u8.ToArray();

    /// <summary>The second audio payload.</summary>
    private static readonly byte[] SecondAudio = "de"u8.ToArray();

    /// <summary>Converts between Text, UnicodeText and the string type name.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task TextFormatsConvertIntoEachOther()
    {
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, Greeting, true);
        await Assert.That(data.GetData(DataFormats.Text)).IsEqualTo(Greeting);
        await Assert.That(data.GetData(DataFormats.StringFormat)).IsEqualTo(Greeting);
        await Assert.That(data.GetData(DataFormats.Text, false)).IsNull();
        await Assert.That(data.GetFormats(false).Length).IsEqualTo(1);
        var converted = data.GetFormats(true);
        await Assert.That(converted.Length).IsEqualTo(TextGroupSize);
        await Assert.That(converted.Contains(DataFormats.Text)).IsTrue();
        await Assert.That(converted.Contains(DataFormats.StringFormat)).IsTrue();
        await Assert.That(converted.Contains(DataFormats.UnicodeText)).IsTrue();
    }

    /// <summary>Does not convert content that was stored without conversion.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task NonConvertibleTextStaysUnderItsFormat()
    {
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, Greeting, false);
        await Assert.That(data.GetDataPresent(DataFormats.Text)).IsFalse();
        await Assert.That(data.GetFormats(true).Length).IsEqualTo(1);
    }

    /// <summary>Stores and reads text in every text data format, and rejects unknown formats.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task SetTextCoversEveryTextDataFormat()
    {
        var data = new DataObject();
        foreach (var format in Enum.GetValues<TextDataFormat>())
        {
            data.SetText($"value {format}", format);
            await Assert.That(data.ContainsText(format)).IsTrue();
            await Assert.That(data.GetText(format)).IsEqualTo($"value {format}");
        }

        await Assert.That(() => data.SetText("x", UndefinedTextFormat)).Throws<InvalidEnumArgumentException>();
        await Assert.That(() => data.GetText(UndefinedTextFormat)).Throws<InvalidEnumArgumentException>();
    }

    /// <summary>Converts between a file drop list and the single file name formats.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task FileDropConvertsToFileNames()
    {
        var data = new DataObject();
        var list = new StringCollection { FirstPath, SecondPath };
        data.SetFileDropList(list);
        await Assert.That(data.ContainsFileDropList()).IsTrue();
        await Assert.That(data.GetData(FileNameWName)).IsEqualTo(FirstPath);
        await Assert.That(data.GetData(FileNameName)).IsEqualTo(FirstPath);
        await Assert.That(data.GetData(FileNameName, false)).IsNull();
        await Assert.That(data.GetFormats(true).Contains(FileNameWName)).IsTrue();
        var read = data.GetFileDropList();
        await Assert.That(read.Count).IsEqualTo(PathCount);
        await Assert.That(read[1]).IsEqualTo(SecondPath);
    }

    /// <summary>Reads a file name as a file drop list.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task FileNameConvertsToFileDropList()
    {
        var data = new DataObject();
        data.SetData(FileNameWName, FirstPath, true);
        var read = data.GetFileDropList();
        await Assert.That(read.Count).IsEqualTo(1);
        await Assert.That(read[0]).IsEqualTo(FirstPath);
        await Assert.That(data.ContainsFileDropList()).IsFalse();
    }

    /// <summary>Rejects empty file drop lists.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task EmptyFileDropListIsRejected()
    {
        await Assert.That(static () => new DataObject().SetFileDropList([])).Throws<ArgumentException>();
    }

    /// <summary>Keeps an image as the object that was stored and offers it under its type name.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ImagesAreStoredByReferenceAndConvertToTheTypeName()
    {
        var bitmap = RPF.Presentation.BitmapSourceHost.CreateEncoded(Convert.FromBase64String(PngBase64), 1, 1);
        var data = new DataObject();
        data.SetImage(bitmap);
        await Assert.That(data.ContainsImage()).IsTrue();
        await Assert.That(data.GetImage()).IsEqualTo(bitmap);
        await Assert.That(data.GetData(BitmapSourceName)).IsEqualTo(bitmap);
        await Assert.That(data.GetFormats(true).Contains(BitmapSourceName)).IsTrue();
        await Assert.That(data.GetFormats(false).Length).IsEqualTo(1);
    }

    /// <summary>Stores audio from bytes and from a stream.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task AudioRoundTripsThroughBytesAndStreams()
    {
        var data = new DataObject();
        data.SetAudio(FirstAudio);
        await Assert.That(data.ContainsAudio()).IsTrue();
        await using var first = data.GetAudioStream()!;
        await Assert.That(first.Length).IsEqualTo((long)FirstAudioLength);
        var other = new DataObject();
        await using var source = new MemoryStream(SecondAudio);
        other.SetAudio(source);
        await using var second = other.GetAudioStream()!;
        await Assert.That(second.Length).IsEqualTo((long)SecondAudioLength);
        await Assert.That(new DataObject().GetAudioStream()).IsNull();
    }

    /// <summary>Keeps custom objects in the data object by reference under the name given or the type name.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task CustomObjectsAreKeptByReference()
    {
        var value = new CustomPayload("x");
        var data = new DataObject();
        data.SetData("My.Custom", value);
        data.SetData(value);
        await Assert.That(ReferenceEquals(data.GetData("My.Custom"), value)).IsTrue();
        await Assert.That(ReferenceEquals(data.GetData(typeof(CustomPayload)), value)).IsTrue();
        await Assert.That(data.GetFormats(false).Contains(typeof(CustomPayload).FullName!)).IsTrue();
    }

    /// <summary>Keeps the conversion flag of every format when a data object is copied.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task CopyConstructorKeepsConversions()
    {
        var source = new DataObject();
        source.SetFileDropList(new StringCollection { FirstPath });
        source.SetData("Plain", "p", false);
        var copy = new DataObject(source);
        await Assert.That(copy.GetData(FileNameWName)).IsEqualTo(FirstPath);
        await Assert.That(copy.GetData("Plain", false)).IsEqualTo("p");
    }

    /// <summary>A custom object type with no serialization.</summary>
    /// <param name="Value">The value.</param>
    private sealed record CustomPayload(string Value);
}
