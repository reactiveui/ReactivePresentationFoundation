// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Tests profile conversion of CMYK, 64-bit premultiplied and floating-point pixel formats.</summary>
public sealed class ColorConvertedBitmapWideFormatTests
{
    /// <summary>The number of colour channels of the XYZ connection space.</summary>
    private const int Channels = 3;

    /// <summary>The number of ink channels.</summary>
    private const int Inks = 4;

    /// <summary>The number of grid points per axis of the CMYK table.</summary>
    private const int Grid = 2;

    /// <summary>The number of corners of the four-dimensional grid.</summary>
    private const int Corners = 16;

    /// <summary>The tolerance of float samples.</summary>
    private const float Tolerance = 2e-3F;

    /// <summary>The 16-bit tolerance.</summary>
    private const int WordTolerance = 300;

    /// <summary>The bytes per float.</summary>
    private const int FloatSize = sizeof(float);

    /// <summary>The premultiplied words of the 64-bit test.</summary>
    private const string Words = "8192 16384 24576 32768";

    /// <summary>Converting floating-point pixels between two copies of the same matrix profile keeps the linear values.</summary>
    /// <param name="name">The pixel format name.</param>
    /// <param name="values">The pixel values.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Rgba128Float", "0.2 0.5 0.8 0.5")]
    [Arguments("Prgba128Float", "0.1 0.25 0.4 0.5")]
    [Arguments("Rgb128Float", "0.2 0.5 0.8 1")]
    public async Task FloatFormatsKeepLinearValuesUnderTheSameProfile(string name, string values)
    {
        PixelFormat format = PixelFormatTestData.Format(name);
        var source = PixelFormatTestData.One(format, FloatBytes(values));
        ColorContext context = Context(IccSyntheticProfile.StandardMatrix());
        var converted = new ColorConvertedBitmap(source, context, context, format);
        await Assert.That(converted.Format == format).IsTrue();
        float[] expected = IccSyntheticProfile.Floats(values);
        float[] actual = ReadFloats(converted);
        for (int i = 0; i < Inks; i++)
        {
            await Assert.That(actual[i]).IsEqualTo(expected[i]).Within(Tolerance);
        }
    }

    /// <summary>A premultiplied 64-bit pixel keeps its colour and alpha under the same profile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PremultipliedWordFormatKeepsColourAndAlpha()
    {
        int[] words = PixelFormatTestData.Ints(Words);
        byte[] bytes = new byte[words.Length * sizeof(ushort)];
        for (int i = 0; i < words.Length; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(i * sizeof(ushort)), (ushort)words[i]);
        }

        var source = PixelFormatTestData.One(PixelFormats.Prgba64, bytes);
        ColorContext context = Context(IccSyntheticProfile.StandardMatrix());
        byte[] result = PixelFormatTestData.Copy(new ColorConvertedBitmap(source, context, context, PixelFormats.Prgba64));
        for (int i = 0; i < words.Length; i++)
        {
            await Assert.That((int)BinaryPrimitives.ReadUInt16LittleEndian(result.AsSpan(i * sizeof(ushort)))).IsEqualTo(words[i]).Within(WordTolerance);
        }
    }

    /// <summary>A floating-point pixel converts to eight-bit output through the sRGB transfer function around the profile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FloatSourceConvertsToEightBitOutput()
    {
        var source = PixelFormatTestData.One(PixelFormats.Rgba128Float, FloatBytes("0 0.5 1 1"));
        ColorContext context = Context(IccSyntheticProfile.StandardMatrix());
        byte[] result = PixelFormatTestData.Copy(new ColorConvertedBitmap(source, context, context, PixelFormats.Bgra32));
        await Assert.That(PixelFormatTestData.Matches(result, "255 188 0 255")).IsTrue();
    }

    /// <summary>Gray32Float converts between gray profiles.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GrayFloatConvertsBetweenGrayProfiles()
    {
        const float Quarter = 0.25F;
        var source = PixelFormatTestData.One(PixelFormats.Gray32Float, FloatBytes("0.25"));
        ColorContext context = Context(IccSyntheticProfile.StandardGray());
        var converted = new ColorConvertedBitmap(source, context, context, PixelFormats.Gray32Float);
        await Assert.That(ReadFloats(converted)[0]).IsEqualTo(Quarter).Within(Tolerance);
    }

    /// <summary>A CMYK pixel converts to RGB through a CMYK lookup table profile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CmykSourceConvertsThroughItsProfile()
    {
        var source = PixelFormatTestData.One(PixelFormats.Cmyk32, PixelFormatTestData.Bytes("10 20 30 40"));
        var converted = new ColorConvertedBitmap(source, Context(BlackCmykProfile()), Context(IccSyntheticProfile.StandardMatrix()), PixelFormats.Bgra32);
        await Assert.That(PixelFormatTestData.Matches(PixelFormatTestData.Copy(converted), "0 0 0 255")).IsTrue();
    }

    /// <summary>RGB profiles do not match CMYK pixels on either side.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RgbProfilesDoNotMatchCmykPixels()
    {
        ColorContext rgb = Context(IccSyntheticProfile.StandardMatrix());
        var cmyk = PixelFormatTestData.One(PixelFormats.Cmyk32, PixelFormatTestData.Bytes("0 0 0 0"));
        var bgra = PixelFormatTestData.One(PixelFormats.Bgra32, PixelFormatTestData.Bytes("0 0 0 255"));
        await Assert.That(() => new ColorConvertedBitmap(cmyk, rgb, rgb, PixelFormats.Bgra32)).Throws<FileFormatException>();
        await Assert.That(() => new ColorConvertedBitmap(bgra, rgb, rgb, PixelFormats.Cmyk32)).Throws<FileFormatException>();
    }

    /// <summary>Builds the bytes of a one pixel float bitmap from space separated values.</summary>
    /// <param name="values">The values.</param>
    /// <returns>The bytes.</returns>
    private static byte[] FloatBytes(string values)
    {
        string[] parts = values.Split(' ');
        byte[] bytes = new byte[parts.Length * FloatSize];
        for (int i = 0; i < parts.Length; i++)
        {
            BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(i * FloatSize), float.Parse(parts[i], CultureInfo.InvariantCulture));
        }

        return bytes;
    }

    /// <summary>Reads the floats of a one pixel bitmap.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The float values.</returns>
    private static float[] ReadFloats(BitmapSource bitmap)
    {
        byte[] bytes = PixelFormatTestData.Copy(bitmap);
        float[] values = new float[bytes.Length / FloatSize];
        for (int i = 0; i < values.Length; i++)
        {
            values[i] = BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(i * FloatSize));
        }

        return values;
    }

    /// <summary>Creates a colour context from profile bytes.</summary>
    /// <param name="profile">The profile bytes.</param>
    /// <returns>The colour context.</returns>
    private static ColorContext Context(byte[] profile)
    {
        string path = Path.Combine(Path.GetTempPath(), $"{Path.GetRandomFileName()}.icc");
        File.WriteAllBytes(path, profile);
        try
        {
            return new(new Uri(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Builds a CMYK lookup table profile that maps every ink combination to black.</summary>
    /// <returns>The profile bytes.</returns>
    private static byte[] BlackCmykProfile()
    {
        double[] ramp = IccSyntheticProfile.Doubles("0 1");
        byte[] lut = IccSyntheticProfile.Lut(wide: true, Inks, Channels, Grid, ramp, new double[Corners * Channels], ramp);
        return IccSyntheticProfile.Build(IccSyntheticProfile.Cmyk, IccSyntheticProfile.Xyz, Grid, (IccSyntheticProfile.A2B0, lut));
    }
}
