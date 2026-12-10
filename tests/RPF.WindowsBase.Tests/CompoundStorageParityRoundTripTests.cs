// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;
using System.IO.Packaging;
using TUnit.Assertions.Enums;

namespace RPF.WindowsBase.Tests;

/// <summary>Round-trips storages and streams through serialized compound file containers.</summary>
public sealed class CompoundStorageParityRoundTripTests
{
    /// <summary>The ordering that byte sequences are compared with, so that a misplaced byte fails the assertion.</summary>
    private const CollectionOrdering Ordered = CollectionOrdering.Matching;

    /// <summary>The sector size of the container files that the file tests create.</summary>
    private const int SectorSize512 = CompoundFileConstants.SectorSize512;

    /// <summary>The file name of the container that the file tests create.</summary>
    private const string ContainerFileName = "container.cfb";

    /// <summary>The name of the stream that the file tests keep unchanged.</summary>
    private const string KeptName = "kept";

    /// <summary>The name of the stream that the file tests add.</summary>
    private const string AddedName = "added";

    /// <summary>The length of the stream that the failed replacement test keeps, which spans several chunks.</summary>
    private const int KeptLength = 5000;

    /// <summary>The seed of the stream that the failed replacement test keeps.</summary>
    private const int KeptSeed = 5;

    /// <summary>The message of the rename that the failure tests refuse.</summary>
    private const string RefusedRenameMessage = "The rename is refused for this test.";

    /// <summary>The message of the reopen that the failure tests refuse.</summary>
    private const string RefusedReopenMessage = "The reopen is refused for this test.";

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

    /// <summary>The names of the streams used by the enumeration test, in the name order that RPF returns them.</summary>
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
            await Assert.That(actual).IsEquivalentTo(CompoundStorageParityHelpers.Pattern(size, size), Ordered);
        }

        var large = CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo(LargeName));
        await Assert.That(large).IsEquivalentTo(CompoundStorageParityHelpers.Pattern(LargeStreamLength, LargeSeed), Ordered);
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
        await Assert.That(CompoundStorageParityHelpers.ReadStream(leaf)).IsEquivalentTo(Utf8(Greeting), Ordered);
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

    /// <summary>Enumeration returns visible children in name order and hides reserved names.</summary>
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
        var original = CompoundStorageParityHelpers.Pattern(LargeStreamLength, EditSeed);
        var shrunkLength = LargeStreamLength / ShrinkDivisor;
        await Assert.That(actual.Length).IsEqualTo(shrunkLength);
        await Assert.That(actual[..Patch.Length]).IsEquivalentTo(Utf8(Patch), Ordered);

        // The bytes after the patched region keep their original values, which shows that the patch did not shift the stream.
        await Assert.That(actual[Patch.Length..]).IsEquivalentTo(original[Patch.Length..shrunkLength], Ordered);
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
            try
            {
                var actual = CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo("data"));
                await Assert.That(actual).IsEquivalentTo(CompoundStorageParityHelpers.Pattern(LargeStreamLength, FileSeed), Ordered);
            }
            finally
            {
                reopened.Close();
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A flush or close with no pending changes does not rewrite the container, and a change does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlushWithoutChangesDoesNotRewriteTheContainer()
    {
        await using var stream = new CountingStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        _ = container.Root.CreateStream(KeptName);
        container.Close();

        var unchanged = CompoundStorageParityHelpers.OpenContainer(stream);
        var writesBefore = stream.WriteCalls;
        unchanged.Flush();
        unchanged.Close();
        await Assert.That(stream.WriteCalls).IsEqualTo(writesBefore);

        var changed = CompoundStorageParityHelpers.OpenContainer(stream);
        _ = changed.Root.CreateStream(AddedName);
        changed.Close();
        await Assert.That(stream.WriteCalls).IsGreaterThan(writesBefore);
    }

    /// <summary>A committed container file is replaced without leaving a temporary file beside it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommitLeavesOnlyTheContainerFileBehind()
    {
        var directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, ContainerFileName);
        try
        {
            var container = CompoundFileContainerFactory.Open(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None, SectorSize512);
            _ = container.Root.CreateStream(KeptName);
            container.Flush();
            _ = container.Root.CreateStream(AddedName);
            container.Close();

            await AssertOnlyContainerFile(directory);
            var reopened = CompoundFileContainerFactory.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read, SectorSize512);
            try
            {
                await Assert.That(reopened.Root.StreamExists(KeptName)).IsTrue();
                await Assert.That(reopened.Root.StreamExists(AddedName)).IsTrue();
            }
            finally
            {
                reopened.Close();
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// When the rename that replaces the container file fails, the file keeps its committed bytes and the open container keeps its pending
    /// changes for a later flush. The failure is injected through the rename seam, so it happens the same way on every platform and under any
    /// account, including root, where a read-only directory does not block a write.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedCommitKeepsTheCommittedFileAndThePendingChanges()
    {
        var directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, ContainerFileName);
        var container = CompoundFileContainerFactory.Open(path, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite, SectorSize512);
        try
        {
            CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream(KeptName), CompoundStorageParityHelpers.Pattern(KeptLength, KeptSeed));
            container.Flush();
            var committed = await ReadSharedAsync(path);
            _ = container.Root.CreateStream(AddedName);
            container.ContainerFileReplacer = static (source, destination) => throw new UnauthorizedAccessException(RefusedRenameMessage);

            var caught = FlushCapturingFailure(container);

            await Assert.That(caught?.GetType()).IsEqualTo(typeof(UnauthorizedAccessException));
            await Assert.That(await ReadSharedAsync(path)).IsEquivalentTo(committed, Ordered);
            await AssertOnlyContainerFile(directory);
            await Assert.That(container.Root.StreamExists(AddedName)).IsTrue();

            // The rename is allowed again, so the kept changes are written by the next flush.
            container.ContainerFileReplacer = static (source, destination) => File.Move(source, destination, overwrite: true);
            container.Close();
            var reopened = CompoundFileContainerFactory.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read, SectorSize512);
            try
            {
                await Assert.That(reopened.Root.StreamExists(AddedName)).IsTrue();
                await Assert.That(CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo(KeptName))).IsEquivalentTo(CompoundStorageParityHelpers.Pattern(KeptLength, KeptSeed), Ordered);
            }
            finally
            {
                reopened.Close();
            }
        }
        finally
        {
            container.Close();
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// When the rename fails and the committed file cannot be reopened either, the container reads the committed file through a stream that
    /// opens it on first use. The flush reports the rename failure, and the pending changes are written by the next flush.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedRenameWithFailedReopenKeepsTheContainerReadable()
    {
        var directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, ContainerFileName);
        var container = CompoundFileContainerFactory.Open(path, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite, SectorSize512);
        try
        {
            CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream(KeptName), CompoundStorageParityHelpers.Pattern(KeptLength, KeptSeed));
            container.Flush();
            _ = container.Root.CreateStream(AddedName);

            var opens = 0;
            container.ContainerFileReplacer = static (source, destination) => throw new UnauthorizedAccessException(RefusedRenameMessage);
            container.KeepsImageHandle = false;
            container.ContainerFileOpener = (containerPath, share) =>
            {
                // Only the reopen after the failed rename is refused, so the deferred stream can open the file on the next access.
                opens++;
                if (opens == 1)
                {
                    throw new IOException(RefusedReopenMessage);
                }

                return new FileStream(containerPath, FileMode.Open, FileAccess.ReadWrite, share);
            };

            await Assert.That(() => container.Flush()).ThrowsExactly<UnauthorizedAccessException>();

            // The committed file is still readable through the deferred stream, and the pending element is still pending.
            await Assert.That(container.Root.StreamExists(AddedName)).IsTrue();
            await Assert.That(CompoundStorageParityHelpers.ReadStream(container.Root.GetStreamInfo(KeptName))).IsEquivalentTo(CompoundStorageParityHelpers.Pattern(KeptLength, KeptSeed), Ordered);
            await AssertOnlyContainerFile(directory);

            container.ContainerFileReplacer = static (source, destination) => File.Move(source, destination, overwrite: true);
            container.Flush();
            container.Close();

            var reopened = CompoundFileContainerFactory.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read, SectorSize512);
            try
            {
                await Assert.That(reopened.Root.StreamExists(AddedName)).IsTrue();
                await Assert.That(CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo(KeptName))).IsEquivalentTo(CompoundStorageParityHelpers.Pattern(KeptLength, KeptSeed), Ordered);
            }
            finally
            {
                reopened.Close();
            }
        }
        finally
        {
            container.Close();
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// When the rename has replaced the file and the reopen fails during a close, the close reports the reopen failure, releases the container,
    /// and leaves the saved file in place with every change in it.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloseAfterSavedRenameWithFailedReopenKeepsTheSavedFile()
    {
        var directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, ContainerFileName);
        var container = CompoundFileContainerFactory.Open(path, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite, SectorSize512);
        try
        {
            CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream(KeptName), CompoundStorageParityHelpers.Pattern(KeptLength, KeptSeed));
            _ = container.Root.CreateStream(AddedName);
            container.KeepsImageHandle = false;
            container.ContainerFileOpener = static (containerPath, share) => throw new IOException(RefusedReopenMessage);

            var exception = await Assert.That(() => container.Close()).ThrowsExactly<IOException>();
            await Assert.That(exception?.Message).IsEqualTo(CompoundFileMessages.ContainerReopenFailed);
            await Assert.That(container.RootDisposed).IsTrue();
            await AssertOnlyContainerFile(directory);

            var reopened = CompoundFileContainerFactory.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read, SectorSize512);
            try
            {
                await Assert.That(reopened.Root.StreamExists(AddedName)).IsTrue();
                await Assert.That(CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo(KeptName))).IsEquivalentTo(CompoundStorageParityHelpers.Pattern(KeptLength, KeptSeed), Ordered);
            }
            finally
            {
                reopened.Close();
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Writes made through a buffered element stream reach the container on close but not on flush, which matches WPF. WPF's container flush
    /// commits only the element tree, and its close closes the open streams, which writes their buffers.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BufferedElementWritesReachTheContainerOnCloseNotOnFlush()
    {
        var payload = "buffered bytes"u8.ToArray();
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var handle = container.Root.CreateStream(KeptName);
        var buffered = handle.GetStream(FileMode.Create, FileAccess.ReadWrite);
        await buffered.WriteAsync(payload);

        container.Flush();
        var afterFlush = CompoundStorageParityHelpers.OpenContainer(new(stream.ToArray()));
        try
        {
            await Assert.That(afterFlush.Root.GetStreamInfo(KeptName).GetStream(FileMode.Open, FileAccess.Read).Length).IsEqualTo(0);
        }
        finally
        {
            afterFlush.Close();
        }

        // The stream object is still usable, and its pending bytes are written by the close.
        await buffered.WriteAsync(payload);
        container.Close();
        var afterClose = CompoundStorageParityHelpers.OpenContainer(new(stream.ToArray()));
        try
        {
            var expected = new byte[payload.Length + payload.Length];
            payload.CopyTo(expected, 0);
            payload.CopyTo(expected, payload.Length);
            await Assert.That(CompoundStorageParityHelpers.ReadStream(afterClose.Root.GetStreamInfo(KeptName))).IsEquivalentTo(expected, Ordered);
        }
        finally
        {
            afterClose.Close();
        }
    }

    /// <summary>
    /// When the committed file cannot be reopened after the rename, the container reads it through a stream that opens it on first use, the
    /// flush reports the failure, and the next flush reopens the file and commits the pending changes again.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReopenFailureAfterCommitKeepsTheContainerUsable()
    {
        var directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, ContainerFileName);
        var container = CompoundFileContainerFactory.Open(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None, SectorSize512);
        try
        {
            var opens = 0;
            container.KeepsImageHandle = false;
            container.ContainerFileOpener = (containerPath, share) =>
            {
                // Only the first open is refused, so the deferred stream can open the committed file later.
                opens++;
                if (opens == 1)
                {
                    throw new IOException("The reopen is refused for this test.");
                }

                return new FileStream(containerPath, FileMode.Open, FileAccess.ReadWrite, share);
            };

            CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream(KeptName), CompoundStorageParityHelpers.Pattern(KeptLength, KeptSeed));
            _ = container.Root.CreateStream(AddedName);
            await Assert.That(() => container.Flush()).ThrowsExactly<IOException>();

            // The image was renamed into place, and the container reads it through the deferred stream.
            await Assert.That(container.Root.StreamExists(AddedName)).IsTrue();
            await Assert.That(CompoundStorageParityHelpers.ReadStream(container.Root.GetStreamInfo(KeptName))).IsEquivalentTo(CompoundStorageParityHelpers.Pattern(KeptLength, KeptSeed), Ordered);

            // The pending state was kept, so the next flush commits again and reopens the file.
            container.Flush();
            container.Close();

            var reopened = CompoundFileContainerFactory.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read, SectorSize512);
            try
            {
                await Assert.That(reopened.Root.StreamExists(AddedName)).IsTrue();
                await Assert.That(CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo(KeptName))).IsEquivalentTo(CompoundStorageParityHelpers.Pattern(KeptLength, KeptSeed), Ordered);
            }
            finally
            {
                reopened.Close();
            }
        }
        finally
        {
            container.Close();
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// A reopen that fails with an exception other than an IO error after a successful rename is reported in the same way, and the container
    /// still reads the committed file through the deferred stream.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReopenFailureOfAnyKindAfterCommitKeepsTheContainerReadable()
    {
        var directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, ContainerFileName);
        var container = CompoundFileContainerFactory.Open(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None, SectorSize512);
        try
        {
            var opens = 0;
            container.KeepsImageHandle = false;
            container.ContainerFileOpener = (containerPath, share) =>
            {
                opens++;
                if (opens == 1)
                {
                    throw new NotSupportedException(RefusedReopenMessage);
                }

                return new FileStream(containerPath, FileMode.Open, FileAccess.ReadWrite, share);
            };

            CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream(KeptName), CompoundStorageParityHelpers.Pattern(KeptLength, KeptSeed));
            var exception = await Assert.That(() => container.Flush()).ThrowsExactly<IOException>();
            await Assert.That(exception?.InnerException).IsTypeOf<NotSupportedException>();
            await Assert.That(CompoundStorageParityHelpers.ReadStream(container.Root.GetStreamInfo(KeptName))).IsEquivalentTo(CompoundStorageParityHelpers.Pattern(KeptLength, KeptSeed), Ordered);
            container.Close();

            var reopened = CompoundFileContainerFactory.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read, SectorSize512);
            try
            {
                await Assert.That(CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo(KeptName))).IsEquivalentTo(CompoundStorageParityHelpers.Pattern(KeptLength, KeptSeed), Ordered);
            }
            finally
            {
                reopened.Close();
            }
        }
        finally
        {
            container.Close();
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Flushes a container and returns the exception that the flush raised, or <see langword="null"/> when it succeeded.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The exception, or <see langword="null"/>.</returns>
    private static Exception? FlushCapturingFailure(CompoundFileContainer container)
    {
        try
        {
            container.Flush();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Reads a container file that an open container also holds, sharing writes as the container does.</summary>
    /// <param name="path">The file to read.</param>
    /// <returns>The file bytes.</returns>
    private static async Task<byte[]> ReadSharedAsync(string path)
    {
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        await using var copy = new MemoryStream();
        await file.CopyToAsync(copy);
        return copy.ToArray();
    }

    /// <summary>Asserts that a directory holds exactly the container file, which means no temporary file was left beside it.</summary>
    /// <param name="directory">The directory to check.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertOnlyContainerFile(string directory)
    {
        var files = Directory.GetFiles(directory);
        await Assert.That(files.Length).IsEqualTo(1);
        await Assert.That(Path.GetFileName(files[0])).IsEqualTo(ContainerFileName);
    }

    /// <summary>Builds the name of a stream for a size.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The name.</returns>
    private static string NameFor(int size) => $"s{size.ToString(CultureInfo.InvariantCulture)}";

    /// <summary>Encodes text as UTF-8 bytes.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Utf8(string text) => System.Text.Encoding.UTF8.GetBytes(text);

    /// <summary>A memory stream that counts the write calls that reach it, which shows whether a commit rewrote the container.</summary>
    private sealed class CountingStream : MemoryStream
    {
        /// <summary>Gets the number of write calls.</summary>
        internal int WriteCalls { get; private set; }

        /// <inheritdoc />
        public override void Write(byte[] buffer, int offset, int count)
        {
            WriteCalls++;
            base.Write(buffer, offset, count);
        }

        /// <inheritdoc />
        public override void Write(ReadOnlySpan<byte> buffer)
        {
            WriteCalls++;
            base.Write(buffer);
        }
    }
}
