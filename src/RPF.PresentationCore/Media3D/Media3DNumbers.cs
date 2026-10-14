// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Defines mathematical dimensions and exact WPF numeric comparison semantics.</summary>
internal static class Media3DNumbers
{
    /// <summary>The component count of a three-dimensional point, vector or size.</summary>
    internal const int SpatialComponentCount = 3;

    /// <summary>The component count of a homogeneous point or quaternion.</summary>
    internal const int HomogeneousComponentCount = 4;

    /// <summary>The component count of an axis-aligned three-dimensional rectangle.</summary>
    internal const int BoundsComponentCount = 6;

    /// <summary>The component count of a four-by-four matrix.</summary>
    internal const int MatrixComponentCount = 16;

    /// <summary>The row width of an augmented four-by-eight inversion matrix.</summary>
    internal const int AugmentedRowLength = 8;

    /// <summary>The total size of an augmented four-by-eight inversion matrix.</summary>
    internal const int AugmentedComponentCount = 32;

    /// <summary>The number of degrees in a half turn.</summary>
    internal const double DegreesPerHalfTurn = 180;

    /// <summary>The number of degrees in a full turn.</summary>
    internal const double DegreesPerTurn = 360;

    /// <summary>The factor relating a quaternion half angle to a full rotation.</summary>
    internal const double DoubleAngleFactor = 2;

    /// <summary>Compares components with the exact Double.Equals semantics documented by WPF.</summary>
    /// <param name="left">The first component.</param>
    /// <param name="right">The second component.</param>
    /// <returns>Whether the component values match, including two NaN values.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Style",
    "SST1473",
    Justification = "WPF value Equals requires exact Double.Equals behavior, including NaN equality; a tolerance changes that contract.")]
    internal static bool EqualValues(double left, double right) => left.Equals(right);

    /// <summary>Compares components with the exact IEEE operator semantics documented by WPF.</summary>
    /// <param name="left">The first component.</param>
    /// <param name="right">The second component.</param>
    /// <returns>Whether the components are exactly equal; NaN is unequal to itself.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Style",
    "SST1473",
    Justification = "WPF equality operators and identity/affine tests require exact component equality, without a numeric tolerance.")]
    internal static bool Exact(double left, double right) => left == right;
}
