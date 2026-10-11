// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Stores the symbols in one chunk for each top level block, so that the snapshot after an edit shares the chunks of the blocks that the edit did not touch.</content>
internal sealed partial class TextSymbolSnapshot
{
    /// <summary>The number of entries up to which a chunk finds an element by comparing, instead of by an index.</summary>
    private const int LinearEntryLimit = 8;

    /// <summary>Stores the number of snapshots that the current thread built from the chunks of an earlier snapshot, which the tests of the cost of an edit read.</summary>
    [ThreadStatic]
    private static long _incrementalBuildCount;

    /// <summary>The chunks of the symbols, one for each top level block of a document, or one for the whole content of any other container.</summary>
    private readonly Chunk[] _chunks;

    /// <summary>The symbol offset of the first symbol of each chunk, followed by the number of symbols.</summary>
    private readonly int[] _symbolStarts;

    /// <summary>The editor offset of the first symbol of each chunk, followed by the editor length.</summary>
    private readonly int[] _textStarts;

    /// <summary>The document that the snapshot captured, or null for any other container.</summary>
    private readonly FlowDocument? _document;

    /// <summary>The chunk that was found last, which the next lookup tries first.</summary>
    private int _hint;

    /// <summary>Gets the number of snapshots that the current thread built from the chunks of an earlier snapshot.</summary>
    internal static long IncrementalBuildCount => _incrementalBuildCount;

    /// <summary>Gets or sets the generation of the content that the snapshot shows when the document holds it as its topology, or a negative number when it is no committed topology.</summary>
    internal long Generation { get; set; } = -1;

    /// <summary>Gets the number of chunks.</summary>
    internal int ChunkCount => _chunks.Length;

    /// <summary>Gets the number of top level blocks that the chunks hold, or a negative number when the snapshot is not one of a document.</summary>
    internal int BlockCount => _blockCount;

    /// <summary>Captures the blocks of a document after an edit that replaced some of them, with the chunks of the other blocks of an earlier snapshot.</summary>
    /// <param name="document">The document.</param>
    /// <param name="previous">The snapshot of the document from before the edit.</param>
    /// <param name="start">The number of blocks in front of the replaced ones.</param>
    /// <param name="tail">The number of blocks after the replaced ones.</param>
    /// <returns>The snapshot, or null when the earlier snapshot does not hold those blocks.</returns>
    internal static TextSymbolSnapshot? TryCreateIncremental(FlowDocument document, TextSymbolSnapshot previous, int start, int tail)
    {
        var blocks = document.BlockItems;
        if (!previous.HoldsBlocks(document, blocks, start, tail))
        {
            return null;
        }

        _incrementalBuildCount++;
        return new(document, blocks, previous, start, tail);
    }

    /// <summary>Finds the elements and the order of the symbols that two snapshots share in front of their differences.</summary>
    /// <param name="first">The first snapshot.</param>
    /// <param name="second">The second snapshot.</param>
    /// <returns>The number of symbols that equal symbols at the same place in the other snapshot.</returns>
    internal static int CountCommonPrefix(TextSymbolSnapshot first, TextSymbolSnapshot second)
    {
        var shared = 0;
        var chunk = 0;
        var chunks = Math.Min(first._chunks.Length, second._chunks.Length);
        while (chunk < chunks && ReferenceEquals(first._chunks[chunk], second._chunks[chunk]))
        {
            chunk++;
            shared = first._symbolStarts[chunk];
        }

        var limit = Math.Min(first.SymbolCount, second.SymbolCount);
        while (shared < limit && first.HasSameSymbol(shared, second, shared))
        {
            shared++;
        }

        return shared;
    }

    /// <summary>Counts the symbols that two snapshots share at their ends.</summary>
    /// <param name="first">The first snapshot.</param>
    /// <param name="second">The second snapshot.</param>
    /// <param name="limit">The largest number to count, which keeps the count from reaching into the common prefix.</param>
    /// <returns>The number of symbols at the end that equal the symbols at the same distance from the end of the other snapshot.</returns>
    internal static int CountCommonSuffix(TextSymbolSnapshot first, TextSymbolSnapshot second, int limit)
    {
        var shared = 0;
        for (int left = first._chunks.Length - 1, right = second._chunks.Length - 1; left >= 0 && right >= 0 && ReferenceEquals(first._chunks[left], second._chunks[right]); left--, right--)
        {
            shared += first._chunks[left].Symbols.Length;
        }

        shared = Math.Min(shared, limit);
        while (shared < limit && first.HasSameSymbol(first.SymbolCount - shared - 1, second, second.SymbolCount - shared - 1))
        {
            shared++;
        }

        return shared;
    }

    /// <summary>Gets the editor offset of the first symbol of a top level block.</summary>
    /// <param name="block">The index of the block, or the number of blocks for the length of the text.</param>
    /// <returns>The editor offset.</returns>
    internal int GetBlockTextStart(int block) => _textStarts[block];

    /// <summary>Finds the last top level block whose text starts at or before an editor offset.</summary>
    /// <param name="textOffset">The editor offset.</param>
    /// <returns>The index of the block, which is the first block for an offset in front of the text and the last for an offset behind it.</returns>
    internal int FindBlockAt(int textOffset)
    {
        var starts = _textStarts;
        var low = 0;
        var high = _chunks.Length - 1;
        while (low < high)
        {
            var middle = (low + high + 1) >> 1;
            if (starts[middle] <= textOffset)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return low;
    }

    /// <summary>Creates the starts of the chunks.</summary>
    /// <param name="chunks">The chunks.</param>
    /// <param name="symbolStarts">Receives the symbol offsets of the chunks and the number of symbols.</param>
    /// <param name="textStarts">Receives the editor offsets of the chunks and the editor length.</param>
    private static void CreateStarts(Chunk[] chunks, out int[] symbolStarts, out int[] textStarts)
    {
        symbolStarts = new int[chunks.Length + 1];
        textStarts = new int[chunks.Length + 1];
        for (var index = 0; index < chunks.Length; index++)
        {
            symbolStarts[index + 1] = symbolStarts[index] + chunks[index].Symbols.Length;
            textStarts[index + 1] = textStarts[index] + chunks[index].TextOffsets[^1];
        }
    }

    /// <summary>Checks that the chunks of the first and the last blocks are the chunks of the blocks of a document.</summary>
    /// <param name="document">The document.</param>
    /// <param name="blocks">The blocks of the document.</param>
    /// <param name="start">The number of blocks in front of the replaced ones.</param>
    /// <param name="tail">The number of blocks after the replaced ones.</param>
    /// <returns>Whether this snapshot is one of the document with a chunk for each of the first and last blocks.</returns>
    private bool HoldsBlocks(FlowDocument document, BlockCollection blocks, int start, int tail)
    {
        var count = blocks.Count;
        var held = _chunks.Length;
        if (!ReferenceEquals(_document, document) || _blockCount != held || start < 0 || tail < 0 || start + tail > count || start + tail > held)
        {
            return false;
        }

        return HoldsRoots(blocks, 0, 0, start) && HoldsRoots(blocks, held - tail, count - tail, tail);
    }

    /// <summary>Checks that the chunks from an index are the chunks of the blocks from another index.</summary>
    /// <param name="blocks">The blocks of the document.</param>
    /// <param name="chunk">The index of the first chunk.</param>
    /// <param name="block">The index of the first block.</param>
    /// <param name="count">The number of chunks to check.</param>
    /// <returns>Whether the root of every chunk is its block.</returns>
    private bool HoldsRoots(BlockCollection blocks, int chunk, int block, int count)
    {
        for (var index = 0; index < count; index++)
        {
            if (!ReferenceEquals(_chunks[chunk + index].Root, blocks[block + index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets the symbol at an index.</summary>
    /// <param name="index">The index of the symbol.</param>
    /// <returns>The symbol.</returns>
    private Symbol SymbolAt(int index)
    {
        var chunk = FindChunk(index);
        return _chunks[chunk].Symbols[index - _symbolStarts[chunk]];
    }

    /// <summary>Gets the containing scope at a boundary.</summary>
    /// <param name="offset">The boundary.</param>
    /// <returns>The scope.</returns>
    private DependencyObject? ParentAt(int offset)
    {
        var chunk = FindChunk(offset);
        return _chunks[chunk].Parents[offset - _symbolStarts[chunk]];
    }

    /// <summary>Gets the editor offset at a boundary.</summary>
    /// <param name="offset">The boundary.</param>
    /// <returns>The editor offset.</returns>
    private int TextOffsetAt(int offset)
    {
        var chunk = FindChunk(offset);
        return _textStarts[chunk] + _chunks[chunk].TextOffsets[offset - _symbolStarts[chunk]];
    }

    /// <summary>Searches the editor offsets of the boundaries for a value, the way a sorted list is searched.</summary>
    /// <param name="value">The editor offset.</param>
    /// <returns>The index of a boundary with the value, or the complement of the index of the first boundary after it.</returns>
    private int SearchTextOffset(int value)
    {
        var low = 0;
        var high = SymbolCount;
        while (low <= high)
        {
            var middle = low + ((high - low) >> 1);
            var found = TextOffsetAt(middle);
            if (found == value)
            {
                return middle;
            }

            if (found < value)
            {
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return ~low;
    }

    /// <summary>Finds the chunk that holds a symbol or the boundary in front of it; the last chunk also holds the final boundary.</summary>
    /// <param name="offset">The index of the symbol or the boundary.</param>
    /// <returns>The index of the chunk.</returns>
    private int FindChunk(int offset)
    {
        var starts = _symbolStarts;
        var last = _chunks.Length - 1;
        var hint = _hint;
        if (hint <= last && starts[hint] <= offset && (hint == last || offset < starts[hint + 1]))
        {
            return hint;
        }

        var low = 0;
        var high = last;
        while (low < high)
        {
            var middle = (low + high + 1) >> 1;
            if (starts[middle] <= offset)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        _hint = low;
        return low;
    }

    /// <summary>Finds the chunk of a top level block.</summary>
    /// <param name="block">The block.</param>
    /// <returns>The index of the chunk, or a negative number when no chunk holds the block.</returns>
    private int FindChunkOfRoot(TextElement block)
    {
        var chunks = _chunks;
        var hint = _hint;
        if (hint < chunks.Length && ReferenceEquals(chunks[hint].Root, block))
        {
            return hint;
        }

        if (hint + 1 < chunks.Length && ReferenceEquals(chunks[hint + 1].Root, block))
        {
            _hint = hint + 1;
            return hint + 1;
        }

        for (var index = 0; index < chunks.Length; index++)
        {
            if (ReferenceEquals(chunks[index].Root, block))
            {
                _hint = index;
                return index;
            }
        }

        return -1;
    }

    /// <summary>Finds the entry of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="hintOffset">A boundary next to the element, whose chunk is tried first, or a negative number when the element is looked for from its place in the tree.</param>
    /// <param name="chunk">Receives the index of the chunk.</param>
    /// <param name="entry">Receives the index of the entry in the chunk.</param>
    /// <returns>Whether the snapshot holds the element.</returns>
    private bool TryFindEntry(TextElement element, int hintOffset, out int chunk, out int entry)
    {
        var chunks = _chunks;
        entry = -1;
        chunk = 0;
        if (chunks.Length == 1)
        {
            return chunks[0].TryFind(element, out entry);
        }

        if (hintOffset >= 0 && chunks[chunk = FindChunk(hintOffset)].TryFind(element, out entry))
        {
            return true;
        }

        if (TryFindInBlock(element, out chunk, out entry))
        {
            return true;
        }

        return !(_document is { } document && Generation == document.LayoutGeneration) && TryScanEntry(element, out chunk, out entry);
    }

    /// <summary>Finds the entry of an element in the chunk of the top level block that holds the element in the tree.</summary>
    /// <param name="element">The element.</param>
    /// <param name="chunk">Receives the index of the chunk.</param>
    /// <param name="entry">Receives the index of the entry in the chunk.</param>
    /// <returns>Whether the chunk holds the element.</returns>
    private bool TryFindInBlock(TextElement element, out int chunk, out int entry)
    {
        var top = element;
        while (top.Parent is TextElement parent && parent is not FlowDocument)
        {
            top = parent;
        }

        entry = -1;
        chunk = FindChunkOfRoot(top);
        return chunk >= 0 && _chunks[chunk].TryFind(element, out entry);
    }

    /// <summary>Finds the entry of an element in any chunk, which finds elements that moved since the snapshot was built.</summary>
    /// <param name="element">The element.</param>
    /// <param name="chunk">Receives the index of the chunk.</param>
    /// <param name="entry">Receives the index of the entry in the chunk.</param>
    /// <returns>Whether a chunk holds the element.</returns>
    private bool TryScanEntry(TextElement element, out int chunk, out int entry)
    {
        entry = -1;
        for (chunk = 0; chunk < _chunks.Length; chunk++)
        {
            if (_chunks[chunk].TryFind(element, out entry))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the boundaries of an element that is next to a boundary.</summary>
    /// <param name="element">The element.</param>
    /// <param name="hintOffset">A boundary next to the element.</param>
    /// <returns>The four boundaries.</returns>
    private ElementOffsets ElementNear(TextElement element, int hintOffset) =>
        TryGetElementOffsets(element, hintOffset, out var offsets) ? offsets : throw new KeyNotFoundException();

    /// <summary>Finds the boundaries of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="hintOffset">A boundary next to the element, or a negative number when there is none.</param>
    /// <param name="offsets">Receives the four boundaries.</param>
    /// <returns>Whether the snapshot holds the element.</returns>
    private bool TryGetElementOffsets(TextElement element, int hintOffset, out ElementOffsets offsets)
    {
        if (ReferenceEquals(element, _document))
        {
            offsets = new(0, 0, SymbolCount, SymbolCount);
            return true;
        }

        if (!TryFindEntry(element, hintOffset, out var chunk, out var entry))
        {
            offsets = default;
            return false;
        }

        var relative = _chunks[chunk].Entries[entry].Offsets;
        var start = _symbolStarts[chunk];
        offsets = new(relative.ElementStart + start, relative.ContentStart + start, relative.ContentEnd + start, relative.ElementEnd + start);
        return true;
    }

    /// <summary>Gets the captured text of a run.</summary>
    /// <param name="run">The run.</param>
    /// <param name="hintOffset">A boundary next to the run.</param>
    /// <returns>The text.</returns>
    private string TextNear(Run run, int hintOffset) =>
        TryFindEntry(run, hintOffset, out var chunk, out var entry) && _chunks[chunk].Entries[entry].Text is { } text ? text : throw new KeyNotFoundException();

    /// <summary>Checks whether the physical content of a run holds a private mnemonic scope.</summary>
    /// <param name="run">The run.</param>
    /// <param name="hintOffset">A boundary next to the run.</param>
    /// <returns>Whether the run has an access key.</returns>
    private bool IsAccessText(Run run, int hintOffset) =>
        TryFindEntry(run, hintOffset, out var chunk, out var entry) && _chunks[chunk].Entries[entry].IsAccessText;

    /// <summary>Captures an element of a chunk.</summary>
    /// <param name="Element">The element.</param>
    /// <param name="Offsets">The boundaries, counted from the first boundary of the chunk.</param>
    /// <param name="Text">The captured text when the element is a run, or null.</param>
    /// <param name="IsAccessText">Whether the physical content of the run holds a private mnemonic scope.</param>
    private readonly record struct Entry(TextElement Element, ElementOffsets Offsets, string? Text, bool IsAccessText);

    /// <summary>Captures the symbols of a top level block, or of the whole content of another container.</summary>
    private sealed class Chunk
    {
        /// <summary>Initializes a new instance of the <see cref="Chunk"/> class.</summary>
        /// <param name="root">The top level block, or null.</param>
        /// <param name="symbols">The symbols.</param>
        /// <param name="parents">The scope at each boundary, which is one more than there are symbols.</param>
        /// <param name="textOffsets">The editor offset at each boundary, counted from the first one.</param>
        /// <param name="entries">The elements with their boundaries counted from the first one.</param>
        internal Chunk(TextElement? root, Symbol[] symbols, DependencyObject?[] parents, int[] textOffsets, Entry[] entries)
        {
            Root = root;
            Symbols = symbols;
            Parents = parents;
            TextOffsets = textOffsets;
            Entries = entries;
            if (entries.Length > LinearEntryLimit)
            {
                Index = [with(entries.Length)];
                for (var index = 0; index < entries.Length; index++)
                {
                    Index[entries[index].Element] = index;
                }
            }
        }

        /// <summary>Gets the top level block, or null.</summary>
        internal TextElement? Root { get; }

        /// <summary>Gets the symbols.</summary>
        internal Symbol[] Symbols { get; }

        /// <summary>Gets the scope at each boundary.</summary>
        internal DependencyObject?[] Parents { get; }

        /// <summary>Gets the editor offset at each boundary.</summary>
        internal int[] TextOffsets { get; }

        /// <summary>Gets the elements.</summary>
        internal Entry[] Entries { get; }

        /// <summary>Gets the position of each element of a large chunk in <see cref="Entries"/>, or null for a small chunk.</summary>
        private Dictionary<TextElement, int>? Index { get; }

        /// <summary>Finds an element.</summary>
        /// <param name="element">The element.</param>
        /// <param name="entry">Receives the index of the entry.</param>
        /// <returns>Whether the chunk holds the element.</returns>
        internal bool TryFind(TextElement element, out int entry)
        {
            if (Index is not null)
            {
                return Index.TryGetValue(element, out entry);
            }

            var entries = Entries;
            for (var index = 0; index < entries.Length; index++)
            {
                if (ReferenceEquals(entries[index].Element, element))
                {
                    entry = index;
                    return true;
                }
            }

            entry = -1;
            return false;
        }
    }

    /// <summary>Collects the symbols of one chunk at a time.</summary>
    /// <param name="changingRun">The run whose previous text is needed during property publication, or null.</param>
    /// <param name="previousText">The previous text of the run.</param>
    private sealed class ChunkBuilder(Run? changingRun, string? previousText)
    {
        /// <summary>The symbols of the chunk.</summary>
        private readonly List<Symbol> _symbols = [];

        /// <summary>The scope at each boundary of the chunk.</summary>
        private readonly List<DependencyObject?> _parents = [];

        /// <summary>The editor offset at each boundary of the chunk.</summary>
        private readonly List<int> _textOffsets = [];

        /// <summary>The elements of the chunk.</summary>
        private readonly List<Entry> _entries = [];

        /// <summary>Starts a chunk.</summary>
        /// <param name="parent">The scope in front of the first symbol.</param>
        /// <param name="capacity">The number of symbols to make room for.</param>
        internal void Begin(DependencyObject? parent, int capacity)
        {
            _symbols.Clear();
            _parents.Clear();
            _textOffsets.Clear();
            _entries.Clear();
            _ = _symbols.EnsureCapacity(capacity);
            _ = _parents.EnsureCapacity(capacity + 1);
            _ = _textOffsets.EnsureCapacity(capacity + 1);
            _parents.Add(parent);
            _textOffsets.Add(0);
        }

        /// <summary>Completes the chunk.</summary>
        /// <param name="root">The top level block that the chunk holds, or null.</param>
        /// <returns>The chunk.</returns>
        internal Chunk End(TextElement? root) => new(root, _symbols.ToArray(), _parents.ToArray(), _textOffsets.ToArray(), _entries.ToArray());

        /// <summary>Appends one element and its distinct opening and closing edges.</summary>
        /// <param name="element">The element.</param>
        /// <param name="parent">The containing scope.</param>
        internal void AppendElement(TextElement element, DependencyObject? parent)
        {
            if (element is Run { IsHostedEditingShellExtracted: true } extracted)
            {
                var extractedStart = _symbols.Count;
                var (extractedText, extractedAccess) = AppendContent(extracted);
                for (var offset = extractedStart; offset <= _symbols.Count; offset++)
                {
                    _parents[offset] = parent;
                }

                _entries.Add(new(extracted, new(extractedStart, extractedStart, _symbols.Count, _symbols.Count), extractedText, extractedAccess));
                return;
            }

            var start = _symbols.Count;
            AppendSymbol(new(element, TextPointerContext.ElementStart), element, 0);
            var contentStart = _symbols.Count;
            var (text, access) = AppendContent(element);
            var contentEnd = _symbols.Count;
            var projected = element is (InlineUIContainer { Child: null } or BlockUIContainer { Child: null }) ? 1 : 0;
            if (element is Paragraph or LineBreak)
            {
                projected = NewlineLength;
            }

            AppendSymbol(new(element, TextPointerContext.ElementEnd), parent, projected);
            _entries.Add(new(element, new(start, contentStart, contentEnd, _symbols.Count), text, access));
        }

        /// <summary>Appends characters, objects or nested elements.</summary>
        /// <param name="element">The content owner.</param>
        /// <returns>The captured text and whether it holds a mnemonic scope when the element is a run, otherwise null and false.</returns>
        private (string? Text, bool Access) AppendContent(TextElement element)
        {
            if (element is Run run)
            {
                var text = ReferenceEquals(run, changingRun) ? previousText! : run.PhysicalText;
                if (run.GetAccessTextMnemonic(out var marker, out var length) is { } mnemonic)
                {
                    AppendAccessTextRun(run, text, mnemonic, marker, length);
                    return (text, true);
                }

                for (var index = 0; index < text.Length; index++)
                {
                    AppendSymbol(new(run, TextPointerContext.Text, text[index]), run, 1);
                }

                if (run.EditingSplitChild is { } splitChild)
                {
                    AppendElement(splitChild, run);
                }

                return (text, false);
            }

            if (GetEmbeddedChild(element) is { } child)
            {
                AppendSymbol(new(child, TextPointerContext.EmbeddedElement), element, 1);
                return (null, false);
            }

            foreach (var nested in element.Children)
            {
                AppendElement(nested, element);
            }

            return (null, false);
        }

        /// <summary>Captures a private mnemonic scope while retaining marker text in range projections.</summary>
        /// <param name="run">The publicly exposed outer run.</param>
        /// <param name="text">Its retained text.</param>
        /// <param name="mnemonic">The private mnemonic run.</param>
        /// <param name="marker">The marker position.</param>
        /// <param name="length">The mnemonic UTF-16 length.</param>
        private void AppendAccessTextRun(Run run, string text, Run mnemonic, int marker, int length)
        {
            for (var index = 0; index < marker; index++)
            {
                AppendSymbol(new(run, TextPointerContext.Text, text[index]), run, 1);
            }

            var start = _symbols.Count;
            AppendSymbol(new(mnemonic, TextPointerContext.ElementStart), mnemonic, 0);
            var contentStart = _symbols.Count;
            var key = text.Substring(marker + 1, length);
            for (var index = 0; index < key.Length; index++)
            {
                AppendSymbol(new(mnemonic, TextPointerContext.Text, key[index], index == 0), mnemonic, index == 0 ? MarkedCharacterLength : 1);
            }

            var contentEnd = _symbols.Count;
            AppendSymbol(new(mnemonic, TextPointerContext.ElementEnd), run, 0);
            _entries.Add(new(mnemonic, new(start, contentStart, contentEnd, _symbols.Count), key, false));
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
    }
}
