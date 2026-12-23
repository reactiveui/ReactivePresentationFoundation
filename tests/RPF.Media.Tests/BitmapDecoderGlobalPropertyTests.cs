// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>
/// Checks the global properties of the built-in decoders against the "Creating a Bitmap Decoder" table of the WIC documentation: no built-in decoder has a
/// global thumbnail or color contexts, only the HD Photo decoder has a preview, and only GIF has container metadata and a global palette.
/// </summary>
[NotInParallel]
public sealed class BitmapDecoderGlobalPropertyTests
{
    /// <summary>The first bytes of an icon file with no entries.</summary>
    private static readonly byte[] IconBytes = [0x00, 0x00, 0x01, 0x00, 0x00, 0x00];

    /// <summary>A JPEG decoder has no global metadata, palette, preview, thumbnail or color contexts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegDecoderHasNoGlobalProperties()
    {
        var found = Read(BitmapMetadataTestImages.Jpeg(BitmapMetadataTestImages.JfifSegment()));

        await Assert.That(found.Metadata).IsNull();
        await Assert.That(found.Palette).IsNull();
        await Assert.That(found.Preview).IsNull();
        await Assert.That(found.Thumbnail).IsNull();
        await Assert.That(found.ColorContexts).IsNull();
    }

    /// <summary>A TIFF decoder has no global metadata, palette, preview, thumbnail or color contexts, in both byte orders.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffDecoderHasNoGlobalProperties()
    {
        foreach (var bigEndian in new[] { false, true })
        {
            var found = Read(BitmapMetadataTestImages.Tiff(bigEndian, new BitmapMetadataTestIfd().Add("271 ascii maker")));

            await Assert.That(found.Metadata).IsNull();
            await Assert.That(found.Palette).IsNull();
            await Assert.That(found.Preview).IsNull();
            await Assert.That(found.Thumbnail).IsNull();
            await Assert.That(found.ColorContexts).IsNull();
        }
    }

    /// <summary>
    /// The JPEG XR decoder has no global metadata, palette, thumbnail or color contexts; its preview is the decoded image, which is not verified
    /// against the Windows codec.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WmpDecoderReportsWhatTheTableDocuments()
    {
        GlobalProperties found = default;
        var frameWidth = 0;
        BitmapMetadataTestImages.WithDecoder(JpegXrDecoderTests.Fixture("fmt0"), 1, decoder =>
        {
            found = new(decoder.Metadata, decoder.Palette, decoder.Preview, decoder.Thumbnail, decoder.ColorContexts);
            frameWidth = decoder.Frames[0].PixelWidth;
        });

        await Assert.That(found.Metadata).IsNull();
        await Assert.That(found.Palette).IsNull();
        await Assert.That(found.Thumbnail).IsNull();
        await Assert.That(found.ColorContexts).IsNull();
        await Assert.That(found.Preview).IsNotNull();
        await Assert.That(((BitmapSource)found.Preview!).PixelWidth).IsEqualTo(frameWidth);
    }

    /// <summary>The codec information of the JPEG, TIFF and ICO decoders lists the MIME types of the codec documentation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CodecInfoListsTheDocumentedMimeTypes()
    {
        var jpeg = new JpegBitmapEncoder().CodecInfo.MimeTypes;
        var tiff = new TiffBitmapEncoder().CodecInfo.MimeTypes;
        var icon = ReadCodecMimeTypes(IconBytes);

        await Assert.That(jpeg).IsEqualTo("image/jpeg,image/jpe,image/jpg");
        await Assert.That(tiff).IsEqualTo("image/tiff,image/tif");
        await Assert.That(icon).IsEqualTo("image/ico,image/x-icon");
    }

    /// <summary>The codec descriptor survives its decoder and publishes installed Windows metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecoderCodecInfoRetainsInstalledMetadata()
    {
        BitmapCodecInfo? info = null;
        BitmapMetadataTestImages.WithDecoder(IconBytes, 1, decoder => info = decoder.CodecInfo);
        await Assert.That(info).IsNotNull();
        await Assert.That(info!.Author).IsEqualTo("Microsoft");
        await Assert.That(info.ContainerFormat).IsEqualTo(new("a3a860c4-338f-4c17-919a-fba4b5628f21"));
        await Assert.That(info.MimeTypes).IsEqualTo("image/ico,image/x-icon");
        await Assert.That(info.DeviceManufacturer).IsEqualTo(string.Empty);
        await Assert.That(info.DeviceModels).IsEqualTo(string.Empty);
        await Assert.That(info.FriendlyName).IsEqualTo("ICO Decoder");
        await Assert.That(info.Version.Major).IsGreaterThanOrEqualTo(1);
        await Assert.That(info.SupportsAnimation).IsFalse();
    }

    /// <summary>Reads the global properties of a decoder.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>The values of the properties.</returns>
    private static GlobalProperties Read(byte[] bytes)
    {
        GlobalProperties found = default;
        BitmapMetadataTestImages.WithDecoder(bytes, 1, decoder => found = new(decoder.Metadata, decoder.Palette, decoder.Preview, decoder.Thumbnail, decoder.ColorContexts));
        return found;
    }

    /// <summary>Reads the MIME types of the codec of a decoder.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>The MIME types.</returns>
    private static string ReadCodecMimeTypes(byte[] bytes)
    {
        var mimeTypes = string.Empty;
        BitmapMetadataTestImages.WithDecoder(bytes, 1, decoder => mimeTypes = decoder.CodecInfo.MimeTypes);
        return mimeTypes;
    }

    /// <summary>The values of the global properties of a decoder.</summary>
    /// <param name="Metadata">The container metadata.</param>
    /// <param name="Palette">The global palette.</param>
    /// <param name="Preview">The global preview.</param>
    /// <param name="Thumbnail">The global thumbnail.</param>
    /// <param name="ColorContexts">The color contexts.</param>
    private readonly record struct GlobalProperties(object? Metadata, object? Palette, object? Preview, object? Thumbnail, object? ColorContexts);
}
