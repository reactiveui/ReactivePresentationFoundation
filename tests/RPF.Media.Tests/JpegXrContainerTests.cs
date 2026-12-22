// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>
/// Checks what the public JPEG XR decoder reads from the container besides the pixels: the orientation of the image directory, the directory as
/// frame metadata, the embedded ICC profile and the images of the directories after the first. The files are written by the managed encoder and,
/// for metadata, profiles and extra images, given extra directory entries or directories by <see cref="JpegXrTestFile"/>.
/// </summary>
[NotInParallel]
public sealed class JpegXrContainerTests
{
    /// <summary>The width of the test image.</summary>
    private const int Width = 37;

    /// <summary>The height of the test image.</summary>
    private const int Height = 23;

    /// <summary>The width of the second image of a two-image file.</summary>
    private const int SecondWidth = 21;

    /// <summary>The height of the second image of a two-image file.</summary>
    private const int SecondHeight = 18;

    /// <summary>The horizontal resolution of the test image.</summary>
    private const double DpiX = 120;

    /// <summary>The vertical resolution of the test image.</summary>
    private const double DpiY = 72;

    /// <summary>The pixel format index of 24bppBGR.</summary>
    private const int Bgr24 = 0x0C;

    /// <summary>The pixel format index of BlackWhite.</summary>
    private const int BlackWhite = 0x05;

    /// <summary>The pixel format index of 64bppRGBA.</summary>
    private const int Rgba64 = 0x16;

    /// <summary>The first orientation that rotates the image.</summary>
    private const int FirstRotation = 4;

    /// <summary>The bit of an orientation that flips vertically.</summary>
    private const int FlipVerticalBit = 1;

    /// <summary>The bit of an orientation that flips horizontally.</summary>
    private const int FlipHorizontalBit = 2;

    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The tag of the orientation entry.</summary>
    private const ushort OrientationTag = 0xBC02;

    /// <summary>The tag of the image type entry, which decoders ignore.</summary>
    private const ushort ImageTypeTag = 0xBC04;

    /// <summary>The TIFF tag of the camera make.</summary>
    private const ushort MakeTag = 271;

    /// <summary>The TIFF tag of the XMP packet.</summary>
    private const ushort XmpTag = 700;

    /// <summary>The TIFF tag of the ICC profile.</summary>
    private const ushort IccTag = 34_675;

    /// <summary>The ASCII field type.</summary>
    private const ushort AsciiType = 2;

    /// <summary>The BYTE field type.</summary>
    private const ushort ByteType = 1;

    /// <summary>The UNDEFINED field type.</summary>
    private const ushort UndefinedType = 7;

    /// <summary>The size of the test ICC profile.</summary>
    private const int ProfileSize = 300;

    /// <summary>The offset of the ICC signature in the profile header.</summary>
    private const int SignatureOffset = 36;

    /// <summary>The camera make written into the directory.</summary>
    private const string Make = "RPF Camera";

    /// <summary>The metadata format name of JPEG XR files.</summary>
    private const string WmpFormat = "wmphoto";

    /// <summary>The number of frames of a file with two images.</summary>
    private const int TwoFrames = 2;

    /// <summary>The query of the image width entry of the directory.</summary>
    private const string WidthQuery = "/ifd/{ushort=48256}";

    /// <summary>The seed of the second test image.</summary>
    private const int SecondSeed = 91;

    /// <summary>The public decoder turns and flips the image as the orientation entry of the container says:
    /// a rotation turns it a quarter clockwise, then bit 0 flips it vertically and bit 1 horizontally; WPF 11 reports the stored X resolution on both axes after rotation.</summary>
    /// <param name="orientation">The orientation written into the codestream and the container.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(5)]
    [Arguments(6)]
    [Arguments(7)]
    public async Task PublicDecoderAppliesTheContainerOrientation(int orientation)
    {
        var (pixels, stride) = Pattern(Bgr24, Width, Height, 0);
        var file = JpegXrEncoder.Encode(pixels, stride, (Width, Height), Bgr24, new() { Lossless = true, Orientation = orientation, DpiX = DpiX, DpiY = DpiY });
        var frame = JpegXrDecoder.Decode(file);
        var rotated = orientation >= FirstRotation;
        var (expected, expectedWidth, expectedHeight) = Orient(pixels, Width, Height, PixelFormats.Bgr24.BitsPerPixel, orientation);

        await Assert.That(frame.PixelWidth).IsEqualTo(expectedWidth);
        await Assert.That(frame.PixelHeight).IsEqualTo(expectedHeight);
        await Assert.That(frame.DpiX).IsEqualTo(DpiX);
        await Assert.That(frame.DpiY).IsEqualTo(rotated ? DpiX : DpiY);
        await Assert.That(Convert.ToHexString(Pixels(frame))).IsEqualTo(Convert.ToHexString(expected));
    }

    /// <summary>The orientation also applies to packed one-bit pixels and to eight-byte pixels.</summary>
    /// <param name="format">The pixel format index.</param>
    /// <param name="orientation">The orientation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BlackWhite, 1)]
    [Arguments(BlackWhite, 2)]
    [Arguments(BlackWhite, 4)]
    [Arguments(BlackWhite, 7)]
    [Arguments(Rgba64, 3)]
    [Arguments(Rgba64, 5)]
    public async Task OrientationAppliesToPackedAndWidePixels(int format, int orientation)
    {
        var (pixels, stride) = Pattern(format, Width, Height, 0);
        var file = JpegXrEncoder.Encode(pixels, stride, (Width, Height), format, new() { Lossless = true, Orientation = orientation });
        var frame = JpegXrDecoder.Decode(file);
        var bits = frame.Format.BitsPerPixel;
        var (expected, expectedWidth, expectedHeight) = Orient(pixels, Width, Height, bits, orientation);

        await Assert.That(frame.PixelWidth).IsEqualTo(expectedWidth);
        await Assert.That(frame.PixelHeight).IsEqualTo(expectedHeight);
        await Assert.That(PixelValues(Pixels(frame), expectedWidth, expectedHeight, bits)).IsEqualTo(PixelValues(expected, expectedWidth, expectedHeight, bits));
    }

    /// <summary>The orientation in the codestream alone is ignored, as the reference glue code does to match the Windows Vista decoder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CodestreamOrientationWithoutAContainerEntryIsIgnored()
    {
        var (pixels, stride) = Pattern(Bgr24, Width, Height, 0);
        var file = JpegXrEncoder.Encode(pixels, stride, (Width, Height), Bgr24, new() { Lossless = true, Orientation = FirstRotation });
        JpegXrTestFile.RenameTag(file, OrientationTag, ImageTypeTag);
        var frame = JpegXrDecoder.Decode(file);

        await Assert.That(frame.PixelWidth).IsEqualTo(Width);
        await Assert.That(Convert.ToHexString(Pixels(frame))).IsEqualTo(Convert.ToHexString(pixels));
    }

    /// <summary>A frame saved by WmpBitmapEncoder with a quarter turn decodes through BitmapDecoder as the source turned a quarter clockwise.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncoderRotationDecodesAsATurnedImage()
    {
        var (pixels, stride) = Pattern(Bgr24, Width, Height, 0);
        var source = BitmapSource.Create(Width, Height, DpiX, DpiY, PixelFormats.Bgr24, null, pixels, stride);
        var encoder = new WmpBitmapEncoder { Lossless = true, Rotation = Rotation.Rotate90 };
        encoder.Frames.Add(BitmapFrame.Create(source));
        await using var stream = new MemoryStream();
        encoder.Save(stream);
        BitmapSource? frame = null;
        BitmapMetadataTestImages.WithDecoder(stream.ToArray(), 1, decoder => frame = decoder.Frames[0]);
        var (expected, _, _) = Orient(pixels, Width, Height, PixelFormats.Bgr24.BitsPerPixel, FirstRotation);

        await Assert.That(frame!.PixelWidth).IsEqualTo(Height);
        await Assert.That(frame.PixelHeight).IsEqualTo(Width);
        await Assert.That(frame.DpiX).IsEqualTo(DpiX);
        await Assert.That(frame.DpiY).IsEqualTo(DpiX);
        await Assert.That(Convert.ToHexString(Pixels(frame))).IsEqualTo(Convert.ToHexString(expected));
    }

    /// <summary>The frame metadata is the image directory under <c>/ifd</c> of a read-only <c>wmphoto</c> reader, with its XMP packet as a block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameMetadataIsTheImageDirectory()
    {
        var xmp = Encoding.UTF8.GetBytes(BitmapMetadataTestImages.Xmp("<dc:title><rdf:Alt><rdf:li xml:lang='x-default'>Lake</rdf:li></rdf:Alt></dc:title>"));
        var file = JpegXrTestFile.WithEntries(
            Encode(Width, Height, 0),
            (MakeTag, AsciiType, [.. "RPF Camera"u8, 0]),
            (XmpTag, ByteType, xmp));
        var metadata = BitmapMetadataTestImages.FirstFrameMetadata(file);

        await Assert.That(metadata.Format).IsEqualTo(WmpFormat);
        await Assert.That(metadata.Location).IsEqualTo("/");
        await Assert.That(metadata.IsReadOnly).IsTrue();
        await Assert.That(metadata.GetQuery("/ifd/{ushort=271}")).IsEqualTo((object)Make);
        await Assert.That(metadata.GetQuery(WidthQuery)).IsEqualTo((object)(uint)Width);
        await Assert.That(metadata.ContainsQuery("/ifd/xmp")).IsTrue();
        await Assert.That(metadata.GetQuery("/ifd/xmp") is BitmapMetadata { Format: "xmp" }).IsTrue();
    }

    /// <summary>A file without descriptive entries still has the directory of the image as metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainFileHasDirectoryMetadata()
    {
        var metadata = BitmapMetadataTestImages.FirstFrameMetadata(Encode(Width, Height, 0));

        await Assert.That(metadata.Format).IsEqualTo(WmpFormat);
        await Assert.That(metadata.GetQuery(WidthQuery)).IsEqualTo((object)(uint)Width);
        await Assert.That(metadata.ContainsQuery("/ifd/{ushort=271}")).IsFalse();
    }

    /// <summary>The ICC profile of the directory is the color context of the frame; the decoder has none, as the Windows decoder table says.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddedProfileIsTheFrameColorContext()
    {
        var file = JpegXrTestFile.WithEntries(Encode(Width, Height, 0), (IccTag, UndefinedType, Profile()));
        int? frameContexts = null;
        var decoderContexts = new object();
        int? plainContexts = 0;
        BitmapMetadataTestImages.WithDecoder(file, 1, decoder =>
        {
            frameContexts = decoder.Frames[0].ColorContexts?.Count;
            decoderContexts = decoder.ColorContexts!;
        });
        BitmapMetadataTestImages.WithDecoder(Encode(Width, Height, 0), 1, decoder => plainContexts = decoder.Frames[0].ColorContexts?.Count);

        await Assert.That(frameContexts).IsEqualTo(1);
        await Assert.That(decoderContexts).IsNull();
        await Assert.That(plainContexts).IsNull();
    }

    /// <summary>Each directory of the chain is a frame with its own image and metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectoriesAfterTheFirstAreFrames()
    {
        var second = Encode(SecondWidth, SecondHeight, SecondSeed);
        var file = JpegXrTestFile.WithSecondImage(Encode(Width, Height, 0), second);
        var count = 0;
        BitmapSource? frame = null;
        object? width = null;
        BitmapMetadataTestImages.WithDecoder(file, 1, decoder =>
        {
            count = decoder.Frames.Count;
            frame = decoder.Frames[1];
            width = ((BitmapMetadata)decoder.Frames[1].Metadata!).GetQuery(WidthQuery);
        });
        var alone = JpegXrDecoder.Decode(second);

        await Assert.That(count).IsEqualTo(TwoFrames);
        await Assert.That(frame!.PixelWidth).IsEqualTo(SecondWidth);
        await Assert.That(frame.PixelHeight).IsEqualTo(SecondHeight);
        await Assert.That(width).IsEqualTo((object)(uint)SecondWidth);
        await Assert.That(Convert.ToHexString(Pixels(frame))).IsEqualTo(Convert.ToHexString(Pixels(alone)));
    }

    /// <summary>The codec information of the decoder gives the MIME type that the Windows documentation lists for HD Photo.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CodecInformationHasTheDocumentedMimeType()
    {
        string? mime = null;
        string? extensions = null;
        BitmapMetadataTestImages.WithDecoder(Encode(Width, Height, 0), 1, decoder =>
        {
            mime = decoder.CodecInfo.MimeTypes;
            extensions = decoder.CodecInfo.FileExtensions;
        });

        await Assert.That(mime).IsEqualTo("image/vnd.ms-photo");
        await Assert.That(extensions).IsEqualTo(".wdp,.jxr");
    }

    /// <summary>The WIC short name of the HD Photo container is accepted by the metadata constructor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataConstructorAcceptsTheWmphotoShortName()
    {
        var metadata = new BitmapMetadata(WmpFormat);

        await Assert.That(metadata.Format).IsEqualTo(WmpFormat);
        await Assert.That(metadata.Location).IsEqualTo("/");
    }

    /// <summary>Encodes a lossless BGR24 pattern.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="seed">The seed of the pattern.</param>
    /// <returns>The file.</returns>
    internal static byte[] Encode(int width, int height, int seed)
    {
        var (pixels, stride) = Pattern(Bgr24, width, height, seed);
        return JpegXrEncoder.Encode(pixels, stride, (width, height), Bgr24, new() { Lossless = true, DpiX = DpiX, DpiY = DpiY });
    }

    /// <summary>Builds a minimal valid ICC profile: a 128-byte header and an empty tag table, padded to the test size.</summary>
    /// <returns>The profile.</returns>
    private static byte[] Profile()
    {
        var profile = new byte[ProfileSize];
        BinaryPrimitives.WriteUInt32BigEndian(profile, ProfileSize);
        "acsp"u8.CopyTo(profile.AsSpan(SignatureOffset));
        return profile;
    }

    /// <summary>Builds a pattern of pixels in a container format.</summary>
    /// <param name="format">The pixel format index.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="seed">The seed of the pattern.</param>
    /// <returns>The tightly packed pixels and their stride.</returns>
    private static (byte[] Pixels, int Stride) Pattern(int format, int width, int height, int seed)
    {
        const int ColumnStep = 7;
        const int RowStep = 13;
        var stride = JpegXrPixelFormats.Get(format).RowSize(width);
        var pixels = new byte[stride * height];
        for (var y = 0; y < height; y++)
        {
            for (var j = 0; j < stride; j++)
            {
                pixels[(y * stride) + j] = (byte)((j * ColumnStep) + (y * RowStep) + ((j * y) >> 2) + seed);
            }
        }

        if (format == BlackWhite)
        {
            ClearPadding(pixels, width, height, stride);
        }

        return (pixels, stride);
    }

    /// <summary>Clears the bits after the last pixel of each row of a one-bit image.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="stride">The stride.</param>
    private static void ClearPadding(byte[] pixels, int width, int height, int stride)
    {
        var used = width % BitsPerByte;
        if (used == 0)
        {
            return;
        }

        var mask = (byte)(0xFF << (BitsPerByte - used));
        for (var y = 0; y < height; y++)
        {
            pixels[(y * stride) + stride - 1] &= mask;
        }
    }

    /// <summary>Applies a JPEG XR orientation by its definition: a quarter turn clockwise when bit 2 is set, then a vertical flip for bit 0 and a horizontal flip for bit 1.</summary>
    /// <param name="pixels">The tightly packed pixels.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="bits">The bits per pixel.</param>
    /// <param name="orientation">The orientation.</param>
    /// <returns>The tightly packed result and its size.</returns>
    private static (byte[] Pixels, int Width, int Height) Orient(byte[] pixels, int width, int height, int bits, int orientation)
    {
        var rotate = orientation >= FirstRotation;
        var outWidth = rotate ? height : width;
        var outHeight = rotate ? width : height;
        var inStride = RowBytes(width, bits);
        var outStride = RowBytes(outWidth, bits);
        var result = new byte[outStride * outHeight];
        for (var y = 0; y < outHeight; y++)
        {
            for (var x = 0; x < outWidth; x++)
            {
                var tx = (orientation & FlipHorizontalBit) != 0 ? outWidth - 1 - x : x;
                var ty = (orientation & FlipVerticalBit) != 0 ? outHeight - 1 - y : y;
                var (sx, sy) = rotate ? (ty, height - 1 - tx) : (tx, ty);
                CopyPixel((pixels, inStride), (sx, sy), (result, outStride), (x, y), bits);
            }
        }

        return (result, outWidth, outHeight);
    }

    /// <summary>Copies one pixel between two packed images.</summary>
    /// <param name="source">The source pixels and stride.</param>
    /// <param name="from">The source column and row.</param>
    /// <param name="target">The target pixels and stride.</param>
    /// <param name="to">The target column and row.</param>
    /// <param name="bits">The bits per pixel.</param>
    private static void CopyPixel((byte[] Pixels, int Stride) source, (int X, int Y) from, (byte[] Pixels, int Stride) target, (int X, int Y) to, int bits)
    {
        if (bits == 1)
        {
            var bit = (source.Pixels[(from.Y * source.Stride) + (from.X / BitsPerByte)] >> (BitsPerByte - 1 - (from.X % BitsPerByte))) & 1;
            target.Pixels[(to.Y * target.Stride) + (to.X / BitsPerByte)] |= (byte)(bit << (BitsPerByte - 1 - (to.X % BitsPerByte)));
            return;
        }

        var size = bits / BitsPerByte;
        source.Pixels.AsSpan((from.Y * source.Stride) + (from.X * size), size).CopyTo(target.Pixels.AsSpan((to.Y * target.Stride) + (to.X * size), size));
    }

    /// <summary>Lists the value of every pixel, ignoring row padding.</summary>
    /// <param name="pixels">The tightly packed pixels.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="bits">The bits per pixel.</param>
    /// <returns>The pixel values as text.</returns>
    private static string PixelValues(byte[] pixels, int width, int height, int bits)
    {
        var stride = RowBytes(width, bits);
        var text = new StringBuilder();
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var one = new byte[Math.Max(1, bits / BitsPerByte)];
                CopyPixel((pixels, stride), (x, y), (one, one.Length), (0, 0), bits);
                _ = text.Append(Convert.ToHexString(one));
            }

            _ = text.Append('|');
        }

        return text.ToString();
    }

    /// <summary>Returns the length of a tightly packed row.</summary>
    /// <param name="width">The width.</param>
    /// <param name="bits">The bits per pixel.</param>
    /// <returns>The length in bytes.</returns>
    private static int RowBytes(int width, int bits) => ((width * bits) + BitsPerByte - 1) / BitsPerByte;

    /// <summary>Copies the pixels of a bitmap with a tightly packed stride.</summary>
    /// <param name="source">The bitmap.</param>
    /// <returns>The pixels.</returns>
    private static byte[] Pixels(BitmapSource source)
    {
        var stride = RowBytes(source.PixelWidth, source.Format.BitsPerPixel);
        var pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);
        if (source.Format == PixelFormats.BlackWhite)
        {
            ClearPadding(pixels, source.PixelWidth, source.PixelHeight, stride);
        }

        return pixels;
    }
}
