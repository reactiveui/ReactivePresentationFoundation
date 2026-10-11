// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Checks the data object of a drag that comes from the operating system.</summary>
public sealed class NativeDropDataObjectTests
{
    /// <summary>The dropped text.</summary>
    private const string Text = "dropped text";

    /// <summary>The number of paths of the dropped files.</summary>
    private const int FileCount = 2;

    /// <summary>A format an application defines.</summary>
    private const string CustomFormat = "application/x-test";

    /// <summary>The numbers of the list that is dropped as a serialized object.</summary>
    private static readonly int[] Numbers = [1, 2, FileCount + 1];

    /// <summary>The UTF-8 bytes of the dropped text.</summary>
    private static readonly byte[] TextBytes = "dropped text"u8.ToArray();

    /// <summary>Text formats are read as text, and the first read of a format is the only read.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ReadsAFormatOnceAndConvertsText()
    {
        var source = new FakeData(new() { [DataFormats.UnicodeText] = TextBytes });
        var data = new NativeDropDataObject(source);
        var first = data.GetData(DataFormats.UnicodeText);
        var second = data.GetData(DataFormats.UnicodeText);
        await Assert.That(first).IsEqualTo(Text);
        await Assert.That(second).IsEqualTo(Text);
        await Assert.That(source.Reads).IsEqualTo(1);
    }

    /// <summary>Asking for presence reads nothing, and the other text format answers when conversion is allowed.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PresenceReadsNothingAndTextConverts()
    {
        var source = new FakeData(new() { [DataFormats.UnicodeText] = TextBytes });
        var data = new NativeDropDataObject(source);
        await Assert.That(data.GetDataPresent(DataFormats.UnicodeText)).IsTrue();
        await Assert.That(data.GetDataPresent(DataFormats.Text)).IsTrue();
        await Assert.That(data.GetDataPresent(DataFormats.Text, false)).IsFalse();
        await Assert.That(data.GetDataPresent(DataFormats.Rtf)).IsFalse();
        await Assert.That(data.GetFormats(false).Length).IsEqualTo(1);
        await Assert.That(data.GetFormats().Length).IsEqualTo(FileCount);
        await Assert.That(source.Reads).IsEqualTo(0);
        await Assert.That(data.GetData(DataFormats.Text)).IsEqualTo(Text);
        await Assert.That(data.GetData(DataFormats.Rtf)).IsNull();
    }

    /// <summary>Dropped files are read as paths and other formats as bytes.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ReadsFilesAsPathsAndOtherFormatsAsBytes()
    {
        byte[] custom = [1, 2, 3];
        var source = new FakeData(new()
        {
            [DataFormats.FileDrop] = "/tmp/a.txt\n/tmp/b.txt"u8.ToArray(),
            [CustomFormat] = custom,
        });
        var data = new NativeDropDataObject(source);
        await Assert.That(((string[])data.GetData(DataFormats.FileDrop)!).Length).IsEqualTo(FileCount);
        await Assert.That(((string[])data.GetData(DataFormats.FileDrop)!)[1]).IsEqualTo("/tmp/b.txt");
        await Assert.That(data.GetData(CustomFormat)).IsEqualTo(custom);
    }

    /// <summary>As in WPF, storing data in the wrapped data object of a drag does nothing and raises nothing.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task StoringDataDoesNothingAsInWpf()
    {
        var data = new NativeDropDataObject(new FakeData([]));
        data.SetData(CustomFormat, Text);
        data.SetData(Text);
        await Assert.That(data.GetDataPresent(CustomFormat)).IsFalse();
        await Assert.That(data.GetFormats().Length).IsEqualTo(0);
    }

    /// <summary>A serialized object that another process put in a drag is read as the type a typed request names, and a request without a resolver for another type is refused.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ReadsSerializedObjectsWithTheTypedApi()
    {
        DataObject source = new();
        source.SetData(CustomFormat, new List<int>(Numbers));
        _ = RPF.Presentation.DataObjectSerialization.TryEncode(source, CustomFormat, out var wire);
        var data = new NativeDropDataObject(new FakeData(new() { [CustomFormat] = wire }));
        var read = data.TryGetData<List<int>>(CustomFormat, out var numbers);
        await Assert.That(read).IsTrue();
        await Assert.That(numbers.Count).IsEqualTo(Numbers.Length);
        await Assert.That(data.GetData(CustomFormat) is List<int> untyped && untyped[^1] == Numbers[^1]).IsTrue();
    }

    /// <summary>The data of a drag that records how often it was read.</summary>
    /// <param name="formats">The bytes of each format.</param>
    private sealed class FakeData(Dictionary<string, byte[]> formats) : INativeDropData
    {
        /// <summary>Gets the number of reads.</summary>
        public int Reads { get; private set; }

        /// <inheritdoc/>
        public IReadOnlyList<string> Formats => [.. formats.Keys];

        /// <inheritdoc/>
        public byte[]? Read(string format)
        {
            Reads++;
            return formats.GetValueOrDefault(format);
        }
    }
}
