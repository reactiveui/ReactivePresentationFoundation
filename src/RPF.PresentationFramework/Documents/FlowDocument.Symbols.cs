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

    /// <summary>Identifies the run whose replacement is already journaled as a split.</summary>
    private Run? _splittingRun;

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

    /// <summary>Records a precise run edit before publishing its changed value.</summary>
    /// <param name="run">The changing run.</param>
    /// <param name="before">Its old text.</param>
    /// <param name="offset">The changed interval start.</param>
    /// <param name="removed">The removed count.</param>
    /// <param name="inserted">The inserted count.</param>
    internal void PrepareRunEdit(Run run, string before, int offset, int removed, int inserted)
    {
        if (ReferenceEquals(run, _splittingRun))
        {
            return;
        }

        var snapshot = TextSymbolSnapshot.CreateBeforeRunEdit(this, run, before);
        foreach (var reference in _textPointers)
        {
            if (reference.TryGetTarget(out var pointer))
            {
                pointer.PrepareRunEdit(snapshot, run, offset, removed, inserted);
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

    /// <summary>Truncates a run whose surviving character ranges have already been journaled.</summary>
    /// <param name="run">The original run.</param>
    /// <param name="offset">The split boundary.</param>
    internal void TruncateSplitRun(Run run, int offset)
    {
        var previous = _splittingRun;
        _splittingRun = run;
        try
        {
            run.Text = run.Text[..offset];
        }
        finally
        {
            _splittingRun = previous;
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
        var snapshot = TextSymbolSnapshot.Create(this);
        if (!HasActiveMutation && generation == LayoutGeneration)
        {
            _symbolSnapshot = snapshot;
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
}
