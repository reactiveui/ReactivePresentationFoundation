// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>The columns of a laid out table: their calculated widths and the space the table has left for them.</summary>
/// <param name="widths">The calculated width of each column, which the info keeps and callers must not change.</param>
/// <param name="availableWidth">The width the columns may use together with the space between them.</param>
/// <param name="spacing">The space between cells.</param>
/// <param name="rightToLeft">Whether the first column is at the right.</param>
internal sealed class FlowTableColumnInfo(double[] widths, double availableWidth, double spacing, bool rightToLeft)
{
    /// <summary>Gets the calculated width of each column.</summary>
    internal double[] Widths { get; } = widths;

    /// <summary>Gets the width the columns may use together with the space between them.</summary>
    internal double AvailableWidth { get; } = availableWidth;

    /// <summary>Gets the space between cells.</summary>
    internal double Spacing { get; } = spacing;

    /// <summary>Gets a value indicating whether the first column is at the right.</summary>
    internal bool RightToLeft { get; } = rightToLeft;

    /// <summary>Gets the width the last column may grow by: the available width minus the columns and the space after each of them.</summary>
    internal double FreeWidth
    {
        get
        {
            var free = AvailableWidth;
            for (var index = 0; index < Widths.Length; index++)
            {
                free -= Widths[index] + Spacing;
            }

            return Math.Max(free, 0);
        }
    }
}
