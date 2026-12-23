// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks weak download forwarding by a cache of a placeholder image.</summary>
public sealed class CachedBitmapDownloadTests
{
    /// <summary>Width of the downloaded test image.</summary>
    private const int DownloadedWidth = 3;

    /// <summary>Checks the state visible to a completion subscriber and to copies.</summary>
    /// <param name="policy">The cache mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BitmapCacheOption.None)]
    [Arguments(BitmapCacheOption.OnDemand)]
    [Arguments(BitmapCacheOption.OnLoad)]
    public async Task DownloadReplacesPlaceholderBeforeSignalling(BitmapCacheOption policy)
    {
        var source = new PendingSource();
        var cache = new CachedBitmap(source, BitmapCreateOptions.None, policy);
        var clone = cache.Clone();
        var frozen = (CachedBitmap)cache.GetAsFrozen();
        var completions = 0;
        var width = 0;
        var changes = 0;
        cache.Changed += (_, _) => changes++;
        cache.DownloadCompleted += (_, _) =>
        {
            width = cache.PixelWidth;
            completions++;
        };
        await Assert.That(cache.IsDownloading).IsFalse();
        await Assert.That(cache.CanFreeze).IsTrue();
        await Assert.That(cache.PixelWidth).IsEqualTo(1);
        source.Complete();
        source.RaiseDownloadCompleted();
        await Assert.That(completions).IsEqualTo(1);
        await Assert.That(changes).IsEqualTo(0);
        await Assert.That(width).IsEqualTo(DownloadedWidth);
        await Assert.That(clone.PixelWidth).IsEqualTo(DownloadedWidth);
        await Assert.That(frozen.PixelWidth).IsEqualTo(DownloadedWidth);
        await Assert.That(frozen.IsFrozen).IsTrue();
    }

    /// <summary>Checks progress and terminal failure without replacing the placeholder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailureDetachesAndRetainsPlaceholder()
    {
        const int Percent = 40;
        var source = new PendingSource();
        var cache = new CachedBitmap(source, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var progress = new DownloadProgressEventArgs(Percent);
        var failure = new ExceptionEventArgs(new InvalidOperationException());
        var failures = 0;
        var completions = 0;
        DownloadProgressEventArgs? received = null;
        ExceptionEventArgs? error = null;
        cache.DownloadProgress += (_, args) => received = args;
        cache.DownloadCompleted += (_, _) => completions++;
        cache.DownloadFailed += (_, args) =>
        {
            error = args;
            failures++;
        };
        source.RaiseDownloadProgress(progress);
        source.RaiseDownloadFailed(failure);
        source.RaiseDownloadFailed(failure);
        source.Complete();
        await Assert.That(received).IsSameReferenceAs(progress);
        await Assert.That(error).IsSameReferenceAs(failure);
        await Assert.That(failures).IsEqualTo(1);
        await Assert.That(completions).IsEqualTo(0);
        await Assert.That(cache.PixelWidth).IsEqualTo(1);
    }

    /// <summary>Publishes a placeholder and then a wider bitmap.</summary>
    private sealed class PendingSource : BitmapSource
    {
        /// <summary>Whether the download is active.</summary>
        private bool _pending = true;

        /// <summary>Initializes a new instance of the <see cref="PendingSource"/> class.</summary>
        internal PendingSource() => InitializeFrom(Pixels(1));

        /// <inheritdoc/>
        public override bool IsDownloading => _pending;

        /// <summary>Installs the final image and publishes completion.</summary>
        internal void Complete()
        {
            SetDeferredSnapshot(Pixels(DownloadedWidth));
            _pending = false;
            WritePostscript();
            RaiseDownloadCompleted();
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new PendingSource();

        /// <summary>Creates the pixels of a transparent row.</summary>
        /// <param name="width">The row width.</param>
        /// <returns>A transparent bitmap.</returns>
        private static BitmapSource Pixels(int width)
        {
            const int Dpi = 96;
            const int Channels = 4;
            int stride = width * Channels;
            return Create(width, 1, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[stride], stride);
        }
    }
}
