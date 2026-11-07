// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks the lifetime and recency of cached package font bytes.</summary>
[NotInParallel]
public sealed class GlyphTypefacePackageCacheLruContractTests
{
    /// <summary>Refreshing the oldest cached font retains it and evicts the next oldest.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackageCacheAccessPromotesEntryBeforeEviction()
    {
        const int capacity = 10;
        var bytes = CreateCollection();
        using var fixture = new RegisteredPackage(bytes);
        var sources = new Uri[capacity + 1];
        for (var index = 0; index < sources.Length; index++)
        {
            sources[index] = fixture.AddPart(index);
        }

        var oldest = new GlyphTypeface(sources[0]);
        var secondOldest = new GlyphTypeface(sources[1]);
        var oldestMarker = (byte)~bytes[^1];
        var secondMarker = (byte)(bytes[^1] ^ 0x55);
        await using var oldestStream = oldest.GetFontStream();
        await using var secondStream = secondOldest.GetFontStream();
        oldestStream.Position = bytes.Length - 1;
        oldestStream.WriteByte(oldestMarker);
        secondStream.Position = bytes.Length - 1;
        secondStream.WriteByte(secondMarker);

        for (var index = 2; index < capacity; index++)
        {
            _ = new GlyphTypeface(sources[index]);
        }

        await using (var promoted = oldest.GetFontStream())
        {
            await Assert.That(promoted.CanWrite).IsTrue();
            promoted.Position = bytes.Length - 1;
            await Assert.That(promoted.ReadByte()).IsEqualTo((int)oldestMarker);
        }

        _ = new GlyphTypeface(sources[capacity]);

        await using var stillHot = oldest.GetFontStream();
        await Assert.That(stillHot.CanWrite).IsTrue();
        stillHot.Position = bytes.Length - 1;
        await Assert.That(stillHot.ReadByte()).IsEqualTo((int)oldestMarker);

        await using var evicted = secondOldest.GetFontStream();
        await Assert.That(evicted.CanWrite).IsFalse();
        await Assert.That(evicted.CanSeek).IsTrue();
        await Assert.That(evicted.Position).IsEqualTo(0L);
        await using var copied = new MemoryStream();
        await evicted.CopyToAsync(copied);
        await Assert.That(copied.ToArray().AsSpan().SequenceEqual(bytes)).IsTrue();
        secondStream.Position = bytes.Length - 1;
        await Assert.That(secondStream.ReadByte()).IsEqualTo((int)secondMarker);
    }

    /// <summary>A failed face selection still caches successfully decoded package bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutOfRangeFaceWarmsPackageCacheBeforeValidation()
    {
        var bytes = CreateCollection();
        using var fixture = new RegisteredPackage(bytes);
        var source = fixture.AddPart(0);
        var invalidFace = new Uri($"{source.AbsoluteUri}#2");
        await Assert.That(() => new GlyphTypeface(invalidFace)).ThrowsExactly<ArgumentOutOfRangeException>();
        fixture.Dispose();

        var face = new GlyphTypeface(new Uri($"{source.AbsoluteUri}#0"));
        await using var stream = face.GetFontStream();
        await Assert.That(stream.CanWrite).IsTrue();
        await Assert.That(stream.CanSeek).IsTrue();
        await Assert.That(stream.Position).IsEqualTo(0L);
        await using var copied = new MemoryStream();
        await stream.CopyToAsync(copied);
        await Assert.That(copied.ToArray().AsSpan().SequenceEqual(bytes)).IsTrue();
    }

    /// <summary>Creates a uniquely identified font collection for the native font cache.</summary>
    /// <returns>The collection bytes.</returns>
    private static byte[] CreateCollection() =>
        ControlledTrueTypeFont.CreateCollection(version2: true, Guid.NewGuid().ToString("N"));

    /// <summary>Owns a package registered with a unique identity.</summary>
    private sealed class RegisteredPackage : IDisposable
    {
        /// <summary>The unencoded font content type.</summary>
        private const string ContentType = "application/vnd.ms-opentype";

        /// <summary>The unique package identity.</summary>
        private readonly Uri _packageUri = new(Path.Combine(Path.GetTempPath(), $"rpf-glyph-lru-{Guid.NewGuid():N}.xps"));

        /// <summary>The backing ZIP storage.</summary>
        private readonly MemoryStream _storage = new();

        /// <summary>The registered package.</summary>
        private readonly Package _package;

        /// <summary>The original font bytes.</summary>
        private readonly byte[] _bytes;

        /// <summary>Whether the registration has been released.</summary>
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="RegisteredPackage"/> class.</summary>
        /// <param name="bytes">The collection stored in each part.</param>
        public RegisteredPackage(byte[] bytes)
        {
            _bytes = bytes;
            _package = Package.Open(_storage, FileMode.Create, FileAccess.ReadWrite);
            PackageStore.AddPackage(_packageUri, _package);
        }

        /// <summary>Creates a distinct package part containing the collection.</summary>
        /// <param name="index">The part's unique index.</param>
        /// <returns>The pack URI for the part.</returns>
        public Uri AddPart(int index)
        {
            var partUri = new Uri($"/Fonts/font-{index}.ttc", UriKind.Relative);
            using var stream = _package.CreatePart(partUri, ContentType).GetStream(FileMode.Create, FileAccess.Write);
            stream.Write(_bytes);
            return PackUriHelper.Create(_packageUri, partUri);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            PackageStore.RemovePackage(_packageUri);
            _package.Close();
            _storage.Dispose();
        }
    }
}
