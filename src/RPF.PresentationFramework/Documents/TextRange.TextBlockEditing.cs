// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows.Documents;

/// <summary>Retains physical run ownership for text replacements in an inline host.</summary>
public partial class TextRange
{
    /// <summary>Counts active hosted replacements sharing this range's final change notification.</summary>
    private int _textBlockEditDepth;

    /// <summary>Rejects continuation into a physical run moved by a content callback.</summary>
    /// <param name="container">The original inline host container.</param>
    /// <param name="run">The physical text owner retained by the replacement.</param>
    private static void VerifyTextBlockRunOwner(TextContainer container, Run run)
    {
        if (ReferenceEquals(run.GetTextContainer(), container))
        {
            return;
        }

        throw new ArgumentException("TextPointer is not in the TextTree associated with this object.");
    }

    /// <summary>Finds the immediate physical run following a run directly owned by a text block.</summary>
    /// <param name="run">The selected original owner.</param>
    /// <returns>The adjacent plain run, or null for a structural or custom-element boundary.</returns>
    private static Run? GetTextBlockFollowingRun(Run run)
    {
        if (run.GetType() != typeof(Run) || run.EditingSplitChild is not null || run.Parent is not TextBlock block)
        {
            return null;
        }

        var inlines = block.Inlines;
        var index = inlines.IndexOf(run) + 1;
        return index > 0 && index < inlines.Count && inlines[index] is Run next &&
            next.GetType() == typeof(Run) && next.EditingSplitChild is null ? next : null;
    }

    /// <summary>Finds the retained run in the bounded plain hosted span deletion case.</summary>
    /// <param name="run">The first run whose complete text is selected.</param>
    /// <returns>The second plain run, or null for an uncharacterized topology.</returns>
    private static Run? GetTextBlockSpanFollowingRun(Run run)
    {
        if (!IsPlainTextBlockRun(run) || GetPlainTextBlockRunSpan(run) is not { } span)
        {
            return null;
        }

        var inlines = span.Inlines;
        return inlines.Count == 2 && ReferenceEquals(inlines[0], run) && inlines[1] is Run next &&
            IsPlainTextBlockRun(next) && ReferenceEquals(next.Parent, span) && ReferenceEquals(next.PhysicalParent, span)
            ? next
            : null;
    }

    /// <summary>Checks a physical run without transient editing shells or local formatting.</summary>
    /// <param name="run">The run to inspect.</param>
    /// <returns>Whether the run belongs to the plain hosted cohort.</returns>
    private static bool IsPlainTextBlockRun(Run run)
        => run.GetType() == typeof(Run) && run.EditingSplitChild is null && !run.IsHostedEditingShellExtracted &&
            HasPlainTextBlockInlineValues(run);

    /// <summary>Checks one physical root in the whole pair replacement cohort.</summary>
    /// <param name="run">The candidate run.</param>
    /// <param name="block">The expected physical host.</param>
    /// <returns>Whether the run is a plain nonempty direct root.</returns>
    private static bool IsPlainNonemptyTextBlockRootRun(Run run, TextBlock block)
        => IsPlainTextBlockRun(run) && run.PhysicalText.Length != 0 && ReferenceEquals(run.PhysicalParent, block);

    /// <summary>Checks an existing live anchor's genuinely empty plain physical root.</summary>
    /// <param name="run">The run owning the live anchor.</param>
    /// <returns>Whether the empty run has direct physical ownership without an editing child.</returns>
    private static bool IsEmptyPlainTextBlockRootRun(Run run)
        => IsPlainTextBlockRun(run) && run.PhysicalText.Length == 0 && run.Parent is TextBlock block &&
            ReferenceEquals(run.PhysicalParent, block);

    /// <summary>Finds the two physical roots eligible for whole pair replacement.</summary>
    /// <param name="block">The physical inline host.</param>
    /// <returns>The plain nonempty root pair, or null for another topology.</returns>
    private static (Run First, Run Last)? GetPlainTextBlockRootPair(TextBlock block)
    {
        var inlines = block.Inlines;
        return inlines.Count == 2 && inlines[0] is Run first && inlines[1] is Run last &&
            IsPlainNonemptyTextBlockRootRun(first, block) && IsPlainNonemptyTextBlockRootRun(last, block)
            ? (first, last)
            : null;
    }

    /// <summary>Finds a plain span that is the inline host's only physical root.</summary>
    /// <param name="run">The first physical child.</param>
    /// <returns>The plain root span, or null for a different owner.</returns>
    private static Span? GetPlainTextBlockRunSpan(Run run)
    {
        if (run.Parent is not Span span || span.GetType() != typeof(Span) ||
            !ReferenceEquals(run.PhysicalParent, span) || span.Parent is not TextBlock block ||
            !ReferenceEquals(span.PhysicalParent, block) || !HasPlainTextBlockInlineValues(span))
        {
            return null;
        }

        var inlines = block.Inlines;
        return inlines.Count == 1 && ReferenceEquals(inlines[0], span)
            ? span
            : null;
    }

    /// <summary>Captures a root sibling only for empty replacement through the run's end.</summary>
    /// <param name="run">The selected run.</param>
    /// <param name="offset">The first selected character.</param>
    /// <param name="removed">The selected character count.</param>
    /// <param name="text">The replacement text.</param>
    /// <returns>The next root run, when its boundary may be removed.</returns>
    private static Run? GetTextBlockDeletionFollowingRun(Run run, int offset, int removed, string text)
        => text.Length == 0 && removed != 0 && offset + removed == run.PhysicalText.Length
            ? GetTextBlockFollowingRun(run)
            : null;

    /// <summary>Captures a span sibling only for empty replacement of the whole selected run.</summary>
    /// <param name="run">The selected run.</param>
    /// <param name="offset">The first selected character.</param>
    /// <param name="removed">The selected character count.</param>
    /// <param name="text">The replacement text.</param>
    /// <returns>The next span child, when its preceding shell may be removed.</returns>
    private static Run? GetTextBlockSpanDeletionFollowingRun(Run run, int offset, int removed, string text)
        => text.Length == 0 && removed != 0 && offset == 0 && removed == run.PhysicalText.Length
            ? GetTextBlockSpanFollowingRun(run)
            : null;

    /// <summary>Restricts the characterized hosted span cohort to unformatted local content.</summary>
    /// <param name="inline">The inline to inspect.</param>
    /// <returns>Whether only the run's text has a local value.</returns>
    private static bool HasPlainTextBlockInlineValues(Inline inline)
    {
        var values = inline.GetLocalValueEnumerator();
        while (values.MoveNext())
        {
            if (values.Current.Property != Run.TextProperty)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Replaces a selection contained in one hosted physical run.</summary>
    /// <param name="text">The unmodified replacement text.</param>
    /// <returns>Whether the hosted selection was handled.</returns>
    private bool TryReplaceTextBlockRange(string text)
    {
        var container = _start.Container;
        if (container.TextBlock is null)
        {
            return false;
        }

        if (Start.Parent is not Run run || !ReferenceEquals(run, End.Parent))
        {
            if (TryReplaceTextBlockRunPair(container, text))
            {
                return true;
            }

            return TryInsertEmptyTextBlockRange(container, text);
        }

        var offset = Start.SymbolOffset - run.ContentStart.SymbolOffset;
        var removed = End.SymbolOffset - Start.SymbolOffset;
        if (offset < 0 || removed < 0 || offset + removed > run.PhysicalText.Length)
        {
            return false;
        }

        ReplaceTextBlockRun(container, run, offset, removed, text);
        return true;
    }

    /// <summary>Replaces the complete content of two plain physical root runs.</summary>
    /// <param name="container">The original inline host container.</param>
    /// <param name="text">The unmodified replacement text.</param>
    /// <returns>Whether the characterized pair was handled.</returns>
    private bool TryReplaceTextBlockRunPair(TextContainer container, string text)
    {
        var block = container.TextBlock!;
        if (GetPlainTextBlockRootPair(block) is not { } pair || !SelectsWholeTextBlockRunPair(pair.First, pair.Last))
        {
            return false;
        }

        var (first, last) = pair;
        var publishChanged = false;
        _textBlockEditDepth++;
        try
        {
            first.ReplaceTextRange(0, first.PhysicalText.Length, string.Empty, publishRunBeforeHost: true, preserveActivePublication: true);
            VerifyTextBlockRunOwner(container, first);
            VerifyTextBlockRunOwner(container, last);
            _ = block.Inlines.Remove(first);
            VerifyTextBlockRunOwner(container, last);
            last.ReplaceTextRange(0, last.PhysicalText.Length, string.Empty, publishRunBeforeHost: true, preserveActivePublication: true);
            VerifyTextBlockRunOwner(container, last);

            _start = TextPointer.CreateSymbol(container, last.ContentStart.SymbolOffset, LogicalDirection.Backward);
            _end = _start;
            _normalizedGeneration = container.Generation;
            publishChanged = true;
            if (text.Length != 0)
            {
                last.ReplaceTextRange(0, 0, text, preserveActivePublication: true);
            }

            VerifyTextBlockRunOwner(container, last);
            _start = TextPointer.CreateSymbol(container, last.ContentStart.SymbolOffset, LogicalDirection.Backward);
            _end = text.Length == 0 ? _start : TextPointer.CreateSymbol(container, _start.SymbolOffset + text.Length);
            _normalizedGeneration = container.Generation;
        }
        finally
        {
            _textBlockEditDepth--;
            if (publishChanged && _textBlockEditDepth == 0)
            {
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }

        return true;
    }

    /// <summary>Checks that the range includes both complete run contents.</summary>
    /// <param name="first">The first physical root.</param>
    /// <param name="last">The retained physical root.</param>
    /// <returns>Whether the selection matches the characterized pair boundaries.</returns>
    private bool SelectsWholeTextBlockRunPair(Run first, Run last)
        => ReferenceEquals(Start.Parent, first) && ReferenceEquals(End.Parent, last) &&
            Start.SymbolOffset == first.ContentStart.SymbolOffset && End.SymbolOffset == last.ContentEnd.SymbolOffset;

    /// <summary>Creates a physical text owner inside a collapsed empty hosted scope.</summary>
    /// <param name="container">The original inline host container.</param>
    /// <param name="text">The unmodified replacement text.</param>
    /// <returns>Whether the empty hosted scope was handled.</returns>
    private bool TryInsertEmptyTextBlockRange(TextContainer container, string text)
    {
        var start = Start;
        if (start.CompareTo(End) != 0)
        {
            return false;
        }

        var inlines = start.Parent switch
        {
            Span { Inlines.Count: 0 } span => span.Inlines,
            TextBlock { Inlines.Count: 0 } block => block.Inlines,
            _ => null,
        };
        if (inlines is null)
        {
            return false;
        }

        if (text.Length == 0)
        {
            return true;
        }

        ReplaceTextBlockRun(container, new(), 0, 0, text, inlines);
        return true;
    }

    /// <summary>Publishes separate deletion and insertion phases for one hosted run.</summary>
    /// <param name="container">The original inline host container.</param>
    /// <param name="run">The retained physical text owner.</param>
    /// <param name="offset">The first selected character.</param>
    /// <param name="removed">The selected character count.</param>
    /// <param name="text">The unmodified replacement text.</param>
    /// <param name="createInlines">The empty scope to attach a newly created run to, when needed.</param>
    private void ReplaceTextBlockRun(TextContainer container, Run run, int offset, int removed, string text, InlineCollection? createInlines = null)
    {
        if (removed == 0 && text.Length == 0)
        {
            return;
        }

        _textBlockEditDepth++;
        try
        {
            if (createInlines is not null)
            {
                // Shell attachment and text insertion publish separate host
                // changes while sharing this range's final notification.
                createInlines.Add(run);
                VerifyTextBlockRunOwner(container, run);
            }

            ReplaceTextBlockRunCore(container, run, offset, removed, text);
        }
        finally
        {
            _textBlockEditDepth--;
        }

        if (_textBlockEditDepth != 0)
        {
            return;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Commits hosted text and endpoints within an active range change transaction.</summary>
    /// <param name="container">The original inline host container.</param>
    /// <param name="run">The retained physical text owner.</param>
    /// <param name="offset">The first selected character.</param>
    /// <param name="removed">The selected character count.</param>
    /// <param name="text">The unmodified replacement text.</param>
    private void ReplaceTextBlockRunCore(TextContainer container, Run run, int offset, int removed, string text)
    {
        var deletionStart = _start;
        var adjacent = GetTextBlockDeletionFollowingRun(run, offset, removed, text);
        var spanAdjacent = GetTextBlockSpanDeletionFollowingRun(run, offset, removed, text);

        // Native hosted replacements publish removal before insertion. The old
        // range endpoints remain independent live positions through both phases.
        if (removed != 0)
        {
            run.ReplaceTextRange(offset, removed, string.Empty, publishRunBeforeHost: true, preserveActivePublication: true);
        }

        VerifyTextBlockRunOwner(container, run);

        if (TryFinishTextBlockSpanDeletion(container, run, spanAdjacent))
        {
            return;
        }

        if (adjacent is not null && TryFinishTextBlockAdjacentDeletion(container, run, adjacent, offset, deletionStart))
        {
            return;
        }

        // Keep the owned range collapsed throughout insertion notifications.
        // Previously returned forward endpoints still follow the inserted text.
        _start = TextPointer.CreateSymbol(container, run.ContentStart.SymbolOffset + offset, LogicalDirection.Backward);
        _end = _start;
        _normalizedGeneration = container.Generation;
        if (text.Length != 0)
        {
            run.ReplaceTextRange(offset, 0, text, preserveActivePublication: true);
        }

        VerifyTextBlockRunOwner(container, run);
        _start = TextPointer.CreateSymbol(container, run.ContentStart.SymbolOffset + offset, LogicalDirection.Backward);
        _end = text.Length == 0
            ? _start
            : TextPointer.CreateSymbol(container, _start.SymbolOffset + text.Length);
        _normalizedGeneration = container.Generation;
    }

    /// <summary>Removes a verified empty first run while retaining its plain span and sibling.</summary>
    /// <param name="container">The original inline container.</param>
    /// <param name="run">The selected original run.</param>
    /// <param name="adjacent">The following span child captured before deletion callbacks.</param>
    /// <returns>Whether the physical boundary remained eligible.</returns>
    private bool TryFinishTextBlockSpanDeletion(TextContainer container, Run run, Run? adjacent)
    {
        if (adjacent is null || run.PhysicalText.Length != 0 ||
            !ReferenceEquals(GetTextBlockSpanFollowingRun(run), adjacent))
        {
            return false;
        }

        // Removing the empty shell synchronizes saved anchors before its
        // host callback. Live range normalization then enters the retained
        // run even when that callback throws and the edit stops here.
        _ = ((Span)run.Parent!).Inlines.Remove(run);
        VerifyTextBlockRunOwner(container, adjacent);
        _start = TextPointer.CreateSymbol(container, adjacent.ContentStart.SymbolOffset, LogicalDirection.Backward);
        _end = _start;
        _normalizedGeneration = container.Generation;
        return true;
    }

    /// <summary>Finishes deletion at a verified adjacent hosted run boundary.</summary>
    /// <param name="container">The original inline container.</param>
    /// <param name="run">The selected original run.</param>
    /// <param name="adjacent">The following run captured before deletion callbacks.</param>
    /// <param name="offset">The surviving prefix length.</param>
    /// <param name="deletionStart">The original live selection start.</param>
    /// <returns>Whether the physical boundary remained eligible.</returns>
    private bool TryFinishTextBlockAdjacentDeletion(TextContainer container, Run run, Run adjacent, int offset, TextPointer deletionStart)
    {
        if (run.PhysicalText.Length != offset || !ReferenceEquals(GetTextBlockFollowingRun(run), adjacent))
        {
            return false;
        }

        var inlines = ((TextBlock)run.Parent!).Inlines;
        if (offset == 0)
        {
            _ = inlines.Remove(run);
            VerifyTextBlockRunOwner(container, adjacent);
            _start = TextPointer.CreateSymbol(container, adjacent.ContentStart.SymbolOffset, LogicalDirection.Backward);
            _end = _start;
            _normalizedGeneration = container.Generation;
            return true;
        }

        _start = deletionStart;
        _end = _start;
        _normalizedGeneration = container.Generation;
        if (!HaveEqualResetFormatting(run, adjacent))
        {
            return true;
        }

        inlines.MergeTextBlockRuns(inlines.IndexOf(run));
        VerifyTextBlockRunOwner(container, run);
        _end = _start;
        _normalizedGeneration = container.Generation;
        return true;
    }

    /// <summary>Retains existing empty-shell anchors and normalizes active replacement carets.</summary>
    /// <returns>The preserved live selection, legal collapsed caret, or ordinary normalized endpoints.</returns>
    private (TextPointer Start, TextPointer End) NormalizeTextBlockReplacementEndpoints()
    {
        if (_start.Parent is Run run && IsEmptyPlainTextBlockRootRun(run) && _start.CompareTo(_end) < 0)
        {
            return (_start, _end);
        }

        if (_textBlockEditDepth != 0 && _start.Parent is TextBlock && _start.CompareTo(_end) == 0 &&
            _start.GetPointerContext(LogicalDirection.Backward) == TextPointerContext.Text)
        {
            var caret = _start.GetInsertionPosition(LogicalDirection.Forward);
            return (caret, caret);
        }

        return NormalizeEndpoints(_start, _end);
    }
}
