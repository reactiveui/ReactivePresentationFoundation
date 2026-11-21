// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Converts between the normalized lookup-table encoding of the profile connection space and D50 XYZ.</summary>
internal sealed class IccPcsStage : IIccStage
{
    /// <summary>The number of channels.</summary>
    private const int Channels = 3;

    /// <summary>The offset of the third channel.</summary>
    private const int Third = 2;

    /// <summary>The D50 white point X.</summary>
    private const double WhiteX = 0.9642;

    /// <summary>The D50 white point Z.</summary>
    private const double WhiteZ = 0.8249;

    /// <summary>The XYZ value of the encoded value 1.0, which is 65535 / 32768.</summary>
    private const double XyzScale = 65_535.0 / 32_768.0;

    /// <summary>The scale of the legacy 16-bit Lab encoding, 65535 / 65280.</summary>
    private const double LegacyLightnessScale = 65_535.0 / 65_280.0;

    /// <summary>The scale of the legacy 16-bit Lab chroma encoding, 65535 / 256.</summary>
    private const double LegacyChromaScale = 65_535.0 / 256.0;

    /// <summary>The scale of lightness.</summary>
    private const double LightnessRange = 100;

    /// <summary>The chroma range of the current encoding, 255.</summary>
    private const double ChromaRange = 255;

    /// <summary>The chroma offset of the encodings.</summary>
    private const double ChromaOffset = 128;

    /// <summary>The CIE epsilon, 216 / 24389.</summary>
    private const double Epsilon = 216.0 / 24_389.0;

    /// <summary>The CIE kappa, 24389 / 27.</summary>
    private const double Kappa = 24_389.0 / 27.0;

    /// <summary>The lightness offset.</summary>
    private const double Sixteen = 16;

    /// <summary>The lightness divisor.</summary>
    private const double Divisor116 = 116;

    /// <summary>The a divisor.</summary>
    private const double Divisor500 = 500;

    /// <summary>The b divisor.</summary>
    private const double Divisor200 = 200;

    /// <summary>The encoding of the normalized values.</summary>
    private readonly IccPcsEncoding _encoding;

    /// <summary>Whether the stage converts the encoding to XYZ rather than XYZ to the encoding.</summary>
    private readonly bool _toXyz;

    /// <summary>Initializes a new instance of the <see cref="IccPcsStage"/> class.</summary>
    /// <param name="encoding">The encoding of the normalized values.</param>
    /// <param name="toXyz">Whether to convert the encoding to XYZ rather than XYZ to the encoding.</param>
    internal IccPcsStage(IccPcsEncoding encoding, bool toXyz)
    {
        _encoding = encoding;
        _toXyz = toXyz;
    }

    /// <inheritdoc/>
    public int InputChannels => Channels;

    /// <inheritdoc/>
    public int OutputChannels => Channels;

    /// <inheritdoc/>
    public void Apply(ReadOnlySpan<float> input, Span<float> output, int count)
    {
        int total = count * Channels;
        for (int i = 0; i < total; i += Channels)
        {
            (double x, double y, double z) = _toXyz ? Decode(input[i], input[i + 1], input[i + Third]) : Encode(input[i], input[i + 1], input[i + Third]);
            output[i] = (float)x;
            output[i + 1] = (float)y;
            output[i + Third] = (float)z;
        }
    }

    /// <summary>Converts a Lab colour to D50 XYZ.</summary>
    /// <param name="l">The lightness, 0 to 100.</param>
    /// <param name="a">The green-red axis.</param>
    /// <param name="b">The blue-yellow axis.</param>
    /// <returns>The XYZ components.</returns>
    internal static (double X, double Y, double Z) LabToXyz(double l, double a, double b)
    {
        double fy = (l + Sixteen) / Divisor116;
        double fx = fy + (a / Divisor500);
        double fz = fy - (b / Divisor200);
        double y = l > Kappa * Epsilon ? fy * fy * fy : l / Kappa;
        double x = fx * fx * fx > Epsilon ? fx * fx * fx : ((Divisor116 * fx) - Sixteen) / Kappa;
        double z = fz * fz * fz > Epsilon ? fz * fz * fz : ((Divisor116 * fz) - Sixteen) / Kappa;
        return (x * WhiteX, y, z * WhiteZ);
    }

    /// <summary>Converts D50 XYZ to Lab.</summary>
    /// <param name="x">The X component.</param>
    /// <param name="y">The Y component.</param>
    /// <param name="z">The Z component.</param>
    /// <returns>The Lab components.</returns>
    internal static (double L, double A, double B) XyzToLab(double x, double y, double z)
    {
        double fx = LabF(x / WhiteX);
        double fy = LabF(y);
        double fz = LabF(z / WhiteZ);
        return ((Divisor116 * fy) - Sixteen, Divisor500 * (fx - fy), Divisor200 * (fy - fz));
    }

    /// <summary>Applies the cube-root function of the Lab definition.</summary>
    /// <param name="t">The ratio to the white point.</param>
    /// <returns>The transformed value.</returns>
    private static double LabF(double t) => t > Epsilon ? Math.Cbrt(t) : (((Kappa * t) + Sixteen) / Divisor116);

    /// <summary>Clamps a value to the unit range, mapping NaN to zero.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The clamped value.</returns>
    private static double Clamp(double value) => double.IsNaN(value) ? 0 : Math.Clamp(value, 0, 1);

    /// <summary>Converts normalized encoded values to XYZ.</summary>
    /// <param name="a">The first value.</param>
    /// <param name="b">The second value.</param>
    /// <param name="c">The third value.</param>
    /// <returns>The XYZ components.</returns>
    private (double X, double Y, double Z) Decode(float a, float b, float c)
    {
        if (_encoding == IccPcsEncoding.Xyz)
        {
            return (a * XyzScale, b * XyzScale, c * XyzScale);
        }

        return _encoding == IccPcsEncoding.LabLegacy
            ? LabToXyz(a * LegacyLightnessScale * LightnessRange, (b * LegacyChromaScale) - ChromaOffset, (c * LegacyChromaScale) - ChromaOffset)
            : LabToXyz(a * LightnessRange, (b * ChromaRange) - ChromaOffset, (c * ChromaRange) - ChromaOffset);
    }

    /// <summary>Converts XYZ to normalized encoded values, clamped to the unit range.</summary>
    /// <param name="x">The X component.</param>
    /// <param name="y">The Y component.</param>
    /// <param name="z">The Z component.</param>
    /// <returns>The normalized values.</returns>
    private (double X, double Y, double Z) Encode(float x, float y, float z)
    {
        if (_encoding == IccPcsEncoding.Xyz)
        {
            return (Clamp(x / XyzScale), Clamp(y / XyzScale), Clamp(z / XyzScale));
        }

        (double l, double a, double b) = XyzToLab(x, y, z);
        bool legacy = _encoding == IccPcsEncoding.LabLegacy;
        return legacy
            ? (Clamp(l / (LegacyLightnessScale * LightnessRange)), Clamp((a + ChromaOffset) / LegacyChromaScale), Clamp((b + ChromaOffset) / LegacyChromaScale))
            : (Clamp(l / LightnessRange), Clamp((a + ChromaOffset) / ChromaRange), Clamp((b + ChromaOffset) / ChromaRange));
    }
}
