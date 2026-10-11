// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Media.Tests;

/// <summary>Tests managed transforms between gray, RGB matrix, RGB lookup table and CMYK lookup table profiles.</summary>
public sealed class IccProfileClassTransformTests
{
    /// <summary>The allowed difference of normalized values; colorants are given to four digits.</summary>
    private const float Tolerance = 0.003F;

    /// <summary>The gamma of the synthetic profiles.</summary>
    private const double Gamma = 2.5;

    /// <summary>The XYZ value of the encoded value 1.0.</summary>
    private const double XyzScale = 65_535.0 / 32_768.0;

    /// <summary>The number of channels of an RGB profile and of the connection space.</summary>
    private const int Channels = 3;

    /// <summary>The number of channels of a CMYK profile.</summary>
    private const int CmykChannels = 4;

    /// <summary>The smallest grid.</summary>
    private const int TwoPoints = 2;

    /// <summary>ICC major version 2.</summary>
    private const int VersionTwo = 2;

    /// <summary>The sRGB D50 red colorant.</summary>
    private const string Red = "0.4361 0.2225 0.0139";

    /// <summary>The sRGB D50 green colorant.</summary>
    private const string Green = "0.3851 0.7169 0.0971";

    /// <summary>The sRGB D50 blue colorant.</summary>
    private const string Blue = "0.1431 0.0606 0.7141";

    /// <summary>The unit ramp used for curves.</summary>
    private const string UnitRamp = "0 1";

    /// <summary>The D50 white point.</summary>
    private const string White = "0.9642 1 0.8249";

    /// <summary>The ink density of the CMYK profile.</summary>
    private const double Ink = 0.25;

    /// <summary>Gray values convert to equal RGB channels, and black and white stay black and white.</summary>
    /// <param name="gray">The gray value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0F)]
    [Arguments(0.5F)]
    [Arguments(0.8F)]
    [Arguments(1F)]
    public async Task GrayConvertsToNeutralRgb(float gray)
    {
        var transform = IccTransform.Create(IccProfileStages.Read(GrayProfile()), IccProfileStages.Read(MatrixProfile()));
        await Assert.That(transform.InputChannels).IsEqualTo(1);
        await Assert.That(transform.OutputChannels).IsEqualTo(Channels);
        float[] rgb = new float[Channels];
        transform.Convert([gray], rgb, 1);
        foreach (float channel in rgb)
        {
            await Assert.That(channel).IsEqualTo(gray).Within(Tolerance);
        }
    }

    /// <summary>RGB values convert to the gray of their luminance, through the gray tone curve.</summary>
    /// <param name="input">The RGB value.</param>
    /// <param name="expected">The expected gray.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("0.5 0.5 0.5", 0.5F)]
    [Arguments("1 0 0", 0.548191F)]
    [Arguments("0 1 0", 0.875353F)]
    [Arguments("0 0 1", 0.325828F)]
    public async Task RgbConvertsToLuminanceGray(string input, float expected)
    {
        var transform = IccTransform.Create(IccProfileStages.Read(MatrixProfile()), IccProfileStages.Read(GrayProfile()));
        float[] gray = new float[1];
        transform.Convert(IccSyntheticProfile.Floats(input), gray, 1);
        await Assert.That(gray[0]).IsEqualTo(expected).Within(Tolerance);
    }

    /// <summary>A lookup table profile holding the colorant matrix converts to the matrix profile as the matrix would.</summary>
    /// <param name="input">The RGB value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("0.5 0.25 0.75")]
    [Arguments("1 1 1")]
    [Arguments("0.2 0.9 0.4")]
    public async Task LutRgbConvertsToMatrixRgb(string input)
    {
        var transform = IccTransform.Create(IccProfileStages.Read(ColorantLutProfile()), IccProfileStages.Read(MatrixProfile()));
        float[] source = IccSyntheticProfile.Floats(input);
        float[] result = new float[Channels];
        transform.Convert(source, result, 1);
        for (int i = 0; i < Channels; i++)
        {
            await Assert.That(result[i]).IsEqualTo((float)Math.Pow(source[i], 1 / Gamma)).Within(Tolerance);
        }
    }

    /// <summary>The matrix profile converts to an identity lookup table profile as the scaled XYZ of its colour.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MatrixRgbConvertsToLutRgb()
    {
        var transform = IccTransform.Create(IccProfileStages.Read(MatrixProfile()), IccProfileStages.Read(IdentityLutProfile()));
        float[] source = IccSyntheticProfile.Floats("0.5 0.5 0.5");
        float[] result = new float[Channels];
        transform.Convert(source, result, 1);
        double linear = Math.Pow(source[0], Gamma);
        float[] sums = IccSyntheticProfile.Floats("0.9643 0.9999 0.8251");
        for (int i = 0; i < Channels; i++)
        {
            await Assert.That(result[i]).IsEqualTo((float)(linear * sums[i] / XyzScale)).Within(Tolerance);
        }
    }

    /// <summary>A CMYK lookup table converts to RGB through the connection space.</summary>
    /// <param name="input">The CMYK value.</param>
    /// <param name="black">The black ink of the input.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("0 0 0 0.5", 0.5)]
    [Arguments("0.9 0.1 0.3 0.5", 0.5)]
    [Arguments("0.2 0.2 0.2 0", 0)]
    [Arguments("0 0 0 1", 1)]
    public async Task CmykConvertsToRgb(string input, double black)
    {
        var transform = IccTransform.Create(IccProfileStages.Read(CmykProfile()), IccProfileStages.Read(MatrixProfile()));
        await Assert.That(transform.InputChannels).IsEqualTo(CmykChannels);
        float[] result = new float[Channels];
        transform.Convert(IccSyntheticProfile.Floats(input), result, 1);
        float expected = (float)Math.Pow((1 - black) * Ink * XyzScale, 1 / Gamma);
        foreach (float channel in result)
        {
            await Assert.That(channel).IsEqualTo(expected).Within(Tolerance);
        }
    }

    /// <summary>A profile that cannot be inverted is rejected as a destination and still works as a source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnusableDestinationsAreRejected()
    {
        var source = IccProfileStages.Read(MatrixProfile());
        var cmyk = IccProfileStages.Read(CmykProfile());
        await Assert.That(() => IccTransform.Create(source, cmyk)).Throws<NotSupportedException>();
        byte[] falling = IccSyntheticProfile.Build(
            IccSyntheticProfile.Gray,
            IccSyntheticProfile.Xyz,
            VersionTwo,
            (IccSyntheticProfile.KTrc, IccSyntheticProfile.SampledCurve(Samples("65535 0"))));
        var fallingStages = IccProfileStages.Read(falling);
        await Assert.That(() => IccTransform.Create(source, fallingStages)).Throws<NotSupportedException>();
        await Assert.That(() => IccTransform.Create(fallingStages, source)).ThrowsNothing();
        float[] flat = IccSyntheticProfile.Floats("0.1 0.1 0.1");
        byte[] singular = IccSyntheticProfile.RgbMatrix(flat, flat, flat, Gamma);
        var singularStages = IccProfileStages.Read(singular);
        await Assert.That(() => IccTransform.Create(source, singularStages)).Throws<NotSupportedException>();
    }

    /// <summary>Eight-bit conversion rounds like the float conversion, and runs longer than one chunk stay consistent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ByteConversionMatchesFloatConversion()
    {
        const int Pixels = 600;
        const int Stride = 7;
        var transform = IccTransform.Create(IccProfileStages.Read(MatrixProfile()), IccProfileStages.Read(MatrixProfile()));
        byte[] source = new byte[Pixels * Channels];
        float[] floats = new float[source.Length];
        for (int i = 0; i < source.Length; i++)
        {
            source[i] = (byte)((i * Stride) % (byte.MaxValue + 1));
            floats[i] = source[i] / (float)byte.MaxValue;
        }

        byte[] bytes = new byte[source.Length];
        float[] wide = new float[source.Length];
        transform.Convert(source, bytes, Pixels);
        transform.Convert(floats, wide, Pixels);
        for (int i = 0; i < source.Length; i++)
        {
            await Assert.That((int)bytes[i]).IsEqualTo((int)source[i]).Within(1);
            await Assert.That(wide[i]).IsEqualTo(floats[i]).Within(Tolerance);
        }
    }

    /// <summary>Parses sixteen-bit curve samples.</summary>
    /// <param name="text">The space separated samples.</param>
    /// <returns>The samples.</returns>
    private static ushort[] Samples(string text) => Array.ConvertAll(IccSyntheticProfile.Floats(text), static value => (ushort)value);

    /// <summary>Builds the gray profile.</summary>
    /// <returns>The profile bytes.</returns>
    private static byte[] GrayProfile() =>
        IccSyntheticProfile.Build(IccSyntheticProfile.Gray, IccSyntheticProfile.Xyz, VersionTwo, (IccSyntheticProfile.KTrc, IccSyntheticProfile.GammaCurve(Gamma)));

    /// <summary>Builds the RGB matrix profile.</summary>
    /// <returns>The profile bytes.</returns>
    private static byte[] MatrixProfile() =>
        IccSyntheticProfile.RgbMatrix(IccSyntheticProfile.Floats(Red), IccSyntheticProfile.Floats(Green), IccSyntheticProfile.Floats(Blue), Gamma);

    /// <summary>Builds an RGB lookup table profile whose table is the linear colorant matrix.</summary>
    /// <returns>The profile bytes.</returns>
    private static byte[] ColorantLutProfile()
    {
        float[][] colorants = [IccSyntheticProfile.Floats(Red), IccSyntheticProfile.Floats(Green), IccSyntheticProfile.Floats(Blue)];
        double[] table = new double[TwoPoints * TwoPoints * TwoPoints * Channels];
        for (int corner = 0; corner < table.Length / Channels; corner++)
        {
            for (int channel = 0; channel < Channels; channel++)
            {
                double value = 0;
                for (int input = 0; input < Channels; input++)
                {
                    value += ((corner >> (Channels - 1 - input)) & 1) * colorants[input][channel];
                }

                table[(corner * Channels) + channel] = value / XyzScale;
            }
        }

        double[] ramp = IccSyntheticProfile.Doubles(UnitRamp);
        byte[] lut = IccSyntheticProfile.Lut(wide: true, Channels, Channels, TwoPoints, ramp, table, ramp);
        return IccSyntheticProfile.Build(IccSyntheticProfile.Rgb, IccSyntheticProfile.Xyz, VersionTwo, (IccSyntheticProfile.A2B0, lut));
    }

    /// <summary>Builds an RGB lookup table profile whose tables are the identity in both directions.</summary>
    /// <returns>The profile bytes.</returns>
    private static byte[] IdentityLutProfile()
    {
        double[] ramp = IccSyntheticProfile.Doubles(UnitRamp);
        byte[] lut = IccSyntheticProfile.Lut(wide: true, Channels, Channels, TwoPoints, ramp, IccSyntheticProfile.IdentityClut(TwoPoints), ramp);
        return IccSyntheticProfile.Build(IccSyntheticProfile.Rgb, IccSyntheticProfile.Xyz, VersionTwo, (IccSyntheticProfile.A2B0, lut), (IccSyntheticProfile.B2A0, lut));
    }

    /// <summary>Builds a CMYK lookup table profile where the black ink darkens a neutral colour.</summary>
    /// <returns>The profile bytes.</returns>
    private static byte[] CmykProfile()
    {
        const int Corners = 16;
        float[] white = IccSyntheticProfile.Floats(White);
        double[] table = new double[Corners * Channels];
        for (int corner = 0; corner < Corners; corner++)
        {
            for (int channel = 0; channel < Channels; channel++)
            {
                table[(corner * Channels) + channel] = (1 - (corner & 1)) * Ink * white[channel];
            }
        }

        double[] ramp = IccSyntheticProfile.Doubles(UnitRamp);
        byte[] lut = IccSyntheticProfile.Lut(wide: true, CmykChannels, Channels, TwoPoints, ramp, table, ramp);
        return IccSyntheticProfile.Build(IccSyntheticProfile.Cmyk, IccSyntheticProfile.Xyz, VersionTwo, (IccSyntheticProfile.A2B0, lut));
    }
}
