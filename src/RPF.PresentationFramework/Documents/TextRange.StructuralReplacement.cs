// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Retains existing owners for supported paragraph text replacements.</summary>
public partial class TextRange
{
    /// <summary>Enters the retained split run even when its text is empty.</summary>
    /// <param name="paragraph">The paragraph created by splitting a run.</param>
    /// <returns>The first text position in its split run.</returns>
    private static TextPointer GetSplitRunStart(Paragraph paragraph)
    {
        var insertion = paragraph.ContentStart;
        while (insertion.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementStart
            && insertion.GetAdjacentElement(LogicalDirection.Forward) is Run or Span)
        {
            insertion = insertion.GetPositionAtOffset(1)!;
        }

        return insertion;
    }

    /// <summary>Checks whether an inline split has supported, constructible formatting shells.</summary>
    /// <param name="run">The selected run.</param>
    /// <returns>Whether every split shell uses a supported framework type.</returns>
    private static bool SupportsParagraphSplit(Run run)
    {
        if (run.GetType() != typeof(Run))
        {
            return false;
        }

        for (var ancestor = run.Parent as TextElement; ancestor is not null; ancestor = ancestor.Parent as TextElement)
        {
            var type = ancestor.GetType();
            if (ancestor is Span && type != typeof(Span) && type != typeof(Bold)
                && type != typeof(Italic) && type != typeof(Underline))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks that neither endpoint touches a run boundary.</summary>
    /// <param name="run">The selected run.</param>
    /// <param name="offset">The selected start.</param>
    /// <param name="removed">The selected length.</param>
    /// <returns>Whether both endpoints are strictly inside the run.</returns>
    private static bool IsInteriorRunRange(Run run, int offset, int removed) => offset > 0 && offset + removed < run.PhysicalText.Length;

    /// <summary>Replaces a bounded text selection using the existing symbol editing operations.</summary>
    /// <param name="text">The normalized replacement text.</param>
    /// <param name="unchanged">Whether the replacement leaves the document unchanged.</param>
    /// <returns>Whether the selection has a supported structural replacement.</returns>
    private bool TryReplaceTextStructurally(string text, out bool unchanged)
    {
        unchanged = false;
        if (!SupportsStructuralSelection())
        {
            return false;
        }

        var paragraph = Start.Paragraph!;

        // Selection construction moves paragraph edges through formatting tags to
        // insertion positions. Compare the same normalized symbol boundaries so
        // full selections still retain their native paragraph and final Run.
        var (paragraphStart, paragraphEnd) = NormalizeEndpoints(paragraph.ContentStart, paragraph.ContentEnd);
        var wholeParagraph = Start.CompareTo(paragraphStart) == 0
            && End.CompareTo(paragraphEnd) == 0;
        if (PreserveUnchangedSelection(text, paragraph, wholeParagraph))
        {
            unchanged = true;
            return true;
        }

        Run run;
        int offset;
        int removed;
        if (wholeParagraph && paragraph.Inlines.LastInline is Run last)
        {
            run = last;
            offset = 0;
            removed = run.PhysicalText.Length;
        }
        else if (GetInteriorSelectedRun(text) is Run selected)
        {
            run = selected;
            offset = Start.SymbolOffset - run.ContentStart.SymbolOffset;
            removed = End.SymbolOffset - Start.SymbolOffset;
            if (!IsInteriorRunRange(run, offset, removed))
            {
                return false;
            }
        }
        else
        {
            return false;
        }

        // Paragraph splitting cannot divide an identity-bearing hyperlink.
        if (text.Contains('\n') && !SupportsParagraphSplit(run))
        {
            return false;
        }

        var document = Start.Document;
        document.BeginBlockEdit(Start, End);
        try
        {
            ReplaceStructuralRun(paragraph, wholeParagraph, run, offset, removed, text);
        }
        finally
        {
            document.EndBlockEdit();
        }

        return true;
    }

    /// <summary>Preserves supported selections whose empty assignment makes no document change.</summary>
    /// <param name="text">The normalized replacement.</param>
    /// <param name="paragraph">The selected paragraph.</param>
    /// <param name="wholeParagraph">Whether the whole paragraph is selected.</param>
    /// <returns>Whether the selection has been preserved.</returns>
    private bool PreserveUnchangedSelection(string text, Paragraph paragraph, bool wholeParagraph) =>
        PreserveEmptyInsertion(text) || (wholeParagraph && text.Length == 0 && PreserveEmptyRuns(paragraph));

    /// <summary>Retains an already empty paragraph's direct runs.</summary>
    /// <param name="paragraph">The selected paragraph.</param>
    /// <returns>Whether all its inlines are empty runs.</returns>
    private bool PreserveEmptyRuns(Paragraph paragraph)
    {
        var inlines = paragraph.Inlines;
        if (inlines.FirstInline is not Run first)
        {
            return false;
        }

        foreach (var inline in inlines)
        {
            if (inline is not Run run || run.PhysicalText.Length != 0)
            {
                return false;
            }
        }

        _start = TextPointer.CreateSymbol(Start.Document, first.ContentStart.SymbolOffset, LogicalDirection.Backward);
        _end = _start;
        return true;
    }

    /// <summary>Finds the single run eligible for bounded replacement. Empty deletions require a direct paragraph child.</summary>
    /// <param name="text">The normalized replacement.</param>
    /// <returns>The common endpoint owner, or null for unsupported deletion normalization.</returns>
    private Run? GetInteriorSelectedRun(string text) => Start.Parent is Run selected
        && ReferenceEquals(selected, End.Parent)
        && (text.Length != 0 || selected.Parent is Paragraph) ? selected : null;

    /// <summary>Retains the gravity and inline owners of an empty run insertion point.</summary>
    /// <param name="text">The normalized replacement.</param>
    /// <returns>Whether the assignment needs no document mutation.</returns>
    private bool PreserveEmptyInsertion(string text)
    {
        if (text.Length != 0 || !IsEmpty || Start.Parent is not Run)
        {
            return false;
        }

        _end = _start;
        return true;
    }

    /// <summary>Types text into an empty paragraph of a table cell by adding a run, which keeps the table that the flat text replacement would rebuild.</summary>
    /// <param name="text">The normalized replacement text.</param>
    /// <returns>Whether the text was inserted.</returns>
    private bool TryInsertIntoEmptyCellParagraph(string text)
    {
        if (text.Length == 0 || text.Contains('\n') || !IsEmpty || _typingFormatting.Count != 0 ||
            Start.Parent is not Paragraph { Inlines.Count: 0 } paragraph || TextEditorTables.FindCell(paragraph) is null)
        {
            return false;
        }

        var document = Start.Document;
        document.BeginBlockEdit(Start, End);
        try
        {
            document.BeginChange();
            try
            {
                var run = new Run(text);
                paragraph.Inlines.Add(run);
                _start = TextPointer.CreateSymbol(document, run.ContentStart.SymbolOffset, LogicalDirection.Backward);
                _end = TextPointer.CreateSymbol(document, run.ContentEnd.SymbolOffset);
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

        return true;
    }

    /// <summary>Checks the shared prerequisites for the bounded replacement.</summary>
    /// <returns>Whether both positions belong to one paragraph without typing overrides.</returns>
    private bool SupportsStructuralSelection() => _typingFormatting.Count == 0
        && Start.Paragraph is { } paragraph && ReferenceEquals(paragraph, End.Paragraph);

    /// <summary>Publishes the supported replacement through existing structural mutations.</summary>
    /// <param name="paragraph">The retained paragraph.</param>
    /// <param name="wholeParagraph">Whether to remove preceding inlines.</param>
    /// <param name="run">The retained text run.</param>
    /// <param name="offset">The first selected character.</param>
    /// <param name="removed">The selected character count.</param>
    /// <param name="text">The normalized replacement text.</param>
    private void ReplaceStructuralRun(Paragraph paragraph, bool wholeParagraph, Run run, int offset, int removed, string text)
    {
        var document = Start.Document;
        document.BeginChange();
        try
        {
            if (wholeParagraph)
            {
                // Native WPF retains the final direct Run and its formatting for this selection.
                var inlines = paragraph.Inlines;
                while (inlines.Count > 1)
                {
                    inlines.RemoveAt(0);
                }
            }

            var lines = text.Split("\r\n");
            run.ReplaceTextRange(offset, removed, lines[0]);
            var insertion = TextPointer.CreateSymbol(document, run.ContentStart.SymbolOffset + offset + lines[0].Length);
            for (var index = 1; index < lines.Length; index++)
            {
                var previousParagraph = insertion.Paragraph!;
                _ = insertion.InsertParagraphBreak();
                insertion = GetSplitRunStart((Paragraph)previousParagraph.NextBlock);
                var next = insertion.GetPositionAtOffset(0, LogicalDirection.Backward)!;
                insertion.InsertTextInRun(lines[index]);
                insertion = TextPointer.CreateSymbol(document, next.SymbolOffset + lines[index].Length);
            }

            _start = TextPointer.CreateSymbol(document, run.ContentStart.SymbolOffset + offset, LogicalDirection.Backward);
            _end = text.Length == 0 ? _start : insertion;
        }
        finally
        {
            document.EndChange();
        }
    }
}
