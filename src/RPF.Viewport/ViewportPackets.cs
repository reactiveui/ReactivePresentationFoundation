// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport;

/// <summary>Converts immutable prepared scene values without reading dependency properties.</summary>
internal static class ViewportPackets
{
    /// <summary>Preserves all double row-vector matrix entries in native order.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The double native matrix.</returns>
    internal static NativeMatrix Matrix(Matrix3D value) => new()
    {
        M11 = value.M11, M12 = value.M12, M13 = value.M13, M14 = value.M14,
        M21 = value.M21, M22 = value.M22, M23 = value.M23, M24 = value.M24,
        M31 = value.M31, M32 = value.M32, M33 = value.M33, M34 = value.M34,
        OffsetX = value.OffsetX, OffsetY = value.OffsetY, OffsetZ = value.OffsetZ, M44 = value.M44,
    };

    /// <summary>Preserves linear material color components.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The packed color.</returns>
    internal static NativeColor Color(ViewportColor value) => new() { Red = value.R, Green = value.G, Blue = value.B, Alpha = value.A };

    /// <summary>Preserves an ordered nontextured material response.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The packed layer.</returns>
    internal static NativeMaterialLayer Layer(in ViewportMaterialLayer value) => new()
    {
        Kind = value.Kind, TextureHandle = 0, Color = Color(value.Color), Ambient = Color(value.Ambient), SpecularPower = value.SpecularPower,
    };

    /// <summary>Packs a layer and its optional independent brush.</summary>
    /// <param name="value">The prepared layer.</param>
    /// <returns>The extended layer record.</returns>
    internal static NativeMaterialLayerExtended ExtendedLayer(in ViewportMaterialLayer value) => new()
    {
        Layer = Layer(value),
        Brush = Color(value.Brush ?? new ViewportColor(1, 1, 1, 1)),
    };

    /// <summary>Creates the supported light record with checked float narrowing.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The world-space light record.</returns>
    internal static NativeLight Light(in ViewportLight value) => new()
    {
        Kind = value.Kind,
        Color = new() { X = value.Color.R, Y = value.Color.G, Z = value.Color.B },
        Position = new() { X = Scalar(value.Position.X), Y = Scalar(value.Position.Y), Z = Scalar(value.Position.Z) },
        Direction = new() { X = Scalar(value.Direction.X), Y = Scalar(value.Direction.Y), Z = Scalar(value.Direction.Z) },
        Range = double.IsPositiveInfinity(value.Range) ? 0 : Scalar(value.Range),
        ConstantAttenuation = Scalar(value.ConstantAttenuation), LinearAttenuation = Scalar(value.LinearAttenuation),
        QuadraticAttenuation = Scalar(value.QuadraticAttenuation), InnerCone = Scalar(value.InnerConeAngle), OuterCone = Scalar(value.OuterConeAngle),
    };

    /// <summary>Narrows only finite values within the bounded native scalar contract.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The finite float.</returns>
    internal static float Scalar(double value)
    {
        if (!double.IsFinite(value) || Math.Abs(value) > NativeAbi.ScalarLimit)
        {
            throw new NotSupportedException("The prepared viewport value exceeds the finite native v1 scalar range.");
        }

        return checked((float)value);
    }

    /// <summary>Requires native success and preserves its failure status.</summary>
    /// <param name="status">The status.</param>
    /// <param name="operation">The operation.</param>
    internal static void RequireSuccess(int status, string operation)
    {
        if (status == NativeAbi.Ok)
        {
            return;
        }

        throw new InvalidOperationException($"The native viewport provider rejected {operation} (status {status}).");
    }
}
