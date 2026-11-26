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

        _changeSnapshot = current;
        _runChangePrepared = false;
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
