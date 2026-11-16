// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Software;

/// <summary>A validated light with its direction normalized and cone angles turned into cosines.</summary>
/// <param name="Kind">The light kind: 0 ambient, 1 directional, 2 point, 3 spot.</param>
/// <param name="Color">The sRGB light colour.</param>
/// <param name="Position">The world position of point and spot lights.</param>
/// <param name="Range">The distance beyond which a point or spot light has no effect; zero means unlimited.</param>
/// <param name="Direction">The unit direction light travels, for directional and spot lights.</param>
/// <param name="InnerCosine">The cosine of half the inner cone angle.</param>
/// <param name="OuterCosine">The cosine of half the outer cone angle.</param>
/// <param name="Constant">The constant attenuation term.</param>
/// <param name="Linear">The linear attenuation term.</param>
/// <param name="Quadratic">The quadratic attenuation term.</param>
internal readonly record struct LightValues(
    uint Kind,
    Vector3 Color,
    Vector3 Position,
    float Range,
    Vector3 Direction,
    float InnerCosine,
    float OuterCosine,
    float Constant,
    float Linear,
    float Quadratic)
{
    /// <summary>The kind of a directional light.</summary>
    internal const uint Directional = 1;

    /// <summary>The kind of a point light.</summary>
    internal const uint Point = 2;

    /// <summary>The kind of a spot light.</summary>
    internal const uint Spot = 3;

    /// <summary>The highest light kind.</summary>
    private const uint MaximumKind = 3;

    /// <summary>The widest cone angle in degrees.</summary>
    private const float MaximumConeDegrees = 180;

    /// <summary>The factor that turns a full cone angle into the half angle.</summary>
    private const float Half = 0.5F;

    /// <summary>Validates a light record and distils its shading inputs.</summary>
    /// <param name="light">The record.</param>
    /// <returns>The shading inputs.</returns>
    /// <exception cref="ViewportStatusException">The light is invalid.</exception>
    internal static LightValues From(NativeLight light)
    {
        ValidateScalars(light);
        ValidateRanges(light);
        return new(
            light.Kind,
            new((float)ViewportMath.SrgbLighting(light.Color.X), (float)ViewportMath.SrgbLighting(light.Color.Y), (float)ViewportMath.SrgbLighting(light.Color.Z)),
            new(light.Position.X, light.Position.Y, light.Position.Z),
            light.Range,
            NormalizedDirection(light),
            ConeCosine(light.InnerCone),
            ConeCosine(light.OuterCone),
            light.ConstantAttenuation,
            light.LinearAttenuation,
            light.QuadraticAttenuation);
    }

    /// <summary>Checks the kind, reserved fields and that every number is finite and non-negative where required.</summary>
    /// <param name="light">The record.</param>
    private static void ValidateScalars(NativeLight light)
    {
        ViewportStatusException.Require(light.Kind <= MaximumKind && light.Reserved == 0 && light.ReservedTail == 0, ViewportStatus.InvalidArgument);
        ViewportValidation.RequireFinite(light.Color.X, light.Color.Y, light.Color.Z, light.Position.X, light.Position.Y, light.Position.Z);
        ViewportValidation.RequireFinite(light.Direction.X, light.Direction.Y, light.Direction.Z, light.Range);
        ViewportValidation.RequireFinite(light.ConstantAttenuation, light.LinearAttenuation, light.QuadraticAttenuation, light.InnerCone, light.OuterCone);
        ViewportStatusException.Require(
            light.Color.X >= 0 && light.Color.Y >= 0 && light.Color.Z >= 0 && light.Range >= 0
            && light.ConstantAttenuation >= 0 && light.LinearAttenuation >= 0 && light.QuadraticAttenuation >= 0,
            ViewportStatus.InvalidArgument);
    }

    /// <summary>Checks the rules that depend on the light kind.</summary>
    /// <param name="light">The record.</param>
    private static void ValidateRanges(NativeLight light)
    {
        var hasAttenuation = light.ConstantAttenuation is not 0 || light.LinearAttenuation is not 0 || light.QuadraticAttenuation is not 0;
        ViewportStatusException.Require(light.Kind < Point || hasAttenuation, ViewportStatus.InvalidArgument);
        var validCone = light.InnerCone >= 0 && light.InnerCone <= light.OuterCone && light.OuterCone <= MaximumConeDegrees;
        ViewportStatusException.Require(light.Kind != Spot || validCone, ViewportStatus.InvalidArgument);
    }

    /// <summary>Normalizes the direction of the kinds that use it.</summary>
    /// <param name="light">The record.</param>
    /// <returns>The direction, normalized for directional and spot lights.</returns>
    private static Vector3 NormalizedDirection(NativeLight light)
    {
        var direction = new Vector3(light.Direction.X, light.Direction.Y, light.Direction.Z);
        if (light.Kind is not (Directional or Spot))
        {
            return direction;
        }

        var norm = Math.Sqrt(((double)direction.X * direction.X) + ((double)direction.Y * direction.Y) + ((double)direction.Z * direction.Z));
        ViewportStatusException.Require(norm is not 0, ViewportStatus.InvalidArgument);
        return new((float)(direction.X / norm), (float)(direction.Y / norm), (float)(direction.Z / norm));
    }

    /// <summary>Converts a full cone angle in degrees to the cosine of its half angle.</summary>
    /// <param name="degrees">The cone angle.</param>
    /// <returns>The cosine.</returns>
    private static float ConeCosine(float degrees) => MathF.Cos(float.DegreesToRadians(degrees) * Half);
}
