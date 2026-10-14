// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Computes aspect-preserving display geometry under finite/unconstrained layout.</summary>
internal static class MediaGeometry
{
    /// <summary>Scales natural video dimensions within the available layout and directional constraint.</summary>
    /// <param name="natural">The unscaled natural video dimensions.</param>
    /// <param name="available">The available layout, including independently unconstrained axes.</param>
    /// <param name="stretch">The aspect-preserving or independent-axis stretch mode.</param>
    /// <param name="direction">The permitted enlargement and reduction.</param>
    /// <returns>The resulting display dimensions, or zero for absent video.</returns>
    internal static Size Scale(Size natural, Size available, Stretch stretch, StretchDirection direction)
    {
        if (natural.Width <= 0 || natural.Height <= 0)
        {
            return default;
        }

        if (stretch == Stretch.None)
        {
            return natural;
        }

        var (horizontal, vertical) = CalculateScaleFactors(natural, available, stretch);
        horizontal = ConstrainScale(horizontal, direction);
        vertical = ConstrainScale(vertical, direction);
        return new(natural.Width * horizontal, natural.Height * vertical);
    }

    /// <summary>Resolves unconstrained axes before selecting a common aspect-preserving scale.</summary>
    /// <param name="natural">The positive natural video dimensions.</param>
    /// <param name="available">The available layout.</param>
    /// <param name="stretch">The stretch mode.</param>
    /// <returns>The horizontal and vertical scale factors.</returns>
    private static (double Horizontal, double Vertical) CalculateScaleFactors(Size natural, Size available, Stretch stretch)
    {
        var horizontal = double.IsPositiveInfinity(available.Width) ? double.NaN : available.Width / natural.Width;
        var vertical = double.IsPositiveInfinity(available.Height) ? double.NaN : available.Height / natural.Height;
        if (double.IsNaN(horizontal))
        {
            horizontal = double.IsNaN(vertical) ? 1 : vertical;
        }

        if (double.IsNaN(vertical))
        {
            vertical = horizontal;
        }

        if (stretch is not (Stretch.Uniform or Stretch.UniformToFill))
        {
            return (horizontal, vertical);
        }

        var factor = stretch == Stretch.Uniform ? Math.Min(horizontal, vertical) : Math.Max(horizontal, vertical);
        return (factor, factor);
    }

    /// <summary>Restricts a resolved axis scale to the permitted direction.</summary>
    /// <param name="scale">The unconstrained axis scale.</param>
    /// <param name="direction">The directional restriction.</param>
    /// <returns>The permitted axis scale.</returns>
    private static double ConstrainScale(double scale, StretchDirection direction) => direction switch
    {
        StretchDirection.UpOnly => Math.Max(1, scale),
        StretchDirection.DownOnly => Math.Min(1, scale),
        _ => scale,
    };
}
