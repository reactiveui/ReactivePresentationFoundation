// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;
using System.IO.Packaging;

namespace RPF.WindowsBase.Tests;

/// <summary>Round-trips storages and streams through serialized compound file containers.</summary>
public sealed class CompoundStorageParityRoundTripTests
{
    /// <summary>The number of children created to exercise the sibling tree.</summary>
    private const int ManyChildCount = 150;

    /// <summary>The length of a stream that spans many regular sectors and is not sector aligned.</summary>
    private const int LargeStreamLength = (3 * 1024 * 1024) + 17;

    /// <summary>The offset of the major version in the header.</summary>
    private const int MajorVersionOffset = 26;

    /// <summary>The major version of a container with 4096-byte sectors.</summary>
    private const ushort MajorVersion4 = 4;

    /// <summary>The seed of the large stream pattern.</summary>
    private const int LargeSeed = 7;

    /// <summary>The seed of the file container pattern.</summary>
    private const int FileSeed = 3;

    /// <summary>The seed of the edited stream pattern.</summary>
    private const int EditSeed = 1;

    /// <summary>The divisor that shrinks the edited stream.</summary>
    private const int ShrinkDivisor = 2;

    /// <summary>The name of the stream that holds a large pattern.</summary>
    private const string LargeName = "large";

    /// <summary>The name of the stream used by the edit test.</summary>
    private const string EditName = "edit";

    /// <summary>The name of the stream used by the case test.</summary>
    private const string DataStreamName = "DataStream";

    /// <summary>The name of the outer storage of the nesting test.</summary>
    private const string OuterName = "outer";

    /// <summary>The name of the inner storage of the nesting test.</summary>
    private const string InnerName = "inner";

    /// <summary>The name of the leaf stream of the nesting test.</summary>
    private const string LeafName = "leaf";

    /// <summary>The text written into the leaf stream.</summary>
    private const string Greeting = "hello";

    /// <summary>The text written over the start of an edited stream.</summary>
    private const string Patch = "patched";

    /// <summary>The stream sizes that cover the mini stream boundaries.</summary>
    private static readonly int[] MiniSizes = [1, 63, 64, 65, 500, 4095];

    /// <summary>The names of the streams used by the enumeration test, in the order the directory returns them.</summary>
    private static readonly string[] ExpectedOrder = ["A", "b", "longer"];

    /// <summary>An empty container reopens with no children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyContainerReopensWithoutChildren()
    {
        await using var stream = new MemoryStream();
        CompoundStorageParityHelpers.CreateContainer(stream).Close();
        var reopened = CompoundStorageParityHelpers.OpenContainer(stream);
        await Assert.That(reopened.Root.GetStreams().Length).IsEqualTo(0);
        await Assert.That(reopened.Root.GetSubStorages().Length).IsEqualTo(0);
        reopened.Close();
    }

    /// <summary>Streams on both sides of the mini stream boundary, and a large stream, read back byte for byte after reopening.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MiniAndRegularStreamsRoundTripAfterReopen()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        foreach (var size in MiniSizes)
        {
            CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream(NameFor(size)), CompoundStorageParityHelpers.Pattern(size, size));
        }

        CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream(LargeName), CompoundStorageParityHelpers.Pattern(LargeStreamLength, LargeSeed));
        container.Close();

        var reopened = CompoundStorageParityHelpers.OpenContainer(stream);
        foreach (var size in MiniSizes)
        {
            var actual = CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo(NameFor(size)));
            await Assert.That(actual.SequenceEqual(CompoundStorageParityHelpers.Pattern(size, size))).IsTrue();
        }

        var large = CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo(LargeName));
        await Assert.That(large.SequenceEqual(CompoundStorageParityHelpers.Pattern(LargeStreamLength, LargeSeed))).IsTrue();
        reopened.Close();
    }

    /// <summary>Nested storages and the stream inside them persist and are found again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedStoragesAndStreamsSurviveReopen()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var inner = container.Root.CreateSubStorage(OuterName).CreateSubStorage(InnerName);
        CompoundStorageParityHelpers.WriteStream(inner.CreateStream(LeafName), Utf8(Greeting));
        container.Close();

        var reopened = CompoundStorageParityHelpers.OpenContainer(stream);
        var outer = reopened.Root.GetSubStorageInfo(OuterName);
        await Assert.That(outer.SubStorageExists(InnerName.ToUpperInvariant())).IsTrue();
        var leaf = outer.GetSubStorageInfo(InnerName).GetStreamInfo(LeafName);
        await Assert.That(CompoundStorageParityHelpers.ReadStream(leaf).SequenceEqual(Utf8(Greeting))).IsTrue();
        reopened.Close();
    }

    /// <summary>Names keep their casing, but lookups and existence checks ignore case.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamesPreserveCasingButCompareCaseInsensitively()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var created = container.Root.CreateStream(DataStreamName);
        await Assert.That(created.Name).IsEqualTo(DataStreamName);
        await Assert.That(container.Root.StreamExists(DataStreamName.ToLowerInvariant())).IsTrue();
        await Assert.That(container.Root.GetStreamInfo(DataStreamName.ToUpperInvariant()).Name).IsEqualTo(DataStreamName);
        container.Close();
    }

    /// <summary>Enumeration returns visible children in directory order and hides reserved names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumerationIsOrderedAndHidesReservedNames()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        _ = root.CreateStream("longer");
        _ = root.CreateStream("b");
        _ = root.CreateStream("A");
        _ = root.CreateStream("\u0001hidden");
        _ = root.CreateSubStorage("store");
        var streams = root.GetStreams();
        await Assert.That(streams.Length).IsEqualTo(ExpectedOrder.Length);
        for (var i = 0; i < ExpectedOrder.Length; i++)
        {
            await Assert.That(streams[i].Name).IsEqualTo(ExpectedOrder[i]);
        }

        var storages = root.GetSubStorages();
        await Assert.That(storages.Length).IsEqualTo(1);
        await Assert.That(storages[0].Name).IsEqualTo("store");
        container.Close();
    }

    /// <summary>Deleted streams and storages stay gone after the container is reopened.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletedElementsAreRemovedAfterReopen()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        _ = container.Root.CreateStream("keep");
        _ = container.Root.CreateStream("drop");
        _ = container.Root.CreateSubStorage("gone").CreateStream("child");
        container.Root.DeleteStream("drop");
        container.Root.DeleteSubStorage("gone");
        container.Close();

        var reopened = CompoundStorageParityHelpers.OpenContainer(stream);
        await Assert.That(reopened.Root.StreamExists("drop")).IsFalse();
        await Assert.That(reopened.Root.SubStorageExists("gone")).IsFalse();
        await Assert.That(reopened.Root.StreamExists("keep")).IsTrue();
        reopened.Close();
    }

    /// <summary>A modified stream reads back its new length and content after a flush, and shrinking drops the tail.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ModifiedContentIsCommittedOnFlush()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var info = container.Root.CreateStream(EditName);
        CompoundStorageParityHelpers.WriteStream(info, CompoundStorageParityHelpers.Pattern(LargeStreamLength, EditSeed));
        container.Flush();
        await using (var edit = info.GetStream(FileMode.Open))
        {
            edit.Position = 0;
            edit.Write(Utf8(Patch));
            edit.SetLength(LargeStreamLength / ShrinkDivisor);
        }

        container.Close();
        var reopened = CompoundStorageParityHelpers.OpenContainer(stream);
        var actual = CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo(EditName));
        await Assert.That(actual.Length).IsEqualTo(LargeStreamLength / ShrinkDivisor);
        await Assert.That(actual.AsSpan(0, Patch.Length).SequenceEqual(Utf8(Patch))).IsTrue();
        reopened.Close();
    }

    /// <summary>Many siblings serialize to a directory that satisfies the red-black and ordering rules.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ManyChildrenSerializeToAValidRedBlackDirectory()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        for (var i = 0; i < ManyChildCount; i++)
        {
            _ = container.Root.CreateStream($"item{i.ToString(CultureInfo.InvariantCulture)}");
        }

        container.Close();
        await Assert.That(CompoundStorageParityHelpers.ValidateDirectory(stream.ToArray()).Count).IsEqualTo(0);
        var reopened = CompoundStorageParityHelpers.OpenContainer(stream);
        await Assert.That(reopened.Root.GetStreams().Length).IsEqualTo(ManyChildCount);
        reopened.Close();
    }

    /// <summary>A container file written with 4096-byte sectors reopens with its content intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FileContainerWithFourKilobyteSectorsRoundTrips()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Path.GetRandomFileName()}.cfb");
        try
        {
            var container = CompoundFileContainerFactory.Open(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None, CompoundFileConstants.SectorSize4096);
            CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream("data"), CompoundStorageParityHelpers.Pattern(LargeStreamLength, FileSeed));
            container.Close();

            var header = await File.ReadAllBytesAsync(path);
            await Assert.That(BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(MajorVersionOffset))).IsEqualTo(MajorVersion4);
            var reopened = CompoundFileContainerFactory.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read, CompoundFileConstants.SectorSize4096);
            var actual = CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo("data"));
            await Assert.That(actual.SequenceEqual(CompoundStorageParityHelpers.Pattern(LargeStreamLength, FileSeed))).IsTrue();
            reopened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Builds the name of a stream for a size.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The name.</returns>
    private static string NameFor(int size) => $"s{size.ToString(CultureInfo.InvariantCulture)}";

    /// <summary>Encodes text as UTF-8 bytes.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Utf8(string text) => System.Text.Encoding.UTF8.GetBytes(text);
}
