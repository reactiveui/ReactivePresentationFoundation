// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Matching behavior adapted from dotnet/wpf v10.0.13 MatchingStyle.cs.

namespace System.Windows.Media;

/// <summary>Selects the closest composite family typeface using WPF's style vector.</summary>
internal static class CompositeFontStyleMatcher
{
    /// <summary>Gets the best matching family typeface, or null for an empty list.</summary>
    /// <param name="faces">The family typeface definitions.</param>
    /// <param name="style">The requested style.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="stretch">The requested stretch.</param>
    /// <returns>The selected definition.</returns>
    internal static FamilyTypeface? Find(FamilyTypefaceCollection? faces, FontStyle style, FontWeight weight, FontStretch stretch)
    {
        if (faces is null || faces.Count == 0)
        {
            return null;
        }

        var target = Vector.Create(style, weight, stretch);
        var bestFace = faces[0];
        var best = Vector.Create(bestFace.Style, bestFace.Weight, bestFace.Stretch);
        for (var index = 1; index < faces.Count; index++)
        {
            var candidateFace = faces[index];
            var candidate = Vector.Create(candidateFace.Style, candidateFace.Weight, candidateFace.Stretch);
            if (candidate.IsBetterThan(target, best))
            {
                bestFace = candidateFace;
                best = candidate;
            }
        }

        return bestFace;
    }

    /// <summary>A WPF style-matching vector.</summary>
    /// <param name="X">The stretch component.</param>
    /// <param name="Y">The style component.</param>
    /// <param name="Z">The weight component.</param>
    private readonly record struct Vector(double X, double Y, double Z)
    {
        /// <summary>Constructs the scaled WPF style vector.</summary>
        /// <param name="style">The font style.</param>
        /// <param name="weight">The font weight.</param>
        /// <param name="stretch">The font stretch.</param>
        /// <returns>The scaled vector.</returns>
        internal static Vector Create(FontStyle style, FontWeight weight, FontStretch stretch)
        {
            const double weightScale = 5;
            const double styleScale = 7;
            const double stretchScale = 11;
            const double weightUnit = 100;
            return new(
                (stretch.ToOpenTypeStretch() - FontStretches.Normal.ToOpenTypeStretch()) * stretchScale,
                style.GetHashCode() * styleScale,
                (weight.ToOpenTypeWeight() - FontWeights.Normal.ToOpenTypeWeight()) / weightUnit * weightScale);
        }

        /// <summary>Applies WPF's distance, projection and component tie breakers.</summary>
        /// <param name="target">The requested vector.</param>
        /// <param name="best">The current best vector.</param>
        /// <returns>Whether this vector is a better match.</returns>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "SST1473", Justification = "WPF's matching algorithm uses exact floating-point comparisons for tie breakers.")]
        internal bool IsBetterThan(Vector target, Vector best)
        {
            var currentDistance = DistanceSquared(target);
            var bestDistance = best.DistanceSquared(target);
            if (currentDistance != bestDistance)
            {
                return currentDistance < bestDistance;
            }

            var currentDot = Dot(target);
            var bestDot = best.Dot(target);
            return currentDot != bestDot
                ? currentDot > bestDot
                : X > best.X || (X == best.X && (Y > best.Y || (Y == best.Y && Z > best.Z)));
        }

        /// <summary>Computes squared Euclidean distance.</summary>
        /// <param name="other">The other vector.</param>
        /// <returns>The squared distance.</returns>
        private double DistanceSquared(Vector other)
        {
            var x = X - other.X;
            var y = Y - other.Y;
            var z = Z - other.Z;
            return (x * x) + (y * y) + (z * z);
        }

        /// <summary>Computes a dot product.</summary>
        /// <param name="other">The other vector.</param>
        /// <returns>The dot product.</returns>
        private double Dot(Vector other) => (X * other.X) + (Y * other.Y) + (Z * other.Z);
    }
}
