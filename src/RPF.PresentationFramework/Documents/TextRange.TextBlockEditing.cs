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
        var adjacent = text.Length == 0 && removed != 0 && offset + removed == run.PhysicalText.Length
            ? GetTextBlockFollowingRun(run)
            : null;

        // Native hosted replacements publish removal before insertion. The old
        // range endpoints remain independent live positions through both phases.
        if (removed != 0)
        {
            run.ReplaceTextRange(offset, removed, string.Empty, publishRunBeforeHost: true, preserveActivePublication: true);
        }

        VerifyTextBlockRunOwner(container, run);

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

    /// <summary>Normalizes a hosted caret beyond temporarily untagged replacement text.</summary>
    /// <returns>The legal collapsed caret or the ordinary normalized endpoints.</returns>
    private (TextPointer Start, TextPointer End) NormalizeTextBlockReplacementEndpoints()
    {
        if (_start.Parent is TextBlock && _start.CompareTo(_end) == 0 &&
            _start.GetPointerContext(LogicalDirection.Backward) == TextPointerContext.Text)
        {
            var caret = _start.GetInsertionPosition(LogicalDirection.Forward);
            return (caret, caret);
        }

        return NormalizeEndpoints(_start, _end);
    }
}
