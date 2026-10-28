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
        // Native hosted replacements publish removal before insertion. The old
        // range endpoints remain independent live positions through both phases.
        if (removed != 0)
        {
            run.ReplaceTextRange(offset, removed, string.Empty, publishRunBeforeHost: true, preserveActivePublication: true);
        }

        VerifyTextBlockRunOwner(container, run);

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
}
