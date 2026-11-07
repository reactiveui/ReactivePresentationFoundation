// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Media;
using MS.Internal;

namespace RPF.Presentation.Tests;

/// <summary>Checks file and stored-package loading into immutable font snapshots.</summary>
public sealed class OpenTypeFontSourceTests
{
    /// <summary>The deliberately generous fixture input limit.</summary>
    private const int FixtureLimit = 4096;

    /// <summary>The XPS-defined number of obfuscated font bytes.</summary>
    private const int ObfuscatedByteCount = 32;

    /// <summary>The content type used to select XPS font deobfuscation.</summary>
    private const string ObfuscatedContentType = "application/vnd.ms-package.obfuscated-opentype";

    /// <summary>Loads a local URI and proves that its snapshot survives file replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LoadsLocalFontIntoIndependentSnapshot()
    {
        var bytes = FixtureBytes();
        var directory = Path.Combine(Path.GetTempPath(), $"RPF font {Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "font face.ttf");
        try
        {
            await File.WriteAllBytesAsync(path, bytes);
            var uri = new Uri(path);
            var font = new OpenTypeFontSource(uri, FixtureLimit).Load();
            File.Delete(path);
            await Assert.That(font.SourceUri).IsEqualTo(uri);
            await Assert.That(font.Metrics.MapCharacter('A')).IsEqualTo((ushort)1);
            await using var stream = font.OpenRead();
            await Assert.That(stream.CanWrite).IsFalse();
            await Assert.That(Convert.ToHexString(ReadAll(stream))).IsEqualTo(Convert.ToHexString(bytes));
            await Assert.That(() => stream.WriteByte(0)).Throws<NotSupportedException>();
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            Directory.Delete(directory);
        }
    }

    /// <summary>Checks plain package fonts and canonical big-endian GUID deobfuscation.</summary>
    /// <param name="obfuscated">Whether to encode the fixture using the independent XPS key vector.</param>
    /// <param name="contentType">The exact part content type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, "application/vnd.ms-opentype")]
    [Arguments(true, ObfuscatedContentType)]
    [Arguments(false, "Application/vnd.ms-package.obfuscated-opentype")]
    public async Task LoadsStoredPackageFont(bool obfuscated, string contentType)
    {
        var bytes = FixtureBytes();
        var encoded = (byte[])bytes.Clone();
        if (obfuscated)
        {
            var key = Convert.FromHexString("FFEEDDCCBBAA99887766554433221100");
            for (var i = 0; i < ObfuscatedByteCount; i++)
            {
                encoded[i] ^= key[i % key.Length];
            }
        }

        var packageUri = NewPackageUri();
        var partUri = new Uri("/Fonts/00112233-4455-6677-8899-aabbccddeeff.odttf", UriKind.Relative);
        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        var part = package.CreatePart(partUri, contentType);
        await using (var partStream = part.GetStream(FileMode.Create, FileAccess.Write))
        {
            await partStream.WriteAsync(encoded);
        }

        PackageStore.AddPackage(packageUri, package);
        try
        {
            var sourceUri = PackUriHelper.Create(packageUri, partUri);
            OpenTypeFontSource source;
            var previousOrigin = XpsLoadingContext.ActivePackageUri;
            try
            {
                XpsLoadingContext.ActivePackageUri = packageUri;
                source = new(sourceUri, FixtureLimit);
            }
            finally
            {
                XpsLoadingContext.ActivePackageUri = previousOrigin;
            }

            var font = source.Load();
            await Assert.That(font.Metrics.MapCharacter('A')).IsEqualTo((ushort)1);
            await using var stream = font.OpenRead();
            await Assert.That(Convert.ToHexString(ReadAll(stream))).IsEqualTo(Convert.ToHexString(bytes));

            // Font loading owns only the part stream, never the caller's package.
            await Assert.That(package.PartExists(partUri)).IsTrue();
            await using var second = font.OpenRead();
            await Assert.That(second.Position).IsEqualTo(0L);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Checks deferred origin capture after the ambient XPS context ends.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnforcesCapturedPackageOriginBeforeOpeningResource()
    {
        var previous = XpsLoadingContext.ActivePackageUri;
        OpenTypeFontSource source;
        var unrelated = PackUriHelper.Create(NewPackageUri(), new("/Fonts/missing.ttf", UriKind.Relative));
        try
        {
            XpsLoadingContext.ActivePackageUri = NewPackageUri();
            source = new(unrelated, FixtureLimit);
        }
        finally
        {
            XpsLoadingContext.ActivePackageUri = previous;
        }

        await Assert.That(() => source.Load()).Throws<FileFormatException>();
    }

    /// <summary>Blocks filesystem and UNC references before opening them from XPS.</summary>
    /// <param name="location">The external filesystem resource.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("file:///missing-font.ttf")]
    [Arguments("file://font-share.invalid/fonts/missing.ttf")]
    public async Task BlocksCapturedFilesystemAndUncReferences(string location)
    {
        var previous = XpsLoadingContext.ActivePackageUri;
        OpenTypeFontSource source;
        try
        {
            XpsLoadingContext.ActivePackageUri = NewPackageUri();
            source = new(new(location), FixtureLimit);
        }
        finally
        {
            XpsLoadingContext.ActivePackageUri = previous;
        }

        await Assert.That(() => source.Load()).Throws<FileFormatException>();
    }

    /// <summary>Checks absolute, fragment-free font-source URI semantics.</summary>
    /// <param name="uri">The invalid location.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("Fonts/font.ttf")]
    [Arguments("file:///font.ttf#0")]
    public async Task RejectsUnresolvedAndFaceIndexUris(string uri)
    {
        await Assert.That(() => new OpenTypeFontSource(new(uri, UriKind.RelativeOrAbsolute), FixtureLimit)).Throws<ArgumentException>();
    }

    /// <summary>Checks explicit unsupported scheme failures without network access.</summary>
    /// <param name="scheme">The unsupported scheme.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("http://font.invalid/face.ttf")]
    [Arguments("https://font.invalid/face.ttf")]
    [Arguments("ftp://font.invalid/face.ttf")]
    public async Task RejectsUnsupportedSchemes(string scheme)
    {
        var source = new OpenTypeFontSource(new(scheme), FixtureLimit);
        await Assert.That(() => source.Load()).Throws<NotSupportedException>();
    }

    /// <summary>Checks a missing stored package has a deterministic resource error.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RejectsMissingPackage()
    {
        var uri = PackUriHelper.Create(NewPackageUri(), new("/Fonts/face.ttf", UriKind.Relative));
        var source = new OpenTypeFontSource(uri, FixtureLimit);
        await Assert.That(() => source.Load()).Throws<FileNotFoundException>();
    }

    /// <summary>Checks stored packages with missing or unspecified part identities.</summary>
    /// <param name="rootOnly">Whether the source names the package without a part.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectsMissingPackagePart(bool rootOnly)
    {
        var packageUri = NewPackageUri();
        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        PackageStore.AddPackage(packageUri, package);
        try
        {
            var uri = rootOnly ? PackUriHelper.Create(packageUri) : PackUriHelper.Create(packageUri, new("/missing.ttf", UriKind.Relative));
            var source = new OpenTypeFontSource(uri, FixtureLimit);
            if (rootOnly)
            {
                await Assert.That(() => source.Load()).ThrowsExactly<FileNotFoundException>();
            }
            else
            {
                await Assert.That(() => source.Load()).ThrowsExactly<InvalidOperationException>();
            }
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Checks declared input limits before parsing or allocating a snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnforcesFontByteLimit()
    {
        var bytes = FixtureBytes();
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(() => OpenTypeFontSource.ReadBoundedBytes(stream, bytes.Length - 1)).Throws<InvalidDataException>();
        stream.Position = 0;
        var exact = OpenTypeFontSource.ReadBoundedBytes(stream, bytes.Length);
        await Assert.That(Convert.ToHexString(exact)).IsEqualTo(Convert.ToHexString(bytes));
        await Assert.That(stream.CanRead).IsTrue();
        await Assert.That(static () => new OpenTypeFontSource(new("file:///font.ttf"), 0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Reads fragmented nonseekable input without consulting Length or Position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsNonseekableFragmentedInput()
    {
        var bytes = FixtureBytes();
        await using var exactStream = new FragmentedReadStream(bytes);
        var result = OpenTypeFontSource.ReadBoundedBytes(exactStream, bytes.Length);
        await Assert.That(Convert.ToHexString(result)).IsEqualTo(Convert.ToHexString(bytes));
        await using var oversized = new FragmentedReadStream(bytes);
        await Assert.That(() => OpenTypeFontSource.ReadBoundedBytes(oversized, bytes.Length - 1)).Throws<InvalidDataException>();
        await Assert.That(oversized.CanRead).IsTrue();
        await using var empty = new FragmentedReadStream([]);
        await Assert.That(OpenTypeFontSource.ReadBoundedBytes(empty, FixtureLimit).Length).IsEqualTo(0);
    }

    /// <summary>Rejects malformed GUID names using the pinned WPF exception categories.</summary>
    /// <param name="name">The malformed key name.</param>
    /// <param name="invalidDigits">Whether a dashed name has invalid GUID digits.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("00112233445566778899aabbccddeeff", false)]
    [Arguments("invalid-guid", true)]
    public async Task RejectsInvalidObfuscationKey(string name, bool invalidDigits)
    {
        var packageUri = NewPackageUri();
        var partUri = new Uri($"/Fonts/{name}.odttf", UriKind.Relative);
        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        var part = package.CreatePart(partUri, ObfuscatedContentType);
        await using (var stream = part.GetStream(FileMode.Create, FileAccess.Write))
        {
            await stream.WriteAsync(FixtureBytes());
        }

        PackageStore.AddPackage(packageUri, package);
        try
        {
            var source = new OpenTypeFontSource(PackUriHelper.Create(packageUri, partUri), FixtureLimit);
            if (invalidDigits)
            {
                await Assert.That(() => source.Load()).Throws<FormatException>();
            }
            else
            {
                await Assert.That(() => source.Load()).Throws<ArgumentException>();
            }
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Creates the same independently specified SFNT fixture as metric tests.</summary>
    /// <returns>The font bytes.</returns>
    private static byte[] FixtureBytes() => OpenTypeFontMetricsTests.CreateFont(OpenTypeFontMetricsTests.CreateTables("bmp"));

    /// <summary>Creates an isolated, never-fetched package identity.</summary>
    /// <returns>The package identity URI.</returns>
    private static Uri NewPackageUri() => new($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");

    /// <summary>Copies an owned font snapshot stream for independent byte comparison.</summary>
    /// <param name="stream">The snapshot stream.</param>
    /// <returns>The snapshot contents.</returns>
    private static byte[] ReadAll(Stream stream)
    {
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    /// <summary>Exposes at most one byte per read, with no seeking or length information.</summary>
    private sealed class FragmentedReadStream : Stream
    {
        /// <summary>The composed byte storage.</summary>
        private readonly MemoryStream _storage;

        /// <summary>Initializes a new instance of the <see cref="FragmentedReadStream"/> class.</summary>
        /// <param name="bytes">The input contents.</param>
        internal FragmentedReadStream(byte[] bytes) => _storage = new(bytes, writable: false);

        /// <inheritdoc/>
        public override bool CanRead => _storage.CanRead;

        /// <inheritdoc/>
        public override bool CanSeek => false;

        /// <inheritdoc/>
        public override bool CanWrite => false;

        /// <inheritdoc/>
        public override long Length => throw new NotSupportedException();

        /// <inheritdoc/>
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        /// <inheritdoc/>
        public override int Read(Span<byte> buffer) => _storage.Read(buffer[..Math.Min(1, buffer.Length)]);

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        /// <inheritdoc/>
        public override void Flush() => throw new NotSupportedException();

        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _storage.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
