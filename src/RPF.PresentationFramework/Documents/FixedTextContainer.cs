// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace System.Windows.Documents;

/// <summary>
/// Gives access to the text of the pages of a fixed document or document sequence: the <see cref="Glyphs"/> elements of each page in markup order,
/// the selection, and the highlights that show it. WPF infers the reading order from the layout of the page; RPF uses markup order.
/// </summary>
/// <param name="source">The fixed document or fixed document sequence.</param>
internal sealed partial class FixedTextContainer(IDocumentPaginatorSource source)
{
    /// <summary>The character that separates the text runs in the searched text, so a match never spans two of them.</summary>
    internal const char RunSeparator = '';

    /// <summary>The factor from a height to its half.</summary>
    private const double HalfFactor = 0.5;

    /// <summary>The text of the pages that were read, by page index.</summary>
    private readonly Dictionary<int, PageText> _pages = [];

    /// <summary>Gets raised after the selection changed.</summary>
    internal event EventHandler? SelectionChanged;

    /// <summary>Gets the selection, or null when nothing is selected.</summary>
    internal FixedTextRange? Selection { get; private set; }

    /// <summary>Gets the number of pages of the document or of all documents of the sequence.</summary>
    internal int PageCount
    {
        get
        {
            var count = 0;
            foreach (var document in GetDocuments())
            {
                count += document.Pages.Count;
            }

            return count;
        }
    }

    /// <summary>Gets the text runs of a page.</summary>
    /// <param name="page">The page index.</param>
    /// <returns>The runs in markup order; empty when the page cannot be read.</returns>
    internal IReadOnlyList<FixedTextRun> GetRuns(int page) => GetPageText(page)?.Runs ?? [];

    /// <summary>Gets the page element of a page index.</summary>
    /// <param name="page">The page index.</param>
    /// <returns>The page, or null when it cannot be read.</returns>
    internal FixedPage? GetPage(int page) => GetPageText(page)?.Page;

    /// <summary>Gets the position at the start of the text of the whole document.</summary>
    /// <returns>The position, or null when the document has no text.</returns>
    internal FixedTextPosition? GetStart() => GetAllRange() is { } range ? range.Start : null;

    /// <summary>Gets the range of all text of the document.</summary>
    /// <returns>The range, or null when the document has no text.</returns>
    internal FixedTextRange? GetAllRange()
    {
        FixedTextPosition? first = null;
        FixedTextPosition? last = null;
        for (var page = 0; page < PageCount; page++)
        {
            var runs = GetRuns(page);
            if (runs.Count == 0)
            {
                continue;
            }

            first ??= new(page, 0, 0);
            last = new(page, runs.Count - 1, runs[^1].Text.Length);
        }

        return first is { } start && last is { } end ? new(start, end) : null;
    }

    /// <summary>Gets the text of a range.</summary>
    /// <param name="range">The range.</param>
    /// <returns>The text; runs on one line are joined by a space, lines and pages by a line break.</returns>
    internal string GetText(FixedTextRange range)
    {
        var builder = new StringBuilder();
        Rect? previous = null;
        for (var page = range.Start.Page; page <= range.End.Page; page++)
        {
            var runs = GetRuns(page);
            for (var index = 0; index < runs.Count; index++)
            {
                AppendRun(builder, range, runs[index], page, index, ref previous);
            }

            previous = null;
        }

        return builder.ToString();
    }

    /// <summary>Selects a range, or clears the selection.</summary>
    /// <param name="range">The range; null or an empty range clears the selection.</param>
    internal void Select(FixedTextRange? range)
    {
        var old = Selection;
        var next = range is { IsEmpty: false } value ? value : (FixedTextRange?)null;
        if (old == next)
        {
            return;
        }

        Selection = next;
        UpdateHighlights(old);
        UpdateHighlights(next);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Forgets the text that was read, so it is read again when needed.</summary>
    internal void Invalidate() => _pages.Clear();

    /// <summary>Loads the root element of a page and lays it out when it was not laid out.</summary>
    /// <param name="document">The document.</param>
    /// <param name="local">The index of the page in the document.</param>
    /// <returns>The page, or null when it cannot be loaded.</returns>
    private static FixedPage? ReadPageRoot(FixedDocument document, int local)
    {
        FixedPage? root;
        try
        {
            root = document.Pages[local].GetPageRoot(false);
            if (root?.IsArrangeValid == false)
            {
                _ = document.DocumentPaginator.GetPage(local);
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or ApplicationException)
        {
            return null;
        }

        return root;
    }

    /// <summary>Gets whether two runs are on the same line.</summary>
    /// <param name="first">The bounds of the first run.</param>
    /// <param name="second">The bounds of the second run.</param>
    /// <returns>True when the vertical centre of each lies within the other.</returns>
    private static bool SameLine(Rect first, Rect second)
    {
        var firstMiddle = first.Top + (first.Height * HalfFactor);
        var secondMiddle = second.Top + (second.Height * HalfFactor);
        return firstMiddle >= second.Top && firstMiddle <= second.Bottom && secondMiddle >= first.Top && secondMiddle <= first.Bottom;
    }

    /// <summary>Adds the glyph elements below an element to the runs, in markup order.</summary>
    /// <param name="root">The page.</param>
    /// <param name="page">The page index.</param>
    /// <param name="node">The element to visit.</param>
    /// <param name="runs">The runs found so far.</param>
    private static void CollectRuns(FixedPage root, int page, DependencyObject node, List<FixedTextRun> runs)
    {
        if (node is UIElement { Visibility: not Visibility.Visible })
        {
            return;
        }

        if (node is Glyphs glyphs)
        {
            if (!string.IsNullOrEmpty(glyphs.UnicodeString))
            {
                runs.Add(new(root.CreateFixedNode(page, glyphs), glyphs, glyphs.UnicodeString));
            }

            return;
        }

        foreach (var child in LogicalTreeHelper.GetChildren(node))
        {
            if (child is DependencyObject element)
            {
                CollectRuns(root, page, element, runs);
            }
        }
    }

    /// <summary>Gets the documents whose pages make up the text.</summary>
    /// <returns>The documents in order.</returns>
    private List<FixedDocument> GetDocuments()
    {
        List<FixedDocument> documents = [];
        if (source is FixedDocument single)
        {
            documents.Add(single);
        }
        else if (source is FixedDocumentSequence sequence)
        {
            foreach (var reference in sequence.References)
            {
                if (reference.GetDocument(false) is { } document)
                {
                    documents.Add(document);
                }
            }
        }

        return documents;
    }

    /// <summary>Finds the document and the index within it of a page.</summary>
    /// <param name="page">The page index in the whole text.</param>
    /// <returns>The document and the local index, or null when the index is out of range.</returns>
    private (FixedDocument Document, int Local)? Locate(int page)
    {
        if (page < 0)
        {
            return null;
        }

        var remaining = page;
        foreach (var document in GetDocuments())
        {
            if (remaining < document.Pages.Count)
            {
                return (document, remaining);
            }

            remaining -= document.Pages.Count;
        }

        return null;
    }

    /// <summary>Reads the text of a page, or returns what was read before for the same page element.</summary>
    /// <param name="page">The page index.</param>
    /// <returns>The text of the page, or null when the page cannot be read.</returns>
    private PageText? GetPageText(int page)
    {
        if (Locate(page) is not var (document, local))
        {
            return null;
        }

        var root = ReadPageRoot(document, local);
        if (root is not null && _pages.TryGetValue(page, out var cached) && ReferenceEquals(cached.Page, root))
        {
            return cached;
        }

        if (root is null)
        {
            return null;
        }

        List<FixedTextRun> runs = [];
        for (var index = 0; index < root.Children.Count; index++)
        {
            CollectRuns(root, page, root.Children[index], runs);
        }

        var text = new PageText(root, document, runs);
        _pages[page] = text;
        return text;
    }

    /// <summary>Appends the part of a run that a range covers.</summary>
    /// <param name="builder">The text so far.</param>
    /// <param name="range">The range.</param>
    /// <param name="run">The run.</param>
    /// <param name="page">The page index of the run.</param>
    /// <param name="index">The index of the run on the page.</param>
    /// <param name="previous">The bounds of the previous run on the page, in the coordinates of the page; updated.</param>
    private void AppendRun(StringBuilder builder, FixedTextRange range, FixedTextRun run, int page, int index, ref Rect? previous)
    {
        var runStart = new FixedTextPosition(page, index, 0);
        var runEnd = new FixedTextPosition(page, index, run.Text.Length);
        if (range.End <= runStart || range.Start >= runEnd)
        {
            return;
        }

        var from = range.Start > runStart ? range.Start.Offset : 0;
        var to = range.End < runEnd ? range.End.Offset : run.Text.Length;
        var bounds = GetBounds(run, GetPage(page)!);
        if (builder.Length > 0)
        {
            _ = builder.Append(previous is { } before && SameLine(before, bounds) ? ' ' : '\n');
        }

        _ = builder.Append(run.Text, from, to - from);
        previous = bounds;
    }

    /// <summary>Shows a range as highlights on its pages.</summary>
    /// <param name="range">The range, or null.</param>
    private void UpdateHighlights(FixedTextRange? range)
    {
        if (range is not { } value)
        {
            return;
        }

        for (var page = value.Start.Page; page <= value.End.Page; page++)
        {
            if (GetPageText(page) is { } text)
            {
                text.Document.SetHighlights(text.Page, Selection is { } selection ? GetHighlights(selection, page) : []);
            }
        }
    }

    /// <summary>The text of a page that was read.</summary>
    /// <param name="Page">The page element.</param>
    /// <param name="Document">The document that holds the page.</param>
    /// <param name="Runs">The text runs of the page.</param>
    private sealed record PageText(FixedPage Page, FixedDocument Document, List<FixedTextRun> Runs);
}
