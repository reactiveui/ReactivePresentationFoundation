// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Media.Tests;

/// <summary>Tests the stages of the managed ICC colour pipeline and the reader that builds them from profile bytes.</summary>
public sealed class IccPipelineStageTests
{
    /// <summary>The allowed difference of normalized values.</summary>
    private const float Tolerance = 0.0002F;

    /// <summary>A gamma of 2.5, which is exactly representable as u8Fixed8.</summary>
    private const double Gamma = 2.5;

    /// <summary>The XYZ value of the encoded value 1.0.</summary>
    private const float XyzScale = 65_535F / 32_768F;

    /// <summary>The D50 white point.</summary>
    private const string White = "0.9642 1 0.8249";

    /// <summary>The number of channels of an RGB profile and of the connection space.</summary>
    private const int Channels = 3;

    /// <summary>The number of channels of a CMYK profile.</summary>
    private const int CmykChannels = 4;

    /// <summary>The smallest grid.</summary>
    private const int TwoPoints = 2;

    /// <summary>ICC major version 2.</summary>
    private const int VersionTwo = 2;

    /// <summary>ICC major version 4.</summary>
    private const int VersionFour = 4;

    /// <summary>The unit ramp used for curves.</summary>
    private const string UnitRamp = "0 1";

    /// <summary>Three ones.</summary>
    private const string Ones = "1 1 1";

    /// <summary>Three zeros.</summary>
    private const string Zeros = "0 0 0";

    /// <summary>The version 4 Lab encoding of the white point.</summary>
    private const string LabWhite = "1 0.5019608 0.5019608";

    /// <summary>The identity curve samples.</summary>
    private const string Ramp = "0 65535";

    /// <summary>The bias of the affine lookup table with one input.</summary>
    private static readonly float[] BiasOne = [0.25F, 1F];

    /// <summary>The weights of the affine lookup table with one input.</summary>
    private static readonly float[] WeightsOne = [0.5F, -1F];

    /// <summary>The bias of the affine lookup table with three inputs.</summary>
    private static readonly float[] BiasThree = [0.1F, 0F, 0.05F];

    /// <summary>The weights of the affine lookup table with three inputs.</summary>
    private static readonly float[] WeightsThree = [0.5F, 0.2F, 0F, 0F, 0F, 0.9F, 0.3F, 0.3F, 0.3F];

    /// <summary>The bias of the affine lookup table with four inputs.</summary>
    private static readonly float[] BiasFour = [0.7F, 0F, 0.1F];

    /// <summary>The weights of the affine lookup table with four inputs.</summary>
    private static readonly float[] WeightsFour = [-0.5F, 0F, 0F, 0.1F, 0F, 0.2F, 0F, 0F, 0F, 0F, 0.4F, 0F];

    /// <summary>A gamma curve, a sampled curve and the parametric curves evaluate as specified.</summary>
    /// <param name="kind">The curve kind.</param>
    /// <param name="input">The input.</param>
    /// <param name="expected">The expected output.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("gamma", 0.5F, 0.1767767F)]
    [Arguments("gamma", 0.1F, 0.0031623F)]
    [Arguments("gamma", 1F, 1F)]
    [Arguments("sampled", 0.25F, 0.5F)]
    [Arguments("sampled", 0.5F, 1F)]
    [Arguments("sampled", 1F, 0F)]
    [Arguments("srgb", 0.02F, 0.001548F)]
    [Arguments("srgb", 0.5F, 0.2140411F)]
    [Arguments("shifted", 0.5F, 0.375F)]
    [Arguments("shifted", 0.125F, 0.125F)]
    public async Task CurvesEvaluateAsSpecified(string kind, float input, float expected)
    {
        await Assert.That(Math.Abs(CurveOf(kind).Evaluate(input) - expected)).IsLessThan(Tolerance);
    }

    /// <summary>The inverse of a curve returns the input, also near black where a gamma curve is steep.</summary>
    /// <param name="input">The input.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0F)]
    [Arguments(0.001F)]
    [Arguments(0.01F)]
    [Arguments(0.1F)]
    [Arguments(0.5F)]
    [Arguments(0.9F)]
    [Arguments(1F)]
    public async Task CurveInverseReturnsTheInput(float input)
    {
        var curve = CurveOf("gamma");
        await Assert.That(Math.Abs(curve.EvaluateInverse(curve.Evaluate(input)) - input)).IsLessThan(Tolerance);
    }

    /// <summary>Only a curve that never decreases can be a destination curve.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MonotoneCurvesAreDetected()
    {
        var falling = IccCurve.Parse(IccSyntheticProfile.SampledCurve(Samples("65535 0")), out _);
        await Assert.That(falling.IsMonotone()).IsFalse();
        await Assert.That(CurveOf("gamma").IsMonotone()).IsTrue();
        await Assert.That(CurveOf("srgb").IsMonotone()).IsTrue();
    }

    /// <summary>A matrix stage multiplies and offsets, and the inverse matrix undoes it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MatrixStageAppliesAndInverts()
    {
        const string Matrix = "2 0 1 0 3 0 1 0 4";
        double[] matrix = IccSyntheticProfile.Doubles(Matrix);
        double[] inverse = new double[matrix.Length];
        await Assert.That(IccMatrixStage.TryInvert(matrix, inverse)).IsTrue();
        var forward = new IccMatrixStage(matrix, IccSyntheticProfile.Doubles("0.5 0 0"));
        await AssertClose(Run([forward], "0.1 0.2 0.3"), "1 0.6 1.3");
        await AssertClose(Run([new IccMatrixStage(inverse, IccSyntheticProfile.Doubles(Zeros))], "0.5 0.6 1.3"), "0.1 0.2 0.3");
        await Assert.That(IccMatrixStage.TryInvert(new double[matrix.Length], inverse)).IsFalse();
    }

    /// <summary>Lookup tables holding an affine map reproduce it for one, three and four inputs.</summary>
    /// <param name="kind">The table kind.</param>
    /// <param name="input">The input channels.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("one", "0.5")]
    [Arguments("one", "0.9")]
    [Arguments("three", "0.13 0.77 0.41")]
    [Arguments("three", "0.9 0.02 1")]
    [Arguments("three", "0.5 0.5 0.5")]
    [Arguments("three", "0 0 0")]
    [Arguments("three", Ones)]
    [Arguments("four", "0.13 0.77 0.41 0.37")]
    [Arguments("four", "1 0 1 0.5")]
    [Arguments("four", "0 0 0 1")]
    public async Task ClutStagesReproduceAffineMaps(string kind, string input)
    {
        const int Grid = 5;
        (float[] bias, float[] weights) = kind switch
        {
            "one" => (BiasOne, WeightsOne),
            "three" => (BiasThree, WeightsThree),
            _ => (BiasFour, WeightsFour),
        };
        float[] values = IccSyntheticProfile.Floats(input);
        int[] grid = new int[values.Length];
        Array.Fill(grid, Grid);
        var stage = new IccClutStage(grid, bias.Length, AffineTable(grid, bias, weights));
        float[] expected = new float[bias.Length];
        for (int o = 0; o < bias.Length; o++)
        {
            expected[o] = bias[o];
            for (int i = 0; i < values.Length; i++)
            {
                expected[o] += weights[(o * values.Length) + i] * values[i];
            }
        }

        await AssertClose(Run([stage], input), expected);
    }

    /// <summary>The three Lab and XYZ encodings decode white to the D50 white point.</summary>
    /// <param name="name">The name of the encoding.</param>
    /// <param name="input">The normalized encoded white.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(nameof(IccPcsEncoding.LabLegacy), "0.9961089 0.5000076 0.5000076")]
    [Arguments(nameof(IccPcsEncoding.LabV4), LabWhite)]
    [Arguments(nameof(IccPcsEncoding.Xyz), "0.4821074 0.5000076 0.4124563")]
    public async Task PcsEncodingsDecodeWhite(string name, string input)
    {
        var encoding = Enum.Parse<IccPcsEncoding>(name);
        await AssertClose(Run([new IccPcsStage(encoding, toXyz: true)], input), White);
    }

    /// <summary>The white point encodes to the version 4 Lab white.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task WhiteEncodesToLabWhite() => AssertClose(Run([new IccPcsStage(IccPcsEncoding.LabV4, toXyz: false)], White), LabWhite);

    /// <summary>Converting XYZ to Lab and back returns the colour.</summary>
    /// <param name="x">X.</param>
    /// <param name="y">Y.</param>
    /// <param name="z">Z.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.5, 0.4, 0.3)]
    [Arguments(0.001, 0.001, 0.001)]
    [Arguments(0.9642, 1.0, 0.8249)]
    public async Task LabAndXyzRoundTrip(double x, double y, double z)
    {
        var (l, a, b) = IccPcsStage.XyzToLab(x, y, z);
        var (rx, ry, rz) = IccPcsStage.LabToXyz(l, a, b);
        await Assert.That(Math.Abs(rx - x)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(ry - y)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(rz - z)).IsLessThan(Tolerance);
    }

    /// <summary>A gray profile with a gamma curve maps gray to a neutral XYZ and back.</summary>
    /// <param name="gray">The gray value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.5F)]
    [Arguments(0.1F)]
    [Arguments(1F)]
    public async Task GrayProfileUsesItsTrc(float gray)
    {
        byte[] profile = IccSyntheticProfile.Build(IccSyntheticProfile.Gray, IccSyntheticProfile.Xyz, VersionTwo, (IccSyntheticProfile.KTrc, IccSyntheticProfile.GammaCurve(Gamma)));
        var stages = IccProfileStages.Read(profile);
        await Assert.That(stages.Space).IsEqualTo(IccColorSpace.Gray);
        await Assert.That(stages.Channels).IsEqualTo(1);
        float[] xyz = Run(stages.ToPcs, [gray]);
        float y = (float)Math.Pow(gray, Gamma);
        await AssertClose(xyz, [(float)IccSyntheticProfile.WhiteX * y, y, (float)IccSyntheticProfile.WhiteZ * y]);
        await AssertClose(Run(stages.FromPcs!, xyz), [gray]);
    }

    /// <summary>An RGB matrix and tone curve profile maps white to its colorant sum and back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RgbMatrixProfileUsesColorants()
    {
        float[] red = IccSyntheticProfile.Floats("0.4 0.2 0");
        float[] green = IccSyntheticProfile.Floats("0.3 0.7 0.1");
        float[] blue = IccSyntheticProfile.Floats("0.2 0.1 0.7");
        var stages = IccProfileStages.Read(IccSyntheticProfile.RgbMatrix(red, green, blue, Gamma));
        await AssertClose(Run(stages.ToPcs, Ones), "0.9 1 0.8");
        await AssertClose(Run(stages.FromPcs!, Run(stages.ToPcs, "0.2 0.6 0.9")), "0.2 0.6 0.9");
    }

    /// <summary>An identity lut16 RGB profile with an XYZ connection space maps device values to the scaled XYZ.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Lut16ProfileWithXyzPcs()
    {
        double[] ramp = IccSyntheticProfile.Doubles(UnitRamp);
        byte[] lut = IccSyntheticProfile.Lut(wide: true, Channels, Channels, TwoPoints, ramp, IccSyntheticProfile.IdentityClut(TwoPoints), ramp);
        byte[] profile = IccSyntheticProfile.Build(IccSyntheticProfile.Rgb, IccSyntheticProfile.Xyz, VersionTwo, (IccSyntheticProfile.A2B0, lut), (IccSyntheticProfile.B2A0, lut));
        var stages = IccProfileStages.Read(profile);
        float[] device = IccSyntheticProfile.Floats("0.25 0.5 1");
        float[] xyz = Run(stages.ToPcs, device);
        await AssertClose(xyz, Scaled(device, XyzScale));
        await AssertClose(Run(stages.FromPcs!, xyz), device);
    }

    /// <summary>A lut8 profile with a Lab connection space decodes the eight-bit Lab encoding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Lut8ProfileWithLabPcs()
    {
        const int Entries = 256;
        const int Last = 255;
        var ramp = new double[Entries];
        for (int i = 0; i < ramp.Length; i++)
        {
            ramp[i] = i / (double)Last;
        }

        byte[] lut = IccSyntheticProfile.Lut(wide: false, Channels, Channels, TwoPoints, ramp, IccSyntheticProfile.IdentityClut(TwoPoints), ramp);
        byte[] profile = IccSyntheticProfile.Build(IccSyntheticProfile.Rgb, IccSyntheticProfile.Lab, VersionTwo, (IccSyntheticProfile.A2B0, lut));
        var stages = IccProfileStages.Read(profile);
        await Assert.That(stages.FromPcs is null).IsTrue();
        await AssertClose(Run(stages.ToPcs, LabWhite), White);
    }

    /// <summary>A lutAToB tag applies its A curves, table, M curves, matrix and B curves in that order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LutAToBAppliesElementsInOrder()
    {
        byte[] identity = IccSyntheticProfile.SampledCurve(Samples(Ramp));
        byte[] square = IccSyntheticProfile.GammaCurve(Gamma);
        byte[]?[] elements =
        [
            IccSyntheticProfile.CurveSet(identity, identity, identity),
            IccSyntheticProfile.MatrixElement(IccSyntheticProfile.Doubles("1 0 0 0 1 0 0 0 1 0.1 0 0")),
            IccSyntheticProfile.CurveSet(identity, identity, identity),
            IccSyntheticProfile.ClutElement(Grid(TwoPoints, Channels), IccSyntheticProfile.IdentityClut(TwoPoints)),
            IccSyntheticProfile.CurveSet(square, identity, identity),
        ];
        byte[] lut = IccSyntheticProfile.MultiProcess(true, Channels, Channels, elements);
        byte[] profile = IccSyntheticProfile.Build(IccSyntheticProfile.Rgb, IccSyntheticProfile.Xyz, VersionFour, (IccSyntheticProfile.A2B0, lut));
        var stages = IccProfileStages.Read(profile);
        float[] source = IccSyntheticProfile.Floats("0.5 0.25 0.75");
        float offset = IccSyntheticProfile.Floats("0.1")[0];
        float[] xyz = Run(stages.ToPcs, source);
        await AssertClose(xyz, Scaled([(float)Math.Pow(source[0], Gamma) + offset, source[1], source[Channels - 1]], XyzScale));
    }

    /// <summary>A lutBToA tag runs its elements in the reverse order and encodes version 4 Lab.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LutBToAIsTheReverseOrder()
    {
        byte[] identity = IccSyntheticProfile.SampledCurve(Samples(Ramp));
        byte[] square = IccSyntheticProfile.GammaCurve(Gamma);
        byte[] identityCurves = IccSyntheticProfile.CurveSet(identity, identity, identity);
        byte[] toPcs = IccSyntheticProfile.MultiProcess(true, Channels, Channels, [identityCurves, null, null, null, null]);
        byte[] clut = IccSyntheticProfile.ClutElement(Grid(TwoPoints, Channels), IccSyntheticProfile.IdentityClut(TwoPoints));
        byte[]?[] reverse = [identityCurves, null, null, clut, IccSyntheticProfile.CurveSet(square, square, square)];
        byte[] fromPcs = IccSyntheticProfile.MultiProcess(false, Channels, Channels, reverse);
        byte[] profile = IccSyntheticProfile.Build(IccSyntheticProfile.Rgb, IccSyntheticProfile.Lab, VersionFour, (IccSyntheticProfile.A2B0, toPcs), (IccSyntheticProfile.B2A0, fromPcs));
        var stages = IccProfileStages.Read(profile);
        float[] device = Run(stages.FromPcs!, Run(stages.ToPcs, LabWhite));
        float chroma = (float)Math.Pow(IccSyntheticProfile.Floats(LabWhite)[1], Gamma);
        await AssertClose(device, [1F, chroma, chroma]);
    }

    /// <summary>The rendering intent chooses between the lookup tags and missing tags fall back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IntentSelectsTheLookupTag()
    {
        const float Dark = 0.5F;
        double[] ramp = IccSyntheticProfile.Doubles(UnitRamp);
        double[] dark = IccSyntheticProfile.IdentityClut(TwoPoints);
        for (int index = 0; index < dark.Length; index++)
        {
            dark[index] *= Dark;
        }

        byte[] perceptual = IccSyntheticProfile.Lut(wide: true, Channels, Channels, TwoPoints, ramp, IccSyntheticProfile.IdentityClut(TwoPoints), ramp);
        byte[] relative = IccSyntheticProfile.Lut(wide: true, Channels, Channels, TwoPoints, ramp, dark, ramp);
        byte[] both = IccSyntheticProfile.Build(IccSyntheticProfile.Rgb, IccSyntheticProfile.Xyz, VersionTwo, (IccSyntheticProfile.A2B0, perceptual), (IccSyntheticProfile.A2B1, relative));
        byte[] only = IccSyntheticProfile.Build(IccSyntheticProfile.Rgb, IccSyntheticProfile.Xyz, VersionTwo, (IccSyntheticProfile.A2B1, relative));
        await AssertClose(Run(IccProfileStages.Read(both).ToPcs, Ones), Scaled(IccSyntheticProfile.Floats(Ones), XyzScale));
        await AssertClose(Run(IccProfileStages.Read(both, IccProfileStages.RelativeColorimetric).ToPcs, Ones), Scaled(IccSyntheticProfile.Floats(Ones), XyzScale * Dark));
        await AssertClose(Run(IccProfileStages.Read(only).ToPcs, Ones), Scaled(IccSyntheticProfile.Floats(Ones), XyzScale * Dark));
    }

    /// <summary>A CMYK lut16 profile with a known affine mapping converts four channels to XYZ.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CmykLut16Profile()
    {
        const float Ink = 0.25F;
        const int Corners = 16;
        double[] table = new double[Corners * Channels];
        for (int corner = 0; corner < Corners; corner++)
        {
            for (int channel = 0; channel < Channels; channel++)
            {
                int ink = (corner >> (Channels - channel)) & 1;
                int black = corner & 1;
                table[(corner * Channels) + channel] = (1 - ((ink + black) / (double)TwoPoints)) * Ink;
            }
        }

        double[] ramp = IccSyntheticProfile.Doubles(UnitRamp);
        byte[] lut = IccSyntheticProfile.Lut(wide: true, CmykChannels, Channels, TwoPoints, ramp, table, ramp);
        var stages = IccProfileStages.Read(IccSyntheticProfile.Build(IccSyntheticProfile.Cmyk, IccSyntheticProfile.Xyz, VersionTwo, (IccSyntheticProfile.A2B0, lut)));
        await Assert.That(stages.Space).IsEqualTo(IccColorSpace.Cmyk);
        await Assert.That(stages.Channels).IsEqualTo(CmykChannels);
        await Assert.That(stages.FromPcs is null).IsTrue();
        await AssertClose(Run(stages.ToPcs, "0.2 0.4 0.6 0.5"), Scaled(IccSyntheticProfile.Floats("0.1625 0.1375 0.1125"), XyzScale));
    }

    /// <summary>Malformed or unsupported profiles are rejected with the documented exceptions and never read out of bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedProfilesAreRejected()
    {
        const int FirstTagOffsetLastByte = 139;
        const int VersionByte = 8;
        const byte Version = 3;
        const int Step = 7;
        double[] ramp = IccSyntheticProfile.Doubles(UnitRamp);
        byte[] lut = IccSyntheticProfile.Lut(wide: true, Channels, Channels, Channels, ramp, IccSyntheticProfile.IdentityClut(TwoPoints), ramp);
        byte[] truncated = IccSyntheticProfile.Build(IccSyntheticProfile.Rgb, IccSyntheticProfile.Xyz, VersionTwo, (IccSyntheticProfile.A2B0, lut));
        await Assert.That(() => IccProfileStages.Read(truncated)).Throws<FormatException>();
        byte[] good = IccSyntheticProfile.Build(IccSyntheticProfile.Gray, IccSyntheticProfile.Xyz, VersionTwo, (IccSyntheticProfile.KTrc, IccSyntheticProfile.GammaCurve(Gamma)));
        byte[] badOffset = (byte[])good.Clone();
        badOffset[FirstTagOffsetLastByte] = byte.MaxValue;
        await Assert.That(() => IccProfileStages.Read(badOffset)).Throws<FormatException>();
        byte[] version3 = (byte[])good.Clone();
        version3[VersionByte] = Version;
        await Assert.That(() => IccProfileStages.Read(version3)).Throws<NotSupportedException>();
        byte[] labSpace = IccSyntheticProfile.Build(IccSyntheticProfile.Lab, IccSyntheticProfile.Xyz, VersionTwo, (IccSyntheticProfile.KTrc, IccSyntheticProfile.GammaCurve(Gamma)));
        await Assert.That(() => IccProfileStages.Read(labSpace)).Throws<NotSupportedException>();
        byte[] noTransform = IccSyntheticProfile.Build(IccSyntheticProfile.Cmyk, IccSyntheticProfile.Xyz, VersionTwo, (IccSyntheticProfile.KTrc, IccSyntheticProfile.GammaCurve(Gamma)));
        await Assert.That(() => IccProfileStages.Read(noTransform)).Throws<NotSupportedException>();
        for (int length = 0; length < good.Length; length += Step)
        {
            byte[] cut = good[..length];
            await Assert.That(() => IccProfileStages.Read(cut)).Throws<FormatException>();
        }
    }

    /// <summary>Parses sixteen-bit curve samples.</summary>
    /// <param name="text">The space separated samples.</param>
    /// <returns>The samples.</returns>
    private static ushort[] Samples(string text) => Array.ConvertAll(IccSyntheticProfile.Floats(text), static value => (ushort)value);

    /// <summary>Creates an array of equal grid sizes.</summary>
    /// <param name="points">The grid points.</param>
    /// <param name="inputs">The input channels.</param>
    /// <returns>The grid.</returns>
    private static int[] Grid(int points, int inputs)
    {
        int[] grid = new int[inputs];
        Array.Fill(grid, points);
        return grid;
    }

    /// <summary>Multiplies values by a factor.</summary>
    /// <param name="values">The values.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The scaled values.</returns>
    private static float[] Scaled(float[] values, float factor)
    {
        float[] result = new float[values.Length];
        for (int i = 0; i < values.Length; i++)
        {
            result[i] = values[i] * factor;
        }

        return result;
    }

    /// <summary>Creates a curve of a named kind.</summary>
    /// <param name="kind">The kind: gamma, sampled, srgb or shifted.</param>
    /// <returns>The curve.</returns>
    private static IccCurve CurveOf(string kind)
    {
        const int OffsetFunction = 3;
        const int ShiftedFunction = 4;
        byte[] tag = kind switch
        {
            "gamma" => IccSyntheticProfile.GammaCurve(Gamma),
            "sampled" => IccSyntheticProfile.SampledCurve(Samples("0 65535 0")),
            "srgb" => IccSyntheticProfile.ParametricCurve(OffsetFunction, IccSyntheticProfile.Doubles("2.4 0.9478673 0.0521327 0.0773994 0.04045")),
            _ => IccSyntheticProfile.ParametricCurve(ShiftedFunction, IccSyntheticProfile.Doubles("2 1 0 0.5 0.25 0.125 0.0625")),
        };
        return IccCurve.Parse(tag, out _);
    }

    /// <summary>Builds an affine lookup table.</summary>
    /// <param name="grid">The grid points of each input.</param>
    /// <param name="bias">The constant of each output.</param>
    /// <param name="weights">The weights of each output for each input, row per output.</param>
    /// <returns>The table with the first input varying slowest.</returns>
    private static float[] AffineTable(int[] grid, float[] bias, float[] weights)
    {
        int entries = bias.Length;
        foreach (int points in grid)
        {
            entries *= points;
        }

        float[] table = new float[entries];
        int[] position = new int[grid.Length];
        for (int pixel = 0; pixel < entries / bias.Length; pixel++)
        {
            for (int o = 0; o < bias.Length; o++)
            {
                float value = bias[o];
                for (int i = 0; i < grid.Length; i++)
                {
                    value += weights[(o * grid.Length) + i] * position[i] / (grid[i] - 1);
                }

                table[(pixel * bias.Length) + o] = value;
            }

            for (int i = grid.Length - 1; i >= 0; i--)
            {
                position[i]++;
                if (position[i] < grid[i])
                {
                    break;
                }

                position[i] = 0;
            }
        }

        return table;
    }

    /// <summary>Runs one pixel through every stage.</summary>
    /// <param name="stages">The stages.</param>
    /// <param name="input">The input channels.</param>
    /// <returns>The output channels.</returns>
    private static float[] Run(IIccStage[] stages, float[] input)
    {
        float[] current = input;
        foreach (IIccStage stage in stages)
        {
            float[] next = new float[stage.OutputChannels];
            stage.Apply(current, next, 1);
            current = next;
        }

        return current;
    }

    /// <summary>Runs one pixel given as text through every stage.</summary>
    /// <param name="stages">The stages.</param>
    /// <param name="input">The space separated input channels.</param>
    /// <returns>The output channels.</returns>
    private static float[] Run(IIccStage[] stages, string input) => Run(stages, IccSyntheticProfile.Floats(input));

    /// <summary>Asserts that two channel lists agree within the tolerance.</summary>
    /// <param name="actual">The actual channels.</param>
    /// <param name="expected">The space separated expected channels.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static Task AssertClose(float[] actual, string expected) => AssertClose(actual, IccSyntheticProfile.Floats(expected));

    /// <summary>Asserts that two channel lists agree within the tolerance.</summary>
    /// <param name="actual">The actual channels.</param>
    /// <param name="expected">The expected channels.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertClose(float[] actual, float[] expected)
    {
        await Assert.That(actual.Length).IsEqualTo(expected.Length);
        for (int i = 0; i < expected.Length; i++)
        {
            await Assert.That(actual[i]).IsEqualTo(expected[i]).Within(Tolerance);
        }
    }
}
