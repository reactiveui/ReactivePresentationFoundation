// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Preserves WPF long interpolation arithmetic.</summary>
internal static class Int64AnimationOperations
{
    /// <summary>The signed midpoint adjustment used by WPF integer interpolation.</summary>
    private const double Half = 0.5D;

    /// <summary>Interpolates with WPF's signed rounding and integer subtraction order.</summary>
    /// <param name="from">The origin.</param>
    /// <param name="to">The destination.</param>
    /// <param name="progress">The transformed progress.</param>
    /// <returns>The interpolated integer.</returns>
    internal static long Interpolate(long from, long to, double progress)
    {
        if (progress.CompareTo(0D) == 0)
        {
            return from;
        }

        if (progress.CompareTo(1D) == 0)
        {
            return to;
        }

        var addend = (double)unchecked(to - from);
        addend *= progress;
        addend += addend > 0D ? Half : -Half;
        return unchecked(from + unchecked((long)addend));
    }
}
