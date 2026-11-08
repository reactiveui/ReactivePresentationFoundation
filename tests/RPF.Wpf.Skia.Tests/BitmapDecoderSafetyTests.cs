// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks bounded decoder source buffering.</summary>
[NotInParallel]
public sealed class BitmapDecoderSafetyTests
{
    /// <summary>Oversized encoded streams are rejected before decoding, even when creation is delayed.</summary>
    /// <param name="options">The requested creation options.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BitmapCreateOptions.None)]
    [Arguments(BitmapCreateOptions.DelayCreation)]
    public async Task OversizedStreamIsRejectedAndLeftOpen(BitmapCreateOptions options)
    {
        const int TooLarge = (32 * 1024 * 1024) + 1;
        ImageServices.Decoder = new SkiaImageDecoder();
        await using var stream = new MemoryStream(new byte[TooLarge]);
        await Assert.That(() => BitmapDecoder.Create(stream, options, BitmapCacheOption.Default)).ThrowsExactly<FormatException>();
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Package parts use the same limit before the decoder buffers their contents.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OversizedPackagePartIsRejected()
    {
        const int TooLarge = (32 * 1024 * 1024) + 1;
        ImageServices.Decoder = new SkiaImageDecoder();
        var packageUri = new Uri($"http://example.test/{Guid.NewGuid():N}.zip");
        var partUri = new Uri("/large.bmp", UriKind.Relative);
        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        var part = package.CreatePart(partUri, "image/bmp", CompressionOption.Maximum);
        await using (var stream = part.GetStream(FileMode.Create, FileAccess.Write))
        {
            stream.Write(new byte[TooLarge]);
        }

        PackageStore.AddPackage(packageUri, package);
        try
        {
            var imageUri = PackUriHelper.Create(packageUri, partUri);
            await Assert.That(() => BitmapDecoder.Create(imageUri, BitmapCreateOptions.None, BitmapCacheOption.Default)).ThrowsExactly<FormatException>();
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }
}
