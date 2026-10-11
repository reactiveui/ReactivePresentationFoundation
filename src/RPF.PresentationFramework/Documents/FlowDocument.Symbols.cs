// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Supplies structural positions independently of editor text projection.</summary>
public partial class FlowDocument
{
    /// <summary>Controls opportunistic removal of expired live anchors.</summary>
    private const int AnchorCleanupInterval = 128;

    /// <summary>Tracks live anchors without retaining unused pointers.</summary>
    private readonly List<WeakReference<TextPointer>> _textPointers = [];

    /// <summary>Retains stable document topology.</summary>
    private TextSymbolSnapshot? _symbolSnapshot;

    /// <summary>Retains the topology that the document held last, which an edit of some blocks builds the next topology from.</summary>
    private TextSymbolSnapshot? _symbolBase;

    /// <summary>The identity shared by positions belonging to this document.</summary>
    private TextContainer? _textContainer;

    /// <summary>Gets the document's text container.</summary>
    internal TextContainer TextContainer => _textContainer ??= new(this);

    /// <summary>Gets the stable topology, if already captured, before a physical run mutation.</summary>
    internal TextSymbolSnapshot? CachedSymbolSnapshot => HasActiveMutation ? null : _symbolSnapshot;

    /// <summary>Gets a value indicating whether a position that points into this document is still alive.</summary>
    internal bool HasLivePointers
    {
        get
        {
            for (var index = 0; index < _textPointers.Count; index++)
            {
                if (_textPointers[index].TryGetTarget(out _))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Registers a live pointer without extending its lifetime.</summary>
    /// <param name="pointer">The position.</param>
    internal void RegisterPointer(TextPointer pointer)
    {
        if (_textPointers.Count % AnchorCleanupInterval == 0)
        {
            _ = _textPointers.RemoveAll(static reference => !reference.TryGetTarget(out _));
        }

        _textPointers.Add(new(pointer));
    }

    /// <summary>Resolves live positions against a committed collection topology.</summary>
    /// <param name="snapshot">The topology to publish to existing positions.</param>
    internal void SynchronizeTextPointers(TextSymbolSnapshot snapshot)
    {
        foreach (var reference in _textPointers)
        {
            if (reference.TryGetTarget(out var pointer))
            {
                pointer.SynchronizeTo(snapshot);
            }
        }
    }

    /// <summary>Records a precise run edit before publishing its changed value.</summary>
    /// <param name="run">The changing run.</param>
    /// <param name="before">Its old text.</param>
    /// <param name="offset">The changed interval start.</param>
    /// <param name="removed">The removed count.</param>
    /// <param name="inserted">The inserted count.</param>
    /// <param name="beforeMutation">The unchanged document snapshot saved before entering a mutation.</param>
    internal void PrepareRunEdit(Run run, string before, int offset, int removed, int inserted, TextSymbolSnapshot? beforeMutation = null)
    {
        if (_changeSnapshot is null && !HasLivePointers)
        {
            // Only the record of the changes and the live positions read the topology before the edit, so without them none is captured.
            return;
        }

        var snapshot = beforeMutation ?? CachedSymbolSnapshot;
        if (snapshot is null || !snapshot.HasCapturedRunText(run, before))
        {
            snapshot = TextSymbolSnapshot.CreateBeforeRunEdit(this, run, before);
        }

        RecordRunChange(snapshot, run, offset, removed, inserted);
        foreach (var reference in _textPointers)
        {
            if (reference.TryGetTarget(out var pointer))
            {
                pointer.PrepareRunEdit(snapshot, run, offset, removed, inserted);
            }
        }
    }

    /// <summary>Collapses positions in an extracted nested shell at the surviving prefix boundary.</summary>
    /// <param name="run">The surviving physical prefix owner.</param>
    /// <param name="child">The physical subtree being extracted.</param>
    internal void PrepareRunChildRemoval(Run run, Run child)
    {
        var snapshot = GetSymbolSnapshot();
        foreach (var reference in _textPointers)
        {
            if (reference.TryGetTarget(out var pointer))
            {
                pointer.PrepareRunChildRemoval(snapshot, run, child);
            }
        }
    }

    /// <summary>Journals both surviving character ranges before attaching a split run.</summary>
    /// <param name="run">The original run.</param>
    /// <param name="after">The trailing run that will be attached by the caller.</param>
    /// <param name="offset">The split boundary.</param>
    internal void PrepareRunSplit(Run run, Run after, int offset)
    {
        var snapshot = GetSymbolSnapshot();
        foreach (var reference in _textPointers)
        {
            if (reference.TryGetTarget(out var pointer))
            {
                pointer.PrepareRunSplit(snapshot, run, after, offset);
            }
        }
    }

    /// <summary>Normalizes prefix-start anchors created or collapsed by split initialization callbacks.</summary>
    /// <param name="run">The original prefix about to be lifted.</param>
    /// <param name="after">The retained trailing shell.</param>
    internal void PrepareRunSplitEdges(Run run, Run after)
    {
        var snapshot = GetSymbolSnapshot();
        foreach (var reference in _textPointers)
        {
            if (reference.TryGetTarget(out var pointer))
            {
                pointer.PrepareRunSplitEdges(snapshot, run, after);
            }
        }
    }

    /// <summary>Gets the current immutable text topology.</summary>
    /// <returns>The symbol snapshot.</returns>
    internal TextSymbolSnapshot GetSymbolSnapshot()
    {
        VerifyAccess();
        if (!HasActiveMutation && _symbolSnapshot is { } cached)
        {
            return cached;
        }

        var generation = LayoutGeneration;
        var snapshot = TryCreateIncrementalSnapshot() ?? TextSymbolSnapshot.Create(this);
        if (!HasActiveMutation && generation == LayoutGeneration)
        {
            CommitSymbolSnapshot(snapshot);
        }

        return snapshot;
    }

    /// <summary>Gets one of an element's distinct boundaries.</summary>
    /// <param name="element">The element.</param>
    /// <param name="end">Whether to select the end.</param>
    /// <param name="outside">Whether to select the external edge.</param>
    /// <returns>The symbol-backed boundary.</returns>
    internal TextPointer GetElementSymbolPointer(TextElement element, bool end, bool outside)
    {
        var edges = GetSymbolSnapshot().GetElementOffsets(element);
        var startOffset = outside ? edges.ElementStart : edges.ContentStart;
        var endOffset = outside ? edges.ElementEnd : edges.ContentEnd;
        var offset = end ? endOffset : startOffset;
        var direction = outside == end ? LogicalDirection.Backward : LogicalDirection.Forward;
        return TextPointer.CreateSymbol(this, offset, direction);
    }

    /// <summary>Keeps a topology as the one that the document holds now.</summary>
    /// <param name="snapshot">The topology.</param>
    private void CommitSymbolSnapshot(TextSymbolSnapshot snapshot)
    {
        snapshot.Generation = LayoutGeneration;
        _symbolSnapshot = snapshot;
        _symbolBase = snapshot;
    }

    /// <summary>Builds the topology from the one that the document held last, when the open edit replaced only some of the blocks since it.</summary>
    /// <returns>The topology, or null when it has to be built from all blocks.</returns>
    private TextSymbolSnapshot? TryCreateIncrementalSnapshot() =>
        _blockEditDepth > 0 && !_blockEditUnknown && _symbolBase is { } previous && previous.Generation >= _blockEditGeneration
            ? TextSymbolSnapshot.TryCreateIncremental(this, previous, _blockEditStart, _blockEditCount - _blockEditStart - _blockEditSpan)
            : null;
}
