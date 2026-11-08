// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;
using RPF.Presentation;

namespace RPF.Media.Tests;

/// <summary>Tests independently owned raw BGRA bitmap snapshots.</summary>
public sealed class BgraBitmapSnapshotTests
{
    /// <summary>The PNG file signature.</summary>
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];

    /// <summary>Verifies cloning, ownership and encoded PNG output.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SnapshotAndCloneOwnPixels()
    {
        const int Dpi = 96;
        const byte ExpectedSecondChannel = 2;
        byte[] original = [1, 2, 3, 4];
        var bitmap = BitmapSource.CreateBgra32(original, 1, 1, Dpi, Dpi);
        original[0] = 0;
        var clone = (BitmapSource)bitmap.Clone();
        clone.Freeze();
        var raw = (IBgraBitmapPixels)clone;
        byte[] copied = new byte[4];
        raw.CopyBgra32Pixels(copied);
        await Assert.That(raw.HasBgra32Pixels).IsTrue();
        await Assert.That(copied[0]).IsEqualTo((byte)1);
        await Assert.That(copied[1]).IsEqualTo(ExpectedSecondChannel);
        var encoded = clone.GetEncodedBytes();
        await Assert.That(encoded.AsSpan().StartsWith(PngSignature)).IsTrue();
        encoded[0] = 0;
        await Assert.That(clone.GetEncodedBytes().AsSpan().StartsWith(PngSignature)).IsTrue();
    }

    /// <summary>Rejects mismatched buffers and overflow before accepting a snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectInvalidPixels()
    {
        const int Dpi = 96;
        const int Width = 2;
        byte[] incomplete = new byte[4];
        await Assert.That(() => BitmapSource.CreateBgra32(incomplete, Width, 1, Dpi, Dpi)).Throws<ArgumentException>();
        await Assert.That(static () => BitmapSource.CreateBgra32([], int.MaxValue, Width, Dpi, Dpi)).Throws<OverflowException>();
    }

    /// <summary>Cached bitmap cloning retains a raw pixel snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CachedBitmapRetainsRawPixels()
    {
        const int Dpi = 96;
        byte[] original = [1, 2, 3, 4];
        var bitmap = BitmapSource.CreateBgra32(original, 1, 1, Dpi, Dpi);
        var cache = new CachedBitmap(bitmap, BitmapCreateOptions.None, BitmapCacheOption.Default).Clone();
        byte[] copied = new byte[4];
        ((IBgraBitmapPixels)cache).CopyBgra32Pixels(copied);
        await Assert.That(copied.SequenceEqual(original)).IsTrue();
    }
}
