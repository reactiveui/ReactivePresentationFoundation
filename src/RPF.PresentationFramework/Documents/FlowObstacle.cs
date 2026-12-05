// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>A floater or figure of the document laid out in one column, as the planner needs it to cut pages.</summary>
/// <param name="Top">The top of the margin box.</param>
/// <param name="Bottom">The bottom of the margin box.</param>
/// <param name="Lines">The lines of the content of a floater, which can be cut across pages, as groups of top, bottom, first offset and end offset; null for a figure, which is not split.</param>
/// <param name="TextStart">The first UTF-16 offset of the content.</param>
/// <param name="TextEnd">The UTF-16 offset after the content.</param>
internal readonly record struct FlowObstacle(double Top, double Bottom, double[]? Lines, int TextStart, int TextEnd)
{
    /// <summary>The number of offsets that describe a range: the first and the one after it.</summary>
    internal const int RangeStride = 2;

    /// <summary>The number of values that describe a line: top, bottom, first offset and end offset.</summary>
    internal const int LineStride = 4;

    /// <summary>The position of the first offset of a line among its values.</summary>
    internal const int LineStartOffset = 2;

    /// <summary>The position of the end offset of a line among its values.</summary>
    internal const int LineEndOffset = 3;

    /// <summary>Gets a value indicating whether the content can continue on the next page.</summary>
    internal bool IsSplittable => Lines is not null;
}
