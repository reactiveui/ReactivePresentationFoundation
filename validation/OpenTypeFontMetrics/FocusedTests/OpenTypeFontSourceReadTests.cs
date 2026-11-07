// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Media;
using MS.Internal;

namespace RPF.Presentation.Tests;

/// <summary>Checks reopening font sources and ownership of returned streams.</summary>
public sealed class OpenTypeFontSourceReadTests
{
    /// <summary>The package part URI of a plain font.</summary>
    private const string PlainPart = "/Fonts/face.ttf";

    /// <summary>The package content type for plain fonts.</summary>
    private const string PlainContentType = "application/vnd.ms-opentype";

    /// <summary>The package part URI that supplies the obfuscated font's GUID key.</summary>
    private const string ObfuscatedPart = "/Fonts/00112233-4455-6677-8899-aabbccddeeff.odttf";

    /// <summary>The XPS content type for obfuscated fonts.</summary>
    private const string ObfuscatedContentType = "application/vnd.ms-package.obfuscated-opentype";

    /// <summary>Three encoded bytes whose decoded values begin at zero.</summary>
    private const string EncodedPrefix = "FFEFDF";

    /// <summary>Reopening a file observes a replacement made after the previous stream was closed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenReadFileReplacedReturnsCurrentBytes()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"RPF font reopen {Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "font.ttf");
        var replacement = Path.Combine(directory, "replacement.ttf");
        try
        {
            var initial = Convert.FromHexString("010203");
            var updated = Convert.FromHexString("040506");
            await File.WriteAllBytesAsync(path, initial);
            var source = new OpenTypeFontSource(new Uri(path), 1);
            await using (var first = source.OpenRead())
            {
                await Assert.That(first.ReadByte()).IsEqualTo(initial[0]);
            }

            await File.WriteAllBytesAsync(replacement, updated);
            File.Move(replacement, path, overwrite: true);
            await using var second = source.OpenRead();
            await Assert.That(second.Position).IsEqualTo(0L);
            await Assert.That(second.ReadByte()).IsEqualTo(updated[0]);
        }
        finally
        {
            File.Delete(path);
            File.Delete(replacement);
            Directory.Delete(directory);
        }
    }

    /// <summary>File streams have independent positions and disposing one leaves another usable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenReadFileStreamsHaveIndependentPositionsAndLifetimes()
    {
        var path = Path.Combine(Path.GetTempPath(), $"rpf-font-{Guid.NewGuid():N}.ttf");
        try
        {
            var bytes = Convert.FromHexString("0A141E");
            await File.WriteAllBytesAsync(path, bytes);
            var source = new OpenTypeFontSource(new Uri(path), 1);
            await using var first = source.OpenRead();
            await using var second = source.OpenRead();
            await Assert.That(first.ReadByte()).IsEqualTo(bytes[0]);
            await Assert.That(first.ReadByte()).IsEqualTo(bytes[1]);
            await Assert.That(second.Position).IsEqualTo(0L);
            await first.DisposeAsync();
            await Assert.That(second.ReadByte()).IsEqualTo(bytes[0]);
            await Assert.That(second.CanWrite).IsFalse();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Disposing a package part stream leaves the registered package usable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenReadPackagePartDisposesOnlyReturnedStream()
    {
        var packageUri = new Uri($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");
        var partUri = new Uri(PlainPart, UriKind.Relative);
        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        var part = package.CreatePart(partUri, PlainContentType);
        var bytes = Convert.FromHexString("0B1621");
        await using (var writer = part.GetStream(FileMode.Create, FileAccess.Write))
        {
            await writer.WriteAsync(bytes);
        }

        PackageStore.AddPackage(packageUri, package);
        try
        {
            var source = new OpenTypeFontSource(PackUriHelper.Create(packageUri, partUri), 1);
            await using (var first = source.OpenRead())
            {
                await Assert.That(first.ReadByte()).IsEqualTo(bytes[0]);
                await Assert.That(first.CanWrite).IsFalse();
            }

            await Assert.That(package.PartExists(partUri)).IsTrue();
            await Assert.That(PackageStore.GetPackage(packageUri)).IsSameReferenceAs(package);
            await using var second = source.OpenRead();
            await Assert.That(second.Position).IsEqualTo(0L);
            await Assert.That(second.ReadByte()).IsEqualTo(bytes[0]);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>A cold read-only ZIP part opens as an independent, expandable stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenReadBuffersNonseekablePart()
    {
        var packageUri = new Uri($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");
        var partUri = new Uri(PlainPart, UriKind.Relative);
        var bytes = Convert.FromHexString("0B1621");
        await using var storage = new MemoryStream();
        using (var writer = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite))
        {
            var part = writer.CreatePart(partUri, PlainContentType, CompressionOption.Normal);
            await using var output = part.GetStream(FileMode.Create, FileAccess.Write);
            await output.WriteAsync(bytes);
        }

        storage.Position = 0;
        using var package = Package.Open(storage, FileMode.Open, FileAccess.Read);
        await using (var raw = package.GetPart(partUri).GetStream(FileMode.Open, FileAccess.Read))
        {
            await Assert.That(raw.CanSeek).IsFalse();
        }

        PackageStore.AddPackage(packageUri, package);
        try
        {
            var source = new OpenTypeFontSource(PackUriHelper.Create(packageUri, partUri), bytes.Length);
            await using var first = source.OpenRead();
            await using var second = source.OpenRead();
            await Assert.That(first.CanSeek).IsTrue();
            await Assert.That(first.CanWrite).IsTrue();
            await Assert.That(first.Position).IsEqualTo(0L);
            await Assert.That(first.Seek(0, SeekOrigin.End)).IsEqualTo((long)bytes.Length);
            first.WriteByte(bytes[0]);
            await Assert.That(first.Length).IsEqualTo(bytes.Length + 1L);
            await Assert.That(second.Length).IsEqualTo((long)bytes.Length);
            await Assert.That(second.ReadByte()).IsEqualTo((int)bytes[0]);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Obfuscated package reads decode within the limit and leave the package caller-owned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenReadObfuscatedPartDecodesAndEnforcesLimit()
    {
        var packageUri = new Uri($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");
        var partUri = new Uri(ObfuscatedPart, UriKind.Relative);
        const int obfuscatedByteCount = 32;
        var decoded = Convert.FromHexString("000102030405060708090A0B0C0D0E0F101112131415161718191A1B1C1D1E1F2021222324252627");
        var encoded = (byte[])decoded.Clone();
        var key = Convert.FromHexString("FFEEDDCCBBAA99887766554433221100");
        for (var index = 0; index < obfuscatedByteCount; index++)
        {
            encoded[index] ^= key[index % key.Length];
        }

        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        var part = package.CreatePart(partUri, ObfuscatedContentType);
        await using (var writer = part.GetStream(FileMode.Create, FileAccess.Write))
        {
            await writer.WriteAsync(encoded);
        }

        PackageStore.AddPackage(packageUri, package);
        try
        {
            var uri = PackUriHelper.Create(packageUri, partUri);
            var source = new OpenTypeFontSource(uri, decoded.Length);
            await using (var stream = source.OpenRead())
            {
                await Assert.That(stream.Position).IsEqualTo(0L);
                await Assert.That(stream.CanWrite).IsFalse();
                await Assert.That(stream.CanSeek).IsTrue();
                const int crossingStart = obfuscatedByteCount - 2;
                await Assert.That(stream.Seek(crossingStart, SeekOrigin.Begin)).IsEqualTo((long)crossingStart);
                var crossing = new byte[4];
                stream.ReadExactly(crossing);
                await Assert.That(Convert.ToHexString(crossing)).IsEqualTo(Convert.ToHexString(decoded.AsSpan(crossingStart, crossing.Length)));
                stream.Position = 0;
                await using var actual = new MemoryStream();
                await stream.CopyToAsync(actual);
                await Assert.That(Convert.ToHexString(actual.ToArray())).IsEqualTo(Convert.ToHexString(decoded));
            }

            await Assert.That(package.PartExists(partUri)).IsTrue();
            await Assert.That(PackageStore.GetPackage(packageUri)).IsSameReferenceAs(package);
            var limited = new OpenTypeFontSource(uri, decoded.Length - 1);
            await Assert.That(() => limited.OpenRead()).Throws<InvalidDataException>();
            await Assert.That(package.PartExists(partUri)).IsTrue();
            await using var reopened = source.OpenRead();
            await Assert.That(reopened.ReadByte()).IsEqualTo(decoded[0]);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>A captured XPS origin rejects a font outside its package on each reopen.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task OpenReadCapturedDifferentPackageRejectsResource()
    {
        var origin = new Uri($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");
        var other = new Uri($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");
        var previous = XpsLoadingContext.ActivePackageUri;
        OpenTypeFontSource source;
        try
        {
            XpsLoadingContext.ActivePackageUri = origin;
            source = new(PackUriHelper.Create(other, new(PlainPart, UriKind.Relative)), 1);
        }
        finally
        {
            XpsLoadingContext.ActivePackageUri = previous;
        }

        await Assert.That(() => source.OpenRead()).Throws<FileFormatException>();
    }

    /// <summary>A seekable obfuscated part stays open until the caller closes the wrapper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColdObfuscatedPartReadsLazilyUnderPackageLock()
    {
        var packageUri = new Uri($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");
        var partUri = new Uri(ObfuscatedPart, UriKind.Relative);
        var encoded = Convert.FromHexString(EncodedPrefix);
        using var package = new TrackedPackage(partUri, encoded, throwOnDispose: false);
        PackageStore.AddPackage(packageUri, package);
        try
        {
            var source = new OpenTypeFontSource(PackUriHelper.Create(packageUri, partUri), encoded.Length);
            await using var stream = source.OpenRead();
            await Assert.That(package.ReadCount).IsEqualTo(0);
            await Assert.That(package.DisposeCount).IsEqualTo(0);
            const byte sentinel = 0xFF;
            var buffer = new byte[] { sentinel, sentinel, sentinel };
            var read = ReadArray(stream, buffer, 1, 1);
            await Assert.That(read).IsEqualTo(1);
            await Assert.That(Convert.ToHexString(buffer)).IsEqualTo("FF00FF");
            await Assert.That(package.ReadCount).IsEqualTo(1);
            await Assert.That(package.LastReadOffset).IsEqualTo(1);
            await Assert.That(stream.ReadByte()).IsEqualTo(1);
            const int expectedArrayReads = 2;
            await Assert.That(package.ReadCount).IsEqualTo(expectedArrayReads);
            await Assert.That(package.ReadByteCount).IsEqualTo(0);
            await Assert.That(() => stream.WriteByte(0)).ThrowsExactly<NotSupportedException>();
            await Assert.That(package.WriteByteCount).IsEqualTo(0);
            await Assert.That(() => stream.Write(null!, 0, 0)).ThrowsExactly<NotSupportedException>();
            stream.Dispose();
            await Assert.That(package.DisposeCount).IsEqualTo(1);
            await Assert.That(package.AccessedUnderLock).IsTrue();
            await Assert.That(() => stream.Read(null!, 0, 0)).ThrowsExactly<ObjectDisposedException>();
            await Assert.That(() => stream.Write(null!, 0, 0)).ThrowsExactly<ObjectDisposedException>();
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>A cold plain wrapper forwards single-byte calls to the underlying virtual methods.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColdPlainPartForwardsSingleByteOperations()
    {
        var packageUri = new Uri($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");
        var partUri = new Uri(PlainPart, UriKind.Relative);
        const byte firstByte = 3;
        byte[] bytes = [firstByte];
        using var package = new TrackedPackage(partUri, bytes, throwOnDispose: false, contentType: PlainContentType);
        PackageStore.AddPackage(packageUri, package);
        try
        {
            var source = new OpenTypeFontSource(PackUriHelper.Create(packageUri, partUri), bytes.Length);
            await using var stream = source.OpenRead();
            await Assert.That(stream.ReadByte()).IsEqualTo((int)firstByte);
            await Assert.That(package.ReadByteCount).IsEqualTo(1);
            await Assert.That(package.ReadCount).IsEqualTo(0);
            await Assert.That(() => stream.WriteByte(0)).ThrowsExactly<NotSupportedException>();
            await Assert.That(package.WriteByteCount).IsEqualTo(1);
            await Assert.That(package.AccessedUnderLock).IsTrue();
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>A seekable plain part must report its length before its stream can be returned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColdPlainPartDisposesStreamWhenLengthFails()
    {
        var packageUri = new Uri($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");
        var partUri = new Uri(PlainPart, UriKind.Relative);
        byte[] bytes = [0];
        using var package = new TrackedPackage(partUri, bytes, throwOnDispose: false, contentType: PlainContentType, throwOnLength: true);
        PackageStore.AddPackage(packageUri, package);
        try
        {
            var source = new OpenTypeFontSource(PackUriHelper.Create(packageUri, partUri), bytes.Length);
            await Assert.That(source.OpenRead).ThrowsExactly<IOException>();
            await Assert.That(package.ReadCount).IsEqualTo(0);
            await Assert.That(package.DisposeCount).IsEqualTo(1);
            await Assert.That(package.AccessedUnderLock).IsTrue();
            await Assert.That(PackageStore.GetPackage(packageUri)).IsSameReferenceAs(package);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>A throwing part disposer leaves its wrapper closed after one disposal attempt.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColdPartDisposalFailureClosesWrapper()
    {
        var packageUri = new Uri($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");
        var partUri = new Uri(ObfuscatedPart, UriKind.Relative);
        var encoded = Convert.FromHexString(EncodedPrefix);
        using var package = new TrackedPackage(partUri, encoded, throwOnDispose: true);
        PackageStore.AddPackage(packageUri, package);
        try
        {
            var source = new OpenTypeFontSource(PackUriHelper.Create(packageUri, partUri), encoded.Length);
            await using var stream = source.OpenRead();
            await Assert.That(stream.Dispose).Throws<IOException>();
            await Assert.That(stream.CanRead).IsFalse();
            await Assert.That(stream.CanSeek).IsFalse();
            await Assert.That(stream.ReadByte).Throws<ObjectDisposedException>();
            stream.Dispose();
            await Assert.That(package.DisposeCount).IsEqualTo(1);
            await Assert.That(package.AccessedUnderLock).IsTrue();
            await Assert.That(PackageStore.GetPackage(packageUri)).IsSameReferenceAs(package);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>A malformed obfuscated part name still closes the original part stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColdPartWithMalformedKeyDisposesOriginalStream()
    {
        var packageUri = new Uri($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");
        var partUri = new Uri("/Fonts/invalid.odttf", UriKind.Relative);
        var encoded = Convert.FromHexString(EncodedPrefix);
        using var package = new TrackedPackage(partUri, encoded, throwOnDispose: false);
        PackageStore.AddPackage(packageUri, package);
        try
        {
            var source = new OpenTypeFontSource(PackUriHelper.Create(packageUri, partUri), encoded.Length);
            await Assert.That(source.OpenRead).Throws<ArgumentException>();
            await Assert.That(package.ReadCount).IsEqualTo(0);
            await Assert.That(package.DisposeCount).IsEqualTo(1);
            await Assert.That(package.AccessedUnderLock).IsTrue();
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Invokes the synchronous array overload with the caller's buffer range.</summary>
    /// <param name="stream">The stream under test.</param>
    /// <param name="buffer">The caller's destination array.</param>
    /// <param name="offset">The destination offset.</param>
    /// <param name="count">The requested byte count.</param>
    /// <returns>The number of bytes read.</returns>
    private static int ReadArray(Stream stream, byte[] buffer, int offset, int count) => stream.Read(buffer, offset, count);

    /// <summary>Tracks reads and disposal of a lazily resolved font part.</summary>
    /// <param name="fontPartUri">The part URI.</param>
    /// <param name="bytes">The encoded bytes.</param>
    /// <param name="throwOnDispose">Whether the source throws during its first disposal.</param>
    /// <param name="contentType">The font part's content type.</param>
    /// <param name="throwOnLength">Whether the source throws when queried for length.</param>
    private sealed class TrackedPackage(
        Uri fontPartUri,
        byte[] bytes,
        bool throwOnDispose,
        string contentType = ObfuscatedContentType,
        bool throwOnLength = false)
        : Package(FileAccess.Read)
    {
        /// <summary>Gets the number of part reads.</summary>
        public int ReadCount { get; private set; }

        /// <summary>Gets the destination offset used by the last part read.</summary>
        public int LastReadOffset { get; private set; }

        /// <summary>Gets the number of specialized single-byte reads.</summary>
        public int ReadByteCount { get; private set; }

        /// <summary>Gets the number of specialized single-byte write attempts.</summary>
        public int WriteByteCount { get; private set; }

        /// <summary>Gets the number of part disposal attempts.</summary>
        public int DisposeCount { get; private set; }

        /// <summary>Gets whether the wrapper held the package lock during operations.</summary>
        public bool AccessedUnderLock { get; private set; } = true;

        /// <inheritdoc />
        protected override PackagePart CreatePartCore(Uri partUri, string contentType, CompressionOption compressionOption) =>
            throw new NotSupportedException();

        /// <inheritdoc />
        protected override void DeletePartCore(Uri partUri) => throw new NotSupportedException();

        /// <inheritdoc />
        protected override void FlushCore()
        {
        }

        /// <inheritdoc />
        protected override PackagePart? GetPartCore(Uri partUri) =>
            partUri == fontPartUri ? new TrackedPart(this, partUri, bytes, contentType, throwOnLength) : null;

        /// <inheritdoc />
        protected override PackagePart[] GetPartsCore() => [new TrackedPart(this, fontPartUri, bytes, contentType, throwOnLength)];

        /// <summary>Records the first disposal of a source stream.</summary>
        private void RecordDisposal()
        {
            DisposeCount++;
            AccessedUnderLock &= Monitor.IsEntered(this);
            if (!throwOnDispose)
            {
                return;
            }

            throw new IOException("The part stream could not be closed.");
        }

        /// <summary>Creates the tracked font stream.</summary>
        /// <param name="owner">The containing package.</param>
        /// <param name="uri">The font part URI.</param>
        /// <param name="bytes">The encoded bytes.</param>
        /// <param name="contentType">The font part's content type.</param>
        /// <param name="throwOnLength">Whether the source throws when queried for length.</param>
        private sealed class TrackedPart(TrackedPackage owner, Uri uri, byte[] bytes, string contentType, bool throwOnLength)
            : PackagePart(owner, uri, contentType)
        {
            /// <inheritdoc />
            protected override Stream GetStreamCore(FileMode mode, FileAccess access) =>
                new TrackedStream(owner, bytes, throwOnLength);
        }

        /// <summary>Records operations on the original part stream.</summary>
        /// <param name="owner">The containing package.</param>
        /// <param name="bytes">The encoded bytes.</param>
        /// <param name="throwOnLength">Whether the source throws when queried for length.</param>
        private sealed class TrackedStream(TrackedPackage owner, byte[] bytes, bool throwOnLength)
            : MemoryStream(bytes, writable: false)
        {
            /// <inheritdoc />
            public override long Length
            {
                get
                {
                    owner.AccessedUnderLock &= Monitor.IsEntered(owner);
                    return throwOnLength ? throw new IOException("The part length is unavailable.") : base.Length;
                }
            }

            /// <inheritdoc />
            public override int Read(byte[] buffer, int offset, int count)
            {
                owner.ReadCount++;
                owner.LastReadOffset = offset;
                owner.AccessedUnderLock &= Monitor.IsEntered(owner);
                return base.Read(buffer, offset, count);
            }

            /// <inheritdoc />
            public override int ReadByte()
            {
                owner.ReadByteCount++;
                owner.AccessedUnderLock &= Monitor.IsEntered(owner);
                return base.ReadByte();
            }

            /// <inheritdoc />
            public override void WriteByte(byte value)
            {
                owner.WriteByteCount++;
                owner.AccessedUnderLock &= Monitor.IsEntered(owner);
                base.WriteByte(value);
            }

            /// <inheritdoc />
            protected override void Dispose(bool disposing)
            {
                var firstDisposal = disposing && CanRead;
                base.Dispose(disposing);
                if (!firstDisposal)
                {
                    return;
                }

                owner.RecordDisposal();
            }
        }
    }
}
