// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks an early public subscriber cannot make older retirement dispose a reentrant copied image.</summary>
public sealed class ViewportEarlyRetirementRenderingTests
{
    /// <summary>The number of public callbacks that must run despite their failures.</summary>
    private const int ExpectedCallbacks = 2;

    /// <summary>Retains a genuinely copied newer Skia image while preserving callback order, sender and first failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EarlyThrowingSubscriberKeepsNewerCopiedImage()
    {
        var visual = ViewportRasterFixture.Visual();
        var source = ViewportRasterFixture.Source(visual);
        var primary = new InvalidOperationException("early retirement callback after reentrant image copy");
        using var first = new ViewportTestLease(new(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension, static () => { }));
        using var second = new ViewportTestLease(new(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension, static () => { }));
        ViewportImageCache? cache = null;
        var copiedImage = new CopiedImageObservation();
        var callbacks = 0;
        var senderMatched = false;
        var identityMatched = false;
        var retirementRevision = 0UL;
        var newRevision = 0UL;
        source.TargetRetired += (sender, args) =>
        {
            callbacks++;
            senderMatched = ReferenceEquals(sender, source);
            identityMatched = args.SourceId == source.SourceId;
            retirementRevision = args.TargetRevision;
            var request = source.Prepare(1, 1)!;
            newRevision = request.TargetRevision;
            copiedImage.Record(cache!.GetImage(second, request.TargetRevision));
            throw primary;
        };
        cache = ViewportImageCache.Create(source);
        using var cacheOwner = cache;
        source.TargetRetired += (_, _) =>
        {
            callbacks++;
            throw new InvalidOperationException("later retirement callback");
        };
        var original = cache.GetImage(first, source.Prepare(1, 1)!.TargetRevision);
        Exception? caught = null;
        try
        {
            ViewportRendering.RetireTarget(source);
        }
        catch (InvalidOperationException error)
        {
            caught = error;
        }

        var oldDisposed = original.Handle == IntPtr.Zero;
        var newerRetained = copiedImage.IsRetained;
        cache.Dispose();
        var newerDisposedOnOwnerClose = copiedImage.IsDisposed;
        await Assert.That(senderMatched).IsTrue();
        await Assert.That(identityMatched).IsTrue();
        await Assert.That(newRevision > retirementRevision).IsTrue();
        await Assert.That(callbacks).IsEqualTo(ExpectedCallbacks);
        await Assert.That(ReferenceEquals(caught, primary)).IsTrue();
        await Assert.That(oldDisposed).IsTrue();
        await Assert.That(newerRetained).IsTrue();
        await Assert.That(newerDisposedOnOwnerClose).IsTrue();
    }

    /// <summary>Records the actual copied image produced only by the real retirement callback.</summary>
    private sealed class CopiedImageObservation
    {
        /// <summary>The actual image assigned by the callback.</summary>
        private SKImage? _image;

        /// <summary>Gets whether the callback produced an image whose native handle is still retained.</summary>
        internal bool IsRetained => _image is not null && _image.Handle != IntPtr.Zero;

        /// <summary>Gets whether the callback produced an image whose native handle has been disposed.</summary>
        internal bool IsDisposed => _image is not null && _image.Handle == IntPtr.Zero;

        /// <summary>Records the actual cache-created image without taking ownership from the cache.</summary>
        /// <param name="image">The image created by the real reentrant retirement callback.</param>
        internal void Record(SKImage image) => _image = image;
    }
}
