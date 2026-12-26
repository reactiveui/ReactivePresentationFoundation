// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Text;

namespace System.Windows.Documents;

/// <summary>
/// Gives access to the text of the pages of a fixed document or document sequence: the <see cref="Glyphs"/> elements of each page in reading order,
/// the selection, and the highlights that show it. The reading order is inferred from the layout of the page as WPF does.
/// For a document sequence the container reads each page from the container of the document that holds it, numbers the pages across the documents, and gives
/// and takes the positions of the <see cref="DocumentSequenceTextContainer"/> of the sequence.
/// </summary>
/// <param name="source">The fixed document or fixed document sequence.</param>
internal sealed partial class FixedTextContainer(IDocumentPaginatorSource source) : ITextContainer
{
    /// <summary>The character that separates the text runs in the searched text, so a match never spans two of them.</summary>
    internal const char RunSeparator = '';

    /// <summary>The text that stands for an image: a space, as for any embedded object.</summary>
    private const string ImageText = " ";

    /// <summary>The text of the pages that were read, by page index.</summary>
    private readonly Dictionary<int, PageText> _pages = [];

    /// <summary>The text views of the pages, by page index.</summary>
    private readonly Dictionary<int, FixedTextView> _views = [];

    /// <summary>The flow order of the pages and the structure of each page.</summary>
    private FixedTextBuilder? _builder;

    /// <summary>Gets raised after the selection changed.</summary>
    internal event EventHandler? SelectionChanged;

    /// <summary>Gets the fixed document or fixed document sequence that the text is of.</summary>
    internal IDocumentPaginatorSource Source => source;

    /// <summary>Gets the selection, or null when nothing is selected.</summary>
    internal FixedTextRange? Selection { get; private set; }

    /// <summary>Gets the selection of the text, which keeps the anchor and the moving position, as WPF's <c>ITextContainer.TextSelection</c> holds the selection of its editor.</summary>
    internal FixedTextSelection TextSelection => field ??= new(this);

    /// <summary>Gets the number of pages of the document or of all documents of the sequence.</summary>
    internal int PageCount => source is FixedDocument single ? single.Pages.Count : CountSequencePages();

    /// <summary>Gets the text runs of a page.</summary>
    /// <param name="page">The page index.</param>
    /// <returns>The runs in reading order; empty when the page cannot be read.</returns>
    internal IReadOnlyList<FixedTextRun> GetRuns(int page) => GetPageText(page)?.Runs ?? [];

    /// <summary>Gets the flow elements that divide the text of a page: its paragraphs, tables, lists, figures and images.</summary>
    /// <param name="page">The page index.</param>
    /// <returns>The page with the runs in reading order and the flow elements, or null when the page cannot be read.</returns>
    internal FixedFlowPage? GetFlow(int page) => GetPageText(page)?.Flow;

    /// <summary>Gets what is known of a page: where its text lies in the flow order and its lines.</summary>
    /// <param name="page">The page index.</param>
    /// <returns>The structure of the page; null when the page cannot be read.</returns>
    internal FixedPageStructure? GetStructure(int page) => GetPageText(page)?.Structure;

    /// <summary>Gets the text view of a page, which answers the positions, rectangles and lines of the page.</summary>
    /// <param name="page">The page index.</param>
    /// <returns>The view; the same view for each call with the same index.</returns>
    internal FixedTextView GetTextView(int page)
    {
        ref var view = ref CollectionsMarshal.GetValueRefOrAddDefault(_views, page, out _);
        return view ??= new(this, page);
    }

    /// <summary>Gets the page element of a page index.</summary>
    /// <param name="page">The page index.</param>
    /// <returns>The page, or null when it cannot be read.</returns>
    internal FixedPage? GetPage(int page) => GetPageText(page)?.Page;

    /// <summary>Gets the position at the start of the text of the whole document.</summary>
    /// <returns>The position, or null when the document has no text.</returns>
    internal ITextPointer? GetStart() => GetAllRange() is { } range ? range.Start : null;

    /// <summary>Gets whether the document has text: it reads the pages up to the first page with text, where the range of all text reads every page.</summary>
    /// <returns>Whether a page has a text run.</returns>
    internal bool HasText()
    {
        var count = PageCount;
        for (var page = 0; page < count; page++)
        {
            if (GetRuns(page).Count > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the range of all text of the document.</summary>
    /// <returns>The range, or null when the document has no text.</returns>
    internal FixedTextRange? GetAllRange() => GetAllSpan() is { } span ? CreateRange(span) : null;

    /// <summary>Gets the text of a range.</summary>
    /// <param name="range">The range.</param>
    /// <returns>The text in reading order; runs that are not adjacent are joined by a space, paragraphs and pages by a line break.</returns>
    internal string GetText(FixedTextRange range) => GetText(GetSpan(range));

    /// <summary>Gets the text of a range.</summary>
    /// <param name="range">The range.</param>
    /// <returns>The text in reading order; runs that are not adjacent are joined by a space, paragraphs and pages by a line break.</returns>
    internal string GetText(FixedTextSpan range)
    {
        var builder = new StringBuilder();
        for (var page = range.Start.Page; page <= range.End.Page; page++)
        {
            var runs = GetRuns(page);
            for (var index = 0; index < runs.Count; index++)
            {
                AppendRun(builder, range, runs[index], page, index);
            }
        }

        return builder.ToString();
    }

    /// <summary>Reads a UI Automation range, counting both UTF-16 units of a paragraph or page break.</summary>
    /// <param name="range">The selected document positions.</param>
    /// <param name="maxLength">The maximum number of UTF-16 units, or minus one for all text.</param>
    /// <returns>The requested prefix with WPF text pattern line endings.</returns>
    internal string GetAutomationText(FixedTextRange range, int maxLength)
    {
        if (maxLength == 0 || range.IsEmpty)
        {
            return string.Empty;
        }

        var span = GetSpan(range);
        var length = ReadAutomationText(span, maxLength < 0 ? int.MaxValue : maxLength, default);
        return string.Create(length, (Container: this, Range: span), static (buffer, state) =>
            state.Container.ReadAutomationText(state.Range, buffer.Length, buffer));
    }

    /// <summary>Gets the places of the first and the last character of the text of the whole document.</summary>
    /// <returns>The span, or null when the document has no text.</returns>
    internal FixedTextSpan? GetAllSpan()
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

    /// <summary>Selects a range, or clears the selection.</summary>
    /// <param name="range">The range; null or an empty range clears the selection.</param>
    internal void Select(FixedTextRange? range)
    {
        if (range is { } value)
        {
            Select(value.Start, value.End, value.IncludesFlowEnd);
            return;
        }

        TextSelection.Clear();
    }

    /// <summary>Selects the text between an anchor and the end that moves.</summary>
    /// <param name="anchor">The end that stays where it is when the selection is extended.</param>
    /// <param name="active">The end that moves; it may lie before the anchor.</param>
    internal void Select(ITextPointer anchor, ITextPointer active) => Select(anchor, active, false);

    /// <summary>Selects the text between an anchor and the end that moves.</summary>
    /// <param name="anchor">The end that stays where it is when the selection is extended.</param>
    /// <param name="active">The end that moves; it may lie before the anchor.</param>
    /// <param name="includesFlowEnd">Whether the selection reaches the end of the flow of the document, which then holds the leftover hyperlinks of the pages.</param>
    internal void Select(ITextPointer anchor, ITextPointer active, bool includesFlowEnd) => TextSelection.Select(anchor, active, includesFlowEnd);

    /// <summary>Forgets the text that was read, so it is read again when needed.</summary>
    internal void Invalidate()
    {
        if (source is FixedDocumentSequence)
        {
            foreach (var document in GetDocuments())
            {
                document.FixedContainer.Invalidate();
            }
        }

        _pages.Clear();
        _builder = null;
        _start = null;
        _end = null;
        _containerElement = null;
    }

    /// <summary>Sets the selected range that <see cref="TextSelection"/> keeps, redraws the highlights and raises the change event.</summary>
    /// <param name="range">The new selection.</param>
    internal void SetSelection(FixedTextRange? range)
    {
        var old = Selection;
        var next = range is { IsEmpty: false } value ? value : (FixedTextRange?)null;
        if (old == next)
        {
            return;
        }

        Selection = next;
        UpdateSelectionHighlights(next);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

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
                LayOutPage(document, root);
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or ApplicationException)
        {
            return null;
        }

        return root;
    }

    /// <summary>Lays a page out at its size, which costs nothing for a page that was laid out at that size.</summary>
    /// <param name="document">The document that holds the page.</param>
    /// <param name="page">The page.</param>
    private static void LayOutPage(FixedDocument document, FixedPage page)
    {
        if (document.DocumentPaginator is FixedDocumentPaginator paginator)
        {
            paginator.LayOutPage(page);
        }
    }

    /// <summary>Copies the part of a text segment that fits, or counts it when measuring.</summary>
    /// <param name="text">The segment to read.</param>
    /// <param name="limit">Maximum length of the entire result.</param>
    /// <param name="destination">The target string or an empty span when counting.</param>
    /// <param name="written">Number of characters already consumed.</param>
    private static void ReadSegment(ReadOnlySpan<char> text, int limit, Span<char> destination, ref int written)
    {
        var count = Math.Min(text.Length, limit - written);
        if (!destination.IsEmpty)
        {
            text[..count].CopyTo(destination[written..]);
        }

        written += count;
    }

    /// <summary>Appends the part of a run that a range covers.</summary>
    /// <param name="builder">The text so far.</param>
    /// <param name="range">The range.</param>
    /// <param name="run">The run.</param>
    /// <param name="page">The page index of the run.</param>
    /// <param name="index">The index of the run on the page.</param>
    private static void AppendRun(StringBuilder builder, FixedTextSpan range, FixedTextRun run, int page, int index)
    {
        var runStart = new FixedTextPosition(page, index, 0);
        var runEnd = new FixedTextPosition(page, index, run.Text.Length);
        if (range.End <= runStart || range.Start >= runEnd)
        {
            return;
        }

        var from = range.Start > runStart ? range.Start.Offset : 0;
        var to = range.End < runEnd ? range.End.Offset : run.Text.Length;
        if (builder.Length > 0 && run.Break != FixedTextBreak.None)
        {
            _ = builder.Append('\n');
        }

        _ = builder.Append(run.Text, from, to - from);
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

        if (node is UIElement image && FixedSomLineBuilder.IsImage(node))
        {
            runs.Add(new(root.CreateFixedNode(page, image), image, ImageText));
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

    /// <summary>Counts the pages of the documents of the sequence, which are the pages of the text when the source is a sequence.</summary>
    /// <returns>The number of pages; zero when the source is not a sequence.</returns>
    private int CountSequencePages()
    {
        var count = 0;
        if (source is FixedDocumentSequence sequence)
        {
            foreach (var reference in sequence.References)
            {
                count += reference.GetDocument(false)?.Pages.Count ?? 0;
            }
        }

        return count;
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

        if (source is FixedDocument single)
        {
            return page < single.Pages.Count ? (single, page) : null;
        }

        var remaining = page;
        if (source is FixedDocumentSequence sequence)
        {
            foreach (var reference in sequence.References)
            {
                if (reference.GetDocument(false) is not { } document)
                {
                    continue;
                }

                if (remaining < document.Pages.Count)
                {
                    return (document, remaining);
                }

                remaining -= document.Pages.Count;
            }
        }

        return null;
    }

    /// <summary>Reads the text of a page, or returns what was read before for the same page element.</summary>
    /// <param name="page">The page index.</param>
    /// <returns>The text of the page, or null when the page cannot be read.</returns>
    private PageText? GetPageText(int page)
    {
        if (source is FixedDocumentSequence)
        {
            return GetSequencePageText(page);
        }

        if (Locate(page) is not var (document, local))
        {
            return null;
        }

        var root = ReadPageRoot(document, local);
        if (root is not null && _pages.TryGetValue(page, out var cached) && ReferenceEquals(cached.Page, root))
        {
            return cached;
        }

        return root is null ? null : ReadPageText(page, document, root);
    }

    /// <summary>Reads the text of a page that was not read before; the closure of the run bounds lives here, so a page that was read costs nothing.</summary>
    /// <param name="page">The page index.</param>
    /// <param name="document">The document that holds the page.</param>
    /// <param name="root">The page element.</param>
    /// <returns>The text of the page.</returns>
    private PageText ReadPageText(int page, FixedDocument document, FixedPage root)
    {
        // As WPF's text builder does, the page is laid out before its text is read: a page that no viewer showed has no glyph positions otherwise, and the
        // lines of the page could not be told apart.
        LayOutPage(document, root);
        List<FixedTextRun> runs = [];
        for (var index = 0; index < root.Children.Count; index++)
        {
            CollectRuns(root, page, root.Children[index], runs);
        }

        var flow = FixedTextFlow.Order(runs, root, FixedStructureParts.GetStoryFragments(root));
        var builder = FixedTextBuilder;
        while (builder.PageCount <= page)
        {
            builder.AddVirtualPage();
        }

        var structure = builder.LoadPage(page, flow);
        structure.SetRunBounds(index => GetBounds(flow.Runs[index], root));
        var text = new PageText(root, document, flow, structure);
        _pages[page] = text;
        return text;
    }

    /// <summary>Counts or writes the requested prefix without materializing the rest of the document.</summary>
    /// <param name="range">The places in reading order.</param>
    /// <param name="limit">The maximum length.</param>
    /// <param name="destination">The target string, or an empty span when counting.</param>
    /// <returns>The number of characters consumed.</returns>
    private int ReadAutomationText(FixedTextSpan range, int limit, Span<char> destination)
    {
        var written = 0;
        for (var page = range.Start.Page; page <= range.End.Page && written < limit; page++)
        {
            ReadAutomationPage(range, page, limit, destination, ref written);
        }

        return written;
    }

    /// <summary>Reads the selected runs on one page, preserving a break even when the range contains only that break.</summary>
    /// <param name="range">The places in reading order.</param>
    /// <param name="page">The current page.</param>
    /// <param name="limit">The maximum length.</param>
    /// <param name="destination">The target string or an empty span when counting.</param>
    /// <param name="written">Number of characters already consumed.</param>
    private void ReadAutomationPage(FixedTextSpan range, int page, int limit, Span<char> destination, ref int written)
    {
        var runs = GetRuns(page);
        var first = page == range.Start.Page ? range.Start.Run : 0;
        var endIndex = page == range.End.Page ? range.End.Run : runs.Count;
        var last = Math.Min(endIndex, runs.Count - 1);
        for (var index = first; index <= last && written < limit; index++)
        {
            var run = runs[index];
            var atStart = page == range.Start.Page && index == first;
            if (!atStart && run.Break != FixedTextBreak.None)
            {
                ReadSegment("\r\n", limit, destination, ref written);
            }

            var from = atStart ? range.Start.Offset : 0;
            var to = index == endIndex ? range.End.Offset : run.Text.Length;
            ReadSegment(run.Text.AsSpan(from, to - from), limit, destination, ref written);
        }
    }

    /// <summary>The text of a page that was read.</summary>
    /// <param name="Page">The page element.</param>
    /// <param name="Document">The document that holds the page.</param>
    /// <param name="Flow">The text runs of the page and the flow elements that divide them.</param>
    /// <param name="Structure">The flow nodes and the lines of the page.</param>
    private sealed record PageText(FixedPage Page, FixedDocument Document, FixedFlowPage Flow, FixedPageStructure Structure)
    {
        /// <summary>Gets the text runs of the page in reading order.</summary>
        public List<FixedTextRun> Runs => Flow.Runs;
    }
}
