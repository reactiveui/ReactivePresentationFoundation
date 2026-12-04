// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the validation order, exception types and disposal rules of the compound storage parity surface.</summary>
public sealed class CompoundStorageParityErrorTests
{
    /// <summary>The name of the compression option type in the WindowsBase assembly.</summary>
    private const string CompressionOptionName = "System.IO.Packaging.CompressionOption";

    /// <summary>The name of the encryption option type in the WindowsBase assembly.</summary>
    private const string EncryptionOptionName = "System.IO.Packaging.EncryptionOption";

    /// <summary>A name longer than the 31-character directory name limit of a compound file element.</summary>
    private const int OverlongNameLength = 32;

    /// <summary>The length of a corrupt container image.</summary>
    private const int CorruptImageLength = 1024;

    /// <summary>A single byte, used as a buffer length.</summary>
    private const int OneByte = 1;

    /// <summary>Two bytes, used as an over-long read count.</summary>
    private const int TwoBytes = 2;

    /// <summary>A negative position or length.</summary>
    private const int NegativeOne = -1;

    /// <summary>The sector size of a container file that uses 512-byte sectors.</summary>
    private const int SectorSize512 = CompoundFileConstants.SectorSize512;

    /// <summary>The length of the streams that the replacement test writes.</summary>
    private const int ReplacedLength = 16;

    /// <summary>The seed of the content that the replacement test writes first.</summary>
    private const int OldSeed = 1;

    /// <summary>The seed of the content that replaces it.</summary>
    private const int NewSeed = 2;

    /// <summary>The offset of the single byte that the sparse write test writes past the end of its stream.</summary>
    private const int SparseOffset = 1024 * 1024;

    /// <summary>The value of the byte that the sparse write test writes.</summary>
    private const byte SparseValue = 0xAB;

    /// <summary>The number of buffer chunks that a single byte written past a large gap holds, which is the chunk that the byte falls in.</summary>
    private const int ExpectedSparseChunkCount = 1;

    /// <summary>The name used for the stream that the access test writes.</summary>
    private const string RulesName = "rules";

    /// <summary>The name used for the packed stream of the option test.</summary>
    private const string PackedName = "packed";

    /// <summary>The name used for the secret stream of the option test.</summary>
    private const string SecretName = "secret";

    /// <summary>The name used for the reserved encrypted package stream.</summary>
    private const string ReservedName = "encryptedpackage";

    /// <summary>The name of the stream that the read-only test creates.</summary>
    private const string ExistingName = "existing";

    /// <summary>The name of the stream that the replacement test replaces.</summary>
    private const string ReplacedName = "replaced";

    /// <summary>The name of the stream that the sparse write test writes.</summary>
    private const string SparseName = "sparse";

    /// <summary>The name of the stream that the limit test writes.</summary>
    private const string LimitedName = "limited";

    /// <summary>A name that the compound file cannot hold.</summary>
    private static readonly string OverlongName = new('n', OverlongNameLength);

    /// <summary>Null and empty names are rejected with the same exception types as WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullAndEmptyNamesAreRejectedWithWpfExceptionTypes()
    {
        await using var stream = new MemoryStream();
        var root = CompoundStorageParityHelpers.CreateContainer(stream).Root;
        await Assert.That(() => root.CreateStream(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => root.CreateStream(string.Empty)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => root.GetStreamInfo(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => root.StreamExists(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => root.CreateSubStorage(null!)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>Missing elements and duplicate creations raise IOException, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingAndDuplicateElementsRaiseIOException()
    {
        await using var stream = new MemoryStream();
        var root = CompoundStorageParityHelpers.CreateContainer(stream).Root;
        await Assert.That(() => root.GetStreamInfo("missing")).ThrowsExactly<IOException>();
        await Assert.That(() => root.GetSubStorageInfo("missing-storage")).ThrowsExactly<IOException>();
        _ = root.CreateStream("once");
        _ = root.CreateSubStorage("store");
        await Assert.That(() => root.CreateStream("once")).ThrowsExactly<IOException>();
        await Assert.That(() => root.CreateSubStorage("store")).ThrowsExactly<IOException>();
    }

    /// <summary>A name already used by an element of the other kind raises InvalidOperationException.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NameUsedByTheOtherKindRaisesInvalidOperationException()
    {
        await using var stream = new MemoryStream();
        var root = CompoundStorageParityHelpers.CreateContainer(stream).Root;
        _ = root.CreateSubStorage("shared");
        await Assert.That(() => root.CreateStream("shared")).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Deleting an element that does not exist does nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletingMissingElementsIsSilent()
    {
        await using var stream = new MemoryStream();
        var root = CompoundStorageParityHelpers.CreateContainer(stream).Root;
        root.DeleteStream("none-stream");
        root.DeleteSubStorage("none-storage");
        await Assert.That(root.StreamExists("none-stream")).IsFalse();
    }

    /// <summary>Rights management is reported as not supported rather than silently ignored, and compression is accepted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightsManagementIsReportedAsNotSupportedAndCompressionIsAccepted()
    {
        await using var stream = new MemoryStream();
        var root = CompoundStorageParityHelpers.CreateContainer(stream).Root;
        await Assert.That(() => InvokeCreateStream(root, PackedName, "Normal", "None")).ThrowsNothing();
        await Assert.That(() => InvokeCreateStream(root, SecretName, "NotCompressed", "RightsManagement")).ThrowsExactly<NotSupportedException>();
        await Assert.That(root.StreamExists(PackedName)).IsTrue();
        await Assert.That(root.StreamExists(SecretName)).IsFalse();
    }

    /// <summary>The stream name reserved for encrypted packages is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReservedEncryptedPackageNameIsRejected()
    {
        await using var stream = new MemoryStream();
        var root = CompoundStorageParityHelpers.CreateContainer(stream).Root;
        await Assert.That(() => root.CreateStream(ReservedName)).ThrowsExactly<ArgumentException>();
    }

    /// <summary>After a container is closed, its storages and streams report disposal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposedContainerRejectsHandleUse()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        var info = root.CreateStream("live");
        container.Close();
        await Assert.That(() => root.StreamExists("live")).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(info.Name).IsEqualTo(string.Empty);
        await Assert.That(() => info.GetStream()).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Stream access, mode and argument rules match the WPF stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StreamAccessAndArgumentRulesAreEnforced()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var info = container.Root.CreateStream(RulesName);
        CompoundStorageParityHelpers.WriteStream(info, CompoundStorageParityHelpers.Pattern(OneByte, 0));
        await using (var reader = info.GetStream(FileMode.Open, FileAccess.Read))
        {
            await Assert.That(reader.CanWrite).IsFalse();
            await Assert.That(() => reader.Write(new byte[OneByte], 0, OneByte)).ThrowsExactly<NotSupportedException>();
            await Assert.That(() => reader.SetLength(0)).ThrowsExactly<NotSupportedException>();
        }

        await using (var writer = info.GetStream(FileMode.OpenOrCreate, FileAccess.Write))
        {
            await Assert.That(writer.CanRead).IsFalse();
            await Assert.That(() => writer.Read(new byte[OneByte], 0, OneByte)).ThrowsExactly<NotSupportedException>();
        }

        await Assert.That(() => info.GetStream(FileMode.Append)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => info.GetStream(FileMode.CreateNew)).ThrowsExactly<ArgumentException>();
        await using var seekable = info.GetStream();
        await Assert.That(() => seekable.Seek(NegativeOne, SeekOrigin.Begin)).ThrowsExactly<ArgumentOutOfRangeException>();

        // WPF's CFStream setter has no explicit check. The BufferedStream that WPF wraps around the stream rejects the value, so this keeps ArgumentOutOfRangeException.
        await Assert.That(() => seekable.Position = NegativeOne).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => seekable.SetLength(NegativeOne)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => seekable.Read(null!, 0, 0)).ThrowsExactly<ArgumentNullException>();

        // The buffer check of the WPF BufferedStream runs first, and it reports a count past the end of the buffer as ArgumentOutOfRangeException.
        await Assert.That(() => seekable.Read(new byte[OneByte], 0, TwoBytes)).ThrowsExactly<ArgumentOutOfRangeException>();
        container.Close();
    }

    /// <summary>A seek whose target overflows a long, or lies past the largest stream, is rejected with ArgumentOutOfRangeException and leaves the position unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SeekOverflowIsRejectedAsArgumentOutOfRange()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var handle = container.Root.CreateStream(LimitedName);
        await using var content = handle.GetStream(FileMode.Open, FileAccess.ReadWrite);
        content.Position = OneByte;
        await Assert.That(() => content.Seek(long.MaxValue, SeekOrigin.Current)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => content.Seek(long.MaxValue, SeekOrigin.End)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => content.Seek(long.MaxValue, SeekOrigin.Begin)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(content.Position).IsEqualTo(OneByte);
        container.Close();
    }

    /// <summary>Positions and lengths past the largest stream are rejected, and writes that would grow a stream past it fail.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositionsBeyondTheStreamLimitAreRejected()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var handle = container.Root.CreateStream(LimitedName);
        await using var content = handle.GetStream(FileMode.Open, FileAccess.ReadWrite);
        await Assert.That(() => content.Position = CompoundFileConstants.MaxStreamLength + 1).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => content.SetLength(CompoundFileConstants.MaxStreamLength + 1)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => content.Seek(CompoundFileConstants.MaxStreamLength + 1, SeekOrigin.Begin)).ThrowsExactly<ArgumentOutOfRangeException>();

        // The last position is still valid, but a chunk written there would grow the stream past the limit, so the write fails and the length is kept.
        content.Position = CompoundFileConstants.MaxStreamLength - 1;
        var chunk = new byte[CompoundFileConstants.BufferChunkSize];
        await Assert.That(() => content.Write(chunk, 0, chunk.Length)).ThrowsExactly<IOException>();
        await Assert.That(content.Length).IsEqualTo(0);
        container.Close();
    }

    /// <summary>A write far past the end holds only the chunk that it reaches, and the skipped bytes read as zeros.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriteAfterALargePositionHoldsOnlyTheChunkItReaches()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var handle = container.Root.CreateStream(SparseName);
        await using var content = handle.GetStream(FileMode.Open, FileAccess.ReadWrite);
        content.Position = SparseOffset;
        content.WriteByte(SparseValue);
        await content.FlushAsync();
        await Assert.That(content.Length).IsEqualTo(SparseOffset + OneByte);

        // The write reaches one chunk of the modified buffer, and the gap before it holds no chunk.
        var node = container.RootNode.Children![SparseName];
        await Assert.That(node.Content!.BufferChunkCount).IsEqualTo(ExpectedSparseChunkCount);

        var expected = new byte[SparseOffset + OneByte];
        expected[SparseOffset] = SparseValue;
        await Assert.That(CompoundStorageParityHelpers.ReadStream(handle)).IsEquivalentTo(expected, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        container.Close();
    }

    /// <summary>A stream handle whose element was deleted reports disposal and refuses to open a stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletedStreamHandleReportsDisposal()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var handle = container.Root.CreateStream("placeholder");
        container.Root.DeleteStream("placeholder");
        await Assert.That(handle.Name).IsEqualTo(string.Empty);
        await Assert.That(() => handle.GetStream(FileMode.Open)).ThrowsExactly<ObjectDisposedException>();
        container.Close();
    }

    /// <summary>
    /// Creating a stream over an existing element replaces its content, so stream objects that read the old content are invalidated
    /// and fail with ObjectDisposedException, rather than reading empty or dropping their writes.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EarlierStreamObjectsAreInvalidatedByCreate()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var info = container.Root.CreateStream(ReplacedName);
        CompoundStorageParityHelpers.WriteStream(info, CompoundStorageParityHelpers.Pattern(ReplacedLength, OldSeed));
        await using var earlier = info.GetStream(FileMode.Open, FileAccess.Read);
        await using var latest = info.GetStream(FileMode.Open, FileAccess.Read);
        var replacement = CompoundStorageParityHelpers.Pattern(ReplacedLength, NewSeed);
        await using (var created = info.GetStream(FileMode.Create, FileAccess.ReadWrite))
        {
            await created.WriteAsync(replacement.AsMemory());
        }

        await Assert.That(() => earlier.Read(new byte[OneByte], 0, OneByte)).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => latest.Read(new byte[OneByte], 0, OneByte)).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(CompoundStorageParityHelpers.ReadStream(info)).IsEquivalentTo(replacement, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        container.Close();
    }

    /// <summary>
    /// CanRead, CanWrite and CanSeek follow the access the stream was opened with, and the state of its handle. A deleted handle and a closed
    /// container report no capability. A stream whose element content was replaced keeps the access it had, as WPF does, and fails when used.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapabilityPropertiesFollowTheHandleState()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var handle = container.Root.CreateStream(ReplacedName);
        CompoundStorageParityHelpers.WriteStream(handle, CompoundStorageParityHelpers.Pattern(ReplacedLength, OldSeed));
        var reader = handle.GetStream(FileMode.Open, FileAccess.Read);
        await Assert.That(reader.CanRead).IsTrue();
        await Assert.That(reader.CanWrite).IsFalse();
        await Assert.That(reader.CanSeek).IsTrue();

        var doomed = container.Root.CreateStream(PackedName);
        var doomedStream = doomed.GetStream(FileMode.Open, FileAccess.ReadWrite);
        await Assert.That(doomedStream.CanRead).IsTrue();
        await Assert.That(doomedStream.CanWrite).IsTrue();
        await Assert.That(doomedStream.CanSeek).IsTrue();
        container.Root.DeleteStream(PackedName);
        await Assert.That(doomedStream.CanRead).IsFalse();
        await Assert.That(doomedStream.CanWrite).IsFalse();
        await Assert.That(doomedStream.CanSeek).IsFalse();

        // A later open takes over the exposed stream of the handle, so the reader is left open. Replacing the content then leaves the
        // access of the reader alone, and its reads fail.
        _ = handle.GetStream(FileMode.Open, FileAccess.Read);
        await using (var created = handle.GetStream(FileMode.Create, FileAccess.ReadWrite))
        {
            created.WriteByte(OldSeed);
        }

        await Assert.That(reader.CanRead).IsTrue();
        await Assert.That(reader.CanWrite).IsFalse();
        await Assert.That(reader.CanSeek).IsTrue();
        await Assert.That(() => reader.Read(new byte[OneByte], 0, OneByte)).ThrowsExactly<ObjectDisposedException>();

        var open = handle.GetStream(FileMode.Open, FileAccess.Read);
        container.Close();
        await Assert.That(open.CanRead).IsFalse();
        await Assert.That(open.CanSeek).IsFalse();
    }

    /// <summary>A container opened read-only refuses creation and deletion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyContainerRefusesChanges()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Path.GetRandomFileName()}.cfb");
        var writer = CompoundFileContainerFactory.Open(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None, SectorSize512);
        try
        {
            _ = writer.Root.CreateStream(ExistingName);
        }
        finally
        {
            writer.Close();
        }

        var reader = CompoundFileContainerFactory.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read, SectorSize512);
        try
        {
            await Assert.That(() => reader.Root.CreateStream("added")).ThrowsExactly<IOException>();
            await Assert.That(() => reader.Root.DeleteStream(ExistingName)).ThrowsExactly<UnauthorizedAccessException>();
        }
        finally
        {
            reader.Close();
            File.Delete(path);
        }
    }

    /// <summary>A stream that is not a compound file is rejected as an IOException.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CorruptImageIsRejectedAsIOException()
    {
        await using var stream = new MemoryStream(new byte[CorruptImageLength]);
        await Assert.That(() => CompoundFileContainerFactory.CreateOnStream(stream)).ThrowsExactly<IOException>();
    }

    /// <summary>A name longer than a compound file element can hold is rejected as an IOException.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverlongNameIsRejectedAsIOException()
    {
        await using var stream = new MemoryStream();
        var root = CompoundStorageParityHelpers.CreateContainer(stream).Root;
        await Assert.That(() => root.CreateStream(OverlongName)).ThrowsExactly<IOException>();
        await Assert.That(root.StreamExists(OverlongName)).IsFalse();
    }

    /// <summary>Calls CreateStream with the compression and encryption options named as strings, through the WindowsBase enum types.</summary>
    /// <param name="root">The storage to create the stream in.</param>
    /// <param name="name">The stream name.</param>
    /// <param name="compression">The name of the compression option.</param>
    /// <param name="encryption">The name of the encryption option.</param>
    /// <returns>The created stream handle.</returns>
    private static object InvokeCreateStream(StorageInfo root, string name, string compression, string encryption)
    {
        var assembly = typeof(StorageInfo).Assembly;
        var compressionType = assembly.GetType(CompressionOptionName)!;
        var encryptionType = assembly.GetType(EncryptionOptionName)!;
        var method = typeof(StorageInfo).GetMethod(nameof(StorageInfo.CreateStream), [typeof(string), compressionType, encryptionType])!;
        var arguments = new object[] { name, Enum.Parse(compressionType, compression), Enum.Parse(encryptionType, encryption) };
        try
        {
            return method.Invoke(root, arguments)!;
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }
}
