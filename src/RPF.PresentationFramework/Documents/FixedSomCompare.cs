// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMSemanticBox.cs.
namespace System.Windows.Documents;

/// <summary>The spatial comparisons that decide the reading order of the boxes of a fixed page.</summary>
internal static class FixedSomCompare
{
    /// <summary>The share of the longer width below which two left edges count as equal.</summary>
    private const double EqualEdgeRatio = 0.1;

    /// <summary>The share of the smaller height that two boxes must overlap to be on one line.</summary>
    private const double SameLineRatio = 0.5;

    /// <summary>Gets whether two coordinates are exactly equal, as the <c>==</c> comparisons of the page constructor of WPF decide: no tolerance, and NaN equals nothing.</summary>
    /// <param name="first">The first coordinate.</param>
    /// <param name="second">The second coordinate.</param>
    /// <returns>True when the values are the same number.</returns>
    internal static bool AreExactlyEqual(double first, double second)
    {
        // The bits are equal for the same number, and differ only in the sign bit for positive and negative zero, which are equal.
        var firstBits = BitConverter.DoubleToInt64Bits(first);
        var secondBits = BitConverter.DoubleToInt64Bits(second);
        return !double.IsNaN(first) && (firstBits == secondBits || ((firstBits | secondBits) << 1) == 0);
    }

    /// <summary>Compares two boxes along the horizontal axis.</summary>
    /// <param name="thisRect">The bounds of the first box.</param>
    /// <param name="otherRect">The bounds of the second box.</param>
    /// <param name="rtl">Whether the reading direction is right to left.</param>
    /// <returns>Where the first box lies relative to the second.</returns>
    internal static FixedSomSpatial Horizontal(Rect thisRect, Rect otherRect, bool rtl)
    {
        var thisReference = rtl ? thisRect.Right : thisRect.Left;
        var otherReference = rtl ? otherRect.Right : otherRect.Left;
        var result = HorizontalLeftToRight(thisRect, otherRect, thisReference, otherReference);
        return rtl && result != FixedSomSpatial.Equal ? Invert(result) : result;
    }

    /// <summary>Compares two boxes along the vertical axis.</summary>
    /// <param name="thisRect">The bounds of the first box.</param>
    /// <param name="otherRect">The bounds of the second box.</param>
    /// <returns>Where the first box lies relative to the second.</returns>
    internal static FixedSomSpatial Vertical(Rect thisRect, Rect otherRect)
    {
        if (LayoutTransformMath.AreClose(thisRect.Top, otherRect.Top))
        {
            return FixedSomSpatial.Equal;
        }

        if (thisRect.Bottom <= otherRect.Top)
        {
            return FixedSomSpatial.Before;
        }

        if (otherRect.Bottom <= thisRect.Top)
        {
            return FixedSomSpatial.After;
        }

        return thisRect.Top < otherRect.Top ? FixedSomSpatial.OverlapBefore : FixedSomSpatial.OverlapAfter;
    }

    /// <summary>Decides whether two lines of text are on the same line from the distance of their tops and their heights.</summary>
    /// <param name="verticalDistance">The top of the second line minus the top of the first.</param>
    /// <param name="fontSize1">The height of the first line.</param>
    /// <param name="fontSize2">The height of the second line.</param>
    /// <returns>True when the lines overlap by more than half of the smaller height.</returns>
    internal static bool IsSameLine(double verticalDistance, double fontSize1, double fontSize2)
    {
        var smallSize = fontSize1 < fontSize2 ? fontSize1 : fontSize2;
        var overlap = verticalDistance > 0 ? fontSize1 - verticalDistance : fontSize2 + verticalDistance;
        return (overlap / smallSize) > SameLineRatio;
    }

    /// <summary>Turns a comparison around, as when the other box is the one compared.</summary>
    /// <param name="comparison">The comparison.</param>
    /// <returns>The comparison seen from the other box.</returns>
    private static FixedSomSpatial Invert(FixedSomSpatial comparison) => comparison switch
    {
        FixedSomSpatial.Before => FixedSomSpatial.After,
        FixedSomSpatial.After => FixedSomSpatial.Before,
        FixedSomSpatial.OverlapBefore => FixedSomSpatial.OverlapAfter,
        FixedSomSpatial.OverlapAfter => FixedSomSpatial.OverlapBefore,
        _ => comparison,
    };

    /// <summary>Compares two boxes along the horizontal axis as if the reading direction were left to right.</summary>
    /// <param name="thisRect">The bounds of the first box.</param>
    /// <param name="otherRect">The bounds of the second box.</param>
    /// <param name="thisReference">The reference edge of the first box.</param>
    /// <param name="otherReference">The reference edge of the second box.</param>
    /// <returns>Where the first box lies relative to the second.</returns>
    private static FixedSomSpatial HorizontalLeftToRight(Rect thisRect, Rect otherRect, double thisReference, double otherReference)
    {
        if (LayoutTransformMath.AreClose(thisReference, otherReference))
        {
            return FixedSomSpatial.Equal;
        }

        if (thisRect.Right < otherRect.Left)
        {
            return FixedSomSpatial.Before;
        }

        if (otherRect.Right < thisRect.Left)
        {
            return FixedSomSpatial.After;
        }

        var overlap = Math.Abs(thisReference - otherReference);
        var longerWidth = thisRect.Width > otherRect.Width ? thisRect.Width : otherRect.Width;
        if ((overlap / longerWidth) < EqualEdgeRatio)
        {
            return FixedSomSpatial.Equal;
        }

        return thisRect.Left < otherRect.Left ? FixedSomSpatial.OverlapBefore : FixedSomSpatial.OverlapAfter;
    }
}
