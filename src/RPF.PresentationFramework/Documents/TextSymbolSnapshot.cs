// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;

namespace System.Windows.Documents;

/// <summary>Captures structural symbols and a separate editor text projection.</summary>
internal sealed class TextSymbolSnapshot
{
    /// <summary>The shift that gives the share of the expected size that a list keeps free for content that grew.</summary>
    private const int ReserveSlackShift = 3;

    /// <summary>The number of entries that a list keeps free for content that grew, which covers a small edit of a small document.</summary>
    private const int ReserveSlack = 16;

    /// <summary>The synthesized editor newline width.</summary>
    private const int NewlineLength = 2;

    /// <summary>The editor width of a mnemonic character and its retained marker.</summary>
    private const int MarkedCharacterLength = 2;

    /// <summary>Stores the number of document topologies that the current thread captured, which the tests of the cost of an edit read.</summary>
    [ThreadStatic]
    private static long _buildCount;

    /// <summary>The immutable symbol sequence.</summary>
    private readonly List<Symbol> _symbols = [];

    /// <summary>The containing scope at each boundary.</summary>
    private readonly List<DependencyObject?> _parents = [];

    /// <summary>The editor projection at each boundary.</summary>
    private readonly List<int> _textOffsets = [];

    /// <summary>The captured element boundaries.</summary>
    private readonly Dictionary<TextElement, ElementOffsets> _elements = [];

    /// <summary>The captured run text.</summary>
    private readonly Dictionary<Run, string> _texts = [];

    /// <summary>The runs whose physical content contains a private mnemonic scope.</summary>
    private readonly HashSet<Run> _accessTextRuns = [];

    /// <summary>The run whose previous text is needed during property publication.</summary>
    private readonly Run? _changingRun;

    /// <summary>The previous text used for a pre-change topology.</summary>
    private readonly string? _previousText;

    /// <summary>Whether the detached container's root is a paragraph.</summary>
    private readonly bool _detachedParagraphRoot;

    /// <summary>Initializes a new instance of the <see cref="TextSymbolSnapshot"/> class.</summary>
    /// <param name="document">The container root.</param>
    /// <param name="changingRun">The optional changing run.</param>
    /// <param name="previousText">Its previous text.</param>
    /// <param name="expected">The size of the snapshot that was built last, which sizes the lists, or the default when there was none.</param>
    private TextSymbolSnapshot(FlowDocument document, Run? changingRun = null, string? previousText = null, Size expected = default)
    {
        _buildCount++;
        _changingRun = changingRun;
        _previousText = previousText;
        Reserve(expected);
        _parents.Add(document);
        _textOffsets.Add(0);
        foreach (var child in document.Children)
        {
            AppendElement(child, document);
        }

        _elements.Add(document, new(0, 0, SymbolCount, SymbolCount));
    }

    /// <summary>Initializes a new instance of the <see cref="TextSymbolSnapshot"/> class for detached text.</summary>
    /// <param name="root">The detached root, or null for an emptied container.</param>
    /// <param name="changingRun">The optional changing run.</param>
    /// <param name="previousText">Its previous text.</param>
    private TextSymbolSnapshot(TextElement? root, Run? changingRun, string? previousText)
    {
        _changingRun = changingRun;
        _previousText = previousText;
        _detachedParagraphRoot = root is Paragraph;
        _parents.Add(null);
        _textOffsets.Add(0);
        if (root is null)
        {
            return;
        }

        AppendElement(root, null);
    }

    /// <summary>Initializes a new instance of the <see cref="TextSymbolSnapshot"/> class for inline content.</summary>
    /// <param name="host">The text block host.</param>
    /// <param name="changingRun">The optional changing run.</param>
    /// <param name="previousText">Its previous text.</param>
    private TextSymbolSnapshot(TextBlock host, Run? changingRun, string? previousText)
    {
        _changingRun = changingRun;
        _previousText = previousText;
        DependencyObject parent = host.AccessTextOwner is { } accessText ? accessText : host;
        _parents.Add(parent);
        _textOffsets.Add(0);
        foreach (var child in host.Inlines.SnapshotItems())
        {
            AppendElement(child, parent);
        }
    }

    /// <summary>Gets the number of document topologies that the current thread captured.</summary>
    internal static long BuildCount => _buildCount;

    /// <summary>Gets the symbol count.</summary>
    internal int SymbolCount => _symbols.Count;

    /// <summary>Gets the editor projection length.</summary>
    internal int Utf16Length => _textOffsets[^1];

    /// <summary>Captures the current document topology in lists that are sized for the expected content.</summary>
    /// <param name="document">The document.</param>
    /// <param name="expected">The size of the snapshot of the document that was built last.</param>
    /// <returns>The immutable snapshot.</returns>
    internal static TextSymbolSnapshot Create(FlowDocument document, in Size expected) => new(document, null, null, expected);

    /// <summary>Captures topology immediately before a run text change.</summary>
    /// <param name="document">The document.</param>
    /// <param name="run">The changing run.</param>
    /// <param name="previousText">Its previous text.</param>
    /// <returns>The pre-change topology.</returns>
    internal static TextSymbolSnapshot CreateBeforeRunEdit(FlowDocument document, Run run, string previousText) => new(document, run, previousText);

    /// <summary>Captures a detached root, optionally using the previous physical run text.</summary>
    /// <param name="root">The detached root, or null for an empty orphan.</param>
    /// <param name="run">The optional changing run.</param>
    /// <param name="previousText">Its prior physical text.</param>
    /// <returns>The immutable snapshot.</returns>
    internal static TextSymbolSnapshot CreateDetached(TextElement? root, Run? run = null, string? previousText = null) => new(root, run, previousText);

    /// <summary>Captures an inline host, optionally using a run's prior text.</summary>
    /// <param name="host">The text block.</param>
    /// <param name="run">The optional changing run.</param>
    /// <param name="previousText">Its prior physical text.</param>
    /// <returns>The immutable snapshot.</returns>
    internal static TextSymbolSnapshot CreateTextBlock(TextBlock host, Run? run = null, string? previousText = null) => new(host, run, previousText);

    /// <summary>Identifies inline boundaries that can require an adjacent implicit run.</summary>
    /// <param name="element">The adjacent element.</param>
    /// <returns>Whether its outer boundary can contain an insertion position.</returns>
    internal static bool IsNonmergeableInline(DependencyObject? element) => element is LineBreak or InlineUIContainer ||
        (element is Span span && IsNonmergeableTextElement(span));

    /// <summary>Resolves inherited editing metadata, including a derived class's explicit override.</summary>
    /// <param name="element">The text element.</param>
    /// <returns>Whether its declared editing behavior prohibits splitting.</returns>
    internal static bool IsNonmergeableTextElement(TextElement element) => TextSchema.IsNonMergeableInline(element.GetType());

    /// <summary>Gets how many symbols, elements and runs the snapshot holds, which sizes the lists of the next snapshot of the same document.</summary>
    /// <returns>The size.</returns>
    internal Size GetSize() => new(_symbols.Count, _elements.Count, _texts.Count);

    /// <summary>Gets all boundaries of a captured element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The four boundaries.</returns>
    internal ElementOffsets GetElementOffsets(TextElement element) => _elements[element];

    /// <summary>Finds a surviving element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="offsets">The boundaries.</param>
    /// <returns>Whether it belongs to this snapshot.</returns>
    internal bool TryGetElementOffsets(TextElement element, out ElementOffsets offsets) => _elements.TryGetValue(element, out offsets);

    /// <summary>Checks that a captured run still has the expected physical text.</summary>
    /// <param name="run">The edited run.</param>
    /// <param name="text">The text immediately before editing.</param>
    /// <returns>Whether this snapshot can stand in for the pre-edit snapshot.</returns>
    internal bool HasCapturedRunText(Run run, string text) => _texts.TryGetValue(run, out var captured) && ReferenceEquals(captured, text);

    /// <summary>Gets the containing scope.</summary>
    /// <param name="offset">The boundary.</param>
    /// <returns>The immediate parent.</returns>
    internal DependencyObject? GetParent(int offset) => _parents[offset];

    /// <summary>Projects the snapshot's structural content into editor text.</summary>
    /// <returns>The editor's UTF-16 text.</returns>
    internal string GetPlainText()
    {
        var result = new System.Text.StringBuilder(Utf16Length);
        foreach (var symbol in _symbols)
        {
            if (symbol.Context == TextPointerContext.Text)
            {
                if (symbol.RetainsMnemonicMarker)
                {
                    _ = result.Append('_');
                }

                _ = result.Append(symbol.Character);
            }
            else if (IsObjectPosition(symbol))
            {
                _ = result.Append('\uFFFC');
            }
            else if (symbol.Context == TextPointerContext.ElementEnd && symbol.Target is Paragraph or LineBreak)
            {
                _ = result.Append("\r\n");
            }
        }

        return result.ToString();
    }

    /// <summary>Reads one UTF-16 unit of the editor projection without building the projection.</summary>
    /// <param name="offset">The editor offset of the unit.</param>
    /// <param name="character">The unit.</param>
    /// <returns>Whether the offset lies inside the projection.</returns>
    internal bool TryGetProjectedCharacter(int offset, out char character)
    {
        character = default;
        if (offset < 0 || offset >= Utf16Length)
        {
            return false;
        }

        var index = FindProjectedSymbol(offset);
        character = ProjectCharacter(_symbols[index], offset - _textOffsets[index]);
        return true;
    }

    /// <summary>Gets the symbol context on a side.</summary>
    /// <param name="offset">The boundary.</param>
    /// <param name="direction">The side.</param>
    /// <returns>The context.</returns>
    internal TextPointerContext GetPointerContext(int offset, LogicalDirection direction)
    {
        var index = direction == LogicalDirection.Forward ? offset : offset - 1;
        return index < 0 || index >= SymbolCount ? TextPointerContext.None : _symbols[index].Context;
    }

    /// <summary>Gets the object adjacent to a boundary.</summary>
    /// <param name="offset">The boundary.</param>
    /// <param name="direction">The side.</param>
    /// <returns>The element or embedded child.</returns>
    internal DependencyObject? GetAdjacentElement(int offset, LogicalDirection direction)
    {
        var index = direction == LogicalDirection.Forward ? offset : offset - 1;
        if (index < 0 || index >= SymbolCount)
        {
            return null;
        }

        var symbol = _symbols[index];
        return symbol.Context == TextPointerContext.Text ? null : symbol.Target;
    }

    /// <summary>Gets an adjacent or containing run.</summary>
    /// <param name="offset">The boundary.</param>
    /// <param name="direction">The side.</param>
    /// <returns>The run, or null.</returns>
    internal Run? GetTextOwner(int offset, LogicalDirection direction)
    {
        var index = direction == LogicalDirection.Forward ? offset : offset - 1;
        return index >= 0 && index < SymbolCount && _symbols[index].Context == TextPointerContext.Text
            ? (Run)_symbols[index].Target
            : _parents[offset] as Run;
    }

    /// <summary>Gets adjoining text length.</summary>
    /// <param name="offset">The boundary.</param>
    /// <param name="direction">The side.</param>
    /// <returns>The contiguous length.</returns>
    internal int GetTextRunLength(int offset, LogicalDirection direction)
    {
        if (GetPointerContext(offset, direction) != TextPointerContext.Text)
        {
            return 0;
        }

        var run = GetTextOwner(offset, direction)!;
        if (!_accessTextRuns.Contains(run))
        {
            var edges = _elements[run];
            return direction == LogicalDirection.Forward ? _texts[run].Length - (offset - edges.ContentStart) : offset - edges.ContentStart;
        }

        var increment = direction == LogicalDirection.Forward ? 1 : -1;
        var index = direction == LogicalDirection.Forward ? offset : offset - 1;
        var length = 0;
        while (index >= 0 && index < SymbolCount && _symbols[index].Context == TextPointerContext.Text)
        {
            length++;
            index += increment;
        }

        return length;
    }

    /// <summary>Reads adjoining text in natural order.</summary>
    /// <param name="offset">The boundary.</param>
    /// <param name="direction">The side.</param>
    /// <returns>The captured text.</returns>
    internal string GetTextInRun(int offset, LogicalDirection direction)
    {
        var length = GetTextRunLength(offset, direction);
        if (length == 0)
        {
            return string.Empty;
        }

        var run = GetTextOwner(offset, direction)!;
        if (!_accessTextRuns.Contains(run))
        {
            var textStart = direction == LogicalDirection.Forward ? offset - _elements[run].ContentStart : 0;
            return _texts[run].Substring(textStart, length);
        }

        var start = direction == LogicalDirection.Forward ? offset : offset - length;
        var result = new System.Text.StringBuilder(length);
        for (var index = start; index < start + length; index++)
        {
            _ = result.Append(_symbols[index].Character);
        }

        return result.ToString();
    }

    /// <summary>Finds the next context boundary.</summary>
    /// <param name="offset">The original boundary.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The next boundary, or null.</returns>
    internal int? GetNextContextOffset(int offset, LogicalDirection direction)
    {
        var context = GetPointerContext(offset, direction);
        if (context == TextPointerContext.None)
        {
            return null;
        }

        var length = context == TextPointerContext.Text ? GetTextRunLength(offset, direction) : 1;
        return direction == LogicalDirection.Forward ? offset + length : offset - length;
    }

    /// <summary>Projects a symbol boundary into editor text.</summary>
    /// <param name="offset">The symbol boundary.</param>
    /// <returns>The UTF-16 offset.</returns>
    internal int ToUtf16Offset(int offset) => _textOffsets[offset];

    /// <summary>Projects an editor offset without treating synthetic newlines as text symbols.</summary>
    /// <param name="offset">The editor offset.</param>
    /// <param name="direction">The ambiguity direction.</param>
    /// <returns>The symbol boundary.</returns>
    internal int FromUtf16Offset(int offset, LogicalDirection direction)
    {
        var first = _textOffsets.BinarySearch(offset);
        if (first < 0)
        {
            var following = ~first;
            return direction == LogicalDirection.Forward ? Math.Min(following, SymbolCount) : Math.Max(0, following - 1);
        }

        var increment = direction == LogicalDirection.Forward ? 1 : -1;
        while (first + increment >= 0 && first + increment <= SymbolCount && _textOffsets[first + increment] == offset)
        {
            first += increment;
        }

        return first;
    }

    /// <summary>Compares captured symbols without consulting mutable source text.</summary>
    /// <param name="offset">The first symbol.</param>
    /// <param name="other">The other snapshot.</param>
    /// <param name="otherOffset">The other symbol.</param>
    /// <returns>Whether symbol identity and content match.</returns>
    internal bool HasSameSymbol(int offset, TextSymbolSnapshot other, int otherOffset)
    {
        var symbol = _symbols[offset];
        return symbol == other._symbols[otherOffset] &&
            (symbol.Context != TextPointerContext.EmbeddedElement || ReferenceEquals(_parents[offset], other._parents[otherOffset]));
    }

    /// <summary>Tests caret legality in the represented flow tree.</summary>
    /// <param name="offset">The boundary.</param>
    /// <returns>Whether it is a legal insertion position.</returns>
    internal bool IsInsertionPosition(int offset)
    {
        if (_parents[offset] is null)
        {
            return true;
        }

        if (_parents[offset] is Run run)
        {
            var local = _accessTextRuns.Contains(run)
                ? _textOffsets[offset] - _textOffsets[_elements[run].ContentStart]
                : offset - _elements[run].ContentStart;
            return IsRunCaretBoundary(_texts[run], local);
        }

        // WPF allows caret stops inside a block container, in front of its object and behind it (TextPointerBase.IsAtSpecialCaretStop).
        if (_parents[offset] is BlockUIContainer)
        {
            return true;
        }

        if (_parents[offset] is LineBreak or InlineUIContainer)
        {
            return false;
        }

        var backward = GetPointerContext(offset, LogicalDirection.Backward);
        var forward = GetPointerContext(offset, LogicalDirection.Forward);
        if (SymbolCount == 0 || (backward == TextPointerContext.ElementStart && forward == TextPointerContext.ElementEnd))
        {
            return true;
        }

        return IsPotentialInlinePosition(offset, backward, forward);
    }

    /// <summary>Normalizes across formatting edges and invalid caret units.</summary>
    /// <param name="offset">The original boundary.</param>
    /// <param name="direction">The preferred side.</param>
    /// <returns>The nearest insertion boundary, or the original boundary.</returns>
    internal int GetInsertionOffset(int offset, LogicalDirection direction)
    {
        if (!IsInsertionPosition(offset))
        {
            direction = GetNonmergeableInsertionDirection(offset, direction);
        }

        var start = SkipFormatting(offset, direction);
        if (FindSkippedInsertion(offset, start, direction) is { } adjacent)
        {
            return adjacent;
        }

        var found = FindNormalizedInsertion(offset, start, direction);
        var fallback = found ?? FindInsertion(offset, direction == LogicalDirection.Forward ? LogicalDirection.Backward : LogicalDirection.Forward) ?? offset;
        return ConstrainDetachedParagraphInsertion(offset, direction, fallback);
    }

    /// <summary>Normalizes structural and formatting boundaries without changing Unicode unit positions.</summary>
    /// <param name="offset">The original boundary.</param>
    /// <param name="direction">The preferred side.</param>
    /// <returns>The equivalent format boundary, or the original boundary if no valid position exists.</returns>
    internal int GetFormatNormalizedOffset(int offset, LogicalDirection direction)
    {
        var original = offset;
        var opposite = direction == LogicalDirection.Forward ? LogicalDirection.Backward : LogicalDirection.Forward;
        offset = EnterFormatStructure(offset, direction);
        offset = EnterFormatStructure(offset, opposite);
        offset = LeaveNonmergeableFormatEdge(offset, direction);
        offset = SkipFormatting(offset, direction);
        offset = RestoreFormatPosition(offset, opposite);
        offset = FindFormatPosition(offset, direction);
        offset = FindFormatPosition(offset, opposite);

        return IsFormatNormalizedPosition(offset) ? offset : original;
    }

    /// <summary>Finds a strictly next caret position while ignoring formatting-only equivalents.</summary>
    /// <param name="offset">The original boundary.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The next caret position, or null.</returns>
    internal int? GetNextInsertionOffset(int offset, LogicalDirection direction)
    {
        var normalized = GetInsertionOffset(offset, direction);
        if (!IsInsertionPosition(offset) && (direction == LogicalDirection.Forward ? normalized > offset : normalized < offset))
        {
            return normalized;
        }

        var start = SkipFormatting(normalized, direction) + (direction == LogicalDirection.Forward ? 1 : -1);
        var found = FindInsertion(start, direction);
        return found is { } candidate && direction == LogicalDirection.Backward ? NormalizePreviousInsertion(candidate) : found;
    }

    /// <summary>Checks whether a captured run permits a caret at a local offset.</summary>
    /// <param name="text">The captured physical text.</param>
    /// <param name="offset">The run-local offset.</param>
    /// <returns>Whether the offset lies on a caret boundary.</returns>
    private static bool IsRunCaretBoundary(string text, int offset) => offset == 0 || offset == text.Length ||
        (offset > 0 && offset < text.Length && !IsCaretContinuation(text[offset - 1], text[offset]));

    /// <summary>Checks whether a UTF-16 unit continues the preceding native caret unit.</summary>
    /// <param name="previous">The preceding UTF-16 unit.</param>
    /// <param name="current">The current UTF-16 unit.</param>
    /// <returns>Whether the boundary is not a caret stop.</returns>
    private static bool IsCaretContinuation(char previous, char current) =>
        (char.IsHighSurrogate(previous) && char.IsLowSurrogate(current)) ||
        (previous == '\r' && current == '\n') ||
        (char.GetUnicodeCategory(previous) is not (UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.OtherNotAssigned) &&
         char.GetUnicodeCategory(current) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark);

    /// <summary>Gets the element that an inline or block container shows.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The embedded child, or null when the element is no container or holds no child.</returns>
    private static UIElement? GetEmbeddedChild(TextElement element) => element switch
    {
        InlineUIContainer inline => inline.Child,
        BlockUIContainer block => block.Child,
        _ => null,
    };

    /// <summary>Projects one unit of a symbol into editor text.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="within">The offset inside the projection of the symbol.</param>
    /// <returns>The unit.</returns>
    private static char ProjectCharacter(in Symbol symbol, int within)
    {
        if (symbol.Context == TextPointerContext.Text)
        {
            return symbol.RetainsMnemonicMarker && within == 0 ? '_' : symbol.Character;
        }

        if (IsObjectPosition(symbol))
        {
            return '\uFFFC';
        }

        return within == 0 ? '\r' : '\n';
    }

    /// <summary>Checks whether a symbol is the embedded object position of a container: the object itself, or the end of a container that holds none.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <returns>Whether the symbol projects to the object replacement character.</returns>
    private static bool IsObjectPosition(in Symbol symbol) => symbol.Context == TextPointerContext.EmbeddedElement ||
        (symbol.Context == TextPointerContext.ElementEnd && symbol.Target is InlineUIContainer { Child: null } or BlockUIContainer { Child: null });

    /// <summary>Finds the symbol whose projection holds an editor offset.</summary>
    /// <param name="offset">The editor offset, which lies inside the projection.</param>
    /// <returns>The index of the symbol.</returns>
    private int FindProjectedSymbol(int offset)
    {
        var index = _textOffsets.BinarySearch(offset);
        if (index < 0)
        {
            return ~index - 1;
        }

        while (index + 1 < _textOffsets.Count && _textOffsets[index + 1] == offset)
        {
            index++;
        }

        return index;
    }

    /// <summary>Tests formatting legality independently of caret unit boundaries.</summary>
    /// <param name="offset">The boundary.</param>
    /// <returns>Whether the boundary is format normalized.</returns>
    private bool IsFormatNormalizedPosition(int offset) =>
        FindNonmergeableFormatEdge(offset, LogicalDirection.Backward) is null &&
        FindNonmergeableFormatEdge(offset, LogicalDirection.Forward) is null &&
        (_parents[offset] is Run || (_parents[offset] is not Section && IsInsertionPosition(offset)));

    /// <summary>Enters adjacent structural scopes until a format position is reached.</summary>
    /// <param name="offset">The original boundary.</param>
    /// <param name="direction">The direction of entry.</param>
    /// <returns>The innermost boundary.</returns>
    private int EnterFormatStructure(int offset, LogicalDirection direction)
    {
        var enter = direction == LogicalDirection.Forward ? TextPointerContext.ElementStart : TextPointerContext.ElementEnd;
        var increment = direction == LogicalDirection.Forward ? 1 : -1;
        while (!IsFormatNormalizedPosition(offset) && GetPointerContext(offset, direction) == enter && GetAdjacentElement(offset, direction) is not Inline)
        {
            offset += increment;
        }

        return offset;
    }

    /// <summary>Moves a nonmergeable inline's inner boundary outside its scope.</summary>
    /// <param name="offset">The original boundary.</param>
    /// <param name="direction">The preferred direction.</param>
    /// <returns>The outer boundary.</returns>
    private int LeaveNonmergeableFormatEdge(int offset, LogicalDirection direction)
    {
        var start = FindNonmergeableFormatEdge(offset, LogicalDirection.Backward);
        var end = FindNonmergeableFormatEdge(offset, LogicalDirection.Forward);
        if (start is { } before)
        {
            return direction == LogicalDirection.Forward ? end ?? before : before;
        }

        return end ?? offset;
    }

    /// <summary>Looks through mergeable inner edges for a surrounding nonmergeable inline edge.</summary>
    /// <param name="offset">The original boundary.</param>
    /// <param name="direction">The outward direction.</param>
    /// <returns>The outer boundary when a nonmergeable edge is present.</returns>
    private int? FindNonmergeableFormatEdge(int offset, LogicalDirection direction)
    {
        var context = direction == LogicalDirection.Forward ? TextPointerContext.ElementEnd : TextPointerContext.ElementStart;
        var increment = direction == LogicalDirection.Forward ? 1 : -1;
        while (GetPointerContext(offset, direction) == context && _parents[offset] is Inline inline)
        {
            if (IsNonmergeableInline(inline))
            {
                return offset + increment;
            }

            offset += increment;
        }

        return null;
    }

    /// <summary>Returns across formatting tags until a valid position is found.</summary>
    /// <param name="offset">The original boundary.</param>
    /// <param name="direction">The return direction.</param>
    /// <returns>The restored boundary.</returns>
    private int RestoreFormatPosition(int offset, LogicalDirection direction)
    {
        var increment = direction == LogicalDirection.Forward ? 1 : -1;
        while (!IsFormatNormalizedPosition(offset) && GetAdjacentElement(offset, direction) is Run or Span && !IsNonmergeableInline(GetAdjacentElement(offset, direction)))
        {
            offset += increment;
        }

        return offset;
    }

    /// <summary>Searches context boundaries for a valid format position.</summary>
    /// <param name="offset">The first candidate.</param>
    /// <param name="direction">The search direction.</param>
    /// <returns>The final search boundary.</returns>
    private int FindFormatPosition(int offset, LogicalDirection direction)
    {
        while (!IsFormatNormalizedPosition(offset) && GetNextContextOffset(offset, direction) is { } next)
        {
            offset = next;
        }

        return offset;
    }

    /// <summary>Finds a caret and normalizes an object's interior across enclosing formatting.</summary>
    /// <param name="offset">The original boundary.</param>
    /// <param name="start">The first search boundary.</param>
    /// <param name="direction">The search direction.</param>
    /// <returns>The normalized boundary, or null.</returns>
    private int? FindNormalizedInsertion(int offset, int start, LogicalDirection direction)
    {
        var found = FindInsertion(start, direction);
        if (found is not { } candidate || _parents[offset] is not (LineBreak or InlineUIContainer))
        {
            return found;
        }

        var skipped = SkipFormatting(candidate, direction);
        return FindSkippedInsertion(candidate, skipped, direction) ?? FindInsertion(skipped, direction) ?? candidate;
    }

    /// <summary>Normalizes a previous caret candidate across object-adjacent formatting.</summary>
    /// <param name="candidate">The preceding insertion candidate.</param>
    /// <returns>The native previous-position boundary.</returns>
    private int NormalizePreviousInsertion(int candidate)
    {
        var preceding = SkipFormatting(candidate, LogicalDirection.Backward);
        if (GetPointerContext(preceding, LogicalDirection.Backward) == TextPointerContext.ElementEnd &&
            GetAdjacentElement(preceding, LogicalDirection.Backward) is LineBreak or InlineUIContainer)
        {
            return preceding;
        }

        return preceding != candidate && IsInsertionPosition(preceding) &&
            GetPointerContext(candidate, LogicalDirection.Forward) == TextPointerContext.ElementStart &&
            GetAdjacentElement(candidate, LogicalDirection.Forward) is LineBreak or InlineUIContainer
            ? preceding
            : candidate;
    }

    /// <summary>Resolves the side represented by a nonmergeable object's edge.</summary>
    /// <param name="offset">The original boundary.</param>
    /// <param name="direction">The requested search direction.</param>
    /// <returns>The edge's outward side, or the requested direction for an empty interior.</returns>
    private LogicalDirection GetNonmergeableInsertionDirection(int offset, LogicalDirection direction)
    {
        if (_parents[offset] is InlineUIContainer container)
        {
            var edges = _elements[container];
            if (edges.ContentStart != edges.ContentEnd)
            {
                return offset == edges.ContentStart ? LogicalDirection.Backward : LogicalDirection.Forward;
            }
        }

        if (GetPointerContext(offset, LogicalDirection.Forward) == TextPointerContext.ElementStart &&
            GetAdjacentElement(offset, LogicalDirection.Forward) is LineBreak or InlineUIContainer)
        {
            return LogicalDirection.Backward;
        }

        return GetPointerContext(offset, LogicalDirection.Backward) == TextPointerContext.ElementEnd &&
            GetAdjacentElement(offset, LogicalDirection.Backward) is LineBreak or InlineUIContainer
            ? LogicalDirection.Forward
            : direction;
    }

    /// <summary>Tests potential text positions beside non-formatting inline elements.</summary>
    /// <param name="offset">The boundary.</param>
    /// <param name="backward">The preceding context.</param>
    /// <param name="forward">The following context.</param>
    /// <returns>Whether a Run can be inserted here.</returns>
    private bool IsPotentialInlinePosition(int offset, TextPointerContext backward, TextPointerContext forward)
    {
        if (_parents[offset] is not (Paragraph or Span or TextBlock))
        {
            return false;
        }

        var previousOffset = SkipSpanFormatting(offset, LogicalDirection.Backward);
        var nextOffset = SkipSpanFormatting(offset, LogicalDirection.Forward);
        var previous = GetAdjacentElement(previousOffset, LogicalDirection.Backward);
        var next = GetAdjacentElement(nextOffset, LogicalDirection.Forward);
        var afterObject = GetPointerContext(previousOffset, LogicalDirection.Backward) == TextPointerContext.ElementEnd && IsNonmergeableInline(previous);
        var beforeObject = GetPointerContext(nextOffset, LogicalDirection.Forward) == TextPointerContext.ElementStart && IsNonmergeableInline(next);
        return afterObject ? CanInsertAfterObject(offset, forward, beforeObject) : beforeObject &&
            (backward == TextPointerContext.ElementStart || GetAdjacentElement(offset, LogicalDirection.Backward) is Span);
    }

    /// <summary>Checks an insertion point following a nonmergeable inline.</summary>
    /// <param name="offset">The boundary.</param>
    /// <param name="forward">The following context.</param>
    /// <param name="beforeObject">Whether another nonmergeable inline follows.</param>
    /// <returns>Whether the boundary can contain text.</returns>
    private bool CanInsertAfterObject(int offset, TextPointerContext forward, bool beforeObject) =>
        beforeObject || forward == TextPointerContext.ElementEnd ||
        (_parents[offset] is TextBlock && GetAdjacentElement(offset, LogicalDirection.Forward) is Span { Inlines.Count: 0 });

    /// <summary>Looks through mergeable span edges without crossing a run boundary.</summary>
    /// <param name="offset">The original boundary.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The boundary exposing adjacent inline content.</returns>
    private int SkipSpanFormatting(int offset, LogicalDirection direction)
    {
        var increment = direction == LogicalDirection.Forward ? 1 : -1;
        while (GetAdjacentElement(offset, direction) is Span span && !IsNonmergeableTextElement(span))
        {
            offset += increment;
        }

        return offset;
    }

    /// <summary>Skips mergeable inline formatting tags.</summary>
    /// <param name="offset">The original boundary.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The boundary beyond adjacent formatting tags.</returns>
    private int SkipFormatting(int offset, LogicalDirection direction)
    {
        var increment = direction == LogicalDirection.Forward ? 1 : -1;
        while (GetAdjacentElement(offset, direction) is Run or Span && !IsNonmergeableInline(GetAdjacentElement(offset, direction)))
        {
            offset += increment;
        }

        return offset;
    }

    /// <summary>Retains an interior caret inside a detached paragraph's outer tags.</summary>
    /// <param name="offset">The requested boundary.</param>
    /// <param name="direction">The requested direction.</param>
    /// <param name="candidate">The first resolved candidate.</param>
    /// <returns>The paragraph-local candidate when available.</returns>
    private int ConstrainDetachedParagraphInsertion(int offset, LogicalDirection direction, int candidate)
    {
        if (!_detachedParagraphRoot || offset == 0 || offset == SymbolCount || (candidate != 0 && candidate != SymbolCount))
        {
            return candidate;
        }

        var opposite = direction == LogicalDirection.Forward ? LogicalDirection.Backward : LogicalDirection.Forward;
        return FindInsertion(offset, opposite) ?? candidate;
    }

    /// <summary>Retains a legal caret skipped over formatting edges.</summary>
    /// <param name="offset">The original boundary.</param>
    /// <param name="start">The boundary after skipping formatting.</param>
    /// <param name="direction">The search direction.</param>
    /// <returns>A legal boundary within skipped formatting, or null.</returns>
    private int? FindSkippedInsertion(int offset, int start, LogicalDirection direction)
    {
        if (start == offset)
        {
            return null;
        }

        var opposite = direction == LogicalDirection.Forward ? LogicalDirection.Backward : LogicalDirection.Forward;
        if (!IsInsertionPosition(start))
        {
            // Empty formatting may contain the last legal caret before a
            // block edge or a nonmergeable inline.
            return FindInsertionBetween(start, offset, opposite);
        }

        return !IsInsertionPosition(offset) && GetAdjacentElement(offset, opposite) is LineBreak or InlineUIContainer
            ? FindInsertionBetween(offset, start, direction)
            : null;
    }

    /// <summary>Finds an insertion point within a traversed formatting interval.</summary>
    /// <param name="start">The first boundary to inspect.</param>
    /// <param name="end">The last boundary to inspect.</param>
    /// <param name="direction">The direction from start to end.</param>
    /// <returns>The first legal boundary, or null.</returns>
    private int? FindInsertionBetween(int start, int end, LogicalDirection direction)
    {
        var step = direction == LogicalDirection.Forward ? 1 : -1;
        for (var offset = start; direction == LogicalDirection.Forward ? offset <= end : offset >= end; offset += step)
        {
            if (IsInsertionPosition(offset))
            {
                return offset;
            }
        }

        return null;
    }

    /// <summary>Searches for a legal caret boundary.</summary>
    /// <param name="offset">The first candidate.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The boundary, or null.</returns>
    private int? FindInsertion(int offset, LogicalDirection direction)
    {
        var increment = direction == LogicalDirection.Forward ? 1 : -1;
        for (; offset >= 0 && offset <= SymbolCount; offset += increment)
        {
            if (IsInsertionPosition(offset))
            {
                return offset;
            }
        }

        return null;
    }

    /// <summary>Appends one element and its distinct opening and closing edges.</summary>
    /// <param name="element">The element.</param>
    /// <param name="parent">The containing scope.</param>
    private void AppendElement(TextElement element, DependencyObject? parent)
    {
        if (element is Run { IsHostedEditingShellExtracted: true } extracted)
        {
            var extractedStart = SymbolCount;
            AppendContent(extracted);
            for (var offset = extractedStart; offset <= SymbolCount; offset++)
            {
                _parents[offset] = parent;
            }

            _elements.Add(extracted, new(extractedStart, extractedStart, SymbolCount, SymbolCount));
            return;
        }

        var start = SymbolCount;
        AppendSymbol(new(element, TextPointerContext.ElementStart), element, 0);
        var contentStart = SymbolCount;
        AppendContent(element);
        var contentEnd = SymbolCount;
        var projected = element is (InlineUIContainer { Child: null } or BlockUIContainer { Child: null }) ? 1 : 0;
        if (element is Paragraph or LineBreak)
        {
            projected = NewlineLength;
        }

        AppendSymbol(new(element, TextPointerContext.ElementEnd), parent, projected);
        _elements.Add(element, new(start, contentStart, contentEnd, SymbolCount));
    }

    /// <summary>Appends characters, objects or nested elements.</summary>
    /// <param name="element">The content owner.</param>
    private void AppendContent(TextElement element)
    {
        if (element is Run run)
        {
            var text = ReferenceEquals(run, _changingRun) ? _previousText! : run.PhysicalText;
            _texts.Add(run, text);
            if (run.GetAccessTextMnemonic(out var marker, out var length) is { } mnemonic)
            {
                AppendAccessTextRun(run, text, mnemonic, marker, length);
                return;
            }

            foreach (var character in text)
            {
                AppendSymbol(new(run, TextPointerContext.Text, character), run, 1);
            }

            if (run.EditingSplitChild is { } splitChild)
            {
                AppendElement(splitChild, run);
            }

            return;
        }

        if (GetEmbeddedChild(element) is { } child)
        {
            AppendSymbol(new(child, TextPointerContext.EmbeddedElement), element, 1);
            return;
        }

        foreach (var nested in element.Children)
        {
            AppendElement(nested, element);
        }
    }

    /// <summary>Captures a private mnemonic scope while retaining marker text in range projections.</summary>
    /// <param name="run">The publicly exposed outer run.</param>
    /// <param name="text">Its retained text.</param>
    /// <param name="mnemonic">The private mnemonic run.</param>
    /// <param name="marker">The marker position.</param>
    /// <param name="length">The mnemonic UTF-16 length.</param>
    private void AppendAccessTextRun(Run run, string text, Run mnemonic, int marker, int length)
    {
        _ = _accessTextRuns.Add(run);
        for (var index = 0; index < marker; index++)
        {
            AppendSymbol(new(run, TextPointerContext.Text, text[index]), run, 1);
        }

        var start = SymbolCount;
        AppendSymbol(new(mnemonic, TextPointerContext.ElementStart), mnemonic, 0);
        var contentStart = SymbolCount;
        var key = text.Substring(marker + 1, length);
        _texts.Add(mnemonic, key);
        for (var index = 0; index < key.Length; index++)
        {
            AppendSymbol(new(mnemonic, TextPointerContext.Text, key[index], index == 0), mnemonic, index == 0 ? MarkedCharacterLength : 1);
        }

        var contentEnd = SymbolCount;
        AppendSymbol(new(mnemonic, TextPointerContext.ElementEnd), run, 0);
        _elements.Add(mnemonic, new(start, contentStart, contentEnd, SymbolCount));
        for (var index = marker + 1 + length; index < text.Length; index++)
        {
            AppendSymbol(new(run, TextPointerContext.Text, text[index]), run, 1);
        }
    }

    /// <summary>Appends a symbol and its following boundary.</summary>
    /// <param name="symbol">The immutable symbol.</param>
    /// <param name="parent">The following scope.</param>
    /// <param name="textLength">The projected editor length.</param>
    private void AppendSymbol(in Symbol symbol, DependencyObject? parent, int textLength)
    {
        _symbols.Add(symbol);
        _parents.Add(parent);
        _textOffsets.Add(_textOffsets[^1] + textLength);
    }

    /// <summary>Sizes the lists for the content that is expected, so that building the snapshot does not grow them by doubling.</summary>
    /// <param name="expected">The size of the snapshot that was built last, or the default when there was none.</param>
    private void Reserve(in Size expected)
    {
        if (expected.Symbols == 0)
        {
            return;
        }

        var symbols = expected.Symbols + (expected.Symbols >> ReserveSlackShift) + ReserveSlack;
        _ = _symbols.EnsureCapacity(symbols);
        _ = _parents.EnsureCapacity(symbols + 1);
        _ = _textOffsets.EnsureCapacity(symbols + 1);
        _ = _elements.EnsureCapacity(expected.Elements + (expected.Elements >> ReserveSlackShift) + ReserveSlack);
        _ = _texts.EnsureCapacity(expected.Texts + (expected.Texts >> ReserveSlackShift) + ReserveSlack);
    }

    /// <summary>Holds how large the snapshot of a document was.</summary>
    /// <param name="Symbols">The number of symbols.</param>
    /// <param name="Elements">The number of elements.</param>
    /// <param name="Texts">The number of runs.</param>
    internal readonly record struct Size(int Symbols, int Elements, int Texts);

    /// <summary>Captures all four boundaries of an element.</summary>
    /// <param name="ElementStart">The opening edge.</param>
    /// <param name="ContentStart">The content start.</param>
    /// <param name="ContentEnd">The content end.</param>
    /// <param name="ElementEnd">The closing edge.</param>
    internal readonly record struct ElementOffsets(int ElementStart, int ContentStart, int ContentEnd, int ElementEnd);

    /// <summary>Captures one immutable structural or text symbol.</summary>
    /// <param name="Target">The logical owner, or the embedded child whose owner is in the parent sequence.</param>
    /// <param name="Context">The category.</param>
    /// <param name="Character">The UTF-16 character.</param>
    /// <param name="RetainsMnemonicMarker">Whether the range projection retains the access-key marker before this character.</param>
    private readonly record struct Symbol(DependencyObject Target, TextPointerContext Context, char Character = default, bool RetainsMnemonicMarker = false);
}
