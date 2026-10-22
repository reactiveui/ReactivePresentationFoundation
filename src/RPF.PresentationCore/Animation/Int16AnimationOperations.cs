// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Preserves canonical short interpolation arithmetic.</summary>
internal static class Int16AnimationOperations
{
    /// <summary>The signed midpoint rounding adjustment.</summary>
    private const double Half = 0.5D;

    /// <summary>Interpolates with the canonical signed displacement rounding and narrowing.</summary>
    /// <param name="from">The origin.</param>
    /// <param name="to">The destination.</param>
    /// <param name="progress">The transformed progress.</param>
    /// <returns>The interpolated integer.</returns>
    internal static short Interpolate(short from, short to, double progress)
    {
        if (progress.CompareTo(0D) == 0)
        {
            return from;
        }

        if (progress.CompareTo(1D) == 0)
        {
            return to;
        }

        var addend = (double)(to - from);
        addend *= progress;
        addend += addend > 0D ? Half : -Half;
        return unchecked((short)(from + unchecked((short)addend)));
    }
}
