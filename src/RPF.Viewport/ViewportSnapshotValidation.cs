// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport;

/// <summary>Rejects unsupported prepared values before the first native transfer.</summary>
internal static class ViewportSnapshotValidation
{
    /// <summary>Defines emissive kind for the retained viewport.</summary>
    private const uint EmissiveKind = 2;

    /// <summary>Defines maximum layers for the retained viewport.</summary>
    private const int MaximumLayers = 3;

    /// <summary>Defines maximum specular power for the retained viewport.</summary>
    private const float MaximumSpecularPower = 1024;

    /// <summary>Validates matrices and all material combinations from one immutable snapshot.</summary>
    /// <param name="snapshot">The snapshot.</param>
    internal static void Validate(ViewportSceneSnapshot snapshot)
    {
        ValidateCamera(snapshot);
        foreach (var instance in snapshot.Instances.Span)
        {
            ValidateMatrix(instance.World, true);
        }

        foreach (var material in snapshot.Materials.Span)
        {
            ValidateLayers(material.Layers.Span);
        }

        foreach (var light in snapshot.Lights.Span)
        {
            _ = ViewportPackets.Light(in light);
        }
    }

    /// <summary>Validates changed camera matrices without revisiting static scene resource buffers.</summary>
    /// <param name="snapshot">The snapshot.</param>
    internal static void ValidateCamera(ViewportSceneSnapshot snapshot)
    {
        ValidateMatrix(snapshot.View, true);
        ValidateMatrix(snapshot.Projection, false);
    }

    /// <summary>Rejects material groups unsupported by the version-one renderer.</summary>
    /// <param name="layers">The layers.</param>
    private static void ValidateLayers(ReadOnlySpan<ViewportMaterialLayer> layers)
    {
        if (layers.Length is 0 or > MaximumLayers)
        {
            throw new NotSupportedException("The native v1 renderer requires a supported ordered opaque material group.");
        }

        uint? previous = null;
        foreach (var layer in layers)
        {
            if (layer.Kind > EmissiveKind || layer.TextureId != 0 || previous >= layer.Kind)
            {
                throw new NotSupportedException("The prepared material contains unsupported repeated, reordered or textured layers.");
            }

            ValidateColor(layer.Color);
            ValidateColor(layer.Ambient);
            ValidateBrush(layer.Brush);
            if (!float.IsFinite(layer.SpecularPower) || layer.SpecularPower < 0 || layer.SpecularPower > MaximumSpecularPower)
            {
                throw new NotSupportedException("The native specular exponent is outside the supported range.");
            }

            previous = layer.Kind;
        }
    }

    /// <summary>Validates an optional independent brush color.</summary>
    /// <param name="brush">The optional brush.</param>
    private static void ValidateBrush(ViewportColor? brush)
    {
        if (brush is not { } color)
        {
            return;
        }

        ValidateColor(color);
    }

    /// <summary>Requires opaque bounded finite linear material colors.</summary>
    /// <param name="color">The color.</param>
    private static void ValidateColor(ViewportColor color)
    {
        if (BitConverter.SingleToInt32Bits(color.A) == BitConverter.SingleToInt32Bits(1F)
            && IsColorComponent(color.R) && IsColorComponent(color.G) && IsColorComponent(color.B))
        {
            return;
        }

        throw new NotSupportedException("The native v1 material renderer requires opaque bounded linear colors.");
    }

    /// <summary>Checks one finite bounded linear color component.</summary>
    /// <param name="value">The component to validate.</param>
    /// <returns>Whether the component is finite and within the inclusive unit interval.</returns>
    private static bool IsColorComponent(float value) => float.IsFinite(value) && value is >= 0 and <= 1;

    /// <summary>Checks matrix bounds and the affine contract without copying geometry.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <param name="affine">The affine.</param>
    private static void ValidateMatrix(Matrix3D matrix, bool affine)
    {
        if (affine && (!matrix.IsAffine || !matrix.HasInverse))
        {
            throw new NotSupportedException("The native v1 renderer requires invertible affine world and view matrices.");
        }

        var packet = ViewportPackets.Matrix(matrix);
        foreach (var value in MemoryMarshal.CreateReadOnlySpan(ref Unsafe.As<NativeMatrix, double>(ref packet), checked(Unsafe.SizeOf<NativeMatrix>() / sizeof(double))))
        {
            _ = ViewportPackets.Scalar(value);
        }
    }
}
