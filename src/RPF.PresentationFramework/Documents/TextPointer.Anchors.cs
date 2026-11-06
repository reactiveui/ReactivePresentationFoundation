// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Retains positions through document mutations.</summary>
public partial class TextPointer
{
    /// <summary>The run retaining a pending precise text edit.</summary>
    private Run? _editedRun;

    /// <summary>The pending run-relative boundary.</summary>
    private int _editedOffset;

    /// <summary>Retains the exact element edge when an outer split boundary escapes its text.</summary>
    private EditingAnchorEdge _editedRunEdge;

    /// <summary>Distinguishes character anchors from outer element edges.</summary>
    private enum EditingAnchorEdge
    {
        /// <summary>A character-relative content position.</summary>
        Content,

        /// <summary>The opening edge of the prefix shell.</summary>
        ElementStart,

        /// <summary>The closing edge of the trailing shell.</summary>
        ElementEnd,
    }

    /// <summary>Retains the surviving prefix boundary when a nested physical shell is extracted.</summary>
    /// <param name="snapshot">The topology before extraction.</param>
    /// <param name="run">The surviving physical prefix.</param>
    /// <param name="child">The extracted physical subtree.</param>
    internal void PrepareRunChildRemoval(TextSymbolSnapshot snapshot, Run run, Run child)
    {
        SynchronizeTo(snapshot);
        var edges = snapshot.GetElementOffsets(child);
        if (_symbolOffset < edges.ElementStart || _symbolOffset > edges.ElementEnd)
        {
            return;
        }

        _editedRun = run;
        _editedOffset = run.PhysicalText.Length;
        _editedRunEdge = EditingAnchorEdge.Content;
    }

    /// <summary>Retains the original character boundary when a run is divided.</summary>
    /// <param name="snapshot">The pre-split topology.</param>
    /// <param name="run">The original run.</param>
    /// <param name="after">The trailing run.</param>
    /// <param name="offset">The split boundary.</param>
    internal void PrepareRunSplit(TextSymbolSnapshot snapshot, Run run, Run after, int offset)
    {
        SynchronizeTo(snapshot);
        var edges = snapshot.GetElementOffsets(run);
        if (PrepareRunSplitEndEdge(edges, after))
        {
            return;
        }

        if (_symbolOffset < edges.ContentStart || _symbolOffset > edges.ContentStart + run.PhysicalText.Length)
        {
            return;
        }

        var relative = _symbolOffset - edges.ContentStart;
        var followsTrailing = relative > offset || (relative == offset && LogicalDirection == LogicalDirection.Forward);
        _editedRun = followsTrailing ? after : run;
        _editedOffset = followsTrailing ? relative - offset : relative;
        _editedRunEdge = EditingAnchorEdge.Content;
    }

    /// <summary>Retains native outer boundaries for positions collapsed at the surviving prefix start.</summary>
    /// <param name="snapshot">The topology after initialization callbacks.</param>
    /// <param name="run">The surviving prefix.</param>
    /// <param name="after">The trailing shell.</param>
    internal void PrepareRunSplitEdges(TextSymbolSnapshot snapshot, Run run, Run after)
    {
        SynchronizeTo(snapshot);
        if (_symbolOffset != snapshot.GetElementOffsets(run).ContentStart ||
            (LogicalDirection == LogicalDirection.Forward && run.PhysicalText.Length != 0))
        {
            return;
        }

        _editedRun = LogicalDirection == LogicalDirection.Backward ? run : after;
        _editedRunEdge = EditingAnchorEdge.ElementStart;
    }

    /// <summary>Retains a precise edit before the source text is published.</summary>
    /// <param name="snapshot">The pre-change topology.</param>
    /// <param name="run">The changing run.</param>
    /// <param name="offset">The changed interval start.</param>
    /// <param name="removed">The removed count.</param>
    /// <param name="inserted">The inserted count.</param>
    internal void PrepareRunEdit(TextSymbolSnapshot snapshot, Run run, int offset, int removed, int inserted)
    {
        SynchronizeTo(snapshot);
        if (_accessTextRemovalAnchor is not null)
        {
            return;
        }

        var edges = snapshot.GetElementOffsets(run);
        if (_symbolOffset < edges.ContentStart || _symbolOffset > edges.ContentStart + run.PhysicalText.Length)
        {
            return;
        }

        _editedRun = run;
        _editedOffset = MapReplacement(_symbolOffset - edges.ContentStart, offset, offset + removed, offset + inserted, LogicalDirection);
        _editedRunEdge = EditingAnchorEdge.Content;
    }

    /// <summary>Resolves against a specific captured topology.</summary>
    /// <param name="snapshot">The topology.</param>
    internal void SynchronizeTo(TextSymbolSnapshot snapshot)
    {
        if (ReferenceEquals(snapshot, _snapshot))
        {
            return;
        }

        _symbolOffset = TryMapAnchor(snapshot, out var mapped) ? mapped : MapRemovedAnchor(snapshot);
        _symbolOffset = Math.Clamp(_symbolOffset, 0, snapshot.SymbolCount);
        _snapshot = snapshot;
    }

    /// <summary>Maps a boundary through a contiguous replacement.</summary>
    /// <param name="offset">The old boundary.</param>
    /// <param name="prefix">The unchanged prefix.</param>
    /// <param name="oldEnd">The old changed interval end.</param>
    /// <param name="newEnd">The new changed interval end.</param>
    /// <param name="direction">The gravity.</param>
    /// <returns>The mapped boundary.</returns>
    private static int MapReplacement(int offset, int prefix, int oldEnd, int newEnd, LogicalDirection direction)
    {
        if (offset < prefix)
        {
            return offset;
        }

        if (offset > oldEnd)
        {
            return offset + newEnd - oldEnd;
        }

        return direction == LogicalDirection.Forward ? newEnd : prefix;
    }

    /// <summary>Resolves this position against the current topology.</summary>
    private void Synchronize()
    {
        Container.VerifyAccess();
        SynchronizeTo(Container.GetSnapshot());
    }

    /// <summary>Retains a neighboring text or element identity.</summary>
    /// <param name="snapshot">The new topology.</param>
    /// <param name="mapped">The mapped boundary.</param>
    /// <returns>Whether the anchor survives.</returns>
    private bool TryMapAnchor(TextSymbolSnapshot snapshot, out int mapped)
    {
        if (TryMapPreparedAnchor(snapshot, out mapped))
        {
            _editedRun = null;
            return true;
        }

        var editedRun = _editedRun;
        _editedRun = null;
        if (editedRun is not null && snapshot.TryGetElementOffsets(editedRun, out var edited))
        {
            mapped = MapEditingAnchorEdge(editedRun, edited);
            return true;
        }

        var context = _snapshot.GetPointerContext(_symbolOffset, LogicalDirection);
        if (context == TextPointerContext.None)
        {
            mapped = LogicalDirection == LogicalDirection.Backward ? 0 : snapshot.SymbolCount;
            return true;
        }

        if (_snapshot.GetTextOwner(_symbolOffset, LogicalDirection) is { } run && snapshot.TryGetElementOffsets(run, out var current))
        {
            var original = _snapshot.GetElementOffsets(run);
            mapped = current.ContentStart + Math.Clamp(_symbolOffset - original.ContentStart, 0, current.ContentEnd - current.ContentStart);
            return true;
        }

        if (_snapshot.GetAdjacentElement(_symbolOffset, LogicalDirection) is TextElement element && snapshot.TryGetElementOffsets(element, out var edges))
        {
            mapped = MapElementEdge(context, edges.ElementStart, edges.ContentStart, edges.ContentEnd, edges.ElementEnd);
            return true;
        }

        mapped = 0;
        return false;
    }

    /// <summary>Maps a prepared structural anchor before ordinary neighboring identities.</summary>
    /// <param name="snapshot">The new topology.</param>
    /// <param name="mapped">The surviving boundary.</param>
    /// <returns>Whether a prepared structural anchor survives.</returns>
    private bool TryMapPreparedAnchor(TextSymbolSnapshot snapshot, out int mapped) =>
        TryMapAccessTextRemovalAnchor(snapshot, out mapped) || TryMapResetMergeAnchor(snapshot, out mapped);

    /// <summary>Maps an adjacent tag to a surviving element boundary.</summary>
    /// <param name="context">The tag category.</param>
    /// <param name="elementStart">The opening edge.</param>
    /// <param name="contentStart">The content start.</param>
    /// <param name="contentEnd">The content end.</param>
    /// <param name="elementEnd">The closing edge.</param>
    /// <returns>The mapped boundary.</returns>
    private int MapElementEdge(TextPointerContext context, int elementStart, int contentStart, int contentEnd, int elementEnd)
    {
        if (context == TextPointerContext.ElementStart)
        {
            return LogicalDirection == LogicalDirection.Forward ? elementStart : contentStart;
        }

        return LogicalDirection == LogicalDirection.Forward ? contentEnd : elementEnd;
    }

    /// <summary>Collapses removed anchors at the replacement interval.</summary>
    /// <param name="snapshot">The new topology.</param>
    /// <returns>The mapped boundary.</returns>
    private int MapRemovedAnchor(TextSymbolSnapshot snapshot)
    {
        var prefix = 0;
        while (prefix < _snapshot.SymbolCount && prefix < snapshot.SymbolCount && _snapshot.HasSameSymbol(prefix, snapshot, prefix))
        {
            prefix++;
        }

        var suffix = 0;
        while (suffix < _snapshot.SymbolCount - prefix && suffix < snapshot.SymbolCount - prefix
            && _snapshot.HasSameSymbol(_snapshot.SymbolCount - suffix - 1, snapshot, snapshot.SymbolCount - suffix - 1))
        {
            suffix++;
        }

        return MapReplacement(_symbolOffset, prefix, _snapshot.SymbolCount - suffix, snapshot.SymbolCount - suffix, LogicalDirection);
    }

    /// <summary>Retains the trailing outer edge independently of nested physical children.</summary>
    /// <param name="edges">The source's complete symbol extent.</param>
    /// <param name="after">The new trailing shell.</param>
    /// <returns>Whether this position follows an outer element edge.</returns>
    private bool PrepareRunSplitEndEdge(TextSymbolSnapshot.ElementOffsets edges, Run after)
    {
        if (_symbolOffset != edges.ContentEnd || LogicalDirection != LogicalDirection.Forward)
        {
            return false;
        }

        _editedRun = after;
        _editedRunEdge = EditingAnchorEdge.ElementEnd;
        return true;
    }

    /// <summary>Resolves the accepted character or outer-edge anchor against the current shell.</summary>
    /// <param name="run">The surviving shell whose outer edge can still be pending.</param>
    /// <param name="edited">The surviving shell's current edges.</param>
    /// <returns>The current anchored symbol position.</returns>
    private int MapEditingAnchorEdge(Run run, TextSymbolSnapshot.ElementOffsets edited)
    {
        if (_editedRunEdge != EditingAnchorEdge.Content && run.Parent is Run)
        {
            _editedRun = run;
        }

        return _editedRunEdge switch
        {
            EditingAnchorEdge.ElementStart => edited.ElementStart,
            EditingAnchorEdge.ElementEnd => edited.ElementEnd,
            _ => edited.ContentStart + Math.Min(_editedOffset, edited.ContentEnd - edited.ContentStart),
        };
    }
}
