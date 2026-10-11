// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>The smallest and largest outer size of a window in points, converted from the logical limits of a WPF window.</summary>
/// <param name="MinWidth">The smallest width.</param>
/// <param name="MinHeight">The smallest height.</param>
/// <param name="MaxWidth">The largest width.</param>
/// <param name="MaxHeight">The largest height.</param>
internal readonly record struct MacSizeLimits(double MinWidth, double MinHeight, double MaxWidth, double MaxHeight)
{
    /// <summary>The largest size AppKit uses when a window has no limit: the largest single precision value, which is the default of <c>maxSize</c>.</summary>
    internal const double Unlimited = float.MaxValue;

    /// <summary>Gets the limits of a window that has none.</summary>
    internal static MacSizeLimits None { get; } = new(0, 0, Unlimited, Unlimited);

    /// <summary>Converts the limits of a WPF window.</summary>
    /// <param name="minWidth">The minimum width; negative, NaN and infinite values mean no minimum.</param>
    /// <param name="minHeight">The minimum height.</param>
    /// <param name="maxWidth">The maximum width; infinity and NaN mean no maximum.</param>
    /// <param name="maxHeight">The maximum height.</param>
    /// <returns>The limits; a maximum below its minimum is raised to the minimum, as the minimum wins in WPF.</returns>
    internal static MacSizeLimits From(double minWidth, double minHeight, double maxWidth, double maxHeight)
    {
        var minimumWidth = Minimum(minWidth);
        var minimumHeight = Minimum(minHeight);
        return new(minimumWidth, minimumHeight, Math.Max(Maximum(maxWidth), minimumWidth), Math.Max(Maximum(maxHeight), minimumHeight));
    }

    /// <summary>Limits a width.</summary>
    /// <param name="width">The width.</param>
    /// <returns>The width between the smallest and the largest.</returns>
    internal double ConstrainWidth(double width) => Math.Clamp(width, MinWidth, MaxWidth);

    /// <summary>Limits a height.</summary>
    /// <param name="height">The height.</param>
    /// <returns>The height between the smallest and the largest.</returns>
    internal double ConstrainHeight(double height) => Math.Clamp(height, MinHeight, MaxHeight);

    /// <summary>Converts a minimum.</summary>
    /// <param name="value">The logical minimum.</param>
    /// <returns>Zero for a value that is not a positive finite number.</returns>
    private static double Minimum(double value) => double.IsFinite(value) && value > 0 ? value : 0;

    /// <summary>Converts a maximum.</summary>
    /// <param name="value">The logical maximum.</param>
    /// <returns>The value, or <see cref="Unlimited"/> for NaN, infinity, negative values and values above it.</returns>
    private static double Maximum(double value) => double.IsFinite(value) && value >= 0 ? Math.Min(value, Unlimited) : Unlimited;
}
