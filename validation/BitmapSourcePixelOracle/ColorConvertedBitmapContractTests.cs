// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks color-converted bitmap behavior against WPF.</summary>
public sealed class ColorConvertedBitmapContractTests
{
    /// <summary>The sRGB source profile fixture.</summary>
    private const string Srgb = "sRGB-v2-nano.icc";

    /// <summary>The Adobe-compatible destination profile fixture.</summary>
    private const string Adobe = "AdobeCompat-v2.icc";

    /// <summary>A CMYK LUT profile with a four-channel source transform.</summary>
    private const string Cmyk = "CGATS001Compat-synthetic-bidirectional.icc";

    /// <summary>The opt-in switch for host-specific WIC references.</summary>
    private const string GridReferenceFlag = "RPF_WPF_ICC_GRID_REFERENCE";

    /// <summary>The WPF straight-alpha reference pixels.</summary>
    private static readonly byte[] ExpectedStraight = [187, 65, 114, 255, 187, 65, 114, 128, 187, 65, 114, 0];

    /// <summary>The WPF premultiplied reference pixels.</summary>
    private static readonly byte[] ExpectedPremultiplied = [187, 65, 114, 255, 94, 33, 57, 128, 0, 0, 0, 0];

    /// <summary>WPF straight-alpha output for the premultiplied input fixture.</summary>
    private static readonly byte[] ExpectedPremultipliedSourceStraight = [44, 108, 224, 7, 15, 37, 142, 128];

    /// <summary>WPF premultiplied output for the premultiplied input fixture.</summary>
    private static readonly byte[] ExpectedPremultipliedSourceAssociated = [1, 3, 6, 7, 8, 19, 71, 128];

    /// <summary>Checks the default properties and initialization protocol.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAndInitialization()
    {
        var bitmap = new ColorConvertedBitmap();
        await Assert.That(bitmap.Source).IsNull();
        await Assert.That(bitmap.SourceColorContext).IsNull();
        await Assert.That(bitmap.DestinationColorContext).IsNull();
        await Assert.That(bitmap.DestinationFormat).IsEqualTo(PixelFormats.Pbgra32);
        bitmap.DestinationFormat = PixelFormats.Bgra32;
        await Assert.That(bitmap.DestinationFormat == default(PixelFormat)).IsTrue();
        await Assert.That(bitmap.ReadLocalValue(ColorConvertedBitmap.DestinationFormatProperty)).IsEqualTo(PixelFormats.Bgra32);
        bitmap.ClearValue(ColorConvertedBitmap.DestinationFormatProperty);
        await Assert.That(bitmap.DestinationFormat).IsEqualTo(PixelFormats.Pbgra32);
        await Assert.That(() => bitmap.EndInit()).Throws<InvalidOperationException>();
        await Assert.That(() => bitmap.Clone()).Throws<InvalidOperationException>();
        bitmap.BeginInit();
        await Assert.That(() => bitmap.BeginInit()).Throws<InvalidOperationException>();
        await Assert.That(() => bitmap.EndInit()).Throws<InvalidOperationException>();
        await Assert.That(() => bitmap.BeginInit()).Throws<InvalidOperationException>();
    }

    /// <summary>Checks a premultiplied sample using the system profile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemProfilePremultipliedRounding()
    {
        Skip.Unless(
            OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable(GridReferenceFlag) == "1",
            "This comparison uses the tested Windows system sRGB profile.");
        const int Dpi = 96;
        const int Stride = 4;
        byte[] input = [51, 51, 51, 128];
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, input, Stride);
        var context = new ColorContext(PixelFormats.Bgra32);
        var bitmap = new ColorConvertedBitmap(source, context, context, PixelFormats.Pbgra32);
        byte[] actual = new byte[Stride];
        bitmap.CopyPixels(actual, Stride, 0);
        byte[] expected = [25, 26, 25, 128];
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(Convert.ToHexString(expected));
    }

    /// <summary>The default destination format is premultiplied BGRA.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultDestinationIsPremultiplied()
    {
        const int Dpi = 96;
        const int Stride = 4;
        byte[] input = [191, 64, 128, 255];
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, input, Stride);
        var bitmap = new ColorConvertedBitmap();
        bitmap.BeginInit();
        bitmap.Source = source;
        bitmap.SourceColorContext = Profile(Srgb);
        bitmap.DestinationColorContext = Profile(Adobe);
        bitmap.EndInit();
        await Assert.That(bitmap.Format).IsEqualTo(PixelFormats.Pbgra32);
        await Assert.That(bitmap.DestinationFormat).IsEqualTo(PixelFormats.Pbgra32);
    }

    /// <summary>Checks premultiplied conversion across all grayscale and alpha byte pairs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemProfilePremultipliedGrid()
    {
        Skip.Unless(
            OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable(GridReferenceFlag) == "1",
            "This WIC reference depends on the tested Windows color-management configuration.");
        const int Extent = 256;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int Dpi = 96;
        const string ExpectedHash = "821FAA4706B3118DD61B950595D1AC126E192C695BDB19C48F81DC9865BF7D9A";
        byte[] pixels = new byte[Extent * Extent * Channels];
        for (int alpha = 0; alpha < Extent; alpha++)
        {
            for (int gray = 0; gray < Extent; gray++)
            {
                int offset = ((alpha * Extent) + gray) * Channels;
                pixels[offset] = (byte)gray;
                pixels[offset + 1] = (byte)gray;
                pixels[offset + RedOffset] = (byte)gray;
                pixels[offset + AlphaOffset] = (byte)alpha;
            }
        }

        var source = BitmapSource.Create(Extent, Extent, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Extent * Channels);
        var context = new ColorContext(PixelFormats.Bgra32);
        var bitmap = new ColorConvertedBitmap(source, context, context, PixelFormats.Pbgra32);
        byte[] actual = new byte[pixels.Length];
        bitmap.CopyPixels(actual, Extent * Channels, 0);
        await Assert.That(Convert.ToHexString(SHA256.HashData(actual))).IsEqualTo(ExpectedHash);
    }

    /// <summary>Checks colored pixels and alpha across two distinct profiles.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProfilePairPremultipliedGrid()
    {
        Skip.Unless(
            OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable(GridReferenceFlag) == "1",
            "This WIC reference depends on the tested Windows color-management configuration.");
        const int Levels = 17;
        const int Step = 16;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int Width = Levels * Levels * Levels;
        const int Dpi = 96;
        const string ExpectedHash = "E5BFA4E22B13D0CAD444F9A3856548FB4CF282C76D37BE3F310CDD24C93906AA";
        byte[] pixels = new byte[Width * Levels * Channels];
        int offset = 0;
        for (int alpha = 0; alpha < Levels; alpha++)
        {
            for (int red = 0; red < Levels; red++)
            {
                for (int green = 0; green < Levels; green++)
                {
                    for (int blue = 0; blue < Levels; blue++)
                    {
                        pixels[offset] = (byte)Math.Min(blue * Step, byte.MaxValue);
                        pixels[offset + 1] = (byte)Math.Min(green * Step, byte.MaxValue);
                        pixels[offset + RedOffset] = (byte)Math.Min(red * Step, byte.MaxValue);
                        pixels[offset + AlphaOffset] = (byte)Math.Min(alpha * Step, byte.MaxValue);
                        offset += Channels;
                    }
                }
            }
        }

        var source = BitmapSource.Create(Width, Levels, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Width * Channels);
        var bitmap = new ColorConvertedBitmap(source, Profile(Srgb), Profile(Adobe), PixelFormats.Pbgra32);
        byte[] actual = new byte[pixels.Length];
        bitmap.CopyPixels(actual, Width * Channels, 0);
        await Assert.That(Convert.ToHexString(SHA256.HashData(actual))).IsEqualTo(ExpectedHash);
    }

    /// <summary>Converts raw pixels and preserves alpha, dimensions, resolution and contexts.</summary>
    /// <param name="premultiplied">Whether to use the default premultiplied output.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConvertsRawPixels(bool premultiplied)
    {
        const int Width = 3;
        const int Stride = 12;
        const int DpiX = 120;
        const int DpiY = 144;
#if !WPF_ORACLE
        const int AlphaOffset = 3;
        const int Channels = 4;
        const int PortableTolerance = 3;
#endif
        byte[] input = [191, 64, 128, 255, 191, 64, 128, 128, 191, 64, 128, 0];
        byte[] expected = premultiplied ? ExpectedPremultiplied : ExpectedStraight;
        var source = BitmapSource.Create(Width, 1, DpiX, DpiY, PixelFormats.Bgra32, null, input, Stride);
        var sourceContext = Profile(Srgb);
        var destinationContext = Profile(Adobe);
        var format = premultiplied ? PixelFormats.Pbgra32 : PixelFormats.Bgra32;
        var converted = new ColorConvertedBitmap(source, sourceContext, destinationContext, format);
        await Assert.That(converted.Format).IsEqualTo(format);
        await Assert.That(converted.PixelWidth).IsEqualTo(Width);
        await Assert.That(converted.PixelHeight).IsEqualTo(1);
        await Assert.That(converted.DpiX).IsEqualTo((double)DpiX);
        await Assert.That(converted.DpiY).IsEqualTo((double)DpiY);
        await Assert.That(ReferenceEquals(converted.Source, source)).IsTrue();
        await Assert.That(ReferenceEquals(converted.SourceColorContext, sourceContext)).IsTrue();
        byte[] output = new byte[Stride];
        converted.CopyPixels(output, Stride, 0);
        for (int index = 0; index < output.Length; index++)
        {
#if WPF_ORACLE
            const int Tolerance = 0;
#else
            int tolerance = OperatingSystem.IsWindows() ? 0 : PortableTolerance;
#endif
#if WPF_ORACLE
            await Assert.That(Math.Abs(output[index] - expected[index])).IsLessThanOrEqualTo(Tolerance);
#else
            await Assert.That(Math.Abs(output[index] - expected[index])).IsLessThanOrEqualTo(tolerance);
#endif
        }

#if !WPF_ORACLE
        for (int index = AlphaOffset; index < output.Length; index += Channels)
        {
            await Assert.That(output[index]).IsEqualTo(expected[index]);
        }
#endif

        var clone = converted.Clone();
        await Assert.That(ReferenceEquals(clone.Source, source)).IsFalse();
        await Assert.That(ReferenceEquals(clone.SourceColorContext, sourceContext)).IsTrue();
        byte[] cloned = new byte[Stride];
        clone.CopyPixels(cloned, Stride, 0);
        await Assert.That(cloned.SequenceEqual(output)).IsTrue();
    }

    /// <summary>Converts a premultiplied source without treating associated channels as straight.</summary>
    /// <param name="premultiplied">Whether the destination is premultiplied.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConvertsPremultipliedSource(bool premultiplied)
    {
        const int Width = 2;
        const int Dpi = 96;
        const int Stride = 8;
        const int Channels = 4;
        const int AlphaOffset = 3;
#if !WPF_ORACLE
        const int PortableTolerance = 25;
#endif
        byte[] input = [1, 3, 7, 7, 3, 17, 83, 128];
        byte[] expected = premultiplied ? ExpectedPremultipliedSourceAssociated : ExpectedPremultipliedSourceStraight;
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Pbgra32, null, input, Stride);
        var format = premultiplied ? PixelFormats.Pbgra32 : PixelFormats.Bgra32;
        var bitmap = new ColorConvertedBitmap(source, Profile(Srgb), Profile(Adobe), format);
        byte[] actual = new byte[Stride];
        bitmap.CopyPixels(actual, Stride, 0);
#if WPF_ORACLE
        const int Tolerance = 0;
#else
        int tolerance = OperatingSystem.IsWindows() ? 0 : PortableTolerance;
#endif
        for (int index = 0; index < actual.Length; index++)
        {
#if WPF_ORACLE
            await Assert.That(Math.Abs(actual[index] - expected[index])).IsLessThanOrEqualTo(Tolerance);
#else
            await Assert.That(Math.Abs(actual[index] - expected[index])).IsLessThanOrEqualTo(tolerance);
#endif
        }

        for (int index = AlphaOffset; index < actual.Length; index += Channels)
        {
            await Assert.That(actual[index]).IsEqualTo(expected[index]);
        }
    }

    /// <summary>Clones use local values while current-value clones use effective values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClonesRecomputeFromTheirPropertyValues()
    {
        const int Stride = 4;
        const int Dpi = 96;
        byte[] input = [10, 100, 240, 128];
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, input, Stride);
        var srgb = Profile(Srgb);
        var adobe = Profile(Adobe);
        var bitmap = new ColorConvertedBitmap(source, srgb, adobe, PixelFormats.Bgra32);
        bitmap.SourceColorContext = adobe;
        bitmap.DestinationColorContext = srgb;
        bitmap.DestinationFormat = PixelFormats.Pbgra32;
        await Assert.That(bitmap.DestinationFormat).IsEqualTo(PixelFormats.Bgra32);
        var clone = bitmap.Clone();
        var current = bitmap.CloneCurrentValue();
        var frozenBase = (ColorConvertedBitmap)bitmap.GetAsFrozen();
        var frozenCurrent = (ColorConvertedBitmap)bitmap.GetCurrentValueAsFrozen();
        await Assert.That(clone.DestinationFormat).IsEqualTo(PixelFormats.Pbgra32);
        await Assert.That(current.DestinationFormat).IsEqualTo(PixelFormats.Bgra32);
        await Assert.That(frozenBase.DestinationFormat).IsEqualTo(PixelFormats.Pbgra32);
        await Assert.That(frozenCurrent.DestinationFormat).IsEqualTo(PixelFormats.Bgra32);
        await Assert.That(frozenBase.IsFrozen).IsTrue();
        await Assert.That(frozenCurrent.IsFrozen).IsTrue();
        byte[] clonePixels = new byte[Stride];
        byte[] currentPixels = new byte[Stride];
        clone.CopyPixels(clonePixels, Stride, 0);
        current.CopyPixels(currentPixels, Stride, 0);
        await Assert.That(clonePixels.SequenceEqual(currentPixels)).IsFalse();
        bitmap.Source = null!;
        await Assert.That(ReferenceEquals(bitmap.Source, source)).IsTrue();
        await Assert.That(() => bitmap.Clone()).Throws<InvalidOperationException>();
        await Assert.That(bitmap.CloneCurrentValue().Source).IsNotNull();
        bitmap.ClearValue(ColorConvertedBitmap.SourceProperty);
        await Assert.That(() => bitmap.Clone()).Throws<InvalidOperationException>();
    }

#if WPF_ORACLE
    /// <summary>Checks that WPF accepts the CMYK fixture when the pixel formats match.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CmykFixtureSupportsMatchedPixelFormats()
    {
        const int Dpi = 96;
        const int Stride = 4;
        var cmyk = Profile(Cmyk);
        var rgb = Profile(Srgb);
        var cmykSource = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Cmyk32, null, new byte[Stride], Stride);
        var rgbSource = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[Stride], Stride);
        var convertedRgb = new ColorConvertedBitmap(cmykSource, cmyk, rgb, PixelFormats.Bgra32);
        var convertedCmyk = new ColorConvertedBitmap(rgbSource, rgb, cmyk, PixelFormats.Cmyk32);
        convertedRgb.CopyPixels(new byte[Stride], Stride, 0);
        convertedCmyk.CopyPixels(new byte[Stride], Stride, 0);
        await Assert.That(convertedRgb.Format == PixelFormats.Bgra32).IsTrue();
        await Assert.That(convertedCmyk.Format == PixelFormats.Cmyk32).IsTrue();
    }
#endif

    /// <summary>Rejects a CMYK profile for three-channel pixels on either side.</summary>
    /// <param name="cmykSource">Whether the CMYK profile is the source profile.</param>
    /// <param name="cmykDestination">Whether the CMYK profile is the destination profile.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task RgbPixelsRejectCmykProfile(bool cmykSource, bool cmykDestination)
    {
        const int Dpi = 96;
        const int Stride = 4;
        byte[] pixels = [10, 20, 30, 255];
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Stride);
        var rgb = Profile(Srgb);
        var cmyk = Profile(Cmyk);
        await Assert.That(() => new ColorConvertedBitmap(source, cmykSource ? cmyk : rgb, cmykDestination ? cmyk : rgb, PixelFormats.Bgra32)).Throws<FileFormatException>();
    }

    /// <summary>Checks mismatches across the supported source layouts.</summary>
    /// <param name="name">The source pixel format.</param>
    /// <param name="cmykSource">Whether CMYK is the source profile.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Gray8", true)]
    [Arguments("Gray16", true)]
    [Arguments("Bgra32", true)]
    [Arguments("Pbgra32", true)]
    [Arguments("Bgr32", true)]
    [Arguments("Bgr24", true)]
    [Arguments("Rgb24", true)]
    [Arguments("Gray8", false)]
    [Arguments("Gray16", false)]
    [Arguments("Bgra32", false)]
    [Arguments("Pbgra32", false)]
    [Arguments("Bgr32", false)]
    [Arguments("Bgr24", false)]
    [Arguments("Rgb24", false)]
    public async Task CmykProfileRejectsNonCmykPixels(string name, bool cmykSource)
    {
        const int Dpi = 96;
        const int BitsPerByte = 8;
        PixelFormat format = name switch
        {
            "Gray8" => PixelFormats.Gray8,
            "Gray16" => PixelFormats.Gray16,
            "Pbgra32" => PixelFormats.Pbgra32,
            "Bgr32" => PixelFormats.Bgr32,
            "Bgr24" => PixelFormats.Bgr24,
            "Rgb24" => PixelFormats.Rgb24,
            _ => PixelFormats.Bgra32,
        };
        int stride = format.BitsPerPixel / BitsPerByte;
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, format, null, new byte[stride], stride);
        var rgb = Profile(Srgb);
        var cmyk = Profile(Cmyk);
        await Assert.That(() => new ColorConvertedBitmap(source, cmykSource ? cmyk : rgb, cmykSource ? rgb : cmyk, PixelFormats.Bgra32)).Throws<FileFormatException>();
    }

    /// <summary>Preserves WPF's unsupported-format error before a CMYK mismatch.</summary>
    /// <param name="name">The packed grayscale pixel format.</param>
    /// <param name="cmykSource">Whether the CMYK profile is the source profile.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("BlackWhite", true)]
    [Arguments("Gray2", true)]
    [Arguments("Gray4", true)]
    [Arguments("BlackWhite", false)]
    [Arguments("Gray2", false)]
    [Arguments("Gray4", false)]
    public async Task PackedGrayIsUnsupportedWithCmykProfile(string name, bool cmykSource)
    {
        const int Dpi = 96;
        PixelFormat format = name switch
        {
            "BlackWhite" => PixelFormats.BlackWhite,
            "Gray2" => PixelFormats.Gray2,
            _ => PixelFormats.Gray4,
        };
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, format, null, new byte[1], 1);
        var rgb = Profile(Srgb);
        var cmyk = Profile(Cmyk);
        await Assert.That(() => new ColorConvertedBitmap(source, cmykSource ? cmyk : rgb, cmykSource ? rgb : cmyk, PixelFormats.Bgra32)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects packed grayscale sources with RGB matrix profiles.</summary>
    /// <param name="name">The packed grayscale format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("BlackWhite")]
    [Arguments("Gray2")]
    [Arguments("Gray4")]
    public async Task PackedGrayIsUnsupportedWithRgbProfile(string name)
    {
        const int Dpi = 96;
        PixelFormat format = name switch { "BlackWhite" => PixelFormats.BlackWhite, "Gray2" => PixelFormats.Gray2, _ => PixelFormats.Gray4 };
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, format, null, new byte[1], 1);
        var context = Profile(Srgb);
        await Assert.That(() => new ColorConvertedBitmap(source, context, context, PixelFormats.Bgra32)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects RGB profiles for single-channel source pixels.</summary>
    /// <param name="profileName">The RGB matrix profile fixture.</param>
    /// <param name="wide">Whether to use Gray16 pixels.</param>
    /// <param name="premultiplied">Whether to request Pbgra32 output.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Srgb, false, false)]
    [Arguments(Adobe, false, false)]
    [Arguments(Srgb, true, false)]
    [Arguments(Adobe, true, false)]
    [Arguments(Srgb, true, true)]
    public async Task GraySourceRejectsRgbProfile(string profileName, bool wide, bool premultiplied)
    {
        const int Dpi = 96;
        const byte Sample = 128;
        byte[] pixels = wide ? [0, Sample] : [Sample];
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, wide ? PixelFormats.Gray16 : PixelFormats.Gray8, null, pixels, pixels.Length);
        var context = Profile(profileName);
        await Assert.That(() => new ColorConvertedBitmap(source, context, context, premultiplied ? PixelFormats.Pbgra32 : PixelFormats.Bgra32)).Throws<FileFormatException>();
    }

    /// <summary>Checks destination validation order for Gray16 with an RGB profile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Gray16ProfileMismatchPrecedesUnsupportedDestination()
    {
        const int Dpi = 96;
        byte[] pixels = [0, 128];
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Gray16, null, pixels, pixels.Length);
        var context = Profile(Srgb);
        await Assert.That(() => new ColorConvertedBitmap(source, context, context, PixelFormats.Gray8)).Throws<FileFormatException>();
        await Assert.That(() => new ColorConvertedBitmap(source, context, context, PixelFormats.Default)).Throws<NotSupportedException>();
    }

    /// <summary>Checks null guards and incomplete initialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingSourcesAndContextsAreRejected()
    {
        const int Dpi = 96;
        const int Stride = 4;
        byte[] pixels = [10, 20, 30, 255];
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Stride);
        var context = Profile(Srgb);
        await Assert.That(() => new ColorConvertedBitmap(null!, context, context, PixelFormats.Bgra32)).Throws<ArgumentNullException>();
        await Assert.That(() => new ColorConvertedBitmap(source, null!, context, PixelFormats.Bgra32)).Throws<ArgumentNullException>();
        await Assert.That(() => new ColorConvertedBitmap(source, context, null!, PixelFormats.Bgra32)).Throws<ArgumentNullException>();
        await Assert.That(() => new ColorConvertedBitmap(source, context, context, PixelFormats.Default)).Throws<NotSupportedException>();
        var missingSourceContext = new ColorConvertedBitmap();
        missingSourceContext.BeginInit();
        missingSourceContext.Source = source;
        missingSourceContext.DestinationColorContext = context;
        await Assert.That(() => missingSourceContext.EndInit()).Throws<InvalidOperationException>();
        var missingDestinationContext = new ColorConvertedBitmap();
        missingDestinationContext.BeginInit();
        missingDestinationContext.Source = source;
        missingDestinationContext.SourceColorContext = context;
        await Assert.That(() => missingDestinationContext.EndInit()).Throws<InvalidOperationException>();
    }

    /// <summary>Creates a context from a copied profile fixture.</summary>
    /// <param name="name">The fixture filename.</param>
    /// <returns>The context.</returns>
    private static ColorContext Profile(string name) => new(new Uri(Path.Combine(AppContext.BaseDirectory, name)));
}
