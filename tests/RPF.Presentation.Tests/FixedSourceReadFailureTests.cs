// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF 11 failure boundary while parsing a package stream.</summary>
public sealed class FixedSourceReadFailureTests
{
    /// <summary>A null-reference failure from the reader propagates to the page caller.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task PackageReadNullReferencePropagates()
    {
        var packageUri = new Uri($"file:///read-failure-{Guid.NewGuid():N}.xps");
        using var package = new ReadFailurePackage();
        PackageStore.AddPackage(packageUri, package);
        try
        {
            var source = PackUriHelper.Create(packageUri, new("/page.fpage", UriKind.Relative));
            var content = new PageContent { Source = source };
            await Assert.That(() => content.GetPageRoot(false)).Throws<NullReferenceException>();
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Provides a part whose stream fails during XML reading.</summary>
    private sealed class ReadFailurePackage : Package
    {
        /// <summary>Initializes a new instance of the <see cref="ReadFailurePackage"/> class.</summary>
        public ReadFailurePackage()
            : base(FileAccess.Read) { }

        /// <inheritdoc/>
        protected override PackagePart GetPartCore(Uri partUri) => new ReadFailurePart(this, partUri);

        /// <inheritdoc/>
        protected override PackagePart CreatePartCore(Uri partUri, string contentType, CompressionOption compressionOption) => throw new NotSupportedException();

        /// <inheritdoc/>
        protected override void DeletePartCore(Uri partUri) => throw new NotSupportedException();

        /// <inheritdoc/>
        protected override PackagePart[] GetPartsCore() => [];

        /// <inheritdoc/>
        protected override void FlushCore() { }
    }

    /// <summary>Returns a stream successfully so the exception occurs inside the loader.</summary>
    private sealed class ReadFailurePart : PackagePart
    {
        /// <summary>Initializes a new instance of the <see cref="ReadFailurePart"/> class.</summary>
        /// <param name="package">The owning package.</param>
        /// <param name="partUri">The package-relative part URI.</param>
        public ReadFailurePart(Package package, Uri partUri)
            : base(package, partUri, "application/vnd.ms-package.xps-fixedpage+xml") { }

        /// <inheritdoc/>
        protected override Stream GetStreamCore(FileMode mode, FileAccess access) => new ReadFailureStream();
    }

    /// <summary>Throws the precise exception when XML requests bytes.</summary>
    private sealed class ReadFailureStream : Stream
    {
        /// <summary>The intentionally absent value used to fail inside the reader.</summary>
        private const int DeclaredLength = 100;

        /// <inheritdoc/>
        public override bool CanRead => true;

        /// <inheritdoc/>
        public override bool CanSeek => false;

        /// <inheritdoc/>
        public override bool CanWrite => false;

        /// <inheritdoc/>
        public override long Length => DeclaredLength;

        /// <inheritdoc/>
        public override long Position { get => 0; set => throw new NotSupportedException(); }

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count) => MissingText()!.Length;

        /// <inheritdoc/>
        public override void Flush() { }

        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        /// <summary>Returns no value so the stream fails during XML reading.</summary>
        /// <returns>The absent value.</returns>
        private static string? MissingText() => null;
    }
}
