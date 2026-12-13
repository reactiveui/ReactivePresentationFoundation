// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Applies the flow direction of paragraphs for the text editing commands.</summary>
public partial class FlowDocument
{
    /// <summary>Sets the flow direction of the paragraphs that a range covers, and of the lists that hold them, splitting lists that the range ends inside.</summary>
    /// <param name="start">The first offset of the range.</param>
    /// <param name="length">The length of the range, which is zero for the paragraph of a caret.</param>
    /// <param name="value">The new flow direction.</param>
    internal void ApplyParagraphFlowDirection(int start, int length, FlowDirection value)
    {
        ValidateRange(start, length);
        if (TextEditorLists.FindParagraphs(this, start, start + length) is not { } range)
        {
            return;
        }

        BeginChange();
        try
        {
            TextEditorLists.ApplyFlowDirection(this, range, value);
        }
        finally
        {
            EndChange();
        }
    }

    /// <summary>Sets the flow direction of the paragraphs that several ranges cover.</summary>
    /// <param name = "ranges">The first offset and the offset after the end of each range.</param>
    /// <param name = "value">The new flow direction.</param>
    internal void ApplyParagraphFlowDirections(ReadOnlySpan<(int Start, int End)> ranges, FlowDirection value)
    {
        for (var index = 0; index < ranges.Length; index++)
        {
            ApplyParagraphFlowDirection(ranges[index].Start, ranges[index].End - ranges[index].Start, value);
        }
    }
}
