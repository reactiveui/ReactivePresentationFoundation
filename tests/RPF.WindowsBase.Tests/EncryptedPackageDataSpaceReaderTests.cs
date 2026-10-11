// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO.Packaging;
using System.Runtime.InteropServices;
using System.Text;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the data-space initialization performed before looking up an envelope marker.</summary>
public sealed class EncryptedPackageDataSpaceReaderTests
{
    /// <summary>The transform-definition storage name.</summary>
    private const string TransformsName = "TransformInfo";

    /// <summary>The transform primary-stream name.</summary>
    private const string PrimaryName = "\u0006Primary";

    /// <summary>The mapping stream name.</summary>
    private const string MapName = "DataSpaceMap";

    /// <summary>An unreferenced metadata definition name.</summary>
    private const string UnusedName = "unused";

    /// <summary>The two-integer map header size.</summary>
    private const int HeaderSize = 2 * sizeof(int);

    /// <summary>The empty-reference map entry size.</summary>
    private const int EmptyEntrySize = 3 * sizeof(int);

    /// <summary>Checks that a version stream is ignored when no map exists.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VersionWithoutMapIsIgnored()
    {
        var storage = new MetadataStorage();
        storage.Streams.Add(nameof(Version), []);
        EncryptedPackageDataSpaceReader.Validate(storage);
        await Assert.That(storage.Opened).IsEmpty();
    }

    /// <summary>Checks that an existing empty map throws the BinaryReader end-of-stream exception.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyMapThrowsEndOfStream()
    {
        var storage = new MetadataStorage();
        storage.Streams.Add(MapName, []);
        await Assert.That(() => EncryptedPackageDataSpaceReader.Validate(storage)).Throws<EndOfStreamException>();
    }

    /// <summary>Checks that every definition is initialized even without a map.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnmappedDefinitionIsRead()
    {
        var storage = new MetadataStorage();
        var definitions = new MetadataStorage();
        definitions.Streams.Add(UnusedName, []);
        storage.Storages.Add("DataSpaceInfo", definitions);
        await Assert.That(() => EncryptedPackageDataSpaceReader.Validate(storage)).Throws<EndOfStreamException>();
    }

    /// <summary>Checks full mapping consumption, dangling references, and accepted trailing bytes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DanglingMappingAndTrailingBytesAreAccepted()
    {
        var storage = new MetadataStorage();
        await using var bytes = new MemoryStream();
        await using (var writer = new BinaryWriter(bytes, Encoding.Unicode, leaveOpen: true))
        {
            writer.Write(HeaderSize);
            writer.Write(1);
            writer.Write(EmptyEntrySize);
            writer.Write(0);
            writer.Write(0);
            writer.Write(byte.MaxValue);
        }

        storage.Streams.Add(MapName, bytes.ToArray());
        EncryptedPackageDataSpaceReader.Validate(storage);
        await Assert.That(storage.Opened.Count).IsEqualTo(1);
    }

    /// <summary>Checks the WPF corruption exception for invalid map header fields.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ZeroMapHeaderThrowsFileFormat()
    {
        var storage = new MetadataStorage();
        storage.Streams.Add(MapName, new byte[HeaderSize]);
        await Assert.That(() => EncryptedPackageDataSpaceReader.Validate(storage)).Throws<FileFormatException>();
    }

    /// <summary>Checks that version metadata is read before an existing map.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VersionWithMapIsRead()
    {
        var storage = new MetadataStorage();
        storage.Streams.Add(nameof(Version), []);
        storage.Streams.Add(MapName, new byte[HeaderSize]);
        await Assert.That(() => EncryptedPackageDataSpaceReader.Validate(storage)).Throws<EndOfStreamException>();
    }

    /// <summary>Checks that unreferenced transform definitions are initialized.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnmappedTransformIsRead()
    {
        var storage = new MetadataStorage();
        var transforms = new MetadataStorage();
        var transform = new MetadataStorage();
        transform.Streams.Add(PrimaryName, []);
        transforms.Storages.Add(UnusedName, transform);
        storage.Storages.Add(TransformsName, transforms);
        await Assert.That(() => EncryptedPackageDataSpaceReader.Validate(storage)).Throws<EndOfStreamException>();
    }

    /// <summary>Checks the missing primary-stream failure from WPF IStorage.OpenStream.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingTransformPrimaryThrowsIOException()
    {
        var storage = new MetadataStorage();
        var transforms = new MetadataStorage();
        transforms.Storages.Add(UnusedName, new());
        storage.Storages.Add(TransformsName, transforms);
        const int storageFileNotFound = unchecked((int)0x80030002);
        var exception = await Assert.That(() => EncryptedPackageDataSpaceReader.Validate(storage)).ThrowsExactly<IOException>();
        await Assert.That(exception!.Message).IsEqualTo("Cannot open data stream.");
        await Assert.That(exception.InnerException).IsTypeOf<COMException>();
        await Assert.That(exception.InnerException!.Message).IsEqualTo("Failed call to 'IStorage.OpenStream'.");
        await Assert.That(exception.InnerException.HResult).IsEqualTo(storageFileNotFound);
    }

    /// <summary>A forged transform length cannot force an allocation sized from that length.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HugeTransformInstanceLengthWithShortContentThrowsWithoutLargeAllocation()
    {
        const long maximumAllocation = 1024 * 1024;
        var primary = new byte[EmptyEntrySize];
        BinaryPrimitives.WriteInt32LittleEndian(primary, EmptyEntrySize);
        var storage = new MetadataStorage();
        var transforms = new MetadataStorage();
        var transform = new MetadataStorage { AdvertisedLength = int.MaxValue };
        transform.Streams.Add(PrimaryName, primary);
        transforms.Storages.Add(UnusedName, transform);
        storage.Storages.Add(TransformsName, transforms);
        long allocated = 0;
        await Assert.That(() =>
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            try
            {
                EncryptedPackageDataSpaceReader.Validate(storage);
            }
            finally
            {
                allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            }
        }).ThrowsExactly<EndOfStreamException>();
        await Assert.That(allocated).IsLessThan(maximumAllocation);
    }

    /// <summary>A forged string prefix and stream length cannot force an allocation sized from that prefix.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HugeStringLengthWithShortContentThrowsWithoutLargeAllocation()
    {
        const long maximumAllocation = 1024 * 1024;
        var storage = new MetadataStorage { AdvertisedLength = int.MaxValue };
        var version = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(version, int.MaxValue);
        storage.Streams.Add(nameof(Version), version);
        storage.Streams.Add(MapName, new byte[HeaderSize]);
        long allocated = 0;
        await Assert.That(() =>
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            try
            {
                EncryptedPackageDataSpaceReader.Validate(storage);
            }
            finally
            {
                allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            }
        }).ThrowsExactly<FileFormatException>();
        await Assert.That(allocated).IsLessThan(maximumAllocation);
    }

    /// <summary>Supplies small isolated metadata streams without opening unrelated compound file content.</summary>
    private sealed class MetadataStorage : EncryptedPackageDataSpaceReader.IDataSpaceStorage
    {
        /// <summary>Gets the direct child streams.</summary>
        internal Dictionary<string, byte[]> Streams { get; } = [with(StringComparer.OrdinalIgnoreCase)];

        /// <summary>Gets the direct child storages.</summary>
        internal Dictionary<string, MetadataStorage> Storages { get; } = [with(StringComparer.OrdinalIgnoreCase)];

        /// <summary>Gets the names of successfully opened streams.</summary>
        internal List<string> Opened { get; } = [];

        /// <summary>Gets the forged stream length, when exercising truncated-content handling.</summary>
        internal long? AdvertisedLength { get; init; }

        /// <inheritdoc/>
        public Stream? OpenStream(string name)
        {
            if (!Streams.TryGetValue(name, out var bytes))
            {
                return null;
            }

            Opened.Add(name);
            return AdvertisedLength is { } length ? new AdvertisedLengthStream(bytes, length) : new MemoryStream(bytes, writable: false);
        }

        /// <inheritdoc/>
        public EncryptedPackageDataSpaceReader.IDataSpaceStorage? OpenStorage(string name)
            => Storages.TryGetValue(name, out var storage) ? storage : null;

        /// <inheritdoc/>
        public IEnumerable<string> GetStreamNames() => Streams.Keys;

        /// <inheritdoc/>
        public IEnumerable<string> GetStorageNames() => Storages.Keys;
    }

    /// <summary>Separates actual content bytes from the untrusted directory-declared length.</summary>
    /// <param name="bytes">The physically available content.</param>
    /// <param name="length">The directory-declared length.</param>
    private sealed class AdvertisedLengthStream(byte[] bytes, long length) : Stream
    {
        /// <summary>The physically available stream content.</summary>
        private readonly MemoryStream _inner = new(bytes, writable: false);

        /// <inheritdoc/>
        public override bool CanRead => true;

        /// <inheritdoc/>
        public override bool CanSeek => true;

        /// <inheritdoc/>
        public override bool CanWrite => false;

        /// <inheritdoc/>
        public override long Length => length;

        /// <inheritdoc/>
        public override long Position { get => _inner.Position; set => _inner.Position = value; }

        /// <inheritdoc/>
        public override void Flush() => _inner.Flush();

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);

        /// <inheritdoc/>
        public override int Read(Span<byte> buffer) => _inner.Read(buffer);

        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin origin) => _inner.Seek(offset, origin);

        /// <inheritdoc/>
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
