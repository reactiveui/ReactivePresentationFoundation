// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The cluster that follows a cluster, as the line breaking rules that look one cluster ahead see it (LB15b, LB19a and the second form of LB28a).</summary>
/// <param name="Class">The class of the next cluster; combining marks and joiners that attach to the cluster before are skipped.</param>
/// <param name="Wide">Whether the next cluster has an East Asian width of F, W or H.</param>
/// <param name="Present">Whether there is a next cluster; false stands for the end of the text.</param>
internal readonly record struct BreakLookahead(LineBreakClass Class, bool Wide, bool Present)
{
    /// <summary>Finds the next cluster that starts at or after an index of a text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index to start at.</param>
    /// <returns>The next cluster, or an absent one when the text ends first.</returns>
    internal static BreakLookahead Scan(string text, int index)
    {
        for (var position = index; position < text.Length;)
        {
            var codePoint = LineBreakClasses.CodePointAt(text, position);
            var value = LineBreakClasses.GetClass(codePoint);
            if (value is not (LineBreakClass.CombiningMark or LineBreakClass.ZeroWidthJoiner))
            {
                return new(value, LineBreakClasses.IsWide(codePoint), true);
            }

            position += LineBreakClasses.GetUtf16Length(codePoint);
        }

        return default;
    }

    /// <summary>Finds the first cluster after a segment of a line.</summary>
    /// <param name="segments">The segments of the line.</param>
    /// <param name="index">The index of the segment the cluster precedes.</param>
    /// <returns>The next cluster, or an absent one when the content ends first.</returns>
    internal static BreakLookahead AfterSegment(List<LineSegment> segments, int index)
    {
        for (var next = index + 1; next < segments.Count; next++)
        {
            var segment = segments[next];
            switch (segment.Kind)
            {
                case LineSegmentKind.Text:
                {
                    var found = Scan(segment.Text, 0);
                    if (found.Present)
                    {
                        return found;
                    }

                    break;
                }

                case LineSegmentKind.Tab:
                    return new(LineBreakClass.Tab, false, true);
                case LineSegmentKind.Embedded:
                    return new(LineBreakClass.Ideograph, false, true);
                case LineSegmentKind.EndOfLine:
                    return new(LineBreakClass.Newline, false, true);
                default:
                    break;
            }
        }

        return default;
    }
}
