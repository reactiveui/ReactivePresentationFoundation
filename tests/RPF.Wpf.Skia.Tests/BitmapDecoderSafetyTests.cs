// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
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
}
