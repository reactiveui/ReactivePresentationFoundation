// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation;

/// <summary>Stores an immutable ambient, directional, point or spot light in world coordinates.</summary>
/// <param name="Kind">The ambient, directional, point or spot kind.</param>
/// <param name="Color">The linear-light color.</param>
/// <param name="Position">The world-space position.</param>
/// <param name="Direction">The normalized world-space direction.</param>
/// <param name="Range">The finite range, or zero for unbounded range.</param>
/// <param name="ConstantAttenuation">The constant attenuation coefficient.</param>
/// <param name="LinearAttenuation">The linear attenuation coefficient.</param>
/// <param name="QuadraticAttenuation">The quadratic attenuation coefficient.</param>
/// <param name="InnerConeAngle">The inner cone angle in degrees.</param>
/// <param name="OuterConeAngle">The outer cone angle in degrees.</param>
public readonly record struct ViewportLight(
    uint Kind,
    ViewportColor Color,
    Point3D Position,
    Vector3D Direction,
    double Range,
    double ConstantAttenuation,
    double LinearAttenuation,
    double QuadraticAttenuation,
    double InnerConeAngle,
    double OuterConeAngle);
