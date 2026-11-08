// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks source-frame snapshot publication when a mutable source changes.</summary>
public sealed class BitmapFrameLiveSourceTests
{
    /// <summary>A frozen frame observes published source changes from another thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenFramePublishesNotifiedSourceChanges()
    {
        const int Stride = 4;
        var source = new MutableSource();
        var frame = BitmapFrame.Create(source);
        frame.Freeze();
        source.Update(Convert.FromHexString("0A141EFF"));
        bool sourceFrozen = source.IsFrozen;
        byte[] actual = await Task.Run(() =>
        {
            byte[] pixels = new byte[Stride];
            frame.CopyPixels(pixels, Stride, 0);
            return pixels;
        });
        await Assert.That(sourceFrozen).IsFalse();
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo("0A141EFF");
    }

    /// <summary>A test source that publishes backing-snapshot changes on its owner thread.</summary>
    private sealed class MutableSource : BitmapSource
    {
        /// <summary>Initializes a new instance of the <see cref="MutableSource"/> class.</summary>
        internal MutableSource() => InitializeFrom(CreatePixel(Convert.FromHexString("010203FF")));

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
            const int Stride = 4;
            return Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Stride);
        }
    }
}
