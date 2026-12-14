// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows.Documents;

/// <summary>Retains content spans for editor change notifications.</summary>
public partial class FlowDocument
{
    /// <summary>Retains the last observed document topology.</summary>
    private TextSymbolSnapshot? _changeSnapshot;

    /// <summary>Collects changes across a document transaction.</summary>
    private TextChangeAccumulator? _textChanges;

    /// <summary>Tracks whether the next notification already has precise run spans.</summary>
    private bool _runChangePrepared;

    /// <summary>Tracks whether the notifications of the current change block compared topologies, which run edits whose spans were recorded exactly do not.</summary>
    private bool _structuralChange;

    /// <summary>Stores the layout generation that followed the last run edit with exact spans, or a negative number when there is none.</summary>
    private long _recordedGeneration = -1;

    /// <summary>Gets whether every notification of the change block was a run edit with exact spans, so that the last captured topology is the one of the document.</summary>
    private bool HasOnlyRecordedChanges => _changeSnapshot is not null && !_structuralChange && !_runChangePrepared;

    /// <summary>Enables structural change tracking for an editor attachment.</summary>
    internal void TrackTextChanges() => _changeSnapshot = GetSymbolSnapshot();

    /// <summary>Records the opening formatting edge replaced by a native paragraph split.</summary>
    /// <param name="paragraph">The paragraph being split.</param>
    internal void RecordParagraphOpeningReplacement(Paragraph paragraph)
    {
        if (_changeSnapshot is null)
        {
            return;
        }

        (_textChanges ??= new()).Add(paragraph.ElementStart.SymbolOffset, 1, 1);
    }

    /// <summary>Records the exact physical text replacement before it is published.</summary>
    /// <param name="snapshot">The pre-change topology.</param>
    /// <param name="run">The changed run.</param>
    /// <param name="offset">The physical edit position.</param>
    /// <param name="removed">The deleted length.</param>
    /// <param name="inserted">The inserted length.</param>
    private void RecordRunChange(TextSymbolSnapshot snapshot, Run run, int offset, int removed, int inserted)
    {
        if (_changeSnapshot is null)
        {
            return;
        }

        (_textChanges ??= new()).Add(snapshot.GetElementOffsets(run).ContentStart + offset, removed, inserted);
        _runChangePrepared = true;
    }

    /// <summary>Records structural mutations not represented by a physical run replacement.</summary>
    private void CollectTextChanges()
    {
        if (_changeSnapshot is not { } previous)
        {
            return;
        }

        var current = GetSymbolSnapshot();
        if (!_runChangePrepared)
        {
            RecordStructuralChange(previous, current);
        }

        _recordedGeneration = _runChangePrepared ? LayoutGeneration : -1;
        _changeSnapshot = current;
        _runChangePrepared = false;
    }

    /// <summary>Records the span between the common prefix and the common suffix of two topologies as one change.</summary>
    /// <param name="previous">The topology before the change.</param>
    /// <param name="current">The topology after the change.</param>
    private void RecordStructuralChange(TextSymbolSnapshot previous, TextSymbolSnapshot current)
    {
        _structuralChange = true;
        var start = 0;
        while (start < previous.SymbolCount && start < current.SymbolCount && previous.HasSameSymbol(start, current, start))
        {
            start++;
        }

        var suffix = 0;
        while (suffix < previous.SymbolCount - start && suffix < current.SymbolCount - start &&
            previous.HasSameSymbol(previous.SymbolCount - suffix - 1, current, current.SymbolCount - suffix - 1))
        {
            suffix++;
        }

        (_textChanges ??= new()).Add(start, previous.SymbolCount - start - suffix, current.SymbolCount - start - suffix);
    }

    /// <summary>Publishes the end of a change block of run edits with exact spans, and keeps the topology that the last of them captured as the one of the document.</summary>
    private void NotifyRecordedChanges()
    {
        InvalidateSnapshot();
        if (!HasActiveMutation)
        {
            _symbolSnapshot = _changeSnapshot;
        }

        CompleteNotification();
    }

    /// <summary>Publishes the pending change when no change block is open.</summary>
    private void CompleteNotification()
    {
        _changePending = true;
        if (_changeDepth != 0)
        {
            return;
        }

        FreezeRemovedEmbeddedSnapshots();
        _changePending = false;
        _structuralChange = false;
        Revision++;
        Changed?.Invoke(this, TakeTextChanges());
    }

    /// <summary>Extracts immutable spans before invoking callback-capable document listeners.</summary>
    /// <returns>The document notification.</returns>
    private EventArgs TakeTextChanges()
    {
        if (_changeSnapshot is null)
        {
            return EventArgs.Empty;
        }

        var changes = _textChanges?.Snapshot() ?? [];
        _textChanges = null;
        return new DocumentTextChangeEventArgs(changes);
    }
}
