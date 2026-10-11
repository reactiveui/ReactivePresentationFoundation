// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks the bitmap notification storage used by download implementations.</summary>
public sealed class BitmapDownloadNotificationTests
{
    /// <summary>A source reporting an active download cannot be frozen.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task DownloadingSourceCannotFreeze()
    {
        var source = new DownloadingBitmap();
        await Assert.That(source.CanFreeze).IsFalse();
    }

    /// <summary>Progress and failure notifications retain the sender and event arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NotificationsForwardTheirArguments()
    {
        const int Dpi = 96;
        const int Stride = 4;
        const int Progress = 37;
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[Stride], Stride);
        var progress = new DownloadProgressEventArgs(Progress);
        var failure = new ExceptionEventArgs(new InvalidOperationException());
        object? sender = null;
        DownloadProgressEventArgs? receivedProgress = null;
        ExceptionEventArgs? receivedFailure = null;
        ExceptionEventArgs? receivedDecodeFailure = null;
        source.DownloadProgress += (current, args) =>
        {
            sender = current;
            receivedProgress = args;
        };
        source.DownloadFailed += (_, args) => receivedFailure = args;
        source.DecodeFailed += (_, args) => receivedDecodeFailure = args;
        source.RaiseDownloadProgress(progress);
        source.RaiseDownloadFailed(failure);
        source.RaiseDecodeFailed(failure);
        await Assert.That(sender).IsSameReferenceAs(source);
        await Assert.That(receivedProgress).IsSameReferenceAs(progress);
        await Assert.That(receivedFailure).IsSameReferenceAs(failure);
        await Assert.That(receivedDecodeFailure).IsSameReferenceAs(failure);
    }

    /// <summary>Duplicate registrations invoke once and are independently removed from clones.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateSubscriptionsAndCloneAreIndependent()
    {
        const int Dpi = 96;
        const int Stride = 4;
        const int AfterClone = 2;
        const int AfterCloneRemoval = 3;
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[Stride], Stride);
        int calls = 0;
        EventHandler handler = (_, _) => calls++;
        source.DownloadCompleted += handler;
        source.DownloadCompleted += handler;
        var clone = source.Clone();
        source.DownloadCompleted -= handler;
        source.RaiseDownloadCompleted();
        await Assert.That(calls).IsEqualTo(1);
        source.DownloadCompleted -= handler;
        source.RaiseDownloadCompleted();
        await Assert.That(calls).IsEqualTo(1);
        clone.RaiseDownloadCompleted();
        await Assert.That(calls).IsEqualTo(AfterClone);
        clone.DownloadCompleted -= handler;
        clone.RaiseDownloadCompleted();
        await Assert.That(calls).IsEqualTo(AfterCloneRemoval);
        clone.DownloadCompleted -= handler;
        clone.RaiseDownloadCompleted();
        await Assert.That(calls).IsEqualTo(AfterCloneRemoval);
    }

    /// <summary>Exposes an active-download state to the base Freezable logic.</summary>
    private sealed class DownloadingBitmap : BitmapSource
    {
        /// <inheritdoc/>
        public override bool IsDownloading => true;

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new DownloadingBitmap();
    }
}
