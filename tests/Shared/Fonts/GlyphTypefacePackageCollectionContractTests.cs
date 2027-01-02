// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.IO;
using System.IO.Packaging;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks package-backed TrueType face selection, stream ownership, and cache lifetime.</summary>
[NotInParallel]
public sealed class GlyphTypefacePackageCollectionContractTests
{
    /// <summary>The default part name for a plain collection.</summary>
    private const string PlainPart = "/Fonts/collection.ttc";

    /// <summary>The content type for a plain OpenType font.</summary>
    private const string PlainContentType = "application/vnd.ms-opentype";

    /// <summary>The part name with the canonical GUID used by the obfuscation fixture.</summary>
    private const string ObfuscatedPart = "/Fonts/00112233-4455-6677-8899-aabbccddeeff.odttf";

    /// <summary>The exact content type that requests XPS font deobfuscation.</summary>
    private const string ObfuscatedContentType = "application/vnd.ms-package.obfuscated-opentype";

    /// <summary>Selects a face by fragment and opens the whole decoded collection.</summary>
    /// <param name="partName">The package part name.</param>
    /// <param name="contentType">The package part content type.</param>
    /// <param name="obfuscated">Whether the stored bytes are obfuscated.</param>
    /// <param name="readOnly">Whether the package was reopened read-only.</param>
    /// <param name="fragment">The face-selection fragment.</param>
    /// <param name="glyph">The selected face's glyph for A.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(PlainPart, PlainContentType, false, false, "", (ushort)1)]
    [Arguments(PlainPart, PlainContentType, false, true, "#", (ushort)1)]
    [Arguments(ObfuscatedPart, ObfuscatedContentType, true, false, "#0", (ushort)1)]
    [Arguments(ObfuscatedPart, ObfuscatedContentType, true, true, "#001", (ushort)2)]
    [Arguments(ObfuscatedPart, PlainContentType, false, false, "#1", (ushort)2)]
    [Arguments(ObfuscatedPart, "Application/vnd.ms-package.obfuscated-opentype", false, false, "#1", (ushort)2)]
    public async Task PackageFragmentSelectsFaceAndStreamReturnsDecodedCollection(
        string partName,
        string contentType,
        bool obfuscated,
        bool readOnly,
        string fragment,
        ushort glyph)
    {
        var bytes = CreateCollection();
        using var fixture = new RegisteredPackage(partName, contentType, obfuscated ? Obfuscate(bytes) : bytes, readOnly);
        var source = fixture.Source(fragment);
        var selected = new GlyphTypeface(source);
        var first = new GlyphTypeface(fixture.Source());

        await Assert.That(ReferenceEquals(selected.FontUri, source)).IsTrue();
        await Assert.That(selected.Equals(first)).IsTrue();
        await Assert.That(selected.GetHashCode()).IsEqualTo(first.GetHashCode());
        await Assert.That(selected.CharacterToGlyphMap['A']).IsEqualTo(glyph);
        const double firstAdvanceWidth = 0.6;
        const double secondAdvanceWidth = 0.7;
        await Assert.That(selected.AdvanceWidths[1]).IsEqualTo(glyph == 1 ? firstAdvanceWidth : secondAdvanceWidth);

        await using var stream = selected.GetFontStream();
        await Assert.That(stream.CanWrite).IsTrue();
        await Assert.That(stream.CanSeek).IsTrue();
        await Assert.That(stream.Position).IsEqualTo(0L);
        await Assert.That(stream.Length).IsEqualTo((long)bytes.Length);
        await AssertBytes(stream, bytes);
    }

    /// <summary>Shares writes across independent streams and keeps package storage unchanged.</summary>
    /// <param name="obfuscated">Whether the stored bytes are obfuscated.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PackageStreamsShareWritableBytesAcrossFaces(bool obfuscated)
    {
        var bytes = CreateCollection();
        var stored = obfuscated ? Obfuscate(bytes) : bytes;
        using var fixture = new RegisteredPackage(
            obfuscated ? ObfuscatedPart : PlainPart,
            obfuscated ? ObfuscatedContentType : PlainContentType,
            stored);
        var first = new GlyphTypeface(fixture.Source("#0"));
        var second = new GlyphTypeface(fixture.Source("#1"));
        await using var writer = first.GetFontStream();
        await using var reader = second.GetFontStream();

        await Assert.That(ReferenceEquals(writer, reader)).IsFalse();
        writer.Position = bytes.Length - 1;
        var replacement = (byte)~bytes[^1];
        writer.WriteByte(replacement);
        await Assert.That(() => writer.WriteByte(replacement)).ThrowsExactly<NotSupportedException>();
        await writer.DisposeAsync();

        await Assert.That(reader.Position).IsEqualTo(0L);
        reader.Position = bytes.Length - 1;
        await Assert.That(reader.ReadByte()).IsEqualTo((int)replacement);

        await using var reopened = second.GetFontStream();
        await Assert.That(reopened.Position).IsEqualTo(0L);
        reopened.Position = bytes.Length - 1;
        await Assert.That(reopened.ReadByte()).IsEqualTo((int)replacement);
        await using var raw = fixture.Part.GetStream(FileMode.Open, FileAccess.Read);
        await AssertBytes(raw, stored);
    }

    /// <summary>Initialization caches decoded bytes even when no public stream was opened before closing the package.</summary>
    /// <param name="obfuscated">Whether the stored bytes are obfuscated.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PackageCacheSurvivesUnregisterAndClose(bool obfuscated)
    {
        var bytes = CreateCollection();
        using var fixture = new RegisteredPackage(
            obfuscated ? ObfuscatedPart : PlainPart,
            obfuscated ? ObfuscatedContentType : PlainContentType,
            obfuscated ? Obfuscate(bytes) : bytes);
        var face = new GlyphTypeface(fixture.Source("#1"));
        fixture.Dispose();

        await using var stream = face.GetFontStream();
        await Assert.That(stream.CanWrite).IsTrue();
        await AssertBytes(stream, bytes);
    }

    /// <summary>Eviction reopens the package part without altering streams already handed to the caller.</summary>
    /// <param name="obfuscated">Whether the stored bytes are obfuscated.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PackageCacheEvictsAfterTenOtherPartUris(bool obfuscated)
    {
        const int cacheCapacity = 10;
        var bytes = CreateCollection();
        using var fixture = new RegisteredPackage(
            obfuscated ? ObfuscatedPart : PlainPart,
            obfuscated ? ObfuscatedContentType : PlainContentType,
            obfuscated ? Obfuscate(bytes) : bytes);
        var fillers = new Uri[cacheCapacity];
        for (var index = 0; index < fillers.Length; index++)
        {
            fillers[index] = fixture.AddPlainPart($"/Fonts/filler-{index}.ttc", bytes);
        }

        var face = new GlyphTypeface(fixture.Source());
        await using var hot = face.GetFontStream();
        var replacement = (byte)~bytes[^1];
        hot.Position = bytes.Length - 1;
        hot.WriteByte(replacement);
        foreach (var filler in fillers)
        {
            _ = new GlyphTypeface(filler);
        }

        await using var cold = face.GetFontStream();
        await Assert.That(cold.CanWrite).IsFalse();
        await Assert.That(cold.CanSeek).IsTrue();
        await Assert.That(cold.Position).IsEqualTo(0L);
        await AssertBytes(cold, bytes);
        hot.Position = bytes.Length - 1;
        await Assert.That(hot.ReadByte()).IsEqualTo((int)replacement);
    }

    /// <summary>Checks validation order and that a named missing part reports the package lookup failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingPackagePartHonorsFragmentAndStyleValidationOrder()
    {
        using var fixture = new RegisteredPackage(PlainPart, PlainContentType, CreateCollection());
        var missingWithBadFragment = fixture.Source("#bad", "/Fonts/missing.ttc");
        var missingWithLargeIndex = fixture.Source("#2", "/Fonts/missing.ttc");
        const StyleSimulations invalidStyle = (StyleSimulations)4;

        var fragmentError = await Assert.That(() => new GlyphTypeface(missingWithBadFragment, invalidStyle))
            .ThrowsExactly<ArgumentException>();
        await Assert.That(fragmentError!.ParamName).IsEqualTo("fontUri");
        var styleError = await Assert.That(() => new GlyphTypeface(missingWithLargeIndex, invalidStyle))
            .ThrowsExactly<InvalidEnumArgumentException>();
        await Assert.That(styleError!.ParamName).IsEqualTo("styleSimulations");
        await Assert.That(() => new GlyphTypeface(missingWithLargeIndex)).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Reports the unsigned face index when the requested package font has fewer faces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackageCollectionRejectsOutOfRangeFace()
    {
        using var fixture = new RegisteredPackage(PlainPart, PlainContentType, CreateCollection());
        var error = await Assert.That(() => new GlyphTypeface(fixture.Source("#2"))).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("faceIndex");
        const uint requestedIndex = 2;
        await Assert.That(error.ActualValue).IsEqualTo((object)requestedIndex);
    }

    /// <summary>Loads a lazily resolved custom part once and closes the original stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackageInitializationOwnsLazyPartStream()
    {
        var bytes = CreateCollection();
        var packageUri = NewPackageUri();
        var partUri = new Uri(PlainPart, UriKind.Relative);
        using var package = new TrackingPackage(partUri, bytes);
        PackageStore.AddPackage(packageUri, package);
        try
        {
            var source = PackUriHelper.Create(packageUri, partUri);
            var face = new GlyphTypeface(new Uri($"{source.AbsoluteUri}#1"));
            await Assert.That(package.OpenCount).IsEqualTo(1);
            await Assert.That(package.Mode).IsEqualTo(FileMode.Open);
            await Assert.That(package.Access).IsEqualTo(FileAccess.Read);
            await Assert.That(package.DisposalCount).IsEqualTo(1);

            await using var stream = face.GetFontStream();
            await AssertBytes(stream, bytes);
            await Assert.That(package.OpenCount).IsEqualTo(1);
            await Assert.That(package.PartExists(partUri)).IsTrue();
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Creates a collection with a unique identity for native font caches.</summary>
    /// <returns>The complete TrueType collection.</returns>
    private static byte[] CreateCollection() =>
        ControlledTrueTypeFont.CreateCollection(version2: true, Guid.NewGuid().ToString("N"));

    /// <summary>Creates a unique file URI without creating an on-disk package.</summary>
    /// <returns>The package identity used for registration.</returns>
    private static Uri NewPackageUri() => new(Path.Combine(Path.GetTempPath(), $"rpf-glyph-package-{Guid.NewGuid():N}.xps"));

    /// <summary>Encodes the first 32 bytes using the test part name's canonical GUID key.</summary>
    /// <param name="bytes">The original collection bytes.</param>
    /// <returns>A copy of the encoded bytes.</returns>
    private static byte[] Obfuscate(byte[] bytes)
    {
        const int obfuscatedLength = 32;
        var encoded = (byte[])bytes.Clone();
        var key = Convert.FromHexString("FFEEDDCCBBAA99887766554433221100");
        for (var index = 0; index < obfuscatedLength; index++)
        {
            encoded[index] ^= key[index % key.Length];
        }

        return encoded;
    }

    /// <summary>Checks the stream contains the expected bytes from its current position.</summary>
    /// <param name="stream">The stream to read to the end.</param>
    /// <param name="expected">The expected bytes.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task AssertBytes(Stream stream, byte[] expected)
    {
        await using var actual = new MemoryStream();
        await stream.CopyToAsync(actual);
        await Assert.That(actual.ToArray().AsSpan().SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Owns an in-memory package registered under a unique URI.</summary>
    private sealed class RegisteredPackage : IDisposable
    {
        /// <summary>The external package URI.</summary>
        private readonly Uri _packageUri = NewPackageUri();

        /// <summary>The part URI for the collection under test.</summary>
        private readonly Uri _partUri;

        /// <summary>The underlying ZIP storage.</summary>
        private readonly MemoryStream _storage = new();

        /// <summary>The registered package.</summary>
        private readonly Package _package;

        /// <summary>Initializes a new instance of the <see cref="RegisteredPackage"/> class.</summary>
        /// <param name="partName">The part name of the font collection.</param>
        /// <param name="contentType">The font collection's content type.</param>
        /// <param name="bytes">The stored bytes.</param>
        /// <param name="readOnly">Whether to reopen the package read-only.</param>
        public RegisteredPackage(string partName, string contentType, byte[] bytes, bool readOnly = false)
        {
            _partUri = new(partName, UriKind.Relative);
            var package = Package.Open(_storage, FileMode.Create, FileAccess.ReadWrite);
            WritePart(package, _partUri, contentType, bytes);
            if (readOnly)
            {
                package.Close();
                _storage.Position = 0;
                package = Package.Open(_storage, FileMode.Open, FileAccess.Read);
            }

            _package = package;
            PackageStore.AddPackage(_packageUri, _package);
        }

        /// <summary>Gets the font collection's package part.</summary>
        public PackagePart Part => _package.GetPart(_partUri);

        /// <summary>Builds a source URI for the specified part and face fragment.</summary>
        /// <param name="fragment">The optional face fragment.</param>
        /// <param name="partName">The optional part name in place of the fixture part.</param>
        /// <returns>The pack URI for the requested source.</returns>
        public Uri Source(string fragment = "", string? partName = null)
        {
            var partUri = partName is null ? _partUri : new Uri(partName, UriKind.Relative);
            var source = PackUriHelper.Create(_packageUri, partUri);
            return fragment.Length == 0 ? source : new Uri($"{source.AbsoluteUri}{fragment}");
        }

        /// <summary>Adds another unencoded font part to the package.</summary>
        /// <param name="partName">The name of the part to create.</param>
        /// <param name="bytes">The collection bytes.</param>
        /// <returns>The new part's pack URI.</returns>
        public Uri AddPlainPart(string partName, byte[] bytes)
        {
            var partUri = new Uri(partName, UriKind.Relative);
            WritePart(_package, partUri, PlainContentType, bytes);
            return PackUriHelper.Create(_packageUri, partUri);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            PackageStore.RemovePackage(_packageUri);
            _package.Close();
            _storage.Dispose();
        }

        /// <summary>Writes the specified bytes into a new font part.</summary>
        /// <param name="package">The open writable package.</param>
        /// <param name="partUri">The new part's URI.</param>
        /// <param name="contentType">The new part's content type.</param>
        /// <param name="bytes">The bytes to store.</param>
        private static void WritePart(Package package, Uri partUri, string contentType, byte[] bytes)
        {
            using var stream = package.CreatePart(partUri, contentType).GetStream(FileMode.Create, FileAccess.Write);
            stream.Write(bytes);
        }
    }

    /// <summary>Resolves the font part lazily and records stream access.</summary>
    /// <param name="fontPartUri">The font part URI.</param>
    /// <param name="bytes">The bytes available from the font part.</param>
    private sealed class TrackingPackage(Uri fontPartUri, byte[] bytes) : Package(FileAccess.Read)
    {
        /// <summary>Gets the number of part streams opened.</summary>
        public int OpenCount { get; private set; }

        /// <summary>Gets the number of part streams disposed.</summary>
        public int DisposalCount { get; private set; }

        /// <summary>Gets the most recent requested file mode.</summary>
        public FileMode Mode { get; private set; }

        /// <summary>Gets the most recent requested file access.</summary>
        public FileAccess Access { get; private set; }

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
            partUri == fontPartUri ? new TrackingPart(this, partUri, bytes) : null;

        /// <inheritdoc />
        protected override PackagePart[] GetPartsCore() => [new TrackingPart(this, fontPartUri, bytes)];

        /// <summary>Creates tracked streams for the font bytes.</summary>
        /// <param name="owner">The package recording access to the part.</param>
        /// <param name="uri">The part's URI.</param>
        /// <param name="bytes">The font bytes.</param>
        private sealed class TrackingPart(TrackingPackage owner, Uri uri, byte[] bytes) : PackagePart(owner, uri, PlainContentType)
        {
            /// <inheritdoc />
            protected override Stream GetStreamCore(FileMode mode, FileAccess access)
            {
                owner.OpenCount++;
                owner.Mode = mode;
                owner.Access = access;
                return new TrackingStream(bytes, () => owner.DisposalCount++);
            }
        }

        /// <summary>Notifies the package when its stream is closed.</summary>
        /// <param name="bytes">The font bytes.</param>
        /// <param name="close">The notification raised on first disposal.</param>
        private sealed class TrackingStream(byte[] bytes, Action close) : MemoryStream(bytes, writable: false)
        {
            /// <inheritdoc />
            protected override void Dispose(bool disposing)
            {
                if (disposing && CanRead)
                {
                    close();
                }

                base.Dispose(disposing);
            }
        }
    }
}
