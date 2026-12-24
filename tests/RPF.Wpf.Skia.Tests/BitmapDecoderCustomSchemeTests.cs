// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Net;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks registered custom image URI request prefixes.</summary>
[NotInParallel]
public sealed class BitmapDecoderCustomSchemeTests
{
    /// <summary>Both decoder entry points use registered custom request factories.</summary>
    /// <param name="specific">Whether to use the format-specific constructor.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RegisteredSchemeDecodes(bool specific)
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        var packageUri = new Uri($"http://example.test/{Guid.NewGuid():N}.zip");
        var partUri = new Uri("/image.png", UriKind.Relative);
        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        var part = package.CreatePart(partUri, "image/png", CompressionOption.Maximum);
        await using (var stream = part.GetStream(FileMode.Create, FileAccess.Write))
        {
            stream.Write(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII="));
        }

        PackageStore.AddPackage(packageUri, package);
        try
        {
            var scheme = $"rpfimage{Guid.NewGuid():N}";
            var creator = new Creator(PackUriHelper.Create(packageUri, partUri));
            await Assert.That(WebRequest.RegisterPrefix($"{scheme}:", creator)).IsTrue();
            var decoder = Create(new($"{scheme}://host/image.png"), specific);
            await Assert.That(decoder.Frames.Count).IsEqualTo(1);
            await Assert.That(decoder.Frames[0].PixelWidth).IsEqualTo(1);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Unregistered schemes retain the framework request failure.</summary>
    /// <param name="specific">Whether to use the format-specific constructor.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnregisteredSchemeThrows(bool specific)
    {
        var uri = new Uri($"rpfmissing{Guid.NewGuid():N}://host/image.png");
        await Assert.That(() => Create(uri, specific)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Opens the given image with one of the public URI entry points.</summary>
    /// <param name="uri">The image URI.</param>
    /// <param name="specific">Whether to use the PNG decoder.</param>
    /// <returns>The decoder.</returns>
    private static BitmapDecoder Create(Uri uri, bool specific) => specific
        ? new PngBitmapDecoder(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)
        : BitmapDecoder.Create(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

    /// <summary>Routes registered requests to an in-memory package.</summary>
    /// <param name="source">The packaged image URI.</param>
    private sealed class Creator(Uri source) : IWebRequestCreate
    {
        /// <inheritdoc/>
        public WebRequest Create(Uri uri) => ((IWebRequestCreate)new PackWebRequestFactory()).Create(source);
    }
}
