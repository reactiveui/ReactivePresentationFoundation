// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>One column of a page: a horizontal band of the document laid out in a single column.</summary>
/// <param name="Top">The top of the band in document coordinates.</param>
/// <param name="Bottom">The bottom of the band in document coordinates.</param>
/// <param name="TextStart">The first UTF-16 offset of the band.</param>
/// <param name="TextEnd">The UTF-16 offset after the band.</param>
/// <param name="EndedBy">What forced the band to end, or none when the next content did not fit.</param>
/// <param name="Holes">Pairs of the first offset and the offset after text inside the range that another band shows (the part of a floater that continues on the next page), or null.</param>
internal readonly record struct FlowSlab(double Top, double Bottom, int TextStart, int TextEnd, FlowBreakKind EndedBy, int[]? Holes = null)
{
    /// <summary>Gets the height of the band.</summary>
    internal double Height => Bottom - Top;

    /// <summary>Checks whether an offset lies in a hole of the band.</summary>
    /// <param name="offset">The UTF-16 offset.</param>
    /// <returns>Whether another band shows the text at the offset.</returns>
    internal bool InHole(int offset)
    {
        if (Holes is not { } holes)
        {
            return false;
        }

        for (var index = 0; index + 1 < holes.Length; index += FlowObstacle.RangeStride)
        {
            if (offset >= holes[index] && offset < holes[index + 1])
            {
                return true;
            }
        }

        return false;
    }
}
