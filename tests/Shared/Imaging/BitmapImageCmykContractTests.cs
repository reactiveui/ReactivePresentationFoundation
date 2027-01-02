// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Security.Cryptography;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks URI cache reuse against Windows WPF with TIFF and JPEG XR ink samples.</summary>
[NotInParallel]
public sealed class BitmapImageCmykContractTests
{
    /// <summary>Changing the pixel-format preference alone reuses the first image until the cache is bypassed.</summary>
    /// <param name="file">The encoded CMYK image.</param>
    /// <param name="preserve">Whether to request ink samples first.</param>
    /// <returns>The asynchronous checks.</returns>
    [Test]
    [Arguments("cmyk-lzw.tiff", false)]
    [Arguments("cmyk-lzw.tiff", true)]
    [Arguments("fmt17.jxr", false)]
    [Arguments("fmt17.jxr", true)]
    public async Task ReopenUsesCachedFormat(string file, bool preserve)
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var uri = new Uri(Path.Combine(AppContext.BaseDirectory, "TiffFixtures", file));
        var first = Read(uri, preserve, BitmapCreateOptions.IgnoreImageCache);
        var cached = Read(uri, !preserve, BitmapCreateOptions.None);
        var refreshed = Read(uri, !preserve, BitmapCreateOptions.IgnoreImageCache);
        var reopened = Read(uri, preserve, BitmapCreateOptions.None);
        await Assert.That(first.Format).IsEqualTo(preserve ? PixelFormats.Cmyk32 : PixelFormats.Bgr32);
        await Assert.That(cached.Format).IsEqualTo(first.Format);
        await Assert.That(refreshed.Format).IsEqualTo(preserve ? PixelFormats.Bgr32 : PixelFormats.Cmyk32);
        await Assert.That(reopened.Format).IsEqualTo(refreshed.Format);
        await Assert.That(Digest(cached)).IsEqualTo(Digest(first));
        await Assert.That(Digest(reopened)).IsEqualTo(Digest(refreshed));

        var original = preserve ? first : refreshed;
        var display = preserve ? refreshed : first;
        var tiff = file == "cmyk-lzw.tiff";
        await Assert.That(Digest(original)).IsEqualTo(tiff
            ? "EC01B693A6A7E3CE4259020EDFCD499B8D3B486C3252924D83AB30B8304F61E1"
            : "2A50E5AF8306054D6B2E68E11D3D5B37851ED0630D65E3E9876F1A2C964ABC1F");
        if (OperatingSystem.IsWindows())
        {
            await Assert.That(Digest(display)).IsEqualTo(tiff
                ? "168D46B384A272E4615B20F6B19317AD837A14F98EFA0FAFD0BBBD82B35906AD"
                : "FBC98B9FD30E6B749803E726627FF47A59449A7ECD5B1A923228815E125D71D5");
        }
    }

    /// <summary>Opens the fixture with an explicit cache policy.</summary>
    /// <param name="uri">Fixture location.</param>
    /// <param name="preserve">Whether to request the original format.</param>
    /// <param name="options">Additional creation flags.</param>
    /// <returns>The decoded image.</returns>
    private static BitmapImage Read(Uri uri, bool preserve, BitmapCreateOptions options)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = uri;
        image.CreateOptions = preserve ? options | BitmapCreateOptions.PreservePixelFormat : options;
        image.EndInit();
        return image;
    }

    /// <summary>Hashes all rows, including the padding byte of each display pixel.</summary>
    /// <param name="image">A four-byte source.</param>
    /// <returns>The SHA-256 digest of the decoded pixels.</returns>
    private static string Digest(BitmapSource image)
    {
        const int PixelBytes = 4;
        int stride = image.PixelWidth * PixelBytes;
        var pixels = new byte[image.PixelHeight * stride];
        image.CopyPixels(pixels, stride, 0);
        return Convert.ToHexString(SHA256.HashData(pixels));
    }
}
