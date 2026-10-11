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

    /// <summary>Gets the ordinal of the floater among the floaters of the document when the next layout may cut it into pieces, or a negative number.</summary>
    internal int Floater { get; init; } = -1;

    /// <summary>Gets the index of the top level block that holds the anchor of the floater.</summary>
    internal int Block { get; init; }

    /// <summary>Gets the first UTF-16 offset of the content of the whole floater, which the cuts of the floater are counted from.</summary>
    internal int Content { get; init; }

    /// <summary>Gets the height of the margin, border and padding below the last line of the piece of the floater.</summary>
    internal double EdgeBottom { get; init; }

    /// <summary>Gets the lines of all pieces of the floater, as if the floater were laid out in one piece, or null when the floater is not cut into pieces.</summary>
    internal double[]? Tall { get; init; }

    /// <summary>Gets the index in <see cref="Tall"/> of the first line of this piece.</summary>
    internal int TallStart { get; init; }

    /// <summary>Gets how far the lines of this piece lie below the same lines in <see cref="Tall"/>.</summary>
    internal double Dy { get; init; }

    /// <summary>Gets the top of the piece that follows this piece in another column, or positive infinity when there is none.</summary>
    internal double NextTop { get; init; } = double.PositiveInfinity;

    /// <summary>Gets the bottom of the last piece, as if the pieces that follow this piece continued below it in its column.</summary>
    internal double RunBottom { get; init; }

    /// <summary>Gets the bottom of the obstacle, or of the whole floater when the floater is cut into pieces and this piece is where the rest would continue.</summary>
    internal double ReachBottom => Tall is null ? Bottom : RunBottom;
}
