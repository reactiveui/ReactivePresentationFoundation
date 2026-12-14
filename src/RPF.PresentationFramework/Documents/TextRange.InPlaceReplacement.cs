// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeBase.cs.
namespace System.Windows.Documents;

/// <summary>Replaces text in the runs that hold it without rebuilding the blocks of the document.</summary>
public partial class TextRange
{
    /// <summary>Removes an empty run that a paragraph break left next to other inlines, which a break between two inlines has no run for.</summary>
    /// <param name="paragraph">The paragraph of the run.</param>
    /// <param name="candidate">The run.</param>
    private static void RemoveEmptySplitRun(Paragraph? paragraph, Run? candidate)
    {
        if (paragraph is { Inlines.Count: > 1 } && candidate is { PhysicalText.Length: 0 } && ReferenceEquals(candidate.Parent, paragraph))
        {
            _ = paragraph.Inlines.Remove(candidate);
        }
    }

    /// <summary>Replaces the text of the range in the runs that hold it and joins and splits paragraphs.</summary>
    /// <param name="text">The normalized replacement text.</param>
    /// <returns>Whether the text was replaced, which it is for every document that holds a block.</returns>
    private bool TryReplaceInPlace(string text)
    {
        var document = Start.Document;
        if (document.Blocks.Count == 0)
        {
            return false;
        }

        var start = Start.Utf16Offset;
        var end = End.Utf16Offset;
        document.BeginBlockEdit(Start, End);
        try
        {
            document.BeginChange();
            try
            {
                if (end > start)
                {
                    TextRangeEditParagraphs.DeleteRange(document, start, end);
                }

                if (text.Length > 0)
                {
                    InsertInPlace(document, start, text);
                }
            }
            finally
            {
                document.EndChange();
            }
        }
        finally
        {
            document.EndBlockEdit();
        }

        _start = TextPointer.FromTextOffset(document, start);
        _end = TextPointer.FromTextOffset(document, start + text.Length);
        return true;
    }

    /// <summary>Inserts text into the run that stands at an offset, and gives it the typing formatting of the range.</summary>
    /// <param name="document">The document.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="text">The normalized text, which may hold paragraph breaks.</param>
    private void InsertInPlace(FlowDocument document, int offset, string text)
    {
        var target = TextRangeEditParagraphs.FindInsertionTarget(document.GetSegments(), offset);
        if (target is null)
        {
            return;
        }

        var (paragraph, run, index) = target.Value;

        if (!text.Contains('\n'))
        {
            run.ReplaceTextRange(index, 0, text);
        }
        else if (SupportsParagraphSplit(run))
        {
            var emptyBefore = run.PhysicalText.Length == 0;
            document.RecordParagraphOpeningReplacement(paragraph);
            ReplaceStructuralRun(paragraph, false, run, index, 0, text);
            if (emptyBefore)
            {
                RemoveEmptySplitRun(run.Parent as Paragraph, run);
                RemoveEmptySplitRun(_end.Paragraph, _end.Paragraph?.Inlines.FirstInline as Run);
            }
        }
        else
        {
            run.ReplaceTextRange(index, 0, text);
        }

        foreach (var pair in _typingFormatting)
        {
            if (TextElement.IsEditorFormattingProperty(pair.Key))
            {
                document.ApplyProperty(offset, text.Length, pair.Key, pair.Value);
            }
        }
    }
}
