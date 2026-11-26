// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Software;

/// <summary>Opaque vertex lighting: ambient, diffuse, specular and emissive terms over up to a context's light limit.</summary>
internal static class FragmentShader
{
    /// <summary>The kind of an ambient light.</summary>
    private const uint Ambient = 0;

    /// <summary>The mask bit of a specular layer.</summary>
    private const uint SpecularBit = 2;

    /// <summary>The minimum attenuation denominator; WPF lights cannot amplify their intensity.</summary>
    private const float MinimumDenominator = 1F;

    /// <summary>Shades one vertex.</summary>
    /// <param name="materials">The ordered material layers facing the viewer.</param>
    /// <param name="lights">The scene lights.</param>
    /// <param name="eye">The camera position.</param>
    /// <param name="position">The world position of the vertex.</param>
    /// <param name="normal">The world normal of the vertex, already flipped for back faces.</param>
    /// <returns>The sRGB response split into the part drawn as is and the part an image multiplies; zero when the material draws nothing.</returns>
    internal static ShadedColor Shade(ReadOnlySpan<MaterialValues> materials, LightValues[] lights, Vector3 eye, Vector3 position, Vector3 normal)
    {
        if (materials.IsEmpty)
        {
            return default;
        }

        var view = Unit(eye - position);
        var plain = Vector3.Zero;
        var textured = Vector3.Zero;
        foreach (var material in materials)
        {
            var layer = ShadeLayer(material, lights, normal, position, view);
            var sampled = material.Texture is not null;
            if (material.Mask == 1)
            {
                plain = sampled ? Vector3.Zero : layer;
                textured = sampled ? layer : Vector3.Zero;
            }
            else if (sampled)
            {
                textured += layer;
            }
            else
            {
                plain += layer;
            }
        }

        return new(plain, textured);
    }

    /// <summary>Scales a vector to unit length without overflow or a division by zero.</summary>
    /// <param name="vector">The vector.</param>
    /// <returns>The unit vector, or zero for a zero vector.</returns>
    internal static Vector3 Unit(Vector3 vector)
    {
        var scale = MathF.Max(MathF.Max(MathF.Abs(vector.X), MathF.Abs(vector.Y)), MathF.Abs(vector.Z));
        if (scale == 0)
        {
            return Vector3.Zero;
        }

        var scaled = vector / scale;
        return scaled / MathF.Sqrt(Vector3.Dot(scaled, scaled));
    }

    /// <summary>Calculates the saturated response of one material layer.</summary>
    /// <param name="material">The material layer.</param>
    /// <param name="lights">The scene lights.</param>
    /// <param name="normal">The unit normal.</param>
    /// <param name="position">The world position.</param>
    /// <param name="view">The unit direction to the viewer.</param>
    /// <returns>The brush-modulated layer response.</returns>
    private static Vector3 ShadeLayer(in MaterialValues material, LightValues[] lights, Vector3 normal, Vector3 position, Vector3 view)
    {
        var diffuse = Vector3.Zero;
        var specular = Vector3.Zero;
        foreach (var light in lights)
        {
            var contribution = Contribution(material, light, normal, position, view);
            diffuse += contribution.Diffuse;
            specular += contribution.Specular;
        }

        return (Vector3.Clamp(diffuse, Vector3.Zero, Vector3.One) * material.DiffuseBrush)
            + (Vector3.Clamp(specular, Vector3.Zero, Vector3.One) * material.SpecularBrush)
            + material.Emissive;
    }

    /// <summary>Computes what one light adds to a vertex.</summary>
    /// <param name="material">The material.</param>
    /// <param name="light">The light.</param>
    /// <param name="normal">The unit normal.</param>
    /// <param name="position">The world position.</param>
    /// <param name="view">The unit direction to the viewer.</param>
    /// <returns>The separate diffuse and specular light responses.</returns>
    private static (Vector3 Diffuse, Vector3 Specular) Contribution(in MaterialValues material, in LightValues light, Vector3 normal, Vector3 position, Vector3 view)
    {
        if (light.Kind == Ambient)
        {
            return (material.Ambient * light.Color, Vector3.Zero);
        }

        var toward = -light.Direction;
        var intensity = 1F;
        if (light.Kind >= LightValues.Point)
        {
            var displacement = light.Position - position;
            var distance = displacement.Length();
            if (light.Range > 0 && distance > light.Range)
            {
                return (Vector3.Zero, Vector3.Zero);
            }

            toward = Unit(displacement);
            intensity = 1 / MathF.Max(light.Constant + (light.Linear * distance) + (light.Quadratic * distance * distance), MinimumDenominator);
            if (light.Kind == LightValues.Spot)
            {
                var coneFactor = ConeFactor(light, toward);
                if (coneFactor < 0)
                {
                    return (Vector3.Zero, Vector3.Zero);
                }

                intensity *= coneFactor;
            }
        }

        var normalLight = MathF.Max(Vector3.Dot(normal, toward), 0);
        var diffuse = material.Diffuse * normalLight;
        var specular = Vector3.Zero;
        if (normalLight > 0 && (material.Mask & SpecularBit) != 0)
        {
            var normalHalf = MathF.Max(Vector3.Dot(normal, Unit(toward + view)), 0);
            if (normalHalf > 0)
            {
                specular = material.Specular * MathF.Pow(normalHalf, material.SpecularPower);
            }
        }

        return (diffuse * light.Color * intensity, specular * light.Color * intensity);
    }

    /// <summary>Computes the spot cone falloff.</summary>
    /// <param name="light">The spot light.</param>
    /// <param name="toward">The unit direction from the pixel to the light.</param>
    /// <returns>The factor from zero through one, or a negative number outside the outer cone.</returns>
    private static float ConeFactor(in LightValues light, Vector3 toward)
    {
        var cone = Vector3.Dot(-toward, light.Direction);
        if (cone < light.OuterCosine)
        {
            return -1;
        }

        return light.InnerCosine > light.OuterCosine
            ? Math.Clamp((cone - light.OuterCosine) / (light.InnerCosine - light.OuterCosine), 0, 1)
            : 1;
    }
}
