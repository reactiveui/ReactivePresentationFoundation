// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
#if WPF_DPI_ORACLE
using System.Windows.Media.Imaging;
#endif

namespace RPF.Wpf.Skia.Tests;

/// <summary>Tests WPF-observed JPEG density metadata behavior.</summary>
public sealed class JpegDpiTests
{
    /// <summary>JPEGs without density metadata use the WPF default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingDensityUsesDefault()
    {
        const double DefaultDpi = 96;
        var result = Decode(JpegDpiFixture.Create());
        await Assert.That(result.X).IsEqualTo(DefaultDpi);
        await Assert.That(result.Y).IsEqualTo(DefaultDpi);
    }

    /// <summary>Checks JFIF units, zero values, and conversion rounding.</summary>
    /// <param name="unit">The JFIF unit.</param>
    /// <param name="x">The horizontal density.</param>
    /// <param name="y">The vertical density.</param>
    /// <param name="expectedX">Expected horizontal DPI.</param>
    /// <param name="expectedY">Expected vertical DPI.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 100, 200, 96.0, 96.0)]
    [Arguments(1, 100, 200, 100.0, 200.0)]
    [Arguments(1, 0, 200, 0.0, 200.0)]
    [Arguments(1, 100, 0, 100.0, 0.0)]
    [Arguments(2, 1, 1, 2.5399999618530273, 2.5399999618530273)]
    [Arguments(2, ushort.MaxValue, ushort.MaxValue, 166_458.90625, 166_458.90625)]
    [Arguments(3, 100, 200, 96.0, 96.0)]
    public async Task JfifDensity(byte unit, ushort x, ushort y, double expectedX, double expectedY)
    {
        var result = Decode(JpegDpiFixture.Create(JpegDpiFixture.Jfif(unit, x, y)));
        await Assert.That(result.X).IsEqualTo(expectedX);
        await Assert.That(result.Y).IsEqualTo(expectedY);
    }

    /// <summary>Checks EXIF TIFF byte order, units, integer rational conversion, and zero denominators.</summary>
    /// <param name="unit">The EXIF resolution unit.</param>
    /// <param name="xn">The horizontal numerator.</param>
    /// <param name="xd">The horizontal denominator.</param>
    /// <param name="yn">The vertical numerator.</param>
    /// <param name="yd">The vertical denominator.</param>
    /// <param name="expectedX">Expected horizontal DPI.</param>
    /// <param name="expectedY">Expected vertical DPI.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(2, 300U, 1U, 150U, 1U, 300.0, 150.0)]
    [Arguments(3, 3U, 2U, 7U, 3U, 2.5399999618530273, 5.079999923706055)]
    [Arguments(2, 1U, 3U, 2U, 3U, 0.0, 0.0)]
    [Arguments(2, 300U, 0U, 150U, 1U, 1.0, 150.0)]
    [Arguments(2, 100_000U, 1U, 65_536U, 1U, 34_464.0, 0.0)]
    [Arguments(2, uint.MaxValue, 2U, uint.MaxValue, 1U, 0.0, 65_535.0)]
    [Arguments(4, 300U, 1U, 150U, 1U, 96.0, 96.0)]
    public async Task ExifDensity(ushort unit, uint xn, uint xd, uint yn, uint yd, double expectedX, double expectedY)
    {
        var result = Decode(JpegDpiFixture.Create(JpegDpiFixture.Exif(unit, xn, xd, yn, yd)));
        await Assert.That(result.X).IsEqualTo(expectedX);
        await Assert.That(result.Y).IsEqualTo(expectedY);
    }

    /// <summary>Checks EXIF density in big-endian TIFF byte order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BigEndianExifDensity()
    {
        const ushort InchUnit = 2;
        const uint Horizontal = 300;
        const uint Vertical = 150;
        var result = Decode(JpegDpiFixture.Create(JpegDpiFixture.Exif(InchUnit, Horizontal, 1, Vertical, 1, true)));
        await Assert.That(result.X).IsEqualTo((double)Horizontal);
        await Assert.That(result.Y).IsEqualTo((double)Vertical);
    }

    /// <summary>Checks JFIF and EXIF field precedence in both orders.</summary>
    /// <param name="exifFirst">Whether the EXIF segment comes first.</param>
    /// <param name="expectedX">Expected horizontal DPI.</param>
    /// <param name="expectedY">Expected vertical DPI.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 300.0, 150.0)]
    [Arguments(true, 100.0, 200.0)]
    public async Task SegmentOrder(bool exifFirst, double expectedX, double expectedY)
    {
        const ushort JfifX = 100;
        const ushort JfifY = 200;
        const uint ExifX = 300;
        const uint ExifY = 150;
        const ushort ExifInchUnit = 2;
        var jfif = JpegDpiFixture.Jfif(1, JfifX, JfifY);
        var exif = JpegDpiFixture.Exif(ExifInchUnit, ExifX, 1, ExifY, 1);
        var result = Decode(exifFirst ? JpegDpiFixture.Create(exif, jfif) : JpegDpiFixture.Create(jfif, exif));
        await Assert.That(result.X).IsEqualTo(expectedX);
        await Assert.That(result.Y).IsEqualTo(expectedY);
    }

    /// <summary>Missing EXIF values and zero denominators retain earlier JFIF fields.</summary>
    /// <param name="zeroDenominator">Whether to use a zero denominator instead of omitting the tag.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExifPartialFieldsPreserveJfif(bool zeroDenominator)
    {
        const ushort InchUnit = 2;
        const ushort InitialX = 100;
        const ushort InitialY = 200;
        const uint ExifX = 300;
        const uint ExifY = 150;
        const int HorizontalTagOffset = 20;
        var jfif = JpegDpiFixture.Jfif(1, InitialX, InitialY);
        var exif = JpegDpiFixture.Exif(InchUnit, ExifX, zeroDenominator ? 0U : 1U, ExifY, 1);
        if (!zeroDenominator)
        {
            exif[HorizontalTagOffset] = 0;
        }

        var result = Decode(JpegDpiFixture.Create(jfif, exif));
        await Assert.That(result.X).IsEqualTo((double)InitialX);
        await Assert.That(result.Y).IsEqualTo((double)ExifY);
    }

    /// <summary>The first nonempty APP1 controls EXIF density; later JFIF remains applicable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonExifApp1PreventsLaterExifDensity()
    {
        const ushort InchUnit = 2;
        const ushort InitialX = 100;
        const ushort InitialY = 200;
        const uint ExifX = 300;
        const uint ExifY = 150;
        var other = Convert.FromHexString("FFE100044142");
        var exif = JpegDpiFixture.Exif(InchUnit, ExifX, 1, ExifY, 1);
        var jfif = JpegDpiFixture.Jfif(1, InitialX, InitialY);
        var result = Decode(JpegDpiFixture.Create(other, exif, jfif));
        await Assert.That(result.X).IsEqualTo((double)InitialX);
        await Assert.That(result.Y).IsEqualTo((double)InitialY);
    }

    /// <summary>Only the first EXIF APP1 contributes resolution fields.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstExifDensityWins()
    {
        const ushort InchUnit = 2;
        const uint FirstX = 300;
        const uint FirstY = 150;
        const uint SecondX = 400;
        const uint SecondY = 250;
        var first = JpegDpiFixture.Exif(InchUnit, FirstX, 1, FirstY, 1);
        var second = JpegDpiFixture.Exif(InchUnit, SecondX, 1, SecondY, 1);
        var result = Decode(JpegDpiFixture.Create(first, second));
        await Assert.That(result.X).IsEqualTo((double)FirstX);
        await Assert.That(result.Y).IsEqualTo((double)FirstY);
    }

    /// <summary>The last JFIF metadata controls the density and unit.</summary>
    /// <param name="lastUnit">The unit in the last JFIF segment.</param>
    /// <param name="expectedX">Expected horizontal DPI.</param>
    /// <param name="expectedY">Expected vertical DPI.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 96.0, 96.0)]
    [Arguments(1, 50.0, 60.0)]
    [Arguments(2, 127.0, 152.39999389648438)]
    public async Task LastJfifDensityWins(byte lastUnit, double expectedX, double expectedY)
    {
        const ushort InitialX = 100;
        const ushort InitialY = 200;
        const ushort LastX = 50;
        const ushort LastY = 60;
        var first = JpegDpiFixture.Jfif(1, InitialX, InitialY);
        var last = JpegDpiFixture.Jfif(lastUnit, LastX, LastY);
        var result = Decode(JpegDpiFixture.Create(first, last));
        await Assert.That(result.X).IsEqualTo(expectedX);
        await Assert.That(result.Y).IsEqualTo(expectedY);
    }

    /// <summary>JFIF metadata after the first scan does not change the image resolution.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DensityAfterScanIsIgnored()
    {
        const ushort Horizontal = 100;
        const ushort Vertical = 200;
        const double DefaultDpi = 96;
        var segment = JpegDpiFixture.Jfif(1, Horizontal, Vertical);
        var result = Decode(JpegDpiFixture.CreateAfterScan(segment));
        await Assert.That(result.X).IsEqualTo(DefaultDpi);
        await Assert.That(result.Y).IsEqualTo(DefaultDpi);
    }

    /// <summary>An empty APP1 segment does not prevent a later EXIF density.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyApp1DoesNotHideExif()
    {
        const ushort InchUnit = 2;
        const uint Horizontal = 300;
        const uint Vertical = 150;
        var empty = Convert.FromHexString("FFE10002");
        var exif = JpegDpiFixture.Exif(InchUnit, Horizontal, 1, Vertical, 1);
        var result = Decode(JpegDpiFixture.Create(empty, exif));
        await Assert.That(result.X).IsEqualTo((double)Horizontal);
        await Assert.That(result.Y).IsEqualTo((double)Vertical);
    }

    /// <summary>An invalid EXIF rational offset does not overwrite an earlier JFIF density.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidRationalOffsetPreservesJfif()
    {
        const ushort InchUnit = 2;
        const ushort InitialX = 100;
        const ushort InitialY = 200;
        const uint ExifX = 300;
        const uint ExifY = 150;
        const int HorizontalValueOffset = 28;
        var exif = JpegDpiFixture.Exif(InchUnit, ExifX, 1, ExifY, 1);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(exif.AsSpan(HorizontalValueOffset), uint.MaxValue);
        var result = Decode(JpegDpiFixture.Create(JpegDpiFixture.Jfif(1, InitialX, InitialY), exif));
        await Assert.That(result.X).IsEqualTo((double)InitialX);
        await Assert.That(result.Y).IsEqualTo((double)ExifY);
    }

    /// <summary>WPF rejects truncated JFIF metadata and missing thumbnail bytes.</summary>
    /// <param name="thumbnail">Whether the thumbnail data is missing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task IncompleteJfifThrows(bool thumbnail)
    {
        const ushort Horizontal = 100;
        const ushort Vertical = 200;
        const int ThumbnailWidthOffset = 16;
        const int ThumbnailHeightOffset = 17;
        const int SegmentLengthOffset = 3;
        const byte TruncatedLength = 15;
        var segment = JpegDpiFixture.Jfif(1, Horizontal, Vertical);
        if (thumbnail)
        {
            segment[ThumbnailWidthOffset] = 1;
            segment[ThumbnailHeightOffset] = 1;
        }
        else
        {
            segment = segment[..^1];
            segment[SegmentLengthOffset] = TruncatedLength;
        }

        var bytes = JpegDpiFixture.Create(segment);
        await Assert.That(() => Decode(bytes)).Throws<IOException>();
    }

    /// <summary>Invalid EXIF byte order is rejected even after an earlier valid EXIF segment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidLaterExifHeaderThrows()
    {
        const ushort InchUnit = 2;
        const uint Horizontal = 300;
        const uint Vertical = 150;
        const int ByteOrderOffset = 10;
        var first = JpegDpiFixture.Exif(InchUnit, Horizontal, 1, Vertical, 1);
        var invalid = JpegDpiFixture.Exif(InchUnit, Horizontal, 1, Vertical, 1);
        invalid[ByteOrderOffset] = 0;
        var bytes = JpegDpiFixture.Create(first, invalid);
        await Assert.That(() => Decode(bytes)).Throws<ArgumentException>();
    }

    /// <summary>A malformed EXIF TIFF header produces the WPF-observed exception.</summary>
    /// <param name="caseNumber">The malformed header case.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    public async Task MalformedExifHeader(int caseNumber)
    {
        const int InvalidDirectoryCase = 2;
        const int InvalidCountCase = 3;
        const int ShortHeaderCase = 4;
        var bytes = JpegDpiFixture.Create(CreateMalformedExif(caseNumber));
        if (caseNumber == InvalidDirectoryCase)
        {
            await Assert.That(() => Decode(bytes)).Throws<OverflowException>();
        }
        else if (caseNumber == InvalidCountCase)
        {
            await Assert.That(() => Decode(bytes)).Throws<FileFormatException>();
        }
        else if (caseNumber == ShortHeaderCase)
        {
            await Assert.That(() => Decode(bytes)).Throws<IOException>();
        }
        else
        {
            await Assert.That(() => Decode(bytes)).Throws<ArgumentException>();
        }
    }

    /// <summary>Creates one of the malformed EXIF headers used by the shared tests.</summary>
    /// <param name="caseNumber">The malformed header case.</param>
    /// <returns>The EXIF segment.</returns>
    private static byte[] CreateMalformedExif(int caseNumber)
    {
        const ushort InchUnit = 2;
        const uint Horizontal = 300;
        const uint Vertical = 150;
        const int ByteOrderOffset = 10;
        const int MagicOffset = 12;
        const int DirectoryOffset = 14;
        const int CountOffset = 18;
        const int InvalidDirectoryCase = 2;
        const int InvalidCountCase = 3;
        var exif = JpegDpiFixture.Exif(InchUnit, Horizontal, 1, Vertical, 1);
        if (caseNumber == 0)
        {
            exif[ByteOrderOffset] = 0;
            return exif;
        }

        if (caseNumber == 1)
        {
            exif[MagicOffset] = 0;
            return exif;
        }

        if (caseNumber == InvalidDirectoryCase)
        {
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(exif.AsSpan(DirectoryOffset), uint.MaxValue);
            return exif;
        }

        if (caseNumber == InvalidCountCase)
        {
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(exif.AsSpan(CountOffset), ushort.MaxValue);
            return exif;
        }

        return Convert.FromHexString("FFE10008457869660000");
    }

    /// <summary>Decodes the image using WPF in the oracle and RPF in the implementation tests.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>The reported DPI.</returns>
    private static (double X, double Y) Decode(byte[] bytes)
    {
#if WPF_DPI_ORACLE
        using var stream = new MemoryStream(bytes);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        return (frame.DpiX, frame.DpiY);
#elif JPEG_DPI_AOT
        return JpegResolutionReader.Read(bytes);
#else
        var bitmap = new SkiaImageDecoder().Decode(bytes);
        return (bitmap.DpiX, bitmap.DpiY);
#endif
    }
}
