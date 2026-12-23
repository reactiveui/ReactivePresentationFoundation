// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks that a CachedBitmap with BitmapCacheOption.None shows later changes of its source (CachedBitmap constructor).</summary>
public sealed class CachedBitmapLiveSourceTests
{
    /// <summary>The number of bytes of the pixel.</summary>
    private const int Stride = 4;

    /// <summary>The pixel that the source holds when the bitmap is cached.</summary>
    private const string Initial = "010203FF";

    /// <summary>The pixel that the source holds after the change.</summary>
    private const string Updated = "0A141EFF";

    /// <summary>A bitmap cached with the option None shows the pixels that its source has after the change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoneCacheOptionFollowsTheSource()
    {
        var source = new MutableSource();
        var cached = new CachedBitmap(source, BitmapCreateOptions.None, BitmapCacheOption.None);
        var before = Read(cached);
        source.Update(Convert.FromHexString(Updated));
        var after = Read(cached);

        await Assert.That(before).IsEqualTo(Initial);
        await Assert.That(after).IsEqualTo(Updated);
    }

    /// <summary>A bitmap cached with the option OnLoad keeps the pixels of the moment it was created.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnLoadCacheOptionKeepsASnapshot()
    {
        var source = new MutableSource();
        var cached = new CachedBitmap(source, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        source.Update(Convert.FromHexString(Updated));

        await Assert.That(Read(cached)).IsEqualTo(Initial);
    }

    /// <summary>Checks when a cache takes ownership of a writeable bitmap's pixels.</summary>
    /// <param name="mode">The cache policy.</param>
    /// <param name="first">The expected pixels on first read.</param>
    /// <param name="second">The expected pixels after a second write.</param>
    /// <param name="copy">The pixels seen by a clone made before the first change.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BitmapCacheOption.None, Updated, Initial, Updated)]
    [Arguments(BitmapCacheOption.OnDemand, Updated, Updated, Initial)]
    [Arguments(BitmapCacheOption.OnLoad, Initial, Initial, Initial)]
    public async Task WriteableSourceCachesAtFirstPixelRead(BitmapCacheOption mode, string first, string second, string copy)
    {
        const int Dpi = 96;
        var source = new WriteableBitmap(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null);
        var region = new Int32Rect(0, 0, 1, 1);
        var initial = Convert.FromHexString(Initial);
        source.WritePixels(region, initial, Stride, 0);
        var cache = new CachedBitmap(source, BitmapCreateOptions.None, mode);
        var clone = cache.Clone();
        var frozen = (CachedBitmap)cache.GetAsFrozen();
        await Assert.That(cache.PixelWidth).IsEqualTo(1);
        await Assert.That(cache.Format).IsEqualTo(PixelFormats.Bgra32);
        source.WritePixels(region, Convert.FromHexString(Updated), Stride, 0);
        await Assert.That(Read(cache)).IsEqualTo(first);
        await Assert.That(Read(clone)).IsEqualTo(copy);
        await Assert.That(Read(frozen)).IsEqualTo(copy);
        source.WritePixels(region, initial, Stride, 0);
        await Assert.That(Read(cache)).IsEqualTo(second);
    }

    /// <summary>A frozen bitmap cached with the option None is a snapshot of its frozen source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenSourceIsNotFollowed()
    {
        var source = new MutableSource();
        source.Freeze();
        var cached = new CachedBitmap(source, BitmapCreateOptions.None, BitmapCacheOption.None);

        await Assert.That(Read(cached)).IsEqualTo(Initial);
    }

    /// <summary>A clone of a bitmap that follows its source follows it too, and a frozen copy does not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneFollowsAndFrozenCopyDoesNot()
    {
        var source = new MutableSource();
        var cached = new CachedBitmap(source, BitmapCreateOptions.None, BitmapCacheOption.None);
        var clone = cached.Clone();
        var frozen = (CachedBitmap)cached.GetAsFrozen();
        source.Update(Convert.FromHexString(Updated));

        await Assert.That(Read(clone)).IsEqualTo(Updated);
        await Assert.That(Read(frozen)).IsEqualTo(Initial);
    }

    /// <summary>Reads the pixel of a bitmap.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The hexadecimal pixel bytes.</returns>
    private static string Read(BitmapSource bitmap)
    {
        var pixels = new byte[Stride];
        bitmap.CopyPixels(pixels, Stride, 0);
        return Convert.ToHexString(pixels);
    }

    /// <summary>A test source that publishes its changes on its owner thread.</summary>
    private sealed class MutableSource : BitmapSource
    {
        /// <summary>Initializes a new instance of the <see cref="MutableSource"/> class.</summary>
        internal MutableSource() => InitializeFrom(CreatePixel(Convert.FromHexString(Initial)));

        /// <summary>Replaces the source pixels and publishes a change notification.</summary>
        /// <param name="pixels">The replacement BGRA pixel.</param>
        internal void Update(byte[] pixels)
        {
            WritePreamble();
            SetDeferredSnapshot(CreatePixel(pixels));
            WritePostscript();
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new MutableSource();

        /// <summary>Creates a one-pixel snapshot.</summary>
        /// <param name="pixels">The BGRA pixel.</param>
        /// <returns>The snapshot.</returns>
        private static BitmapSource CreatePixel(byte[] pixels)
        {
            const int Dpi = 96;
            return Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Stride);
        }
    }
}
