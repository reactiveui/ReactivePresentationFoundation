// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeBase.cs.
namespace System.Windows.Documents;

/// <summary>Replaces text in documents that hold lists, tables or sections without rebuilding their blocks.</summary>
public partial class TextRange
{
    /// <summary>Gets whether a document holds a block that is no paragraph, which a flat rebuild of the paragraphs would destroy.</summary>
    /// <param name="document">The document.</param>
    /// <returns>Whether the document holds a list, a table, a section or another block.</returns>
    private static bool HasStructure(FlowDocument document)
    {
        foreach (var block in document.Blocks)
        {
            if (block is not Paragraph)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a deletion removes the separator of two paragraphs, which merges them with the rules of TextRangeEditLists.MergeParagraphs instead of a rebuild of the text.</summary>
    /// <param name="text">The normalized replacement text.</param>
    /// <returns>Whether the text is empty and the range ends in another paragraph than it starts in.</returns>
    private bool IsParagraphJoin(string text) =>
        text.Length == 0 && Start.Paragraph is { } first && End.Paragraph is { } last && !ReferenceEquals(first, last);

    /// <summary>Replaces the text of the range in the runs that hold it and joins and splits paragraphs.</summary>
    /// <param name="text">The normalized replacement text.</param>
    /// <returns>Whether the text was replaced, which it is for documents that hold blocks other than paragraphs.</returns>
    private bool TryReplaceInPlace(string text)
    {
        var document = Start.Document;
        if (!HasStructure(document) && !IsParagraphJoin(text))
        {
            return false;
        }

        var start = Start.Utf16Offset;
        var end = End.Utf16Offset;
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
            document.RecordParagraphOpeningReplacement(paragraph);
            ReplaceStructuralRun(paragraph, false, run, index, 0, text);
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
