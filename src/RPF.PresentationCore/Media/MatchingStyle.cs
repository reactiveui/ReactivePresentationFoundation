// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/FontFace/MatchingStyle.cs.
namespace System.Windows.Media;

/// <summary>The scaled stretch, style and weight vector WPF uses to rank faces against a request.</summary>
/// <param name="X">The scaled stretch component.</param>
/// <param name="Y">The scaled style component.</param>
/// <param name="Z">The scaled weight component.</param>
internal readonly record struct MatchingStyle(double X, double Y, double Z)
{
    /// <summary>The weight scale of the vector.</summary>
    private const double FontWeightScale = 5;

    /// <summary>The style scale of the vector.</summary>
    private const double FontStyleScale = 7;

    /// <summary>The stretch scale of the vector.</summary>
    private const double FontStretchScale = 11;

    /// <summary>The OpenType weight units that make one weight step.</summary>
    private const double WeightStep = 100;

    /// <summary>Creates the vector of a style, weight and stretch.</summary>
    /// <param name="style">The font style.</param>
    /// <param name="weight">The font weight.</param>
    /// <param name="stretch">The font stretch.</param>
    /// <returns>The scaled vector.</returns>
    internal static MatchingStyle Create(FontStyle style, FontWeight weight, FontStretch stretch) => new(
        (stretch.ToOpenTypeStretch() - FontStretches.Normal.ToOpenTypeStretch()) * FontStretchScale,
        style.GetHashCode() * FontStyleScale,
        (weight.ToOpenTypeWeight() - FontWeights.Normal.ToOpenTypeWeight()) / WeightStep * FontWeightScale);

    /// <summary>Applies WPF's distance, projection and component tie breakers.</summary>
    /// <param name="target">The requested vector.</param>
    /// <param name="best">The best vector so far.</param>
    /// <returns>Whether this vector is a better match than <paramref name="best"/>.</returns>
    internal bool IsBetterMatch(MatchingStyle target, MatchingStyle best)
    {
        var distance = DistanceSquared(target).CompareTo(best.DistanceSquared(target));
        if (distance != 0)
        {
            return distance < 0;
        }

        var projection = Dot(target).CompareTo(best.Dot(target));
        if (projection != 0)
        {
            return projection > 0;
        }

        var component = X.CompareTo(best.X);
        if (component == 0)
        {
            component = Y.CompareTo(best.Y);
        }

        if (component == 0)
        {
            component = Z.CompareTo(best.Z);
        }

        return component > 0;
    }

    /// <summary>Computes the squared distance to another vector.</summary>
    /// <param name="other">The other vector.</param>
    /// <returns>The squared distance.</returns>
    private double DistanceSquared(MatchingStyle other)
    {
        var x = X - other.X;
        var y = Y - other.Y;
        var z = Z - other.Z;
        return (x * x) + (y * y) + (z * z);
    }

    /// <summary>Computes the dot product with another vector.</summary>
    /// <param name="other">The other vector.</param>
    /// <returns>The dot product.</returns>
    private double Dot(MatchingStyle other) => (X * other.X) + (Y * other.Y) + (Z * other.Z);
}
