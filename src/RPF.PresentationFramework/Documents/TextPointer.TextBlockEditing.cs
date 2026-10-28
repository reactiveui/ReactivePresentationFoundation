// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows.Documents;

/// <summary>Edits text in an inline host without creating a document.</summary>
public partial class TextPointer
{
    /// <summary>Creates a run in the nearest hosted inline scope.</summary>
    /// <param name="host">The owning text block.</param>
    /// <param name="position">The normalized insertion position.</param>
    /// <param name="text">The inserted text.</param>
    private static void InsertNewBlockRun(TextBlock host, TextPointer position, string text)
    {
        var inlines = position.Parent is Span span ? span.Inlines : host.Inlines;
        var index = 0;
        while (index < inlines.Count && inlines[index].ElementEnd.SymbolOffset <= position.SymbolOffset)
        {
            index++;
        }

        if (ReferenceEquals(position.Parent, host) && inlines.Count == 1 && inlines[0] is LineBreak)
        {
            index = 0;
        }

        Run created = new();
        inlines.Insert(index, created);
        created.ReplaceTextRange(0, 0, text);
    }

    /// <summary>Inserts text in an existing hosted run or creates an inline text scope.</summary>
    /// <param name="host">The text block that owns this position.</param>
    /// <param name="text">The inserted text.</param>
    private void InsertTextInBlock(TextBlock host, string text)
    {
        var original = SymbolOffset;
        var position = Parent is Run ? this : GetInsertionPosition(LogicalDirection);
        if (position.Parent is Run run)
        {
            var offset = Math.Clamp(position.SymbolOffset - run.ContentStart.SymbolOffset, 0, run.PhysicalText.Length);
            if (!ReferenceEquals(position, this) && LogicalDirection == LogicalDirection.Forward && position.SymbolOffset < original)
            {
                offset = 0;
            }

            run.ReplaceTextRange(offset, 0, text);
            return;
        }

        InsertNewBlockRun(host, position, text);
    }
}
