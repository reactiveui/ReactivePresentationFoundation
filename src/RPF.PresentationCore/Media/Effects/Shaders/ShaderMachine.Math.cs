// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Numerics;
using System.Runtime.Intrinsics;

namespace RPF.Presentation.Shaders;

/// <summary>The arithmetic instructions of the shader machine.</summary>
internal sealed partial class ShaderMachine
{
    /// <summary>The largest power a lit instruction uses.</summary>
    private const float LitPowerLimit = 127.9961F;

    /// <summary>The number of rows of a two row matrix.</summary>
    private const int TwoRows = 2;

    /// <summary>The number of rows of a three row matrix.</summary>
    private const int ThreeRows = 3;

    /// <summary>The number of rows of a four row matrix.</summary>
    private const int FourRows = 4;

    /// <summary>Computes the sign of each component.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Minus one, zero or one for each component.</returns>
    private static Vector4 GetSign(Vector4 value)
    {
        var vector = value.AsVector128();
        var positive = Vector128.ConditionalSelect(Vector128.GreaterThan(vector, Vector128<float>.Zero), Vector128<float>.One, Vector128<float>.Zero);
        var negative = Vector128.ConditionalSelect(Vector128.LessThan(vector, Vector128<float>.Zero), Vector128<float>.One, Vector128<float>.Zero);
        return (positive - negative).AsVector4();
    }

    /// <summary>Takes the fractional part of each component.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The value minus its floor.</returns>
    private static Vector4 Fraction(Vector4 value) => value - Vector128.Floor(value.AsVector128()).AsVector4();

    /// <summary>Chooses components of two values by a mask.</summary>
    /// <param name="mask">The mask, with all bits set in the components that take the first value.</param>
    /// <param name="whenSet">The value of the selected components.</param>
    /// <param name="otherwise">The value of the other components.</param>
    /// <returns>The chosen value.</returns>
    private static Vector4 Choose(Vector128<float> mask, Vector4 whenSet, Vector4 otherwise) =>
        Vector128.ConditionalSelect(mask, whenSet.AsVector128(), otherwise.AsVector128()).AsVector4();

    /// <summary>Computes the dot product of the first three components.</summary>
    /// <param name="a">The first value.</param>
    /// <param name="b">The second value.</param>
    /// <returns>The dot product.</returns>
    private static float Dot3(Vector4 a, Vector4 b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    /// <summary>Computes the cross product of the first three components.</summary>
    /// <param name="a">The first value.</param>
    /// <param name="b">The second value.</param>
    /// <returns>The cross product, with a zero fourth component.</returns>
    private static Vector4 Cross(Vector4 a, Vector4 b) =>
        new((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X), 0);

    /// <summary>Normalizes the first three components of a value and scales the fourth the same way.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The scaled value, which is the value times the largest float when the first three components are zero.</returns>
    private static Vector4 Normalize3(Vector4 value)
    {
        var squared = Dot3(value, value);
        return value * (squared > 0 ? 1F / MathF.Sqrt(squared) : float.MaxValue);
    }

    /// <summary>Computes the lighting coefficients of a lit instruction.</summary>
    /// <param name="value">The source: the diffuse dot product, the specular dot product, unused, and the power.</param>
    /// <returns>The ambient, diffuse, specular and one coefficients.</returns>
    private static Vector4 Light(Vector4 value)
    {
        var diffuse = MathF.Max(value.X, 0);
        var specular = value.X > 0 && value.Y > 0 ? MathF.Pow(value.Y, Math.Clamp(value.W, -LitPowerLimit, LitPowerLimit)) : 0;
        return new(1, diffuse, specular, 1);
    }

    /// <summary>Computes the reciprocal of a scalar, which is infinity for zero.</summary>
    /// <param name="x">The scalar.</param>
    /// <returns>The reciprocal.</returns>
    private static float Reciprocal(float x) => x == 0 ? float.PositiveInfinity : 1F / x;

    /// <summary>Computes the reciprocal square root of the absolute value of a scalar, which is infinity for zero.</summary>
    /// <param name="x">The scalar.</param>
    /// <returns>The reciprocal square root.</returns>
    private static float ReciprocalSquareRoot(float x) => x == 0 ? float.PositiveInfinity : 1F / MathF.Sqrt(MathF.Abs(x));

    /// <summary>Computes the base two logarithm of the absolute value of a scalar, which is the most negative float for zero.</summary>
    /// <param name="x">The scalar.</param>
    /// <returns>The logarithm.</returns>
    private static float Logarithm(float x) => x == 0 ? -float.MaxValue : MathF.Log2(MathF.Abs(x));

    /// <summary>Computes a sine and cosine as the x and y components.</summary>
    /// <param name="angle">The angle in radians.</param>
    /// <returns>The cosine, the sine and two zeros.</returns>
    private static Vector4 CosineSine(float angle)
    {
        var (sine, cosine) = MathF.SinCos(angle);
        return new(cosine, sine, 0, 0);
    }

    /// <summary>Computes the value that an instruction that is not a texture instruction writes to its destination.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <returns>The result.</returns>
    private Vector4 Compute(in ShaderInstruction instruction) => instruction.Family switch
    {
        ShaderOpFamily.Arithmetic => ComputeArithmetic(in instruction),
        ShaderOpFamily.Select => ComputeSelect(in instruction),
        ShaderOpFamily.Compare => ComputeSetp(in instruction),
        ShaderOpFamily.Vector => ComputeVector(in instruction),
        ShaderOpFamily.Scalar => ComputeScalar(in instruction),
        _ => ComputeMatrixOrLighting(in instruction),
    };

    /// <summary>Computes mov, add, sub, mul and mad, or hands the instruction to the other arithmetic.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <returns>The result.</returns>
    private Vector4 ComputeArithmetic(in ShaderInstruction instruction) => instruction.Opcode switch
    {
        ShaderOpcode.Mov => Fetch(instruction.Sources.First),
        ShaderOpcode.Add => Fetch(instruction.Sources.First) + Fetch(instruction.Sources.Second),
        ShaderOpcode.Sub => Fetch(instruction.Sources.First) - Fetch(instruction.Sources.Second),
        ShaderOpcode.Mul => Fetch(instruction.Sources.First) * Fetch(instruction.Sources.Second),
        ShaderOpcode.Mad => (Fetch(instruction.Sources.First) * Fetch(instruction.Sources.Second)) + Fetch(instruction.Sources.Third),
        _ => ComputeOtherArithmetic(in instruction),
    };

    /// <summary>Computes min, max, abs, frc, sgn, dsx and dsy. Derivatives need neighbouring pixels, which a pixel is not given, so they are zero.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <returns>The result.</returns>
    private Vector4 ComputeOtherArithmetic(in ShaderInstruction instruction) => instruction.Opcode switch
    {
        ShaderOpcode.Min => Vector4.Min(Fetch(instruction.Sources.First), Fetch(instruction.Sources.Second)),
        ShaderOpcode.Max => Vector4.Max(Fetch(instruction.Sources.First), Fetch(instruction.Sources.Second)),
        ShaderOpcode.Abs => Vector4.Abs(Fetch(instruction.Sources.First)),
        ShaderOpcode.Frc => Fraction(Fetch(instruction.Sources.First)),
        ShaderOpcode.Sgn => GetSign(Fetch(instruction.Sources.First)),
        _ => Vector4.Zero,
    };

    /// <summary>Computes slt, sge, cmp, cnd and lrp.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <returns>The result.</returns>
    private Vector4 ComputeSelect(in ShaderInstruction instruction)
    {
        var first = Fetch(instruction.Sources.First);
        var second = Fetch(instruction.Sources.Second);
        return instruction.Opcode switch
        {
            ShaderOpcode.Slt => Choose(Vector128.LessThan(first.AsVector128(), second.AsVector128()), Vector4.One, Vector4.Zero),
            ShaderOpcode.Sge => Choose(Vector128.GreaterThanOrEqual(first.AsVector128(), second.AsVector128()), Vector4.One, Vector4.Zero),
            ShaderOpcode.Cmp => Choose(Vector128.GreaterThanOrEqual(first.AsVector128(), Vector128<float>.Zero), second, Fetch(instruction.Sources.Third)),
            ShaderOpcode.Cnd => Choose(Vector128.GreaterThan(first.AsVector128(), Vector128.Create(Half)), second, Fetch(instruction.Sources.Third)),
            _ => Fetch(instruction.Sources.Third) + (first * (second - Fetch(instruction.Sources.Third))),
        };
    }

    /// <summary>Computes setp: one for each component where the comparison holds and zero where it does not.</summary>
    /// <param name="instruction">The instruction, whose control selects the comparison.</param>
    /// <returns>The result.</returns>
    private Vector4 ComputeSetp(in ShaderInstruction instruction)
    {
        var a = Fetch(instruction.Sources.First);
        var b = Fetch(instruction.Sources.Second);
        var code = instruction.Control;
        return new(
            Holds(a.X, b.X, code) ? 1 : 0,
            Holds(a.Y, b.Y, code) ? 1 : 0,
            Holds(a.Z, b.Z, code) ? 1 : 0,
            Holds(a.W, b.W, code) ? 1 : 0);
    }

    /// <summary>Computes dp3, dp4, dp2add, crs and nrm.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <returns>The result.</returns>
    private Vector4 ComputeVector(in ShaderInstruction instruction)
    {
        var first = Fetch(instruction.Sources.First);
        return instruction.Opcode switch
        {
            ShaderOpcode.Dp3 => new(Dot3(first, Fetch(instruction.Sources.Second))),
            ShaderOpcode.Dp4 => new(Vector4.Dot(first, Fetch(instruction.Sources.Second))),
            ShaderOpcode.Dp2add => new((first.X * Fetch(instruction.Sources.Second).X) + (first.Y * Fetch(instruction.Sources.Second).Y) + Fetch(instruction.Sources.Third).X),
            ShaderOpcode.Crs => Cross(first, Fetch(instruction.Sources.Second)),
            _ => Normalize3(first),
        };
    }

    /// <summary>Computes rcp, rsq, exp, log, pow and sincos.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <returns>The result.</returns>
    private Vector4 ComputeScalar(in ShaderInstruction instruction)
    {
        var x = Fetch(instruction.Sources.First).X;
        return instruction.Opcode switch
        {
            ShaderOpcode.Rcp => new(Reciprocal(x)),
            ShaderOpcode.Rsq => new(ReciprocalSquareRoot(x)),
            ShaderOpcode.Exp => new(MathF.Pow(Two, x)),
            ShaderOpcode.Log => new(Logarithm(x)),
            ShaderOpcode.Pow => new(MathF.Pow(MathF.Abs(x), Fetch(instruction.Sources.Second).X)),
            _ => CosineSine(x),
        };
    }

    /// <summary>Computes the matrix products, lit and dst.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <returns>The result.</returns>
    private Vector4 ComputeMatrixOrLighting(in ShaderInstruction instruction) => instruction.Opcode switch
    {
        ShaderOpcode.M4x4 => MultiplyMatrix(in instruction, FourRows, true),
        ShaderOpcode.M4x3 => MultiplyMatrix(in instruction, ThreeRows, true),
        ShaderOpcode.M3x4 => MultiplyMatrix(in instruction, FourRows, false),
        ShaderOpcode.M3x3 => MultiplyMatrix(in instruction, ThreeRows, false),
        ShaderOpcode.M3x2 => MultiplyMatrix(in instruction, TwoRows, false),
        ShaderOpcode.Lit => Light(Fetch(instruction.Sources.First)),
        _ => ComputeDistance(in instruction),
    };

    /// <summary>Computes dst, which makes the vector of components that a distance attenuation reads.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <returns>The result.</returns>
    private Vector4 ComputeDistance(in ShaderInstruction instruction)
    {
        var a = Fetch(instruction.Sources.First);
        var b = Fetch(instruction.Sources.Second);
        return new(1, a.Y * b.Y, a.Z, b.W);
    }

    /// <summary>Multiplies a vector by consecutive constant rows.</summary>
    /// <param name="instruction">The instruction, whose second source names the first row.</param>
    /// <param name="rows">The number of rows, which is the number of result components.</param>
    /// <param name="useAllComponents">Whether each row takes four components, otherwise three.</param>
    /// <returns>The product.</returns>
    private Vector4 MultiplyMatrix(in ShaderInstruction instruction, int rows, bool useAllComponents)
    {
        var vector = Fetch(instruction.Sources.First);
        Span<float> result = stackalloc float[ShaderTokens.ComponentCount];
        for (var row = 0; row < rows; row++)
        {
            var values = Fetch(instruction.Sources.Second, row);
            result[row] = useAllComponents ? Vector4.Dot(vector, values) : Dot3(vector, values);
        }

        return new(result);
    }
}
