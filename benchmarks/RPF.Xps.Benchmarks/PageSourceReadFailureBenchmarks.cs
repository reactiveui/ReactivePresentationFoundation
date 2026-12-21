// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Documents;
using BenchmarkDotNet.Attributes;

namespace RPF.Xps.Benchmarks;

/// <summary>Measures the public page-loading failure path.</summary>
public sealed class PageSourceReadFailureBenchmarks : IDisposable
{
    /// <summary>The registered package.</summary>
    private ReadFailurePackage _package = null!;

    /// <summary>The package registration URI.</summary>
    private Uri _packageUri = null!;

    /// <summary>The public source loader.</summary>
    private PageContent _content = null!;

    /// <summary>Gets or sets the number of source reads per operation.</summary>
    [Params(1, 16)]
    public int Reads { get; set; }

    /// <summary>Registers the package outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _packageUri = new($"file:///read-benchmark-{Guid.NewGuid():N}.xps");
        _package = new();
        PackageStore.AddPackage(_packageUri, _package);
        _content = new() { Source = PackUriHelper.Create(_packageUri, new("/page.fpage", UriKind.Relative)) };
    }

    /// <summary>Loads through the real public entry point and observes its failure.</summary>
    /// <returns>The number of propagated read failures.</returns>
    [Benchmark]
    public int ReadPages()
    {
        var failures = 0;
        for (var index = 0; index < Reads; index++)
        {
            try
            {
                _ = _content.GetPageRoot(false);
            }
            catch (Exception failure) when (failure.TargetSite is { Name: nameof(Stream.Read), DeclaringType: var type } && type == typeof(ReadFailureStream))
            {
                failures++;
            }
        }

        return failures;
    }

    /// <summary>Removes the package registration.</summary>
    [GlobalCleanup]
    public void Cleanup() => Dispose();

    /// <summary>Releases the package used by the fixture.</summary>
    public void Dispose()
    {
        PackageStore.RemovePackage(_packageUri);
        ((IDisposable)_package).Dispose();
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
        /// <summary>The length advertised before the first read fails.</summary>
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
