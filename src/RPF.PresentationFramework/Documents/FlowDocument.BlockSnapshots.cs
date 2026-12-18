// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Remembers the blocks of a document for editor history, and clones only the blocks that an edit in place changed.</summary>
public partial class FlowDocument
{
    /// <summary>Stores the number of top level blocks that the current thread cloned to remember a document, which the tests of the cost of an edit read.</summary>
    [ThreadStatic]
    private static long _blockCloneCount;

    /// <summary>Stores the bytes that the current thread allocated to remember documents, which the tests of the cost of an edit read.</summary>
    [ThreadStatic]
    private static long _capturedBytes;

    /// <summary>Counts the edits in place that are open, which is one unless an edit calls another.</summary>
    private int _blockEditDepth;

    /// <summary>Stores whether the open edit cannot say which blocks it changes.</summary>
    private bool _blockEditUnknown;

    /// <summary>Stores the index of the first block that the open edit may change.</summary>
    private int _blockEditStart;

    /// <summary>Stores the number of blocks from the start that the open edit may change.</summary>
    private int _blockEditSpan;

    /// <summary>Stores the number of blocks of the document when the open edit began.</summary>
    private int _blockEditCount;

    /// <summary>Stores the generation of the content when the open edit began.</summary>
    private long _blockEditGeneration;

    /// <summary>Stores the top level blocks that the edits in place replaced since a generation of the content.</summary>
    private BlockEdit _blockEditLog;

    /// <summary>Stores whether <see cref="_blockEditLog"/> holds the edits that ended last.</summary>
    private bool _hasBlockEditLog;

    /// <summary>Stores the generation of the content that the last layout during the open edit shows, or a negative number when no layout was made since the edit began.</summary>
    private long _blockEditLayoutGeneration = -1;

    /// <summary>Stores the number of top level blocks of the content that the last layout during the open edit shows.</summary>
    private int _blockEditLayoutCount;

    /// <summary>Gets the number of top level blocks that the current thread cloned to remember a document.</summary>
    internal static long BlockCloneCount => _blockCloneCount;

    /// <summary>Gets the bytes that the current thread allocated to remember documents for editor history.</summary>
    internal static long CapturedBytes => _capturedBytes;

    /// <summary>Gets the blocks of the document without creating a view of them.</summary>
    internal BlockCollection BlockItems => _blocks ??= new(this);

    /// <summary>Adds the bytes that remembering a document allocated.</summary>
    /// <param name="bytes">The allocated bytes.</param>
    internal static void AddCapturedBytes(long bytes) => _capturedBytes += bytes;

    /// <summary>Declares the top level blocks that an edit in place changes, before it changes them.</summary>
    /// <param name="start">The start of the replaced range.</param>
    /// <param name="end">The end of the replaced range.</param>
    /// <remarks>
    /// The snapshot that follows the edit clones those blocks and shares the others with the snapshot before it.
    /// An edit that cannot name its blocks leaves the snapshot to clone the whole document. Every call is closed by <see cref="EndBlockEdit"/>.
    /// </remarks>
    internal void BeginBlockEdit(TextPointer start, TextPointer end)
    {
        _blockEditDepth++;
        if (_blockEditDepth == 1)
        {
            _blockEditLayoutGeneration = -1;
            _blockEditUnknown = HasActiveMutation || !TryNameBlocks(start, end);
        }
        else if (!_blockEditUnknown)
        {
            _blockEditUnknown = !IsInsideOpenEdit(start, end);
        }
    }

    /// <summary>Declares that an edit in place replaces the top level blocks from an index to the end, before it replaces them.</summary>
    /// <param name="start">The index of the first block that the edit replaces.</param>
    /// <remarks>An edit inside another one, or in a document that is being changed, leaves the topology to be built from all blocks. Every call is closed by <see cref="EndBlockEdit"/>.</remarks>
    internal void BeginTailEdit(int start) => BeginRangeEdit(start, BlockItems.Count - start);

    /// <summary>Declares that an edit in place replaces a run of top level blocks, before it replaces them.</summary>
    /// <param name="start">The index of the first block that the edit replaces.</param>
    /// <param name="span">The number of blocks that the edit replaces; the blocks after them stay.</param>
    /// <remarks>An edit inside another one, or in a document that is being changed, leaves the topology to be built from all blocks. Every call is closed by <see cref="EndBlockEdit"/>.</remarks>
    internal void BeginRangeEdit(int start, int span)
    {
        _blockEditDepth++;
        if (_blockEditDepth != 1)
        {
            _blockEditUnknown = true;
            return;
        }

        var count = BlockItems.Count;
        _blockEditLayoutGeneration = -1;
        _blockEditUnknown = HasActiveMutation || start < 0 || span < 0 || start > count - span;
        _blockEditStart = start;
        _blockEditSpan = span;
        _blockEditCount = count;
        _blockEditGeneration = LayoutGeneration;
    }

    /// <summary>Forgets the replaced blocks once a layout shows the content as it is now, so that the blocks that later edits replace are listed from that layout on.</summary>
    /// <param name="generation">The generation of the content that the layout shows.</param>
    internal void ForgetBlockEdits(long generation)
    {
        if (generation != LayoutGeneration)
        {
            return;
        }

        _hasBlockEditLog = false;
        if (_blockEditDepth > 0 && !_blockEditUnknown && !HasActiveMutation)
        {
            _blockEditLayoutGeneration = generation;
            _blockEditLayoutCount = BlockItems.Count;
        }
    }

    /// <summary>Closes an edit that <see cref="BeginBlockEdit"/> opened.</summary>
    internal void EndBlockEdit()
    {
        _blockEditDepth--;
        if (_blockEditDepth == 0)
        {
            RecordBlockEdit();
            _blockEditUnknown = true;
        }
    }

    /// <summary>Gets the top level blocks that the edits in place since a generation of the content replaced, when nothing else changed the content meanwhile.</summary>
    /// <param name="fromGeneration">The generation of the content that a layout shows.</param>
    /// <param name="edit">Receives the blocks that were replaced.</param>
    /// <returns>Whether the content now differs from the content of the generation only by the blocks of <paramref name="edit"/>.</returns>
    internal bool TryGetBlockEdit(long fromGeneration, out BlockEdit edit)
    {
        if (_blockEditDepth > 0)
        {
            return TryGetOpenBlockEdit(fromGeneration, out edit);
        }

        edit = _blockEditLog;
        return _hasBlockEditLog && !HasActiveMutation && edit.FromGeneration == fromGeneration && edit.ToGeneration == LayoutGeneration
            && edit.OldCount - edit.OldSpan + edit.NewSpan == Blocks.Count;
    }

    /// <summary>Clones every top level block into a snapshot of the document.</summary>
    /// <returns>The snapshot, which holds detached copies of the blocks and a document without blocks that holds the formatting.</returns>
    internal BlockSnapshot CaptureBlocks()
    {
        _cloneCount++;
        var shell = new FlowDocument { FragmentLength = FragmentLength };
        CopyLocalFormattingTo(shell);
        CopyLineBreakingTo(shell);
        var blocks = Blocks;
        var clones = new Block[blocks.Count];
        Func<InlineUIContainer, InlineUIContainer> embedded = container => CaptureEmbeddedInline(container, shell);
        for (var index = 0; index < clones.Length; index++)
        {
            clones[index] = CloneBlock(blocks[index], embedded);
        }

        _blockCloneCount += clones.Length;
        return BlockSnapshot.Create(shell, clones);
    }

    /// <summary>Captures the blocks that an edit in place changed and shares the others with the snapshot before the edit.</summary>
    /// <param name="previous">The snapshot of the document before the edit.</param>
    /// <param name="previousGeneration">The generation of the content that the snapshot shows.</param>
    /// <returns>The snapshot, or null when a capture of the whole document has to be made instead.</returns>
    /// <remarks>
    /// The whole document is captured when the edit did not name its blocks, when the content changed since the snapshot was made,
    /// and when an embedded element is involved, because the placeholders of embedded elements belong to one snapshot.
    /// </remarks>
    internal BlockSnapshot? TryCaptureBlocks(BlockSnapshot previous, long previousGeneration)
    {
        if (!CanShareBlocks(previous, previousGeneration))
        {
            return null;
        }

        var blocks = Blocks;
        var inserted = blocks.Count - (_blockEditCount - _blockEditSpan);
        if (inserted < 0)
        {
            return null;
        }

        var clones = new Block[inserted];
        var embedded = false;
        Func<InlineUIContainer, InlineUIContainer> reject = _ =>
        {
            embedded = true;
            return new();
        };
        for (var index = 0; index < clones.Length; index++)
        {
            clones[index] = CloneBlock(blocks[_blockEditStart + index], reject);
        }

        if (embedded)
        {
            return null;
        }

        _blockCloneCount += clones.Length;
        return previous.Replace(_blockEditStart, _blockEditSpan, clones);
    }

    /// <summary>Restores the blocks of a snapshot while retaining this document's identity.</summary>
    /// <param name="snapshot">The snapshot to restore.</param>
    internal void RestoreFrom(BlockSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        BeginChange();
        try
        {
            var shell = snapshot.Shell;
            var blocks = new Block[snapshot.Count];
            Func<InlineUIContainer, InlineUIContainer> embedded = container => shell.RestoreEmbeddedInline(container, this);
            for (var index = 0; index < blocks.Length; index++)
            {
                blocks[index] = CloneBlock(snapshot[index], embedded);
            }

            shell.CopyLocalFormattingTo(this);
            var live = Blocks;
            live.Clear();
            for (var index = 0; index < blocks.Length; index++)
            {
                live.Add(blocks[index]);
            }
        }
        finally
        {
            EndChange();
        }
    }

    /// <summary>Finds the index of a top level block.</summary>
    /// <param name="blocks">The blocks of the document.</param>
    /// <param name="block">The block.</param>
    /// <returns>The index, or -1 when the document does not hold the block.</returns>
    private static int IndexOfBlock(BlockCollection blocks, Block block)
    {
        for (var index = 0; index < blocks.Count; index++)
        {
            if (ReferenceEquals(blocks[index], block))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Keeps the blocks that the edit that just ended replaced, together with the ones of the edits before it that no content change separates it from.</summary>
    private void RecordBlockEdit()
    {
        if (_blockEditUnknown || HasActiveMutation || !TryCreateBlockEdit(out var edit))
        {
            _hasBlockEditLog = false;
            return;
        }

        _blockEditLog = edit;
        _hasBlockEditLog = true;
    }

    /// <summary>Gets the top level blocks that the open edit replaced so far, together with the ones of the edits before it, when nothing else changed the content meanwhile.</summary>
    /// <param name="fromGeneration">The generation of the content that a layout shows.</param>
    /// <param name="edit">Receives the blocks that were replaced.</param>
    /// <returns>Whether the content now differs from the content of the generation only by the blocks of <paramref name="edit"/>.</returns>
    private bool TryGetOpenBlockEdit(long fromGeneration, out BlockEdit edit)
    {
        edit = default;
        if (_blockEditUnknown || HasActiveMutation || !TryCreateBlockEdit(out edit))
        {
            return false;
        }

        return edit.FromGeneration == fromGeneration;
    }

    /// <summary>Creates the edit that the open edit made since the last layout during it, or since it began, and joins it to the edits before it.</summary>
    /// <param name="edit">Receives the replaced blocks.</param>
    /// <returns>Whether the open edit replaced a number of blocks that is not negative.</returns>
    private bool TryCreateBlockEdit(out BlockEdit edit)
    {
        var count = BlockItems.Count;
        var tail = _blockEditCount - _blockEditStart - _blockEditSpan;
        var hasLayout = _blockEditLayoutGeneration >= 0;
        var fromGeneration = hasLayout ? _blockEditLayoutGeneration : _blockEditGeneration;
        var oldCount = hasLayout ? _blockEditLayoutCount : _blockEditCount;
        var oldSpan = hasLayout ? oldCount - _blockEditStart - tail : _blockEditSpan;
        var newSpan = count - _blockEditStart - tail;
        edit = new(fromGeneration, LayoutGeneration, _blockEditStart, oldSpan, newSpan, oldCount);
        if (oldSpan < 0 || newSpan < 0)
        {
            return false;
        }

        if (_hasBlockEditLog && _blockEditLog.ToGeneration == edit.FromGeneration && _blockEditLog.OldCount - _blockEditLog.OldSpan + _blockEditLog.NewSpan == edit.OldCount)
        {
            var first = _blockEditLog;
            var start = Math.Min(first.Start, edit.Start);
            var firstTail = edit.OldCount - (first.Start + first.NewSpan);
            var secondTail = count - (edit.Start + edit.NewSpan);
            var joinedTail = Math.Min(firstTail, secondTail);
            edit = new(first.FromGeneration, edit.ToGeneration, start, first.OldCount - start - joinedTail, count - start - joinedTail, first.OldCount);
        }

        return true;
    }

    /// <summary>Finds the top level blocks that a replacement of a range changes and keeps them for the snapshot that follows.</summary>
    /// <param name="start">The start of the replaced range.</param>
    /// <param name="end">The end of the replaced range.</param>
    /// <returns>Whether the blocks were named, which they are when both ends of the range are inside top level blocks of this document.</returns>
    private bool TryNameBlocks(TextPointer start, TextPointer end)
    {
        if (!TryFindBlocks(start, end, out var count, out var from, out var to))
        {
            return false;
        }

        _blockEditStart = from;
        _blockEditSpan = to - from + 1;
        _blockEditCount = count;
        _blockEditGeneration = LayoutGeneration;
        return true;
    }

    /// <summary>Finds the indexes of the top level blocks that a replacement of a range changes, widened by a block each side when it spans blocks.</summary>
    /// <param name="start">The start of the replaced range.</param>
    /// <param name="end">The end of the replaced range.</param>
    /// <param name="count">Receives the number of top level blocks.</param>
    /// <param name="from">Receives the index of the first block.</param>
    /// <param name="to">Receives the index of the last block.</param>
    /// <returns>Whether both ends of the range are inside top level blocks of this document.</returns>
    private bool TryFindBlocks(TextPointer start, TextPointer end, out int count, out int from, out int to)
    {
        var first = FindTopLevelBlock(start.Parent);
        var last = ReferenceEquals(start, end) ? first : FindTopLevelBlock(end.Parent);
        var blocks = Blocks;
        count = blocks.Count;
        from = -1;
        to = -1;
        if (first is null || last is null)
        {
            return false;
        }

        from = IndexOfBlock(blocks, first);
        to = ReferenceEquals(first, last) ? from : IndexOfBlock(blocks, last);
        if (from < 0 || to < from)
        {
            return false;
        }

        if (to > from)
        {
            from = Math.Max(0, from - 1);
            to = Math.Min(count - 1, to + 1);
        }

        return true;
    }

    /// <summary>Checks whether a range lies in the blocks that the open edit named, in a document that nothing changed since the edit began.</summary>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range.</param>
    /// <returns>Whether an edit of the range is part of the open edit.</returns>
    private bool IsInsideOpenEdit(TextPointer start, TextPointer end) =>
        !HasActiveMutation && LayoutGeneration == _blockEditGeneration && TryFindBlocks(start, end, out var count, out var from, out var to)
        && count == _blockEditCount && from >= _blockEditStart && to < _blockEditStart + _blockEditSpan;

    /// <summary>Checks whether the open edit named its blocks and nothing else changed since the snapshot before it was made.</summary>
    /// <param name="previous">The snapshot of the document before the edit.</param>
    /// <param name="previousGeneration">The generation of the content that the snapshot shows.</param>
    /// <returns>Whether the blocks that the edit did not name are the ones of the snapshot.</returns>
    private bool CanShareBlocks(BlockSnapshot previous, long previousGeneration) =>
        _blockEditDepth != 0 && !_blockEditUnknown && !HasActiveMutation && previousGeneration >= 0 && previousGeneration == _blockEditGeneration
        && previous.Count == _blockEditCount && !previous.Shell.HasEmbeddedSnapshots;

    /// <summary>Finds the top level block that holds a text element.</summary>
    /// <param name="element">The element, or the parent of a position.</param>
    /// <returns>The block whose parent is this document, or null when the element is not inside a top level block of this document.</returns>
    private Block? FindTopLevelBlock(DependencyObject? element)
    {
        while (element is TextElement current)
        {
            if (ReferenceEquals(current.Parent, this))
            {
                return current as Block;
            }

            element = current.Parent;
        }

        return null;
    }

    /// <summary>The top level blocks that edits in place replaced: <see cref="OldSpan"/> blocks from <see cref="Start"/> on, which are <see cref="NewSpan"/> blocks now.</summary>
    /// <param name="FromGeneration">The generation of the content before the first edit.</param>
    /// <param name="ToGeneration">The generation of the content after the last edit.</param>
    /// <param name="Start">The index of the first replaced block.</param>
    /// <param name="OldSpan">The number of blocks that were replaced.</param>
    /// <param name="NewSpan">The number of blocks that replaced them.</param>
    /// <param name="OldCount">The number of top level blocks before the first edit.</param>
    internal readonly record struct BlockEdit(long FromGeneration, long ToGeneration, int Start, int OldSpan, int NewSpan, int OldCount);
}
