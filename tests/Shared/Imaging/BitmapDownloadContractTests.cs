// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks the bitmap download event surface against WPF.</summary>
public sealed class BitmapDownloadContractTests
{
    /// <summary>Checks the default state and null event handlers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalBitmapReportsNoDownloadAndRejectsNullHandlers()
    {
        var bitmap = CreateBitmap();
        await Assert.That(bitmap.IsDownloading).IsFalse();
        await Assert.That(() => bitmap.DownloadCompleted += null!).Throws<ArgumentNullException>();
        await Assert.That(() => bitmap.DownloadCompleted -= null!).Throws<ArgumentNullException>();
        await Assert.That(() => bitmap.DownloadProgress += null!).Throws<ArgumentNullException>();
        await Assert.That(() => bitmap.DownloadProgress -= null!).Throws<ArgumentNullException>();
        await Assert.That(() => bitmap.DownloadFailed += null!).Throws<ArgumentNullException>();
        await Assert.That(() => bitmap.DownloadFailed -= null!).Throws<ArgumentNullException>();
        await Assert.That(() => bitmap.DecodeFailed += null!).Throws<ArgumentNullException>();
        await Assert.That(() => bitmap.DecodeFailed -= null!).Throws<ArgumentNullException>();
    }

    /// <summary>Checks Freezable write access for all four events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenBitmapRejectsSubscriptionChanges()
    {
        var bitmap = CreateBitmap();
        EventHandler completed = static (_, _) => { };
        EventHandler<DownloadProgressEventArgs> progress = static (_, _) => { };
        EventHandler<ExceptionEventArgs> failed = static (_, _) => { };
        bitmap.Freeze();
        await Assert.That(bitmap.IsDownloading).IsFalse();
        await Assert.That(() => bitmap.DownloadCompleted += completed).Throws<InvalidOperationException>();
        await Assert.That(() => bitmap.DownloadCompleted -= completed).Throws<InvalidOperationException>();
        await Assert.That(() => bitmap.DownloadProgress += progress).Throws<InvalidOperationException>();
        await Assert.That(() => bitmap.DownloadProgress -= progress).Throws<InvalidOperationException>();
        await Assert.That(() => bitmap.DownloadFailed += failed).Throws<InvalidOperationException>();
        await Assert.That(() => bitmap.DownloadFailed -= failed).Throws<InvalidOperationException>();
        await Assert.That(() => bitmap.DecodeFailed += failed).Throws<InvalidOperationException>();
        await Assert.That(() => bitmap.DecodeFailed -= failed).Throws<InvalidOperationException>();
    }

    /// <summary>Creates a one-pixel source.</summary>
    /// <returns>The bitmap.</returns>
    private static BitmapSource CreateBitmap()
    {
        const int Dpi = 96;
        const int Stride = 4;
        return BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[Stride], Stride);
    }
}
