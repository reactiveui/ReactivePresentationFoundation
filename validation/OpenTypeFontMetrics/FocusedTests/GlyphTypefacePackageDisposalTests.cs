// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO.Packaging;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks package stream ownership during deferred embedding-rights reads.</summary>
[NotInParallel]
public sealed class GlyphTypefacePackageDisposalTests
{
    /// <summary>Failed stream disposal is propagated and does not publish a lazy value or cache the bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddingRightsDisposalFailureCanBeRetried()
    {
        using var package = new FontPackage();
        package.Register();
        try
        {
            var face = new GlyphTypeface(package.GetUri(0));
            EvictFirstFont(package);
            var before = package.DisposeCount;
            var sentinel = new IOException("Sentinel font stream disposal failure.");
            package.DisposalFailure = sentinel;

            var failure = await Assert.That(() => face.EmbeddingRights).ThrowsExactly<IOException>();
            await Assert.That(failure).IsSameReferenceAs(sentinel);
            await Assert.That(package.DisposeCount).IsEqualTo(before + 1);

            package.DisposalFailure = null;
            await Assert.That(face.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Editable);
            const int attemptsAfterRetry = 2;
            await Assert.That(package.DisposeCount).IsEqualTo(before + attemptsAfterRetry);
            await Assert.That(face.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Editable);
            await Assert.That(package.DisposeCount).IsEqualTo(before + attemptsAfterRetry);
        }
        finally
        {
            package.Unregister();
        }
    }

    /// <summary>An evicted face fails to reopen its part after the registered package is closed.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task EmbeddingRightsAfterRegisteredPackageIsDisposedThrows()
    {
        using var package = new FontPackage();
        package.Register();
        try
        {
            var face = new GlyphTypeface(package.GetUri(0));
            EvictFirstFont(package);
            package.Close();

            await Assert.That(() => face.EmbeddingRights).ThrowsExactly<ObjectDisposedException>();
        }
        finally
        {
            package.Unregister();
        }
    }

    /// <summary>Loads enough other entries to evict the first font from the package cache.</summary>
    /// <param name="package">The registered font package.</param>
    private static void EvictFirstFont(FontPackage package)
    {
        const int cacheCapacity = 10;
        for (var index = 1; index <= cacheCapacity; index++)
        {
            _ = new GlyphTypeface(package.GetUri(index));
        }
    }

    /// <summary>Supplies identical synthetic font bytes from independent package parts.</summary>
    private sealed class FontPackage : Package
    {
        /// <summary>The package identity registered with the package store.</summary>
        private readonly Uri _packageUri = new($"https://font-disposal-tests.invalid/{Guid.NewGuid():N}.xps");

        /// <summary>The font bytes with editable embedding rights.</summary>
        private readonly byte[] _bytes;

        /// <summary>Initializes a new instance of the <see cref="FontPackage"/> class.</summary>
        public FontPackage()
            : base(FileAccess.Read)
        {
            var tables = OpenTypeFontMetricsTests.CreateTables("bmp");
            var os2 = new byte[78];
            const int flagsOffset = 8;
            BinaryPrimitives.WriteUInt16BigEndian(os2.AsSpan(flagsOffset), 0x0008);
            tables[0x4F532F32] = os2;
            _bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        }

        /// <summary>Gets or sets the exception thrown by part stream disposal.</summary>
        public IOException? DisposalFailure { get; set; }

        /// <summary>Gets the number of part stream disposal attempts.</summary>
        public int DisposeCount { get; private set; }

        /// <summary>Returns the pack URI for a distinct font part.</summary>
        /// <param name="index">The font part index.</param>
        /// <returns>The part URI.</returns>
        public Uri GetUri(int index) => PackUriHelper.Create(_packageUri, new($"/Fonts/font-{index}.ttf", UriKind.Relative));

        /// <summary>Registers this package for resolution of its font URIs.</summary>
        public void Register() => PackageStore.AddPackage(_packageUri, this);

        /// <summary>Removes the package registration, including after package disposal.</summary>
        public void Unregister() => PackageStore.RemovePackage(_packageUri);

        /// <inheritdoc />
        protected override PackagePart CreatePartCore(Uri partUri, string contentType, CompressionOption compressionOption) => throw new NotSupportedException();

        /// <inheritdoc />
        protected override void DeletePartCore(Uri partUri) => throw new NotSupportedException();

        /// <inheritdoc />
        protected override void FlushCore()
        {
        }

        /// <inheritdoc />
        protected override PackagePart GetPartCore(Uri partUri) => new FontPart(this, partUri, _bytes);

        /// <inheritdoc />
        protected override PackagePart[] GetPartsCore() => [];

        /// <summary>Creates streams over the controlled font bytes.</summary>
        /// <param name="owner">The containing package.</param>
        /// <param name="uri">The part location.</param>
        /// <param name="bytes">The font bytes.</param>
        private sealed class FontPart(FontPackage owner, Uri uri, byte[] bytes)
            : PackagePart(owner, uri, "application/vnd.ms-opentype")
        {
            /// <inheritdoc />
            protected override Stream GetStreamCore(FileMode mode, FileAccess access) => new FontStream(owner, bytes);
        }

        /// <summary>Reports each disposal and optionally fails it.</summary>
        /// <param name="owner">The containing package.</param>
        /// <param name="bytes">The font bytes.</param>
        private sealed class FontStream(FontPackage owner, byte[] bytes) : MemoryStream(bytes, writable: false)
        {
            /// <inheritdoc />
            protected override void Dispose(bool disposing)
            {
                var firstDisposal = disposing && CanRead;
                base.Dispose(disposing);
                if (!firstDisposal)
                {
                    return;
                }

                owner.DisposeCount++;
                if (owner.DisposalFailure is not { } failure)
                {
                    return;
                }

                throw failure;
            }
        }
    }
}
