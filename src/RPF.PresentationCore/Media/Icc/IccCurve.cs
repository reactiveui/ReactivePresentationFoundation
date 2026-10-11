// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>A one-dimensional ICC tone curve: identity, gamma, sampled table or one of the five parametric functions.</summary>
internal sealed class IccCurve
{
    /// <summary>The number of forward samples used to invert a curve.</summary>
    private const int InverseSamples = 4096;

    /// <summary>The size of the tag type header and the count or function field.</summary>
    private const int CurveHeaderSize = 12;

    /// <summary>The size of a sampled curve entry.</summary>
    private const int SampleSize = 2;

    /// <summary>The offset of the sample count and of the parametric function number.</summary>
    private const int CountOffset = 8;

    /// <summary>The size of one s15Fixed16 parameter.</summary>
    private const int ParameterSize = 4;

    /// <summary>The scale of an s15Fixed16 number.</summary>
    private const double FixedScale = 65_536;

    /// <summary>The scale of a u8Fixed8 number.</summary>
    private const double GammaScale = 256;

    /// <summary>The largest accepted number of samples.</summary>
    private const uint MaximumSamples = 65_536;

    /// <summary>The curve tag type signature.</summary>
    private const uint CurveSignature = 0x63757276;

    /// <summary>The parametric curve tag type signature.</summary>
    private const uint ParametricSignature = 0x70617261;

    /// <summary>The message of a truncated curve.</summary>
    private const string TruncatedMessage = "The ICC curve is truncated.";

    /// <summary>The identity curve.</summary>
    private static readonly IccCurve IdentityValue = new(1, null, ParametricFunction.Power, null);

    /// <summary>The gamma exponent when no samples or parameters are present.</summary>
    private readonly double _gamma;

    /// <summary>The optional sampled table.</summary>
    private readonly ushort[]? _samples;

    /// <summary>The parametric function number.</summary>
    private readonly ParametricFunction _function;

    /// <summary>The parametric coefficients g, a, b, c, d, e and f, as far as the function defines them.</summary>
    private readonly double[]? _parameters;

    /// <summary>The forward values at evenly spaced inputs, created on first inversion.</summary>
    private float[]? _forward;

    /// <summary>Initializes a new instance of the <see cref="IccCurve"/> class.</summary>
    /// <param name="gamma">The gamma exponent.</param>
    /// <param name="samples">The optional sampled table.</param>
    /// <param name="function">The parametric function.</param>
    /// <param name="parameters">The optional parametric coefficients.</param>
    private IccCurve(double gamma, ushort[]? samples, ParametricFunction function, double[]? parameters)
    {
        _gamma = gamma;
        _samples = samples;
        _function = function;
        _parameters = parameters;
    }

    /// <summary>Gets the curve that returns its input.</summary>
    internal static IccCurve Identity => IdentityValue;

    /// <summary>Reads a curve tag element.</summary>
    /// <param name="data">The bytes starting at the element and ending at the end of the enclosing tag.</param>
    /// <param name="consumed">The number of bytes the element occupies, before padding.</param>
    /// <returns>The curve.</returns>
    /// <exception cref="FormatException">The element is truncated or inconsistent.</exception>
    /// <exception cref="NotSupportedException">The element is not a curve or uses an unknown function.</exception>
    internal static IccCurve Parse(ReadOnlySpan<byte> data, out int consumed)
    {
        if (data.Length < CurveHeaderSize)
        {
            throw new FormatException(TruncatedMessage);
        }

        uint signature = BinaryPrimitives.ReadUInt32BigEndian(data);
        if (signature == ParametricSignature)
        {
            return ParseParametric(data, out consumed);
        }

        if (signature != CurveSignature)
        {
            throw new NotSupportedException("The ICC tone curve type is not supported.");
        }

        return ParseSampled(data, out consumed);
    }

    /// <summary>Creates a sampled curve from normalized table entries.</summary>
    /// <param name="samples">The table entries, at least two.</param>
    /// <returns>The curve.</returns>
    internal static IccCurve FromSamples(ushort[] samples) => new(0, samples, ParametricFunction.Power, null);

    /// <summary>Creates a pure power curve.</summary>
    /// <param name="gamma">The positive exponent.</param>
    /// <returns>The curve.</returns>
    internal static IccCurve FromGamma(double gamma) => new(gamma, null, ParametricFunction.Power, null);

    /// <summary>Evaluates the curve.</summary>
    /// <param name="value">The input, clamped to the range 0 to 1.</param>
    /// <returns>The curve output, not clamped.</returns>
    internal float Evaluate(float value)
    {
        double x = float.IsNaN(value) ? 0 : Math.Clamp((double)value, 0, 1);
        if (_parameters is not null)
        {
            return (float)EvaluateParametric(x);
        }

        if (_samples is null)
        {
            return (float)Math.Pow(x, _gamma);
        }

        double position = x * (_samples.Length - 1);
        int lower = (int)position;
        int upper = Math.Min(lower + 1, _samples.Length - 1);
        return (float)((_samples[lower] + ((_samples[upper] - _samples[lower]) * (position - lower))) / ushort.MaxValue);
    }

    /// <summary>Finds the input for an output value by searching a sampled copy of the curve.</summary>
    /// <param name="value">The wanted output value.</param>
    /// <returns>The lowest input in the range 0 to 1 that yields at least the value.</returns>
    internal float EvaluateInverse(float value)
    {
        float[] forward = _forward ??= BuildForward();
        if (!(value > forward[0]))
        {
            return 0;
        }

        if (value > forward[^1])
        {
            return 1;
        }

        int low = 0;
        int high = forward.Length - 1;
        while (high - low > 1)
        {
            int middle = (low + high) >> 1;
            if (forward[middle] < value)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        float span = forward[high] - forward[low];
        float fraction = span > 0 ? (value - forward[low]) / span : 1;
        return (low + fraction) / InverseSamples;
    }

    /// <summary>Checks whether the curve never decreases, which a destination curve must satisfy to be inverted.</summary>
    /// <returns>Whether the curve is nondecreasing.</returns>
    internal bool IsMonotone()
    {
        float[] forward = _forward ??= BuildForward();
        for (int i = 1; i < forward.Length; i++)
        {
            if (forward[i] < forward[i - 1])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reads a curveType element.</summary>
    /// <param name="data">The element bytes.</param>
    /// <param name="consumed">The element size.</param>
    /// <returns>The curve.</returns>
    private static IccCurve ParseSampled(ReadOnlySpan<byte> data, out int consumed)
    {
        uint count = BinaryPrimitives.ReadUInt32BigEndian(data[CountOffset..]);
        long size = CurveHeaderSize + ((long)SampleSize * count);
        if (count > MaximumSamples || size > data.Length)
        {
            throw new FormatException(TruncatedMessage);
        }

        consumed = (int)size;
        if (count == 0)
        {
            return IdentityValue;
        }

        if (count == 1)
        {
            double gamma = BinaryPrimitives.ReadUInt16BigEndian(data[CurveHeaderSize..]) / GammaScale;
            return gamma > 0 ? FromGamma(gamma) : throw new FormatException("The ICC gamma is not positive.");
        }

        var samples = new ushort[count];
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = BinaryPrimitives.ReadUInt16BigEndian(data[(CurveHeaderSize + (i * SampleSize))..]);
        }

        return FromSamples(samples);
    }

    /// <summary>Reads a parametricCurveType element.</summary>
    /// <param name="data">The element bytes.</param>
    /// <param name="consumed">The element size.</param>
    /// <returns>The curve.</returns>
    private static IccCurve ParseParametric(ReadOnlySpan<byte> data, out int consumed)
    {
        const int Power = 0;
        const int OffsetPower = 1;
        const int ShiftedPower = 2;
        const int LinearPower = 3;
        const int ShiftedLinearPower = 4;
        const int ShiftedLinearCount = 7;
        const int OffsetPowerCount = 3;
        const int ShiftedPowerCount = 4;
        const int LinearPowerCount = 5;
        int function = BinaryPrimitives.ReadUInt16BigEndian(data[CountOffset..]);
        int count = function switch
        {
            Power => 1,
            OffsetPower => OffsetPowerCount,
            ShiftedPower => ShiftedPowerCount,
            LinearPower => LinearPowerCount,
            ShiftedLinearPower => ShiftedLinearCount,
            _ => throw new NotSupportedException("The ICC parametric curve function is not supported."),
        };
        consumed = CurveHeaderSize + (count * ParameterSize);
        if (consumed > data.Length)
        {
            throw new FormatException(TruncatedMessage);
        }

        var parameters = new double[count];
        for (int i = 0; i < count; i++)
        {
            parameters[i] = BinaryPrimitives.ReadInt32BigEndian(data[(CurveHeaderSize + (i * ParameterSize))..]) / FixedScale;
        }

        if (parameters[0] <= 0 || (function != Power && parameters[1] == 0))
        {
            throw new FormatException("The ICC parametric curve is invalid.");
        }

        return new(0, null, (ParametricFunction)function, parameters);
    }

    /// <summary>Evaluates the parametric function for an input in the range 0 to 1.</summary>
    /// <param name="x">The input.</param>
    /// <returns>The output.</returns>
    private double EvaluateParametric(double x)
    {
        const int E = 5;
        const int F = 6;
        double[] p = _parameters!;
        double g = p[0];
        return _function switch
        {
            ParametricFunction.Power => Math.Pow(x, g),
            ParametricFunction.OffsetPower => x >= -p[2] / p[1] ? Math.Pow(Math.Max(0, (p[1] * x) + p[2]), g) : 0,
            ParametricFunction.ShiftedPower => x >= -p[2] / p[1] ? Math.Pow(Math.Max(0, (p[1] * x) + p[2]), g) + p[3] : p[3],
            ParametricFunction.LinearPower => x >= p[4] ? Math.Pow(Math.Max(0, (p[1] * x) + p[2]), g) : p[3] * x,
            _ => x >= p[4] ? Math.Pow(Math.Max(0, (p[1] * x) + p[2]), g) + p[E] : (p[3] * x) + p[F],
        };
    }

    /// <summary>Samples the curve at evenly spaced inputs.</summary>
    /// <returns>The forward values.</returns>
    private float[] BuildForward()
    {
        var forward = new float[InverseSamples + 1];
        for (int i = 0; i < forward.Length; i++)
        {
            forward[i] = Evaluate((float)i / InverseSamples);
        }

        return forward;
    }
}
