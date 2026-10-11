// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.ImageHeaderTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks that a BitmapImage reads the size, resolution and format of GIF, TIFF, icon and JPEG images from their headers (BitmapImage.EndInit, BitmapImage.FinalizeCreation).</summary>
[NotInParallel]
public sealed class BitmapImageContainerHeaderTests
{
    /// <summary>The width of the first image of the test GIF.</summary>
    private const int ImageWidth = 7;

    /// <summary>The height of the first image of the test GIF.</summary>
    private const int ImageHeight = 5;

    /// <summary>The pixel aspect ratio that gives a horizontal resolution of 192.</summary>
    private const int DoubleDensityAspect = 17;

    /// <summary>The expected horizontal resolution of the test GIF.</summary>
    private const double DoubleDensity = 192;

    /// <summary>The default resolution.</summary>
    private const double DefaultDpi = 96;

    /// <summary>The resolution of the TIFF test images in dots per inch.</summary>
    private const int TiffDpi = 300;

    /// <summary>The density of the centimeter TIFF test image, which is 254 dots per inch.</summary>
    private const int TiffCentimeterDensity = 100;

    /// <summary>The expected resolution of the centimeter TIFF test image.</summary>
    private const double TiffCentimeterDpi = 254;

    /// <summary>The unit value of centimeters in a TIFF directory.</summary>
    private const ushort CentimeterUnit = 3;

    /// <summary>The unit value of inches in a TIFF directory.</summary>
    private const ushort InchUnit = 2;

    /// <summary>The four samples of an image with alpha.</summary>
    private const ushort AlphaSamples = 4;

    /// <summary>The extra sample value of associated alpha.</summary>
    private const ushort AssociatedAlpha = 1;

    /// <summary>The side of the icon bitmap.</summary>
    private const int IconSide = 2;

    /// <summary>The width of the first frame that the header reading host reports.</summary>
    private const int HostIconWidth = 5;

    /// <summary>The height of the first frame that the header reading host reports.</summary>
    private const int HostIconHeight = 3;

    /// <summary>The JFIF density of the test JPEG.</summary>
    private const int JfifDensity = 300;

    /// <summary>The JFIF density in dots per centimeter that gives 254 dots per inch.</summary>
    private const int JfifCentimeterDensity = 100;

    /// <summary>The JFIF unit of dots per inch.</summary>
    private const byte JfifInch = 1;

    /// <summary>The JFIF unit of dots per centimeter.</summary>
    private const byte JfifCentimeter = 2;

    /// <summary>The offset of the pixel aspect ratio in the test GIF.</summary>
    private const int GifAspectOffset = 12;

    /// <summary>The offset of the payload size of the graphics control extension in the test GIF.</summary>
    private const int GifGraphicControlSizeOffset = 21;

    /// <summary>The unusual payload size of the graphics control extension.</summary>
    private const byte UnusualControlSize = 5;

    /// <summary>The offset of the number of samples in the test TIFF.</summary>
    private const int TiffSamplesOffset = 42;

    /// <summary>The offset of the resolution unit in the test TIFF.</summary>
    private const int TiffUnitOffset = 78;

    /// <summary>The offset of the extra samples value in the test TIFF.</summary>
    private const int TiffExtraOffset = 90;

    /// <summary>The offset of the numerator of the horizontal resolution in the test TIFF.</summary>
    private const int TiffNumeratorXOffset = 98;

    /// <summary>The offset of the numerator of the vertical resolution in the test TIFF.</summary>
    private const int TiffNumeratorYOffset = 106;

    /// <summary>The number of bytes of a BGRA pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The component count of a color JPEG.</summary>
    private const byte ColorComponents = 3;

    /// <summary>The number of hexadecimal digits of the pixels, the mask and the unused fields of a 2 by 2 icon bitmap.</summary>
    private const int IconZeroDigits = 96;

    /// <summary>The hexadecimal digit zero.</summary>
    private const char ZeroDigit = (char)0x30;

    /// <summary>The length of the start of image marker.</summary>
    private const int MarkerLength = 2;

    /// <summary>The length of the start of scan and end of image markers that a test JPEG ends with.</summary>
    private const int ScanTrailerLength = 6;

    /// <summary>A GIF with a 20 by 20 screen, a graphics control and a comment extension, and a first image of 7 by 5 pixels.</summary>
    private static readonly byte[] GifFile = Convert.FromHexString(
        "474946383961" + "14001400800000" + "000000FFFFFF" + "21F9040000000000" + "21FE0361626300" + "2C000000000700050000" + "02024401003B");

    /// <summary>A little-endian TIFF of 7 by 5 pixels with three samples, a resolution of 300 dots per inch and an unassociated extra sample.</summary>
    private static readonly byte[] TiffFile = Convert.FromHexString(
        "49492A00" + "08000000" + "0700" +
        "000104000100000007000000" +
        "010104000100000005000000" +
        "150103000100000003000000" +
        "1A0105000100000062000000" +
        "1B010500010000006A000000" +
        "280103000100000002000000" +
        "520103000100000002000000" +
        "00000000" +
        "2C01000001000000" +
        "2C01000001000000");

    /// <summary>The entry of an icon that holds a bitmap of 2 by 2 pixels.</summary>
    private static readonly string IconBitmap = $"28000000020000000400000001002000{new string(ZeroDigit, IconZeroDigits)}";

    /// <summary>A GIF reports the size of its first image and the resolution of its pixel aspect ratio without decoding, and the format is indexed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifIsReadFromItsHeaderAtEndInit()
    {
        var host = new CountingHost();
        var gif = (byte[])GifFile.Clone();
        gif[GifAspectOffset] = DoubleDensityAspect;
        int afterEndInit = -1;
        PixelFormat format = default;
        var (width, height, dpiX, dpiY) = (0, 0, 0D, 0D);
        BitmapMetadataTestImages.WithHost(host, () =>
        {
            var image = Load(gif, BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
            afterEndInit = host.Decodes;
            (width, height, dpiX, dpiY) = (image.PixelWidth, image.PixelHeight, image.DpiX, image.DpiY);
            format = image.Format;
        });

        await Assert.That(afterEndInit).IsEqualTo(0);
        await Assert.That(width).IsEqualTo(ImageWidth);
        await Assert.That(height).IsEqualTo(ImageHeight);
        await Assert.That(dpiX).IsEqualTo(DoubleDensity);
        await Assert.That(dpiY).IsEqualTo(DefaultDpi);
        await Assert.That(format == PixelFormats.Indexed8).IsTrue();
        await Assert.That(host.Decodes).IsEqualTo(0);
    }

    /// <summary>A GIF whose graphics control extension has an unknown layout is decoded when the image is initialized.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifWithAnUnknownGraphicControlLayoutIsDecodedAtEndInit()
    {
        var host = new CountingHost();
        var gif = (byte[])GifFile.Clone();
        gif[GifGraphicControlSizeOffset] = UnusualControlSize;
        BitmapMetadataTestImages.WithHost(host, () => Load(gif, BitmapCreateOptions.None, BitmapCacheOption.OnDemand));

        await Assert.That(host.Decodes).IsEqualTo(1);
    }

    /// <summary>A TIFF reports the size and the resolution of its first directory, in inches or centimeters, without decoding.</summary>
    /// <param name="unit">The resolution unit.</param>
    /// <param name="density">The stored density.</param>
    /// <param name="expected">The expected resolution in dots per inch.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(InchUnit, TiffDpi, 300D)]
    [Arguments(CentimeterUnit, TiffCentimeterDensity, TiffCentimeterDpi)]
    public async Task TiffIsReadFromItsFirstDirectory(ushort unit, int density, double expected)
    {
        var host = new CountingHost();
        int afterEndInit = -1;
        var (width, height, dpiX, dpiY) = (0, 0, 0D, 0D);
        PixelFormat format = default;
        BitmapMetadataTestImages.WithHost(host, () =>
        {
            var image = Load(Tiff(unit, density, 0, 0), BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
            afterEndInit = host.Decodes;
            (width, height, dpiX, dpiY) = (image.PixelWidth, image.PixelHeight, image.DpiX, image.DpiY);
            format = image.Format;
        });

        await Assert.That(afterEndInit).IsEqualTo(0);
        await Assert.That(width).IsEqualTo(ImageWidth);
        await Assert.That(height).IsEqualTo(ImageHeight);
        await Assert.That(dpiX).IsEqualTo(expected);
        await Assert.That(dpiY).IsEqualTo(expected);
        await Assert.That(host.Decodes).IsEqualTo(0);
        await Assert.That(format == PixelFormats.Bgra32).IsTrue();
    }

    /// <summary>A TIFF with associated alpha is premultiplied, which its header reports before the pixels are decoded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffWithAssociatedAlphaReportsPremultipliedFormat()
    {
        PixelFormat format = default;
        var tiff = Tiff(InchUnit, TiffDpi, AlphaSamples, AssociatedAlpha);
        BitmapMetadataTestImages.WithHost(new CountingHost(), () => format = Load(tiff, BitmapCreateOptions.None, BitmapCacheOption.OnDemand).Format);

        await Assert.That(format == PixelFormats.Pbgra32).IsTrue();
    }

    /// <summary>An icon with one bitmap entry reports the size of the bitmap, which is half the stored height, without decoding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SingleEntryIconIsReadFromItsHeader()
    {
        var host = new CountingHost();
        int afterEndInit = -1;
        var (width, height, dpiX) = (0, 0, 0D);
        BitmapMetadataTestImages.WithHost(host, () =>
        {
            var image = Load(SingleIcon(), BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
            afterEndInit = host.Decodes;
            (width, height, dpiX) = (image.PixelWidth, image.PixelHeight, image.DpiX);
        });

        await Assert.That(afterEndInit).IsEqualTo(0);
        await Assert.That(width).IsEqualTo(IconSide);
        await Assert.That(height).IsEqualTo(IconSide);
        await Assert.That(dpiX).IsEqualTo(DefaultDpi);
        await Assert.That(host.Decodes).IsEqualTo(0);
    }

    /// <summary>An icon with several entries is decoded when the image is initialized, because the host orders its frames.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultiEntryIconIsDecodedAtEndInit()
    {
        var host = new CountingHost();
        var icon = DoubleIcon();
        BitmapMetadataTestImages.WithHost(host, () => Load(icon, BitmapCreateOptions.None, BitmapCacheOption.OnDemand));

        await Assert.That(host.Decodes).IsEqualTo(1);
    }

    /// <summary>An icon with several entries is read from the header that the host reports, without decoding, when the host can report the first frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultiEntryIconIsReadFromTheHostHeader()
    {
        var host = new HeaderReadingHost(true);
        int afterEndInit = -1;
        var (width, height, dpiX) = (0, 0, 0D);
        var icon = DoubleIcon();
        BitmapMetadataTestImages.WithHost(host, () =>
        {
            var image = Load(icon, BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
            afterEndInit = host.Decodes;
            (width, height, dpiX) = (image.PixelWidth, image.PixelHeight, image.DpiX);
        });

        await Assert.That(afterEndInit).IsEqualTo(0);
        await Assert.That(width).IsEqualTo(HostIconWidth);
        await Assert.That(height).IsEqualTo(HostIconHeight);
        await Assert.That(dpiX).IsEqualTo(DefaultDpi);
        await Assert.That(host.Decodes).IsEqualTo(0);
    }

    /// <summary>An icon with several entries is decoded at initialization when the host that can report headers declines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultiEntryIconIsDecodedWhenTheHostDeclines()
    {
        var host = new HeaderReadingHost(false);
        var icon = DoubleIcon();
        BitmapMetadataTestImages.WithHost(host, () => Load(icon, BitmapCreateOptions.None, BitmapCacheOption.OnDemand));

        await Assert.That(host.Decodes).IsEqualTo(1);
    }

    /// <summary>The resolution of a JPEG is read from its JFIF segment without decoding.</summary>
    /// <param name="unit">The JFIF density unit.</param>
    /// <param name="density">The stored density.</param>
    /// <param name="expected">The expected resolution.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(JfifInch, JfifDensity, 300D)]
    [Arguments(JfifCentimeter, JfifCentimeterDensity, TiffCentimeterDpi)]
    [Arguments((byte)0, JfifDensity, DefaultDpi)]
    public async Task JpegResolutionIsReadFromTheJfifSegment(byte unit, int density, double expected)
    {
        var host = new CountingHost();
        var (dpiX, dpiY) = (0D, 0D);
        var jpeg = JpegWithJfif(unit, density, true);
        BitmapMetadataTestImages.WithHost(host, () =>
        {
            var image = Load(jpeg, BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
            (dpiX, dpiY) = (image.DpiX, image.DpiY);
        });

        await Assert.That(dpiX).IsEqualTo(expected);
        await Assert.That(dpiY).IsEqualTo(expected);
        await Assert.That(host.Decodes).IsEqualTo(0);
    }

    /// <summary>A JPEG without a density segment has the default resolution without decoding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegWithoutDensityHasTheDefaultResolution()
    {
        var host = new CountingHost();
        var dpiX = 0D;
        var jpeg = Jpeg(ImageWidth, ImageHeight, ColorComponents, EightBits);
        BitmapMetadataTestImages.WithHost(host, () => dpiX = Load(jpeg, BitmapCreateOptions.None, BitmapCacheOption.OnDemand).DpiX);

        await Assert.That(dpiX).IsEqualTo(DefaultDpi);
        await Assert.That(host.Decodes).IsEqualTo(0);
    }

    /// <summary>A JPEG with a truncated JFIF segment is decoded when the image is initialized, so that the decode reports the damage.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegWithATruncatedJfifSegmentIsDecodedAtEndInit()
    {
        var host = new CountingHost();
        var jpeg = JpegWithJfif(JfifInch, JfifDensity, false);
        BitmapMetadataTestImages.WithHost(host, () => Load(jpeg, BitmapCreateOptions.None, BitmapCacheOption.OnDemand));

        await Assert.That(host.Decodes).IsEqualTo(1);
    }

    /// <summary>With DelayCreation the size is read from the header when it is first asked for, and the pixels are decoded only at the first pixel read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayedImageReadsOnlyTheHeaderForItsSize()
    {
        var host = new CountingHost();
        int afterEndInit = -1;
        int afterSize = -1;
        int afterDpi = -1;
        var width = 0;
        var png = Png(ImageWidth, ImageHeight, EightBits, PngTrueColor, null, null, 0);
        BitmapMetadataTestImages.WithHost(host, () =>
        {
            var image = Load(png, BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnDemand);
            afterEndInit = host.Decodes;
            width = image.PixelWidth;
            afterSize = host.Decodes;
            _ = image.DpiX;
            afterDpi = host.Decodes;
            image.CopyPixels(new byte[PixelBytes], PixelBytes, 0);
        });

        await Assert.That(afterEndInit).IsEqualTo(0);
        await Assert.That(width).IsEqualTo(ImageWidth);
        await Assert.That(afterSize).IsEqualTo(0);
        await Assert.That(afterDpi).IsEqualTo(0);
        await Assert.That(host.Decodes).IsEqualTo(1);
    }

    /// <summary>A JPEG of three components has the format Bgr24, which PreservePixelFormat keeps and the default conversion turns into the rendering format Bgr32.</summary>
    /// <param name="preserve">Whether PreservePixelFormat is set.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task PreservePixelFormatKeepsTheNativeFormatOfAJpeg(bool preserve)
    {
        PixelFormat format = default;
        var options = preserve ? BitmapCreateOptions.PreservePixelFormat : BitmapCreateOptions.None;
        var jpeg = Jpeg(ImageWidth, ImageHeight, ColorComponents, EightBits);
        BitmapMetadataTestImages.WithHost(new CountingHost(), () => format = Load(jpeg, options, BitmapCacheOption.OnLoad).Format);

        await Assert.That(format == (preserve ? PixelFormats.Bgr24 : PixelFormats.Bgr32)).IsTrue();
    }

    /// <summary>A gray JPEG keeps its format Gray8 with PreservePixelFormat.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservePixelFormatKeepsGrayOfAGrayJpeg()
    {
        PixelFormat format = default;
        var jpeg = Jpeg(ImageWidth, ImageHeight, 1, EightBits);
        BitmapMetadataTestImages.WithHost(new CountingHost(), () => format = Load(jpeg, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Format);

        await Assert.That(format == PixelFormats.Gray8).IsTrue();
    }

    /// <summary>Builds the test TIFF with a resolution unit, a density and a sample layout.</summary>
    /// <param name="unit">The resolution unit.</param>
    /// <param name="density">The density in both directions.</param>
    /// <param name="samples">The samples per pixel, or zero to keep three.</param>
    /// <param name="extra">The extra samples meaning, or zero to keep the unassociated one.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Tiff(ushort unit, int density, ushort samples, ushort extra)
    {
        var bytes = (byte[])TiffFile.Clone();
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(TiffUnitOffset), unit);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(TiffNumeratorXOffset), (uint)density);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(TiffNumeratorYOffset), (uint)density);
        if (samples != 0)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(TiffSamplesOffset), samples);
        }

        if (extra != 0)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(TiffExtraOffset), extra);
        }

        return bytes;
    }

    /// <summary>Builds an icon with one entry that holds a bitmap of 2 by 2 pixels.</summary>
    /// <returns>The bytes.</returns>
    private static byte[] SingleIcon() => Convert.FromHexString($"00000100010002020000010020004000000016000000{IconBitmap}");

    /// <summary>Builds an icon with two entries that hold bitmaps of 2 by 2 pixels.</summary>
    /// <returns>The bytes.</returns>
    private static byte[] DoubleIcon() =>
        Convert.FromHexString($"0000010002000202000001002000400000002600000002020000010020004000000066000000{IconBitmap}{IconBitmap}");

    /// <summary>Builds a color JPEG with a JFIF segment before the frame header.</summary>
    /// <param name="unit">The density unit.</param>
    /// <param name="density">The density in both directions.</param>
    /// <param name="complete">Whether the JFIF segment has its thumbnail size fields.</param>
    /// <returns>The bytes.</returns>
    private static byte[] JpegWithJfif(byte unit, int density, bool complete)
    {
        var text = string.Create(CultureInfo.InvariantCulture, $"4A464946000101{unit:X2}{density:X4}{density:X4}{(complete ? "0000" : string.Empty)}");
        var frame = Jpeg(ImageWidth, ImageHeight, ColorComponents, EightBits);
        var frameSegment = frame.AsSpan(MarkerLength, frame.Length - MarkerLength - ScanTrailerLength).ToArray();
        return BitmapMetadataTestImages.Jpeg(BitmapMetadataTestImages.Segment(0xE0, Convert.FromHexString(text)), frameSegment);
    }

    /// <summary>A host that counts decodes and either reports the size of the first frame of a container or declines to.</summary>
    /// <param name="reports">Whether the host reports the size.</param>
    private sealed class HeaderReadingHost(bool reports) : IImageFrameHeaderDecoder
    {
        /// <summary>The host that decodes.</summary>
        private readonly CountingHost _inner = new();

        /// <summary>Gets the number of decodes so far.</summary>
        internal int Decodes => _inner.Decodes;

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => _inner.Decode(encodedBytes);

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => _inner.Decode(encodedBytes, options);

        /// <inheritdoc/>
        public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => _inner.DecodeFrames(encodedBytes, options);

        /// <inheritdoc/>
        public bool TryReadFirstFrameSize(ReadOnlySpan<byte> encodedBytes, out int pixelWidth, out int pixelHeight)
        {
            pixelWidth = reports ? HostIconWidth : 0;
            pixelHeight = reports ? HostIconHeight : 0;
            return reports;
        }
    }
}
