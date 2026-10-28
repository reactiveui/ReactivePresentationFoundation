// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Preserves character positions while resetting selected formatting.</summary>
public partial class TextPointer
{
    /// <summary>The opening and closing symbol count of one inline shell.</summary>
    private const int ResetMergeElementEdgeCount = 2;

    /// <summary>The surviving shell retaining a coalesced element edge.</summary>
    private Run? _resetMergeRun;

    /// <summary>The pending boundary relative to the surviving opening element edge.</summary>
    private int _resetMergeOffset;

    /// <summary>Retains character offsets while two run shells coalesce.</summary>
    /// <param name="snapshot">The snapshot value.</param>
    /// <param name="first">The first value.</param>
    /// <param name="second">The second value.</param>
    internal void PrepareResetRunMerge(TextSymbolSnapshot snapshot, Run first, Run second)
    {
        SynchronizeTo(snapshot);
        var firstEdges = snapshot.GetElementOffsets(first);
        var secondEdges = snapshot.GetElementOffsets(second);
        if (_symbolOffset < firstEdges.ElementStart || _symbolOffset > secondEdges.ElementEnd)
        {
            return;
        }

        _resetMergeRun = first;
        _resetMergeOffset = GetResetMergeOffset(first, second, firstEdges, secondEdges);
    }

    /// <summary>Maps a nested hosted shell's characters into its enclosing run.</summary>
    /// <param name="snapshot">The nested topology before shell removal.</param>
    /// <param name="first">The enclosing surviving owner.</param>
    /// <param name="second">The nested owner being removed.</param>
    internal void PrepareHostedRunMerge(TextSymbolSnapshot snapshot, Run first, Run second)
    {
        SynchronizeTo(snapshot);
        var outer = snapshot.GetElementOffsets(first);
        var inner = snapshot.GetElementOffsets(second);
        if (_symbolOffset < outer.ElementStart || _symbolOffset > outer.ElementEnd)
        {
            return;
        }

        _resetMergeRun = first;
        _resetMergeOffset = _symbolOffset <= inner.ElementStart
            ? _symbolOffset - outer.ElementStart
            : first.PhysicalText.Length + 1 + Math.Clamp(_symbolOffset - inner.ContentStart, 0, second.PhysicalText.Length);
        if (_symbolOffset != outer.ElementEnd)
        {
            return;
        }

        _resetMergeOffset += LogicalDirection == LogicalDirection.Forward ? 1 : 0;
    }

    /// <summary>Retains physical character positions when a hosted shell is extracted or restored.</summary>
    /// <param name="snapshot">The current source topology.</param>
    /// <param name="source">The previous character owner.</param>
    /// <param name="target">The independent surviving character owner.</param>
    /// <param name="extracting">Whether the target has no element tags.</param>
    internal void PrepareHostedRunTransfer(TextSymbolSnapshot snapshot, Run source, Run target, bool extracting)
    {
        SynchronizeTo(snapshot);
        var edges = snapshot.GetElementOffsets(source);
        if (_symbolOffset < edges.ElementStart || _symbolOffset > edges.ElementEnd)
        {
            return;
        }

        _resetMergeRun = target;
        _resetMergeOffset = Math.Clamp(_symbolOffset - edges.ContentStart, 0, source.PhysicalText.Length);
        if (extracting || (_symbolOffset == edges.ElementStart && LogicalDirection == LogicalDirection.Backward))
        {
            return;
        }

        _resetMergeOffset++;
    }

    /// <summary>Splits mergeable formatting without splitting semantic or directional scopes.</summary>
    /// <returns>The equivalent boundary outside the split formatting elements.</returns>
    internal TextPointer SplitResetFormattingBoundary()
    {
        var position = this;
        if (position.Parent is Run run && run.Parent is TextElement owner
            && !Equals(run.GetValue(Inline.FlowDirectionProperty), owner.GetValue(Inline.FlowDirectionProperty)))
        {
            Span shell = new();
            shell.SetValue(Inline.FlowDirectionProperty, run.GetValue(Inline.FlowDirectionProperty));
            var collection = GetEditingInlines(owner);
            collection.WrapEditingRange(collection.IndexOf(run), 1, shell);
            run.ClearValue(Inline.FlowDirectionProperty);
        }

        while (position.Parent is Inline inline && inline is Run or Span
            && !TextSymbolSnapshot.IsNonmergeableTextElement(inline)
            && inline.Parent is TextElement parent
            && Equals(inline.GetValue(Inline.FlowDirectionProperty), parent.GetValue(Inline.FlowDirectionProperty)))
        {
            position = position.LiftRangeBoundary();
        }

        return position;
    }

    /// <summary>Maps removed tags and surviving characters to the merged shell.</summary>
    /// <param name="first">The surviving run.</param>
    /// <param name="second">The removed run.</param>
    /// <param name="firstEdges">The surviving run's original boundaries.</param>
    /// <param name="secondEdges">The removed run's original boundaries.</param>
    /// <returns>The boundary relative to the surviving opening tag.</returns>
    private int GetResetMergeOffset(Run first, Run second, TextSymbolSnapshot.ElementOffsets firstEdges, TextSymbolSnapshot.ElementOffsets secondEdges)
    {
        if (_symbolOffset <= firstEdges.ContentStart)
        {
            return LogicalDirection == LogicalDirection.Backward ? 0 : 1;
        }

        if (_symbolOffset == secondEdges.ElementEnd)
        {
            return first.PhysicalText.Length + second.PhysicalText.Length + (LogicalDirection == LogicalDirection.Backward ? 1 : ResetMergeElementEdgeCount);
        }

        return _symbolOffset <= firstEdges.ContentEnd
            ? _symbolOffset - firstEdges.ElementStart
            : first.PhysicalText.Length + 1 + Math.Clamp(_symbolOffset - secondEdges.ContentStart, 0, second.PhysicalText.Length);
    }

    /// <summary>Consumes a coalesced shell edge before general text-anchor normalization.</summary>
    /// <param name="snapshot">The current topology.</param>
    /// <param name="mapped">The retained boundary.</param>
    /// <returns>Whether a surviving merge shell supplied the boundary.</returns>
    private bool TryMapResetMergeAnchor(TextSymbolSnapshot snapshot, out int mapped)
    {
        var run = _resetMergeRun;
        _resetMergeRun = null;
        if (run is not null && snapshot.TryGetElementOffsets(run, out var edges))
        {
            mapped = edges.ElementStart + _resetMergeOffset;
            return true;
        }

        mapped = 0;
        return false;
    }
}
