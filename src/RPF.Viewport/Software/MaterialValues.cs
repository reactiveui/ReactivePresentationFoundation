// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Software;

/// <summary>The shading inputs distilled from an ordered group of material layers.</summary>
/// <param name="Diffuse">The diffuse colour.</param>
/// <param name="Ambient">The ambient colour.</param>
/// <param name="Specular">The specular colour.</param>
/// <param name="Emissive">The emissive colour.</param>
/// <param name="SpecularPower">The specular exponent.</param>
/// <param name="Mask">The bit set of layer kinds present: 1 diffuse, 2 specular, 4 emissive.</param>
internal readonly record struct MaterialValues(Vector3 Diffuse, Vector3 Ambient, Vector3 Specular, Vector3 Emissive, float SpecularPower, uint Mask)
{
    /// <summary>The number of layers a material may hold.</summary>
    private const int MaximumLayers = 3;

    /// <summary>The highest layer kind: diffuse, specular, emissive.</summary>
    private const uint MaximumKind = 2;

    /// <summary>The kind of the diffuse layer.</summary>
    private const uint DiffuseKind = 0;

    /// <summary>The kind of the specular layer.</summary>
    private const uint SpecularKind = 1;

    /// <summary>The largest specular exponent.</summary>
    private const float MaximumSpecularPower = 1024;

    /// <summary>Gets the values of a material that draws nothing.</summary>
    internal static MaterialValues Absent { get; }

    /// <summary>Validates layers and distils their shading inputs.</summary>
    /// <param name="layers">The layers, ordered by strictly increasing kind.</param>
    /// <returns>The shading inputs.</returns>
    /// <exception cref="ViewportStatusException">The layers are invalid or unsupported.</exception>
    internal static MaterialValues From(ReadOnlySpan<NativeMaterialLayer> layers)
    {
        ViewportStatusException.Require(layers.Length is >= 1 and <= MaximumLayers, ViewportStatus.Unsupported);
        var values = default(MaterialValues);
        uint? previous = null;
        foreach (var layer in layers)
        {
            ValidateLayer(layer);
            ViewportStatusException.Require(
                (previous is null || previous < layer.Kind) && (layers.Length == 1 || layer.TextureHandle == 0),
                ViewportStatus.Unsupported);
            previous = layer.Kind;
            values = values.With(layer);
        }

        return values;
    }

    /// <summary>Checks the fixed fields and ranges of one layer.</summary>
    /// <param name="layer">The layer.</param>
    private static void ValidateLayer(NativeMaterialLayer layer)
    {
        ViewportStatusException.Require(
            layer.Kind <= MaximumKind && layer.Reserved == 0 && layer.Reserved0 == 0 && layer.Reserved1 == 0 && layer.Reserved2 == 0,
            ViewportStatus.InvalidArgument);
        ViewportValidation.RequireColor(layer.Color, true);
        ViewportValidation.RequireColor(layer.Ambient, true);
        ViewportStatusException.Require(float.IsFinite(layer.SpecularPower) && layer.SpecularPower is >= 0 and <= MaximumSpecularPower, ViewportStatus.InvalidArgument);
    }

    /// <summary>Converts linear packet colors into WPF's sRGB lighting space.</summary>
    /// <param name="color">The linear packet color.</param>
    /// <returns>The sRGB lighting color.</returns>
    private static Vector3 Encoded(NativeColor color) => new(
        (float)ViewportMath.SrgbLighting(color.Red),
        (float)ViewportMath.SrgbLighting(color.Green),
        (float)ViewportMath.SrgbLighting(color.Blue));

    /// <summary>Adds one validated layer.</summary>
    /// <param name="layer">The layer.</param>
    /// <returns>The values including the layer.</returns>
    private MaterialValues With(NativeMaterialLayer layer)
    {
        var color = Encoded(layer.Color);
        var mask = Mask + (1U << (int)layer.Kind);
        return layer.Kind switch
        {
            DiffuseKind => this with { Diffuse = color, Ambient = Encoded(layer.Ambient), Mask = mask },
            SpecularKind => this with { Specular = color, SpecularPower = layer.SpecularPower, Mask = mask },
            _ => this with { Emissive = color, Mask = mask },
        };
    }
}
