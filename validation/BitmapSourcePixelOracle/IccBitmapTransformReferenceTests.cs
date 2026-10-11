// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Security.Cryptography;
using System.Windows.Media;
#if WPF_ORACLE
using System.Windows.Media.Imaging;
#endif

namespace RPF.Media.Tests;

/// <summary>Compares ICC bitmap profile pairs with WPF 10.0.13 reference pixels.</summary>
public sealed class IccBitmapTransformReferenceTests
{
    /// <summary>The first sampled sRGB profile.</summary>
    private const string Srgb = "sRGB-v2-nano.icc";

    /// <summary>The Adobe-compatible RGB profile.</summary>
    private const string Adobe = "AdobeCompat-v2.icc";

    /// <summary>The parametric sRGB profile.</summary>
    private const string SrgbV4 = "sRGB-v4.icc";

#if !WPF_ORACLE
    /// <summary>The allowed center-sample difference for the managed path.</summary>
    private const int PortableTolerance = 3;
#endif

    /// <summary>Gets the expected maximum difference for the sampled profile pairs.</summary>
    private static int Tolerance =>
#if WPF_ORACLE
        0;
#else
        OperatingSystem.IsWindows() ? 0 : PortableTolerance;
#endif

    /// <summary>Checks profile direction, channel order and transparent RGB preservation.</summary>
    /// <param name="source">The source profile filename.</param>
    /// <param name="destination">The destination profile filename.</param>
    /// <param name="blue">WPF's output blue byte.</param>
    /// <param name="green">WPF's output green byte.</param>
    /// <param name="red">WPF's output red byte.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Srgb, Srgb, 191, 63, 128)]
    [Arguments(Srgb, Adobe, 187, 65, 114)]
    [Arguments(Srgb, SrgbV4, 191, 63, 128)]
    [Arguments(Adobe, Srgb, 196, 61, 146)]
    [Arguments(Adobe, Adobe, 191, 63, 128)]
    [Arguments(Adobe, SrgbV4, 196, 61, 146)]
    [Arguments(SrgbV4, Srgb, 191, 63, 128)]
    [Arguments(SrgbV4, Adobe, 187, 65, 114)]
    [Arguments(SrgbV4, SrgbV4, 191, 63, 128)]
    public async Task ProfilePairPreservesAlpha(string source, string destination, byte blue, byte green, byte red)
    {
        const int Width = 3;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const byte PartialAlpha = 128;
        byte[] pixels = [191, 64, 128, byte.MaxValue, 191, 64, 128, PartialAlpha, 191, 64, 128, 0];
        byte[] original = (byte[])pixels.Clone();
        byte[] actual = Convert(source, destination, pixels, Width);
        for (int pixel = 0; pixel < Width; pixel++)
        {
            int offset = pixel * Channels;
            await Assert.That(Math.Abs(actual[offset] - blue)).IsLessThanOrEqualTo(Tolerance);
            await Assert.That(Math.Abs(actual[offset + 1] - green)).IsLessThanOrEqualTo(Tolerance);
            await Assert.That(Math.Abs(actual[offset + RedOffset] - red)).IsLessThanOrEqualTo(Tolerance);
            await Assert.That(actual[offset + AlphaOffset]).IsEqualTo(pixels[offset + AlphaOffset]);
        }

        await Assert.That(pixels.SequenceEqual(original)).IsTrue();
    }

    /// <summary>Records a known gamut-edge difference in the managed approximation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WideGamutEdgeHasDocumentedPlatformDifference()
    {
        byte[] pixels = [192, 112, 64, byte.MaxValue];
        byte[] actual = Convert(Adobe, Srgb, pixels, 1);
        byte[] expected = [196, 112, 27, byte.MaxValue];
#if !WPF_ORACLE
        const int RedOffset = 2;
        const byte ManagedRed = 5;
        if (!OperatingSystem.IsWindows())
        {
            expected[RedOffset] = ManagedRed;
        }
#endif
        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Checks the verified Windows WIC output across a 17-cubed color grid.</summary>
    /// <param name="source">The source profile filename.</param>
    /// <param name="destination">The destination profile filename.</param>
    /// <param name="expectedHash">The WPF reference SHA-256.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Srgb, Srgb, "7833CD1BB57CCB47D94D161CBBD02E6C71ACEEB77E14063037CD7F26866DF909")]
    [Arguments(Srgb, Adobe, "C3936726319A1873465E033C22566F65E62F70C95C7ED5026B4C22B822F2511A")]
    [Arguments(Srgb, SrgbV4, "B946D12FC74EE99D5A6C318B1F979C419070A9E11C0F82BE33F4557DCDE0F96B")]
    [Arguments(Adobe, Srgb, "D0C9B2D48633B2785B688701F3E9CCD48A6E719CE25E09D73C54DACB75C733E5")]
    [Arguments(Adobe, Adobe, "A754141FAEF150BE4A0E4507A3BBAAA19353A9556D3D7BFA1990F39DD78A71C9")]
    [Arguments(Adobe, SrgbV4, "C88D93BAF1537EB51AB630A070FBA254C18DB03B36D6D1AC4C906AC7BA604387")]
    [Arguments(SrgbV4, Srgb, "C72D215DBC7B96B30ECC00F355B74CBE99B0C8A08AC332C65ECF80E614631481")]
    [Arguments(SrgbV4, Adobe, "CB97C1A4624C24161CA795B4E11961A1F899CE8C1B146F82EBE5D72505E8834E")]
    [Arguments(SrgbV4, SrgbV4, "4A2091E3BD5226F24E3E36EE04D838316402ABF1FC6D6B2F7039AA69385C29F2")]
    public async Task WindowsGridMatchesWpf(string source, string destination, string expectedHash)
    {
        Skip.Unless(
            OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("RPF_WPF_ICC_GRID_REFERENCE") == "1",
            "The stored WIC grid reference is opt-in because Windows color-management configurations can differ.");

        const int Levels = 17;
        const int Step = 16;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int Width = Levels * Levels * Levels;
        byte[] pixels = new byte[Width * Channels];
        int offset = 0;
        for (int blue = 0; blue < Levels; blue++)
        {
            for (int green = 0; green < Levels; green++)
            {
                for (int red = 0; red < Levels; red++)
                {
                    pixels[offset] = (byte)Math.Min(blue * Step, byte.MaxValue);
                    pixels[offset + 1] = (byte)Math.Min(green * Step, byte.MaxValue);
                    pixels[offset + RedOffset] = (byte)Math.Min(red * Step, byte.MaxValue);
                    pixels[offset + AlphaOffset] = byte.MaxValue;
                    offset += Channels;
                }
            }
        }

        byte[] converted = Convert(source, destination, pixels, Width);
        await Assert.That(System.Convert.ToHexString(SHA256.HashData(converted))).IsEqualTo(expectedHash);
    }

#if !WPF_ORACLE
    /// <summary>Checks row layout, independent buffers and input validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RowsAndInvalidBuffersAreHandled()
    {
        const int Width = 2;
        const int Height = 2;
        byte[] pixels = [191, 64, 128, 255, 0, 32, 0, 128, 192, 112, 64, 0, 10, 20, 30, 1];
        byte[] original = (byte[])pixels.Clone();
        byte[] source = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, Adobe));
        byte[] destination = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, Srgb));
        byte[] rows = IccBitmapColorTransform.Convert(source, destination, pixels, Width, Height);
        byte[] line = IccBitmapColorTransform.Convert(source, destination, pixels, Width * Height, 1);
        await Assert.That(rows.SequenceEqual(line)).IsTrue();
        await Assert.That(pixels.SequenceEqual(original)).IsTrue();
        await Assert.That(ReferenceEquals(rows, pixels)).IsFalse();
        await Assert.That(() => IccBitmapColorTransform.Convert(source, destination, pixels, 0, Height)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => IccBitmapColorTransform.Convert(source, destination, pixels, Width, 1)).Throws<ArgumentException>();
    }
#endif

    /// <summary>Uses the WPF oracle or RPF's bitmap transform for the same pixels.</summary>
    /// <param name="source">The source profile filename.</param>
    /// <param name="destination">The destination profile filename.</param>
    /// <param name="pixels">The input BGRA pixels.</param>
    /// <param name="width">The pixel width.</param>
    /// <returns>The converted BGRA bytes.</returns>
    private static byte[] Convert(string source, string destination, byte[] pixels, int width)
    {
        const int Channels = 4;
        const int Dpi = 96;
        string sourcePath = Path.Combine(AppContext.BaseDirectory, source);
        string destinationPath = Path.Combine(AppContext.BaseDirectory, destination);
#if WPF_ORACLE
        var bitmap = BitmapSource.Create(width, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, width * Channels);
        var converted = new ColorConvertedBitmap(bitmap, new ColorContext(new Uri(sourcePath)), new ColorContext(new Uri(destinationPath)), PixelFormats.Bgra32);
        byte[] result = new byte[pixels.Length];
        converted.CopyPixels(result, width * Channels, 0);
        return result;
#else
        _ = Dpi;
        _ = Channels;
        return IccBitmapColorTransform.Convert(File.ReadAllBytes(sourcePath), File.ReadAllBytes(destinationPath), pixels, width, 1);
#endif
    }
}
