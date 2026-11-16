// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Software;

/// <summary>The shading inputs distilled from an ordered group of material layers.</summary>
/// <param name="Diffuse">The diffuse colour.</param>
/// <param name="Ambient">The ambient colour.</param>
/// <param name="Specular">The specular colour.</param>
/// <param name="Emissive">The emissive colour.</param>
/// <param name="DiffuseBrush">The diffuse brush colour.</param>
/// <param name="SpecularBrush">The specular brush colour.</param>
/// <param name="SpecularPower">The specular exponent.</param>
/// <param name="Mask">The bit set of layer kinds present: 1 diffuse, 2 specular, 4 emissive.</param>
internal readonly record struct MaterialValues(Vector3 Diffuse, Vector3 Ambient, Vector3 Specular, Vector3 Emissive, Vector3 DiffuseBrush, Vector3 SpecularBrush, float SpecularPower, uint Mask)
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
    internal static MaterialValues From(ReadOnlySpan<NativeMaterialLayerExtended> layers)
    {
        ViewportStatusException.Require(layers.Length is >= 1 and <= MaximumLayers, ViewportStatus.Unsupported);
        var values = default(MaterialValues);
        uint? previous = null;
        foreach (var layer in layers)
        {
            ValidateLayer(layer.Layer);
            ViewportValidation.RequireColor(layer.Brush, true);
            RequireBrushModulation(layer.Layer.Color, layer.Brush);
            RequireBrushModulation(layer.Layer.Ambient, layer.Brush);
            ViewportStatusException.Require(
                (previous is null || previous < layer.Layer.Kind) && (layers.Length == 1 || layer.Layer.TextureHandle == 0),
                ViewportStatus.Unsupported);
            previous = layer.Layer.Kind;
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

    /// <summary>Requires modulated channels to be representable by their brush.</summary>
    /// <param name="color">The modulated color.</param>
    /// <param name="brush">The brush color.</param>
    private static void RequireBrushModulation(NativeColor color, NativeColor brush) =>
        ViewportStatusException.Require(color.Red <= brush.Red && color.Green <= brush.Green && color.Blue <= brush.Blue, ViewportStatus.InvalidArgument);

    /// <summary>Recovers filter channels from brush-modulated colors without dividing by zero.</summary>
    /// <param name="color">The brush-modulated color.</param>
    /// <param name="brush">The brush color.</param>
    /// <returns>The bounded filter color.</returns>
    private static Vector3 Divide(Vector3 color, Vector3 brush) => new(
        brush.X == 0 ? 0 : Math.Clamp(color.X / brush.X, 0, 1),
        brush.Y == 0 ? 0 : Math.Clamp(color.Y / brush.Y, 0, 1),
        brush.Z == 0 ? 0 : Math.Clamp(color.Z / brush.Z, 0, 1));

    /// <summary>Adds one validated layer.</summary>
    /// <param name="extended">The layer and brush.</param>
    /// <returns>The values including the layer.</returns>
    private MaterialValues With(in NativeMaterialLayerExtended extended)
    {
        var layer = extended.Layer;
        var brush = Encoded(extended.Brush);
        var color = Encoded(layer.Color);
        var mask = Mask + (1U << (int)layer.Kind);
        return layer.Kind switch
        {
            DiffuseKind => this with { Diffuse = Divide(color, brush), Ambient = Divide(Encoded(layer.Ambient), brush), DiffuseBrush = brush, Mask = mask },
            SpecularKind => this with { Specular = Divide(color, brush), SpecularBrush = brush, SpecularPower = layer.SpecularPower, Mask = mask },
            _ => this with { Emissive = color, Mask = mask },
        };
    }
}
